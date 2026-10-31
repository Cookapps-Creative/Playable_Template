#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Utils
{
    public enum BuildType
    {
        DEV,    // 개발용 빌드
        TEST,   // 출시 테스트용 빌드 
        REAL,   // 출시용 빌드
    }

    public class BuildManager : Editor 
    {
        // Project Settings : Player -> Other Settings -> Scripting Define Symbols; 
        public const string DEV_SCRIPTING_DEFINE_SYMBOLS = "DEV_VER;";
        public const string REAL_SCRIPTING_DEFINE_SYMBOLS = "";

        private static BuildType _buildType = BuildType.DEV;

        [MenuItem("PlayableAds/Build/Set AOS DEV Build Settings", false, 0)]
        public static void SetAOSDEVBuildSettings()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;     // apk 빌드
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, DEV_SCRIPTING_DEFINE_SYMBOLS);

            _buildType = BuildType.DEV;
        }

        [MenuItem("PlayableAds/Build/Set AOS TEST Build Settings", false, 1)]
        public static void SetAOSTESTBuildSettings()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = true;     // aab 빌드
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, DEV_SCRIPTING_DEFINE_SYMBOLS);

            _buildType = BuildType.TEST;
        }

        [MenuItem("PlayableAds/Build/Set AOS REAL Build Settings", false, 2)]
        public static void SetAOSREALBuildSettings()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = true;     // aab 빌드
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, REAL_SCRIPTING_DEFINE_SYMBOLS);

            _buildType = BuildType.REAL;
        }

        [MenuItem("PlayableAds/Build/Start AOS Build", false, 20)]
        public static void StartAOSBuild()
        {
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keyaliasPass = "";

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
            buildPlayerOptions.scenes = new[]
            {
                "Assets/Scenes/Title.unity",
                "Assets/Scenes/Lobby.unity",
                "Assets/Scenes/InGame.unity",
            };
            buildPlayerOptions.target = BuildTarget.Android;
            string fileExtention = string.Empty;
            BuildOptions compressOption = BuildOptions.None;

            switch (_buildType)
            {
                case BuildType.DEV:
                    fileExtention = "apk";
                    compressOption = BuildOptions.CompressWithLz4;
                    break;
                case BuildType.TEST:
                    fileExtention = "aab";
                    compressOption = BuildOptions.CompressWithLz4HC;
                    break;
                case BuildType.REAL:
                    fileExtention = "aab";
                    compressOption = BuildOptions.CompressWithLz4HC;
                    break;
            }

            buildPlayerOptions.locationPathName = $"Builds/AOS/USP_{Application.version}_{DateTime.Now.ToString("yyMMdd_HHmmss")}.{fileExtention}";
            buildPlayerOptions.options = compressOption;

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Build succeeded. {summary.totalSize} bytes.");
            }
            else if (summary.result == BuildResult.Failed)
            {
                Debug.LogError($"Build failed");
            }
        }
    }
}
#endif
