using UnityEngine;
using UnityEngine.UI;

namespace Core.Localization
{
    /// <summary>
    /// Image 용 로컬라이제이션 적용 컴포넌트.
    /// Key 로 LocalSprite 테이블을 조회해 CurrentLanguage 에 해당하는 스프라이트를 Image 에 반영한다.
    /// Start 시점에 1회만 적용된다 (CurrentLanguage 는 광고 수명 동안 불변).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class LocalizedUIImage : MonoBehaviour
    {
        // 같은 GameObject 의 Image ([RequireComponent] 보장). Reset/OnValidate 에서 자동 바인딩된다.
        [SerializeField] private Image _targetImage;

        // 조회할 테이블 이름 (Resources/Localization/ 하위 에셋 이름). 비우면 기본 테이블을 쓴다.
        [SerializeField] private string _tableName = LocalSprite.DefaultTableName;

        // 테이블 조회 Key. 테이블 Entry 의 Key 와 일치해야 한다.
        [SerializeField] private string _key;

        // 컴포넌트 추가 시(Reset) 및 인스펙터 변경 시(OnValidate) 같은 오브젝트의 Image 를 자동으로 채운다. (에디터 전용 콜백)
        private void Reset()
        {
            _targetImage = GetComponent<Image>();
        }

        private void OnValidate()
        {
            if (_targetImage == null) _targetImage = GetComponent<Image>();
        }

        private void Start()
        {
            // 인스펙터에 Key 가 지정된 정적 케이스만 자동 적용한다. 런타임에 키가 정해지면 SetKey() 로 반영한다.
            if (!string.IsNullOrEmpty(_key)) Apply();
        }

        /// <summary>런타임에 키가 결정되는 경우 호출. 키를 교체하고 즉시 현재 언어로 반영한다.</summary>
        public void SetKey(string key)
        {
            _key = key;
            Apply();
        }

        private void Apply()
        {
            var sprite = Singletons.Get<LocalizationManager>().GetSprite(_tableName, _key);

            // 조회 실패는 LocalSprite 가 에러로 남긴다. 여기서는 편집 시점의 스프라이트를 그대로 두어 빈 이미지가 되지 않게 한다.
            if (sprite != null) _targetImage.sprite = sprite;
        }
    }
}
