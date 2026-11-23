# 공식 Unity 스킬 적용 가이드 (플레이어블 광고 기준)

공식 스킬(`.claude/skills/unity/`, `/unity:이름`)은 일반 Unity 게임(앱 빌드·네트워크·패키지 자유 추가)을 전제로 한다.
이 프로젝트는 **단일 HTML 번들(2~5MB) · 네트워크 금지 · 동기 로드 · `luna.json` 압축**이라는 제약이 있어,
공식 스킬의 권고가 그대로 맞지 않는 경우가 많다.

**원칙** — 공식 스킬과 프로젝트 스킬(`playable:*`)이 충돌하면 **프로젝트 스킬이 우선**한다.
공식 스킬을 쓸 때도 [`build-constraints`](../../build-constraints/SKILL.md) 를 먼저 적용한다.

> `unity/` 폴더는 https://github.com/Unity-Technologies/skills 의 스냅샷이다 (버전은 `unity/.claude-plugin/plugin.json`).
> 갱신하면 스킬 이름이 바뀔 수 있다 — 이 표와 에이전트 정의의 `unity:*` 이름을 함께 고친다.

## ✅ 그대로 사용

| 공식 스킬 | 비고 |
|----------|------|
| `unity:unity-cli` / `unity:unity-pipeline` | 에디터 연결·명령 실행의 기준. 이 프로젝트의 절차는 [`smoke-check`](../../smoke-check/SKILL.md) |
| `unity:generate-editor-search-query` | 에셋/씬 오브젝트 검색 (읽기 전용) |
| `unity:fix-3d-physics-collisions` | 충돌 디버깅. Unity 6000.3 이상을 요구하므로 이 프로젝트(6000.0)에서는 참고용. 물리 사용 자체는 최소화 |
| `unity:create-2d-physics` | 2D 물리가 필요한 광고일 때. 불필요한 Rigidbody/Collider 는 두지 않는다 |
| `unity:configure-2d-pixel-perfect` | 픽셀아트 광고일 때 |
| `unity:sprite-editor` / `unity:sprite-segment-3x3grid` | 스프라이트 슬라이스·분석 (에디터 작업) |
| `unity:shader-graph-create-custom-node` / `unity:validate-urp-render-graph-renderer-feature` | 셰이더 작업. 결과는 반드시 Playworks 빌드로 확인 |

## ⚠️ 프로젝트 규칙을 먼저 적용하고 사용

| 공식 스킬 | 주의점 → 프로젝트 스킬 |
|----------|---------------------|
| `unity:create-ui` | UI Toolkit·uGUI·IMGUI 를 모두 다룬다. 이 프로젝트의 런타임 UI 는 **uGUI 만** 쓰고(`BaseUI`/`BaseUIManager<T>`), 캔버스·카메라 스택은 `InGameScene` 에 미리 구성돼 있다. UI Toolkit 경로는 쓰지 않고 IMGUI 는 에디터 툴 한정 → [`ui-system`](../../ui-system/SKILL.md) |
| `unity:optimize-text-mesh-pro` | 폰트 원칙은 유효하나 Dynamic 아틀라스 대신 **Static 서브셋** → [`localization`](../../localization/SKILL.md) |
| `unity:route-audio-to-mixer-groups` | 믹서는 이미 `MainMixer`(BGM/SFX) 고정. 재생은 `AudioManager` 만 → [`audio-system`](../../audio-system/SKILL.md) |
| `unity:optimize-audio` | **Import Settings 는 Playworks 빌드에 반영 안 됨.** 오디오 압축은 `luna.json` → [`playworks-build`](../../playworks-build/SKILL.md) |
| `unity:manage-sprite-atlas` | Addressables 전달 경로는 사용 금지. 아틀라스가 번들 크기에 주는 영향은 빌드로 검증 |
| `unity:create-tile-palette-or-rule-tiles` | 타일맵 기반 광고일 때. `com.unity.2d.tilemap`(+extras) 패키지가 필요하다 — 패키지 추가는 용량이므로 사용자 확인 |
| `unity:urp-postprocessing` | Luna 문서상 URP Post Processing 은 미지원. 쓰려면 Playworks 빌드로 먼저 확인 |
| `unity:unity-package-management` | 새 패키지 = 번들 용량. 추가 전 사용자 확인 필수 ([`work-rules`](../../work-rules/SKILL.md) 게으른 사다리 5단) |
| `unity:initialize-ai-navigation` | Luna 문서상 NavMesh 는 미지원. 단순 이동이나 노드 기반 이동으로 대체 |
| `unity:project-auditor-fixes` | Project Auditor 의 권고는 일반 Unity 빌드 기준이다. Import Settings 권고는 빌드에 반영되지 않고, 프로젝트 설정은 각 광고 프로젝트가 정한다. 코드 지적만 참고하고 `build-constraints` 와 대조한다 |
| `unity:craft-game-floors` | 연출·사운드·메뉴·세이브까지 넓게 다룬다. 저장(`PlayerPrefs`·파일)과 새 에셋·패키지 추가는 제약에 걸린다. 연출 아이디어만 참고하고 구현은 [`tweening`](../../tweening/SKILL.md)·[`ui-system`](../../ui-system/SKILL.md) 으로 |

## ❌ 이 프로젝트에서 사용 금지 (제약과 정면 충돌)

사용자가 명시적으로 요청하면 충돌 이유를 먼저 알린다.

| 공식 스킬 | 이유 → 대체 |
|----------|-----------|
| `unity:localize-unity-project` | Unity Localization 패키지 + Addressables 기반 → 자체 `LocalString` 테이블 사용: [`localization`](../../localization/SKILL.md) |
| `unity:optimize-web` | 일반 WebGL 빌드용. Luna 는 자체 파이프라인(`luna.json`)으로 재인코딩 → [`playworks-build`](../../playworks-build/SKILL.md) |
| `unity:instrument-game-telemetry` | Insights Events 패키지 + 네트워크 전송. 분석은 `PlayableAnalytics` 만 → [`playworks-analytics`](../../playworks-analytics/SKILL.md) |
| `unity:build-live-game` | Unity Gaming Services(네트워크) — 네트워크 금지 |
| `unity:build-multiplayer-game` / `unity:setup-vivox-voice-chat` | 네트워크 금지 |
| `unity:implement-in-app-purchases` | IAP 불가. 설치 유도는 `CTAButton` |
| `unity:levelplay-unity-integration` | 광고 SDK 통합은 "광고를 띄우는 앱" 용. 이 프로젝트는 광고 자체 |
| `unity:manage-cloud-build` | Unity Build Automation 용. 빌드는 Playworks 창에서 한다 → [`playworks-build`](../../playworks-build/SKILL.md) |
| `unity:new-unity-project` | 새 광고는 `_Frameworks`·`CLAUDE.md`·`.claude` 를 가져와 시작한다 ([`project-layout`](../SKILL.md)) |
| `unity:migrate-birp-to-urp` | 이미 URP |
| `unity:import-and-optimize-cad-models` | 유료 툴킷 + 대형 3D 임포트 — 광고 번들에 부적합 |
| `unity:create-xr` | XR 프로젝트용 — 해당 없음 |
| `unity:build-gtk` | Unity 6.6 이상의 에디터 그래프 툴용 — 해당 없음 |
