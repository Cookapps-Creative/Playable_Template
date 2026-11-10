using System;

namespace Core.Tweening
{
    /// <summary>
    /// 단일 애니메이션 단위. TweenManager 또는 TweenSequence에 의해 구동됨.
    /// 직접 생성보다는 확장 메서드(DOScale, DOFade 등) 사용 권장.
    /// </summary>
    public class Tween : ITweenable
    {
        private readonly float _duration;
        private float _elapsed;
        private float _delay;
        private float _delayElapsed;
        private readonly Action<float> _setter;  // eased t [0,1] 수신 (overshoot 허용)
        private Action _onComplete;
        private Ease _ease = Ease.Linear;
        private bool _loop;
        private bool _pingPong;
        private bool _isKilled;
        private bool _useUnscaledTime; 

        internal float Duration => _duration;
        internal float Delay => _delay;
        internal bool IsRepeating => _loop || _pingPong;
        public bool IsComplete { get; private set; }
        public bool IsKilled => _isKilled;
        public bool UseUnscaledTime => _useUnscaledTime;

        /// <param name="duration">재생 시간 (초)</param>
        /// <param name="setter">eased t(0~1)를 받아 값을 적용하는 콜백</param>
        public Tween(float duration, Action<float> setter)
        {
            _duration = duration;
            _setter = setter;
        }

        public Tween SetDelay(float delay)
        {
            _delay = delay;
            return this;
        }

        public Tween SetEase(Ease ease)
        {
            _ease = ease;
            return this;
        }

        public Tween SetUnscaledTime(bool useUnscaledTime)
        {
            _useUnscaledTime = useUnscaledTime;
            return this;
        }

        public Tween OnComplete(Action callback)
        {
            _onComplete += callback;
            return this;
        }

        /// <summary>무한 반복. PingPong과 함께 사용 불가.</summary>
        public Tween SetLoop(bool loop)
        {
            _loop = loop;
            return this;
        }

        /// <summary>0→1→0→1 무한 반복.</summary>
        public Tween SetPingPong(bool pingPong)
        {
            _pingPong = pingPong;
            return this;
        }

        public void Kill()
        {
            _isKilled = true;
        }

        public void Tick(float deltaTime)
        {
            if (_isKilled || IsComplete) return;

            if (_delayElapsed < _delay)
            {
                _delayElapsed += deltaTime;
                return;
            }

            _elapsed += deltaTime;

            if (_duration <= 0f)
            {
                Apply(1f);
                IsComplete = true;
                _onComplete?.Invoke();
                return;
            }

            float t = _elapsed / _duration;

            if (_pingPong)
            {
                float wrapped = t % 2f;
                Apply(wrapped <= 1f ? wrapped : 2f - wrapped);
            }
            else if (_loop)
            {
                Apply(t % 1f);
            }
            else
            {
                Apply(t < 1f ? t : 1f);

                if (t >= 1f)
                {
                    IsComplete = true;
                    _onComplete?.Invoke();
                }
            }
        }

        /// <summary>
        /// TweenSequence 전용: 정규화된 시간(0~1)으로 직접 값을 적용.
        /// 이 메서드 사용 시 자체 elapsed는 무시됨.
        /// </summary>
        internal void ApplyNormalized(float normalizedTime)
        {
            Apply(normalizedTime < 0f ? 0f : (normalizedTime > 1f ? 1f : normalizedTime));
        }

        /// <summary>TweenSequence 전용: 시퀀스가 이 트윈 구간을 끝냈을 때 완료 처리·OnComplete 호출.</summary>
        internal void NotifyCompleted()
        {
            if (IsComplete) return;
            IsComplete = true;
            _onComplete?.Invoke();
        }

        /// <summary>TweenSequence 전용: 시퀀스 루프 시 다시 재생할 수 있게 완료 상태를 되돌린다.</summary>
        internal void ResetForLoop()
        {
            IsComplete = false;
        }

        private void Apply(float t)
        {
            _setter(EaseCalc.Evaluate(_ease, t));
        }
    }
}
