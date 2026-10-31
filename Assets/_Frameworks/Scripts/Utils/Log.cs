using UnityEngine;

namespace Utils
{
    public enum LogLevel
    {
        Verbose = 0,
        Debug = 1,
        Info = 2,
        Warning = 3,
        Error = 4,
    }

    /// <summary>
    /// Unity Debug.Log 래퍼 클래스.
    /// - Verbose / Debug / Info: 에디터 전용. 빌드에선 호출 자체가 제거된다 (용량·성능 영향 없음).
    /// - Warning / Error: 빌드에도 포함되어 Luna/WebGL 빌드의 브라우저 콘솔(console.warn, console.error) 에 출력된다.
    /// </summary>
    public static class Log
    {
        private const LogLevel MIN_LEVEL = LogLevel.Debug;

        [HideInCallstack]
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Verbose(string message, string tag = "") => Write(message, tag, LogLevel.Verbose);

        [HideInCallstack]
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Debug(string message, string tag = "") => Write(message, tag, LogLevel.Debug);

        [HideInCallstack]
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Info(string message, string tag = "") => Write(message, tag, LogLevel.Info);

        [HideInCallstack]
        public static void Warning(string message, string tag = "") => Write(message, tag, LogLevel.Warning);

        [HideInCallstack]
        public static void Error(string message, string tag = "") => Write(message, tag, LogLevel.Error);

        private static string Format(string message, string tag, LogLevel level)
        {
#if UNITY_EDITOR
            string color;
            switch (level)
            {
                case LogLevel.Verbose: color = "#999999"; break;
                case LogLevel.Debug: color = "#cccccc"; break;
                case LogLevel.Info: color = "#55ff88"; break;
                case LogLevel.Warning: color = "#ffcc00"; break;
                case LogLevel.Error: color = "#ff5555"; break;
                default: color = "#ffffff"; break;
            }

            string levelStr = $"<color={color}>[{level.ToString().ToUpper()}]</color>";
            string tagStr = string.IsNullOrEmpty(tag) ? "" : $" <color=#88ccff>[{tag}]</color>";

            return $"{levelStr}{tagStr} {message}";
#else
            // 빌드 콘솔(브라우저 등) 은 Unity Rich Text 를 해석하지 않으므로 색상 태그 제거
            string levelStr = $"[{level.ToString().ToUpper()}]";
            string tagStr = string.IsNullOrEmpty(tag) ? "" : $" [{tag}]";

            return $"{levelStr}{tagStr} {message}";
#endif
        }

        [HideInCallstack]
        private static void Write(string message, string tag, LogLevel level)
        {
            if (level < MIN_LEVEL) return;

            string text = Format(message, tag, level);

            switch (level)
            {
                case LogLevel.Warning: UnityEngine.Debug.LogWarning(text); break;
                case LogLevel.Error: UnityEngine.Debug.LogError(text); break;
                default: UnityEngine.Debug.Log(text); break;
            }
        }
    }
}
