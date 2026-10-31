using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core.Localization;

namespace Utils
{
    /// <summary>
    /// 로컬라이제이션 테이블(문자열 / 스프라이트)을 에셋을 찾아 선택하지 않고 바로 편집하는 창.
    /// 그리드 그리기는 각 테이블의 인스펙터(<see cref="LocalizationTableEditor"/>)를 그대로 호스팅해 재사용한다.
    /// </summary>
    public class LocalizationTableWindow : EditorWindow
    {
        [SerializeField] private ScriptableObject _table;

        private ScriptableObject[] _tables = Array.Empty<ScriptableObject>();
        private string[] _tableNames = Array.Empty<string>();
        private Editor _tableEditor;
        private Vector2 _scroll;

        [MenuItem("PlayableAds/Tools/Localization Table", false, 103)]
        private static void OpenStringTable()
        {
            OpenTable<LocalString>(LocalString.DefaultTableName);
        }

        [MenuItem("PlayableAds/Tools/Sprite Table", false, 104)]
        private static void OpenSpriteTable()
        {
            OpenTable<LocalSprite>(LocalSprite.DefaultTableName);
        }

        // 기본 테이블을 띄운다. 아직 없으면 규칙 경로에 만들지 물어본다.
        private static void OpenTable<T>(string tableName) where T : ScriptableObject
        {
            var table = LocalizationEditorUtility.FindTable<T>(tableName) ?? LocalizationEditorUtility.CreateTable<T>(tableName);
            if (table != null) Open(table);
        }

        /// <summary>지정한 테이블을 띄운다. null 이면 보고 있던/기본 테이블.</summary>
        public static void Open(ScriptableObject table)
        {
            var window = GetWindow<LocalizationTableWindow>("Localization Table");
            window.minSize = new Vector2(600f, 300f);

            if (table == null) return;

            // 방금 만든 테이블도 목록에 잡히도록 먼저 갱신한 뒤 선택한다 (Reload 의 기본 테이블 복귀에 덮이지 않게).
            window.Reload();
            window.Select(table);
        }

        private void OnEnable()
        {
            Reload();
        }

        private void OnDisable()
        {
            DestroyEditor();
        }

        private void OnGUI()
        {
            DrawTableRow();

            if (_table == null)
            {
                EditorGUILayout.HelpBox($"Resources/{LocalString.ResourceFolder} 에 테이블이 없습니다. Create > Localization > LocalizationTable / SpriteTable 로 만들어 이 폴더에 두세요.", MessageType.Info);
                return;
            }

            if (_tableEditor == null) _tableEditor = Editor.CreateEditor(_table);

            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = scroll.scrollPosition;
                _tableEditor.OnInspectorGUI();
            }
        }

        private void DrawTableRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int index = Array.IndexOf(_tables, _table);
                int next = EditorGUILayout.Popup("Table", index, _tableNames);
                if (next != index && next >= 0) Select(_tables[next]);

                if (GUILayout.Button("⟳", GUILayout.Width(24f))) Reload();
            }
        }

        private void Select(ScriptableObject table)
        {
            if (_table == table) return;

            _table = table;
            DestroyEditor();   // 다음 OnGUI 에서 새 테이블로 다시 만든다.
        }

        private void Reload()
        {
            // 문자열 / 스프라이트 테이블을 한 목록에 모아 창 하나에서 전환할 수 있게 한다.
            var tables = new List<ScriptableObject>();
            tables.AddRange(LocalizationEditorUtility.FindTables<LocalString>());
            tables.AddRange(LocalizationEditorUtility.FindTables<LocalSprite>());

            _tables = tables.ToArray();
            _tableNames = new string[_tables.Length];
            for (int i = 0; i < _tables.Length; i++)
                _tableNames[i] = $"{_tables[i].name} ({(_tables[i] is LocalString ? "String" : "Sprite")})";

            // 창을 처음 열거나 보고 있던 테이블이 사라진 경우 기본 문자열 테이블로 되돌린다.
            if (_table == null || Array.IndexOf(_tables, _table) < 0)
                Select(LocalizationEditorUtility.FindTable<LocalString>(LocalString.DefaultTableName));
        }

        private void DestroyEditor()
        {
            if (_tableEditor != null) DestroyImmediate(_tableEditor);
            _tableEditor = null;
        }
    }
}
