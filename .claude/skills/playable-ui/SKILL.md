---
name: playable-ui
description: Use when creating or editing UI code, UI prefabs, or canvases in this playable-ad project — every screen inherits InGameUI and is opened/closed only through InGameUIManager (BaseUIManager<T>), prefabs live in Resources/UI/, the URP camera stack (MainCam → InGameUICam) is pre-built in InGameScene, plus SafeArea, TweenButton, fades, the code-driven UI effect components, and Luna rendering limits. Takes precedence over the generic ui / ui-ugui skills here. Korean triggers — UI, 팝업, 화면, 캔버스, 카메라 스택, OpenUI, CloseUI, 버튼, 이펙트, 엔드카드.
---

# Playable UI

모든 UI 는 씬별 UI 베이스를 상속하고 **UIManager 를 통해서만** 열고 닫는다. UI 는 표시만 담당하고
상태 소유는 매니저/데이터에 둔다.

## Scope

- 다루는 것: UI 클래스·열기/닫기, UI 매니저, 캔버스·카메라 스택, 보조 컴포넌트, UI 이펙트, Luna 렌더링 제약.
- 다루지 않는 것: UI 연출(등장/퇴장 트윈) → `playable-tweening`. 문구·이미지 다국어 → `playable-localization`.
  일반 uGUI 지식은 공식 `ui-ugui` 를 참고하되 이 스킬이 우선한다.

**핵심 파일** (네임스페이스 `Core.UI`)
- `Core/UI/BaseUI.cs`(`BaseUI`/`BaseUIData`) · `BaseUIManager.cs`
- 씬 — `InGame/UI/InGameUI.cs`, `InGameUIManager.cs`
- 보조 — `SafeArea`, `FitContentScaler`, `TweenButton`, `TMPGradientOffset`, `UIParticle`, `Core/UI/Effect/*`

## Critical Rules

- 실제 UI 는 **`InGameUI` 를 상속**한다. `BaseUI` 직접 상속 금지(닫아도 반납 안 됨).
- 열기/닫기는 **반드시 UIManager 경유**. UI 가 자신을 직접 `SetActive` 하지 않는다.
- UI 프리팹은 **`Assets/_Frameworks/Resources/UI/`**, **파일명 = 클래스 타입 이름**.
- `Init` / `SetInfo` / `ShowUI` / `CloseUI` / `OnDestroy` 오버라이드 시 **`base.XXX()` 호출 필수**.
- **런타임 카메라 스택 조작 금지** — `InGameScene` 에 `MainCam → InGameUICam` 으로 미리 구성돼 있다.
- 씬 `EventSystem` 은 **`Standalone Input Module`** (`InputSystemUIInputModule` 은 빌드에서 터치 불가).

## 구조

```
InGameUIManager
  ├─ InGameUICanvas (ScreenSpaceCamera, layer=UI)
  │    ├─ SafeAreaPanel ─ InGameHUD / GuideUI / EndCardUI …
  │    └─ ClosedUI
  └─ InGameUICamera (Overlay, cullingMask=UI)
```

- `UIRootTransform` 은 캔버스가 아니라 **SafeArea 패널**. 닫힌 UI 는 `ClosedUITransform` 아래로 옮겨져 재사용된다.
- 캔버스 `ScreenSpaceCamera`, 레퍼런스 해상도 `1080 x 1920`, 오브젝트 이름은 접두어 규칙(`txt`/`img`/`btn`/`panel`…).

## UI 작성 · 열기/닫기

```csharp
public class EndCardUIData : BaseUIData { public bool IsCleared; }

public class EndCardUI : InGameUI
{
    [SerializeField] private GameObject _clearGO;

    public override void SetInfo(BaseUIData uiData)
    {
        base.SetInfo(uiData);
        var data = uiData as EndCardUIData;
        if (data == null)
        {
            Log.Error("[EndCardUI::SetInfo] EndCardUIData is null.");
            return;
        }
        _clearGO.SetActive(data.IsCleared);
    }
}
```

```csharp
var ui = Singletons.Get<InGameUIManager>();
var hud = ui.OpenUI<InGameHUD>(new BaseUIData());          // 열린 인스턴스 반환 (uiData 는 null 가능)
ui.OpenUI<EndCardUI>(new EndCardUIData { IsCleared = true });
hud.CloseUI();                                              // 씬별 베이스가 매니저에 반납
ui.CloseAllUI();                                            // OnClose 미호출, 구독은 해제
ui.CloseCurrentFrontUI();
```

