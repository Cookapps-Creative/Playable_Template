using System;
using Core.UI;
using Utils;

namespace InGame
{
    /// <summary>
    /// 인게임 씬에서 사용되는 UI를 관리하는 싱글턴 매니저 클래스
    /// InGameScene 에 미리 구성된 URP 카메라 스택(MainCam → InGameUICam)으로 그려진다.
    /// </summary>
    public class InGameUIManager : BaseUIManager<InGameUIManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[InGameUIManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[InGameUIManager::OnDestroy]");
        }

        #endregion

        /// <summary>게임 시작 전 조작 안내. 탭하면 닫히고 onTapped 가 불린다 — InGameManager 가 OnGameStarted 를 넘긴다</summary>
        public void ShowTutorial(Action onTapped)
        {
            Log.Info("[InGameUIManager::ShowTutorial]");

            TutorialUIData data = new TutorialUIData();
            data.OnTapped = onTapped;
            OpenUI<TutorialUI>(data);
        }

        public void OnGameStarted()
        {
            Log.Info("[InGameUIManager::OnGameStarted]");

            // 1. 튜토리얼이 아직 열려 있으면 닫기 (탭이 아닌 다른 경로로 시작된 경우)
            var tutorial = GetActiveUI<TutorialUI>();
            if (tutorial != null)
                tutorial.CloseUI();

            // 2. InGameHUD 오픈
            OpenUI<InGameHUD>(new BaseUIData());
        }

        /// <summary>게임 종료 UI. onRetry 가 null 이면 엔드카드에 재도전 버튼이 나오지 않는다.</summary>
        public void OnGameEnded(bool isCleared, Action onRetry)
        {
            Log.Info($"[InGameUIManager::OnGameEnded] isCleared: {isCleared}, canRetry: {onRetry != null}");

            // 1. 열려있는 모든 UI 닫기
            CloseAllUI();

            // 2. 클리어 성공 / 실패 여부에 따라 EndCardUI 오픈
            EndCardUIData endCardUIData = new EndCardUIData();
            endCardUIData.IsCleared = isCleared;
            endCardUIData.OnRetry = onRetry;
            OpenUI<EndCardUI>(endCardUIData);
        }
    }
}
