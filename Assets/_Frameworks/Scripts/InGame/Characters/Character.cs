using UnityEngine;
using Core.Pool;
using Core.Reactive;
using Utils;
using Common.Config;
using InGame.Interface;

namespace InGame.Characters
{
    /// <summary>
    /// [템플릿] 전투 유닛 공용 베이스 (Player / Companion / Enemy). HP 와 IDamageable 을 가진다.
    /// - 스탯은 CharacterStats 에셋(공유 원본, 읽기 전용)을 CharacterRuntimeStats(스탯 사본)로 복사해 쓴다.
    /// - 스탯 사본과 HP 는 Awake 와 대여마다 채운다 — 풀 없이 씬에 둔 캐릭터도 동작한다.
    /// - 확장은 OnSpawned / OnDespawned 로 한다. 풀 객체는 반납돼도 파괴되지 않으므로
    ///   대여 중 시작한 CoroutineUtils 타이머는 OnDespawned 에서 Cancel(id) 한다.
    /// 공통 로직(애니메이션, 이펙트 등)은 프로젝트에서 여기에 추가한다.
    /// </summary>
    public abstract class Character : PooledObject, IDamageable, IPoolCallbacks
    {
        [Tooltip("종류별 스탯 에셋 (공유 원본 — 런타임에 쓰지 않는다). 종류(Type)도 여기서 결정된다")]
        [SerializeField] protected CharacterStats _stats;
        /// <summary>스탯 에셋. 전용 스탯은 그룹 타입(EnemyStats 등)으로 캐스팅해 읽는다.</summary>
        public CharacterStats Stats => _stats;
        /// <summary>캐릭터 종류 — 스탯 에셋이 정한다. 미지정이면 None.</summary>
        public ECharacterType Type => _stats != null ? _stats.Type : ECharacterType.None;

        // 스탯 사본 — 버프 등은 이것을 고친다. MaxHP 를 바꿔도 HP 는 다시 맞추지 않는다.
        protected CharacterRuntimeStats _runtime;
        public CharacterRuntimeStats Runtime => _runtime;

        protected readonly ReactiveValue<int> _currentHP = new ReactiveValue<int>();
        public IReadOnlyReactiveValue<int> CurrentHP => _currentHP;
        public bool IsDead => _currentHP.Value <= 0;

        /// <summary>대여 중에만 살 구독 묶음 (`.AddTo(RentDisposables)`). 반납 시 Clear, 파괴 시 Dispose.</summary>
        protected readonly CompositeDisposable RentDisposables = new CompositeDisposable();

        #region LifeCycle

        /// <summary>생성 시 1회 스탯 사본과 HP 를 채운다.</summary>
        protected override void Awake()
        {
            base.Awake();

            LoadStats();
            ResetStats();
        }

        /// <summary>대여마다 스탯 사본과 HP 를 다시 채운 뒤 활성화하고 OnSpawned 를 부른다.</summary>
        // sealed: 활성화 전에 채워야 OnEnable·자식도 새 상태를 본다 — 이 순서를 지키도록 확장은 OnSpawned 로만 받는다
        public sealed override void OnGet()
        {
            LoadStats();
            ResetStats();

            base.OnGet();

            OnSpawned();
        }

        /// <summary>풀에서 꺼내 활성화된 직후. 풀 경로에서만 불린다.</summary>
        protected virtual void OnSpawned() { }

        /// <summary>풀로 반납되기 직전(비활성화 전). 풀 경로에서만 불린다.</summary>
        protected virtual void OnDespawned() { }

        // 대여 시 초기화는 OnGet 이 맡는다
        void IPoolCallbacks.OnRent() { }

        // PooledObject.OnReturn 과 이름이 겹쳐 명시적으로 구현한다
        void IPoolCallbacks.OnReturn()
        {
            RentDisposables.Clear();
            OnDespawned();
        }

        protected virtual void OnDestroy()
        {
            RentDisposables.Dispose();
        }

        #endregion

        #region Stats

        /// <summary>스탯 사본 객체를 만든다. 그룹 전용 값이 있으면 override (Enemy 참고).</summary>
        protected virtual CharacterRuntimeStats CreateRuntime()
        {
            return new CharacterRuntimeStats();
        }

        /// <summary>에셋 값을 스탯 사본으로 복사한다 (이전 버프가 지워진다).</summary>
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

        /// <summary>HP 를 최대치로 되돌린다.</summary>
        protected virtual void ResetStats()
        {
            _currentHP.Value = _runtime != null ? _runtime.MaxHP : 0;
        }

        #endregion

        public virtual void TakeDamage(GameObject instigator, int damageAmount) { }
    }
}
