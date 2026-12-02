---
name: code-style
description: Use whenever writing, editing, or reviewing a C# file in this playable-ad project — CookApps naming (PascalCase, _camelCase private fields, is-prefixed bools, UPPER_SNAKE constants), file and class structure, 4-space indentation with braces on their own line, the LifeCycle-first region order, folder-equals-namespace, the forbidden-pattern replacement table, exception and comment rules, and Utils.Log logging with the [Class::Method] format. Korean triggers — 코드 규칙, 컨벤션, 명명, 네임스페이스, region, 로그, 로깅, 주석, 금지 패턴, 코드 스타일.
---

# 코드 규칙

모든 C# 파일에 적용되는 형식·관용구. 빌드를 깨는 하드 제약은 `build-constraints`, 아키텍처는 각 영역 스킬.

## Scope

- 다루는 것: 명명, 구조·포맷, 네임스페이스 규칙, 금지 패턴 대체표, 예외·주석, 로깅, 검토 체크리스트.
- 다루지 않는 것: 폴더별 네임스페이스 표 → `project-layout`. 빌드 제약 → `build-constraints`. 작업 태도 → `work-rules`.

## Critical Rules

- 로그는 **`Utils.Log`** 만. 포맷은 `[클래스명::메서드명] 내용`.
- private/protected 필드는 `_camelCase`, public 필드 금지 (`[LunaPlaygroundField]` 예외).
- **폴더 = 네임스페이스**, 전역 네임스페이스 금지.
- 주변 코드의 스타일을 따른다 — 고치는 파일이 이미 다른 관례를 쓰면 그 파일에 맞춘다.

## 명명

- 클래스/구조체/enum, public 필드, 메서드 → `PascalCase`
- private/protected 필드 → `_camelCase` (`m_` 금지, `_` 만)
- 인자/로컬 변수 → `camelCase` · 인터페이스 → `IPascalCase` · 상수 → `UPPER_SNAKE_CASE`
- `bool` 은 `is` 접두어. 멤버는 `private [SerializeField]` 후 프로퍼티로 노출 (public 필드 금지)
  - 예외: `ConfigAsset` 서브클래스의 `[LunaPlaygroundField]` 필드는 대시보드 노출을 위해 public.
    `[SerializeField] private` 도 노출되므로 프로퍼티로 읽히는 클래스(`CharacterStats` 계층)는 private 을 쓴다
- Unity UI 오브젝트 이름 접두어: `txt`(Text) `img`(Image) `rimg`(RawImage) `panel` `mask` `btn`(Button) `toggle`
  `slider` `scrollBar` `dropdown` `inputField` `canvas`

## 구조 / 포맷

- 파일명 = 클래스명, 한 파일 한 클래스, 500줄 이상이면 분리 검토
- 클래스 내 순서: 필드 → 프로퍼티 → 생성자 → 메서드
- 들여쓰기 **공백 4칸** (TAB 금지), `{}` 는 단독 줄, `if`/`for` 뒤 항상 중괄호
- 메서드 1~25줄, 단일 책임, 인자 4~5개 이하
- 매직넘버·하드코딩 문자열 금지(`const`/`readonly`, `string.Empty`), 컬렉션은 `null` 대신 빈 컬렉션 반환
- `#region` 사용 시 `LifeCycle` 영역을 최상단에 배치

## 네임스페이스

- 새 파일은 위치한 폴더의 네임스페이스로 감싼다. **최상위 + 하위 1단계까지** 쓰고 더 깊은 폴더는 위로 합친다
  (`InGame/UI/` → `InGame.UI`, `Core/Tweening/UI/` → `Core.Tweening`). 타입과 같은 이름의 폴더는 복수형으로 짓는다
  (`Characters`, `Animations`). 폴더별 표는 `project-layout`.
- 다른 네임스페이스 타입은 `using` 으로 가져온다 (상위 `Core` 의 타입은 `Core.UI` 안에서 `using` 없이 보이지만, 형제 `Core.Config` 는 `using` 이 필요하다).
- 에디터 전용 코드는 `Scripts/Editor/` (네임스페이스 `Utils`). 런타임 internal 멤버는 `Scripts/AssemblyInfo.cs` 의
  `InternalsVisibleTo("Assembly-CSharp-Editor")` 로 보인다.

