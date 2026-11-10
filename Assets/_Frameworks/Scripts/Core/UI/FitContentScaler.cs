using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 부모 RectTransform 에 맞춰 자기 자신을 uniform localScale 로 fit.
    /// sizeDelta 는 _referenceSize 로 고정해 자식들의 앵커/로컬 좌표/크기가 전혀 변하지 않는다.
    /// AspectRatioFitter 는 rect 를 바꿔서 stretch 앵커가 아닌 자식(고정 크기) 이 튀어나오는데,
    /// 이 컴포넌트는 scale 만 건드려서 자식 고정 크기도 비율대로 함께 축소/확대된다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public class FitContentScaler : UIBehaviour
    {
        [SerializeField] private Vector2 _referenceSize = new Vector2(1080f, 768f);

        private RectTransform _rectTransform;
        private Vector2 _appliedParentSize = new Vector2(-1f, -1f);   // 마지막으로 적용한 부모 크기 — 같으면 건너뛴다
        private bool _isApplying;                                      // sizeDelta 변경이 OnRectTransformDimensionsChange 로 되돌아오는 재진입 방지

        protected override void Awake()
        {
            base.Awake();
            _rectTransform = (RectTransform)transform;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply(true);
        }

        protected override void Start()
        {
            // OnEnable 시점엔 캔버스 레이아웃이 아직이라 parent.rect 가 0 일 수 있어 Start 에서 한 번 더 적용.
            base.Start();
            Apply(true);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Apply(false);
        }

        // 부모 크기 비교만 매 프레임 한다 — 실제 적용(레이아웃 리빌드 포함)은 바뀐 프레임에만
        private void LateUpdate()
        {
            Apply(false);
        }

        private void Apply(bool isForced)
        {
            if (_isApplying) return;
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;
            var parent = _rectTransform.parent as RectTransform;
            if (parent == null || _referenceSize.x <= 0f || _referenceSize.y <= 0f) return;

            Vector2 parentSize = parent.rect.size;
            if (!isForced && parentSize == _appliedParentSize) return;

            _isApplying = true;
            _rectTransform.anchorMin = _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _rectTransform.anchoredPosition = Vector2.zero;
            _rectTransform.sizeDelta = _referenceSize;

            float sx = parent.rect.width / _referenceSize.x;
            float sy = parent.rect.height / _referenceSize.y;
            float s = Mathf.Min(sx, sy);
            if (s > 0f)
            {
                _rectTransform.localScale = new Vector3(s, s, 1f);
                _appliedParentSize = parentSize;

                // 자식 stretch 앵커들이 첫 프레임에 잘못된 부모 rect 기준으로 캐시되는 걸 방지.
                LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
            }
            _isApplying = false;
        }
    }
}
