using Common.Config;

namespace InGame.Characters
{
    /// <summary>
    /// 인스턴스별 런타임 스탯 베이스. <see cref="CharacterStats"/>(공유 ScriptableObject)에서 값을 복사하며
    /// 버프·성장 등 인스턴스 수정은 여기서 한다 — 에셋은 절대 쓰지 않는다.
    /// 그룹 전용 런타임 값은 <see cref="EnemyRuntimeStats"/> 처럼 상속해 추가하고, Character.CreateRuntime 으로 생성한다.
    /// </summary>
    public class CharacterRuntimeStats
    {
        public int MaxHP { get; set; }
        public int AttackPower { get; set; }
        public float AttackInterval { get; set; }
        public float MoveSpeed { get; set; }

        public bool IsStationary => MoveSpeed <= 0f;

        /// <summary>에셋 값으로 되돌린다. Character 의 Awake 와 대여마다 호출돼 이전 버프가 지워진다.</summary>
        public virtual void Load(CharacterStats stats)
        {
            MaxHP = stats.MaxHP;
            AttackPower = stats.AttackPower;
            AttackInterval = stats.AttackInterval;
            MoveSpeed = stats.MoveSpeed;
        }
    }
}
