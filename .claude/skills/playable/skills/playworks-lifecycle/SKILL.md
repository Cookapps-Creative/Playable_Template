---
name: playworks-lifecycle
description: Use when wiring the ad's start/end into the Playworks (Luna) runtime, handling Luna pause/resume, adding the install CTA, calling any Luna.Unity.* API, or reading the device language — PlayworksManager.OnGameStarted/OnGameEnded (called by InGameManager, fires LifeCycle + analytics), GamePause's System pause driven by LifeCycle.OnPause/OnResume, CTAButton → Playable.InstallFullGame, the UNITY_LUNA editor-stub rule, and Playable.GetPreferredLanguage. Korean triggers — 광고 시작, 광고 종료, 생명주기, 일시정지, 재개, CTA, 설치 버튼, Luna API, UNITY_LUNA, 기기 언어, PlayworksManager.
---

# Playworks Lifecycle

광고 런타임(Luna)과 게임 코드가 만나는 지점은 네 곳뿐이다 — 시작/종료, 일시정지/재개, CTA, 기기 언어.
전부 프레임워크가 감싸고 있으므로 **게임 코드는 `Luna.Unity.*` 를 직접 부르지 않는다.**

## Scope

- 다루는 것: `PlayworksManager` 시작/종료, `GamePause` 의 System 정지, `CTAButton`, `#if UNITY_LUNA` 규칙, 기기 언어.
- 다루지 않는 것: 분석 이벤트 → `playworks-analytics`. 대시보드 변수 → `playworks-config`. 빌드 제약·입력·압축 → `playworks-build`.
  게임 흐름(`InGameManager`)·메뉴 정지 → `scene-structure`.

**핵심 파일** — `Scripts/Playworks/PlayworksManager.cs` · `Scripts/Core/GamePause.cs` · `Scripts/Playworks/CTAButton.cs` ·
`Scripts/Core/Localization/LocalizationManager.cs`(언어 해석)

## Critical Rules

- 게임 코드는 **`InGameManager.OnGameStarted()` / `OnGameEnded(bool)`** 만 부른다. `PlayworksManager`·`Luna.Unity.LifeCycle` 직접 호출 금지.
- `PauseReason.System` 은 Luna 가 건다 — 게임 코드가 `Pause(System)` 하지 않는다.
- CTA 는 `CTAButton` 컴포넌트를 버튼에 붙이는 것으로 끝. SDK 의 `InstallFullGame` 은 `PlayworksManager.InstallFullGame()` 만 호출한다.
- `Luna.Unity.*` 를 새로 쓰는 코드는 **`#if UNITY_LUNA`** 로 감싼다.
- 시작/종료는 **한 번씩**. `_isGameStarted`/`_isGameEnded` 가드가 중복을 막지만 로직도 그 전제로 짠다.

## 시작 · 종료 — `PlayworksManager`

```
InGameManager.OnGameStarted()            첫 유저 인터랙션
  → PlayworksManager.OnGameStarted()     Luna.Unity.LifeCycle.GameStarted() + 분석 GameStart
InGameManager.OnGameEnded(isCleared)     클리어 / 실패 / 무조작 종료
  → PlayworksManager.OnEndCardShown()    분석 EndCardShown
  → PlayworksManager.OnGameEnded(bool)   분석 Cleared/Failed → Luna.Unity.LifeCycle.GameEnded()
```

- **분석 이벤트는 전부 `GameEnded()` 앞에** 기록한다 — Mintegral·Vungle 은 `GameEnded` 를 종료 신호로 쓴다. 종료 시점에 이벤트를 더한다면 `PlayworksManager.OnGameEnded` 호출보다 앞에 둔다.

- `GameStarted` 는 플레이 시작 통계의 기준점이다 — 로딩 완료가 아니라 **첫 유저 인터랙션**에서 올린다.
- `GameEnded` 뒤에는 엔드카드만 남는다 (`GamePause.SetBaseTimeScale(0)`, 전체 UI 닫힘, BGM 정지). 그 뒤 게임 로직을 돌리지 않는다.
- `PlayworksManager` 의 `LifeCycle` 호출은 `#if` 없이 쓰여 있다 — 에디터에는 본문 없는 스텁이 있어 호출만 되고 아무 일도 안 한다.

## 일시정지 · 재개 — `GamePause` System 사유

```
Luna.Unity.LifeCycle.OnPause  → PlayworksManager.OnLunaPaused  → GamePause.Pause(PauseReason.System)
                                   timeScale 0 · 오디오 정지(Luna: AudioListener.volume 0 / 에디터: AudioListener.pause) · EventSystem 비활성
Luna.Unity.LifeCycle.OnResume → PlayworksManager.OnLunaResumed → GamePause.Resume(PauseReason.System)
```

