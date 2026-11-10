# C# 컨벤션 (CookApps) · 로깅

## 명명

- 클래스/구조체/enum, public 필드, 메서드 → `PascalCase`
- private/protected 필드 → `_camelCase` (`m_` 금지, `_` 만)
- 인자/로컬 변수 → `camelCase` · 인터페이스 → `IPascalCase` · 상수 → `UPPER_SNAKE_CASE`
- `bool` 은 `is` 접두어. 멤버는 `private [SerializeField]` 후 프로퍼티로 노출 (public 필드 금지)
  - 예외: `ConfigAsset` 서브클래스의 `[LunaPlaygroundField]` 필드는 대시보드 노출을 위해 public.
    `[SerializeField] private` 도 노출되므로 프로퍼티로 읽히는 클래스(`CharacterStats` 계층)는 private 을 쓴다

## 구조 / 포맷

- 파일명 = 클래스명, 한 파일 한 클래스, 500줄 이상이면 분리 검토
- 클래스 내 순서: 필드 → 프로퍼티 → 생성자 → 메서드
- 들여쓰기 **공백 4칸** (TAB 금지), `{}` 는 단독 줄, `if`/`for` 뒤 항상 중괄호
- 메서드 1~25줄, 단일 책임, 인자 4~5개 이하
- 매직넘버·하드코딩 문자열 금지(`const`/`readonly`, `string.Empty`), 컬렉션은 `null` 대신 빈 컬렉션 반환
- `#region` 사용 시 `LifeCycle` 영역을 최상단에 배치

## 네임스페이스 — 폴더 = 네임스페이스

프레임워크와 게임 코드는 모두 `Assets/_Frameworks/Scripts/` 아래(`Assembly-CSharp`, asmdef 없음)에 있고,
그 아래 폴더 경로가 곧 네임스페이스다. **하위 폴더는 1단계까지만** 네임스페이스로 쓴다
(`Core/UI/Effect/` → `Core.UI`) — `UnityEngine.UI`·`Camera`
등과의 이름 충돌을 피하기 위해서다. 전역 네임스페이스는 쓰지 않는다.

| 폴더 (`Assets/_Frameworks/Scripts/` 기준) | 네임스페이스 | 내용 |
|------|-------------|------|
| `Core/` | `Core` | `ConfigManager`, `Config/ConfigAsset`, `SingletonBehaviour<T>`, `Singletons`, `PlacedInScene`, `GamePause`, `InputIdleTracker`, `OrientationWatcher`, `GlobalEnums`, `AudioManager`, `ResourceManager`, `BaseCameraManager<T>` |
| `Core/Localization/` | `Core.Localization` | `LocalizationManager`, `LocalString`/`LocalSprite`, `LocalizedTextTMP`/`LocalizedUIImage` |
| `Core/Pool/` | `Core.Pool` | `ObjectPoolManager`, `ObjectPool`, `PooledObject`, `PoolEntry`, `IPoolCallbacks` |
| `Core/Reactive/` | `Core.Reactive` | `ReactiveValue<T>`, `ReactiveList<T>`, `CompositeDisposable` |
| `Core/Tweening/` | `Core.Tweening` | `Tween`, `TweenSequence`, `TweenManager`, `UITweenMotion`, `UITweenSequencer` |
| `Core/UI/` | `Core.UI` | `BaseUI`, `BaseUIManager<T>`, `SafeArea`, `SafeAreaBleed`, `TweenButton`, `UIAspectGuide`, `UIParticle`, `UITiledRawImage`, 이펙트 |
| `Playworks/` | `Playworks` | `PlayworksManager`, `PlayableAnalytics`, `CTAButton`, `Config/{AudioConfig, LocalizationConfig, SafeAreaConfig, EndCardConfig}` |
| `Utils/` | `Utils` | `Log`, `CoroutineUtils`, `NumberFormatExtensions`(`ToUnitString` — 1.50K/26.9K 축약) |
| `Editor/` | `Utils` | 에디터 툴 (`PlayworksBuildValidator`, 로컬라이제이션 에디터, Tween 미리보기, `AnimationFrameCapture`) — `Assembly-CSharp-Editor` |
| `{Common|InGame}/` | 폴더명 | 게임 코드 (`Common/Config/GameplayConfig` 등 게임 카테고리, InGame 매니저·UI) |

- 새 파일은 위치한 폴더의 네임스페이스로 감싸고, 다른 네임스페이스 타입은 `using` 으로 가져온다.
  (상위 네임스페이스 `Core` 의 타입은 `Core.UI` 안에서 `using` 없이 보인다)
- 로거는 `Utils.Log` 다 — `UnityEngine.Logger` 와 이름이 겹치지 않으므로 별칭이 필요 없다.
- 에디터 전용 코드는 `Scripts/Editor/` 에 둔다 (Unity 특수 폴더 → `Assembly-CSharp-Editor`, Luna 의 `**/Editor/` 제외 규칙에도 걸린다).
  런타임 internal 멤버는 `Scripts/AssemblyInfo.cs` 의 `InternalsVisibleTo("Assembly-CSharp-Editor")` 로 보인다.

## Unity UI 오브젝트 이름 접두어

`txt`(Text) `img`(Image) `rimg`(RawImage) `panel` `mask` `btn`(Button) `toggle`
`slider` `scrollBar` `dropdown` `inputField` `canvas`

## 폴더 구조

```
Assets/_Frameworks/           프레임워크 + 게임 콘텐츠
  Scripts/Core/ Playworks/ Utils/        프레임워크 런타임
  Scripts/Editor/                        에디터 툴
  Scripts/{Common|InGame}/               게임 코드 (+ 하위 UI/)
  Sounds/MainMixer.mixer                 BGM/SFX 그룹 (씬의 AudioManager 에 연결)
  Resources/UI/             UI 프리팹 (타입 이름 = 파일명)
  Resources/Localization/   LocalString 테이블
  Scenes/ Prefabs/ Sprites/ Sounds/ Fonts/ Animations/ Materials/ Models/ Shaders/
Assets/_ThirdParty/         외부 에셋 (원본 구조 유지)
```

## 예외 처리

- 빈 `catch` 금지, 일반 `catch(Exception)` 대신 구체 예외
- 모든 메서드에 `try-catch` 금지 — 프로그래밍으로 막을 수 없는 오류에만
- 커스텀 예외는 `ApplicationException` 상속

## 주석

- `//` `///` 만(`/* */` 금지)
- 기존 코드를 주석 처리해 남기지 말고 삭제(이력은 git)

## 로깅 — `Utils.Log`

```csharp
Log.Verbose / Debug / Info   // [Conditional("UNITY_EDITOR")] — 빌드에서 호출 자체가 제거됨
Log.Warning / Error          // 빌드에도 포함 → Luna/WebGL 브라우저 콘솔에 출력
```

포맷은 **`[클래스명::메서드명] 내용`**. 두 번째 인자로 태그를 줄 수 있다.

```csharp
Log.Info("[InGameManager::OnGameStarted] 게임 시작");
Log.Error("[EndCardUI::SetInfo] EndCardUIData is null.");
```

- 빌드에도 남는 `Warning`/`Error` 는 용량·콘솔 노이즈이므로 **실제 문제에만** 쓴다.
- 진행 로그는 `Info` 이하로.
