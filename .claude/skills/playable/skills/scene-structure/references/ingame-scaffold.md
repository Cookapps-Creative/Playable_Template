# InGame 게임 로직 스캐폴드

## 파일 구성

```
InGame/                                   namespace InGame
  InGameManager.cs        게임 흐름 (SKILL.md 의 "게임 흐름")
  InGameEnums.cs          ECharacterType (값 구간: Player 1~99 / Companion 100~199 / Enemy 200~299) + ECharacterTypeRange
  InGameCameraManager.cs
  DamageText.cs / DamageTextManager.cs
  Interface/IDamageable.cs                namespace InGame.Interface — void TakeDamage(GameObject instigator, int damageAmount)
  Characters/                             namespace InGame.Characters (하위 폴더도 같음)
    Character.cs                          abstract : PooledObject, IDamageable, IPoolCallbacks
    CharacterRuntimeStats.cs              인스턴스별 런타임 스탯 (에셋에서 복사, 버프 등 수정 대상)
    Player/{Player, PlayerManager, PlayerRuntimeStats}.cs
    Companion/{Companion, CompanionRuntimeStats}.cs      (매니저 없음 — 필요 시 PlayerManager 가 관리)
    Enemy/{Enemy, EnemyManager, EnemyRuntimeStats}.cs
  Animations/{AnimationEventReceiver, AnimatorHash}.cs   namespace InGame.Animations
  UI/{InGameUI, InGameUIManager, InGameHUD, TutorialUI, EndCardUI}.cs   namespace InGame.UI
Common/Config/Character/                  namespace Common.Config
  CharacterStats.cs       abstract SO (Type/MaxHP/AttackPower/AttackInterval/MoveSpeed 프로퍼티)
  {Player|Companion|Enemy}Stats.cs   그룹 추상 — 그룹 전용 스탯은 여기에 abstract 로 추가
  (종류별 구체 클래스는 프로젝트에서 추가 — 아래 "캐릭터 스탯" 의 SlimeStats 예시. 에셋은 프리팹 옆 등 아무 폴더)
```

## `Character` 베이스

```csharp
public abstract class Character : PooledObject, IDamageable, IPoolCallbacks
{
    [SerializeField] protected CharacterStats _stats;   public CharacterStats Stats => _stats;   // 프리팹 인스펙터에서 지정 — 공유 원본, 읽기만
    public ECharacterType Type => _stats != null ? _stats.Type : ECharacterType.None;   // 종류는 스탯 에셋이 정한다

    protected CharacterRuntimeStats _runtime;   public CharacterRuntimeStats Runtime => _runtime;   // 인스턴스 사본 — 외부에서도 수정 가능, MaxHP 를 바꿔도 HP 는 다시 맞추지 않는다
    protected readonly ReactiveValue<int> _currentHP = new ReactiveValue<int>();
    public IReadOnlyReactiveValue<int> CurrentHP => _currentHP;   // 읽기 전용 노출 (DIP)
    public bool IsDead => _currentHP.Value <= 0;

    protected virtual CharacterRuntimeStats CreateRuntime();   // 그룹 클래스가 override (Enemy → EnemyRuntimeStats 등)
    protected virtual void LoadStats();        // _runtime 생성(1회) + _runtime.Load(_stats) — 이전 버프 제거
    protected virtual void ResetStats();       // _currentHP = _runtime.MaxHP (Awake·대여마다)
    protected readonly CompositeDisposable RentDisposables;   // 대여 단위 구독 — 반납 시 Clear, 파괴 시 Dispose
    protected override void Awake();           // base.Awake → LoadStats → ResetStats (풀 미사용 배치·풀 첫 생성)
    public sealed override void OnGet();       // LoadStats → ResetStats → base.OnGet(활성화) → OnSpawned
    protected virtual void OnSpawned() { }     // 대여·활성화 직후 (풀 경로만)
    protected virtual void OnDespawned() { }   // 반납 직전 — CoroutineUtils 타이머 id Cancel
    public virtual void TakeDamage(GameObject instigator, int damageAmount) { }
}
```

