using UnityEngine;
using Core;
using Utils;

namespace Playworks
{
    /// <summary>
    /// Luna 생명주기, 설치 유도의 단일 진입점
    /// 게잍 코드는 InGameManager, CTAButton을 통해서만 이곳에 닿음
    /// 광고 컨테이너의 OnPause/OnResume은 GamePause의 System 사유로 넘긴다
    /// </summary>
    public class PlayworksManager : SingletonBehaviour<PlayworksManager>
    {
        private const string LUNA_TMP_FIX = "_LunaTmpFix";     // TMP 셰이더의 전역 변수

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[PlayworksManager::Awake]");

            Luna.Unity.LifeCycle.OnPause += OnLunaPaused;
            Luna.Unity.LifeCycle.OnResume += OnLunaResumed;
        }

        // 첫 텍스트가 그려지기 전에 TMP 셰이더 보정을 켠다 (셰이더 쪽은 TmpShaderLunaPatcher)
        private void Start()
        {
#if UNITY_LUNA
            Shader.SetGlobalFloat(LUNA_TMP_FIX, 1f);
#endif
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[PlayworksManager::OnDestroy]");
            
            Luna.Unity.LifeCycle.OnPause -= OnLunaPaused;
            Luna.Unity.LifeCycle.OnResume -= OnLunaResumed;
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

        public void OnEndCardShown()
        {
            Log.Info("[PlayworksManager::OnEndCardShown]");
            
            PlayableAnalytics.Track(PlayableAnalyticsEvent.EndCardShown);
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

        // 스토어 이동. 에디터에서는 로그만 남음
        public void InstallFullGame()
        {
            Log.Info("[PlayworksManager::InstallFullGame]");
            
#if UNITY_LUNA
            Luna.Unity.Playable.InstallFullGame();
#endif
        }

        // 광고 컨테이너 정지 - GamePause System
        private void OnLunaPaused()
        {
            Singletons.Get<GamePause>().Pause(PauseReason.System);
        }

        // 광고 컨테이너 재개 - GamePause System
        private void OnLunaResumed()
        {
            Singletons.Get<GamePause>().Resume(PauseReason.System);
        }
    }
}
