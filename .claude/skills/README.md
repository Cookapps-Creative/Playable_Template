# Skills (`.claude/skills/`)

이 폴더에는 두 종류의 스킬이 [Unity 공식 스킬](https://github.com/Unity-Technologies/skills) 형식으로 함께 들어 있다.

- **프로젝트 스킬** — `playable-*` 는 프레임워크·게임 코드 규칙, `playworks-*` 는 Playworks(Luna) 런타임·대시보드·빌드.
- **Unity 공식 스킬** (그 외 전부) — `skills-main.zip` 에서 가져온 일반 Unity 워크플로.

**둘이 충돌하면 프로젝트 스킬이 우선한다.** 공식 스킬별 적용 가능 여부는
[`playable-project-rules/references/official-skills-compatibility.md`](playable-project-rules/references/official-skills-compatibility.md).

## 형식 (공식 규약)

```
<skill-name>/
  SKILL.md          # YAML frontmatter(name = 폴더명, description = "Use when …" 트리거) + 핵심 지침
  references/*.md   # 길거나 가끔만 필요한 참고 자료 (SKILL.md 에서 링크)
```

- `name` 은 폴더명과 같은 kebab-case.
- `description` 은 에이전트가 스킬을 고르는 트리거다. 영어 "Use when …" + 한국어 트리거 키워드.
  YAML plain scalar 이므로 **`: `(콜론+공백)과 ` #` 을 넣지 않는다** — 파서가 스킬을 조용히 버린다.
- 프로젝트 스킬 `SKILL.md` 본문은 한국어, 섹션 구성은 아래 순서로 통일한다. 긴 표·코드는 `references/` 로.

```
# 제목                 한두 줄 소개
## Scope               다루는 것 / 다루지 않는 것(→ 다른 스킬) + 핵심 파일
## Critical Rules      반드시 지킬 규칙
## <주제별 섹션>        번호 없이. 절차형 스킬은 "Step 1: …" 형태
## Common Pitfalls     자주 틀리는 지점
## Verify              2~3줄 (공통 절차는 playable-project-rules/references/verification.md)
## References          references/*.md 와 관련 스킬
```

- 다른 스킬의 특정 절을 가리킬 때는 절 번호(§) 대신 섹션 이름을 쓴다.

## 프로젝트 스킬

| 스킬 | 요약 |
|------|------|
| [`playable-project-rules`](playable-project-rules/SKILL.md) | **허브.** 아키텍처 · 빌드 제약 · 금지 패턴 · 컨벤션 · 검증(공식 Unity MCP) · 공식 스킬 호환표 |
| [`playable-coding-discipline`](playable-coding-discipline/SKILL.md) | 생각 먼저 · 게으른 사다리 · 수술적 변경 · 목표 기반 실행 · SOLID |
| [`playable-managers`](playable-managers/SKILL.md) | `SingletonBehaviour<T>` + `Singletons.Get<T>()` 자동 생성, `[PlacedInScene]`, `BaseCameraManager<T>`, `Disposables` |
| [`playable-scenes`](playable-scenes/SKILL.md) | 단일 씬(`InGameScene`) 구성, 게임 시작/종료, `GamePause`, Retry, InGame 스캐폴드 |
| [`playable-reactive`](playable-reactive/SKILL.md) | `ReactiveValue<T>`/`ReactiveList<T>`, 구독 수명, 풀링 구독 함정 |
| [`playable-ui`](playable-ui/SKILL.md) | `BaseUI` + `BaseUIManager<T>`, 카메라 스택, UI 이펙트, Luna 렌더링 제약 |
| [`playable-object-pool`](playable-object-pool/SKILL.md) | `ObjectPoolManager` + `PooledObject`, `Pool Entries` |
| [`playable-tweening`](playable-tweening/SKILL.md) | 코드 `Tween`/`TweenSequence` + `UITweenMotion`(39 프리셋)/`UITweenSequencer` |
| [`playable-audio-resources`](playable-audio-resources/SKILL.md) | `AudioManager`(BGM/SFX + Mixer) + `ResourceManager`(동기 로드) |
| [`playable-localization`](playable-localization/SKILL.md) | `LocalString`/`LocalSprite` 테이블, `LocalizedTextTMP`/`LocalizedUIImage`, 폰트 서브셋 |

### Playworks (Luna) 묶음

| 스킬 | 요약 |
|------|------|
| [`playworks-build`](playworks-build/SKILL.md) | 빌드 제약 표, 빌드 실행, EventSystem 입력, `luna.json`, 브라우저 검증 체크리스트 |
| [`playworks-lifecycle`](playworks-lifecycle/SKILL.md) | `PlayworksManager` 시작/종료, Luna Pause/Resume(`GamePause`), `CTAButton`, `#if UNITY_LUNA`, 기기 언어 |
| [`playworks-config`](playworks-config/SKILL.md) | `[LunaPlaygroundField]` 규칙, `ConfigAsset`+`ConfigManager` 카테고리, 종류별 에셋 클래스, 어디에 둘지 |
| [`playworks-analytics`](playworks-analytics/SKILL.md) | `PlayableAnalytics.Track`, 투입 경로별 채널, HTML 후처리 |
| [`playworks-asset-conversion`](playworks-asset-conversion/SKILL.md) | 빌드 없이 텍스처 변환 결과(포맷·용량·화질) 재현·검증 |
| [`playworks-perf`](playworks-perf/SKILL.md) | 빌드 성능 측정 스크립트 — 구간별 프레임 시간·드로우·텍스처·콘솔·CPU 프로파일·용량, 실기기(CDP) 측정, 기준치 |

## 에디터 연동

라이브 Unity 에디터는 **공식 Unity MCP**(`UnityMCP`, stdio `unity mcp`)로 연결한다.
연결·Safe Mode 는 공식 [`unity-cli`](unity-cli/SKILL.md), 검증 루프는
[`playable-project-rules/references/verification.md`](playable-project-rules/references/verification.md).

## 유지보수

스킬은 코드보다 쉽게 낡는다. 다음 변경이 있으면 해당 스킬을 함께 갱신한다.

| 변경 | 갱신할 스킬 |
|------|-----------|
| 매니저 추가/이름 변경 | `playable-managers`, `playable-project-rules`(아키텍처) |
| 씬 구성 변경 | `playable-scenes` |
| UI 공통 컴포넌트·이펙트 추가 | `playable-ui` (`references/ui-effects.md`) |
| 언어·테이블 구조 변경 | `playable-localization` |
| 프레임워크 공개 API 시그니처 변경 | 해당 `playable-*` |
| 금지 API·컨벤션 변경 | `playable-project-rules` |
| 분석 이벤트 추가 | `playworks-analytics` |
| 대시보드 변수·Config 카테고리 추가, 설정 에셋 구조 변경 | `playworks-config` |
| `Luna.Unity.*` 호출 지점 추가·변경 | `playworks-lifecycle` |
| 빌드 제약·`luna.json`·입력 모듈 변경 | `playworks-build` |
| UI 프리팹·씬 오브젝트 이름 변경(시나리오 `wait_for`), 성능 기준치 변경 | `playworks-perf` (`scripts/scenarios/`, `references/metrics-and-thresholds.md`) |
| 공식 스킬 업데이트 | `official-skills-compatibility.md` 재검토 |
