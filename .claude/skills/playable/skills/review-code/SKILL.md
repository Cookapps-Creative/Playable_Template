---
name: review-code
description: Use after an implementation is finished, before a commit, or when asked to review code in this playable-ad project — the review procedure that reads the changed files and checks them against the project conventions (build-constraints, code-style, singleton, ui-system, object-pool, reactive, Playworks lifecycle and config), architecture direction, playable-ad concerns (Luna build constraints, frame independence, hot-path allocation, lifetime cleanup, bundle size), and verifiability, then issues an APPROVED or CHANGES REQUIRED verdict. Korean triggers — 리뷰, 코드 리뷰, 검수, 리뷰해줘, 커밋 전 확인.
argument-hint: "[파일 또는 폴더 경로] [기획서 경로]"
allowed-tools: Read, Glob, Grep, Bash(git log *), Bash(git diff *), Bash(git status *)
---

# 코드 리뷰

읽기 전용. 파일을 쓰지 않는다. 수정은 하지 않고 보고만 한다.

## Step 0: 입력 확인

리뷰할 코드가 실제로 있는지 먼저 확인한다.

- 인자가 없으면 `git diff HEAD --name-only` 와 `git status --short` 로 변경된 `.cs`·프리팹·씬을 대상으로 삼는다.
- 대상이 비어 있으면 **NOT ASSESSED — 리뷰할 변경 없음** 으로 끝낸다. 빈 입력에 APPROVED 를 주지 않는다.
- 기획서 경로(`Docs/plans/*.md`)가 있으면 읽어 수락 기준을 뽑는다. 없으면 "기획서 없음" 으로 기록하고 수락 기준 점검은 건너뛴다.

## Step 1: 규약 점검

영역에 맞는 스킬을 기준으로 삼는다. 선로드되어 있지 않으면 `Skill` 로 불러온다.

| 파일 | 기준 스킬 |
|---|---|
| 모든 `.cs` | `build-constraints`, `code-style`, `singleton` |
| `*/UI/*`, `*UI.cs`, `*UIManager.cs` | `ui-system`, `tweening` |
| `Core/Pool`, `PooledObject` 사용처 | `object-pool` |
| `Core/Reactive`, `ReactiveValue` 구독처 | `reactive` |
| `Core/Localization`, `Localized*` 사용처 | `localization` |
| `AudioManager`·`ResourceManager` 호출처 | `audio-system` |
| `Scripts/InGame/`, 씬 구성 | `scene-structure` |
| `Scripts/Playworks/`, `Luna.Unity.*` 호출처 | `playworks-lifecycle`, `playworks-analytics` |
| `*Config.cs`, `[LunaPlaygroundField]` | `playworks-config` |
| `luna.json`, 입력 모듈, 빌드 설정 | `playworks-build` |

각 위반은 **파일:줄**, 위반한 규칙, 근거 코드 인용으로 기록한다.

## Step 2: 아키텍처

- 매니저 접근이 `Singletons.Get<T>()` 뿐인가. Awake(`OnSingletonAwake`)에서 다른 매니저의 값을 읽지 않는가.
- 게임 시작·종료가 `InGameManager.OnGameStarted()` / `OnGameEnded(bool)` 을 거치는가. `Luna.Unity.*` 직접 호출이 `PlayworksManager`·`PlayableAnalytics` 밖에 없는가.
- UI 가 게임 상태를 소유하지 않는가. UI 는 UIManager 로만 열고 닫는가.
- 튜닝 값이 코드 상수가 아니라 `ConfigAsset` 에 있는가. 대시보드에 노출할 값만 `[LunaPlaygroundField]` 인가.
- 기존 패턴과 일관된가. 단일 책임: 클래스가 바뀌는 이유가 하나인가.

## Step 3: 플레이어블 특화

- **빌드 제약**: `build-constraints` 의 절대 금지 표에 걸리는 것이 새로 들어왔는가. 에디터에서만 맞는 실행 순서에 기대지 않는가.
- **프레임 독립**: delta 를 쓰는가. `Time.timeScale` 을 직접 건드리지 않는가. 게임플레이 로직에 `async`/`await` 가 없는가.
- **핫패스**(`Update`, 풀 대여, 트윈 틱) 안에 할당·탐색·LINQ·문자열 결합이 없는가.
- **수명**: 구독 해제(`Disposables`), 풀 반환, 이벤트 `-=` 가 짝을 이루는가. 씬을 다시 로드하는 게임이면 재로드 뒤에도 정적 상태가 맞는가.
- Unity 오브젝트 null 처리 (`== null`), 파괴 뒤 접근이 없는가.
- **용량**: 새 패키지·에셋·폰트가 들어왔는가. 들어왔다면 사용자 확인이 있었는가. `Warning`/`Error` 로그를 진행 로그로 쓰지 않았는가.
- **분석 이벤트**: 세션당 256개·이름당 32개 한도를 넘길 호출 경로가 없는가. 종료 시점의 이벤트가 `LifeCycle.GameEnded()` 앞에 있는가.

## Step 4: 검증 가능성

- 하드코딩 값이 설정(`ConfigAsset`)으로 빠져 있는가.
- 기획서의 수락 기준마다 확인 방법(에디터 실행 절차 또는 Playworks 빌드에서 볼 항목)이 있는가.
- 이 변경이 Playworks 빌드 확인을 요구하는 종류(입력·압축·Luna API·렌더링·실행 순서)인가. 맞다면 보고에 적는다.

## Step 5: 보고 형식

```markdown
## 코드 리뷰: [대상]

### 규약: [CLEAN / ISSUES]
- `파일:줄` — 규칙 — 인용

### 아키텍처: [CLEAN / MINOR / VIOLATIONS]
### 플레이어블 특화: [CLEAN / ISSUES]
### 검증 가능성: [N/A / OK / GAPS]
### 잘된 점
(항상 쓴다)

### 필수 수정
(승인 전에 고쳐야 하는 것)

### 제안
(있으면 좋은 것)

### 판정: [NOT ASSESSED / APPROVED / APPROVED WITH SUGGESTIONS / CHANGES REQUIRED]
```

판정은 위에서부터 먼저 맞는 것:
1. **CHANGES REQUIRED** — 필수 수정이 하나라도 있다.
2. **NOT ASSESSED** — 리뷰할 것이 없거나 기준 스킬을 읽지 못했다. 무엇이 빠졌는지 쓴다.
3. **APPROVED WITH SUGGESTIONS** — 제안만 있다.
4. **APPROVED** — 아무것도 없다.

## Common Pitfalls

- 읽기만 한 리뷰와 실행까지 한 리뷰를 구분한다. 변경된 동작을 실행해 보지 못했으면 판정 옆에 `실행 미확인` 을 붙인다 (`work-rules` 3번). 예: `APPROVED WITH SUGGESTIONS (실행 미확인)`.
- `lessons` 에 기록된 문제가 이번 변경에서 되풀이됐으면 필수 수정으로 올린다.
- 확신 없는 지적은 "확인 필요" 로 따로 적는다. 짧은 함수에 대한 틀린 지적도 유창하게 쓰이므로, 입력을 실제로 따져 본 것만 결함으로 올린다.
- 반복되는 위반 패턴은 메모리에 남긴다 (에이전트에 메모리가 있을 때).

## References

- `smoke-check` — 변경 경로 실행 확인 · `work-rules` — 확인 단계와 보고 형식 · `lessons`
