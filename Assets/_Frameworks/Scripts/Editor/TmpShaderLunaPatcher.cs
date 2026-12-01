using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// TMP SDF 셰이더가 Luna 의 TMP(3.0.6)가 싣는 SDF 스케일을 읽게 고친다 (PlayableAds > Tools > Patch TMP Shaders For Luna).
    /// Luna 는 스케일을 texcoord1.y 에 싣고 Unity 6 셰이더는 texcoord0.w 를 읽어 빌드에서 글자 가장자리가 계단진다.
    /// 전역 값 _LunaTmpFix 가 0 이면(에디터) 수정 전과 같고, 빌드에서는 PlayworksManager 가 1 로 켠다.
    /// 셰이더는 프로젝트마다 있는 TMP Essential Resources 라서 _Frameworks 를 가져간 프로젝트마다 한 번 실행한다.
    /// </summary>
    public static class TmpShaderLunaPatcher
    {
        public enum EState
        {
            Missing,    // 프로젝트에 없음
            Patched,
            Patchable,  // 기대한 원문 그대로
            Unknown,    // 원문이 다르거나 일부만 고쳐짐 — 건드리지 않는다
        }

        // TMP_SDF, TMP_SDF-Mobile
        public static readonly string[] ShaderGuids =
        {
            "68e6db2ebdc24f95958faec2be5558d6",
            "fe393ace9b354375a9cb14cdbbc28be4",
        };

        private const string ASSETS_PREFIX = "Assets/";

        // 바이트를 문자 하나씩 그대로 옮기는 인코딩(ISO-8859-1). BOM 과 ASCII 밖의 글자가 원본 바이트로 되돌아간다
        private const int BYTE_PRESERVING_CODEPAGE = 28591;

        // 셰이더에 쓰는 글자는 어떤 인코딩의 파일에도 그대로 들어가도록 ASCII 만 쓴다
        private const string DECLARATION = "float _LunaTmpFix;\t\t// Luna TMP 3.0.6 packs the SDF scale in texcoord1.y. Do not add to Properties: a material value hides the global";
        private const string SCALE_LINE = "float sdfScale = lerp(input.texcoord0.w, input.texcoord1.y, _LunaTmpFix);";
        private const string NEW_BOLD_LINE = "float bold = step(sdfScale, 0);";
        private const string NEW_MULTIPLY_LINE = "scale *= abs(sdfScale) * _GradientScale * (_Sharpness + 1);";

        private static readonly Regex VertexFunctionPattern = LinePattern("pixel_t VertShader(vertex_t input)");
        private static readonly Regex OldBoldPattern = LinePattern("float bold = step(input.texcoord0.w, 0);");
        private static readonly Regex OldMultiplyPattern = LinePattern("scale *= abs(input.texcoord0.w) * _GradientScale * (_Sharpness + 1);");

        private static readonly Regex DeclarationPattern = new Regex(@"^[ \t]*float _LunaTmpFix;", RegexOptions.Multiline);
        private static readonly Regex ScaleLinePattern = LinePattern(SCALE_LINE);
        private static readonly Regex NewBoldPattern = LinePattern(NEW_BOLD_LINE);
        private static readonly Regex NewMultiplyPattern = LinePattern(NEW_MULTIPLY_LINE);

        // Properties 에 선언된 _LunaTmpFix("이름", 형식)
        private static readonly Regex PropertyPattern = new Regex(@"_LunaTmpFix\s*\(\s*""");

        [MenuItem("PlayableAds/Tools/Patch TMP Shaders For Luna", false, 106)]
        public static void Run()
        {
            for (int i = 0; i < ShaderGuids.Length; i++)
            {
                PatchShader(ShaderGuids[i]);
            }
        }

        /// <summary>셰이더의 패치 상태. Missing 이면 path 는 빈 문자열.</summary>
        public static EState GetState(string guid, out string path)
        {
            path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith(ASSETS_PREFIX) || !File.Exists(path))
            {
                path = string.Empty;
                return EState.Missing;
            }
            return Classify(Read(path));
        }

        #region Internal

        private static void PatchShader(string guid)
        {
            string path;
            switch (GetState(guid, out path))
            {
                case EState.Missing:
                    Log.Warning($"[TmpShaderLunaPatcher::PatchShader] 셰이더가 없다 (guid {guid}) — 쓰는 폰트가 있으면 TMP Essential Resources 를 임포트할 것");
                    return;
                case EState.Patched:
                    Log.Info($"[TmpShaderLunaPatcher::PatchShader] 이미 패치됨, 변경 없음: {path}");
                    return;
                case EState.Unknown:
                    Log.Error($"[TmpShaderLunaPatcher::PatchShader] 기대한 원문과 달라 고치지 않았다: {path} — TMP 버전이 다르거나 직접 수정된 파일인지 확인할 것");
                    return;
            }

            string patched = Apply(Read(path));
            if (Classify(patched) != EState.Patched)
            {
                Log.Error($"[TmpShaderLunaPatcher::PatchShader] 패치 결과가 기대와 달라 쓰지 않았다: {path}");
                return;
            }

            File.WriteAllBytes(path, ByteEncoding.GetBytes(patched));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ReportResult(path);
        }

        private static void ReportResult(string path)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            {
                Log.Error($"[TmpShaderLunaPatcher::ReportResult] 패치 후 셰이더 에러: {path} — 원본으로 되돌리고 확인할 것");
                return;
            }
            Log.Info($"[TmpShaderLunaPatcher::ReportResult] 패치 완료: {path}");
        }

        private static Encoding ByteEncoding => Encoding.GetEncoding(BYTE_PRESERVING_CODEPAGE);

        private static string Read(string path)
        {
            return ByteEncoding.GetString(File.ReadAllBytes(path));
        }

        private static EState Classify(string text)
        {
            if (IsPatched(text)) return EState.Patched;
            return IsPatchable(text) ? EState.Patchable : EState.Unknown;
        }

        private static bool IsPatched(string text)
        {
            return IsSingle(DeclarationPattern, text) && IsSingle(ScaleLinePattern, text)
                && IsSingle(NewBoldPattern, text) && IsSingle(NewMultiplyPattern, text)
                && !OldBoldPattern.IsMatch(text) && !OldMultiplyPattern.IsMatch(text)
                && !PropertyPattern.IsMatch(text);
        }

        private static bool IsPatchable(string text)
        {
            return IsSingle(VertexFunctionPattern, text) && IsSingle(OldBoldPattern, text)
                && IsSingle(OldMultiplyPattern, text)
                && !text.Contains("_LunaTmpFix") && !text.Contains("sdfScale");
        }

        // 줄의 들여쓰기($1)와 줄 끝 CR($2)을 그대로 쓴다. 선언은 정점 함수 바로 앞에 둔다
        private static string Apply(string text)
        {
            text = VertexFunctionPattern.Replace(text, "$1" + DECLARATION + "$2\n$2\n$0");
            text = OldBoldPattern.Replace(text, "$1" + SCALE_LINE + "$2\n$1" + NEW_BOLD_LINE + "$2");
            return OldMultiplyPattern.Replace(text, "$1" + NEW_MULTIPLY_LINE + "$2");
        }

        private static bool IsSingle(Regex pattern, string text)
        {
            return pattern.Matches(text).Count == 1;
        }

        // 한 줄 전체가 code 와 같은지 본다 (주석 처리된 줄은 걸리지 않는다)
        private static Regex LinePattern(string code)
        {
            return new Regex(@"^([ \t]*)" + Regex.Escape(code) + @"[ \t]*(\r?)$", RegexOptions.Multiline);
        }

        #endregion
    }
}
