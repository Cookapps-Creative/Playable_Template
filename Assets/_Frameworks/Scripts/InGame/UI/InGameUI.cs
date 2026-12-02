using Core;
using Core.UI;

namespace InGame.UI
{
    /// <summary>
    /// 인게임 씬에서 사용되는 UI의 기반 클래스
    /// </summary>
    public class InGameUI : BaseUI
    {
        public override void CloseUI(bool isCloseAll = false)
        {
            base.CloseUI(isCloseAll);
            Singletons.Get<InGameUIManager>().CloseUI(this);
        }
    }
}
