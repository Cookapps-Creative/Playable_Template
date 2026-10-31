---
name: playable-reactive
description: Use when exposing or subscribing to observable state, binding UI to data, or managing subscription lifetimes in this playable-ad project — ReactiveValue<T> for single values (HP, gold, score) and ReactiveList<T> for collections, AddTo lifetimes, the built-in Disposables, and the pooled-object subscription trap. Korean triggers — 리액티브, 구독, 상태 바인딩, ReactiveValue, ReactiveList, Subscribe, AddTo, 관찰.
---

# Playable Reactive

Rx/R3 의 `ReactiveProperty`·`ObservableList` 에 해당하는 경량 Observer 패턴. **값의 변화를 여러 구독자에게
통지해야 하는 지속 상태**에 쓴다.

## Scope

- 다루는 것: `ReactiveValue<T>`, `ReactiveList<T>`, 구독 수명(`AddTo`), 빌트인 `Disposables`, 풀링 구독 함정.
- 다루지 않는 것: 일회성 이벤트(게임 시작/종료) → `InGameManager` 가 직접 전파 (`playable-scenes`).

**핵심 파일** (`Core/Reactive/`, 네임스페이스 `Core.Reactive`)
`ReactiveValue<T>`/`IReadOnlyReactiveValue<T>` · `ReactiveList<T>`/`IReadOnlyReactiveList<T>` ·
`CompositeDisposable` · `DisposableExtensions`(`.AddTo(this|gameObject|composite)`) · `DisposeOnDestroy`(자동 부착)

## Critical Rules

- 지속 상태는 원시 필드 + 수동 이벤트 대신 `ReactiveValue<T>` / `ReactiveList<T>`.
- 실제 타입은 `private`/`protected`, 외부엔 **`IReadOnly...` 로만 노출**.
- `Subscribe` / `Observe*` 반환값은 **반드시 `AddTo` 로 수명에 묶는다.** 누락 시 파괴된 객체로 콜백이 온다.
- **풀링된 오브젝트를 장기 생존 객체에서 구독하지 않는다** (아래 Common Pitfalls).

## ReactiveValue\<T\>

```csharp
protected readonly ReactiveValue<int> _currentHP = new ReactiveValue<int>();
public IReadOnlyReactiveValue<int> CurrentHP => _currentHP;
public void TakeDamage(int d) => _currentHP.Value -= d;          // 같은 값이면 통지 생략

player.CurrentHP.Subscribe(hp => _slider.value = hp / (float)player.MaxHP).AddTo(this);
```

- `Subscribe(onNext, invokeNow = true)` — 기본값이면 구독 즉시 현재 값으로 1회 콜백.
- `ForceNotify()` — 값이 같아도 강제 재통지 (참조 타입 내부 변경 등).

## ReactiveList\<T\>

```csharp
private readonly ReactiveList<Enemy> _enemies = new ReactiveList<Enemy>();
public IReadOnlyReactiveList<Enemy> Enemies => _enemies;

var enemies = Singletons.Get<EnemyManager>().Enemies;
enemies.ObserveAdd((idx, m) => _ui.SpawnEntry(m), invokeForExisting: true).AddTo(this);
enemies.ObserveRemove((idx, m) => _ui.RemoveEntry(m)).AddTo(this);
enemies.ObserveCountChanged(n => { if (n == 0) OnWaveCleared(); }).AddTo(this);
```

| 메서드 | 통지 시점 | 비고 |
|--------|----------|------|
| `ObserveAdd((idx, item))` | `Add`/`Insert` | `invokeForExisting: true` 면 기존 항목 replay |
| `ObserveRemove((idx, item))` | `Remove`/`RemoveAt` | 제거 항목과 이전 인덱스 |
| `ObserveReplace((idx, old, new))` | `list[i] = x` | 같은 값이면 생략 |
| `ObserveClear(() => ...)` | `Clear` | 이미 비었으면 생략 |
| `ObserveCountChanged(n => ...)` | 모든 변경 후 | `invokeNow: true`(기본) 면 즉시 1회 |

`foreach` 는 `List<T>.Enumerator` 를 반환해 할당이 없다. 소유자가 파괴되면 필드도 사라지므로 별도 Dispose 는 필요 없다.

## 구독 수명 고르기

| 상황 | 방법 |
|------|------|
| 싱글턴 매니저가 다른 매니저 구독 | `AddTo(Disposables)` — 싱글턴 파괴 시 해제 |
| UI 가 열려 있는 동안만 | `SetInfo` 에서 `AddTo(Disposables)` — `CloseUI` 시 해제 |
| GameObject 수명 전체 | `AddTo(this)` |
| 여러 구독을 직접 묶기 | `CompositeDisposable` 에 `AddTo` 후 `Dispose()` |
| 개별 풀 오브젝트의 시각 요소 | 프리팹 내부 자식에서 구독 |
| 목록 전체 UI | `ObserveAdd`/`ObserveRemove` 로 동적 페어링 |

## Common Pitfalls

- **풀링 구독 함정** — `PooledObject` 는 반환 시 비활성화만 되고 파괴되지 않는다. HUD 가 개별 적을
  `AddTo(this)` 로 구독하면, 그 적이 반환·재사용될 때 **엉뚱한 개체의 HP 를 계속 추적**한다.
  해결 코드 두 가지는 [references/pooled-subscription.md](references/pooled-subscription.md).
- 일회성 브로드캐스트에 Reactive 를 쓰면 `invokeNow` 때문에 늦게 구독한 쪽이 과거 이벤트를 다시 받는다.

## Verify

- `editor_play` 에서 구독 대상 파괴·풀 반환 후 `console(level=warn)` 에 `MissingReferenceException` 이 없는지 확인.

## References

- [references/pooled-subscription.md](references/pooled-subscription.md) — 풀링 구독 함정과 해결 2가지
- `playable-managers`(`Disposables`) · `playable-ui`(`BaseUI.Disposables`) · `playable-object-pool`