- 구독은 `PlayworksManager.OnSingletonAwake` 가 한다(`#if` 없음 — 에디터 스텁은 이벤트가 오지 않을 뿐). `GamePause` 는 Luna 를 모르는 순수 정지 상태 관리자다.
  **`PlayworksManager` 는 씬에 배치돼 있어야** 첫 탭 전에 오는 OnPause 도 받는다.
- 사유는 플래그라 `Menu` 와 겹칠 수 있고 **모든 사유가 풀려야** 재개된다. 메뉴 정지·배속 규칙은 `scene-structure`.
- 에디터 테스트: `GamePause` 컴포넌트 컨텍스트 메뉴 **Test/Luna OnPause · OnResume**.

## CTA — `CTAButton`

- `Button.onClick` → `PlayworksManager.InstallFullGame()`. SDK 호출(`#if UNITY_LUNA` `Luna.Unity.Playable.InstallFullGame()`)은 PlayworksManager 안에 있다. 에디터에선 로그만.
- `Scripts/Playworks/` 에 있어 씬·네임스페이스에 묶이지 않는다 — Title/Lobby 등 어느 씬의 버튼에도 그대로 붙인다.
- 기본 배치: `InGameHUD` 의 `CTA/CTAButtonImg`·`LogoImg`(상시), `EndCardUI` 의 `ClearRoot/CTAButtonImg`·`FailRoot/CTAButtonImg`(결과 버튼),
  `EndCardUI` 의 `DimmedBgImg`(일반 `Button` + `CTAButton` — 엔드카드에서는 화면 아무 곳이나 탭해도 설치로 간다. 광고 네트워크 must-have).
- 버튼 문구는 `LabelImg` 의 `LocalizedUIImage`(SpriteTable 키)로 — 템플릿은 키가 비어 있으니 게임에서 채운다. 다른 곳에 CTA 가 더 필요하면 같은 구성을 복제한다.

## `#if UNITY_LUNA` 와 에디터 스텁

- Playworks 패키지는 에디터용 `Luna.Unity.*` 스텁을 제공한다. **본문이 비어 있거나 예외를 던지는** 멤버가 섞여 있어, 반환값을 쓰는 호출은 반드시 `#if UNITY_LUNA` 로 감싸고 `#else` 에 에디터 대체값을 둔다.
- `UNITY_LUNA` 는 Playworks 빌드가 정의한다. 에디터·일반 Unity 빌드에서는 정의되지 않는다.
- 현재 `#if UNITY_LUNA` 를 쓰는 곳: `GamePause`(AudioListener pause/volume 분기), `LocalizationManager`(기기 언어), `PlayworksManager.InstallFullGame`, `PlayworksManager.Start`(TMP 셰이더 전역 `_LunaTmpFix` 켜기 → `localization`), `Core/UI/UIParticle`(파티클 채널 읽기).

## 기기 언어

`Luna.Unity.Playable.GetPreferredLanguage()` 는 `LocalizationManager` 만 호출한다 — `LocalizationConfig.TargetLanguage == Local` 일 때
`#if UNITY_LUNA` 로 읽어 `ko`/`en`/`jp`/`tw` 로 정규화하고, 에디터에선 `"ko"`. 언어 테이블·폰트는 `localization`.

## Common Pitfalls

- `GameStarted` 를 로딩 완료 시점에 올리면 네트워크 통계의 "시작률"이 왜곡된다 — 첫 인터랙션이 기준.
- `OnGameEnded` 뒤에도 Update 가 도는 컴포넌트(스폰·타이머)는 `GamePause.IsPaused`/배속 0 에 기대지 말고 종료 플래그로 멈춘다.
- 에디터에서 Luna 스텁이 예외를 던져 `NullReferenceException` 처럼 보이는 경우가 있다 — `#if UNITY_LUNA` 누락을 먼저 의심한다.

## Verify

- `editor_play` → 첫 터치 → `console` 에 `[InGameManager::OnGameStarted]` / 종료 시 `[PlayworksManager::OnGameEnded]` 가 각 1회.
- `eval` 로 `Singletons.Get<GamePause>().Pause(PauseReason.System)` → `Time.timeScale == 0`, `AudioListener.pause == true`(에디터. Luna 빌드는 `AudioListener.volume == 0`) → `Resume` 복귀.
- CTA·실제 Pause/Resume·언어는 **Playworks 빌드를 브라우저에서** 확인한다 (`playworks-build` 의 체크리스트).

## References

- `scene-structure` — `InGameManager` 게임 흐름, `GamePause` 메뉴 정지·배속
- `playworks-analytics` — 시작/종료에 묶여 자동 발화되는 이벤트
- `playworks-config` — `LocalizationConfig.TargetLanguage` 등 대시보드 변수
