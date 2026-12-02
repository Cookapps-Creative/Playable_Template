using System;
using UnityEngine.EventSystems;
using Core.UI;
using Playworks;

namespace InGame.UI
{
    public class TutorialUIData : BaseUIData
    {
        public Action OnTapped;         // 화면을 탭했을 때. 열어 준 쪽이 다음 행동(게임 시작 등)을 결정한다
    }

    /// <summary>
    /// 게임 시작 전 조작 안내 UI. 화면 아무 곳이나 탭하면 자신을 닫고 OnTapped 를 호출한다.
    /// 무엇을 시작할지는 모른다 — InGameManager 가 ShowTutorial 로 열 때 콜백으로 넘긴다.
    /// Button.onClick 대신 PointerDown 을 쓴다 — 누르는 즉시 반응하고, 일부 네트워크에서 onClick 이 오지 않는 문제를 피한다.
    /// </summary>
    public class TutorialUI : InGameUI, IPointerDownHandler
    {
        private Action _onTapped;
        private bool _isTapped;

        public override void ShowUI()
        {
            base.ShowUI();
            
            PlayableAnalytics.Track(PlayableAnalyticsEvent.TutorialStart);
        }

        public override void SetInfo(BaseUIData uiData)
        {
            base.SetInfo(uiData);

            var data = uiData as TutorialUIData;
            _onTapped = data != null ? data.OnTapped : null;
            _isTapped = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isTapped) return;
            _isTapped = true;
            
            PlayableAnalytics.Track(PlayableAnalyticsEvent.TutorialComplete);

            var onTapped = _onTapped;
            CloseUI();
            if (onTapped != null)
                onTapped();
        }
    }
}
