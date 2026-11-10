using UnityEngine;
using Core;

namespace Playworks
{
    /// <summary>
    /// 엔드카드 대시보드 설정. 숫자가 아닌 필드 타입(Color·에셋) 사용 예시도 겸한다.
    /// 에셋 필드([LunaPlaygroundAsset])는 기본값이 반드시 있어야 하고 Playworks Hub 에서만 교체 테스트가 된다.
    /// </summary>
    [CreateAssetMenu(menuName = "PlayableAds/Config/EndCard", fileName = "EndCardConfig")]
    public class EndCardConfig : ConfigAsset
    {
        [LunaPlaygroundField("CTA 버튼 색", 0, "엔드카드")]
        public Color CtaColor = Color.white;

        [LunaPlaygroundAsset("앱 아이콘", 1, "엔드카드")]
        public Texture2D AppIcon;
    }
}
