---
name: object-pool
description: Use when spawning or recycling repeated objects (projectiles, effects, enemies, damage text) or replacing Instantiate/Destroy in this playable-ad project — ObjectPoolManager with inspector Pool Entries, string-keyed Get<T>(key), PooledObject hooks (OnGet/OnReturn), delayed ReturnSelf, IPoolCallbacks for child parts, double-return protection, pool stats, runtime CreatePool/Prewarm/Prebake, and scene-scoped pool lifetime. Korean triggers — 풀, 오브젝트 풀링, 스폰, 재사용, ObjectPoolManager, PooledObject, Instantiate 대체.
---

# Playable Object Pool

반복 생성/소멸되는 오브젝트는 풀로 재사용한다 (GC·인스턴스화 비용이 광고 성능에 직결).

## Scope

- 다루는 것: 풀 구성(인스펙터·런타임), 꺼내기/반환, `PooledObject` 훅, 지연 반환, 자식 콜백, 통계.
- 다루지 않는 것: 풀링된 엔티티를 외부에서 구독할 때의 함정 → `reactive`.

**핵심 파일** (`Core/Pool/`, 네임스페이스 `Core.Pool`)
`ObjectPoolManager`(씬 종속, `[PlacedInScene]`) · `PoolEntry` · `PooledObject` · `IPoolCallbacks` · `ObjectPool`

## Critical Rules

- 반복 오브젝트에 **`Instantiate`/`Destroy` 직접 사용 금지.** 대상 클래스는 `PooledObject` 상속.
- 모든 풀은 **string 키 하나로 식별**된다. `Get<T>(key)` 의 `T` 는 캐스팅 용도일 뿐.
- 풀 구성은 **인스펙터 `Pool Entries` 우선**, 런타임 `CreatePool` 은 필요할 때만 (씬 초기화 시 1회).
- 상태 리셋은 **`OnGet()`** 에서. 오버라이드 시 `base.OnGet()` / `base.Awake()` 필수 (`Character` 는 `OnGet` 이 sealed — `OnSpawned` 사용).
- `ObjectPoolManager` 는 **씬 종속** — 씬을 넘어 살아야 하는 오브젝트는 풀에 넣지 않는다.

## 풀 구성

**인스펙터 `Pool Entries`** — `Awake` 에서 자동 생성. 프리팹을 직접 참조하므로 다른 매니저 초기화 순서와 무관하다.

| 필드 | 의미 |
|------|------|
| `Key` | 풀 조회 키. **비우면 프리팹 이름** |
| `Prefab` | 풀링할 `PooledObject` 프리팹 (서브클래스면 런타임 타입 유지) |
| `Capacity` | 내부 배열 초기 크기(기본 16). 부족하면 2배씩 확장 |
| `Prewarm Count` | `Awake` 시점에 미리 생성할 개수 |
| `Baked Objects` | 씬에 미리 배치한 오브젝트. 풀 루트로 옮겨져 대기 상태로 등록 |

**런타임** — 인스펙터로 표현할 수 없을 때만 (동적 프리팹 선택 등).

```csharp
var pools = Singletons.Get<ObjectPoolManager>();
pools.CreatePool<Enemy>("Prefabs/Enemy", capacity: 16);  // Resources 경로 = 키
pools.CreatePool("Slime", prefab, capacity: 16);             // 명시 키
pools.Prewarm("Slime", 8);
pools.Prebake("Slime", sceneBakedObjects);
```

## 꺼내기 · 반환

```csharp
var enemy = Singletons.Get<ObjectPoolManager>().Get<Enemy>("Slime");   // 키 없음·타입 불일치 시 null
if (enemy == null) return;
enemy.transform.SetPositionAndRotation(spawnPos, Quaternion.identity);

ReturnSelf();              // PooledObject 내부에서 즉시 반환
effect.ReturnSelf(1.2f);   // 1.2초 뒤 반환 (scaled time — 일시정지 중 멈춤)
```

- `Get` 직후 오브젝트는 풀 루트(`{key}_POOL`)의 자식이다. 위치·부모 이동은 호출자 책임.
- `OnReturn` 이 부모·로컬 Transform 을 `Awake` 시점 값으로 되돌린다. `OwnPool` 이 없으면 `ReturnSelf` 는 `Destroy` 로 폴백.
- **중복 반환은 무시된다**(`IsRented` 가드). 지연 반환 사이에 반환→재대여된 인스턴스는 반환되지 않는다(대여 버전 확인).

## `PooledObject` 훅 · 자식 콜백

| 훅 | 시점 |
|----|------|
| `Awake()` | 인스턴스 생성 1회 — 초기 Transform 캡처 |
| `OnGenerate()` | 풀이 새 인스턴스를 만들 때 |
| `OnGet()` | 꺼낼 때마다 — **상태 리셋** |
| `OnReturn()` | 반환 시 (비활성 + Transform 복원). `virtual` 아님 |
| `IPoolCallbacks.OnRent/OnReturn` | 자식 포함 컴포넌트 — `OnGet` 직후 / 비활성화 직전 |

```csharp
public class TrailReset : MonoBehaviour, IPoolCallbacks   // PooledObject 를 상속하지 않는 자식 부품
{
    [SerializeField] private TrailRenderer _trail;
    public void OnRent() { }
    public void OnReturn() => _trail.Clear();
}
```

`PooledObject` 를 상속한 클래스가 `IPoolCallbacks` 를 구현할 때는 **명시적 구현**(`void IPoolCallbacks.OnReturn()`)으로 쓴다 —
`PooledObject.OnReturn()` 과 이름이 같아 암시적 구현이면 기존 메서드가 인터페이스 구현으로 잡힌다 (`Character` 참고).

## Common Pitfalls

- 키가 중복되면 경고 후 **뒤 항목은 무시**된다.
- `Get` 쪽에서 매번 초기화 코드를 반복하지 말고 `OnGet` 에 모은다.
- 풀링된 엔티티를 장기 생존 객체(HUD 등)가 `AddTo(this)` 로 구독하면 재사용된 다른 개체를 추적한다 → `reactive`.
- 풀 객체는 반납돼도 파괴되지 않으므로 `CoroutineUtils.Call*(…, owner)` 타이머와 `AddTo(this)` 구독이 반납·재대여 뒤에도 살아 있다 —
  타이머 id 는 반납 시점(`IPoolCallbacks.OnReturn`, `Character.OnDespawned`)에 `Cancel`, 대여 단위 구독은 대여 단위 `CompositeDisposable` 에.

## Verify

- 반복 스폰 후 `get_scene_hierarchy` 로 `{key}_POOL` 아래 인스턴스 수가 계속 늘지 않는지 확인.
- `ObjectPoolManager` 컨텍스트 메뉴 **Log Pool Stats**(`LogStats()`, 에디터 전용)의 `peak` 로 `Capacity`/`Prewarm Count` 조정.
- `console(level=warn)` 에 키 중복·타입 불일치·중복 반환 로그가 없는지 확인.

## References

- `reactive` — 풀링된 오브젝트 구독 함정
- `scene-structure` — `Character` 스캐폴드(풀과 연동)
