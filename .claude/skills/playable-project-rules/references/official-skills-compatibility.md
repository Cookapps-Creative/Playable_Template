# 공식 Unity 스킬 적용 가이드 (플레이어블 광고 기준)

공식 스킬은 일반 Unity 게임(앱 빌드·네트워크·패키지 자유 추가)을 전제로 한다. 이 프로젝트는
**단일 HTML 번들(2~5MB) · 네트워크 금지 · 동기 로드 · `luna.json` 압축**이라는 제약이 있어,
공식 스킬의 권고가 그대로 맞지 않는 경우가 많다.

**원칙** — 공식 스킬과 프로젝트 스킬(`playable-*`, `playworks-*`)이 충돌하면 **프로젝트 스킬이 우선**한다.
공식 스킬을 쓸 때도 [`playable-project-rules`](../SKILL.md) 의 Critical Rules 를 먼저 적용한다.

## ✅ 그대로 사용

| 공식 스킬 | 비고 |
|----------|------|
| `unity-cli` | 에디터 연결·명령 실행의 기준. 검증 루프의 토대 |
| `generate-editor-search-query` | 에셋/씬 오브젝트 검색 (읽기 전용) |
| `physics-3d-collision` | 충돌 디버깅. 단 물리 사용 자체는 최소화 |
| `2d-pixel-perfect` | 픽셀아트 광고일 때 |
| `sprite-editor` / `sprite-segment-3x3grid` | 스프라이트 슬라이스·분석 (에디터 작업) |
| `tilemap-palette-create` / `tilemap-ruletile-*` | 타일맵 기반 광고일 때 |
| `shader-graph-create-custom-node` / `validate-urp-render-graph-renderer-feature` | 셰이더 작업. 결과는 반드시 Playworks 빌드로 확인 |

## ⚠️ 프로젝트 규칙을 먼저 적용하고 사용

| 공식 스킬 | 주의점 → 프로젝트 스킬 |
|----------|---------------------|
| `ui` / `ui-ugui` | 프로젝트 UI 는 uGUI + `BaseUI`/`BaseUIManager<T>`. 캔버스·카메라 스택은 `InGameScene` 에 미리 구성 → [`playable-ui`](../../playable-ui/SKILL.md) |
| `optimize-text-mesh-pro` | 폰트 원칙은 유효하나 Dynamic 아틀라스 대신 **Static 서브셋**, 글리프는 `luna.json` 과 연동 → [`playable-localization`](../../playable-localization/SKILL.md) |
| `audio-setup-mixers` | 믹서는 이미 `MainMixer`(BGM/SFX) 고정. 재생은 `AudioManager` 만 → [`playable-audio-resources`](../../playable-audio-resources/SKILL.md) |
| `optimize-audio` | **Import Settings 는 Playworks 빌드에 반영 안 됨.** 오디오 압축은 `luna.json` → [`playworks-build`](../../playworks-build/SKILL.md) |
| `manage-sprite-atlas` | Addressables 전달 경로는 사용 금지. 아틀라스가 번들 크기에 주는 영향은 빌드로 검증 |
| `urp-postprocessing` | 후처리는 모바일 광고 성능·Luna 지원 범위를 빌드로 확인한 뒤에만 |
| `unity-package-management` | 새 패키지 = 번들 용량. 추가 전 사용자 확인 필수 ([`playable-coding-discipline`](../../playable-coding-discipline/SKILL.md) 게으른 사다리 5단) |
| `initialize-ai-navigation` | NavMesh 는 용량·성능 비용. 단순 이동으로 되면 쓰지 않는다 |

## ❌ 이 프로젝트에서 사용 금지 (제약과 정면 충돌)

| 공식 스킬 | 이유 → 대체 |
|----------|-----------|
| `localization` | Unity Localization 패키지 + Addressables 기반 → 자체 `LocalString` 테이블 사용: [`playable-localization`](../../playable-localization/SKILL.md) |
| `optimize-web` | 일반 WebGL 빌드용. Luna 는 자체 파이프라인(`luna.json`)으로 재인코딩 → [`playworks-build`](../../playworks-build/SKILL.md) |
| `build-live-game` | Unity Gaming Services(네트워크) — 네트워크 금지 |
| `implement-in-app-purchases` | IAP 불가. 설치 유도는 `CTAButton` |
| `levelplay-unity-integration` | 광고 SDK 통합은 "광고를 띄우는 앱" 용. 이 프로젝트는 광고 자체 |
| `setup-multiplayer-services` / `setup-vivox-voice-chat` | 네트워크 금지 |
| `ui-uitk` / `ui-imgui` | 런타임 UI 는 uGUI 만 사용 (IMGUI 는 에디터 툴 한정으로만 허용) |
| `new-unity-project` | 이 저장소 자체가 템플릿. 새 광고는 템플릿 복제로 시작 |
| `migrate-birp-to-urp` | 이미 URP |
| `asset-transformer-toolkit` | 유료 툴킷 + 대형 3D 임포트 — 광고 번들에 부적합 |
