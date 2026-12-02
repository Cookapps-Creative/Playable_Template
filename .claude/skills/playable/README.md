# playable 플러그인 (`.claude/skills/playable/`)

이 프로젝트의 규약·작업 절차 스킬이다. `/playable:이름` 으로 부르고, 에이전트(`.claude/agents/`)가 필요한 것을 미리 로드한다.
Unity 공식 스킬은 옆의 `unity/` 플러그인(`/unity:이름`)에 있다. **둘이 충돌하면 이 플러그인이 우선한다** —
공식 스킬별 적용 가능 여부는 [`project-layout/references/official-skills-compatibility.md`](skills/project-layout/references/official-skills-compatibility.md).

## 형식

```
playable/
  .claude-plugin/plugin.json     # name = "playable"
  skills/<skill-name>/
    SKILL.md                     # YAML frontmatter(name = 폴더명, description = "Use when …" 트리거) + 핵심 지침
    references/*.md              # 길거나 가끔만 필요한 참고 자료 (SKILL.md 에서 링크)
    scripts/                     # 스킬이 쓰는 스크립트 (playworks-perf)
```

- `name` 은 폴더명과 같은 kebab-case.
- `description` 은 에이전트가 스킬을 고르는 트리거다. 영어 "Use when …" + 한국어 트리거 키워드.
  YAML plain scalar 이므로 **`: `(콜론+공백)과 ` #` 을 넣지 않는다** — 파서가 스킬을 조용히 버린다.
- 본문은 한국어. 영역 스킬은 아래 순서로 통일하고, 절차 스킬(`review-code`, `smoke-check`, `asset-audit`)은 "Step N: …" 형태로 쓴다.

```
# 제목                 한두 줄 소개
## Scope               다루는 것 / 다루지 않는 것(→ 다른 스킬) + 핵심 파일
## Critical Rules      반드시 지킬 규칙
## <주제별 섹션>
## Common Pitfalls     자주 틀리는 지점
## Verify              2~3줄 (공통 절차는 smoke-check)
## References          references/*.md 와 관련 스킬
```

- 같은 플러그인 안의 스킬은 접두어 없이(`ui-system`), 플러그인 밖(`CLAUDE.md`, 에이전트 정의)에서는 `playable:ui-system` 으로 쓴다.
- 다른 스킬의 특정 절을 가리킬 때는 절 번호(§) 대신 섹션 이름을 쓴다.

## 스킬

### 기반 · 작업 절차

| 스킬 | 요약 |
|------|------|
| [`project-layout`](skills/project-layout/SKILL.md) | 기술 스택, 폴더·네임스페이스, 매니저 배치, 새 프로젝트로 가져가는 법, 스킬 찾기, 공식 스킬 호환표 |
| [`build-constraints`](skills/build-constraints/SKILL.md) | 절대 금지 · 필수 구현 · 용량 한도 |
| [`code-style`](skills/code-style/SKILL.md) | 명명 · 포맷 · 네임스페이스 · 금지 패턴 대체표 · 로깅 · SOLID 참고 |
| [`work-rules`](skills/work-rules/SKILL.md) | 공통 작업 규칙 4개, 확인 4단계, 게으른 사다리, 보고 형식 |
| [`lessons`](skills/lessons/SKILL.md) | 실제로 생긴 문제·원인·해결·재발 방지 기록 |
| [`review-code`](skills/review-code/SKILL.md) | 코드 리뷰 절차와 판정 |
| [`smoke-check`](skills/smoke-check/SKILL.md) | 컴파일 · 검증기 · 실행 확인 · 핵심 경로, 에디터 구동(MCP/CLI) |
| [`asset-audit`](skills/asset-audit/SKILL.md) | 에셋 이름·위치·무게, Resources 포함 범위, 누락 참조, 고아 후보 |

### 프레임워크

