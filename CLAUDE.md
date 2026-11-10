# Playable_Template

원본 저장소: `Cookapps-Creative/Playable_Template` (`main` 브랜치)

Playworks(Luna SDK)로 빌드하는 **모바일 게임 플레이어블 광고** Unity 템플릿. 결과물은 광고 네트워크에 올리는
단일 HTML/ZIP 이다. **모든 코드·설정 변경은 Luna 빌드 제약을 통과해야 한다.** 에디터에서 동작해도 빌드에서
깨질 수 있다는 전제로 작업한다.

## 환경

- Unity 6000.0.59f2 / URP / uGUI / 레거시 Input Manager (UI 입력은 `StandaloneInputModule`)
- 빌드: Playworks (Luna SDK 7.x) — C# 을 JS 로 변환하는 자체 파이프라인, **C# 7.3**(Compiler V1 + Syntax Transformer; `??=`·target-typed `new` 등 8/9 일부 허용, 지원 표는 `playworks-build`)
- 프레임워크·게임 코드 모두 `Assets/_Frameworks/` (`Assembly-CSharp`, asmdef 없음). 새 광고 프로젝트는 이 저장소를 **클론(또는 GitHub 템플릿)** 해서
  시작하고, 어떤 파일이든 자유롭게 수정한다. 선행 설치: Playworks 플러그인(`Packages/Playworks`), TMP Essential Resources.
- 프레임워크: `Assets/_Frameworks/Scripts/{Core|Playworks|Utils}/` + 에디터 툴 `Scripts/Editor/`.
  게임 코드: `Assets/_Frameworks/Scripts/{Common|InGame}/`
- 폴더 = 네임스페이스 (`Core`, `Core.UI`, `Core.Pool`, `Playworks`, `Utils`, `InGame` …). 문서의 `Core/…` 경로는 `Assets/_Frameworks/Scripts/` 기준
- 씬: 단일 씬 `Assets/_Frameworks/Scenes/InGameScene.unity` (Build Settings 에 이 씬 하나). 매니저·카메라 스택(MainCam → InGameUICam)·캔버스가 모두 미리 배치돼 있다
- 빌드 설정: 루트 `luna.json` (에셋 압축·스크립트 제외 목록)

## 스킬 사용 규칙

- 코드 작성·수정·리뷰 전에 **`playable-project-rules` 스킬을 먼저 로드**한다. 시스템별 상세는 그 스킬의 Skill Routing 을 따른다
  (`playable-*`, `playworks-*`).
- Unity 공식 스킬과 규칙이 충돌하면 **프로젝트 스킬이 우선**한다.
  분류표: `.claude/skills/playable-project-rules/references/official-skills-compatibility.md`
- 다음 공식 스킬은 이 프로젝트 제약과 충돌하므로 **사용하지 않는다**. 사용자가 명시적으로 요청하면 충돌 이유를 먼저 알린다.
  - `localization` (Unity Localization 패키지 + Addressables) → `playable-localization`
  - `optimize-web` (일반 WebGL 빌드) → `playworks-build`
  - `build-live-game`, `setup-multiplayer-services`, `setup-vivox-voice-chat` (외부 네트워크)
  - `implement-in-app-purchases`, `levelplay-unity-integration` (IAP·광고 SDK — 이 프로젝트는 광고 그 자체)
  - `ui-uitk` (런타임 UI 는 uGUI 만), `new-unity-project`, `migrate-birp-to-urp`, `asset-transformer-toolkit`

## 절대 금지 (빌드 실패 또는 광고 동작 불가)

- **Luna 미지원 문법**: `record`, C# 8+ 패턴 매칭 확장, 인덱스/범위(`^`/`..`), async 스트림, 기본 인터페이스 메서드. `Thread`·멀티스레딩 금지.
  `async`/`await` 는 지원되지만 브라우저 타이머(`setTimeout`/`setImmediate`)로 돌아 프레임·`timeScale`·일시정지와 무관하게 실행된다 → 게임플레이 로직에는 쓰지 않는다 (코루틴·`CoroutineUtils`·콜백).
