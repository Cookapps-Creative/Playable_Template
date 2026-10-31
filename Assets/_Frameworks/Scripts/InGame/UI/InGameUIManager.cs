using System.Collections;
using UnityEngine;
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

        public void OnGameStarted()
        {
            Log.Info("[InGameUIManager::OnGameStarted]");

            // 1. InGameHUD 오픈
            OpenUI<InGameHUD>(new BaseUIData());

            // 2. GuideUI 오픈
            OpenUI<GuideUI>(new BaseUIData());
        }

        public void OnGameEnded(bool isCleared)
        {
            Log.Info($"[InGameUIManager::OnGameEnded] isCleared: {isCleared}");

            // 1. 열려있는 모든 UI 닫기
            CloseAllUI();

            // 2. 클리어 성공 / 실패 여부에 따라 EndCardUI 오픈
            EndCardUIData endCardUIData = new EndCardUIData();
            endCardUIData.IsCleared = isCleared;
            OpenUI<EndCardUI>(endCardUIData);
        }
    }
}
