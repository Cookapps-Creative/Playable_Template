using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Utils;

namespace Utils
{
    /// <summary>
    /// Playworks 빌드 전에 자주 깨지는 지점을 한 번에 점검한다 (PlayableAds > Tools > Validate Luna Build).
    /// 프레임워크 폴더만 옮겨 온 프로젝트는 프로젝트 설정(Build Settings·URP·색 공간·TMP·luna.json)을 물려받지 못하므로 여기서 함께 본다.
    /// 규칙은 <see cref="Rules"/> 목록에 함수 하나를 더하는 것으로 추가한다.
    /// </summary>
    public static class PlayworksBuildValidator
    {
        private const string FRAMEWORK_ROOT = "Assets/_Frameworks";
        private const string SCRIPTS_ROOT = "Assets/_Frameworks/Scripts";
        private const string RESOURCES_ROOT = "Assets/_Frameworks/Resources";
        private const string TMP_SETTINGS_PATH = "TMP Settings";
        private const int MAX_PARTICLES_RECOMMENDED = 100;
        private const int MAX_SPRITE_EXAMPLES = 3;
        private const int RENDERING_MODE_FORWARD = 0;   // URP UniversalRendererData.m_RenderingMode

        private struct Issue
        {
            public bool IsError;
            public string Message;

            public static Issue Error(string message) { return new Issue { IsError = true, Message = message }; }
            public static Issue Warning(string message) { return new Issue { IsError = false, Message = message }; }
        }

        // 금지 API: (패턴, 설명, 예외 파일 경로 조각)
        private static readonly (string pattern, string reason, string allowedIn)[] ForbiddenApis =
        {
            ("Resources.LoadAsync", "비동기 로드 금지 → ResourceManager.Load<T>()", null),
            ("LoadSceneAsync", "비동기 씬 로드 금지 → 동기 LoadScene", null),
            ("UnityWebRequest", "네트워크 금지", null),
            ("PlayerPrefs.", "저장소 금지", null),
            ("System.Linq", "LINQ 금지 (JS 변환 시 GC 압력)", null),
            ("DOTween", "DOTween 금지 → Core.Tweening", null),
            ("Debug.Log", "Debug.Log 금지 → Utils.Log", "Utils/Log.cs"),
            ("Time.timeScale =", "timeScale 직접 대입 금지 → GamePause", "Core/GamePause.cs"),
            ("[DefaultExecutionOrder", "Luna 는 실행 순서 속성을 지원하지 않는다", null),
            ("async ", "async/await 는 프레임 루프 밖에서 실행된다 → 코루틴/콜백", null),
            ("goto ", "Luna(Bridge) 는 goto 미지원 → 함수 호출로 풀 것", null),
        };

        // 소멸자(~TypeName())는 Luna(Bridge) 미지원
        private static readonly Regex DestructorPattern = new Regex(@"^\s*~\w+\s*\(");

