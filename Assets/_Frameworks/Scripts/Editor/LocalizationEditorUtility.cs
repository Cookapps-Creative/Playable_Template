using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core.Localization;

namespace Utils
{
    /// <summary>
    /// 로컬라이제이션 에디터들이 공유하는 테이블 조회 헬퍼. 문자열 테이블(LocalString)과 스프라이트 테이블(LocalSprite) 모두에 쓴다.
    /// _entries 는 private 이므로 SerializedObject 로 읽는다 (에디터 편의를 위해 런타임 API 를 늘리지 않는다).
    /// </summary>
    internal static class LocalizationEditorUtility
    {
        // 테이블 에셋이 놓이는 프로젝트 경로. Resources 하위 경로는 LocalString.ResourceFolder 와 맞춘다.
        private const string TableFolder = "Assets/_Frameworks/Resources/" + LocalString.ResourceFolder;

        // 런타임(LocalizationManager)이 로드하는 것과 정확히 같은 에셋을 반환한다.
        public static T FindTable<T>(string tableName) where T : ScriptableObject
        {
            return Resources.Load<T>($"{LocalString.ResourceFolder}/{tableName}");
        }

        /// <summary>테이블 에셋을 규칙 경로에 새로 만든다. 사용자가 취소하면 null.</summary>
        public static T CreateTable<T>(string tableName) where T : ScriptableObject
        {
            var path = $"{TableFolder}/{tableName}.asset";

            if (!EditorUtility.DisplayDialog("테이블 생성", $"{path}\n테이블이 없습니다. 새로 만들까요?", "생성", "취소"))
                return null;

            if (!AssetDatabase.IsValidFolder(TableFolder))
                AssetDatabase.CreateFolder("Assets/_Frameworks/Resources", LocalString.ResourceFolder);

            var table = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(table, path);
            AssetDatabase.SaveAssets();

            return table;
        }

        /// <summary>Resources/Localization 하위의 해당 타입 테이블 전체(이름순). 런타임이 조회할 수 있는 후보다.</summary>
        public static T[] FindTables<T>() where T : ScriptableObject
        {
            var tables = Resources.LoadAll<T>(LocalString.ResourceFolder);
            Array.Sort(tables, (a, b) => string.CompareOrdinal(a.name, b.name));

            return tables;
        }

        /// <summary>테이블의 Key 목록을 순서대로 읽는다. 중복 Key 는 런타임 Build() 와 같은 규칙으로 첫 항목만 남긴다.</summary>
        public static void ReadKeys(SerializedObject tableObject, List<string> keys)
        {
            keys.Clear();
            if (tableObject == null) return;

            var entries = tableObject.FindProperty("_entries");

            for (int i = 0; i < entries.arraySize; i++)
            {
                var key = entries.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue;
                if (string.IsNullOrEmpty(key) || keys.Contains(key)) continue;

                keys.Add(key);
            }
        }

        /// <summary>Key 에 해당하는 Entry 를 반환한다. 없으면 null.</summary>
        public static SerializedProperty FindEntry(SerializedObject tableObject, string key)
        {
            if (tableObject == null || string.IsNullOrEmpty(key)) return null;

            var entries = tableObject.FindProperty("_entries");

            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("Key").stringValue == key) return entry;
            }

            return null;
        }
    }
}
