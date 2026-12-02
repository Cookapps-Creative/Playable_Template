using UnityEngine;
using Core;
using Core.Config;

namespace Playworks.Config
{
    [CreateAssetMenu(menuName = "PlayableAds/Config/Localization", fileName = "LocalizationConfig")]
    public class LocalizationConfig : ConfigAsset
    {
        [LunaPlaygroundField("타겟 언어", 0, "언어 설정")]
        public GlobalEnums.Language TargetLanguage = GlobalEnums.Language.Local;
    }
}
