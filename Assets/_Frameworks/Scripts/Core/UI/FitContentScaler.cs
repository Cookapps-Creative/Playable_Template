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

        protected override void Awake()
        {
            base.Awake();
            _rectTransform = (RectTransform)transform;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void Start()
        {
            // OnEnable 시점엔 캔버스 레이아웃이 아직이라 parent.rect 가 0 일 수 있어 Start 에서 한 번 더 적용.
            base.Start();
            Apply();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;
            var parent = _rectTransform.parent as RectTransform;
            if (parent == null || _referenceSize.x <= 0f || _referenceSize.y <= 0f) return;

            _rectTransform.anchorMin = _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _rectTransform.anchoredPosition = Vector2.zero;
            _rectTransform.sizeDelta = _referenceSize;

            float sx = parent.rect.width / _referenceSize.x;
            float sy = parent.rect.height / _referenceSize.y;
            float s = Mathf.Min(sx, sy);
            if (s <= 0f) return;
            _rectTransform.localScale = new Vector3(s, s, 1f);

            // 자식 stretch 앵커들이 첫 프레임에 잘못된 부모 rect 기준으로 캐시되는 걸 방지.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
        }
    }
}
