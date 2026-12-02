using Core;
using Playworks;
using Utils;
using Common.Config;
using InGame.UI;

namespace InGame
{
    [PlacedInScene]
    public class InGameManager : SingletonBehaviour<InGameManager>
    {
        private bool _isGameStarted;
        private bool _isGameEnded;

        // 대시보드 설정 캐시 (LoadStats)
        private float _timeScale = 1f;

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
            Singletons.Get<PlayworksManager>().OnEndCardShown();
            Singletons.Get<PlayworksManager>().OnGameEnded(isCleared);
            Singletons.Get<AudioManager>().StopAll();
        }

        #endregion
    }
}
