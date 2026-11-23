# 캔버스 · 카메라 스택 · 보조 컴포넌트

## 카메라 스택 (InGameScene 에 미리 구성)

```
Main Camera (Base)
  └─ InGameUICamera (Overlay, cullingMask=UI)
```

- Playworks(Luna) 빌드는 **런타임 카메라 스택 조작이 불가** → `cameraStack.Add/Remove` 를 하는 컴포넌트 도입 금지.
- 캔버스 `RenderMode` 는 `ScreenSpaceCamera` (CullingMask 적용에 카메라 경유 필요), 대상 카메라는 `InGameUICamera`.
- 레퍼런스 해상도 `1080 x 1920`.
- UI 오브젝트·프리팹은 내장 `UI` 레이어(5). 커스텀 Layer/SortingLayer 는 쓰지 않는다 (캔버스 SortingLayer 는 `Default`).

## 보조 컴포넌트

| 컴포넌트 | 용도 |
|---------|------|
| `SafeArea` | 노치/펀치홀 대응. 화면 폴링은 `Core/OrientationWatcher`(자동 생성) 한 곳이 하고 SafeArea 는 `Changed` 를 구독한다. 기기 `Screen.safeArea` 와 대시보드 최소 여백(`SafeAreaConfig` 에셋 %: 세로 상/하, 가로 좌우/하)을 비교해 더 안쪽을 적용 — 광고 웹뷰는 safeArea 를 안 주는 경우가 많다. 화면 비율에 따라 `CanvasScaler.matchWidthOrHeight` 를 0(세로 긴 화면)/1(그 외)로 자동 전환 |
| `SafeAreaBleed` | SafeArea 안에 있어도 화면 가장자리에 붙은 변은 노치 여백까지 늘린다 — 화면을 덮는 어둠·배경용. 앵커가 0 인 왼쪽·아래, 1 인 오른쪽·위만 늘림. `_horizontalOnly` 로 좌우만 |
| `UITiledRawImage` | 텍스처를 반복해 깐다. Luna 는 `Image`(Tiled) 를 반복 없이 늘려 그리므로 RawImage `uvRect` 로 대신한다 |
| `OrientationLayoutSwitcher` | 세로/가로용 루트를 `OrientationWatcher.Changed` 에 맞춰 바꿔 켠다. 앵커만으로 안 되는 전혀 다른 배치용 |
| `UIIdleHint` | 일정 시간 입력이 없으면 `_hintGO`(손가락 등)를 켜고 입력이 오면 끈다. `InputIdleTracker` 기준. `InGameHUD` 가 `GameplayConfig.IdleHintSeconds` 를 넘겨 준다 |
| `FitContentScaler` | 부모 rect 에 맞춰 **scale 만** uniform fit. `AspectRatioFitter` 와 달리 고정 크기 자식이 튀어나오지 않음 |
| `TweenButton` | `Button` 확장. 누를 때 스케일 트윈 피드백 (`transition = None` 으로 자동 전환) |
| `TMPGradientOffset` | TMP 텍스트 전체 폭/높이 기준으로 이어지는 정점 색 그라데이션 (TMP 내장 Gradient 는 글자마다 끊김). `offset`/`scale` 로 조절 — 데미지 텍스트 등 |
