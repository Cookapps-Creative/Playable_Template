# UI 이펙트 컴포넌트 (`Core/UI/Effect/`)

모두 **텍스처 에셋 0장**(런타임 절차 생성) + **코드 구동**이다. 번들 용량을 늘리지 않고,
Luna 빌드의 렌더링 제약(스텐실 마스크·커스텀 UI 셰이더 미동작)을 피하도록 설계됐다.
새 연출이 필요하면 먼저 여기서 재사용할 수 있는지 본다.

| 컴포넌트 | 효과 | 사용 메모 |
|---------|------|----------|
| `UIBreath` | 크기 95~100% 를 연속 코사인으로 오가는 숨쉬기 | CTA 버튼(PLAY NOW / Try Again)용. 등장 연출 뒤 시작하도록 지연 설정. 함께 숨쉴 오브젝트는 `alsoScale` 에 연결. unscaled time |
| `UIShineSweep` | 버튼 안에서만 지나가는 사선 빛줄기 | 버튼 rect 를 채우는 자식 RawImage 의 `uvRect` 를 이동. 마스크 불필요 — Luna 스텐실 Mask 문제 회피용 |
| `UIGlowHalo` | UI 뒤에 깔리는 아우터 글로우 | 대상 크기·모서리 둥글기에 맞춰 SDF 로 즉석 생성. 가산 옵션 있음 |
| `UIGhostTrail` | 빠르게 움직이는 대상 뒤 잔상 실루엣 | 잔상 사본은 프리팹에 미리 배치(런타임 생성 없음). `Play()` / `Stop()` |
| `UISmokeTransition` | 검은 연기 화면 전환 | `Progress` 0(투명)~1(가림)을 트윈으로 0→1→0. 커스텀 셰이더 없이 CPU 노이즈 + 알파 갱신 |
| `UIWispEmitter` | 연기 조각 / 꽃잎 파편 이미터 | 자기 RectTransform 영역에서 생성, 바람 방향으로 흐름. Blob / Petal 모양 선택. `SetEmitting` |
| `SparkleFallEffect` | 제자리 트윙클 반짝이 반복 | 스폰 영역 = 자기 RectTransform (선택 시 노란 사각형 표시) |

## 규칙

- 새 이펙트도 같은 원칙을 따른다 — **텍스처 추가 없이, 기본 UI 셰이더로, 마스크 없이.**
- 게임 정지(`Time.timeScale = 0`) 중에도 재생돼야 하면 unscaled time 을 쓴다.
- 에디터에서 괜찮아 보여도 **Playworks 빌드를 브라우저에서** 반드시 확인한다.
