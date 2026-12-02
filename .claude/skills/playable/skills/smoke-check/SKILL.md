---
name: smoke-check
description: Use when an implementation is finished and before handing it to review, or when you need to drive the live Unity Editor to verify a change in this playable-ad project — the smoke gate that bundles compile check, the Validate Luna Build validator, running the changed path in play mode, the core ad path (tutorial, first tap, HUD, game end, end card, CTA), and whether a Playworks browser check is required, and issues PASS, PASS WITH WARNINGS, FAIL, or NOT ASSESSED. Also covers how to target the right Editor when several are open. Korean triggers — 스모크 체크, 실행 확인, 검증, 컴파일 확인, 검증기, 에디터 구동, 플레이 모드, 핵심 경로.
argument-hint: "[full | quick]"
allowed-tools: Read, Glob, Grep, Bash(git *), Bash(unity *)
---

# 스모크 체크

"구현 끝" 과 "검수 준비 완료" 사이의 게이트. **FAIL 이면 검수로 넘기지 않는다.** 실패를 고치지 않는다. 보고만 한다.

## Scope

- 다루는 것: 컴파일, 검증기, 변경 경로 실행, 핵심 경로, Playworks 빌드 확인 필요 여부, 에디터 구동 방법.
- 다루지 않는 것: 빌드 실행과 브라우저 체크리스트 → `playworks-build`. 빌드 성능 수치 → `playworks-perf`. 코드 리뷰 → `review-code`.

## 에디터 지정

에디터는 사용자와 다른 에이전트가 같이 쓴다. 명령을 보내기 전에 대상을 확인한다.

- MCP(`mcp__UnityMCP__*`)가 있으면 먼저 `editor_status` 를 불러 **`projectPath` 가 이 프로젝트인지** 본다. 다른 프로젝트면 MCP 로 쓰기 명령을 보내지 않는다.
- MCP 가 없거나 대상이 다르면 CLI 를 쓴다. 도구 이름은 MCP 와 같다.
  ```bash
  unity status --format json --no-banner                         # 열린 에디터 목록
  unity command editor_status --project-path "<프로젝트 루트>" --format json --no-banner
  ```
- CLI 의 도구 인수는 `--level warn` 형식으로 쓴다 (`console level=warn` 은 `INVALID_COMMAND_ARGS` 로 실패한다).
  `--result-only` 를 붙이면 봉투(command·parameters·target) 없이 결과만 나온다.
- 플레이 중·컴파일 중이거나 저장하지 않은 씬이 있으면 끼어들지 않는다. 씬 저장은 부르지 않는다.
- 프리팹·씬을 저장하기 직전에 `git status --short -- Assets` 를 다시 본다. 시작할 때와 다르면 다른 사람이 같은 파일을 고치는 중일 수 있으니 저장하지 말고 돌려준다.
- 플레이 뷰가 Device Simulator 일 수 있다 (`PlayModeWindow.GetViewType()`). 해상도·방향 확인은 GameView 를 전제로 하지 말고 `Screen.orientation` 을 바꿨다가 되돌린다.
- 연결 실패·Safe Mode 는 `unity:unity-cli`. 도구 표는 [references/verification.md](references/verification.md).

## Step 1: 컴파일

- `recompile` → `recompile_status` 가 `completed`/`up_to_date` → `console_status` 의 `compilationFailed` 가 false.
- 끝났는지는 `status` 값으로만 판단한다. `recompile_status` 응답에는 컴파일 중에도 `"failed": false` 가 항상 들어 있어, `failed` 문자열로 종료를 잡으면 첫 응답에서 빠져나온다.
- 파일을 고친 직후의 `recompile` 은 자동 리프레시와 겹쳐 실패하거나, `recompile_status` 가 이전 결과를 돌려줄 수 있다. 실패 여부는 `console` 응답의 `groundTruth`(`compilationFailed`·`consoleErrors`)로 다시 보고, 그래도 애매하면 바꾼 멤버가 로드됐는지 `eval` 리플렉션으로 확인한다.
- 컴파일 에러가 있으면 즉시 **FAIL**.
- 에디터를 열 수 없으면 `NOT RUN` 으로 기록한다. NOT RUN 은 FAIL 이 아니고 PASS 도 아니다.

