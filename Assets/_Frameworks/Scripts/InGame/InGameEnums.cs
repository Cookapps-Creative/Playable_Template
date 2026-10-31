namespace InGame
{
    /// <summary>
    /// 캐릭터 종류. 하나의 enum 을 값 구간으로 나눠 Player / Companion / Enemy 가 공유한다
    /// (스탯·풀 키·애니메이터 매핑을 테이블 하나로 조회하기 위함).
    /// 구간 경계는 <see cref="ECharacterTypeRange"/>. 값은 프로젝트에서 채운다.
    /// </summary>
    public enum ECharacterType
    {
        None = 0,

        // Player: 1 ~ 99

        // Companion: 100 ~ 199

        // Enemy: 200 ~ 299
    }

    public static class ECharacterTypeRange
    {
        public const int PlayerStart = 1;
        public const int CompanionStart = 100;
        public const int EnemyStart = 200;
        public const int EnemyEnd = 299;

        public static bool IsPlayer(ECharacterType type) => (int)type >= PlayerStart && (int)type < CompanionStart;
        public static bool IsCompanion(ECharacterType type) => (int)type >= CompanionStart && (int)type < EnemyStart;
        public static bool IsEnemy(ECharacterType type) => (int)type >= EnemyStart && (int)type <= EnemyEnd;
    }
}
