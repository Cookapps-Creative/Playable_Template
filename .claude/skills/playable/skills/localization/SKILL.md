---
name: localization
description: Use when localizing text or images, adding a string or sprite key, adding a language, or wiring TMP fonts in this playable-ad project — the custom LocalString/LocalSprite tables under Resources/Localization, LocalizedTextTMP and LocalizedUIImage components, LocalizationManager language resolution (ko/en/jp/tw) from the Playworks dashboard or device, and single-TMP-font-with-fallback subsetting. Use this instead of the official unity:localize-unity-project skill, which relies on the Unity Localization package and Addressables that this project forbids. Korean triggers — 로컬라이징, 다국어, 번역, 언어 추가, 문구 키, 스프라이트 테이블, 폰트, 폴백, 서브셋.
---

# Playable Localization

UI 문구는 **`LocalString` 테이블에 Key 로 등록**하고 `LocalizedTextTMP` 가 조회해 반영한다. 언어별로 바뀌는
이미지는 `LocalSprite` 테이블 + `LocalizedUIImage`. 폰트는 단일 TMP 폰트 + 폴백 체인.

## Scope

- 다루는 것: 언어 결정, 문자열·스프라이트 테이블, 적용 컴포넌트, 언어 추가, 폰트 서브셋.
- 다루지 않는 것: 공식 `unity:localize-unity-project` 스킬(Unity Localization 패키지 + Addressables) — **사용하지 않는다.**

**핵심 파일** (`Core/Localization/`, 네임스페이스 `Core.Localization`)
`LocalizationManager` · `LocalString` · `LocalSprite` · `LocalizedTextTMP` · `LocalizedUIImage`
에디터 창 — **PlayableAds > Tools > Localization Table / Sprite Table**

## Critical Rules

- 로컬라이징 대상 텍스트는 `LocalizedTextTMP` + 테이블 Key. **`TMP_Text.text` 직접 대입 금지.**
- 새 문구는 코드에 하드코딩하지 말고 테이블에 Key 로 추가한다.
- **`Awake` 에서 `CurrentLanguage` 를 읽지 않는다** — 첫 조회 시 Config 에서 해석되며, Luna 는 Awake 순서를 보장하지 않는다.
- 적용은 `Start()` 1회. `CurrentLanguage` 는 광고 수명 동안 불변이다.
- 전체 CJK 폰트 번들링 금지 — **Static 서브셋**만.

## 언어 결정

```
ConfigManager.Get<LocalizationConfig>().TargetLanguage (Resources/Config/LocalizationConfig.asset)
  ├─ Local → (UNITY_LUNA) Luna.Unity.Playable.GetPreferredLanguage() 정규화 / (에디터) "ko"
  └─ 그 외 → enum 을 정규 코드로 매핑
        ↓  (첫 조회 시 1회 해석 후 캐시)
  Singletons.Get<LocalizationManager>().CurrentLanguage   (인스턴스 프로퍼티 — 정적 상태 없음)
        ↓
  LocalString.Get(key, language) / LocalSprite.Get(key, language)   (테이블은 언어를 인자로 받을 뿐 매니저를 모른다)
```

| `GlobalEnums.Language` | 정규 코드 | 디바이스 코드 접두어 |
|-----|-----|-----|
| `Korean` | `ko` | `ko` |
| `English` | `en` | `en` (미지원 언어 fallback) |
| `Japanese` | `jp` | `ja` |
| `Taiwanese` | `tw` | `zh` |

**언어 추가** — 4곳을 함께 갱신: ① `GlobalEnums.Language` ② `LocalizationManager` 정규 코드 상수 + `ToCode` +
`NormalizeDeviceCode` ③ 모든 테이블 Entry 의 언어 행 ④ 폰트 폴백 체인의 글리프 서브셋.

## 테이블

`Assets/_Frameworks/Resources/Localization/{테이블명}` 에 두고 `ResourceManager` 로 로드한다. 테이블명을 비우면 기본 테이블.

| 종류 | 기본 테이블명 | 생성 |
|------|-------------|------|
| `LocalString` | `LocalizationTable` | Create > Localization > LocalizationTable |
| `LocalSprite` | `SpriteTable` | Create > Localization > SpriteTable |

```
LocalString.Entries[]
  ├─ Key: "endcard_title"
  └─ Languages[] { Language: "ko", Content: "축하합니다!" }, { Language: "en", Content: "Congratulations!" }
```

- `Language` 는 정규 코드와 정확히 일치해야 한다. 런타임에 Key → Entry `Dictionary` 로 1회 빌드된다.
- 대부분의 광고는 기본 테이블 하나로 충분하다 — 테이블은 필요할 때만 늘린다.

