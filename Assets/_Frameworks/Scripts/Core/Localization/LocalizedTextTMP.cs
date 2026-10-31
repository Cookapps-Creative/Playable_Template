using TMPro;
using UnityEngine;

namespace Core.Localization
{
    /// <summary>
    /// TextMeshProUGUI 용 로컬라이제이션 적용 컴포넌트.
    /// Key 로 LocalizationManager 의 단일 테이블을 조회해 CurrentLanguage 에 해당하는 문자열을 TMP_Text 에 반영한다.
    /// 폰트는 단일 TMP_FontAsset + 폴백 체인으로 전 언어를 커버하며 에디터에서 직접 지정하므로, 이 컴포넌트는 폰트를 건드리지 않는다.
    /// Start 시점에 1회만 적용된다 (CurrentLanguage 는 광고 수명 동안 불변).
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedTextTMP : MonoBehaviour
    {
        // 같은 GameObject 의 TextMeshProUGUI ([RequireComponent] 보장). Reset/OnValidate 에서 자동 바인딩된다.
        [SerializeField] private TextMeshProUGUI _targetText;

        // 조회할 테이블 이름 (Resources/Localization/ 하위 에셋 이름). 비우면 기본 테이블을 쓴다.
        [SerializeField] private string _tableName = LocalString.DefaultTableName;

        // 테이블 조회 Key. 테이블 Entry 의 Key 와 일치해야 한다.
        [SerializeField] private string _key;

        // 컴포넌트 추가 시(Reset) 및 인스펙터 변경 시(OnValidate) 같은 오브젝트의 TMP 를 자동으로 채운다. (에디터 전용 콜백)
        private void Reset()
        {
            _targetText = GetComponent<TextMeshProUGUI>();
        }

        private void OnValidate()
        {
            if (_targetText == null) _targetText = GetComponent<TextMeshProUGUI>();
        }

        // Start 는 모든 Awake 이후 1회 실행된다 — CurrentLanguage 는 첫 조회 시 해석되고 광고 수명 동안 불변이므로 한 번이면 충분하다.
        private void Start()
        {
            // 인스펙터에 Key 가 지정된 정적 케이스만 자동 적용한다.
            // 런타임에 키가 정해지는 케이스(예: UpgradeOption)는 Key 를 비워두고 SetKey() 로 반영한다.
            if (!string.IsNullOrEmpty(_key)) Apply();
        }

        /// <summary>
        /// 런타임에 키가 결정되는 경우(예: UpgradeOption) 호출. 키를 교체하고 즉시 현재 언어로 반영한다.
        /// </summary>
        public void SetKey(string key)
        {
            _key = key;
            Apply();
        }

        private void Apply()
        {
            _targetText.text = Singletons.Get<LocalizationManager>().Get(_tableName, _key);
        }
    }
}
