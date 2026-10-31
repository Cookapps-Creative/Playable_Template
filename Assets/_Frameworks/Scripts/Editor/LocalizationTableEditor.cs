using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core;
using Core.Localization;

namespace Utils
{
    /// <summary>
    /// 로컬라이제이션 테이블(LocalString / LocalSprite)을 Unity Localization 의 Table 처럼 그리드로 편집하는 인스펙터의 공통 구현.
    /// 행 = Key, 열 = 정규 언어 코드(LocalizationManager.ToCode 기준).
    /// 값 셀(문자열 / 스프라이트)만 파생 클래스가 정의한다.
    /// </summary>
    public abstract class LocalizationTableEditor : Editor
    {
        // 테이블의 열 구성. Local 은 "디바이스 언어를 따른다" 는 의미라 테이블 열이 아니다.
        private static readonly GlobalEnums.Language[] Languages =
        {
            GlobalEnums.Language.Korean,
            GlobalEnums.Language.English,
            GlobalEnums.Language.Japanese,
            GlobalEnums.Language.Taiwanese,
        };

        private static readonly Color InvalidColor = new Color(1f, 0.45f, 0.45f);

        private const float KeyColumnWidth = 150f;
        private const float RemoveButtonWidth = 22f;
        private const float MinCellWidth = 60f;

        private SerializedProperty _entries;
        private string _search = string.Empty;

        // 중복 Key 표시용. 매 프레임 재사용해 할당을 피한다.
        private readonly HashSet<string> _seenKeys = new HashSet<string>();
        private readonly HashSet<string> _duplicatedKeys = new HashSet<string>();

        /// <summary>언어 항목에서 값이 담긴 필드 이름 (LocalString: Content, LocalSprite: Sprite).</summary>
        protected abstract string ValueFieldName { get; }

        /// <summary>값 셀 하나를 그린다.</summary>
        protected abstract void DrawValueCell(SerializedProperty valueProp, float width);

        protected virtual void OnEnable()
        {
            _entries = serializedObject.FindProperty("_entries");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            CollectDuplicatedKeys();
            DrawToolbar();

            float cellWidth = CalcCellWidth();
            DrawHeaderRow(cellWidth);

            for (int i = 0; i < _entries.arraySize; i++)
            {
                var entry = _entries.GetArrayElementAtIndex(i);
                if (!MatchesSearch(entry)) continue;

                if (DrawRow(entry, cellWidth))
                {
                    _entries.DeleteArrayElementAtIndex(i);
                    break; // 배열이 바뀌었으므로 이번 프레임의 나머지 행은 그리지 않는다.
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("+ 키 추가")) AddEntry();

            serializedObject.ApplyModifiedProperties();
        }

        #region Draw

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(60f));

                if (GUILayout.Button("누락 언어 채우기", EditorStyles.toolbarButton, GUILayout.Width(100f)))
                    FillMissingLanguages();