## Step 2: 검증기

메뉴 **PlayableAds > Tools > Validate Luna Build** (`Utils.PlayworksBuildValidator.Run()`).

```bash
unity command eval 'Utils.PlayworksBuildValidator.Run();' --project-path "<프로젝트 루트>" --format json --no-banner
```

- 결과는 콘솔에 `[PlayworksBuildValidator]` 접두어로 남는다. 마지막 줄이 `완료 — 에러 n, 경고 n` 이다.
- **에러가 하나라도 있으면 FAIL.** 경고는 이번 변경이 새로 만든 것만 WARNING 으로 올린다. 프로젝트 설정 경고(색 공간, URP 에셋 등)가 이번 변경 전부터 있었다면 "기존" 으로 구분해 적는다.

## Step 3: 변경 경로 실행 확인

컴파일과 검증기가 통과해도 여기까지 해야 확인이다 (`work-rules` 3번).

- `editor_play` 뒤 변경이 닿는 화면까지 가서 바꾼 동작을 직접 밟는다. 정상 경로 하나와 실패·중단 경로 하나 이상 (예: 종료 뒤 중복 종료 호출, 닫았다 다시 열기, Luna 일시정지 중 입력).
- `simulate_key`/`simulate_pointer` 는 Input System 전용이라 이 프로젝트(Input Manager Old)에서는 거부된다.
- `eval` 안에서 try/catch 로 잡은 예외는 콘솔에 남지 않는다. 잡았다면 반환값에 담아 "콘솔 Error" 수에 합친다.
- 입력을 흉내 낼 수 없으면 `eval` 로 진입점을 부른다. `eval` 은 statement block 이라 `using` 이 안 되므로 타입을 완전 수식한다.
  ```csharp
  var m = Core.Singletons.Get<InGame.InGameManager>(); m.OnGameStarted(); m.OnGameEnded(true);
  ```
- 본 것을 적는다: 콘솔의 새 Error·예외 수, 화면이 의도대로인지(`capture_game_view`, Overlay UI 포함은 `source=screen`), 어떤 입력에 어떤 반응이 있었는지.
- **에디터가 전면 창이 아니면 플레이 모드 프레임이 진행되지 않는다.** 동기 코드(로그, UI 열기)는 실행되지만 트윈·코루틴·`Update` 가 멈춰 버그처럼 보인다.
  시간이 흘러야 보이는 것을 확인하기 전에 `Time.frameCount` 가 두 `eval` 사이에 늘어나는지 보고, 늘지 않으면 한 `eval` 안에서
  `for (int i = 0; i < 250; i++) UnityEditor.EditorApplication.Step();` 으로 진행시킨다 (1회 = 0.02초, scaled·unscaled 동일). `Step()` 이 남기는 일시정지는 `editor_stop` 뒤
  `UnityEditor.EditorApplication.isPaused = false;` 로 되돌린다. Run In Background 는 프로젝트 설정이라 켜지 않는다.
- 콘솔을 읽을 때는 스택 트레이스 때문에 출력이 크다. `clear_console` 뒤 필요한 구간만 읽거나, `eval` 안에서 `Application.logMessageReceived` 로 로그를 모아 반환값으로 받는다.
- CLI 의 `eval` 응답은 보낸 코드를 그대로 되돌려 주고, 반환 문자열은 줄바꿈이 이스케이프된 **한 줄**이다. 줄 단위로 자르면(`cut`, `head`) 결과를 잃는다 — `--result-only` 로 반환값만 받거나, 파일로 받은 뒤 `result.result` 만 뽑는다.
- **셰이더를 바꾼 직후 캡처하면 글자·메시가 하늘색 사각형으로 찍힌다.** 에디터가 셰이더를 비동기로 컴파일하는 동안의 대체 셰이더다. 버그로 판단하기 전에 `UnityEditor.ShaderUtil.anythingCompiling` 이 false 가 될 때까지 기다리거나 `ShaderUtil.CompilePass` 로 미리 컴파일한 뒤 다시 찍는다.
- 확인이 끝나면 `editor_stop`. 밟지 못한 경로는 `NOT RUN` 과 이유를 적고 Step 4 표의 수동 항목으로 넘긴다.

