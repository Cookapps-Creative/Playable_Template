# UI 이펙트 작성 원칙

템플릿에는 UI 이펙트 컴포넌트가 없다 (2026-12-02 에 모두 제거 — 템플릿은 스캐폴드만 둔다).
연출이 필요하면 프로젝트에서 만들고, 아래 원칙을 따른다.

## 원칙

- **텍스처 추가 없이, 기본 UI 셰이더로, 마스크 없이.** 번들 용량을 늘리지 않고 Luna 렌더링 제약(스텐실 마스크·커스텀 UI 셰이더 미동작)을 피한다.
- 사각 영역 안의 연출은 쿼드가 영역을 벗어나지 않게 만든다 (예: RawImage `uvRect` 이동). 스텐실 `Mask` 로 자르지 않는다.
- 런타임에 텍스처를 구울 때는 `Color32[]` 를 채워 `SetPixels32` 한 번으로 넘긴다 (`SetPixel` 반복 금지). 스프라이트는 `SpriteMeshType.FullRect` 로 만든다.
- 매 프레임 알파만 바꾸는 연출은 `Graphic.color` 대신 `CanvasRenderer.SetAlpha` 를 검토한다 — color 를 바꾸면 Graphic 마다 정점을 다시 만든다. 단 Luna 지원 여부는 빌드로 확인한 뒤 쓴다.
- 게임 정지(`Time.timeScale = 0`) 중에도 재생돼야 하면 unscaled time 을 쓴다.
- UI 위 파티클은 `Core/UI/UIParticle` (→ `ui-system`).
- 에디터에서 괜찮아 보여도 **Playworks 빌드를 브라우저에서** 반드시 확인한다.
