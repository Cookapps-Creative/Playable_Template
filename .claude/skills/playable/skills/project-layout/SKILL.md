---
name: project-layout
description: Use when deciding where a file, asset, skill, or agent output belongs, checking which namespace a folder maps to, starting a new ad project from this template, or looking up which skill covers a system in this playable-ad project — the tech stack, the _Frameworks folder layout, the folder-equals-namespace table, the persistent versus scene-bound manager architecture, how real projects take _Frameworks plus CLAUDE.md and .claude, the skill and agent locations, the Docs output folders, and the official Unity skill compatibility table. Korean triggers — 프로젝트 구조, 폴더, 네임스페이스, 어디에 두나, 새 프로젝트 시작, 아키텍처, 스킬 위치, 에이전트, Docs, 공식 스킬 호환.
---

# 프로젝트 구조

Playworks(Luna SDK)로 빌드하는 모바일 게임 **플레이어블 광고** Unity 템플릿. 결과물은 광고 네트워크에 올리는 단일 HTML/ZIP 이다.

## Scope

- 다루는 것: 기술 스택, 폴더와 네임스페이스, 매니저 배치, 새 프로젝트로 가져가는 법, 스킬·에이전트·산출물 위치, 스킬 찾기.
- 다루지 않는 것: 하드 제약 → `build-constraints`. 코드 형식 → `code-style`. 각 시스템의 API → 아래 "스킬 찾기".

## Critical Rules

- 실제 광고 프로젝트는 이 저장소를 클론하지 않는다. **`Assets/_Frameworks/`, `CLAUDE.md`, `.claude/`** 세 가지만 가져간다.
- **프로젝트 설정은 넘어가지 않는다** — ProjectSettings, URP 에셋(`Assets/Settings`), 품질 레벨, 패키지 목록, `luna.json`, TMP 리소스는 각 프로젝트의 것이다.
  템플릿에서 이 값들을 고치지 않는다. 점검이 필요하면 `PlayworksBuildValidator` 규칙이나 문서로 다룬다.
- 가져온 직후 **PlayableAds > Tools > Validate Luna Build** 를 한 번 돌린다 (→ `smoke-check`).
- 프레임워크와 게임 코드는 모두 `Assets/_Frameworks/` 아래에 둔다. 폴더 = 네임스페이스.
- 씬은 새로 만들지 않고 `InGameScene` 을 복제·수정한다.
- Claude Code 는 **프로젝트 루트에서** 띄운다 — 플러그인 스킬과 Unity CLI 가 모두 현재 폴더를 기준으로 찾는다.

## 새 프로젝트에 가져갈 때

| 받는 프로젝트가 갖출 것 | 확인 |
|---|---|
| Playworks 플러그인(`Packages/Playworks`), URP, uGUI | 없으면 컴파일되지 않는다 |
| TMP Essential Resources | 검증기 경고 |
| TMP 셰이더 Luna 패치 (**PlayableAds > Tools > Patch TMP Shaders For Luna**). 셰이더가 `Assets/TextMesh Pro/` 에 있어 `_Frameworks` 와 함께 넘어가지 않는다 | 검증기 경고 |
| Build Settings 에 `InGameScene`(또는 복제본) 등록 | 검증기 에러·경고 |
| Active Input Handling = Input Manager (Old) | 검증기 에러 |
| `luna.json` 의 `assets.export` 에 `resources` | 검증기 경고 |
| `luna.json` 의 `scripts.excludes` 에 프레임워크 스크립트 없음 | 검증기 에러 |
| `luna.json` 이 `UnityEngine.Shader.SetGlobalFloat` 를 스트리핑하지 않음 | 검증기 에러 |

`_Frameworks` 는 폴더 밖 에셋을 참조하지 않고(패키지 컴포넌트만), 커스텀 레이어·태그·소팅 레이어도 쓰지 않는다 (2026-11-23 확인).

## 기술 스택

| 항목 | 버전 |
|------|------|
| Unity | Unity 6 (6000.0.59f2) · URP · uGUI · 레거시 Input Manager |
| Playworks (Luna SDK) | 7.0.0 ~ 7.2.0 |
| 언어 | C# 7.3 (Luna Compiler V1 + Syntax Transformer. 지원 표는 `playworks-build`) |
| 에디터 연동 | 공식 Unity MCP (`unity mcp`, `com.unity.pipeline`) · Unity CLI |

## 폴더

