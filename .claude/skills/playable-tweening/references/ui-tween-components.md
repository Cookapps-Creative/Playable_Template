# 인스펙터 UI 트윈 — `UITweenMotion` / `UITweenSequencer`

## `UITweenMotion` 필드

| 항목 | 설명 |
|------|------|
| `Preset` | 프리셋 39종 (아래) |
| `Trigger` | `OnEnable` / `OnUIShow`(= `BaseUI.ShowUI()`) / `Manual` |
| `Duration` / `Delay` | 재생 시간 / 선행 대기. 반복 시 `Delay` 는 반복 간 쉬는 시간 |
| `Loop` | 무한 반복 (Pulse/Float 등 강조 프리셋용) |
| `Unscaled Time` | 기본 켜짐 — UI 는 켜 두는 편이 안전 |
| `Intensity` (0.1~3) | 이동 거리·오버슈트·흔들림 세기 일괄 조절 |
| `Direction` | 등장은 "이 방향에서 들어옴", 퇴장은 "이 방향으로 나감" |
| `Custom Ease` | 프리셋 고유 곡선 대신 직접 지정 |

코드 API: `Play()` · `Stop()` · `RestoreBase()` · `RecaptureBase()` · `PrepareForSequence()` · `SequenceDuration`

## 프리셋 39종 (`UITweenPreset`)

- **등장 15** — `FadeIn` `ScaleIn` `PopIn` `BounceIn` `ElasticIn` `SlideIn` `SlideFadeIn` `BackIn`
  `FlipInX` `FlipInY` `RollIn` `SpinIn` `UnfoldIn` `DropIn` `Slam`
- **퇴장 8** — `FadeOut` `ScaleOut` `PopOut` `SlideOut` `SlideFadeOut` `FlipOutX` `SpinOut` `DropOut`
- **강조 16** — `Pulse` `HeartBeat` `Bounce` `Shake` `Wobble` `Swing` `Tada` `RubberBand` `Jello`
  `Flash` `Float` `Spin` `Breathe` `Punch` `Wiggle` `Nod`

## `UITweenSequencer`

- `Steps` 에 `UITweenMotion` 들을 등록. 각 스텝은 `AfterPrevious`(앞 스텝이 끝난 뒤) 또는
  `WithPrevious`(동시 시작) + `Offset`(음수면 겹침).
- `Auto Stagger > 0` 이면 각 스텝의 `Start`/`Offset` 을 무시하고 그 간격으로 순차 시작.
- 시작 시각은 **앞 스텝 기준 상대 간격** — 중간 요소의 길이를 바꿔도 뒤 스텝이 자동으로 밀린다.
- `Play()` 는 먼저 모든 대상의 시작 상태를 적용(`PrepareForSequence`)해 **깜빡임을 방지**한다.

## 트리거 발동

```csharp
// BaseUI.ShowUI() 가 자동 호출 — Trigger 가 OnUIShow 인 시퀀서/모션을 하위에서 찾아 재생
UITweenPlayback.PlayOnUIShow(gameObject);
```

## 규칙

- 정형화된 UI 등장/퇴장/강조는 **코드로 짜지 말고 이 컴포넌트를 쓴다.**
- 시퀀서에 등록된 모션은 `OnValidate` 에서 자동으로 `Trigger = Manual` 로 바뀐다.
  **등록 후 Trigger 를 다시 `OnEnable` 로 되돌리지 말 것** — 순서가 무너진다.
- `UITweenMotion` 은 최초 캡처한 원본 상태(`_basePosition`/`Scale`/`Euler`/`Alpha`)를 기준으로 동작한다.
  런타임에 레이아웃이 바뀌었다면 `RecaptureBase()` 후 재생한다.
- `OnDisable` 에서 자동으로 `Stop()` + `RestoreBase()` 된다.
- 새 프리셋은 `UITweenPreset` enum + `UITweenPresetBuilder.Build` / `ApplyStartState` 에
  **한 쌍으로** 추가한다(하나만 추가하면 시작 상태가 어긋난다).