- HP 는 `ReactiveValue<int>` 로 소유하고 **`IReadOnlyReactiveValue<int>` 로만 노출**한다.
- `PooledObject` 를 상속하므로 풀과 바로 연동된다. `Awake` 에서 `LoadStats()` → `ResetStats()` 를 해 풀 없이 씬에 둬도 동작하고,
  대여마다 `OnGet` 이 **활성화 전에** 다시 채운다(OnEnable·자식이 새 HP 를 본다).
- `OnGet` 은 sealed — 대여 시 로직은 `OnSpawned`, 반납 정리는 `OnDespawned`, 대여 중 구독은 `.AddTo(RentDisposables)`.
  풀 객체의 `CoroutineUtils` 타이머는 owner 로 끊기지 않으므로(반납돼도 파괴되지 않음) id 를 들고 `OnDespawned` 에서 `Cancel` 한다.
- `IPoolCallbacks` 는 명시적 구현이다 — `PooledObject.OnReturn()`(비활성화·Transform 복원)과 이름이 같기 때문.
- 서브클래스는 `protected EnemyStats EnemyStats => _stats as EnemyStats;`(원본) 와
  `protected EnemyRuntimeStats EnemyRuntime => (EnemyRuntimeStats)_runtime;`(사본) 로 그룹 전용 스탯을 읽는다 (Player/Companion 동일).
- 읽는 쪽은 `character.Runtime.AttackPower` 처럼 **런타임 사본**을 본다. `Stats` 는 종류 판정·기본값 비교 용도.
- `TakeDamage` 인자 순서는 **`(instigator, damageAmount)`** — `IDamageable` 계약이므로 바꾸지 말 것.
- `PlayerManager` / `EnemyManager` 는 현재 빈 껍데기다. 목록 관리가 필요해지면
  `ReactiveList<T>` 를 `private` 으로 소유하고 `IReadOnlyReactiveList<T>` 로 노출한다
  ([`reactive`](../../reactive/SKILL.md)).

## `ECharacterType` — 캐릭터 종류 단일 enum

소속(Player/Companion/Enemy)은 **클래스**가 말해 주고, 종류(기사·슬라임…)는 enum 하나를 **값 구간**으로 나눠 공유한다.
스탯 SO·풀 키·애니메이터 매핑을 테이블 하나로 조회하기 위함이다.

```csharp
public enum ECharacterType { None = 0, /* Player 1~99 */ /* Companion 100~199 */ /* Enemy 200~299 */ }
ECharacterTypeRange.IsEnemy(type)   // 구간 체크 — 스폰 코드를 만들 때(템플릿에는 없음) 잘못 넘긴 타입을 Log.Error 로 거른다
```

- 값은 프로젝트에서 채운다 (예: `Knight = 1`, `Pet = 100`, `Slime = 200`).
  `None` 기본값은 인스펙터에서 안 고른 캐릭터를 잡아내는 용도.

## 캐릭터 스탯 — 원본(`CharacterStats`) / 사본(`CharacterRuntimeStats`) 두 계층

```
CharacterStats (abstract SO, 공유 원본 — 읽기만)      CharacterRuntimeStats (class, 인스턴스 사본 — 수정 대상)
 ├─ PlayerStats (abstract)    ─ KnightStats …          ├─ PlayerRuntimeStats     ← Player.CreateRuntime 이 생성
 ├─ CompanionStats (abstract) ─ PetStats …             ├─ CompanionRuntimeStats  ← Companion.CreateRuntime
 └─ EnemyStats (abstract)     ─ SlimeStats, BossStats …   └─ EnemyRuntimeStats      ← Enemy.CreateRuntime
                               (구체 클래스는 템플릿에 없음 — 프로젝트가 추가)
```

