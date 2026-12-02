namespace InGame.Characters
{
    /// <summary>
    /// [템플릿] 동료 그룹 런타임 스탯. 동료 전용 값(추종 거리 등)을 필드로 추가하고 Load 를 override 해
    /// CompanionStats 에서 복사한다. Companion.CreateRuntime 이 생성한다.
    /// </summary>
    public class CompanionRuntimeStats : CharacterRuntimeStats
    {
        // 예)
        // public float FollowDistance { get; set; }
        // public override void Load(CharacterStats stats)
        // {
        //     base.Load(stats);
        //     var companion = stats as CompanionStats;
        //     FollowDistance = companion != null ? companion.FollowDistance : 0f;
        // }
    }
}
