using Core.UI;
using Utils;

namespace InGame.UI
{
    public class EndCardUIData : BaseUIData
    {
        public bool IsCleared;
    }

    /// <summary>
    /// 게임이 끝나면 InGameUIManager.OnGameEnded 가 여는 엔드카드 UI 스캐폴드.
    /// 성공 / 실패 연출은 프로젝트에서 여기에 채운다.
    /// </summary>
    public class EndCardUI : InGameUI
    {
        private EndCardUIData _endCardUIData;

        public override void SetInfo(BaseUIData uiData)
        {
            base.SetInfo(uiData);

            _endCardUIData = uiData as EndCardUIData;
            if (_endCardUIData == null)
            {
                Log.Error("[EndCardUI::SetInfo] EndCardUIData is null.");
            }
        }

        public override void ShowUI()
        {
            base.ShowUI();

            Log.Info($"[EndCardUI::ShowUI] IsCleared: {_endCardUIData != null && _endCardUIData.IsCleared}");
        }
    }
}
