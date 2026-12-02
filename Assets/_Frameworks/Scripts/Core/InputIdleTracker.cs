using System;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// 사용자 입력과 유휴 시간을 한 곳에서 센다. 오디오 잠금 해제(AudioManager)가 쓴다.
    /// 시간은 unscaled 로 세되 정지(GamePause) 중에는 멈추고, 긴 프레임은 상한으로 잘라 탭 전환 뒤 한 번에 뛰지 않게 한다.
    /// </summary>
    public sealed class InputIdleTracker : SingletonBehaviour<InputIdleTracker>
    {
        private const float MAX_FRAME_SECONDS = 0.1f;

        private float _now;            // 정지를 제외한 누적 시간(초)
        private float _lastInputAt;
        private GamePause _pause;      // 매 프레임 Singletons 사전 조회를 피한다

        /// <summary>정지를 제외한 누적 시간. 기준점(게임 시작 등)을 잡아 두고 <see cref="LastInputAt"/> 과 비교할 때 쓴다</summary>
        public float Now => _now;
        /// <summary>마지막 입력 시각 (<see cref="Now"/> 기준)</summary>
        public float LastInputAt => _lastInputAt;
        /// <summary>마지막 입력 이후 흐른 시간(초)</summary>
        public float IdleSeconds => _now - _lastInputAt;
        /// <summary>세션 중 입력이 한 번이라도 있었는지 (브라우저 오디오 잠금 해제 기준)</summary>
        public bool HasReceivedInput { get; private set; }

        /// <summary>입력이 들어온 프레임에 1회</summary>
        public event Action InputReceived;

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        private void Update()
        {
            if (HasAnyInput())
            {
                _lastInputAt = _now;
                HasReceivedInput = true;
                InputReceived?.Invoke();
                return;
            }

            // GamePause 는 처음 쓰일 때 생기므로, 아직 없으면 생길 때까지 프레임마다 다시 찾는다
            if (_pause == null)
            {
                Singletons.TryGet(out _pause);
            }
            if (_pause != null && _pause.IsPaused) return;

            _now += Mathf.Min(Time.unscaledDeltaTime, MAX_FRAME_SECONDS);
        }

        #endregion

        private static bool HasAnyInput()
        {
            return Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0;
        }
    }
}