## 금지 패턴

| 금지 | 대신 사용 |
|------|----------|
| `UnityEngine.Debug.Log` | `Log.Info / Warning / Error` (`Utils`) |
| `Resources.Load` 직접 호출 | `Singletons.Get<ResourceManager>().Load<T>()` |
| `FindObjectOfType` / `Manager.Instance` 남용 | `Singletons.Get<T>()` (정리 코드는 `Singletons.TryGet`) |
| 매니저에 `Awake`/`OnDestroy` 선언 | `OnSingletonAwake` / `OnSingletonDestroy` override |
| `Time.timeScale` 직접 대입 | `GamePause.SetBaseTimeScale` / `Pause` / `Resume` |
| `SceneManager.LoadSceneAsync` | 동기 `SceneManager.LoadScene` (씬을 다시 로드하는 게임은 로드 전 `GamePause` 해제) |
| `Instantiate` / `Destroy` (반복 오브젝트) | `ObjectPoolManager` (`PooledObject` + `PoolEntry`) |
| `AudioSource` 직접 생성·제어 | `AudioManager` + `BGMType` / `SFXType` |
| `Luna.Unity.LifeCycle` 직접 호출 | `PlayworksManager` (게임 코드는 `InGameManager` 경유) |
| `Luna.Unity.Analytics.*` 직접 호출 | `PlayableAnalytics.Track(PlayableAnalyticsEvent)` |
| DOTween API | 커스텀 `Tween` / `TweenSequence`, `UITweenMotion` |
| Addressables | `ResourceManager` (`Resources/` 동기 로드) |
| `TMP_Text.text` 직접 대입(로컬라이징 대상) | `LocalizedTextTMP` + 테이블 Key |
| `async`/`await`(게임플레이·연출), `record`, C# 8+ 패턴 매칭 확장, `^`/`..` | 코루틴·`CoroutineUtils`·콜백, 일반 class/struct, `is T x`·switch 문 |

## 예외 · 주석

- 빈 `catch` 금지, 일반 `catch(Exception)` 대신 구체 예외. 모든 메서드에 `try-catch` 를 두르지 않는다 — 프로그래밍으로 막을 수 없는 오류에만.
- 커스텀 예외는 `ApplicationException` 상속.
- 주석은 `//` `///` 만(`/* */` 금지). 기존 코드를 주석 처리해 남기지 말고 삭제한다(이력은 git).
- 의도적 지름길은 천장을 표시한다: `// SIMPLIFIED: 광고용 단일 난이도만 처리. 필요 시 여기서 확장.`

## 로깅 — `Utils.Log`

```csharp
Log.Verbose / Debug / Info   // [Conditional("UNITY_EDITOR")] — 빌드에서 호출 자체가 제거됨
Log.Warning / Error          // 빌드에도 포함 → Luna/WebGL 브라우저 콘솔에 출력

Log.Info("[InGameManager::OnGameStarted] 게임 시작");
Log.Error("[EndCardUI::SetInfo] EndCardUIData is null.");
```

- 빌드에도 남는 `Warning`/`Error` 는 용량·콘솔 노이즈이므로 **실제 문제에만** 쓴다. 진행 로그는 `Info` 이하로.
- 로거는 `Utils.Log` 다 — `UnityEngine.Logger` 와 이름이 겹치지 않으므로 별칭이 필요 없다.

## 검토 체크리스트

1. `Debug.Log` 가 없는가. 로그 포맷이 `[클래스::메서드]` 인가.
2. 네임스페이스가 폴더와 맞는가. 전역 네임스페이스가 없는가.
3. 금지 패턴 표의 왼쪽 열이 새로 들어오지 않았는가.
4. `Update` 안에 할당·탐색(`GetComponent`, `Find*`, 문자열 결합)이 없는가.
5. 매니저의 생명주기가 `OnSingletonAwake`/`OnSingletonDestroy` 이고 `base` 를 부르는가.

## References

- [references/solid-in-this-framework.md](references/solid-in-this-framework.md) — 이 프레임워크의 SOLID 적용 예 (재사용·확장되는 코드에만)
- `build-constraints` · `project-layout` · `work-rules`