| 경로 | 내용 |
|---|---|
| `Assets/_Frameworks/Scripts/{Core,Playworks,Utils}/` | 프레임워크 런타임 |
| `Assets/_Frameworks/Scripts/Editor/` | 에디터 툴 (`PlayworksBuildValidator`, `TmpShaderLunaPatcher`, 로컬라이제이션 에디터, Tween 미리보기) |
| `Assets/_Frameworks/Scripts/{Common,InGame}/` | 게임 코드 (+ 하위 `UI/`) |
| `Assets/_Frameworks/Scenes/InGameScene.unity` | 단일 씬. 매니저·카메라 스택(MainCam → InGameUICam)·캔버스가 미리 배치돼 있다 |
| `Assets/_Frameworks/Resources/UI/` | UI 프리팹 (타입 이름 = 파일명) |
| `Assets/_Frameworks/Resources/{Config,Localization}/` | `ConfigAsset` 에셋, `LocalString`/`LocalSprite` 테이블 |
| `Assets/_Frameworks/{Prefabs,Sprites,Sounds,Fonts,Animations,Materials,Models,Shaders}/` | 게임 콘텐츠. `Sounds/MainMixer.mixer` 는 BGM/SFX 그룹 |
| `Assets/_ThirdParty/` | 외부 에셋 (원본 구조 유지) |
| `luna.json` (루트) | 에셋 압축·스크립트 제외 목록. 프로젝트마다 다르다 |
| `Docs/` | 에이전트 산출물: `plans/`(기획서), `qa/`(스모크·리뷰 보고). Unity 가 임포트하지 않는다. 처음 쓸 때 만든다 |
| `.claude/skills/playable/` | 이 프로젝트 규약 스킬 (`/playable:이름`) |
| `.claude/skills/unity/` | Unity 공식 스킬 (`/unity:이름`) |
| `.claude/agents/` | planner / developer / designer / reviewer 에이전트 |
| `.claude/agent-memory/` | 에이전트별 메모리 (git 에 올리지 않는다) |

## 네임스페이스 — 폴더 = 네임스페이스

`Assembly-CSharp` 하나다 (asmdef 없음). **최상위 폴더 + 하위 1단계까지** 네임스페이스로 쓰고, 더 깊은 폴더는 한 단계 위로 합친다
(`InGame/UI/` → `InGame.UI`, `Core/Tweening/Extensions/` → `Core.Tweening`). `Editor/` 는 예외로 하위 폴더까지 전부 `Utils`.
타입과 같은 이름의 폴더는 복수형으로 짓는다 (`Characters`, `Animations`) — 네임스페이스가 `class Character`·`UnityEngine.Animation` 을 가린다.

| 폴더 (`Assets/_Frameworks/Scripts/` 기준) | 네임스페이스 | 내용 |
|------|-------------|------|
| `Core/` | `Core` | `ConfigManager`, `SingletonBehaviour<T>`, `Singletons`, `PlacedInScene`, `GamePause`, `InputIdleTracker`, `OrientationWatcher`, `GlobalEnums`, `AudioManager`, `ResourceManager`, `BaseCameraManager<T>` |
| `Core/Config/` | `Core.Config` | `ConfigAsset` |
| `Core/Localization/` | `Core.Localization` | `LocalizationManager`, `LocalString`/`LocalSprite`, `LocalizedTextTMP`/`LocalizedUIImage` |
| `Core/Pool/` | `Core.Pool` | `ObjectPoolManager`, `ObjectPool`, `PooledObject`, `PoolEntry`, `IPoolCallbacks` |
| `Core/Reactive/` | `Core.Reactive` | `ReactiveValue<T>`, `ReactiveList<T>`, `CompositeDisposable` |
| `Core/Tweening/` (하위 `Extensions/`, `UI/` 포함) | `Core.Tweening` | `Tween`, `TweenSequence`, `TweenManager`, `UITweenMotion`, `UITweenSequencer` |
| `Core/UI/` | `Core.UI` | `BaseUI`, `BaseUIManager<T>`, `SafeArea`, `SafeAreaBleed`, `TweenButton`, `UIAspectGuide`, `UIParticle`, `UITiledRawImage`, `FitContentScaler`, `TMPGradientOffset`, `OrientationLayoutSwitcher` |
| `Playworks/` | `Playworks` | `PlayworksManager`, `PlayableAnalytics`, `CTAButton` |
| `Playworks/Config/` | `Playworks.Config` | `AudioConfig`, `LocalizationConfig`, `SafeAreaConfig`, `EndCardConfig` |
| `Utils/` | `Utils` | `Log`, `CoroutineUtils`, `NumberFormatExtensions` |
| `Editor/` (하위 `Tweening/` 포함) | `Utils` | 에디터 툴 — `Assembly-CSharp-Editor`, Luna 의 `**/Editor/` 제외 규칙에도 걸린다. namespace `Editor` 는 `UnityEditor.Editor` 와 충돌해 쓰지 않는다 |
| `Common/Config/` (하위 `Character/` 포함) | `Common.Config` | `GameplayConfig`, `CharacterStats` 계층 |
| `InGame/` | `InGame` | `InGameManager`, `InGameCameraManager`, `InGameEnums`, `DamageText`/`DamageTextManager` |
| `InGame/Animations/` | `InGame.Animations` | `AnimationEventReceiver`, `AnimatorHash` |
| `InGame/Characters/` (하위 `Player/`, `Companion/`, `Enemy/` 포함) | `InGame.Characters` | `Character`, `*RuntimeStats`, `PlayerManager`, `EnemyManager` |
| `InGame/Interface/` | `InGame.Interface` | `IDamageable` |
| `InGame/UI/` | `InGame.UI` | `InGameUI`, `InGameUIManager`, `InGameHUD`, `TutorialUI`, `EndCardUI` |

