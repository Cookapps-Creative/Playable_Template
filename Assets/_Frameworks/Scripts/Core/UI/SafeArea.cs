using Playworks.Config;
using UnityEngine;
using UnityEngine.UI;
using Utils;

namespace Core.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        // ConfigManager 가 아직 없을 때(Awake 순서) 기본 최소 여백(%) — SafeAreaConfig 기본값과 같게
        private const float DEFAULT_PORTRAIT_TOP = 5.4f;
        private const float DEFAULT_PORTRAIT_BOTTOM = 4.2f;
        private const float DEFAULT_LANDSCAPE_SIDE = 5.4f;
        private const float DEFAULT_LANDSCAPE_BOTTOM = 5.6f;

        private RectTransform _rectTransform;
        private CanvasScaler _canvasScaler;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;
        private SafeAreaConfig _config;
        private bool _isConfigResolved;   // ConfigManager 가 등록된 뒤 한 번만 조회 (없으면 에러 로그가 매 프레임 나지 않게)

        #region LifeCycle

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvasScaler = GetComponentInParent<CanvasScaler>();
            Refresh(true);
        }

        // 모든 Awake 가 끝난 뒤 — ConfigManager 의 여백 설정을 반영해 한 번 더 (Awake 시점엔 아직 없을 수 있다)
        private void Start()
        {
            Refresh(true);
        }

        private void OnEnable()
        {
            Singletons.Get<OrientationWatcher>().Changed += OnScreenChanged;
        }

        private void OnDisable()
        {
            OrientationWatcher watcher;
            if (Singletons.TryGet(out watcher))
                watcher.Changed -= OnScreenChanged;
        }

        #endregion

        // 화면 폴링은 OrientationWatcher 한 곳만 한다
        private void OnScreenChanged()
        {
            Refresh(false);
        }

        private void Refresh(bool isForced)
        {
            var currentScreenSize = new Vector2Int(Screen.width, Screen.height);
            // 최소화·초기화 중 등 화면 크기가 0이면 앵커 계산 시 0으로 나누게 되므로 건너뜀
            if (currentScreenSize.x <= 0 || currentScreenSize.y <= 0)
                return;

            Rect currentSafeArea = ResolveSafeArea();
            if (!isForced && currentScreenSize == _lastScreenSize && currentSafeArea == _lastSafeArea)
                return;

            _lastScreenSize = currentScreenSize;
            _lastSafeArea = currentSafeArea;
            ApplySafeArea(currentSafeArea);
            UpdateCanvasScalerMatch();
        }

        /// <summary>
        /// 광고 매체(웹뷰·iframe)는 노치·둥근 모서리를 safeArea 로 알려주지 않을 때가 많다 —
        /// 기기가 준 safeArea 와 대시보드 최소 여백 중 더 안쪽을 쓴다
        /// </summary>
        private Rect ResolveSafeArea()
        {
            Rect safe = Screen.safeArea;
            float width = Screen.width;
            float height = Screen.height;
            SafeAreaConfig config = ResolveConfig();
            bool portrait = width < height;

            float top = 0f, bottom, side = 0f;
            if (portrait)
            {
                top = height * (config != null ? config.PortraitTopMargin : DEFAULT_PORTRAIT_TOP) * 0.01f;
                bottom = height * (config != null ? config.PortraitBottomMargin : DEFAULT_PORTRAIT_BOTTOM) * 0.01f;
            }
            else
            {
                side = width * (config != null ? config.LandscapeSideMargin : DEFAULT_LANDSCAPE_SIDE) * 0.01f;
                bottom = height * (config != null ? config.LandscapeBottomMargin : DEFAULT_LANDSCAPE_BOTTOM) * 0.01f;
            }

            float xMin = Mathf.Max(safe.xMin, side);
            float xMax = Mathf.Min(safe.xMax, width - side);
            float yMin = Mathf.Max(safe.yMin, bottom);
            float yMax = Mathf.Min(safe.yMax, height - top);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // Awake 에서도 불리므로 TryGet — 매니저가 아직 없으면 null(기본 상수 사용)이고 다음 프레임에 다시 시도한다.
        // 매니저가 있으면 결과를 캐시한다 (없는 설정은 Get 이 에러를 한 번만 남긴다)
        private SafeAreaConfig ResolveConfig()
        {
            if (_isConfigResolved) return _config;

            ConfigManager manager;
            if (!Singletons.TryGet(out manager)) return null;

            _config = manager.Get<SafeAreaConfig>();
            _isConfigResolved = true;
            return _config;
        }

        private void ApplySafeArea(Rect safeArea)
        {
            Vector2 safeAreaBottomLeftPos = safeArea.position;
            Vector2 safeAreaTopRightPos = safeAreaBottomLeftPos + safeArea.size;

            Vector2 anchorMin = Vector2.zero;
            anchorMin.x = safeAreaBottomLeftPos.x / Screen.width;
            anchorMin.y = safeAreaBottomLeftPos.y / Screen.height;

            Vector2 anchorMax = Vector2.one;
            anchorMax.x = safeAreaTopRightPos.x / Screen.width;
            anchorMax.y = safeAreaTopRightPos.y / Screen.height;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;

            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        private void UpdateCanvasScalerMatch()
        {
            if (_canvasScaler == null)
            {
                Log.Error($"[SafeArea::UpdateCanvasScalerMatch] canvasScaler is null.");
                return;
            }

            float aspectRatio = (float)Screen.width / Screen.height;
            float referenceAspectRatio = _canvasScaler.referenceResolution.x / _canvasScaler.referenceResolution.y;
            // 1080 / 1920 = 0.5625

            // 레퍼런스보다 더 세로로 길면 (좁으면) Width 기준으로 맞춤
            if (aspectRatio < referenceAspectRatio)
            {
                // 세로로 더 긴 화면 (폴드 접힌 상태: 1080x2640 = 0.409) -> Width 기준
                _canvasScaler.matchWidthOrHeight = 0f;
            }

            else
            {
                // 레퍼런스와 비슷하거나 가로로 긴 화면 -> Height 기준
                _canvasScaler.matchWidthOrHeight = 1f;
            }
        }
    }
}
