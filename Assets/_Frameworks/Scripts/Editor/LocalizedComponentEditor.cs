using System;
using System.Collections.Generic;
using Core.Localization;
using UnityEditor;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// 로컬라이제이션 적용 컴포넌트(LocalizedTextTMP / LocalizedUIImage) 인스펙터의 공통 구현.
    /// 테이블 이름과 Key 를 손으로 타이핑하는 대신 드롭다운에서 고르게 하고, 선택한 Key 의 언어별 값을 미리 보여준다.
    /// </summary>
    public abstract class LocalizedComponentEditor<TTable> : Editor where TTable : ScriptableObject
    {
        // Key 를 비워두면 런타임에 SetKey() 로 채우는 케이스. 드롭다운 0번 항목으로 노출한다.
        private const string EmptyKeyLabel = "(비움 - 런타임 SetKey)";

        private SerializedProperty _targetProp;
        private SerializedProperty _tableName;
        private SerializedProperty _key;

        private TTable[] _tables = Array.Empty<TTable>();
        private string[] _tableNames = Array.Empty<string>();

        private TTable _table;
        private SerializedObject _tableObject;
        private readonly List<string> _keys = new List<string>();
        private string[] _keyOptions = Array.Empty<string>();

        /// <summary>적용 대상 컴포넌트 필드 이름 (예: _targetText).</summary>
        protected abstract string TargetFieldName { get; }

        /// <summary>테이블 이름이 비었을 때 쓰는 기본 테이블.</summary>
        protected abstract string DefaultTableName { get; }

        /// <summary>언어 항목에서 값이 담긴 필드 이름 (Content / Sprite).</summary>
        protected abstract string ValueFieldName { get; }

        protected virtual void OnEnable()
        {
            _targetProp = serializedObject.FindProperty(TargetFieldName);
            _tableName = serializedObject.FindProperty("_tableName");
            _key = serializedObject.FindProperty("_key");

            Reload();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_targetProp);
            DrawTableRow();
            DrawKeyRow();
            DrawPreview();

            serializedObject.ApplyModifiedProperties();
        }

        // 비어 있는 값은 런타임과 같은 규칙으로 기본 테이블로 해석한다.
        private string EffectiveTableName =>
            string.IsNullOrEmpty(_tableName.stringValue) ? DefaultTableName : _tableName.stringValue;

        private void DrawTableRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawTableField();

                using (new EditorGUI.DisabledScope(_table == null))
                {
                    if (GUILayout.Button("편집", GUILayout.Width(44f))) LocalizationTableWindow.Open(_table);
                }

                if (GUILayout.Button("⟳", GUILayout.Width(24f))) Reload();
            }

            if (_tables.Length == 0)
                EditorGUILayout.HelpBox($"Resources/{LocalString.ResourceFolder} 에 {typeof(TTable).Name} 테이블이 없습니다.", MessageType.Warning);
        }

        private void DrawTableField()
        {
            int index = Array.IndexOf(_tableNames, EffectiveTableName);

            if (index < 0)
            {
                // Resources/Localization 에 없는 테이블 이름 (오타·이동·삭제). 런타임에 로드 실패하므로 드러낸다.
                EditorGUILayout.PropertyField(_tableName, new GUIContent("Table"));
                return;
            }

            int next = EditorGUILayout.Popup("Table", index, _tableNames);
            if (next == index) return;

            _tableName.stringValue = _tableNames[next];
            serializedObject.ApplyModifiedProperties();
            ReloadKeys();
        }

        private void DrawKeyRow()
        {
            if (_table == null)
            {
                EditorGUILayout.PropertyField(_key);
                EditorGUILayout.HelpBox($"{EffectiveTableName} 테이블을 찾을 수 없습니다.", MessageType.Error);
                return;
            }

            // 0 = 빈 Key. 테이블에 있는 Key 는 1부터.
            int index = string.IsNullOrEmpty(_key.stringValue) ? 0 : _keys.IndexOf(_key.stringValue) + 1;

            if (index == 0 && !string.IsNullOrEmpty(_key.stringValue))
            {
                // 이 테이블에 없는 Key. 드롭다운으로 표현할 수 없으니 직접 편집 + 에러 표시.
                EditorGUILayout.PropertyField(_key);
                EditorGUILayout.HelpBox($"{_key.stringValue} 는 {EffectiveTableName} 테이블에 없는 Key 입니다.", MessageType.Error);
                return;
            }

            int next = EditorGUILayout.Popup("Key", index, _keyOptions);
            if (next != index) _key.stringValue = next == 0 ? string.Empty : _keys[next - 1];
        }

        private void DrawPreview()
        {
            if (_tableObject == null || string.IsNullOrEmpty(_key.stringValue)) return;

            // 창에서 테이블을 편집했을 수 있으므로 매번 최신 값을 읽는다.
            _tableObject.Update();

            var entry = LocalizationEditorUtility.FindEntry(_tableObject, _key.stringValue);
            if (entry == null) return;

            var languages = entry.FindPropertyRelative("Languages");

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Preview", EditorStyles.miniBoldLabel);

                using (new EditorGUI.DisabledScope(true))
                {
                    for (int i = 0; i < languages.arraySize; i++)
                    {
                        var element = languages.GetArrayElementAtIndex(i);
                        var label = new GUIContent(element.FindPropertyRelative("Language").stringValue);

                        EditorGUILayout.PropertyField(element.FindPropertyRelative(ValueFieldName), label);
                    }
                }
            }
        }

        private void Reload()
        {
            _tables = LocalizationEditorUtility.FindTables<TTable>();

            _tableNames = new string[_tables.Length];
            for (int i = 0; i < _tables.Length; i++) _tableNames[i] = _tables[i].name;

            ReloadKeys();
        }

        private void ReloadKeys()
        {
            _table = LocalizationEditorUtility.FindTable<TTable>(EffectiveTableName);
            _tableObject = _table != null ? new SerializedObject(_table) : null;

            LocalizationEditorUtility.ReadKeys(_tableObject, _keys);

            _keyOptions = new string[_keys.Count + 1];
            _keyOptions[0] = EmptyKeyLabel;
            for (int i = 0; i < _keys.Count; i++) _keyOptions[i + 1] = _keys[i];
        }
    }
}
