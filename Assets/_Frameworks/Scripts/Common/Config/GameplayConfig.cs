using UnityEngine;
using Core.Config;

namespace Common.Config
{
    /// <summary>
    /// 게임 진행 설정. 게임별 카테고리는 이 폴더(Common/Config)에 ConfigAsset 서브클래스로 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "PlayableAds/Config/Gameplay", fileName = "GameplayConfig")]
    public class GameplayConfig : ConfigAsset
    {
        [LunaPlaygroundField("게임 배속", 0, "게임 설정")]
        public float TimeScale = 1.0f;
    }
}
