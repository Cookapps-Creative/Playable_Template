using UnityEngine;
using Playworks;
using Utils;

namespace Core.Localization
{
    /// <summary>
    /// LocalizationConfig.TargetLanguage (Local인 경우 디바이스 언어)를 정규 언어 코드로 해석해
    /// 전역 <see cref="CurrentLanguage"/> 에 보관하는 매니저.
    ///
    /// 폰트는 단일 TMP_FontAsset + 폴백 체인으로 모든 언어를 커버하며, 각 TMP 컴포넌트에 에디터에서 직접 지정한다.
    /// 따라서 이 매니저는 폰트를 관리하지 않고 "어떤 언어인가"만 해석한다.
    /// 실제 문자열 치환읜 <see cref="LocalString"/> / <see cref="LocalizedTextTMP"/> 가 CurrentLanguage 를 참조해 수행한다.
    /// </summary>
    public class LocalizationManager : SingletonBehaviour<LocalizationManager>
    {
        // 정규 언어 코드. LocalString 테이블의 Languages[].Language 값도 반드시 이 코드와 일치해야 한다.
        private const string Ko = "ko";
        private const string En = "en";
        private const string Jp = "jp";
        private const string Tw = "tw";


        private static string _currentLanguage;

        /// <summary>
        /// 현재 언어 코드 (광고 수명 동안 불변). 첫 조회 시 ConfigManager 의 LocalizationConfig 에서 해석한다.
        /// Luna 빌드는 [DefaultExecutionOrder] 를 지원하지 않아 Awake 순서에 기댈 수 없으므로,
        /// 모든 Awake 가 끝난 뒤(LocalizedTextTMP/LocalizedUIImage 의 Start 등)에 처음 읽히도록 지연 해석한다.
        /// </summary>
        public static string CurrentLanguage
        {
            get
            {
                if (_currentLanguage == null)
                    _currentLanguage = ResolveLanguage();

                return _currentLanguage ?? En;
            }
        }

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[LocalizationManager::Awake]");

            // 도메인 리로드 없이 플레이 모드에 재진입하는 경우를 위해 초기화 (값은 첫 조회 때 해석)
            _currentLanguage = null;
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[LocalizationManager::OnDestroy]");
        }

        #endregion

        /// <summary>기본 테이블(LocalString.DefaultTableName)에서 조회.</summary>
        public string Get(string key)
        {
            return Get(LocalString.DefaultTableName, key);
        }

        /// <summary>지정한 문자열 테이블에서 조회. tableName 이 비어 있으면 기본 테이블을 쓴다.</summary>
        public string Get(string tableName, string key)
        {
            var table = ResolveTable<LocalString>(LocalString.GetResourcePath(tableName));
            if (table == null) return string.Empty;   // ResolveTable / ResourceManager 가 이미 에러를 남긴다.

            return table.Get(key);
        }

        /// <summary>기본 스프라이트 테이블(LocalSprite.DefaultTableName)에서 조회.</summary>
        public Sprite GetSprite(string key)
        {
            return GetSprite(LocalSprite.DefaultTableName, key);
        }

        /// <summary>지정한 스프라이트 테이블에서 조회. tableName 이 비어 있으면 기본 테이블을 쓴다.</summary>
        public Sprite GetSprite(string tableName, string key)
        {
            var table = ResolveTable<LocalSprite>(LocalSprite.GetResourcePath(tableName));
            if (table == null) return null;

            return table.Get(key);
        }

        // 테이블은 Resources 하위 고정 폴더에서 로드한다 (캐시는 ResourceManager 가 경로 단위로 관리).
        // 첫 호출은 LocalizedTextTMP/LocalizedUIImage 의 Start 시점이라 모든 매니저의 Awake 가 끝난 뒤다 (ResourceManager 등록 보장).
        private static T ResolveTable<T>(string path) where T : ScriptableObject
        {
            var resources = Singletons.Get<ResourceManager>();
            if (resources == null)
            {
                Log.Error("[LocalizationManager::ResolveTable] ResourceManager not found.");
                return null;
            }

            return resources.Load<T>(path);
        }

        // 에디터(LocalStringEditor)에서 테이블 열 구성에도 사용하므로 public.
        public static string ToCode(GlobalEnums.Language language)
        {
            switch (language)
            {
                case GlobalEnums.Language.Korean: return Ko;
                case GlobalEnums.Language.English: return En;
                case GlobalEnums.Language.Japanese: return Jp;
                case GlobalEnums.Language.Taiwanese: return Tw;
                default: return Ko;
            }
        }

        // 해석할 수 없으면(설정 매니저가 아직 없음) null — 캐시하지 않고 다음 조회에서 다시 시도한다
        private static string ResolveLanguage()
        {
            ConfigManager manager;
            if (!Singletons.TryGet(out manager))
            {
                Log.Error("[LocalizationManager::ResolveLanguage] ConfigManager not ready. Fallback to 'en'.");
                return null;
            }

            var config = manager.Get<LocalizationConfig>();
            var target = config != null ? config.TargetLanguage : GlobalEnums.Language.Local;
            if (target != GlobalEnums.Language.Local)
            {
                // 명시 지정: enum 을 그대로 정규 코드로 매핑 (디바이스 코드 정규화 경로를 타지 않음).
                return ToCode(target);
            }

            // Local : 디바이스 언어를 따라간다. API는 Luna 에서만 동작하므로 Unity 빌드는 기본값을 사용.
#if UNITY_LUNA
            return NormalizeDeviceCode(Luna.Unity.Playable.GetPreferredLanguage());
#else
            return Ko;
#endif
        }

        private static string NormalizeDeviceCode(string raw)
        {
            var code = (raw ?? string.Empty).ToLower();

            if (code.StartsWith("en")) return En;
            if (code.StartsWith("ko")) return Ko;
            if (code.StartsWith("ja")) return Jp;
            if (code.StartsWith("zh")) return Tw;

            return En;      // 미지원 언어 fallback
        }
    }
}
