---
name: audio-system
description: Use when playing sound or loading assets in this playable-ad project — all audio goes through AudioManager (BGMType/SFXType enums, pooled SFX sources, the fixed MainMixer with BGM/SFX groups, dashboard-driven volumes) and all asset loads go through the synchronous ResourceManager.Load<T>() from Resources/. Takes precedence over the generic unity:route-audio-to-mixer-groups / unity:optimize-audio skills here. Korean triggers — 사운드, 오디오, 효과음, 배경음, BGM, SFX, 볼륨, 음소거, 리소스 로드, ResourceManager.
---

# Playable Audio · Resources

사운드는 `AudioManager` 로만 재생하고, 에셋 로드는 `ResourceManager.Load<T>()`(동기)로만 한다.

## Scope

- 다루는 것: `AudioManager` 재생·믹서·볼륨, 새 사운드 추가, `ResourceManager` 로드·캐시.
- 다루지 않는 것: 오디오 압축·용량 → `playworks-build`(`luna.json`). 공식 `unity:route-audio-to-mixer-groups`/`unity:optimize-audio` 의
  Import Settings 권고는 Playworks 빌드에 반영되지 않는다.

**핵심 파일** (네임스페이스 `Core`) — `Core/AudioManager.cs`(`[PlacedInScene]`) · `Core/ResourceManager.cs` ·
`Assets/_Frameworks/Sounds/MainMixer.mixer`

## Critical Rules

- **`AudioSource` 직접 생성·제어 금지** — `AudioManager` API 만.
- **`Resources.Load` 직접 호출 금지** — `Singletons.Get<ResourceManager>().Load<T>(path)`.
- **비동기 로드 금지** — `ResourceManager` 에 `LoadAsync` 는 없다(Luna 에서 동작 보장 없음). **Addressables 금지**.
- 볼륨은 `AudioConfig` 에셋(대시보드 노출)이 결정한다 — `AudioManager.Start` 가 `ConfigManager.Get<AudioConfig>()` 로 읽는다. 코드에 하드코딩하지 않는다.

## 오디오 — `AudioManager`

```csharp
var audio = Singletons.Get<AudioManager>();
audio.PlayBGM(BGMType.Main, volume: 1.0f);      // 같은 클립이 재생 중이면 무시
audio.PlaySFX(SFXType.Hit, volume: 1.0f);       // 내부 AudioSource 풀에서 자동 배정·반환
audio.PlaySFX(SFXType.Hit, delay: 0.2f);        // 0.2초 뒤 재생 (연출 타이밍 맞추기)
audio.PlayRandomSFX(SFXType.Hit1, SFXType.Hit2);
audio.StopAll(); audio.PauseAll(); audio.ResumeAll();
audio.SetMuteBGM(true); audio.SetMuteSFX(true); audio.SetMuteAll(true);
```

그 외 `PlayRandomBGM`, `Stop/Pause/ResumeBGM`, `Stop/Pause/ResumeSFX`.

```
MainMixer
  └─ Master
       ├─ BGM   (Exposed: BGMVolume)
       └─ SFX   (Exposed: SFXVolume)
```

- BGM 은 전용 `AudioSource` 1개(loop), SFX 는 큐 기반 풀(초기 5개, 자동 증설, 클립 길이+delay 뒤 `AudioManager.Update` 의 `ReturnFinishedSFX` 가 실제 시간 기준으로 자동 반환).
- **같은 SFX 가 0.05초(`SFX_MIN_INTERVAL`) 안에 다시 불리면 무시**한다 — 광역 피격이 한 소리로 들리게. 의도적 연타음은 간격을 그 이상으로.
- 클립 표·오디오 소스 준비는 `EnsureReady()` 가 Awake 와 첫 `Play*` 양쪽에서 한다 — Luna 는 Awake 순서가 달라 Awake 전에 재생이 불릴 수 있다.
- **첫 입력 전에는 브라우저가 소리를 내지 않는다** — `AudioManager` 가 `InputIdleTracker.InputReceived` 로 잠금을 풀 때까지 `PlayBGM` 은 보류(첫 입력에 재생), `PlaySFX` 는 버린다. 게임 코드가 신경 쓸 것 없음.
- 초기 볼륨은 `Start()` 에서 Config 의 `BGMVolume`/`SFXVolume` 을 읽는다. 볼륨·음소거는 믹서 파라미터(Linear→dB)로 일괄 적용.
- 외부 `AudioSource` 도 `BGMMixerGroup`/`SFXMixerGroup` 에 라우팅만 하면 같은 볼륨 제어를 받는다.

**새 사운드 추가**
1. `BGMType` / `SFXType` enum 에 항목 추가 (현재 `None`/`Count` 만 있는 빈 상태)
2. `AudioManager` 인스펙터 `Audio Resources` 에 `AudioClip` 연결
3. 새 MixerGroup 이면 노출 파라미터 이름을 `BGM_VOLUME_PARAM`/`SFX_VOLUME_PARAM` 상수와 일치

## 리소스 — `ResourceManager`

경로별 캐시로 같은 경로는 1회만 실제 로드한다.

```csharp
var res = Singletons.Get<ResourceManager>();
var prefab = res.Load<GameObject>("UI/EndCardUI");   // Assets/_Frameworks/Resources/ 기준 상대 경로
res.Unload("UI/EndCardUI");
res.UnloadAll();
```

경로 규약: UI 프리팹 `UI/{타입명}`, 로컬라이제이션 테이블 `Localization/{테이블명}`. 실패 시 에러 로그 + `null`.

## Common Pitfalls

- `Resources/` 에 넣은 에셋은 **참조 여부와 무관하게 빌드에 포함**된다 — 안 쓰는 에셋은 지운다.
- 오디오는 번들 용량의 큰 축이다 — 짧게 자르고 모노로. 실제 압축은 `luna.json` 이 결정한다.
- 게임 종료 시 `InGameManager.OnGameEnded` 가 이미 `StopAll()` 을 호출한다.
- 광고 일시정지 중에는 `GamePause` 가 전체 오디오를 멈춘다(에디터 `AudioListener.pause`, Luna 는 pause 가 없어 `AudioListener.volume` 0) — 별도 처리 불필요.

## Verify

- `editor_play` → 재생·로드 지점 조작 → `console(level=warn)` 에 `AudioManager`/`ResourceManager` 에러가 없는지 확인.

## References

- `playworks-build` — `luna.json` 오디오 압축 규칙
- `scene-structure` — `GamePause`(오디오 정지)
