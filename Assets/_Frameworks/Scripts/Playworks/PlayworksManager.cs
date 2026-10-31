using Core;
using Utils;

namespace Playworks
{
    public class PlayworksManager : SingletonBehaviour<PlayworksManager>
    {
        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[PlayworksManager::Awake]");

            // Luna OnPause/OnResume 처리(timeScale·오디오·입력 정지)는 GamePause 가 담당한다. 부팅 시 생성을 보장해 이벤트를 놓치지 않게 한다
            Singletons.Get<GamePause>();
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[PlayworksManager::OnDestroy]");
        }

        #endregion

        /// <summary>
        /// 1. 통계 이벤트 (ChallengeStarted) 발화
        /// 2. Luna.Unity.LifeCycle.GameStarted()를 내부에서 호출
        /// </summary>
        public void OnGameStarted()
        {
            Log.Info("[PlayworksManager::OnGameStarted]");

            // 통계 이벤트 수집 (Luna + AppLovin)
            PlayableAnalytics.Track(PlayableAnalyticsEvent.GameStart);

            Luna.Unity.LifeCycle.GameStarted();
        }

        /// <summary>
        /// 1. 통계 이벤트 (ChallengeSolved, ChallengeFailed) 클리어 성공/실패 여부에 따라 발화
        /// 2. Luna.Unity.LifeCycle.GameEnded()를 내부에서 호출
        /// </summary>
        /// <param name="isCleared"></param>
        public void OnGameEnded(bool isCleared)
        {
            Log.Info("[PlayworksManager::OnGameEnded]");

            // 통계 이벤트 수집 (Luna + AppLovin) — 성공/실패에 따라 분기
            PlayableAnalytics.Track(isCleared
                ? PlayableAnalyticsEvent.Cleared
                : PlayableAnalyticsEvent.Failed);

            Luna.Unity.LifeCycle.GameEnded();
        }
    }
}
