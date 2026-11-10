---
name: playable-scenes
description: Use when editing the single InGameScene, wiring scene managers, implementing or extending the ad's game start/end flow, pausing, time scale, restarts, or scaffolding gameplay entities in this playable-ad project — the single-scene structure (InGameScene with every manager pre-placed), the InGameManager/InGameUIManager/InGameCameraManager trio, InGameManager.OnGameStarted/OnGameEnded, GamePause, restart via SceneManager.LoadScene, and the Character/Player/Companion/Enemy scaffold with CharacterStats assets (per-kind classes for the Playworks dashboard). Korean triggers — 씬, 씬 구성, 재시작, 일시정지, 배속, timeScale, 게임 흐름, 게임 시작, 게임 종료, InGameManager, 캐릭터, 적, 스탯, CharacterStats.
---

# Playable Scenes · Game Flow

광고는 **씬 하나**(`Assets/_Frameworks/Scenes/InGameScene.unity`)로 동작한다. 모든 매니저·카메라·캔버스는 이 씬에
**미리 배치**돼 있으므로 씬 생성 툴은 없다. 게임 시작·종료는 `InGameManager`, 일시정지·배속은 `GamePause` 가 맡는다.

## Scope

- 다루는 것: 씬 구성, 게임 흐름, 일시정지·배속, Retry, InGame 스캐폴드.
- 다루지 않는 것: 매니저 베이스·자동 생성 → `playable-managers`. UI 열기/닫기 → `playable-ui`. 분석 이벤트 → `playworks-analytics`.

**핵심 위치**
- 씬 — `Assets/_Frameworks/Scenes/InGameScene.unity` (Build Settings 에 이 씬 하나)
- 씬 코드 — `Assets/_Frameworks/Scripts/InGame/`

## Critical Rules

- 새 씬을 만들지 않는다. **`InGameScene` 을 복제·수정**해서 쓴다 (레이어·카메라 스택·캔버스·SafeArea·ClosedUI 가 이미 들어 있다).
- 게임 시작/종료는 **반드시 `InGameManager` 경유**. `PlayworksManager`·UIManager 를 게임 코드에서 직접 부르지 않는다.
- **`Time.timeScale` 은 `GamePause` 만 바꾼다** — `SetBaseTimeScale` / `Pause` / `Resume`.
- 씬 로드는 동기 `SceneManager.LoadScene` 만 (`LoadSceneAsync` 금지). 재시작 외의 씬 전환은 없다.
- `GameStart`/`Cleared`/`Failed` 분석 이벤트는 이미 자동 발화된다 — **중복 호출 금지**.

## 씬 구성

```
[씬 루트]
  AudioManager / ResourceManager / PlayworksManager / ConfigManager /
  TweenManager / LocalizationManager / GamePause                     ← 영구 (PersistAcrossScenes)
  Main Camera (+ InGameCameraManager)   Directional Light   EventSystem (StandaloneInputModule)
  InGamePrefab
    ├─ ObjectPoolManager
    ├─ InGameManager / PlayerManager / EnemyManager
    └─ InGameUIManager
         ├─ InGameUICanvas (ScreenSpaceCamera, layer=UI) ─ SafeAreaPanel / ClosedUI
         └─ InGameUICamera (Overlay, cullingMask=UI)
```

| 역할 | 클래스 | 위치 |
|------|--------|------|
| 씬 진행 | `InGameManager : SingletonBehaviour<T>` | `InGamePrefab` 하위 |
| 씬 UI | `InGameUIManager : BaseUIManager<T>` | `InGamePrefab` 하위 |
| 씬 카메라 | `InGameCameraManager : BaseCameraManager<T>` | Main Camera |

- URP 카메라 스택은 `Main Camera (Base) → InGameUICamera (Overlay)` 로 씬에 저장돼 있다. Luna 빌드는 런타임 스택 조작이
  불가하므로 **스택을 코드로 건드리지 않는다**. 레이어는 내장 `UI`(5) 만 쓰고 커스텀 Layer/SortingLayer 는 없다.
- 매니저를 추가할 때는 씬에 오브젝트로 배치한다(`[PlacedInScene]`) — 인스펙터 설정이 없으면 `Singletons.Get<T>()` 자동 생성에 맡겨도 된다.

## 게임 흐름 — `InGameManager`

```csharp
// InGameManager.Start → InGameUIManager.ShowTutorial(OnGameStarted)
//   TutorialUI 는 매니저를 모른다 — 화면 아무 곳이나 탭(PointerDown)하면 자신을 닫고 TutorialUIData.OnTapped 를 호출
Singletons.Get<InGameManager>().OnGameStarted();          // 첫 유저 인터랙션 (게임 고유 시작 조작에서 직접 불러도 됨)
//   → GamePause.SetBaseTimeScale(GameplayConfig.TimeScale)
//   → PlayworksManager.OnGameStarted()   (Luna GameStarted + 분석 GameStart)
//   → InGameUIManager.OnGameStarted()    (TutorialUI 가 남아 있으면 닫고 InGameHUD 오픈)

Singletons.Get<InGameManager>().OnGameEnded(isCleared);   // 클리어 성공/실패
//   → GamePause.SetBaseTimeScale(0)
//   → PlayworksManager.OnGameEnded(isCleared)  (Luna GameEnded + 분석 Cleared/Failed)
//   → InGameUIManager.OnGameEnded(isCleared)   (전체 UI 닫고 EndCardUI)
//   → AudioManager.StopAll()
```