                GUILayout.Label($"{_entries.arraySize} keys", EditorStyles.miniLabel);
            }
        }

        private static void DrawHeaderRow(float cellWidth)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Key", EditorStyles.boldLabel, GUILayout.Width(KeyColumnWidth));

                for (int i = 0; i < Languages.Length; i++)
                    GUILayout.Label($"{Languages[i]} ({LocalizationManager.ToCode(Languages[i])})", EditorStyles.boldLabel, GUILayout.Width(cellWidth));

                GUILayout.Space(RemoveButtonWidth);
            }
        }

        // 삭제 버튼이 눌렸으면 true.
        private bool DrawRow(SerializedProperty entry, float cellWidth)
        {
            var keyProp = entry.FindPropertyRelative("Key");
            var languagesProp = entry.FindPropertyRelative("Languages");

            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                DrawKeyField(keyProp);

                for (int i = 0; i < Languages.Length; i++)
                    DrawCell(languagesProp, LocalizationManager.ToCode(Languages[i]), cellWidth);

                return GUILayout.Button("−", GUILayout.Width(RemoveButtonWidth));
            }
        }

        private void DrawKeyField(SerializedProperty keyProp)
        {
            bool invalid = string.IsNullOrEmpty(keyProp.stringValue) || _duplicatedKeys.Contains(keyProp.stringValue);

            var previous = GUI.backgroundColor;
            if (invalid) GUI.backgroundColor = InvalidColor;
            keyProp.stringValue = EditorGUILayout.TextField(keyProp.stringValue, GUILayout.Width(KeyColumnWidth));
            GUI.backgroundColor = previous;
        }

        private void DrawCell(SerializedProperty languagesProp, string code, float cellWidth)
        {
            int index = IndexOfLanguage(languagesProp, code);

            if (index < 0)
            {
                // 해당 언어 행이 아예 없는 Key. 런타임에 에러가 나므로 눈에 띄게 두고 클릭으로 만들 수 있게 한다.
                var previous = GUI.backgroundColor;
                GUI.backgroundColor = InvalidColor;
                if (GUILayout.Button($"+ {code}", GUILayout.Width(cellWidth))) AddLanguage(languagesProp, code);
                GUI.backgroundColor = previous;
                return;
            }

            DrawValueCell(languagesProp.GetArrayElementAtIndex(index).FindPropertyRelative(ValueFieldName), cellWidth);
        }

        // 인스펙터 폭에서 Key 열 / 삭제 버튼 / 여백을 뺀 나머지를 언어 열이 균등 분할한다.
        private static float CalcCellWidth()
        {
            float available = EditorGUIUtility.currentViewWidth - KeyColumnWidth - RemoveButtonWidth - 40f;
            return Mathf.Max(MinCellWidth, available / Languages.Length);
        }

        #endregion

        #region Edit

        private void AddEntry()
        {
            int index = _entries.arraySize;
            _entries.InsertArrayElementAtIndex(index);

            var entry = _entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("Key").stringValue = string.Empty;

            // Insert 는 직전 요소를 복제하므로 언어 배열을 비우고 전 언어 슬롯을 새로 만든다.
            var languagesProp = entry.FindPropertyRelative("Languages");
            languagesProp.ClearArray();
            for (int i = 0; i < Languages.Length; i++)
                AddLanguage(languagesProp, LocalizationManager.ToCode(Languages[i]));
        }

        private void FillMissingLanguages()
        {
            for (int i = 0; i < _entries.arraySize; i++)
            {
                var languagesProp = _entries.GetArrayElementAtIndex(i).FindPropertyRelative("Languages");

                for (int j = 0; j < Languages.Length; j++)
                {
                    var code = LocalizationManager.ToCode(Languages[j]);
                    if (IndexOfLanguage(languagesProp, code) < 0) AddLanguage(languagesProp, code);
                }
            }
        }

        private void AddLanguage(SerializedProperty languagesProp, string code)
        {
            int index = languagesProp.arraySize;
            languagesProp.InsertArrayElementAtIndex(index);

            var element = languagesProp.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("Language").stringValue = code;

            // Insert 가 복제한 직전 요소의 값이 남지 않게 비운다.
            var valueProp = element.FindPropertyRelative(ValueFieldName);
            if (valueProp.propertyType == SerializedPropertyType.String) valueProp.stringValue = string.Empty;
            else valueProp.objectReferenceValue = null;
        }

        private static int IndexOfLanguage(SerializedProperty languagesProp, string code)
        {
            for (int i = 0; i < languagesProp.arraySize; i++)
            {
                if (languagesProp.GetArrayElementAtIndex(i).FindPropertyRelative("Language").stringValue == code)
                    return i;
            }

            return -1;
        }

        #endregion

        #region Query

        private void CollectDuplicatedKeys()
        {
            _seenKeys.Clear();
            _duplicatedKeys.Clear();

            for (int i = 0; i < _entries.arraySize; i++)
            {
                var key = _entries.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue;
                if (string.IsNullOrEmpty(key)) continue;

                if (!_seenKeys.Add(key)) _duplicatedKeys.Add(key);
            }
        }

        // Key 뿐 아니라 값(문구 / 스프라이트 이름)으로도 검색한다.
        private bool MatchesSearch(SerializedProperty entry)
        {
            if (string.IsNullOrEmpty(_search)) return true;
            if (Contains(entry.FindPropertyRelative("Key").stringValue)) return true;

            var languagesProp = entry.FindPropertyRelative("Languages");
            for (int i = 0; i < languagesProp.arraySize; i++)
            {
                var valueProp = languagesProp.GetArrayElementAtIndex(i).FindPropertyRelative(ValueFieldName);
                if (Contains(ToSearchText(valueProp))) return true;
            }

            return false;
        }

        private static string ToSearchText(SerializedProperty valueProp)
        {
            if (valueProp.propertyType == SerializedPropertyType.String) return valueProp.stringValue;

            return valueProp.objectReferenceValue != null ? valueProp.objectReferenceValue.name : string.Empty;
        }

        private bool Contains(string value)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
