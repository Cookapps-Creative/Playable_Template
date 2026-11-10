---
name: playable-project-rules
description: Use before writing or editing any C# in this Unity playable-ad template (Playworks / Luna SDK) — architecture, hard build constraints, forbidden APIs, CookApps C# conventions, logging, verification through the official Unity MCP, and which official Unity skills do or do not apply here. Hub skill that routes to the other playable-* skills. Korean triggers — 플레이어블, 광고, 매니저, 빌드, 컨벤션, 금지 API, 아키텍처, 검증, Playworks, Luna.
---

# Playable Project Rules

모바일 게임 **플레이어블 광고**를 Unity 6(URP)로 만들고 Playworks(Luna SDK)로 단일 HTML/ZIP 을 빌드하는
템플릿이다. 아래 규칙은 스타일 권고가 아니라 이 빌드 타깃의 **하드 제약**이다.

## Scope

- 다루는 것: 기술 스택, 아키텍처, 빌드 제약, 금지 패턴, 코딩 컨벤션·로깅, 검증 절차,
  공식 Unity 스킬과의 우선순위, 시스템별 스킬 라우팅.
- 다루지 않는 것: 코드를 *어떻게* 짤지(태도) → `playable-coding-discipline`. 각 시스템의 API → 아래 Skill Routing.

## Critical Rules

- **C# 7.3 + Syntax Transformer 가 받는 8/9 일부** — `record`, C# 8+ 패턴 매칭 확장, `^`/`..` 금지. `async`/`await` 는 게임플레이 로직에 쓰지 않는다 (프레임 루프 밖에서 실행 → `playworks-build`).
- **번들 2~5MB** — 모든 코드·에셋·패키지 추가는 곧 용량이다.
- **네트워크·비동기·스레드·저장소 금지** — `UnityWebRequest`/`HttpClient`, `LoadAsync`/`LoadSceneAsync`,
  `Thread`/`Task`, `PlayerPrefs`/파일 I/O 전부 불가.
- **매니저 접근은 `Singletons.Get<T>()` 만.**
- **`[DefaultExecutionOrder]` 는 Luna 빌드에서 동작하지 않는다** — Awake 에서 다른 매니저의 설정값을 읽지 않는다.
- **`Time.timeScale` 은 `GamePause` 만 바꾼다.**
- **씬은 새로 만들지 않고 `InGameScene` 을 복제·수정한다** — 카메라 스택·캔버스·입력 모듈이 씬에 미리 구성돼 있다.
- **에셋 압축은 `luna.json` 이 결정** — Unity 인스펙터 Import Settings 는 Playworks 빌드에 반영 안 됨.
- 에디터 전용 코드는 `#if UNITY_EDITOR`, Luna 전용(`Luna.Unity.*`)은 `#if UNITY_LUNA` (→ `playworks-lifecycle`).
  빌드 제약 전체 표는 `playworks-build`.
- 변경 후에는 **라이브 에디터로 검증**한다 (아래 Verify).

## 기술 스택

| 항목 | 버전 |
|------|------|
| Unity | Unity 6 (6000.0.59f2) · URP |
| Playworks (Luna SDK) | 7.0.0 ~ 7.2.0 |
| 언어 | C# 7.3 (Luna Compiler V1 + Syntax Transformer. 지원 표는 `playworks-build`) |
| 에디터 연동 | 공식 Unity MCP (`unity mcp`, `com.unity.pipeline`) |

## 아키텍처

**단일 씬**(`Assets/_Frameworks/Scenes/InGameScene.unity`, Build Settings 에 이 씬 하나)이며 모든 매니저가 씬에 미리 배치돼 있다.

```
[영구 — DontDestroyOnLoad]                   [씬 종속 — 씬마다 재생성]
  ConfigManager (설정 에셋 레지스트리)         InGameManager
  PlayworksManager                             InGameUIManager
  AudioManager / ResourceManager               InGameCameraManager (MainCamera 에 부착)
  LocalizationManager / TweenManager           ObjectPoolManager
  GamePause   (timeScale·일시정지 단독 소유)    PlayerManager / EnemyManager
```

- 인스펙터 설정이 없는 매니저는 씬에 없어도 `Singletons.Get<T>()` 가 자동 생성한다.
  설정이 필요하거나 씬 전용인 매니저는 `[PlacedInScene]`.
- 폴더 = 네임스페이스: `Core`, `Core.UI`, `Core.Pool`, `Core.Localization`, `Core.Reactive`, `Core.Tweening`,
  `Playworks`, `Utils`, `InGame` … (전역 네임스페이스 금지).

## 금지 패턴

