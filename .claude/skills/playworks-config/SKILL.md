---
name: playworks-config
description: Use when exposing a dashboard-tunable (A/B) value, adding a config category, deciding whether a value belongs in a global ConfigAsset or a per-prefab ScriptableObject, or debugging why a dashboard variable does not show up or does not apply — [LunaPlaygroundField]/[LunaPlaygroundFieldStep] rules (supported types, class-level application, SerializeField allowed, asset must be referenced from the scene), ConfigAsset categories read through ConfigManager.Get<T>(), and per-kind asset classes such as the CharacterStats hierarchy. Korean triggers — 대시보드 변수, 크리에이티브 변수, 튜닝 값, A/B 테스트, LunaPlaygroundField, Config, ConfigAsset, ConfigManager, 설정 에셋, 스탯 에셋.
---

# Playworks Config (크리에이티브 변수)

Playworks 대시보드에서 A/B 로 바꾸는 값은 `[LunaPlaygroundField]` 가 붙은 ScriptableObject 필드다.
전역 설정은 `ConfigAsset` 카테고리 + `ConfigManager`, 프리팹마다 다른 값은 프리팹이 직접 참조하는 에셋으로 둔다.

## Scope

- 다루는 것: `[LunaPlaygroundField]` 규칙, `ConfigAsset`/`ConfigManager` 카테고리, 종류별 에셋 클래스, 어디에 둘지 결정, 검증.
- 다루지 않는 것: 광고 생명주기 → `playworks-lifecycle`. 빌드 제약·`luna.json` → `playworks-build`. `CharacterStats` 계층 자체 → `playable-scenes`.

**핵심 파일** — `Scripts/Core/ConfigManager.cs` · `Scripts/Core/Config/ConfigAsset.cs` · `Scripts/Playworks/Config/{AudioConfig, LocalizationConfig, SafeAreaConfig}.cs` ·
`Scripts/Common/Config/GameplayConfig.cs` · `Scripts/Playworks/Config/EndCardConfig.cs`(Color·에셋 필드 예시) · 에셋 `Resources/Config/*.asset`

## Critical Rules

- 튜닝 값을 **코드에 하드코딩하지 않는다.** 노출할 필드만 `[LunaPlaygroundField]`, 나머지는 인스펙터 정적 값 (한 에셋에 섞여도 된다).
- 변수는 **클래스 단위**로 적용된다 — 같은 클래스의 에셋이 여럿이면 대시보드 값 하나가 전부에 들어간다.
- 에셋은 **씬에서(직접 또는 프리팹을 거쳐) 참조돼야** 빌드에 포함되고 대시보드에 뜬다. `Resources/` 에 두는 것만으로는 부족하다.
- 읽는 시점은 **Start 이후** (Luna 는 Awake 순서를 보장하지 않는다). Awake 에서 읽어야 하면 `Singletons.TryGet` + 기본값.
- `ConfigManager`·`ConfigAsset` 은 프레임워크(`Core`) 소유 — 게임은 카테고리 클래스와 에셋만 추가한다.

## `[LunaPlaygroundField]` 규칙

```csharp
[LunaPlaygroundField("효과음 볼륨", 1, "오디오 설정")]   // (라벨, 순서, 그룹)
[LunaPlaygroundFieldStep(0.01f)] [Range(0f, 1f)]        // 슬라이더 (int/float)
public float SFXVolume = 1.0f;
```

| 항목 | 규칙 |
|------|------|
| 대상 | `MonoBehaviour`·`ScriptableObject` 의 **public 필드 또는 `[SerializeField]` 필드** (프로퍼티 불가) |
| 지원 타입 | `int` `float` `bool` `string` `enum` `Color` `Vector2/3/4` 와 그 **배열**. 중첩 `[Serializable]` 클래스·`List<T>`·오브젝트 참조는 **노출 불가** |
| 적용 단위 | **클래스** — 런타임은 `{클래스명: {필드: 값}}` 를 그 클래스의 역직렬화 결과에 덮어쓴다 (`Packages/Playworks/engine/luna/script1.js` `installPlaygroundOverrides`) |
| 상속 필드 | 베이스 클래스에 선언한 필드가 서브클래스마다 따로 뜨는지는 **미확인** (클라우드 컴파일러 영역). 종류별로 달라야 하는 필드는 **구체 클래스에 선언**한다 |
| 에셋 | `LunaPlaygroundAsset` 은 Texture·AudioClip(mp3)·VideoClip(mp4)·Font(ttf) — 기본값 필수 |
| 가시성 | 컨벤션상 `[SerializeField] private` 을 우선한다. `ConfigAsset` 카테고리처럼 바깥에서 직접 읽는 필드만 public (컨벤션 예외) |

## 전역 설정 — `ConfigAsset` + `ConfigManager`

카테고리별 ScriptableObject(`Core.ConfigAsset` 서브클래스) 에셋 1개씩. 씬의 `ConfigManager._configs` 에 등록하고 타입으로 조회한다.

