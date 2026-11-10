using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// UI 숨쉬기 - 크기가 95~100%를 연속 코사인 곡선으로 오간다 (끊김 없음).
    /// CTA 버튼(PLAY NOW / Try Again)용. 등장 연출이 끝난 뒤 시작하도록 지연 설정.
    /// 스트로크 등 같이 숨쉬어야 하는 오브젝트는 _alsoScale 에 연결.
    /// 전부 코드 구동, unscaled time - 게임 정지 중에도 재생.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIBreath : MonoBehaviour
    {
        [Tooltip("최소 크기 배율 (0.95 = 95%)")]
        [SerializeField, Range(0.8f, 1f)] private float _minScale = 0.95f;
        [Tooltip("최대 크기 배율 (1.1 = 110%). 1이면 100%를 위쪽 끝으로 숨쉰다")]
        [SerializeField, Range(1f, 1.3f)] private float _maxScale = 1f;
        [Tooltip("한 방향(줄어들기/커지기)에 걸리는 시간(초)")]
        [SerializeField] private float _halfTime = 0.9f;
        [Tooltip("켜진 뒤 숨쉬기 시작까지 대기(초) - 등장 팝이 끝난 뒤로 맞출 것")]
        [SerializeField] private float _startDelay = 0f;
        [Tooltip("같이 숨쉴 오브젝트 (버튼 스트로크 등)")]
        [SerializeField] private RectTransform[] _alsoScale;

        private float _clock;
        private bool _isStarted;
        private Vector3 _baseSelf;
        private Vector3[] _baseOthers;

        private void OnEnable()
        {
            _clock = 0f;
            _isStarted = false;
        }

        private void OnDisable()
        {
            // 원상 복구
            if (!_isStarted) return;

            transform.localScale = _baseSelf;
            if (_alsoScale == null || _baseOthers == null) return;

            for (int i = 0; i < _alsoScale.Length && i < _baseOthers.Length; i++)
            {
                if (_alsoScale[i] != null)
                    _alsoScale[i].localScale = _baseOthers[i];
            }
        }

        private void Update()
        {
            // unscaledDeltaTime 은 엔진이 잘라주지 않는다 - 긴 프레임 끊김 뒤 시계가 한 번에 뛰어
            // 등장 연출(트윈)이 끝나기 전에 기준 크기를 캡처하는 사고를 막기 위해 트윈과 같게 클램프
            _clock += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            if (_clock < _startDelay)
                return;

            if (!_isStarted)
                CaptureBase();

            float t = _clock - _startDelay;
            // 현재 크기(100%)에 해당하는 끝에서 기울기 0으로 출발 - 시작·반복 모두 끊김 없음
            // (_maxScale=1 이면 위쪽 끝인 100%에서, _maxScale>1 이면 아래쪽 끝인 _minScale에서 시작)
            float phase = _maxScale > 1f ? Mathf.PI : 0f;
            float k = 0.5f + 0.5f * Mathf.Cos(t * Mathf.PI / Mathf.Max(0.01f, _halfTime) + phase);
            float s = Mathf.Lerp(_minScale, _maxScale, k);
            transform.localScale = _baseSelf * s;
            if (_alsoScale == null || _baseOthers == null) return;

            for (int i = 0; i < _alsoScale.Length && i < _baseOthers.Length; i++)
            {
                if (_alsoScale[i] != null)
                    _alsoScale[i].localScale = _baseOthers[i] * s;
            }
        }

        // 시작 시점(등장 연출이 끝나 크기가 안정된 뒤)의 크기를 기준으로 삼는다
        private void CaptureBase()
        {
            _isStarted = true;
            _baseSelf = transform.localScale;
            if (_alsoScale == null) return;

            _baseOthers = new Vector3[_alsoScale.Length];
            for (int i = 0; i < _alsoScale.Length; i++)
            {
                if (_alsoScale[i] != null)
                    _baseOthers[i] = _alsoScale[i].localScale;
            }
        }
    }
}
