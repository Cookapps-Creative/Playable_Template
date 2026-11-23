# 공식 Unity 스킬 적용 가이드 (플레이어블 광고 기준)

공식 스킬(`.claude/skills/unity/`, `/unity:이름`)은 일반 Unity 게임(앱 빌드·네트워크·패키지 자유 추가)을 전제로 한다.
이 프로젝트는 **단일 HTML 번들(2~5MB) · 네트워크 금지 · 동기 로드 · `luna.json` 압축**이라는 제약이 있어,
공식 스킬의 권고가 그대로 맞지 않는 경우가 많다.

**원칙** — 공식 스킬과 프로젝트 스킬(`playable:*`)이 충돌하면 **프로젝트 스킬이 우선**한다.
공식 스킬을 쓸 때도 [`build-constraints`](../../build-constraints/SKILL.md) 를 먼저 적용한다.

> 현재 `unity/` 폴더는 `skills-main.zip` 스냅샷이다. 공식 Agent Plugin 으로 교체하면 일부 이름이 바뀐다 —
> `localization` → `localize-unity-project`, `physics-3d-collision` → `fix-3d-physics-collisions`,
> `tilemap-*` 3종 → `create-tile-palette-or-rule-tiles`, 추가: `build-gtk`, `craft-game-floors`, `create-2d-physics`, `unity-pipeline`.
> 교체할 때 이 표와 `CLAUDE.md`, 에이전트 정의의 `unity:*` 이름을 함께 고친다.

## ✅ 그대로 사용

| 공식 스킬 | 비고 |
|----------|------|
| `unity:unity-cli` | 에디터 연결·명령 실행의 기준. 검증 루프의 토대 |
| `unity:generate-editor-search-query` | 에셋/씬 오브젝트 검색 (읽기 전용) |
| `unity:physics-3d-collision` | 충돌 디버깅. 단 물리 사용 자체는 최소화 |
| `unity:2d-pixel-perfect` | 픽셀아트 광고일 때 |
| `unity:sprite-editor` / `unity:sprite-segment-3x3grid` | 스프라이트 슬라이스·분석 (에디터 작업) |
| `unity:tilemap-palette-create` / `unity:tilemap-ruletile-createempty` / `unity:tilemap-ruletile-createfromsegment` | 타일맵 기반 광고일 때 |
| `unity:shader-graph-create-custom-node` / `unity:validate-urp-render-graph-renderer-feature` | 셰이더 작업. 결과는 반드시 Playworks 빌드로 확인 |

## ⚠️ 프로젝트 규칙을 먼저 적용하고 사용

| 공식 스킬 | 주의점 → 프로젝트 스킬 |
|----------|---------------------|
| `unity:ui` / `unity:ui-ugui` | 프로젝트 UI 는 uGUI + `BaseUI`/`BaseUIManager<T>`. 캔버스·카메라 스택은 `InGameScene` 에 미리 구성 → [`ui-system`](../../ui-system/SKILL.md) |
| `unity:optimize-text-mesh-pro` | 폰트 원칙은 유효하나 Dynamic 아틀라스 대신 **Static 서브셋** → [`localization`](../../localization/SKILL.md) |
| `unity:audio-setup-mixers` | 믹서는 이미 `MainMixer`(BGM/SFX) 고정. 재생은 `AudioManager` 만 → [`audio-system`](../../audio-system/SKILL.md) |
| `unity:optimize-audio` | **Import Settings 는 Playworks 빌드에 반영 안 됨.** 오디오 압축은 `luna.json` → [`playworks-build`](../../playworks-build/SKILL.md) |
| `unity:manage-sprite-atlas` | Addressables 전달 경로는 사용 금지. 아틀라스가 번들 크기에 주는 영향은 빌드로 검증 |
| `unity:urp-postprocessing` | Luna 문서상 URP Post Processing 은 미지원. 쓰려면 Playworks 빌드로 먼저 확인 |
| `unity:unity-package-management` | 새 패키지 = 번들 용량. 추가 전 사용자 확인 필수 ([`work-rules`](../../work-rules/SKILL.md) 게으른 사다리 5단) |
| `unity:initialize-ai-navigation` | Luna 문서상 NavMesh 는 미지원. 단순 이동이나 노드 기반 이동으로 대체 |

## ❌ 이 프로젝트에서 사용 금지 (제약과 정면 충돌)

사용자가 명시적으로 요청하면 충돌 이유를 먼저 알린다.

| 공식 스킬 | 이유 → 대체 |
|----------|-----------|
| `unity:localization` | Unity Localization 패키지 + Addressables 기반 → 자체 `LocalString` 테이블 사용: [`localization`](../../localization/SKILL.md) |
| `unity:optimize-web` | 일반 WebGL 빌드용. Luna 는 자체 파이프라인(`luna.json`)으로 재인코딩 → [`playworks-build`](../../playworks-build/SKILL.md) |
| `unity:build-live-game` | Unity Gaming Services(네트워크) — 네트워크 금지 |
| `unity:implement-in-app-purchases` | IAP 불가. 설치 유도는 `CTAButton` |
| `unity:levelplay-unity-integration` | 광고 SDK 통합은 "광고를 띄우는 앱" 용. 이 프로젝트는 광고 자체 |
| `unity:setup-multiplayer-services` / `unity:setup-vivox-voice-chat` | 네트워크 금지 |
| `unity:ui-uitk` / `unity:ui-imgui` | 런타임 UI 는 uGUI 만 사용 (IMGUI 는 에디터 툴 한정으로만 허용) |
| `unity:new-unity-project` | 새 광고는 `_Frameworks`·`CLAUDE.md`·`.claude` 를 가져와 시작한다 ([`project-layout`](../SKILL.md)) |
| `unity:migrate-birp-to-urp` | 이미 URP |
| `unity:asset-transformer-toolkit` | 유료 툴킷 + 대형 3D 임포트 — 광고 번들에 부적합 |