## Step 4: 핵심 경로 (`quick` 이면 변경과 닿는 항목만)

에디터를 구동할 수 있으면 직접 밟고, 밟지 못한 항목만 사용자에게 확인을 요청한다. 서브에이전트로 돌 때는 그 항목을 결과로 돌려준다.

| # | 경로 | 확인 |
|---|---|---|
| 1 | Play 진입 → 매니저 초기화 로그에 Error 없음, 튜토리얼 UI 표시 | |
| 2 | 첫 입력 → `[InGameManager::OnGameStarted]` 1회, HUD 표시 | |
| 3 | 종료 → `[PlayworksManager::OnGameEnded]` 1회, 엔드카드 표시, 분석 이벤트가 `GameEnded` 앞 | |
| 4 | CTA 버튼 → `[PlayworksManager::InstallFullGame]` 로그 | |
| 5 | Luna 일시정지·재개 (`GamePause` 컨텍스트 메뉴 Test) → `timeScale` 0 과 복귀 | |
| 6 | 세로·가로 전환에서 SafeArea 안에 UI | |

변경과 무관한 항목은 건너뛰고 "미해당" 으로 적는다.

## Step 5: Playworks 빌드 확인 필요 여부

- 변경이 **입력·압축·Luna API·렌더링·실행 순서** 중 하나에 닿으면 Playworks 빌드를 브라우저에서 봐야 완료다.
- 빌드는 Playworks 창에서 사람이 돌린다. 에이전트가 확인하지 못했으면 `빌드 미확인` 으로 적고, 브라우저에서 볼 항목을 `playworks-build` 의 브라우저 검증 체크리스트에서 골라 적는다.
- Develop 빌드(`LunaTemp/stage4/develop`)가 이미 있으면 구간별 수치는 `playworks-perf` 로 잴 수 있다.

## Step 6: 보고

```markdown
# 스모크 체크 — YYYY-MM-DD — [full|quick]

## 컴파일: [OK | FAIL | NOT RUN]
## 검증기: [에러 n · 경고 n (신규 n) | NOT RUN]
## 변경 경로 실행: [확인한 경로 | NOT RUN — 이유]
## 핵심 경로
| # | 결과 | 비고 |
## Playworks 빌드: [확인 | 빌드 미확인 — 볼 항목 | 해당 없음]
## 판정: [PASS / PASS WITH WARNINGS / FAIL / NOT ASSESSED]
```

판정, 먼저 맞는 것: **FAIL** (컴파일 실패, 검증기 에러, 실행·핵심 경로 실패) → **NOT ASSESSED** (변경 경로를 실행하지 못했고 수동 확인도 못 받음. 컴파일만 통과한 상태가 여기다) → **PASS WITH WARNINGS** (신규 검증기 경고, 빌드 미확인) → **PASS**.

보고서를 `Docs/qa/smoke-YYYY-MM-DD.md` 에 남길지 묻는다. 승인 없이는 쓰지 않는다.

## Common Pitfalls

- 에디터가 둘 이상 열려 있으면 MCP 가 다른 프로젝트로 붙을 수 있다. `projectPath` 를 확인하지 않고 `eval`·`recompile` 을 보내지 않는다.
- 플레이 모드 진입 직후에는 도메인 리로드로 연결이 한 번 끊길 수 있다. `editor_status` 의 `playMode` 가 `playing` 인지 확인한 뒤 다음 명령을 보낸다.
  플레이 중에는 `status` 도 `ready` 가 아니라 `playing` 이므로, "`ready` 가 될 때까지 대기" 로 짜면 끝나지 않는다.
- PASS WITH WARNINGS 는 인계를 막지 않는다. `quick` 은 특정 실패를 고친 뒤 재확인용이다.

## References

- [references/verification.md](references/verification.md) — 연결 구성과 도구 표
- `playworks-build` — 빌드 실행·브라우저 체크리스트 · `playworks-lifecycle` — 생명주기 로그 기준 · `work-rules`
