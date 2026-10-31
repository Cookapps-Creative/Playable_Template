using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Utils;

namespace Core
{
    [Flags]
    public enum PauseReason
    {
        None = 0,
        /// <summary>광고 컨테이너 정지 (Luna OnPause). OnResume 에서만 해제된다.</summary>
        System = 1 << 0,
        /// <summary>게임 내 일시정지 메뉴.</summary>
        Menu = 1 << 1,
    }

    /// <summary>
    /// 게임 일시정지 상태와 Time.timeScale 을 단독으로 관리한다. 씬에 없으면 첫 접근 시 자동 생성(DontDestroyOnLoad)된다.
    /// - System(Luna OnPause): 게임 시간·오디오·UI 입력을 멈춘다. OnResume 에서만 해제.
    /// - Menu: 게임 시간만 멈춘다 (메뉴 조작을 위해 UI 입력·오디오는 유지).
    /// - Time.timeScale 은 이 클래스만 바꾼다. 게임 배속·정지 값은 <see cref="SetBaseTimeScale"/> 로 넘기면
    ///   정지 중에는 보관했다가 재개 시 적용한다.
    /// - unscaled 시간을 쓰는 코드(UI 연출 등)는 필요하면 IsPaused 를 직접 확인할 것.
    /// </summary>
    public sealed class GamePause : SingletonBehaviour<GamePause>
    {
        private PauseReason _reasons;
        private float _baseTimeScale = 1f;
        private EventSystem _disabledEventSystem;
        private float _listenerVolume = 1f;   // Luna: 정지 전 AudioListener 볼륨 (재개 시 복원)

        public PauseReason Reasons => _reasons;
        public bool IsPaused => _reasons != PauseReason.None;
        public bool IsSystemPaused => (_reasons & PauseReason.System) != 0;

        /// <summary>정지 여부가 바뀔 때 (true: 정지됨)</summary>
        public event Action<bool> PausedChanged;

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[GamePause::Awake]");

            _baseTimeScale = Time.timeScale;
            Luna.Unity.LifeCycle.OnPause += OnSystemPaused;
            Luna.Unity.LifeCycle.OnResume += OnSystemResumed;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[GamePause::OnDestroy]");

            Luna.Unity.LifeCycle.OnPause -= OnSystemPaused;
            Luna.Unity.LifeCycle.OnResume -= OnSystemResumed;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        #endregion

        /// <summary>
        /// 정지가 아닐 때의 게임 배속을 지정한다 (시작 시 config.TimeScale, 종료 시 0 등).
        /// 정지 중이면 보관만 하고 재개 시 적용한다.
        /// </summary>
        public void SetBaseTimeScale(float timeScale)
        {
            _baseTimeScale = timeScale;
            if (!IsPaused)
                Time.timeScale = timeScale;
        }

        public void Pause(PauseReason reason)
        {
            if (reason == PauseReason.None || (_reasons & reason) == reason)
                return;

            bool wasPaused = IsPaused;
            bool wasSystemPaused = IsSystemPaused;
            _reasons |= reason;

            if (!wasPaused)
                Time.timeScale = 0f;

            if (!wasSystemPaused && IsSystemPaused)
                StopSystem();

            Log.Info($"[GamePause::Pause] {reason} → {_reasons}");

            if (!wasPaused && PausedChanged != null)
                PausedChanged(true);
        }

        public void Resume(PauseReason reason)
        {
            if ((_reasons & reason) == 0)
                return;

            bool wasSystemPaused = IsSystemPaused;
            _reasons &= ~reason;

            if (wasSystemPaused && !IsSystemPaused)
                ResumeSystem();

            Log.Info($"[GamePause::Resume] {reason} → {_reasons}");

            if (!IsPaused)
            {
                Time.timeScale = _baseTimeScale;
                if (PausedChanged != null)
                    PausedChanged(false);
            }
        }

        private void OnSystemPaused()
        {
            Pause(PauseReason.System);
        }

        private void OnSystemResumed()
        {
            Resume(PauseReason.System);
        }

        // 정지 중 로드된 씬의 EventSystem 도 끈다 (sceneLoaded 는 새 씬의 Awake/OnEnable 이후 호출된다)
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsSystemPaused)
                DisableEventSystem();
        }

        private void StopSystem()
        {
#if UNITY_LUNA
            // Luna 의 AudioListener 에는 pause 가 없고 volume 만 있다 → 음소거로 대신한다
            _listenerVolume = AudioListener.volume;
            AudioListener.volume = 0f;
#else
            AudioListener.pause = true;
#endif
            DisableEventSystem();
        }

        // 정지 중 탭이 게임에 전달되지 않도록 UI 이벤트 처리를 끈다
        private void DisableEventSystem()
        {
            _disabledEventSystem = EventSystem.current;
            if (_disabledEventSystem != null)
                _disabledEventSystem.enabled = false;
        }

        private void ResumeSystem()
        {
#if UNITY_LUNA
            AudioListener.volume = _listenerVolume;
#else
            AudioListener.pause = false;
#endif

            if (_disabledEventSystem != null)
                _disabledEventSystem.enabled = true;
            _disabledEventSystem = null;
        }

    #if UNITY_EDITOR
        [ContextMenu("Test/Luna OnPause")]
        private void TestSystemPause() => OnSystemPaused();

        [ContextMenu("Test/Luna OnResume")]
        private void TestSystemResume() => OnSystemResumed();
    #endif
    }
}