| 스킬 | 요약 |
|------|------|
| [`singleton`](skills/singleton/SKILL.md) | `SingletonBehaviour<T>` + `Singletons.Get<T>()` 자동 생성, `[PlacedInScene]`, `BaseCameraManager<T>`, `Disposables` |
| [`scene-structure`](skills/scene-structure/SKILL.md) | 단일 씬(`InGameScene`) 구성, 게임 시작/종료, `GamePause`, InGame 스캐폴드 |
| [`reactive`](skills/reactive/SKILL.md) | `ReactiveValue<T>`/`ReactiveList<T>`, 구독 수명, 풀링 구독 함정 |
| [`ui-system`](skills/ui-system/SKILL.md) | `BaseUI` + `BaseUIManager<T>`, 카메라 스택, UI 이펙트, Luna 렌더링 제약 |
| [`object-pool`](skills/object-pool/SKILL.md) | `ObjectPoolManager` + `PooledObject`, `Pool Entries` |
| [`tweening`](skills/tweening/SKILL.md) | 코드 `Tween`/`TweenSequence` + `UITweenMotion`(39 프리셋)/`UITweenSequencer` |
| [`audio-system`](skills/audio-system/SKILL.md) | `AudioManager`(BGM/SFX + Mixer) + `ResourceManager`(동기 로드) |
| [`localization`](skills/localization/SKILL.md) | `LocalString`/`LocalSprite` 테이블, `LocalizedTextTMP`/`LocalizedUIImage`, 폰트 서브셋 |

### Playworks (Luna)

| 스킬 | 요약 |
|------|------|
| [`playworks-build`](skills/playworks-build/SKILL.md) | 빌드 제약 상세 표, 빌드 실행, EventSystem 입력, `luna.json`, 브라우저·업로드 체크리스트 |
| [`playworks-lifecycle`](skills/playworks-lifecycle/SKILL.md) | `PlayworksManager` 시작/종료, Luna Pause/Resume(`GamePause`), `CTAButton`, `#if UNITY_LUNA`, 기기 언어 |
| [`playworks-config`](skills/playworks-config/SKILL.md) | `[LunaPlaygroundField]` 규칙, `ConfigAsset`+`ConfigManager` 카테고리, 종류별 에셋 클래스 |
| [`playworks-analytics`](skills/playworks-analytics/SKILL.md) | `PlayableAnalytics.Track`, 투입 경로별 채널, HTML 후처리 |
| [`playworks-asset-conversion`](skills/playworks-asset-conversion/SKILL.md) | 빌드 없이 텍스처 변환 결과(포맷·용량·화질) 재현·검증 |
| [`playworks-perf`](skills/playworks-perf/SKILL.md) | 빌드 성능 측정 스크립트 — 프레임 시간·드로우·텍스처·콘솔·CPU 프로파일·용량, 실기기(CDP) |

## 유지보수

스킬은 코드보다 쉽게 낡는다. 다음 변경이 있으면 해당 스킬의 바꿀 문장을 보고에 적고, 승인을 받아 고친다 (`work-rules` 4번).

| 변경 | 갱신할 스킬 |
|------|-----------|
| 매니저 추가/이름 변경 | `singleton`, `project-layout`(아키텍처·네임스페이스 표) |
| 폴더·네임스페이스 구조 변경 | `project-layout` |
| 씬 구성 변경 | `scene-structure` |
| UI 공통 컴포넌트 추가, 이펙트 작성 원칙 | `ui-system` (`references/ui-effects.md`) |
| 언어·테이블 구조 변경 | `localization` |
| 프레임워크 공개 API 시그니처 변경 | 해당 영역 스킬 |
| 공개 멤버·Config 필드 제거·개명 | 이름으로 스킬 폴더를 검색해 걸린 스킬 전부 (`git grep -n -i "<이름>" -- .claude/skills/playable`) |
| 금지 API·필수 구현 변경 | `build-constraints`, `code-style`(금지 패턴 표) |
| 검증기(`PlayworksBuildValidator`) 규칙 추가·변경 | `playworks-build`(업로드 전 체크리스트), `smoke-check` |
| 분석 이벤트 추가 | `playworks-analytics` |
| 대시보드 변수·Config 카테고리 추가, 설정 에셋 구조 변경 | `playworks-config` |
| `Luna.Unity.*` 호출 지점 추가·변경 | `playworks-lifecycle` |
| 빌드 제약·`luna.json`·입력 모듈 변경 | `playworks-build`, `build-constraints` |
| UI 프리팹·씬 오브젝트 이름 변경(시나리오 `wait_for`), 성능 기준치 변경 | `playworks-perf` (`scripts/scenarios/`, `references/metrics-and-thresholds.md`) |
| 공식 스킬(`unity/`) 교체·업데이트 | `project-layout/references/official-skills-compatibility.md`, `CLAUDE.md`·에이전트 정의의 `unity:*` 이름 |
| 스킬 추가·개명 | 이 표, `project-layout` 의 "스킬 찾기", 에이전트 정의의 `skills:` |
