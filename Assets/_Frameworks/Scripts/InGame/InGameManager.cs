using UnityEngine;
using Core;
using Playworks;
using Utils;

namespace InGame
{
    [PlacedInScene]
    public class InGameManager : SingletonBehaviour<InGameManager>
    {
        private bool _isGameStarted;
        private bool _isGameEnded;

        // 대시보드 설정 캐시 (LoadStats)
        private float _timeScale = 1f;
        private float _idleEndSeconds;

        // 무조작 종료: 마지막 입력 이후 경과 시간(unscaled, 일시정지 중 제외)
        private float _idleElapsed;

        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[InGameManager::Awake]");
        }

        private void Start()
        {
            LoadStats();

            // 첫 입력을 기다리는 조작 안내. 탭하면 OnGameStarted 가 불린다
            Singletons.Get<InGameUIManager>().ShowTutorial(OnGameStarted);
        }

        private void Update()
        {
            UpdateIdleEnd();
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[InGameManager::OnDestroy]");
        }

        #endregion

        #region Stats

        /// <summary>
        /// 대시보드 값을 캐시한다. Awake 순서가 보장되지 않으므로 Start 에서 읽는다.
        /// </summary>
        private void LoadStats()
        {
            var config = Singletons.Get<ConfigManager>().Get<GameplayConfig>();
            if (config == null) return;

            _timeScale = config.TimeScale;
            _idleEndSeconds = config.IdleEndSeconds;
        }

        #endregion

        #region Game Flow

        /// <summary>
        /// 게임 시작. 기본은 TutorialUI 의 첫 탭이 호출한다 — 게임 고유 시작 조작(월드 탭 등)이 있으면 거기서 호출해도 된다.
        /// </summary>
        public void OnGameStarted()
        {
            if (_isGameStarted) return;
            _isGameStarted = true;

            Log.Info("[InGameManager::OnGameStarted]");

            Singletons.Get<GamePause>().SetBaseTimeScale(_timeScale);
            _idleElapsed = 0f;

            Singletons.Get<PlayworksManager>().OnGameStarted();
            Singletons.Get<InGameUIManager>().OnGameStarted();

            // TODO: 적 소환, 배경음악 재생 등 게임 시작 처리
            // Singletons.Get<AudioManager>().PlayBGM(BGMType.Count);
        }

        public void OnGameEnded(bool isCleared)
        {
            if (!_isGameStarted ||_isGameEnded) return;
            _isGameEnded = true;
            
            Log.Info($"[InGameManager::OnGameEnded] isCleared: {isCleared}");

            Singletons.Get<GamePause>().SetBaseTimeScale(0f);

            Singletons.Get<InGameUIManager>().OnGameEnded(isCleared);
            Singletons.Get<PlayworksManager>().OnGameEnded(isCleared);
            Singletons.Get<PlayworksManager>().OnEndCardShown();
            
            // TODO: 적 소환 중지 등 게임 종료 처리
            Singletons.Get<AudioManager>().StopAll();
        }

        #endregion

        #region Idle End

        /// <summary>
        /// 무조작 종료. _idleEndSeconds 가 0 이면 비활성.
        /// </summary>
        private void UpdateIdleEnd()
        {
            if (!_isGameStarted || _isGameEnded || _idleEndSeconds <= 0f) return;
            if (Singletons.Get<GamePause>().IsPaused) return;

            if (HasAnyInput())
            {
                _idleElapsed = 0f;
                return;
            }

            // 탭 전환·에디터 정지 등으로 한 프레임이 길어져도 즉시 종료되지 않도록 프레임당 가산 상한
            _idleElapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_idleElapsed < _idleEndSeconds) return;

            Log.Info($"[InGameManager::UpdateIdleEnd] idle for {_idleEndSeconds}s - ending game");
            OnGameEnded(false);
        }

        private static bool HasAnyInput()
        {
            return Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0;
        }

        #endregion
    }
}
