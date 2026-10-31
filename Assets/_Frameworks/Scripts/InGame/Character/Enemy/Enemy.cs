using Utils;

namespace InGame
{
    /// <summary>
    /// [템플릿] Character 의 적 유닛. AI(타겟 추적, 공격 패턴), 드롭 등 고유 로직을 여기에 추가한다. ObjectPool 사용 권장.
    /// Character 를 상속하므로 `PooledObject` 기능을 자동으로 얻는다.
    /// </summary>
    public class Enemy : Character
    {
        /// <summary>Enemy 그룹 전용 스탯 에셋(공유 원본). 꽂힌 에셋이 EnemyStats 가 아니면 null.</summary>
        protected EnemyStats EnemyStats => _stats as EnemyStats;
        /// <summary>Enemy 그룹 전용 런타임 스탯(인스턴스 사본).</summary>
        protected EnemyRuntimeStats EnemyRuntime => (EnemyRuntimeStats)_runtime;

        // Enemy 고유 필드/로직을 여기에 추가
        // 예) 드롭 골드/경험치, AI 상태, 공격 쿨타임 등

        #region LifeCycle

        public override void OnGet()
        {
            base.OnGet();

            Log.Info($"[Enemy::OnGet] {gameObject.name}");

            LoadStats();
            ResetStats();
        }

        #endregion

        #region Stats

        protected override CharacterRuntimeStats CreateRuntime()
        {
            return new EnemyRuntimeStats();
        }

        #endregion
    }
}
