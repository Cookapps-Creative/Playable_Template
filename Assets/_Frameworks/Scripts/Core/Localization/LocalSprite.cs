using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Core.Localization
{
    // 한 언어에 대한 (언어 코드, 스프라이트) 쌍. 언어 코드는 LocalizationManager 의 정규 코드(ko/en/jp/tw)와 일치해야 한다.
    [Serializable]
    public class LocalSpriteWrapper
    {
        public string Language;
        public Sprite Sprite;
    }

    /// <summary>
    /// 언어별로 갈아끼울 UI 스프라이트를 Key → 언어별 Sprite 로 모아두는 테이블 (Unity Localization 의 Asset Table 유사).
    /// 문자열 테이블 <see cref="LocalString"/> 과 같은 구조 / 같은 Resources 폴더를 쓴다.
    ///
    /// 주의: 참조된 스프라이트는 언어와 무관하게 전부 빌드에 포함된다 (플레이어블 광고 용량 제약).
    /// 글자가 박힌 이미지는 가능하면 언어 중립 이미지 + LocalizedTextTMP 로 대체할 것.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteTable", menuName = "Localization/SpriteTable")]
    public class LocalSprite : ScriptableObject
    {
        // 테이블 이름을 지정하지 않은 컴포넌트가 사용할 기본 테이블.
        public const string DefaultTableName = "SpriteTable";

        public static string GetResourcePath(string tableName)
        {
            return $"{LocalString.ResourceFolder}/{(string.IsNullOrEmpty(tableName) ? DefaultTableName : tableName)}";
        }

        [Serializable]
        public class Entry
        {
            public string Key;
            public LocalSpriteWrapper[] Languages;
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

        /// <summary>key 의 language(정규 코드) 스프라이트. 테이블은 현재 언어를 모르므로 호출자가 넘긴다.</summary>
        public Sprite Get(string key, string language)
        {
            if (_lookup == null) Build();

            if (!_lookup.TryGetValue(key, out var entry) || entry.Languages == null)
            {
                Log.Error($"[LocalSprite::Get] Key not found: '{key}'.");
                return null;
            }

            for (int i = 0; i < entry.Languages.Length; i++)
            {
                if (entry.Languages[i].Language == language)
                    return entry.Languages[i].Sprite;
            }

            Log.Error($"[LocalSprite::Get] Key '{key}' has no sprite for language '{language}'.");
            return null;
        }
    }
}