        // luna.json unity.unusedMethods 의 UnityEngine.Shader 항목. 다른 클래스의 같은 이름 메서드와 섞이지 않게 이 항목만 잘라 본다
        private static readonly Regex ShaderMethodsPattern = new Regex(
            @"""className""\s*:\s*""UnityEngine\.Shader""\s*,\s*""staticMethods""\s*:\s*\[[^\]]*\]\s*,\s*""instanceMethods""\s*:\s*\[[^\]]*\]");
        private static readonly Regex ExcludedSetGlobalFloatPattern = new Regex(
            @"""name""\s*:\s*""(SetGlobalFloat(?:\$1)?)""\s*,\s*""excluded""\s*:\s*true");

        private static readonly List<Func<List<Issue>>> Rules = new List<Func<List<Issue>>>
        {
            CheckPackages,
            CheckInputHandling,
            CheckColorSpace,
            CheckBuildScenes,
            CheckRenderPipeline,
            CheckFonts,
            CheckTmpShaders,
            CheckEventSystem,
            CheckSceneManagers,
            CheckForbiddenApis,
            CheckNativePlugins,
            CheckParticles,
            CheckLights,
            CheckSprites,
            CheckMasks,
            CheckLunaJson,
        };

        [MenuItem("PlayableAds/Tools/Validate Luna Build", false, 105)]
        public static void Run()
        {
            int errors = 0, warnings = 0;
            for (int i = 0; i < Rules.Count; i++)
            {
                var issues = Rules[i]();
                for (int j = 0; j < issues.Count; j++)
                {
                    if (issues[j].IsError) { errors++; Log.Error("[PlayworksBuildValidator] " + issues[j].Message); }
                    else { warnings++; Log.Warning("[PlayworksBuildValidator] " + issues[j].Message); }
                }
            }

            string summary = $"[PlayworksBuildValidator] 완료 — 에러 {errors}, 경고 {warnings}";
            if (errors > 0) Log.Error(summary);
            else if (warnings > 0) Log.Warning(summary);
            else Log.Info(summary + " (문제 없음)");
        }

        #region Rules

        private static List<Issue> CheckPackages()
        {
            var issues = new List<Issue>();
            string manifest = ReadText("Packages/manifest.json");
            if (manifest.Contains("\"com.unity.timeline\""))
                issues.Add(Issue.Error("Packages/manifest.json 에 com.unity.timeline — Luna 빌드 실패(LP1032). 제거할 것"));
            if (manifest.Contains("\"com.unity.inputsystem\""))
                issues.Add(Issue.Error("Packages/manifest.json 에 com.unity.inputsystem — 새 EventSystem 이 InputSystem 모듈로 생성돼 빌드에서 터치가 죽는다. 제거할 것"));
            if (manifest.Contains("\"com.unity.ai.navigation\""))
                issues.Add(Issue.Warning("Packages/manifest.json 에 com.unity.ai.navigation — Luna 는 NavMesh 미지원. 쓰지 않으면 제거할 것"));
            if (manifest.Contains("\"com.unity.visualeffectgraph\""))
                issues.Add(Issue.Warning("Packages/manifest.json 에 com.unity.visualeffectgraph — Luna 는 VFX Graph 미지원. 쓰지 않으면 제거할 것"));
            return issues;
        }

        private static List<Issue> CheckInputHandling()
        {
            var issues = new List<Issue>();
            var m = Regex.Match(ReadText("ProjectSettings/ProjectSettings.asset"), @"activeInputHandler:\s*(\d)");
            if (m.Success && m.Groups[1].Value != "0")
                issues.Add(Issue.Error("Active Input Handling 이 Input Manager(Old) 가 아니다 — Project Settings > Player 에서 변경"));
            return issues;
        }

        private static List<Issue> CheckColorSpace()
        {
            var issues = new List<Issue>();
            if (PlayerSettings.colorSpace == ColorSpace.Linear)
                issues.Add(Issue.Warning("Color Space 가 Linear — Luna 는 WebGL2 프로파일에서만 지원한다. Playworks 창 Settings > Advanced 에서 WebGL2 인지 확인"));
            return issues;
        }

        private static List<Issue> CheckBuildScenes()
        {
            var issues = new List<Issue>();
            string activePath = SceneManager.GetActiveScene().path;
            bool hasEnabled = false, hasActive = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled) continue;
                hasEnabled = true;
                if (scene.path == activePath) hasActive = true;
            }

            if (!hasEnabled)
                issues.Add(Issue.Error("Build Settings 에 활성 씬이 없다 — InGameScene(또는 그 복제본)을 등록할 것"));
            else if (!hasActive)
                issues.Add(Issue.Warning($"열린 씬({activePath})이 Build Settings 에 없다 — 빌드에는 다른 씬이 들어간다"));
            return issues;
        }

        // 품질 레벨마다 파이프라인 에셋이 다를 수 있어 등록된 에셋을 전부 본다
        private static List<Issue> CheckRenderPipeline()
        {
            var issues = new List<Issue>();
            var assets = new HashSet<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline != null) assets.Add(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var asset = QualitySettings.GetRenderPipelineAssetAt(i);
                if (asset != null) assets.Add(asset);
            }

