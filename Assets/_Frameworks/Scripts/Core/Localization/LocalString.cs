using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Core.Localization
{
    // 한 언어에 대한 (언어 코드, 문자열) 쌍. 언어 코드는 LocalizationManager 의 정규 코드(ko/en)와 일치해야 한다.
    [Serializable]
    public class LocalStringWrapper
    {
        public string Language;
        public string Content;
    }

    /// <summary>
    /// 모든 UI 문구를 Key → 언어별 문자열로 모아두는 단일 로컬라이제이션 테이블 (Unity Localization 의 String Table 유사).
    ///
    /// 컴포넌트는 이 에셋을 직접 참조하지 않고 LocalizationManager 를 통해 Key 로 조회한다.
    /// 런타임에 Key→Entry Dictionary 로 1회 빌드되어 O(1) 조회하며, 인자로 받은 언어 코드에 맞는 Content 를 반환한다.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "Localization/LocalizationTable")]
    public class LocalString : ScriptableObject
    {
        // 테이블들이 놓이는 Resources 하위 폴더. 런타임(ResourceManager)과 에디터가 같은 에셋을 보도록 이 상수로 맞춘다.
        public const string ResourceFolder = "Localization";

        // 테이블 이름을 지정하지 않은 컴포넌트가 사용할 기본 테이블.
        public const string DefaultTableName = "LocalizationTable";

        public static string GetResourcePath(string tableName)
        {
            return $"{ResourceFolder}/{(string.IsNullOrEmpty(tableName) ? DefaultTableName : tableName)}";
        }

        [Serializable]
        public class Entry
        {
            public string Key;
            public LocalStringWrapper[] Languages;
        }

        [SerializeField] private Entry[] _entries;

        // Key → Entry. Build() 또는 첫 Get() 호출 시 1회 구성.
        private Dictionary<string, Entry> _lookup;

        public void Build()
        {
            _lookup = new Dictionary<string, Entry>(_entries?.Length ?? 0);
            if (_entries == null) return;

            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (string.IsNullOrEmpty(entry.Key)) continue;

                _lookup[entry.Key] = entry;
            }
        }

        /// <summary>key 의 language(정규 코드 ko/en/jp/tw) 문자열. 테이블은 현재 언어를 모르므로 호출자가 넘긴다.</summary>
        public string Get(string key, string language)
        {
            if (_lookup == null) Build();

            if (!_lookup.TryGetValue(key, out var entry) || entry.Languages == null)
            {
                Log.Error($"[LocalString::Get] Key not found: '{key}'.");
                return string.Empty;
            }

            for (int i = 0; i < entry.Languages.Length; i++)
            {
                if (entry.Languages[i].Language == language)
                    return entry.Languages[i].Content;
            }

            Log.Error($"[LocalString::Get] Key '{key}' has no content for language '{language}'.");
            return string.Empty;
        }
    }
}
