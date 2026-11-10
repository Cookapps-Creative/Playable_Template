using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 한 장짜리 반복 맥박 — 주기마다 크기가 시작 → 최고 → 끝으로, 투명도가 0 → 최대 → 0 으로 오간다. 원하면 천천히 돈다.
    /// 수명 하나짜리 파티클(빛 번짐·원 맥박)을 파티클 시뮬레이션·메시 재생성 없이 흉내 낸다.
    /// 겹쳐 보이게 하려면 같은 오브젝트를 여럿 두고 _phase 를 어긋나게 준다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public class UIPulse : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _period = 2f;     // 한 번의 길이(초)
        [SerializeField, Min(0f)] private float _phase;              // 시작을 이만큼(초) 늦춘다 — 겹치는 맥박용
        [Header("Scale")]
        [SerializeField] private float _startScale = 1f;
        [SerializeField] private float _peakScale = 1f;
        [SerializeField] private float _endScale = 1f;
        [SerializeField, Range(0f, 1f)] private float _scalePeakTime = 0.5f;   // 최고 크기 시점 (주기 비율)
        [Header("Alpha")]
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 1f;
        [SerializeField, Range(0f, 1f)] private float _alphaPeakTime = 0.5f;   // 가장 진한 시점 (주기 비율)
        [Header("Spin")]
        [SerializeField] private float _spinSpeed;                   // 도/초, 시계 방향이 양수
        [SerializeField] private bool _isUseUnscaledTime = true;

        private Graphic _graphic;
        private Vector3 _baseScale;
        private float _clock;

        #region LifeCycle

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _clock = 0f;
            Apply(-1f);
        }

        private void OnDisable()
        {
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float dt = _isUseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _clock += dt;
            float t = _clock - _phase;
            Apply(t < 0f ? -1f : Mathf.Repeat(t, _period) / _period);
            if (_spinSpeed != 0f)
                transform.Rotate(0f, 0f, -_spinSpeed * dt);
        }

        #endregion

        // t 는 주기 안의 비율 (0~1). 음수면 아직 시작 전 — 숨긴다
        private void Apply(float t)
        {
            float alpha = 0f;
            float scale = _startScale;
            if (t >= 0f)
            {
                alpha = _maxAlpha * Peak(t, _alphaPeakTime);
                scale = t < _scalePeakTime
                    ? Mathf.Lerp(_startScale, _peakScale, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(_scalePeakTime, 0.0001f)))
                    : Mathf.Lerp(_peakScale, _endScale, Mathf.SmoothStep(0f, 1f, (t - _scalePeakTime) / Mathf.Max(1f - _scalePeakTime, 0.0001f)));
            }

            transform.localScale = _baseScale * scale;
            Color color = _graphic.color;
            color.a = alpha;
            _graphic.color = color;
        }

        // 0 → 1(peak) → 0 직선
        private static float Peak(float t, float peak)
        {
            return t < peak ? t / Mathf.Max(peak, 0.0001f) : (1f - t) / Mathf.Max(1f - peak, 0.0001f);
        }
    }
}
