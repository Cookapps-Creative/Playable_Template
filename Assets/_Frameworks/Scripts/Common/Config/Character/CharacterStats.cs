using UnityEngine;
using InGame;

namespace Common.Config
{
    /// <summary>
    /// 캐릭터 스탯 최상위. 그룹별 추상 클래스(<see cref="PlayerStats"/> / <see cref="CompanionStats"/> / <see cref="EnemyStats"/>)를 거쳐
    /// 종류마다 구체 클래스 1개 + 에셋 1개를 만들고 캐릭터 프리팹의 Character._stats 에 꽂는다.
    /// 에셋은 아무 폴더(프리팹 옆 등)에 둔다 — 프리팹이 씬·풀에서 참조되므로 Luna 빌드에 따라 들어간다.
    /// Luna 대시보드 변수는 **클래스 단위**로 적용되므로, 노출 필드는 베이스가 아니라 구체 클래스에
    /// [SerializeField] private + [LunaPlaygroundField] 로 선언하고 아래 프로퍼티를 override 한다.
    /// </summary>
    public abstract class CharacterStats : ScriptableObject
    {
        public abstract ECharacterType Type { get; }
        public abstract int MaxHP { get; }
        public abstract int AttackPower { get; }
        public abstract float AttackInterval { get; }
        public abstract float MoveSpeed { get; }
    }
}