            foreach (var asset in assets)
                CheckPipelineAsset(asset, issues);
            return issues;
        }

        // URP 타입을 직접 참조하지 않고 직렬화 필드로 읽는다 (URP 버전마다 공개 API 가 다르다)
        private static void CheckPipelineAsset(RenderPipelineAsset asset, List<Issue> issues)
        {
            var serializedAsset = new SerializedObject(asset);
            var hdr = serializedAsset.FindProperty("m_SupportsHDR");
            if (hdr != null && hdr.boolValue)
                issues.Add(Issue.Warning($"{asset.name}: HDR 이 켜져 있다 — Luna 는 URP HDR 렌더링 미지원. 끌 것"));

            var renderers = serializedAsset.FindProperty("m_RendererDataList");
            if (renderers == null) return;
            for (int i = 0; i < renderers.arraySize; i++)
            {
                var rendererData = renderers.GetArrayElementAtIndex(i).objectReferenceValue;
                if (rendererData == null) continue;

                var mode = new SerializedObject(rendererData).FindProperty("m_RenderingMode");
                if (mode != null && mode.intValue != RENDERING_MODE_FORWARD)
                    issues.Add(Issue.Warning($"{rendererData.name}: Rendering Path 가 Forward 가 아니다 — Luna 문서는 Forward 만 다룬다. Forward 로 바꾸거나 빌드로 확인할 것"));
            }
        }

        // TMP 기본 폰트와 씬·Resources 프리팹의 텍스트가 쓰는 폰트를 폴백 체인까지 따라간다
        private static List<Issue> CheckFonts()
        {
            var issues = new List<Issue>();
            var visited = new HashSet<TMP_FontAsset>();

            if (Resources.Load<TMP_Settings>(TMP_SETTINGS_PATH) == null)
            {
                issues.Add(Issue.Warning("TMP Essential Resources 가 없다 — Window > TextMeshPro > Import TMP Essential Resources"));
            }
            else
            {
                CheckFontAsset(TMP_Settings.defaultFontAsset, "TMP Settings 기본 폰트", visited, issues);
                var globalFallbacks = TMP_Settings.fallbackFontAssets;
                for (int i = 0; globalFallbacks != null && i < globalFallbacks.Count; i++)
                    CheckFontAsset(globalFallbacks[i], "TMP Settings 전역 폴백", visited, issues);
            }

            ForEachSceneAndResourceObject<TMP_Text>((text, where) => CheckFontAsset(text.font, where, visited, issues));
            return issues;
        }

        private static void CheckFontAsset(TMP_FontAsset font, string where, HashSet<TMP_FontAsset> visited, List<Issue> issues)
        {
            if (font == null || !visited.Add(font)) return;

            if (font.atlasPopulationMode != AtlasPopulationMode.Static)
                issues.Add(Issue.Warning($"{where}: TMP 폰트 '{font.name}' 이 Dynamic 아틀라스 — Static 서브셋만 쓴다 (playable:localization)"));

            var fallbacks = font.fallbackFontAssetTable;
            for (int i = 0; fallbacks != null && i < fallbacks.Count; i++)
                CheckFontAsset(fallbacks[i], $"'{font.name}' 의 폴백", visited, issues);
        }

        // Luna 의 TMP 는 SDF 스케일을 texcoord1.y 에 싣는다 — 셰이더를 고치지 않으면 빌드에서 글자 가장자리가 계단진다
        private static List<Issue> CheckTmpShaders()
        {
            var issues = new List<Issue>();
            foreach (string guid in TmpShaderLunaPatcher.ShaderGuids)
            {
                string path;
                var state = TmpShaderLunaPatcher.GetState(guid, out path);
                if (state == TmpShaderLunaPatcher.EState.Patchable)
                    issues.Add(Issue.Warning($"{path} — 빌드에서 글자 가장자리가 계단진다. PlayableAds > Tools > Patch TMP Shaders For Luna 를 실행할 것"));
                else if (state == TmpShaderLunaPatcher.EState.Unknown)
                    issues.Add(Issue.Warning($"{path} — Luna 글자 보정이 없고 원문이 달라 자동 패치도 안 된다. TMP 버전과 직접 수정 여부를 확인하고 TmpShaderLunaPatcher 의 세 변경을 손으로 넣을 것"));
            }
            return issues;
        }

        private static List<Issue> CheckEventSystem()
        {
            var issues = new List<Issue>();
            var eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                issues.Add(Issue.Warning("열린 씬에 EventSystem 이 없다 (InGameScene 이 아니면 무시)"));
                return issues;
            }

            bool hasStandalone = eventSystem.GetComponent<StandaloneInputModule>() != null;
            foreach (var component in eventSystem.GetComponents<BaseInputModule>())
            {
                if (component.GetType().Name == "InputSystemUIInputModule")
                    issues.Add(Issue.Error("EventSystem 에 InputSystemUIInputModule — 빌드에서 터치 불가. StandaloneInputModule 로 교체"));
            }
            if (!hasStandalone)
                issues.Add(Issue.Error("EventSystem 에 StandaloneInputModule 이 없다"));
            return issues;
        }

        private static List<Issue> CheckSceneManagers()
        {
            var issues = new List<Issue>();
            if (UnityEngine.Object.FindFirstObjectByType<InGame.InGameManager>() == null)
                issues.Add(Issue.Warning("열린 씬에 InGameManager 가 없다 — GameStarted/GameEnded 가 발화되지 않는다 (InGameScene 이 아니면 무시)"));
            if (UnityEngine.Object.FindFirstObjectByType<Playworks.PlayworksManager>() == null)
                issues.Add(Issue.Warning("열린 씬에 PlayworksManager 가 없다 — 첫 탭 전의 Luna OnPause 를 놓친다"));
            return issues;
        }

        private static List<Issue> CheckForbiddenApis()
        {
            var issues = new List<Issue>();
            foreach (string file in Directory.GetFiles(SCRIPTS_ROOT, "*.cs", SearchOption.AllDirectories))
            {
                string normalized = file.Replace('\\', '/');
                if (normalized.Contains("/Editor/")) continue;

                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("//")) continue;

                    if (DestructorPattern.IsMatch(line))
                        issues.Add(Issue.Error($"{normalized}:{i + 1} 소멸자 — Luna(Bridge) 미지원 → OnDestroy 에서 정리"));

                    for (int k = 0; k < ForbiddenApis.Length; k++)
                    {
                        var api = ForbiddenApis[k];
                        if (!line.Contains(api.pattern)) continue;
                        if (api.allowedIn != null && normalized.EndsWith(api.allowedIn)) continue;
                        issues.Add(Issue.Error($"{normalized}:{i + 1} '{api.pattern}' — {api.reason}"));
                    }
                }
            }
            return issues;
        }

        private static List<Issue> CheckParticles()
        {
            var issues = new List<Issue>();
            ForEachSceneAndResourceObject<ParticleSystem>((ps, where) =>
            {
                if (ps.main.maxParticles > MAX_PARTICLES_RECOMMENDED)
                    issues.Add(Issue.Warning($"{where}: ParticleSystem maxParticles {ps.main.maxParticles} — Luna 권장 {MAX_PARTICLES_RECOMMENDED} 이하"));
            });
            return issues;
        }

        // 에디터 전용 DLL 은 빌드에 들어가지 않으므로 제외
        private static List<Issue> CheckNativePlugins()
        {
            var issues = new List<Issue>();
            foreach (string file in Directory.GetFiles("Assets", "*.dll", SearchOption.AllDirectories))
            {
                string normalized = file.Replace('\\', '/');
                if (normalized.Contains("/Editor/")) continue;
                issues.Add(Issue.Warning($"{normalized} — Luna 는 DLL 을 변환하지 못한다. C# 소스로 바꾸거나 luna.json 에서 제외할 것"));
            }
            return issues;
        }

        private static List<Issue> CheckLights()
        {
            var issues = new List<Issue>();
            ForEachSceneAndResourceObject<Light>((light, where) =>
            {
                if (light.type == LightType.Spot)
                    issues.Add(Issue.Warning($"{where}: Spot Light — Luna 의 URP 는 Spot Light 미지원. Point/Directional 로 대체"));
            });
            return issues;
        }

        // 스프라이트는 기본 임포트가 Tight 라 건수가 많다 — 한 줄로 묶어 알린다
        private static List<Issue> CheckSprites()
        {
            var issues = new List<Issue>();
            var examples = new List<string>();
            int count = 0;
            var settings = new TextureImporterSettings();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { FRAMEWORK_ROOT }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType != TextureImporterType.Sprite) continue;

                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.Tight) continue;

                count++;
                if (examples.Count < MAX_SPRITE_EXAMPLES) examples.Add(Path.GetFileName(path));
            }

            if (count > 0)
                issues.Add(Issue.Warning($"Mesh Type 이 Tight 인 스프라이트 {count}개 (예: {string.Join(", ", examples)}) — Luna 문서는 로딩 시간 때문에 Full Rect 권장"));
            return issues;
        }

        private static List<Issue> CheckMasks()
        {
            var issues = new List<Issue>();
            ForEachSceneAndResourceObject<RectMask2D>((mask, where) =>
                issues.Add(Issue.Warning($"{where}: RectMask2D — Luna 에서 불완전. 영역을 벗어나지 않는 쿼드/uvRect 로 대체")));
            ForEachSceneAndResourceObject<Mask>((mask, where) =>
                issues.Add(Issue.Warning($"{where}: 스텐실 Mask — 빌드에서 클리핑이 새던 사례 있음. 빌드로 확인할 것")));
            return issues;
        }

        private static List<Issue> CheckLunaJson()
        {
            var issues = new List<Issue>();
            string json = ReadText("luna.json");
            if (json.Length == 0) return issues;

            var export = Regex.Match(json, @"""export""\s*:\s*\[([^\]]*)\]");
            if (export.Success && !export.Groups[1].Value.Contains("resources"))
                issues.Add(Issue.Warning("luna.json assets.export 에 \"resources\" 가 없다 — Resources/ 의 UI 프리팹·로컬라이징 테이블·Config 가 빌드에 들어가지 않는다"));

            // 프레임워크 스크립트가 제외돼 있으면 컴파일 에러 없이 기능이 통째로 빠진다
            var scriptExcludes = Regex.Match(json, @"""scripts""\s*:\s*\{[^{}]*?""excludes""\s*:\s*\[([^\]]*)\]");
            foreach (Match entry in Regex.Matches(scriptExcludes.Groups[1].Value, @"""([^""]+)"""))
            {
                string path = entry.Groups[1].Value;
                if (path.StartsWith(SCRIPTS_ROOT) && !path.Contains("/Editor/"))
                    issues.Add(Issue.Error($"luna.json scripts.excludes 에 '{path}' — 프레임워크 스크립트가 빌드에서 빠진다. Playworks 창에서 제외를 풀 것"));
            }

            // 제외되면 PlayworksManager 의 Shader.SetGlobalFloat 호출이 빌드에서 빠져 글자 보정이 켜지지 않는다
            string shaderMethods = ShaderMethodsPattern.Match(json).Value;
            foreach (Match method in ExcludedSetGlobalFloatPattern.Matches(shaderMethods))
                issues.Add(Issue.Error($"luna.json unity.unusedMethods 의 UnityEngine.Shader '{method.Groups[1].Value}' 가 제외돼 있다 — TMP 글자 보정이 켜지지 않는다. excluded 를 false 로 바꿀 것"));
            return issues;
        }

        #endregion

        #region Helpers

        private static string ReadText(string projectRelativePath)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), projectRelativePath);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }

        // 열린 씬 + Resources 하위 프리팹의 컴포넌트를 순회한다 (비활성 포함)
        private static void ForEachSceneAndResourceObject<T>(Action<T, string> visit) where T : Component
        {
            foreach (var component in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                visit(component, "Scene/" + component.name);

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { RESOURCES_ROOT }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                foreach (var component in prefab.GetComponentsInChildren<T>(true))
                    visit(component, path + "/" + component.name);
            }
        }

        #endregion
    }
}
