using UnityEngine;
using Core.Config;

namespace Playworks.Config
{
    [CreateAssetMenu(menuName = "PlayableAds/Config/Audio", fileName = "AudioConfig")]
    public class AudioConfig : ConfigAsset
    {
        [LunaPlaygroundField("배경음악 볼륨", 0, "오디오 설정")]
        [LunaPlaygroundFieldStep(0.01f)]
        [Range(0.0f, 1.0f)]
        public float BGMVolume = 1.0f;

        [LunaPlaygroundField("효과음 볼륨", 1, "오디오 설정")]
        [LunaPlaygroundFieldStep(0.01f)]
        [Range(0.0f, 1.0f)]
        public float SFXVolume = 1.0f;
    }
}
