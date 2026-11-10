using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// SafeArea 안에 있어도 화면 가장자리에 붙은 변은 SafeArea 밖(노치 여백)까지 늘린다 — 화면을 덮는 어둠·배경용.
    /// 앵커가 0 인 왼쪽·아래 변, 1 인 오른쪽·위 변만 늘린다. SafeArea 까지의 조상은 모두 화면 가득(stretch)이라고 본다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaBleed : MonoBehaviour
    {
        [SerializeField] private bool _horizontalOnly;   // 위아래는 그대로 — 뒤집혀 화면 밖으로 뻗는 이미지용

        private readonly Vector3[] _safeCorners = new Vector3[4];
        private readonly Vector3[] _screenCorners = new Vector3[4];
        
        private RectTransform _rectTransform;
        private RectTransform _safeArea;
        private RectTransform _canvas;
        private Vector2 _baseOffsetMin;
        private Vector2 _baseOffsetMax;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _baseOffsetMin = _rectTransform.offsetMin;
            _baseOffsetMax = _rectTransform.offsetMax;
        }

        private void OnEnable()
        {
            var safe = GetComponentInParent<SafeArea>();
            var canvas = GetComponentInParent<Canvas>();
            _safeArea = safe != null ? (RectTransform)safe.transform : null;
            _canvas = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
            Apply();
        }

        private void LateUpdate() => Apply();   // 회전·SafeArea 변경을 따라간다

        private void Apply()
        {
            if (_safeArea == null || _canvas == null) return;
            var parent = _rectTransform.parent;
            if (parent == null) return;
            
            _safeArea.GetWorldCorners(_safeCorners);
            _canvas.GetWorldCorners(_screenCorners);
            float scale = parent.lossyScale.x;
            if (scale <= 0f) return;

            float left = (_safeCorners[0].x - _screenCorners[0].x) / scale;
            float bottom = _horizontalOnly ? 0f : (_safeCorners[0].y - _screenCorners[0].y) / scale;
            float right = (_screenCorners[2].x - _safeCorners[2].x) / scale;
            float top = _horizontalOnly ? 0f : (_screenCorners[2].y - _safeCorners[2].y) / scale;

            var aMin = _rectTransform.anchorMin;
            var aMax = _rectTransform.anchorMax;
            Vector2 offsetMin = _baseOffsetMin - new Vector2(aMin.x <= 0f ? left : 0f, aMin.y <= 0f ? bottom : 0f);
            Vector2 offsetMax = _baseOffsetMax + new Vector2(aMax.x >= 1f ? right : 0f, aMax.y >= 1f ? top : 0f);
            
            if (_rectTransform.offsetMin != offsetMin)
                _rectTransform.offsetMin = offsetMin;
            if (_rectTransform.offsetMax != offsetMax)
                _rectTransform.offsetMax = offsetMax;
        }
    }
}
