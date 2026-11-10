---
name: playable-managers
description: Use when creating a new manager, accessing a manager, or subscribing to another manager's reactive state in this playable-ad project — every manager inherits SingletonBehaviour<T> and is reached only through Singletons.Get<T>(), which auto-creates managers that need no inspector setup while [PlacedInScene] managers must live in the scene; lifecycle goes through OnSingletonAwake/OnSingletonDestroy hooks, plus TryGet for cleanup code, BaseCameraManager<T>, and the built-in Disposables. Korean triggers — 매니저, 싱글턴, 레지스트리, 자동 생성, PlacedInScene, Singletons.Get, SingletonBehaviour, CameraManager.
---

# Playable Managers

매니저는 `SingletonBehaviour<T>` 를 상속하고 `Singletons.Get<T>()` 로만 접근한다. 씬에 없으면 첫 접근 시
자동 생성되고, 인스펙터 설정이 필요하거나 씬 전용인 매니저는 `[PlacedInScene]` 으로 자동 생성을 막는다.

## Scope

- 다루는 것: 싱글턴 베이스·레지스트리, 자동 생성 규칙, 생명주기 훅, 카메라 매니저, 매니저 간 구독.
- 다루지 않는 것: 씬 배치 → `playable-scenes`. Reactive 타입 자체 → `playable-reactive`.

**핵심 파일** (`Assets/_Frameworks/Scripts/Core/`, 네임스페이스 `Core`)
`SingletonBehaviour.cs` · `Singletons.cs` · `PlacedInSceneAttribute.cs` · `BaseCameraManager.cs`

## Critical Rules

- 새 매니저는 `SingletonBehaviour<T>` 상속. 접근은 `Singletons.Get<T>()` (`FindObjectOfType` 금지).
- **`Awake`/`OnDestroy` 를 선언하지 않는다.** `OnSingletonAwake`/`OnSingletonDestroy` 를 override 하고 base 를 먼저 호출한다.
- **인스펙터 설정이 있거나 씬 전용이면 `[PlacedInScene]`.** 빠뜨리면 빈 매니저가 자동 생성돼 조용히 오동작한다.
- **정리 코드(`OnSingletonDestroy`/`OnDisable`/`OnDestroy`)에서는 `Singletons.TryGet`** — `Get` 은 파괴 중에 새 매니저를 만들 수 있다.
- **매니저 간 Awake 순서에 기대지 않는다** — Luna 빌드는 `[DefaultExecutionOrder]` 를 지원하지 않는다.
- `[PlacedInScene]` 매니저는 `InGameScene` 에 오브젝트로 직접 배치한다 (영구 매니저는 전용 루트 오브젝트).

## 표준 형태

```csharp
using Core;
using Utils;

namespace InGame                               // 폴더 = 네임스페이스
{
    [PlacedInScene]                            // 씬 전용 매니저
    public class WaveManager : SingletonBehaviour<WaveManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();
            Log.Info("[WaveManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();
            Log.Info("[WaveManager::OnDestroy]");
        }

        #endregion
    }
}
```

- 씬 독립 매니저: `protected override bool PersistAcrossScenes => true;` — 전용 **루트 오브젝트**에 둔다.
- `OnSingletonAwake` 는 유효한 인스턴스로 등록된 뒤에만 호출된다 (중복 확인 불필요). 여기서는 **자기 초기화만** 한다.

## 자동 생성 규칙

| 매니저 | 구분 | 이유 |
|--------|------|------|
| `ResourceManager`, `LocalizationManager`, `PlayworksManager`, `TweenManager`, `GamePause`, `InputIdleTracker`, `OrientationWatcher`, `DamageTextManager` | 자동 생성 가능 | 인스펙터 설정 없음. 단 `PlayworksManager` 는 Luna OnPause/OnResume 구독자라 **씬에 미리 배치**한다(첫 접근 전 이벤트 유실 방지) |
| `AudioManager`, `ConfigManager` | `[PlacedInScene]` | 인스펙터 설정(클립·설정 에셋 목록) |
| `ObjectPoolManager`, `InGameManager`, `PlayerManager`, `EnemyManager` | `[PlacedInScene]` | 씬 전용 |
| `BaseUIManager<T>`·`BaseCameraManager<T>` 계열 | `[PlacedInScene]` (상속) | 캔버스·카메라 참조 |

- `[PlacedInScene]` 매니저가 아직 등록 전이면(Luna 는 Awake 순서가 에디터와 다르다) `Get` 이 씬에서 찾아(`FindObjectOfType`) 반환한다 —
  단 **그 인스턴스는 Awake 전일 수 있으므로** Awake 에서 준비하는 값에 기대는 매니저는 첫 사용 시점 가드(`AudioManager.EnsureReady` 식)를 둔다.
  비활성 오브젝트는 못 찾는다. 씬에 아예 없으면 **에러 로그 + null**.
- 자동 생성분은 항상 DontDestroyOnLoad. Awake 전에 접근돼도 `Get` 이 만들어 주므로 순서 문제가 없다.
- 판정은 Luna(Bridge) 가 지원하는 `GetCustomAttributes` 로 타입당 1회 캐시한다.

## `Singletons` API

```csharp
Singletons.Get<T>();                 // 없으면 자동 생성 (불가 타입이면 null)
Singletons.TryGet<T>(out var m);     // 생성하지 않고 조회 — 정리 코드용
```

- `Register`/`Unregister` 는 베이스가 자동 호출한다.
- `SingletonBehaviour<T>.Instance` = `Get`, `HasInstance`/`TryGetInstance` = `TryGet`. 게임 코드는 `Singletons.Get<T>()` 표기를 쓴다.
- 중복 인스턴스: 영구 매니저는 **오브젝트째**(Info 로그, 씬 재로드 시 정상), 씬 전용 매니저는 **컴포넌트만**(Warning) 제거된다.

## 카메라 매니저 — `BaseCameraManager<T>`

MainCamera 에 부착되는 씬 종속 싱글턴. `MainCamera` 프로퍼티를 제공하고, 씬 고유 카메라 연출은 서브클래스에 둔다.

```csharp
public class InGameCameraManager : BaseCameraManager<InGameCameraManager> { }
```

## 매니저 간 구독 — `Disposables`

`SingletonBehaviour<T>.Disposables` 는 싱글턴 파괴 시 자동 Dispose 된다.

```csharp
private void Start()
{
    Singletons.Get<EnemyManager>().Enemies.ObserveCountChanged(OnEnemyCountChanged).AddTo(Disposables);
}
```

## Common Pitfalls

- 하위 클래스에서 `Awake` 를 선언하면 베이스 Awake 가 가려져 **등록되지 않는다** (CS0108 경고로 드러남).
- `OnSingletonAwake` 에서 Config 등 `[PlacedInScene]` 매니저를 읽으면 에디터에선 되고 빌드에선 null 이 된다 — `Start` 이후나 첫 사용 시점에 읽는다.
- 새 설정 필드를 가진 매니저에 `[PlacedInScene]` 을 빠뜨리면, 씬 배치 전에 접근될 때 빈 인스턴스가 생긴다.

## Verify

- `console(level=warn)` 에 CS0108 경고, `[Singletons::Get] ... 씬에 없습니다` 에러가 없는지 확인.
- `get_scene_hierarchy` 로 `DontDestroyOnLoad` 아래에 의도치 않은 자동 생성 매니저가 없는지 확인.

## References

- `playable-scenes` — 씬 배치, `GamePause`, Retry
- `playable-reactive` — `ReactiveValue`/`ReactiveList` 와 구독 수명
