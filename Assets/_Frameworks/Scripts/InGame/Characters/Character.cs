using UnityEngine;
using Core.Pool;
using Core.Reactive;
using Utils;
using Common.Config;
using InGame.Interface;

namespace InGame.Characters
{
    /// <summary>
    /// [템플릿] 전투 유닛 공용 베이스 — Player / Companion / Enemy 의 부모.
    /// - Hp 관리 (ReactiveValue) + IDamageable 구현
    /// - 스탯: 인스펙터의 CharacterStats 에셋(공유 원본, 읽기 전용) → CharacterRuntimeStats(인스턴스 사본, 버프 등 수정 대상)
    /// - `PooledObject` 를 상속해 ObjectPool 과 연동 가능. 풀에서 꺼낼 때마다 HP 가 max 로 자동 리셋.
    ///   (Player 가 풀을 쓰지 않는 프로젝트에서도 비활성 API 일 뿐 비용 없음)
    /// 공통 로직(애니메이션, 이펙트 등)은 프로젝트에서 여기에 추가한다.
    /// </summary>
    public abstract class Character : PooledObject, IDamageable
    {
        [Tooltip("종류별 스탯 에셋 (공유 원본 — 런타임에 쓰지 않는다). 종류(Type)도 여기서 결정된다")]
        [SerializeField] protected CharacterStats _stats;
        /// <summary>스탯 에셋. 하위 클래스는 그룹 타입(EnemyStats 등)으로 캐스팅해 전용 스탯을 읽는다.</summary>
        public CharacterStats Stats => _stats;
        /// <summary>캐릭터 종류 — 스탯 에셋이 정한다. 미지정이면 None.</summary>
        public ECharacterType Type => _stats != null ? _stats.Type : ECharacterType.None;

        // 런타임 — 인스턴스별 사본. 버프 등은 _runtime 을 고친다 (Runtime 프로퍼티는 읽기용)
        protected CharacterRuntimeStats _runtime;
        public CharacterRuntimeStats Runtime => _runtime;

        protected readonly ReactiveValue<int> _currentHP = new ReactiveValue<int>();
        public IReadOnlyReactiveValue<int> CurrentHP => _currentHP;
        public bool IsDead => _currentHP.Value <= 0;

        #region LifeCycle

        /// <summary>풀에서 꺼낼 때마다 스탯 사본을 다시 채우고 HP 를 최대로 되돌린다 — 하위 클래스가 기억할 필요 없이 베이스가 보장한다.</summary>
        public override void OnGet()
        {
            base.OnGet();

            Log.Info($"[Character::OnGet] {gameObject.name}");

            LoadStats();
            ResetStats();
        }

        #endregion

        #region Stats

        /// <summary>런타임 스탯 객체 생성. 그룹 전용 런타임 값이 있으면 하위 클래스가 override (Enemy 참고).</summary>
        protected virtual CharacterRuntimeStats CreateRuntime()
        {
            return new CharacterRuntimeStats();
        }

        /// <summary>에셋 값을 런타임 사본으로 복사한다. 풀에서 꺼낼 때마다 호출해 이전 버프를 지운다.</summary>
        protected virtual void LoadStats()
        {
            if (_stats == null)
            {
                Log.Error($"[Character::LoadStats] {gameObject.name} 에 스탯 에셋이 없습니다.");
                return;
            }

            if (_runtime == null) _runtime = CreateRuntime();   // 인스턴스당 1회 할당, 이후 재사용
            _runtime.Load(_stats);
        }

        /// <summary>HP 를 최대치로 되돌린다. 풀에서 꺼낼 때마다 호출.</summary>
        protected virtual void ResetStats()
        {
            _currentHP.Value = _runtime != null ? _runtime.MaxHP : 0;
        }

        #endregion

        public virtual void TakeDamage(GameObject instigator, int damageAmount) { }
    }
}
