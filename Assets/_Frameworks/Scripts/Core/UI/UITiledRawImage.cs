using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// RawImage로 텍스터를 반복해 깔음
    /// Luna의 Image(Tiled)는 반복없이 늘려 그리므로 대신 해당 컴포넌트 사용
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class UITiledRawImage : MonoBehaviour
    {
        [SerializeField] private Vector2 _tileSize = new Vector2(100f, 100f);

        private RawImage _rawImage;
        private RectTransform _rectTransform;
        private Vector2 _lastSize;
        
        #region LifeCycle

        private void Awake()
        {
            _rawImage = GetComponent<RawImage>();
            _rectTransform = (RectTransform)transform;
        }

        private void OnEnable()
        {
            _lastSize = Vector2.zero;
            Refresh();
        }

        private void LateUpdate() => Refresh();

        #endregion

        private void Refresh()
        {
            Vector2 size = _rectTransform.rect.size;
            if (size == _lastSize || _tileSize.x <= 0f || _tileSize.y <= 0f)
                return;

            _lastSize = size;
            _rawImage.uvRect = new Rect(0f, 0f, size.x / _tileSize.x, size.y / _tileSize.y);
        }
    }
}


