using UnityEngine;
using Core;

namespace InGame
{
    /// <summary>
    /// 게임 진행 설정. 게임별 카테고리는 이 폴더(Common/Config)에 ConfigAsset 서브클래스로 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "PlayableAds/Config/Gameplay", fileName = "GameplayConfig")]
    public class GameplayConfig : ConfigAsset
    {
        [LunaPlaygroundField("게임 배속", 0, "게임 설정")]
        public float TimeScale = 1.0f;

        [LunaPlaygroundField("무조작 종료 시간(초, 0=끔)", 1, "게임 설정")]
        [LunaPlaygroundFieldStep(0.5f)]
        [Range(0.0f, 60.0f)]
        public float IdleEndSeconds = 0.0f;

        [LunaPlaygroundField("재도전 허용 횟수(0=없음)", 2, "게임 설정")]
        [Range(0, 5)]
        public int MaxRetryCount = 2;

        [LunaPlaygroundField("유휴 힌트 표시까지 시간(초, 0=끔)", 3, "게임 설정")]
        [LunaPlaygroundFieldStep(0.5f)]
        [Range(0.0f, 30.0f)]
        public float IdleHintSeconds = 3.0f;
    }
}