## 적용 컴포넌트

`LocalizedTextTMP`(`TextMeshProUGUI`) / `LocalizedUIImage`(`Image`) 를 대상과 같은 GameObject 에 붙인다. 둘 다 `_tableName` + `_key`.

```csharp
_optionText.SetKey($"upgrade_option_{optionId}");                          // 런타임 키 — 인스펙터 Key 는 비워 둔다
string text = Singletons.Get<LocalizationManager>().Get("endcard_title");  // 기본 테이블
string hint = Singletons.Get<LocalizationManager>().Get("InGameTable", "hint");
Sprite logo = Singletons.Get<LocalizationManager>().GetSprite("logo");
```

정적 문구는 인스펙터에 `Key` 만 넣으면 `Start()` 에서 적용된다. `LocalizedUIImage` 는 조회 실패 시 편집 시점 스프라이트를 유지한다.

## 폰트

단일 `TMP_FontAsset` + 폴백 체인으로 전 언어를 커버하고, 각 TMP 컴포넌트에 에디터에서 직접 지정한다 (`LocalizationManager` 는 폰트를 건드리지 않음).

- 폴백 체인은 TMP 폰트 에셋의 `Fallback Font Assets` 에 미리 구워 둔다. Static 서브셋만 쓴다(Dynamic SDF 금지).
- 빌드 글리프는 `luna.json` 의 `font.alphabet` 과도 연동된다. 중복 글리프 정리 — **PlayableAds > Tools > Remove Duplicated Chars**.
- 공식 `unity:optimize-text-mesh-pro` 의 TMP 일반 원칙은 참고하되, Dynamic 아틀라스 권고는 따르지 않는다.

### Luna 빌드의 글자 보정 (`_LunaTmpFix`)

- Luna 런타임의 TMP(3.0.6)는 SDF 스케일을 `uv2.y`(셰이더의 `texcoord1.y`)에 싣고, Unity 6 TMP 셰이더는 `texcoord0.w` 를 읽는다. 그대로 두면 빌드에서 스케일이 늘 1 이 되어 작은 글자 가장자리가 계단지고 Bold 가 빠진다.
- **PlayableAds > Tools > Patch TMP Shaders For Luna** 가 `TMP_SDF`·`TMP_SDF-Mobile` 에 전역 `_LunaTmpFix` 를 넣어 `lerp(texcoord0.w, texcoord1.y, _LunaTmpFix)` 로 읽게 한다. 원문이 예상과 다르면 고치지 않고 알린다. 다시 실행해도 안전하다.
- `PlayworksManager.Start` 가 `#if UNITY_LUNA` 로 전역 값을 1 로 켠다. 에디터·일반 빌드는 0 이라 수정 전과 같게 그린다.
- `_LunaTmpFix` 를 셰이더 `Properties` 에 넣지 않는다 — 머티리얼 값이 전역 값을 가린다.
- TMP Essential Resources 를 다시 임포트하면 셰이더가 원본으로 돌아간다. 패치를 다시 실행한다 (검증기 경고로 잡힌다).
- `luna.json` 이 `UnityEngine.Shader.SetGlobalFloat` 를 스트리핑하면 호출이 빌드에서 빠진다 (검증기 에러).
- 머티리얼을 스케일별로 바꿔 끼우는 C# 보정(`LunaTextFix` 류)은 쓰지 않는다. 실측에서 프레임당 1.5 ms(대기)~10 ms(피크, CPU 4배 스로틀)였고 머티리얼 사본이 수십 개 생겼다.

## Common Pitfalls

- `LocalSprite` 에 참조된 스프라이트는 언어와 무관하게 **전부 빌드에 포함**된다 — 글자가 박힌 이미지는 언어 중립 이미지 + 텍스트로 대체.
- Key·언어 누락 시 에러 로그 + `string.Empty`(스프라이트는 `null`) — 조용히 넘어가지 않으니 콘솔로 잡는다.
- UI.Text(레거시)는 로컬라이징 대상으로 쓰지 않는다.

## Verify

- Config 의 `TargetLanguage` 를 언어별로 바꿔 `editor_play` → `capture_game_view`.
- `console(level=warn)` 에 `[LocalString::Get]` / `[LocalSprite::Get]` / `[LocalizationManager::ResolveLanguage]` 에러가 없는지 확인.

## References

- `playworks-build` — `luna.json` 폰트 글리프 규칙
- `playworks-config` — `LocalizationConfig.TargetLanguage` 대시보드 노출 · `playworks-lifecycle` — `GetPreferredLanguage` 호출 규칙
- `ui-system` — UI 프리팹 구성
