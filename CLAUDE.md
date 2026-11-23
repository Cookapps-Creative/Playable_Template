# Playable_Template

원본 저장소: `Cookapps-Creative/Playable_Template` (`main` 브랜치)

Unity 6 (URP), Playworks(Luna SDK)로 빌드하는 모바일 게임 **플레이어블 광고** 템플릿. 결과물은 광고 네트워크에 올리는 단일 HTML/ZIP 이다.
이 파일은 작업을 에이전트로 보내는 라우터다. 규약과 구조는 전부 스킬에 있다.

## 라우팅

| 요청 | 에이전트 | 산출물 |
|---|---|---|
| 광고·기능 기획, 작업 분해, 공수·범위 질문 | `planner` | `Docs/plans/*.md` |
| C# 구현·수정·버그 수정·리팩터링 | `developer` | 코드 |
| UI 프리팹·레이아웃·스프라이트·폰트·연출·로컬라이징 | `designer` | 프리팹·에셋 |
| 리뷰, 스모크 체크, 에셋 감사 | `reviewer` | 리뷰 보고, `Docs/qa/` |

## 기본 흐름

- 새 광고·새 기능: `planner` → `developer` (UI 가 있으면 `designer` 병렬) → `reviewer`.
- 수정·버그: `developer` → `reviewer`.
- 질문·설명: 해당 `playable:*` 스킬을 읽고 메인 세션이 직접 답한다. 어느 스킬인지는 `playable:project-layout` 의 "스킬 찾기".
- 사용자가 에이전트를 지정하면 (`@"developer (agent)"`) 그대로 따른다.

## 공통 작업 규칙

메인 세션과 모든 에이전트가 따른다. 세부와 보고 형식은 `playable:work-rules`, 지난 문제·실수 기록은 `playable:lessons`.

1. **정보 없이 작업하지 않는다.** 무엇을 왜 만드는지, 어떻게 동작해야 하는지 불분명하면 가정하거나 스스로 정하지 않고 묻는다.
2. **사용자 의견에 검토 없이 동의하지 않는다.** 사실을 확인하고 문제점과 대안을 낸 뒤 방향을 함께 정한다.
3. **기본 테스트로 끝내지 않는다.** 컴파일·검증기에 더해 직접 실행해 화면과 동작을 가능한 만큼 확인한다. 입력·압축·Luna API·렌더링·실행 순서에 닿는 변경은 Playworks 빌드를 브라우저에서 확인해야 완료다. 못 했으면 완료라고 쓰지 않는다.
4. **같은 실수를 반복하지 않는다.** 작업 전에 `playable:lessons` 를 읽고, 작업 중 생긴 문제·해결·실수를 거기에 기록한다.

## 규칙

- **모든 변경은 Luna 빌드 제약을 통과해야 한다.** 에디터에서 동작해도 빌드에서 깨질 수 있다. 하드 제약(절대 금지·필수 구현·용량 2~5MB)은 `playable:build-constraints`.
- 에이전트에게 일을 보낼 때는 무엇을·왜·완료 기준을 프롬프트에 적는다. 에이전트가 질문을 돌려주면 추측으로 답하지 않고 사용자에게 전달한다.
- 에이전트 보고의 "기록 초안" 은 메인 세션이 확인한 뒤 `playable:lessons` 에 쓴다.
- 코드·프리팹 변경은 메인 세션이 직접 하지 않고 위 에이전트에 위임한다. 에이전트 결과는 변경 파일을 확인한 뒤 사용자에게 전달한다.
- 커밋·푸시는 사용자가 요청할 때만 한다.
- 실제 광고 프로젝트는 `Assets/_Frameworks/`, 이 파일, `.claude/` 만 가져간다. ProjectSettings·URP 에셋·패키지·`luna.json` 은 넘어가지 않으므로 템플릿에서 고치지 않고, 가져온 직후 **PlayableAds > Tools > Validate Luna Build** 를 돌린다 (`playable:project-layout`).
- Claude Code 는 프로젝트 루트에서 띄운다 (플러그인 스킬과 Unity CLI 가 현재 폴더를 기준으로 찾는다).
- 규약 스킬: `.claude/skills/playable/` (`/playable:이름`). Unity 공식 스킬: `.claude/skills/unity/` (`/unity:이름`). 에이전트 정의: `.claude/agents/`.
- 공식 스킬과 규약 스킬이 충돌하면 규약 스킬이 우선한다. 이 프로젝트에서 쓰지 않는 공식 스킬(Unity Localization, 일반 WebGL 최적화, 네트워크·IAP·광고 SDK, UI Toolkit 등)은 `playable:project-layout` 의 호환표에 있다.
- `Docs/` 는 에이전트 산출물 폴더다 (Unity 가 임포트하지 않는다). 처음 쓸 때 만든다.
