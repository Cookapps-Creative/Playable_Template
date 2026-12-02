namespace InGame.Characters
{
    /// <summary>
    /// [템플릿] 적 그룹 런타임 스탯. 적 전용 값(드롭 골드 등)을 필드로 추가하고 Load 를 override 해
    /// EnemyStats 에서 복사한다. Enemy.CreateRuntime 이 생성한다.
    /// </summary>
    public class EnemyRuntimeStats : CharacterRuntimeStats
    {
        // 예)
        // public int DropGold { get; set; }
        // public override void Load(CharacterStats stats)
        // {
        //     base.Load(stats);
        //     var enemy = stats as EnemyStats;
        //     DropGold = enemy != null ? enemy.DropGold : 0;
        // }
    }
}
