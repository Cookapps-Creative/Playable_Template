using Utils;

namespace InGame
{
    /// <summary>
    /// [템플릿] Character 의 플레이어 조작 유닛. 입력 처리, 스킬, 장비 등 고유 로직을 여기에 추가한다.
    /// Character 를 상속하므로 `PooledObject` 기능을 자동으로 얻는다.
    /// </summary>
    public class Player : Character
    {
        /// <summary>Player 그룹 전용 스탯 에셋(공유 원본). 꽂힌 에셋이 PlayerStats 가 아니면 null.</summary>
        protected PlayerStats PlayerStats => _stats as PlayerStats;
        /// <summary>Player 그룹 전용 런타임 스탯(인스턴스 사본).</summary>
        protected PlayerRuntimeStats PlayerRuntime => (PlayerRuntimeStats)_runtime;

        // Player 고유 필드/로직을 여기에 추가
        // 예) 스킬 쿨타임, 장착 장비, 조작 입력 등

        #region LifeCycle

        public override void OnGet()
        {
            base.OnGet();

            Log.Info($"[Player::OnGet] {gameObject.name}");

            LoadStats();
            ResetStats();
        }

        #endregion

        #region Stats

        protected override CharacterRuntimeStats CreateRuntime()
        {
            return new PlayerRuntimeStats();
        }

        #endregion
    }
}
