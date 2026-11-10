---
name: playable-tweening
description: Use when animating transforms, UI, fades, or sequences, or wiring popup show/hide/emphasis motion in this playable-ad project — DOTween is forbidden; code uses the built-in Tween/TweenSequence extension methods, and standard UI motion uses the no-code UITweenMotion (39 presets) and UITweenSequencer inspector components with in-editor preview. Korean triggers — 트윈, 연출, 애니메이션, 팝업 등장, 퇴장, 강조, DOTween, UITweenMotion, 시퀀스.
---

# Playable Tweening

**DOTween 사용 금지.** 프로젝트 내장 트윈 시스템을 쓴다 (새 의존성 = 용량).
정형화된 UI 연출은 코드 없이 인스펙터 컴포넌트로, 게임 로직에 얽힌 연출만 코드로 만든다.

## Scope

- 다루는 것: 인스펙터 UI 트윈(`UITweenMotion`/`UITweenSequencer`), 코드 트윈(`Tween`/`TweenSequence`).
- 다루지 않는 것: 텍스처 없는 UI 이펙트 컴포넌트 → `playable-ui`. Animator 애니메이션.

**핵심 파일** (`Core/Tweening/`, 네임스페이스 `Core.Tweening`) — `Tween`, `TweenSequence`, `TweenManager`,
`Extensions/*Tweens.cs`, `UI/UITweenMotion`, `UI/UITweenSequencer`

## Critical Rules

- **UI 등장·퇴장·강조는 인스펙터 컴포넌트를 먼저 검토**하고, 코드가 꼭 필요할 때만 코드 트윈.
- `TweenManager.Run()` 직접 호출 금지 — 확장 메서드나 `TweenSequence.Play()`.
- 게임 종료 후(timeScale 0) 움직여야 하는 UI/EndCard 연출은 `SetUnscaledTime(true)`.
- 파괴될 오브젝트를 참조하는 무한 반복 트윈(`SetLoop(true)`)은 파괴 전에 반드시 `Kill()`.
- 시퀀서에 등록된 모션의 Trigger 를 `OnEnable` 로 되돌리지 않는다.

## 인스펙터 UI 트윈

`Core/Tweening/UI/`. **코드 0줄**로 UI 연출을 만들고, 플레이 모드 없이 씬뷰에서 미리 본다.

| 컴포넌트 | 용도 | 추가 |
|---------|------|------|
| `UITweenMotion` | 요소 하나에 프리셋(39종) 적용. `RectTransform` + `CanvasGroup` 필수 | Add Component > Playable Ads > UI Tween Motion |
| `UITweenSequencer` | 여러 모션의 순서·간격. 보통 팝업 루트에 하나 | Add Component > Playable Ads > UI Tween Sequencer |

- Trigger 가 `OnUIShow` 면 `BaseUI.ShowUI()` 가 자동 재생한다 (`UITweenPlayback.PlayOnUIShow`).
- 인스펙터 **▶ 미리보기 / ▶ 전체 미리보기 / ■ 정지** 로 씬뷰에서 확인한다 (`TweenPreviewDriver`).
- 에이전트는 공식 MCP `add_component`(type `UITweenMotion`) + `set_component_properties` 로 설정한다.

## 코드 트윈

| 대상 | 메서드 |
|------|--------|
| `Transform` | `DOMove`, `DOLocalMove`, `DOMoveX/Y`, `DOLocalMoveX/Y`, `DOScale`, `DORotate`, `DOLocalRotate`, `DORotateZ`, `DOPunchScale`, `DOShakePosition` |
| `RectTransform` | `DOAnchoredPosition`, `DOAnchoredPositionX/Y`, `DOSizeDelta` |
| `CanvasGroup` / `Graphic` / `SpriteRenderer` | `DOFade` (+ `Graphic`·`SpriteRenderer` 는 `DOColor`) |

```csharp
// 단일 트윈 — 생성 즉시 재생
transform.DOScale(1.2f, 0.3f).SetEase(Ease.OutBack).SetUnscaledTime(true).OnComplete(() => { });

// 시퀀스 — Play() 를 호출해야 시작
new TweenSequence()
    .Append(transform.DOScale(1.2f, 0.3f).SetEase(Ease.OutBack))
    .AppendInterval(0.1f)
    .Join(canvasGroup.DOFade(0f, 0.2f))
    .AppendCallback(() => Log.Info("[X::Y] step done"))
    .SetUnscaledTime(true)
    .Play();
```

- `Tween`: `SetDelay` `SetEase` `SetUnscaledTime` `SetLoop` `SetPingPong` `OnComplete` `Kill`
- `TweenSequence`: `Append` `Join` `AppendInterval` `AppendCallback` `OnComplete` `SetLoop` `SetUnscaledTime` `Play` `Kill`
  - 시퀀스 안의 트윈: `SetDelay` 는 시작 시점에 반영, `OnComplete` 는 그 구간이 끝날 때 1회 호출. `SetLoop`/`SetPingPong` 은 무시(경고 로그)되고 Duration 만큼 한 번 재생된다.
- `Append`/`Join` 이 소유권을 가져가므로 이중 구동은 없다. `TweenManager` 는 영구이며 씬 언로드 시 `KillAll()` 한다.

## Common Pitfalls

- `TweenSequence` 는 `Play()` 를 빼먹으면 시작하지 않는다 (확장 메서드는 즉시 시작).
- 런타임에 레이아웃이 바뀐 뒤 `UITweenMotion` 을 재생하면 옛 기준 위치로 돌아간다 — `RecaptureBase()` 후 재생.
- 새 프리셋은 `UITweenPreset` enum + `UITweenPresetBuilder.Build`/`ApplyStartState` 에 **한 쌍으로** 추가해야 시작 상태가 맞는다.

## Verify

- `editor_play` → 연출 지점에서 `capture_game_view` 로 시작/끝 상태 확인, `console(level=warn)` 에러 0.
- 인스펙터 미리보기는 사용자 조작이 필요하다 — 에이전트는 플레이 모드에서 UI 를 연 뒤 캡처로 확인한다.

## References

- [references/ui-tween-components.md](references/ui-tween-components.md) — 필드 표, 프리셋 39종, 시퀀서 동작, 프리셋 추가
- `playable-ui` — `ShowUI` 라이프사이클과 UI 이펙트
