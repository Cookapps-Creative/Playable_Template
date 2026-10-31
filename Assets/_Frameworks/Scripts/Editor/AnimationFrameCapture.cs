#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Utils
{
    public class AnimationFrameCapture : EditorWindow
    {
        private GameObject _targetObject;
        private AnimationClip _clip;
        private Camera _captureCamera;
        private int _fps = 16;
        private int _width = 256;
        private int _height = 256;
        private string _outputFolder = "Assets/CapturedSprites";

        [MenuItem("PlayableAds/Tools/Animation Frame Capture (3D -> 2D)", false, 101)]
        public static void ShowWindow()
        {
            GetWindow<AnimationFrameCapture>("Animation Frame Capture (3D -> 2D)");
        }

        private void OnGUI()
        {
            GUILayout.Label("애니메이션 프레임 캡쳐 (3D -> 2D, 투명 배경)", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _targetObject = (GameObject)EditorGUILayout.ObjectField("캡처 타겟 오브젝트", _targetObject, typeof(GameObject), true);
            _clip = (AnimationClip)EditorGUILayout.ObjectField("애니메이션 클립", _clip, typeof(AnimationClip), false);
            _captureCamera = (Camera)EditorGUILayout.ObjectField("캡처 카메라", _captureCamera, typeof(Camera), true);

            EditorGUILayout.Space();
            _fps = EditorGUILayout.IntField("FPS (프레임 수)", _fps);
            _width = EditorGUILayout.IntField("이미지 너비 (px)", _width);
            _height = EditorGUILayout.IntField("이미지 높이 (px)", _height);
            _outputFolder = EditorGUILayout.TextField("저장 폴더", _outputFolder);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "캡처 카메라 설정:\n" +
                "Clear Flags: Solid Color\n" +
                "Background Alpha: 0\n" +
                "Projection: Orthographic 권장",
                MessageType.Info);

            EditorGUILayout.Space();

            bool ready = _targetObject != null && _clip != null && _captureCamera != null;

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이 모드에서 실행해주세요.", MessageType.Warning);
                return;
            }

            EditorGUI.BeginDisabledGroup(!ready);
            if (GUILayout.Button("캡처 시작", GUILayout.Height(36)))
            {
                var helper = new GameObject("_CaptureHelper").AddComponent<AnimationFrameCaptureRunner>();
                helper.Run(_targetObject, _clip, _captureCamera, _fps, _width, _height, _outputFolder);
            }

            EditorGUI.EndDisabledGroup();

            if (!ready)
                EditorGUILayout.HelpBox("캐릭터 오브젝트, AnimationClip, 카메라를 모두 지정해주세요.", MessageType.Warning);
        }

        public class AnimationFrameCaptureRunner : MonoBehaviour
        {
            public void Run(GameObject target, AnimationClip clip, Camera cam, int fps, int width, int height,
                string outputFolder)
            {
                StartCoroutine(Capture(target, clip, cam, fps, width, height, outputFolder));
            }

            private IEnumerator Capture(GameObject target, AnimationClip clip, Camera cam, int fps, int width, int height,
                string outputFolder)
            {
                if (!Directory.Exists(outputFolder))
                    Directory.CreateDirectory(outputFolder);

                int totalFrames = Mathf.Max(1, Mathf.CeilToInt(clip.length * fps));
                string clipName = clip.name;

                var animator = target.GetComponent<Animator>();
                var graph = PlayableGraph.Create("AnimationFrameCapture");
                var output = AnimationPlayableOutput.Create(graph, "output", animator);
                var clipPlayable = AnimationClipPlayable.Create(graph, clip);
                clipPlayable.SetSpeed(0);
                output.SetSourcePlayable(clipPlayable);
                graph.Play();

                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;

                for (int i = 0; i < totalFrames; i++)
                {
                    float t = clip.length * i / Mathf.Max(1, totalFrames - 1);
                    clipPlayable.SetTime(t);

                    // 플레이모드 업데이트가 완전히 끝난 뒤 캡처
                    yield return new WaitForEndOfFrame();

                    RenderTexture.active = rt;
                    var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;

                    byte[] bytes = tex.EncodeToPNG();
                    File.WriteAllBytes($"{outputFolder}/{clipName}_{i:D3}.png", bytes);
                    Destroy(tex);

                    EditorUtility.DisplayProgressBar("캡처 중...", $"{clipName}  {i + 1} / {totalFrames}",
                        (float)(i + 1) / totalFrames);
                }

                graph.Destroy();
                cam.targetTexture = null;
                Destroy(rt);
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();

                Debug.Log($"[AnimationFrameCapture] {totalFrames}프레임 저장 완료 -> {outputFolder}");
                Destroy(gameObject);
            }
        }
    }
}
#endif