| 금지 | 대신 사용 |
|------|----------|
| `UnityEngine.Debug.Log` | `Log.Info / Warning / Error` (`Utils`) |
| `Resources.Load` 직접 호출 | `Singletons.Get<ResourceManager>().Load<T>()` |
| `FindObjectOfType` / `Manager.Instance` 남용 | `Singletons.Get<T>()` (정리 코드는 `Singletons.TryGet`) |
| 매니저에 `Awake`/`OnDestroy` 선언 | `OnSingletonAwake` / `OnSingletonDestroy` override |
| `Time.timeScale` 직접 대입 | `GamePause.SetBaseTimeScale` / `Pause` / `Resume` |
| `SceneManager.LoadSceneAsync` | 동기 `SceneManager.LoadScene` (재시작 전 `GamePause` 해제) |
| `Instantiate` / `Destroy` (반복 오브젝트) | `ObjectPoolManager` (`PooledObject` + `PoolEntry`) |
| `AudioSource` 직접 생성·제어 | `AudioManager` + `BGMType` / `SFXType` |
| `Luna.Unity.LifeCycle` 직접 호출 | `PlayworksManager` (게임 코드는 `InGameManager` 경유) |
| `Luna.Unity.Analytics.*` 직접 호출 | `PlayableAnalytics.Track(PlayableAnalyticsEvent)` |
| DOTween API | 커스텀 `Tween` / `TweenSequence`, `UITweenMotion` |
| Addressables | `ResourceManager` (`Resources/` 동기 로드) |
| `TMP_Text.text` 직접 대입(로컬라이징 대상) | `LocalizedTextTMP` + 테이블 Key |
| `.jslib` | 사용 불가 (Luna 빌드에서 dead code 로 제거됨) |
| `async`/`await`(게임플레이·연출), `record`, C# 8+ 패턴 매칭 확장, `^`/`..` | 코루틴·`CoroutineUtils`·콜백, 일반 class/struct, `is T x`·switch 문 |

## 코딩 컨벤션 · 로깅

전체 규칙은 [references/csharp-conventions.md](references/csharp-conventions.md). 핵심만:

- private/protected 필드 `_camelCase`, `bool` 은 `is` 접두어, public 필드 금지(`[LunaPlaygroundField]` 예외).
- 공백 4칸, `{}` 단독 줄, `if`/`for` 뒤 항상 중괄호, 메서드 1~25줄, `#region LifeCycle` 최상단.
- 로그 포맷 `[클래스명::메서드명] 내용`. `Warning`/`Error` 는 빌드에도 남으므로 실제 문제에만.

## 공식 Unity 스킬과의 관계

`.claude/skills/` 의 공식 스킬과 충돌하면 **프로젝트 스킬이 우선**한다.
사용 가능·주의·금지 분류는 [references/official-skills-compatibility.md](references/official-skills-compatibility.md).

## Skill Routing

| 작업 | 스킬 |
|------|------|
| 코드 작성 태도 · SOLID | `playable-coding-discipline` |
| 매니저 · 싱글턴 · 자동 생성 | `playable-managers` |
| 씬 구성 · 게임 흐름 · 일시정지 · 재시작 | `playable-scenes` |
| Reactive 상태 · 구독 | `playable-reactive` |
| UI · 캔버스 · 카메라 스택 · UI 이펙트 | `playable-ui` |
| 오브젝트 풀 | `playable-object-pool` |
| 트윈 · UI 연출 | `playable-tweening` |
| 오디오 · 리소스 로드 | `playable-audio-resources` |
| 로컬라이제이션 · 폰트 | `playable-localization` |
| Playworks 빌드 · 빌드 제약 · luna.json · 입력 · 브라우저 검증 | `playworks-build` |
| 광고 생명주기 · Luna 일시정지 · CTA · `#if UNITY_LUNA` | `playworks-lifecycle` |
| 대시보드 변수 · `ConfigAsset` · 설정 에셋 | `playworks-config` |
| 분석 이벤트 | `playworks-analytics` |
| 텍스처 변환 결과 예측·검증 | `playworks-asset-conversion` |

## Common Pitfalls

- **에디터 Play 동작 ≠ Playworks 빌드 동작.** 터치 입력·에셋 압축·Luna API·렌더링·실행 순서는 빌드를 브라우저에서 확인한다.
- 에디터에서만 맞는 실행 순서(`[DefaultExecutionOrder]`, Script Execution Order)에 기댄 코드는 빌드에서 깨진다.
- 새 패키지·에셋을 "일단" 추가하면 그대로 번들 용량이 된다.

## Verify

라이브 Unity 에디터가 공식 Unity MCP(`UnityMCP`)로 연결돼 있다. 연결·Safe Mode·다중 에디터는 공식 `unity-cli` 스킬을 따른다.

1. `recompile` → `recompile_status` 폴링 → `console_status` + `console(level=warn)` 로 에러 0.
2. `editor_play` → 동작 확인 → `editor_stop`.
3. `capture_game_view`(Overlay UI 포함은 `source=screen`), `get_scene_hierarchy`.

도구 상세와 CLI 대체 경로는 [references/verification.md](references/verification.md).

## References

- [references/csharp-conventions.md](references/csharp-conventions.md) — 명명·구조·네임스페이스·폴더·예외·주석·로깅
- [references/verification.md](references/verification.md) — 공식 Unity MCP 검증 루프
- [references/official-skills-compatibility.md](references/official-skills-compatibility.md) — 공식 스킬 적용 가이드
