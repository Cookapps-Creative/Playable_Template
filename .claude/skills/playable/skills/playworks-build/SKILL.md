---
name: playworks-build
description: Use when building or deploying the playable ad with Playworks (Luna SDK), checking a change against the hard build constraints, optimizing bundle size, fixing touch input that works in the Editor but not in the browser, configuring asset compression, or running the browser verification checklist — the constraint table (C# 7.3 plus select 8/9 syntax, no network/threads, async only outside the game loop, no runtime camera stack, no stencil Mask/custom UI shaders, no .jslib), EventSystem input module, luna.json compression rules that override Unity import settings, the Playworks build window, and what to verify in the browser. Use instead of the generic unity:optimize-web skill. Korean triggers — 빌드, 배포, 번들 크기, 용량, 압축, luna.json, 터치 안 됨, 입력, 빌드 제약, 브라우저 확인, Playworks, Luna.
---

# Playworks (Luna SDK) Build

플레이어블은 Playworks(Luna SDK)로 HTML/ZIP 빌드되어 광고 네트워크에 배포된다. Luna 는 C# 을 JS 로 변환하는
자체 파이프라인이라 일반 WebGL 빌드와 제약이 다르다 — 공식 `unity:optimize-web` 권고는 적용되지 않는다.

## Scope

- 다루는 것: 빌드 제약 표, 빌드 실행, EventSystem 입력, `luna.json` 에셋 압축, 브라우저 검증 체크리스트.
- 다루지 않는 것: 광고 생명주기·CTA·`#if UNITY_LUNA` → `playworks-lifecycle`. 대시보드 변수 → `playworks-config`.
  분석 이벤트 → `playworks-analytics`. 텍스처 변환 결과 재현 → `playworks-asset-conversion`. 빌드 성능 측정 → `playworks-perf`.

**핵심 파일** — 루트 `luna.json` · `Scripts/Editor/PlayworksBuildValidator.cs` · 씬 `EventSystem`(`StandaloneInputModule`)

## Critical Rules

- **번들 2~5MB** (네트워크마다 다름). 텍스처·오디오·폰트가 대부분을 차지한다.
- 네트워크 요청, 비동기 로드, `Thread`/멀티스레딩, `PlayerPrefs`/파일 I/O **전부 금지**. `async`/`await` 는 게임플레이 로직에 쓰지 않는다(아래 표).
- **런타임 URP 카메라 스택 조작 불가**, **`[DefaultExecutionOrder]` 미지원**.
- EventSystem 은 **`Standalone Input Module`**.
- **에셋 압축은 `luna.json` 이 결정** — Import Settings 변경은 빌드에 반영 안 됨.
- **에디터 Play 동작 ≠ 빌드 동작** — 입력·압축·Luna API·렌더링·실행 순서 관련 변경은 브라우저 확인까지가 완료다.

## 빌드 제약

| 영역 | 제약 |
|------|------|
| 언어 | **C# 7.3**(Compiler V1 + Syntax Transformer). 추가 허용: `??=`, readonly 멤버, static 로컬 함수, using 선언, target-typed `new`, 람다 discard. 불가: `record`, C# 8+ 패턴 매칭 확장, `^`/`..`, async 스트림, 기본 인터페이스 메서드. 못 바꾸는 구문은 LP2008 로 드러난다. Compiler V2(`enableLunaCompilerV2`)는 C# 9 까지 받지만 기본 off — 켜지 않는다 (V1 의 전처리 단계라 출력 JS 가 같아 성능·용량 이점이 없고, 얻는 건 패턴 매칭 확장 문법뿐) |
| 크기 | 텍스처 압축, 불필요 에셋 금지, 오디오는 짧고 모노 |
| 네트워크 | 런타임 외부 요청(CDN/API) 금지. 모든 에셋은 빌드 시점 포함 |
| 로드 | `ResourceManager.Load<T>()`(동기)만. 씬은 동기 `SceneManager.LoadScene` |
| 스레드·async | `Thread`/멀티스레딩 불가. `async`/`await` 는 빌드는 되지만 `Task.Delay` 가 `setTimeout`, continuation 이 `setImmediate` 로 돌아 **프레임 루프 밖**에서 실행된다 — `timeScale`·`GamePause`·백그라운드 탭 스로틀과 무관하고 Update 와 순서 보장이 없다. 게임플레이·연출에는 코루틴/`CoroutineUtils`/콜백을 쓴다. 성능 이점은 없다(상태 머신+`Task` 할당이 코루틴보다 크다). `async void` 의 예외는 유실된다 |
| 저장소 | `PlayerPrefs`·파일 I/O 불가 |
| 실행 순서 | `[DefaultExecutionOrder]`·Script Execution Order 미동작 — Awake 에서 다른 매니저 값을 읽지 않는다 |
| 카메라 | `cameraStack.Add/Remove` 미동작 → `InGameScene` 에 미리 구성 |
| 렌더링 | UGUI 스텐실 `Mask`·커스텀 UI 셰이더가 제대로 그려지지 않음 (예외: TMP 셰이더 `_LunaTmpFix` 패치 → `localization`). Coffee `UIParticle` 패키지 미지원 → 자체 `Core.UI.UIParticle`. `Image`(Tiled) 는 반복 없이 늘어남 → `UITiledRawImage`. alpha 0 UI 도 그대로 그려짐(숨기려면 `Canvas.enabled=false`). 처음 켜진 하위 캔버스의 `overrideSorting` 무시 → `BaseUIManager` 가 다음 프레임에 재적용 |
| JS | `.jslib` 는 Luna 컴파일러가 dead code 로 제거 |
| Luna API | `Luna.Unity.*` 는 `#if UNITY_LUNA` (→ `playworks-lifecycle`) |
| 물리 | 불필요 Rigidbody/Collider 자제 |

## 빌드 실행

Playworks 창(Window > Luna/Playworks)에서 빌드한다. 별도 빌드 메뉴나 DEV/TEST/REAL 심볼은 없다 (APK 빌드용 `BuildManager` 는 제거됨). 산출물은 `LunaTemp/` 아래, 에셋별 크기는 `LunaTemp/stage3/stats.json`(base64 기준).

## EventSystem · 입력

Luna WebGL 입력 브릿지는 **레거시 Input Manager** 기반이라 `InputSystemUIInputModule` 로는 터치가 전달되지 않는다.

1. 씬 `EventSystem` 의 Input Module 을 **`Standalone Input Module`** 로 (`InGameScene` 은 설정돼 있음. 수동 추가분은 확인).
   공식 MCP: `find_gameobjects`(component `EventSystem`) → `remove_component`/`add_component`.
2. `Player > Active Input Handling` 은 **"Input Manager (Old)" 또는 "Both"** (`get_player_settings`).

## 에셋 압축 — `luna.json`

Playworks 빌드는 인스펙터 **Import Settings 를 전부 무시**하고 루트 `luna.json` 규칙대로 모든 에셋을 재인코딩한다.

- `luna.json` 은 Playworks Editor(Window > Luna/Playworks)에서 편집하는 편이 안전하다 (창 재오픈 시 수동 편집이 덮어쓰일 수 있음).
- `Packages/Playworks/config.json` 은 템플릿/디폴트 — 건드리지 않는다.
- **`format: "png32"` 라도 알파 없는 텍스처는 JPEG 로 나간다** → 결과 예측은 `playworks-asset-conversion`.
- 폰트 글리프는 `font.alphabet` 으로 제한한다 (→ `localization`).

## 브라우저 검증 체크리스트

빌드 후 브라우저(모바일 에뮬레이션 포함)에서 확인한다. 에디터에서 검증 불가한 항목이다.

- **입력**: 터치로 시작·버튼·드래그가 되는가 (마우스 아닌 터치 이벤트).
- **생명주기**: 첫 터치에 `GameStarted`, 종료 시 `GameEnded`·엔드카드, CTA 클릭 → 스토어 (`playworks-lifecycle`).
- **대시보드 변수**: 그룹·라벨이 뜨고 값 변경이 반영되는가. 프리팹을 거쳐 간접 참조된 에셋도 포함됐는가 (`playworks-config`).
- **렌더링**: 마스크·커스텀 셰이더·`UIParticle`·카메라 스택(UI 오버레이) 이 에디터와 같은가.
- **TMP 글자**: 첫 화면부터 작은 글자 가장자리가 계단지지 않는가. Bold·외곽선·그림자(Underlay), `TMP_SDF-Mobile` 을 쓰는 폰트도 본다. 계단지면 셰이더 패치와 `luna.json` 의 `SetGlobalFloat` 스트리핑을 확인한다 (`localization`).
- **SafeArea**: 세로/가로 에뮬레이션에서 여백이 적용되는가.
- **용량·화질**: 총 번들 크기, `stats.json` 상위 에셋, 텍스처 밴딩 (`playworks-asset-conversion`).
- **분석**: 투입 경로에 맞는 이벤트가 찍히는가 (`playworks-analytics`).

## 업로드 전 체크리스트

- **용량 한도** (네트워크별, 압축 전 HTML 기준): Meta 단일 HTML 2MB(zip 5MB·100파일) · AdColony 2MB · TikTok 3MB(zip + config.json) · Tencent 3MB · Moloco 3KB 태그(CDN) · 그 외 대부분 5MB.
  Playworks 의 "Build & Estimate size" 와 업로드 후 Publish 페이지의 네트워크별 경고(노랑·빨강)로 확인한다. Develop 빌드 크기는 압축이 빠져 있어 기준이 아니다.
- **스토어 URL**: Unity Ads 는 iOS·Android 둘 다 필수, iOS 는 `apps.apple.com` 도메인만. Player Settings 아이콘도 필수.
- **TikTok**: `playable_languages`(en/ja/ko/zh-Hant)와 orientation 지정 필수. Tencent 도 orientation 필수.
- **PHC(Playable Health Check)**: Red 는 빌드 실패·리젝 위험, Amber 는 확인. TMP 버전 경고가 흔하다.
- **기기 확인**: 빌드 URL 에 `/?fps` 로 FPS 오버레이, Performance Indicator(RAM 256MB 이하·추정 FPS 30 이상이 Good), 원격 디버깅은 console.re 토큰.
  구간별 fps·드로우·텍스처·콘솔 수치는 `playworks-perf` 스크립트로 Develop 빌드(`LunaTemp/stage4/develop`)나 실기기에서 잰다.
- **에디터 사전 점검**: 메뉴 **PlayableAds > Tools > Validate Luna Build** — 패키지(Timeline/InputSystem 에러, AI Navigation/VFX Graph 경고)·Active Input Handling·색 공간(Linear 면 WebGL2 확인)·Build Settings 씬·URP 에셋(HDR, Rendering Path)·TMP 폰트(Dynamic 아틀라스, 폴백 체인 포함)·EventSystem 모듈·씬 매니저·금지 API(`goto`·소멸자 포함)·DLL·파티클 수·Spot Light·스프라이트 Mesh Type(Tight)·마스크·`luna.json`(Resources export, 프레임워크 스크립트 제외 여부)을 한 번에 본다. 프로젝트 설정은 `_Frameworks` 폴더와 함께 넘어가지 않으므로, 폴더를 옮겨 온 직후 한 번 돌린다.

## Common Pitfalls

- 터치가 전혀 안 먹으면 거의 항상 Input Module 문제다 (에디터에선 마우스로 정상 동작해 놓치기 쉽다).
- `luna.json` 의 `force*`(`forceUncompressed`/`forceBase64`)는 디버깅 외 켜지 않는다 (용량 폭증).
- 에디터에서만 맞는 실행 순서(`[DefaultExecutionOrder]`)에 기댄 코드는 빌드에서 조용히 깨진다.

## Verify

- 에디터 사전 점검: **PlayableAds > Tools > Validate Luna Build** 실행 후 에러 0. 그 외 `get_player_settings`(Active Input Handling), EventSystem 모듈, 콘솔 에러 0, 금지 API grep.
- 빌드 후 위 체크리스트.

## References

- [references/luna-json.md](references/luna-json.md) — 텍스처·오디오·메쉬·애니메이션·폰트 필드와 튜닝 가이드
- `playworks-lifecycle` · `playworks-config` · `playworks-analytics` · `playworks-asset-conversion` · `playworks-perf`
