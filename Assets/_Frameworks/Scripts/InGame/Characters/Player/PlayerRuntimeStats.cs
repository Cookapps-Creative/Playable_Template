namespace InGame.Characters
{
    /// <summary>
    /// [템플릿] 플레이어 그룹 런타임 스탯. 플레이어 전용 값(스킬 쿨타임 등)을 필드로 추가하고 Load 를 override 해
    /// PlayerStats 에서 복사한다. Player.CreateRuntime 이 생성한다.
    /// </summary>
    public class PlayerRuntimeStats : CharacterRuntimeStats
    {
        // 예)
        // public float SkillCooldown { get; set; }
        // public override void Load(CharacterStats stats)
        // {
        //     base.Load(stats);
        //     var player = stats as PlayerStats;
        //     SkillCooldown = player != null ? player.SkillCooldown : 0f;
        // }
    }
}