| 카테고리 | 위치 | 필드 |
|------|------|------|
| `GameplayConfig` | `Common/Config/` (게임) | `TimeScale`, `IdleEndSeconds`(무조작 종료, 0=끔), `MaxRetryCount`(재도전 허용 횟수, 0=없음), `IdleHintSeconds`(유휴 힌트까지 시간, 0=끔) |
| `AudioConfig` | `Playworks/Config/` | `BGMVolume`, `SFXVolume` |
| `LocalizationConfig` | `Playworks/Config/` | `TargetLanguage` |
| `SafeAreaConfig` | `Playworks/Config/` | 여백 4종(%) |

```csharp
[CreateAssetMenu(menuName = "PlayableAds/Config/Wave", fileName = "WaveConfig")]
public class WaveConfig : ConfigAsset
{
    [LunaPlaygroundField("웨이브 수", 0, "웨이브")] public int WaveCount = 3;   // 대시보드 A/B
    public float SpawnInterval = 1.5f;                                           // 정적 튜닝 (노출 안 함)
}

var wave = Singletons.Get<ConfigManager>().Get<WaveConfig>();   // 리스트에 없으면 에러 로그 + null
```

**새 카테고리 추가**: ① `ConfigAsset` 서브클래스 작성 → ② `Resources/Config/` 에 에셋 생성 → ③ 씬 `ConfigManager` 의 `_configs` 에 드래그.

- 읽는 쪽 예: `AudioManager.Start`(`Get<AudioConfig>`), `InGameManager.Start`(`Get<GameplayConfig>`),
  `SafeArea`·`LocalizationManager`(Awake 타이밍이라 `TryGet` + 기본값).
- 에디터 Play 중 에셋 값을 바꾸면 **에셋에 그대로 저장**된다 (MonoBehaviour 필드와 다름).

## 인스턴스별 설정 — 프리팹 직접 참조

프리팹마다 값이 다른 설정(캐릭터 스탯 등)은 `ConfigManager` 를 거치지 않고 **프리팹의 `[SerializeField]` 로 에셋을 직접 참조**한다.
프리팹이 씬·풀에서 참조되므로 에셋도 빌드에 따라 들어간다.

- 변수가 클래스 단위이므로 **종류마다 다른 대시보드 값**이 필요하면 **종류마다 클래스**를 만든다
  (`CharacterStats` → `EnemyStats` → `SlimeStats`/`BossStats` … 구체 클래스에 필드 선언). 계층·런타임 사본은 `playable-scenes` 의 스캐폴드 문서.
- ScriptableObject 는 에셋당 객체 하나라 **공유**된다 — 런타임에 쓰지 않는다. 인스턴스별로 바꿔야 하면 `OnGet` 에서 값을 복사한 사본(`CharacterRuntimeStats`)을 고친다.
- 종류별 대시보드 노출이 필요 없고 공통 배율(적 HP ×1.5 등)로 충분하면, 배율 필드를 `ConfigAsset` 카테고리에 두는 쪽이 클래스 수가 적다.

## 어디에 둘지

| 값의 성격 | 위치 |
|------|------|
| 광고 전체에 하나 (배속·볼륨·언어·여백·웨이브 수) | `ConfigAsset` 카테고리 + `ConfigManager.Get<T>()` |
| 프리팹마다 다름, 대시보드 노출 안 함 | 프리팹 직접 참조 에셋 (클래스 1개로 충분) |
| 프리팹마다 다르고 대시보드에서 종류별로 조정 | 프리팹 직접 참조 + **종류별 구체 클래스** |
| 인스펙터에서만 정하는 정적 값 | 위 어느 에셋이든 어트리뷰트 없이 |

## Common Pitfalls

- 대시보드에 안 뜨는 원인 순서: 에셋이 씬에서 참조되지 않음 → 지원 안 되는 타입(List·중첩 클래스) → 프로퍼티에 붙임 → 라벨 중복.
- 같은 클래스 에셋 두 개에 다른 값을 기대 — 클래스 단위 적용이라 둘 다 같은 값이 된다.
- 에디터 Play 중 바꾼 값이 에셋에 남아 커밋에 섞인다 — Play 종료 후 `git diff` 로 확인.
- `[LunaPlaygroundField]` 라벨이 같은 그룹 안에서 겹치면 구분이 안 된다 — 종류별 클래스는 라벨에 종류명을 넣는다.

## Verify

- 에디터: `editor_play` → `eval` 로 `Singletons.Get<ConfigManager>().Get<T>()` 가 null 이 아닌지, 읽는 매니저가 값을 반영했는지.
- 빌드: Playworks 빌드 후 대시보드(또는 로컬 playground)에 그룹·라벨이 뜨고, 값을 바꾸면 반영되는지. 프리팹을 거쳐 간접 참조된 에셋도 포함됐는지 (`playworks-build` 체크리스트).

## References

- `playworks-build` — 빌드·브라우저 검증 체크리스트
- `playable-scenes` — `CharacterStats` / `CharacterRuntimeStats` 계층 (`references/ingame-scaffold.md`)
- `playable-audio-resources` · `playable-localization` · `playable-ui`(SafeArea) — 각 카테고리를 읽는 쪽
- Luna 문서: Configure game variables (`docs.lunalabs.io/docs/playable/playable-setup/configure-game-variables`)
