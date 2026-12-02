using UnityEngine;
using InGame;

namespace Common.Config
{
    /// <summary>
    /// 캐릭터 스탯 최상위. 그룹별 추상 클래스(<see cref="PlayerStats"/> / <see cref="CompanionStats"/> / <see cref="EnemyStats"/>)를 거쳐
    /// 종류마다 구체 클래스 1개 + 에셋 1개(Config/CharacterStats/)를 만들고 캐릭터 프리팹의 Character._stats 에 꽂는다.
    /// 프리팹이 씬·풀에서 참조되므로 에셋도 Luna 빌드에 따라 들어간다.
    /// Luna 대시보드 변수는 **클래스 단위**로 적용되므로 종류별로 다르게 노출하려면 종류마다 클래스가 달라야 한다.
    /// 노출 필드는 구체 클래스에 [SerializeField] private + [LunaPlaygroundField] 로 선언하고 아래 프로퍼티를 override 한다
    /// (베이스에 두지 않는다 — Luna 변수는 클래스 단위로 적용된다).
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