- **네트워크·저장소**: `UnityWebRequest`, `HttpClient`, `PlayerPrefs`, 파일 I/O. 모든 에셋은 빌드에 포함.
- **비동기 로드**: `Resources.LoadAsync`, `LoadSceneAsync`, Addressables → `ResourceManager.Load<T>()`, 동기 `SceneManager.LoadScene`.
- **실행 순서 의존**: `[DefaultExecutionOrder]`·Script Execution Order 는 Luna 에서 동작하지 않는다 → Awake 에서 다른 매니저 값을 읽지 않는다.
- **런타임 카메라 스택 조작** (`cameraStack.Add/Remove`), **UGUI 스텐실 Mask·커스텀 UI 셰이더**, Coffee `UIParticle` 패키지(→ 자체 `Core.UI.UIParticle`), `.jslib`.
- **SDK 직접 호출**: `Luna.Unity.LifeCycle`·`Luna.Unity.Analytics` → `PlayworksManager`·`PlayableAnalytics`. 기타 `Luna.Unity.*` 는 `#if UNITY_LUNA`.
- **DOTween**, `Debug.Log` (→ `Utils.Log`), 반복 오브젝트의 `Instantiate`/`Destroy` (→ `ObjectPoolManager`), `Time.timeScale` 직접 대입 (→ `GamePause`).

## 필수 구현

- 매니저는 `SingletonBehaviour<T>` 상속 + `Singletons.Get<T>()` 로 접근, 생명주기는 `OnSingletonAwake`/`OnSingletonDestroy`.
  인스펙터 설정이 있거나 씬 전용이면 `[PlacedInScene]`.
- 게임 시작/종료는 `InGameManager.OnGameStarted()` / `OnGameEnded(bool)` 경유 (Luna 생명주기·분석 이벤트 자동 발화).
- UI 는 씬별 UI 베이스 상속 + UIManager 로만 열고 닫는다. 프리팹은 `Resources/UI/{타입명}`.
- 튜닝 값은 `ConfigAsset`(ScriptableObject) 서브클래스 에셋(`Resources/Config/`)에 두고 `Singletons.Get<ConfigManager>().Get<T>()` 로 읽는다.
  대시보드에 노출할 필드만 `[LunaPlaygroundField]`. 프레임워크 카테고리는 `Scripts/Playworks/Config/`, 게임 카테고리는 `Scripts/Common/Config/`.
- 로컬라이징 대상 텍스트는 `LocalizedTextTMP` + 테이블 Key.
- 씬은 새로 만들지 않고 `InGameScene` 을 복제·수정한다 (카메라 스택·캔버스·입력 모듈이 미리 구성돼 있다).

## 용량 한도

- 번들 **2~5MB** (광고 네트워크마다 다름). 새 패키지·에셋 추가는 곧 용량이다 — 추가 전 사용자 확인.
- 에셋 압축은 **`luna.json`** 이 결정한다 (Unity Import Settings 는 빌드에 반영 안 됨).
  텍스처 결과 예측은 `playworks-asset-conversion` 스킬.

## 작업 방식

- Editor 조작(씬·프리팹·설정)은 hand-edit 대신 **공식 Unity MCP**(`UnityMCP`) / `unity-cli` 스킬을 사용한다.
  MCP 설정은 루트 `.mcp.json`(`unity mcp`)이며 Unity CLI 설치가 전제다.
- 코드 변경 후 `recompile` → `console(level=warn)` 에러 0 → `editor_play` 로 확인한다
  (`.claude/skills/playable-project-rules/references/verification.md`).
- 새 기능을 추가한 뒤에는 위 금지 API 를 grep 으로 확인하고, 위반이 있으면 **파일:라인 / 위반 조항 / 수정안**으로 보고한다.
- 입력·압축·Luna API·렌더링·실행 순서에 관련된 변경은 **Playworks 빌드를 브라우저에서 확인**해야 완료다.
- 스킬은 코드보다 쉽게 낡는다 — 프레임워크 API·구조를 바꾸면 해당 스킬도 함께 갱신한다 (`.claude/skills/README.md` 유지보수 표).