- 그 외 `GetActiveUI<TUI>()`, `ExistsOpenUI()`, `GetCurrentFrontUI()`. 열린 UI 는 **열린 순서 리스트**로 관리되고 마지막이 front.
- 이미 열린 UI 를 다시 `OpenUI` 하면 경고 후 기존 인스턴스를 반환한다 — 갱신은 별도 메서드로.
- 라이프사이클: `OpenUI` → `Init`(루트를 SafeArea 전체로 stretch) → `SetAsLastSibling` → `SetActive(true)` → `SetInfo` → `ShowUI`
  (`UIOpenAnim` + Trigger 가 `OnUIShow` 인 UI 트윈 재생).

## 구독 — `BaseUI.Disposables`

```csharp
public override void SetInfo(BaseUIData uiData)
{
    base.SetInfo(uiData);
    var player = ((HpBarUIData)uiData).Player;
    player.CurrentHP.Subscribe(hp => _slider.value = hp / (float)player.MaxHP).AddTo(Disposables);
}
```

`CloseUI` 시 `Clear`(다음 `SetInfo` 에서 재구독), `OnDestroy` 시 `Dispose`. UI 파괴까지 살아야 하면 `.AddTo(this)`.

## UI 이펙트 · Luna 렌더링 제약

`Core/UI/Effect/` 에 **텍스처 0장, 코드 구동** 이펙트가 있다 — `UIBreath`, `UIShineSweep`, `UIGlowHalo`,
`UIGhostTrail`, `UISmokeTransition`, `UIWispEmitter`, `SparkleFallEffect`. 새 연출 전에 재사용을 검토한다.

- **UGUI 스텐실 `Mask` 클리핑이 Luna 빌드에서 제대로 렌더되지 않는다** → 영역을 벗어나지 않는 쿼드/`uvRect`.
- **커스텀 UI 셰이더가 Luna 빌드에서 그려지지 않는다**(에디터는 정상) → 기본 UI 셰이더 + CPU 로 구운 텍스처.
- Coffee `UIParticle` 패키지는 Luna 빌드 미지원. UI 위 파티클은 자체 `Core/UI/UIParticle`(ParticleSystem 을 Graphic 으로 그림,
  Luna 에서는 `ParticleSystemLowLevelApi` 채널을 읽음)을 쓴다. 하이어라키 순서대로 그려지고 Local 시뮬레이션 공간이면 캔버스 px 단위.
  미지원: Trails·Stretched·서브 이미터·3D 회전. `_isUseRendererMaterial`(파티클 셰이더 사용)은 커스텀 UI 셰이더 영역이라 빌드 검증 후에만 켠다.
  UI 요소 사이에 끼울 필요가 없으면 UI 카메라가 보는 `UI` 레이어의 일반 `ParticleSystem` 도 된다. **Luna 경로는 에디터에서 실행되지 않으므로 빌드로 확인한다.**
- 제약 표 원문과 브라우저 검증 체크리스트는 `playworks-build`.

## Common Pitfalls

- `Init` 이 루트를 stretch 하므로, 팝업 본체는 **루트 아래 자식**으로 둔다 (루트 크기로 레이아웃하지 않기).
- `InputSystemUIInputModule` 은 에디터에선 마우스로 동작해 놓치기 쉽다 — 빌드에서 터치가 전혀 안 된다.
- 마스크·커스텀 셰이더를 쓴 연출은 에디터에서 멀쩡해도 빌드에서 깨진다.

## Verify

- `get_scene_hierarchy` 로 UI 가 `SafeAreaPanel` 아래에 열렸는지, 닫힌 UI 가 `ClosedUI` 로 갔는지 확인.
- `editor_play` → `capture_game_view`(`source=screen`). 이펙트·마스크·셰이더 변경은 Playworks 빌드로 확인.

## References

- [references/canvas-and-components.md](references/canvas-and-components.md) — 카메라 스택, Layer/SortingLayer, 보조 컴포넌트, 페이드, FPS
- [references/ui-effects.md](references/ui-effects.md) — 이펙트 컴포넌트 목록과 사용 메모
- `playable-tweening` · `playable-reactive` · `playworks-build`(EventSystem·렌더링 제약) · `playworks-config`(`SafeAreaConfig`)