## 아키텍처

**단일 씬**(`InGameScene`, Build Settings 에 이 씬 하나)이며 모든 매니저가 씬에 미리 배치돼 있다.

```
[영구 — DontDestroyOnLoad]                   [씬 종속 — 씬마다 재생성]
  ConfigManager (설정 에셋 레지스트리)         InGameManager
  PlayworksManager                             InGameUIManager
  AudioManager / ResourceManager               InGameCameraManager (MainCamera 에 부착)
  LocalizationManager / TweenManager           ObjectPoolManager
  GamePause   (timeScale·일시정지 단독 소유)    PlayerManager / EnemyManager
```

인스펙터 설정이 없는 매니저는 씬에 없어도 `Singletons.Get<T>()` 가 자동 생성한다. 설정이 필요하거나 씬 전용인 매니저는 `[PlacedInScene]` (→ `singleton`).

## 스킬 찾기

| 작업 | 스킬 (`playable:` 접두어) |
|------|------|
| 하드 제약 · 금지 API · 필수 구현 · 용량 | `build-constraints` |
| 코드 형식 · 명명 · 로깅 · 금지 패턴 대체표 | `code-style` |
| 공통 작업 규칙 · 확인 단계 · 게으른 사다리 | `work-rules` |
| 지난 문제·실수 기록 | `lessons` |
| 매니저 · 싱글턴 · 자동 생성 | `singleton` |
| 씬 구성 · 게임 흐름 · 일시정지 | `scene-structure` |
| Reactive 상태 · 구독 | `reactive` |
| UI · 캔버스 · 카메라 스택 · UI 이펙트 | `ui-system` |
| 오브젝트 풀 | `object-pool` |
| 트윈 · UI 연출 | `tweening` |
| 오디오 · 리소스 로드 | `audio-system` |
| 로컬라이제이션 · 폰트 | `localization` |
| Playworks 빌드 · 제약 상세 표 · `luna.json` · 입력 · 브라우저 검증 | `playworks-build` |
| 광고 생명주기 · Luna 일시정지 · CTA · `#if UNITY_LUNA` | `playworks-lifecycle` |
| 대시보드 변수 · `ConfigAsset` | `playworks-config` |
| 분석 이벤트 | `playworks-analytics` |
| 텍스처 변환 결과 예측·검증 | `playworks-asset-conversion` |
| 빌드 성능 측정 | `playworks-perf` |
| 코드 리뷰 | `review-code` |
| 컴파일·검증기·실행 확인, 에디터 구동 | `smoke-check` |
| 에셋·용량 감사 | `asset-audit` |

## Common Pitfalls

- 템플릿 저장소의 `luna.json`·ProjectSettings 가 "기본값으로 상속된다" 고 가정하지 않는다 — 넘어가지 않는다.
- 하위 2단계 이상(`Core.Tweening.Extensions` 등)은 네임스페이스로 쓰지 않는다. 폴더 이름이 타입과 겹치면 복수형으로 짓는다.
- 형제 네임스페이스(`InGame.UI` 에서 `InGame.Characters`)는 `using` 이 필요하다. 부모(`InGame`) 타입은 `using` 없이 보인다.
- 플러그인 스킬은 세션의 작업 폴더에서만 읽힌다. 하위 폴더에서 Claude Code 를 띄우면 `/playable:*` 가 보이지 않는다.

## References

- [references/official-skills-compatibility.md](references/official-skills-compatibility.md) — Unity 공식 스킬(`unity:*`) 적용 가이드: 그대로 사용 / 주의 / 사용 금지
- 플러그인 [`README.md`](../../README.md) — 스킬 형식 규약과 유지보수 표
