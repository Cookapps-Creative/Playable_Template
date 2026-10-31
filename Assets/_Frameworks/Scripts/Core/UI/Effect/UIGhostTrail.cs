using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 잔상(모션 블러) - 대상이 빠르게 움직일 때 뒤에 검은 실루엣 사본들이 시차를 두고 따라온다.
    /// 잔상 오브젝트는 프리팹에 미리 놓아둔 사본(대상과 같은 앵커·크기)을 쓴다. 런타임 생성 없음.
    /// Play() 로 켜고 Stop() 으로 끄면 남은 잔상이 부드럽게 사라진다.
    /// </summary>
    public class UIGhostTrail : MonoBehaviour
    {
        private const int HISTORY_SIZE = 64;

        [Tooltip("따라갈 대상 (anchoredPosition 을 추적한다). 잔상은 같은 부모 좌표계에 있어야 한다")]
        [SerializeField] private RectTransform _source;
        [Tooltip("잔상 사본들의 루트 (대상과 같은 앵커·피벗). 순서대로 대상에 가까운 것부터")]
        [SerializeField] private RectTransform[] _ghostRoots;
        [Tooltip("잔상 사본들의 그래픽 (색·알파 적용 대상). _ghostRoots 와 같은 순서")]
        [SerializeField] private Graphic[] _ghostGraphics;

        [Header("잔상")]
        [Tooltip("잔상 사이 시간 간격(초). 클수록 잔상이 멀리 떨어진다")]
        [SerializeField] private float _lagStep = 0.035f;
        [Tooltip("잔상 색 (실루엣이면 검정)")]
        [SerializeField] private Color _color = Color.black;
        [Tooltip("첫 잔상의 알파. 뒤로 갈수록 _alphaFalloff 배씩 줄어든다")]
        [Range(0f, 1f)]
        [SerializeField] private float _alpha = 0.55f;
        [Range(0f, 1f)]
        [SerializeField] private float _alphaFalloff = 0.6f;
        [Tooltip("이동 방향으로 늘어나는 정도 (0 = 안 늘어남). 속도 1000px/s 일 때 이 값만큼 가로 배율이 더해진다")]
        [SerializeField] private float _stretch = 0.35f;
        [Tooltip("Stop 이후 잔상이 사라지는 시간(초)")]
        [SerializeField] private float _fadeOutTime = 0.25f;

        [Tooltip("게임 정지(timeScale 0) 중에도 움직이게 할지 - 엔드카드는 켜 둘 것")]
        [SerializeField] private bool _useUnscaledTime = true;

        private readonly float[] _historyTime = new float[HISTORY_SIZE];
        private readonly Vector2[] _historyPos = new Vector2[HISTORY_SIZE];
        private int _historyCount;
        private int _historyHead;
        private float _clock;
        private bool _isPlaying;
        private float _fadeLeft;
        private Vector3[] _ghostBaseScales;

        private void Awake()
        {
            CacheBaseScales();
            HideAll();
        }

        /// <summary>추적 시작. 잔상들이 대상 위치에서 시작해 뒤따라온다</summary>
        public void Play()
        {
            _historyCount = 0;
            _historyHead = 0;
            _clock = 0f;
            _fadeLeft = 0f;
            _isPlaying = true;
            PushSample(_source.anchoredPosition);
            for (int i = 0; i < _ghostRoots.Length; i++)
                _ghostRoots[i].gameObject.SetActive(true);
        }

        /// <summary>추적 종료. 남은 잔상은 _fadeOutTime 동안 대상 위치로 모이며 사라진다</summary>
        public void Stop()
        {
            if (!_isPlaying) return;
            _isPlaying = false;
            _fadeLeft = _fadeOutTime;
        }

        private void Update()
        {
            if (!_isPlaying && _fadeLeft <= 0f) return;

            float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            dt = Mathf.Min(dt, 0.1f);
            _clock += dt;

            if (_isPlaying)
            {
                PushSample(_source.anchoredPosition);
                UpdateGhosts(1f);
                return;
            }

            _fadeLeft -= dt;
            float k = Mathf.Clamp01(_fadeLeft / _fadeOutTime);
            UpdateGhosts(k);
            if (_fadeLeft <= 0f)
                HideAll();
        }

        private void UpdateGhosts(float fade)
        {
            Vector2 speedVec = EstimateVelocity();
            float speed = speedVec.magnitude;
            float alpha = _alpha;

            for (int i = 0; i < _ghostRoots.Length; i++)
            {
                float lag = _lagStep * (i + 1);
                Vector2 pos = SampleAt(_clock - lag);
                // 멈추는 중이면 대상 쪽으로 모인다
                if (!_isPlaying)
                    pos = Vector2.Lerp(_source.anchoredPosition, pos, fade);
                _ghostRoots[i].anchoredPosition = pos;

                Vector3 scale = _ghostBaseScales[i];
                scale.x *= 1f + _stretch * (speed / 1000f) * fade;
                _ghostRoots[i].localScale = scale;

                var c = _color;
                c.a = alpha * fade;
                _ghostGraphics[i].color = c;
                alpha *= _alphaFalloff;
            }
        }

        private void PushSample(Vector2 pos)
        {
            _historyTime[_historyHead] = _clock;
            _historyPos[_historyHead] = pos;
            _historyHead = (_historyHead + 1) % HISTORY_SIZE;
            if (_historyCount < HISTORY_SIZE) _historyCount++;
        }

        // 과거 시각 t 의 위치를 샘플 사이 보간으로 구한다 (기록보다 오래된 시각은 가장 오래된 샘플)
        private Vector2 SampleAt(float t)
        {
            if (_historyCount == 0) return _source.anchoredPosition;

            int newest = (_historyHead - 1 + HISTORY_SIZE) % HISTORY_SIZE;
            int oldest = (_historyHead - _historyCount + HISTORY_SIZE) % HISTORY_SIZE;
            if (t <= _historyTime[oldest]) return _historyPos[oldest];
            if (t >= _historyTime[newest]) return _historyPos[newest];

            int idx = newest;
            for (int n = 1; n < _historyCount; n++)
            {
                int prev = (idx - 1 + HISTORY_SIZE) % HISTORY_SIZE;
                if (_historyTime[prev] <= t)
                {
                    float span = _historyTime[idx] - _historyTime[prev];
                    float u = span > 0f ? (t - _historyTime[prev]) / span : 1f;
                    return Vector2.Lerp(_historyPos[prev], _historyPos[idx], u);
                }
                idx = prev;
            }
            return _historyPos[oldest];
        }

        private Vector2 EstimateVelocity()
        {
            if (_historyCount < 2) return Vector2.zero;
            int newest = (_historyHead - 1 + HISTORY_SIZE) % HISTORY_SIZE;
            int prev = (newest - 1 + HISTORY_SIZE) % HISTORY_SIZE;
            float span = _historyTime[newest] - _historyTime[prev];
            return span > 0f ? (_historyPos[newest] - _historyPos[prev]) / span : Vector2.zero;
        }

        private void CacheBaseScales()
        {
            _ghostBaseScales = new Vector3[_ghostRoots.Length];
            for (int i = 0; i < _ghostRoots.Length; i++)
                _ghostBaseScales[i] = _ghostRoots[i].localScale;
        }

        private void HideAll()
        {
            for (int i = 0; i < _ghostRoots.Length; i++)
            {
                _ghostRoots[i].localScale = _ghostBaseScales[i];
                _ghostRoots[i].gameObject.SetActive(false);
            }
        }
    }
}
