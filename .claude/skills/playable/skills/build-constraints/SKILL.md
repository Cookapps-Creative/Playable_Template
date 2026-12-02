---
name: build-constraints
description: Use before writing, editing, or reviewing any code, scene, prefab, or asset in this Playworks (Luna SDK) playable-ad project — the hard constraints every change must pass (C# 7.3 with select 8/9 syntax, no network, storage, async loading, threads, execution-order attributes, runtime camera stack edits, stencil masks, custom UI shaders, .jslib, DOTween, Debug.Log), the required implementation patterns (SingletonBehaviour and Singletons.Get, InGameManager start and end, UIManager-only UI, ConfigAsset tuning values, LocalizedTextTMP), and the 2-5MB bundle budget. Korean triggers — 빌드 제약, 금지 API, 절대 금지, 필수 구현, 용량 한도, Luna 제약, 하드 제약.
---

# 빌드 제약

결과물은 Playworks(Luna SDK)가 C# 을 JS 로 변환해 만드는 단일 HTML/ZIP 이다. 아래는 스타일 권고가 아니라
**빌드 실패 또는 광고 동작 불가**로 이어지는 하드 제약이다. 에디터에서 동작해도 빌드에서 깨질 수 있다는 전제로 작업한다.

## Scope

- 다루는 것: 절대 금지, 필수 구현, 용량 한도.
- 다루지 않는 것: 제약의 상세 표·빌드 실행·`luna.json`·브라우저 체크리스트 → `playworks-build`. 명명·포맷·로깅 → `code-style`.
  작업 태도와 확인 단계 → `work-rules`.

## Critical Rules

- **에디터 Play 동작 ≠ Playworks 빌드 동작.** 입력·압축·Luna API·렌더링·실행 순서에 닿는 변경은 빌드를 브라우저에서 확인해야 완료다.
- 새 기능을 넣은 뒤에는 **PlayableAds > Tools > Validate Luna Build** 를 돌리고, 위반은 **파일:줄 / 위반 조항 / 수정안**으로 보고한다.
- 새 패키지·에셋 추가는 곧 용량이다 — 추가 전에 사용자 확인.

## 절대 금지

| 영역 | 금지 | 대신 |
|------|------|------|
| 문법 | `record`, C# 8+ 패턴 매칭 확장, 인덱스/범위(`^`/`..`), async 스트림, 기본 인터페이스 메서드, `goto`, 소멸자 | 일반 class/struct, `is T x`·switch 문, `OnDestroy` |
| 스레드·async | `Thread`·멀티스레딩. `async`/`await` 는 빌드는 되지만 브라우저 타이머로 돌아 프레임·`timeScale`·일시정지와 무관하다 → 게임플레이 로직에 쓰지 않는다 | 코루틴·`CoroutineUtils`·콜백. `CoroutineUtils.Call*` 은 코루틴 없이 int id 를 돌려준다 — 취소는 `Cancel(id)`, 씬 오브젝트에 묶이면 `owner` 를 넘긴다 |
| 네트워크·저장소 | `UnityWebRequest`, `HttpClient`, `PlayerPrefs`, 파일 I/O | 모든 에셋은 빌드에 포함 |
| 비동기 로드 | `Resources.LoadAsync`, `LoadSceneAsync`, Addressables | `ResourceManager.Load<T>()`, 동기 `SceneManager.LoadScene` |
| 실행 순서 | `[DefaultExecutionOrder]`·Script Execution Order (Luna 에서 동작하지 않는다) | Awake 에서 다른 매니저 값을 읽지 않는다 |
| 렌더링 | 런타임 카메라 스택 조작(`cameraStack.Add/Remove`), UGUI 스텐실 `Mask`·커스텀 UI 셰이더, Coffee `UIParticle` 패키지, `.jslib` | `InGameScene` 에 미리 구성, 자체 `Core.UI.UIParticle`. 예외: TMP 셰이더의 `_LunaTmpFix` 패치 (→ `localization`) |
| SDK | `Luna.Unity.LifeCycle`·`Luna.Unity.Analytics` 직접 호출 | `PlayworksManager`·`PlayableAnalytics`. 그 외 `Luna.Unity.*` 는 `#if UNITY_LUNA` |
| 기타 | DOTween, `Debug.Log`, 반복 오브젝트의 `Instantiate`/`Destroy`, `Time.timeScale` 직접 대입, `System.Linq` | `Core.Tweening`, `Utils.Log`, `ObjectPoolManager`, `GamePause` |

## 필수 구현

- 매니저는 `SingletonBehaviour<T>` 상속 + `Singletons.Get<T>()` 로 접근, 생명주기는 `OnSingletonAwake`/`OnSingletonDestroy`.
  인스펙터 설정이 있거나 씬 전용이면 `[PlacedInScene]` (→ `singleton`).
- 게임 시작/종료는 `InGameManager.OnGameStarted()` / `OnGameEnded(bool)` 경유 — Luna 생명주기·분석 이벤트가 자동 발화된다 (→ `scene-structure`, `playworks-lifecycle`).
- UI 는 씬별 UI 베이스 상속 + UIManager 로만 열고 닫는다. 프리팹은 `Resources/UI/{타입명}` (→ `ui-system`).
- 튜닝 값은 `ConfigAsset` 서브클래스 에셋(`Resources/Config/`)에 두고 `Singletons.Get<ConfigManager>().Get<T>()` 로 읽는다.
  대시보드에 노출할 필드만 `[LunaPlaygroundField]` (→ `playworks-config`).
- 로컬라이징 대상 텍스트는 `LocalizedTextTMP` + 테이블 Key (→ `localization`).
- 씬은 새로 만들지 않고 `InGameScene` 을 복제·수정한다 — 카메라 스택·캔버스·입력 모듈이 미리 구성돼 있다.
- 에디터 전용 코드는 `#if UNITY_EDITOR` 또는 `Scripts/Editor/`.

## 용량 한도

- 번들 **2~5MB** (광고 네트워크마다 다름. 네트워크별 한도는 `playworks-build` 의 업로드 전 체크리스트).
- 에셋 압축은 **`luna.json`** 이 결정한다 — Unity Import Settings 는 빌드에 반영되지 않는다. 텍스처 결과 예측은 `playworks-asset-conversion`.
- `luna.json` 값은 각 광고 프로젝트가 정한다. 템플릿은 검증기로 실수(Resources export 누락, 프레임워크 스크립트 제외)만 잡는다.

## Common Pitfalls

- 에디터에서만 맞는 실행 순서에 기댄 코드는 빌드에서 조용히 깨진다.
- 프레임워크 스크립트가 `luna.json` 의 `scripts.excludes` 에 들어 있으면 컴파일 에러 없이 기능이 통째로 빠진다.
- `Warning`/`Error` 로그는 빌드에도 남는다 — 실제 문제에만 쓴다.

## Verify

- 금지 API 는 검증기(`Scripts/Editor/PlayworksBuildValidator.cs`)가 grep 한다. 실행과 판정은 `smoke-check`.

## References

- `playworks-build` — 제약 상세 표, 빌드 실행, 입력 모듈, `luna.json`, 브라우저·업로드 체크리스트
- `code-style` · `work-rules` · `smoke-check`
