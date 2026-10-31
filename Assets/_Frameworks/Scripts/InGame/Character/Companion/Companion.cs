using Utils;

namespace InGame
{
    /// <summary>
    /// [템플릿] Character 의 아군 동료 유닛 (펫·소환수·NPC 아군). 플레이어 추종, 자동 공격 등 고유 로직을 여기에 추가한다.
    /// Character 를 상속하므로 `PooledObject` 기능을 자동으로 얻는다.
    /// </summary>
    public class Companion : Character
    {
        /// <summary>Companion 그룹 전용 스탯 에셋(공유 원본). 꽂힌 에셋이 CompanionStats 가 아니면 null.</summary>
        protected CompanionStats CompanionStats => _stats as CompanionStats;
        /// <summary>Companion 그룹 전용 런타임 스탯(인스턴스 사본).</summary>
        protected CompanionRuntimeStats CompanionRuntime => (CompanionRuntimeStats)_runtime;

        // Companion 고유 필드/로직을 여기에 추가
        // 예) 추종 대상, 자동 공격 AI, 버프 등

        #region LifeCycle

        public override void OnGet()
        {
            base.OnGet();

            Log.Info($"[Companion::OnGet] {gameObject.name}");

            LoadStats();
            ResetStats();
        }

        #endregion

        #region Stats

        protected override CharacterRuntimeStats CreateRuntime()
        {
            return new CompanionRuntimeStats();
        }

        #endregion
    }
}
