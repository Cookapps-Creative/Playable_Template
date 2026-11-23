# 검증 — 공식 Unity MCP / Unity CLI

이 프로젝트의 에디터 연동은 **공식 Unity MCP** 와 같은 도구를 쓰는 **Unity CLI** 다. MCP 도구가 없는 에이전트(designer, reviewer)는 CLI 로 같은 일을 한다.

## 연결 구성

| 항목 | 값 |
|------|-----|
| 에디터 패키지 | `com.unity.pipeline` (`Packages/manifest.json`) |
| Claude Code MCP 서버 | `UnityMCP` — 루트 `.mcp.json`(팀 공유), stdio `unity mcp`. `.claude/settings.json` 의 `enabledMcpjsonServers` 로 자동 승인 |
| CLI | `%LOCALAPPDATA%\Unity\bin\unity.exe` — 설치 시 사용자 PATH 에 등록 (`unity status`, `unity command <tool>`) |

- MCP 는 `--project-path` 없이 실행하므로 Claude Code 를 **프로젝트 루트에서** 띄워야 한다 (CLI 가 현재 폴더의 에디터를 찾는다).
- **에디터가 둘 이상 열려 있으면 MCP 가 다른 프로젝트로 붙을 수 있다.** 쓰기 명령 전에 `editor_status` 의 `projectPath` 를 확인하고,
  다르면 CLI 에 대상을 지정한다: `unity command <tool> --project-path "<프로젝트 루트>" --format json --no-banner`.
  인자는 도구 이름 뒤에 그대로 붙인다 (예: `unity command eval '<C# 코드>' --project-path …`).
- 처음 세팅: Unity CLI 설치 → Claude Code 재시작(PATH 반영) → 이 프로젝트 에디터를 연 상태에서 `/mcp` 로 연결 확인.
- `unity` 를 찾지 못해 `Connection closed` 가 나면 PATH 반영 전 터미널이다 — 터미널/Claude Code 를 새로 연다.
- 같은 이름을 로컬 스코프(`claude mcp add -s local`)로 등록하면 `.mcp.json` 보다 우선하므로 등록하지 않는다.

- MCP 도구는 `mcp__UnityMCP__<tool>` 이름으로 노출된다. 도구 이름은 CLI 의
  `unity command <tool>` 과 **동일**하다 — MCP 가 안 붙은 세션에서는 CLI 로 같은 일을 한다.
- 도구 목록은 에디터가 정의한다. 추측하지 말고 `unity list` 로 확인한다.
- 연결 실패·Safe Mode·다중 에디터(`--project-path`)는 공식 `unity:unity-cli`
  스킬의 절차를 따른다. 대표 증상:
  - `unity status` 가 비어 있음 + `unity pipeline list` 에서 `Pipeline=true`, `서버 연결 가능=false`
    → 에디터가 패키지를 아직 로드하지 않았음(에디터 창 포커스/재시작) 또는 컴파일 에러로 Safe Mode.

## 표준 검증 루프

| 단계 | MCP 도구 | 비고 |
|------|---------|------|
| 재컴파일 | `recompile` → `recompile_status` | 에디터가 백그라운드여도 동작. `completed`/`up_to_date` 까지 폴링 |
| 컴파일 실패 여부 | `console_status` | 컴파일 실패 플래그 + 콘솔 카운트 |
| 에러/경고 확인 | `console` (`level=warn`, `tail=N`) | `cursor`/`since` 로 이후 로그만 따라가기 |
| 플레이 모드 | `editor_play` / `editor_stop` / `editor_pause` | |
| 게임 화면 | `capture_game_view` | `source=screen` 은 Overlay UI 포함, `source=camera` 는 제외 |
| 씬 뷰 | `capture_scene_view` | |
| 열린 씬 | `list_open_scenes` | 저장 안 된 변경은 `isDirty` |
| 계층 | `get_scene_hierarchy` | 노드의 `instanceId`/`hierarchyPath` 는 다른 GameObject 도구에 그대로 사용 |
| 에디터 상태 | `editor_status` | 컴파일/플레이 상태 |
| 임의 C# | `eval` | statement block — `using` 불가, 타입은 완전 수식(`UnityEngine.GameObject`) |

> 씬/에셋을 바꾸는 도구(`create_gameobject` 등)는 변경만 하고 **저장하지 않는다.**
> 의도한 변경이면 `save_scene`, 아니면 사용자에게 알린다.

> 에셋 경로를 받는 도구는 authoring root(`get_authoring_root`) 기준으로 해석·제한된다.
> 경로 오류가 나면 먼저 authoring root 를 확인한다.
