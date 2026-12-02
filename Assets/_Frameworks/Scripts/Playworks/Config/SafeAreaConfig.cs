using UnityEngine;
using Core.Config;

namespace Playworks.Config
{
    /// <summary>
    /// 화면 비율(%) 기준 최소 여백. 광고 웹뷰가 safeArea 를 안 줄 때를 대비해 기기 safeArea 와 비교해 더 안쪽을 쓴다.
    /// 기본값은 SafeArea 의 DEFAULT_* 상수와 같게 유지할 것.
    /// </summary>
    [CreateAssetMenu(menuName = "PlayableAds/Config/Safe Area", fileName = "SafeAreaConfig")]
    public class SafeAreaConfig : ConfigAsset
    {
        [LunaPlaygroundField("세로 상단 여백 %", 0, "안전 영역")]
        [LunaPlaygroundFieldStep(0.1f)]
        [Range(0.0f, 20.0f)]
        public float PortraitTopMargin = 5.4f;

        [LunaPlaygroundField("세로 하단 여백 %", 1, "안전 영역")]
        [LunaPlaygroundFieldStep(0.1f)]
        [Range(0.0f, 20.0f)]
        public float PortraitBottomMargin = 4.2f;

        [LunaPlaygroundField("가로 좌우 여백 %", 2, "안전 영역")]
        [LunaPlaygroundFieldStep(0.1f)]
        [Range(0.0f, 20.0f)]
        public float LandscapeSideMargin = 5.4f;

        [LunaPlaygroundField("가로 하단 여백 %", 3, "안전 영역")]
        [LunaPlaygroundFieldStep(0.1f)]
        [Range(0.0f, 20.0f)]
        public float LandscapeBottomMargin = 5.6f;
    }
}