ScriptableObject 는 에셋당 객체 하나라 같은 에셋을 꽂은 캐릭터들이 **공유**한다. 그래서 `Character` 는 `Awake` 와 `OnGet` 마다
`_runtime.Load(_stats)` 로 값을 복사하고, 버프·성장은 `_runtime` 만 고친다 (에셋을 고치면 전부 바뀌고 에디터에선 파일까지 저장된다).
`CharacterStats` 프로퍼티는 전부 get 전용이라 실수로 쓸 수 없다. 그룹 전용 런타임 값은 `{Player|Companion|Enemy}RuntimeStats` 에
필드를 추가하고 `Load` 를 override 해 같은 그룹의 `*Stats` 에서 복사한다 (세 클래스 모두 템플릿으로 준비돼 있다).

에셋은 캐릭터 프리팹의 `Character._stats` 에 **직접** 꽂는다 — 레지스트리·`ConfigManager` 조회 없음. 프리팹이 씬·풀에서
참조되므로 스탯 에셋도 Luna 빌드에 따라 들어간다 (`Resources/` 에 둘 필요 없음). 프리팹 하나를 여러 종류로 돌려 쓰며
`Spawn(ECharacterType)` 으로 스탯만 갈아 끼워야 할 때만 `ConfigAsset` 레지스트리를 추가한다.

**종류마다 클래스가 다른 이유**: Luna 대시보드 변수는 **클래스 단위**로 적용되므로 종류별로 다른 값을 노출하려면 종류당 구체 클래스가
필요하고, `[LunaPlaygroundField]` 필드는 구체 클래스에 `[SerializeField] private` 으로 선언한다. 규칙 전체는 `playworks-config`.

```csharp
[CreateAssetMenu(menuName = "PlayableAds/Config/Character Stats/Slime", fileName = "SlimeStats")]
public class SlimeStats : EnemyStats
{
    [LunaPlaygroundField("슬라임 HP", 0, "적: 슬라임")] [SerializeField] private int _maxHP = 30;   // 대시보드 노출
    [SerializeField] private float _moveSpeed = 2f;                                               // 노출 안 함
    public override ECharacterType Type => ECharacterType.Slime;
    public override int MaxHP => _maxHP;  /* AttackPower / AttackInterval / MoveSpeed 도 override */
}
```

**종류 추가**: ① `ECharacterType` 에 값 추가 → ② 그룹 추상 클래스를 상속한 구체 클래스 (위 SlimeStats 형태, 클래스는 `Common/Config/Character/` 아래, 에셋은 아무 폴더(프리팹 옆 등)) →
③ `CreateAssetMenu` 로 에셋 생성 → ④ 프리팹 `Character._stats` 에 드래그.

## 비전투 광고에 적용

구조의 본질은 "**소유자가 ReactiveValue/ReactiveList 로 상태를 노출하고 UI 가 구독**"이다.
이름과 의미만 바꾼다.

| 광고 타입 | 매핑 아이디어 |
|----------|-------------|
| 머지 게임 | `Character`→머지 아이템, `CurrentHP`→등급/레벨, `EnemyManager`→합성 큐 |
| 러너/회피 | `Player`→플레이어, `Enemy`→장애물, `TakeDamage`→충돌 |
| 퍼즐/매치3 | Character 계층 폐기, `ReactiveList<Piece>` 를 새 매니저에 |
| 아이들/방치형 | 거의 그대로 (`Player`→유닛, `Companion`→동료 유닛, `Enemy`→타겟) |

## 규칙

- 스캐폴드 클래스명·필드·인터페이스를 자유롭게 개조해도 된다. 개조 시 `InGameScene` 의 해당 매니저 오브젝트도 함께 갱신.
- 안 쓰는 스캐폴드는 **지운다**.
- 새 인터페이스가 필요하면 `IDamageable` 을 억지로 재사용하지 말고 `ICollectable`/`IMergable`
  등 전용 인터페이스를 정의한다(ISP).
