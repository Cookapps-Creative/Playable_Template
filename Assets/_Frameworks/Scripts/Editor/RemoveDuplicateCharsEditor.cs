#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// Unity Playworks Plugin Asset -> Default Font settings에서 활용할 수 있는 툴
    /// 중복된 문자를 제거함과 동시에 Unicode 오름차순 정렬하여 반환
    /// </summary>
    public class RemoveDuplicateCharsEditor : EditorWindow
    {
        private string _inputText = string.Empty;
        private string _outputText = string.Empty;
        private Vector2 _inputScroll;
        private Vector2 _outputScroll;
        private bool _sortResult = false;
        private int _charCount = 0;

        [MenuItem("PlayableAds/Tools/Remove Duplicated Chars", false, 102)]
        public static void ShowWindow()
        {
            var window = GetWindow<RemoveDuplicateCharsEditor>("중복 문자 제거");
            window.minSize = new Vector2(500, 600);
        }

        private void OnGUI()
        {
            GUILayout.Label("중복 문자 제거기", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);
            
            // -- 입력 --
            EditorGUILayout.LabelField("입력 문자열");
            _inputScroll = EditorGUILayout.BeginScrollView(_inputScroll, GUILayout.Height(200));
            _inputText = EditorGUILayout.TextArea(_inputText, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
            
            EditorGUILayout.Space(4);
            
            // -- 옵션 --
            _sortResult = EditorGUILayout.Toggle("결과 정렬 여부", _sortResult);
            
            EditorGUILayout.Space(4);
            
            // -- 버튼 -- 
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("중복 제거", GUILayout.Height(30)))
                {
                    ProcessText();
                }

                if (GUILayout.Button("초기화", GUILayout.Height(30)))
                {
                    _inputText = string.Empty;
                    _outputText = string.Empty;
                    _charCount = 0;
                    GUI.FocusControl(null);
                }
            }
            
            EditorGUILayout.Space(4);
            
            // -- 결과 -- 
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("결과 문자열");
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField($"고유 문자 수: {_charCount}", EditorStyles.miniLabel, GUILayout.Width(120));
            }
            
            _outputScroll = EditorGUILayout.BeginScrollView(_outputScroll, GUILayout.Height(200));
            EditorGUILayout.SelectableLabel(_outputText, EditorStyles.textArea, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(4);
            
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("클립보드에 복사", GUILayout.Height(28)))
                {
                    if (!string.IsNullOrEmpty(_outputText))
                    {
                        EditorGUIUtility.systemCopyBuffer = _outputText;
                        Log.Info("[중복 제거] 클립보드에 복사 완료");
                    }
                }

                if (GUILayout.Button("콘솔에 출력", GUILayout.Height(28)))
                {
                    if (!string.IsNullOrEmpty(_outputText))
                        Log.Info($"[중복 제거 결과] ({_charCount}자)\n{_outputText}");
                }
            }
        }

        private void ProcessText()
        {
            if (string.IsNullOrEmpty(_inputText))
            {
                _outputText = string.Empty;
                _charCount = 0;
                return;
            }

            var seen = new HashSet<char>();
            var list = new List<char>();

            foreach (char c in _inputText)
            {
                if (seen.Add(c))
                    list.Add(c);
            }
            
            if (_sortResult)
                list.Sort();

            var sb = new StringBuilder(list.Count);
            foreach (char c in list)
                sb.Append(c);
            
            _outputText = sb.ToString();
            _charCount = list.Count;
            
            Log.Info($"[중복 제거] 원본 {_inputText.Length}자 -> 고유 {_charCount}자");
        }
    }   
}
#endif