- `_isGameStarted`/`_isGameEnded` 가드가 중복 호출을 막는다.
- **무조작 종료**: `GameplayConfig.IdleEndSeconds`(0=끔) 동안 입력이 없으면 `InGameManager.Update` 가
  `OnGameEnded(false)` 를 호출한다. 입력 감지·유휴 시간은 `Core/InputIdleTracker`(자동 생성, unscaled·정지 제외·프레임당 0.1초 상한)가 한 곳에서 세고,
  게임 시작 이후의 유휴만 센다. 같은 트래커를 `UIIdleHint`(유휴 힌트)와 `AudioManager`(첫 입력 오디오 잠금 해제)도 쓴다.
- 진행도 마일스톤(25/50/75%)만 게임 로직에서 직접 발화한다. 크리에이티브 파라미터는 `ConfigManager.Get<GameplayConfig>()` 로 읽는다 (→ `playworks-config`).

## 일시정지 · 배속 — `GamePause`

```csharp
var pause = Singletons.Get<GamePause>();
pause.Pause(PauseReason.Menu);      // 게임 내 정지 메뉴 — 게임 시간만 정지
pause.Resume(PauseReason.Menu);
pause.SetBaseTimeScale(1.5f);       // 정지가 아닐 때의 배속 (정지 중이면 보관 후 재개 시 적용)
pause.PausedChanged += isPaused => { };
```

- `PauseReason.System` 은 `PlayworksManager` 가 Luna `OnPause`/`OnResume` 을 받아 건다 — 게임 코드는 직접 `Pause(System)` 하지 않는다
  (연동 상세 → `playworks-lifecycle`).
- 사유는 플래그라 겹칠 수 있고, 모든 사유가 풀려야 재개된다.
- 에디터 테스트: GamePause 컴포넌트 컨텍스트 메뉴 **Test/Luna OnPause · OnResume**.

## Retry — 씬 재로드

```csharp
// InGameManager.OnGameEnded → InGameUIManager.OnGameEnded(isCleared, CanRetry ? Retry : null)
//   → EndCardUI 는 EndCardUIData.OnRetry 가 있을 때만 재도전 버튼을 보이고, 탭하면 콜백만 부른다 (매니저를 모른다)
Singletons.Get<InGameManager>().Retry();   // 횟수 가드 → PlayworksManager.OnRetry()(분석 Retry) → GamePause 해제 → LoadScene(현재 씬)
```

- 허용 횟수는 `GameplayConfig.MaxRetryCount`(대시보드, 0=없음). 횟수는 씬 재로드를 넘어 세어야 하므로 `InGameManager` 의 정적 카운터다(에디터 재진입 시 초기화).
- 재로드 전에 메뉴 정지와 배속 0(게임 종료 상태)을 푼다 — `Retry()` 가 한다. 직접 `LoadScene` 하지 않는다.
- 영구 매니저(`PersistAcrossScenes`)는 살아남고, 새 씬에 들어 있는 사본은 `SingletonBehaviour.Awake` 가 제거한다(Info 로그 — 정상).
  BGM 이 처음부터 다시 재생되는 것도 정상 동작이다.
- 페이드 연출이 필요하면 `InGameUIManager` 에 넣는다 (전역 UI 매니저는 없다).

## InGame 스캐폴드

`Scripts/InGame/` 은 광고 성격에 맞게 채우거나 폐기할 **거의 빈 템플릿**이다. 파일 구성, `Character` 베이스, 스탯(`CharacterStats` 계층, 프리팹 직접 참조),
장르별 매핑은 [references/ingame-scaffold.md](references/ingame-scaffold.md). 안 쓰는 스캐폴드는 지운다.

## Common Pitfalls

- 씬을 새로 만들면 카메라 스택·캔버스·EventSystem 입력 모듈 설정이 빠진다 — 항상 `InGameScene` 에서 시작한다.
- 영구 매니저가 이미 있는 상태에서 같은 매니저를 가진 씬이 로드되면 씬 쪽 사본이 제거된다(Info 로그 — 정상).

## Verify

- `get_scene_hierarchy` 로 위 씬 구성과 일치하는지 확인.
- `editor_play` → 시작 조작 → `console` 에 `[InGameManager::OnGameStarted]` 와 에러 0 → 종료 후 `capture_game_view` 로 EndCard.
- 일시정지: `eval` 로 `Pause(PauseReason.System)` → `Time.timeScale`·`AudioListener.pause`(에디터) 확인.

## References

- [references/ingame-scaffold.md](references/ingame-scaffold.md) — InGame 파일 구성, `Character`, 스탯 계층, 장르별 매핑
- `playable-managers` · `playable-ui` · `playworks-lifecycle`(Luna 시작/종료·Pause) · `playworks-config` · `playworks-analytics`
