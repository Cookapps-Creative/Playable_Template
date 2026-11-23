---
name: playworks-perf
description: Use when measuring or optimizing runtime performance of a Playworks (Luna) build — frame time per phase (fps, p95, max frame, JS heap), draw calls per phase, GPU texture list and VRAM, console errors and pink-material warnings, CPU profile hotspots and spike frames, and bundle size breakdown — with the bundled Playwright scripts that drive a local Develop build, a preview URL, or a real Android phone over CDP, under CPU throttling that approximates mid/low-end devices (Galaxy A2x, Redmi 13C). Use before guessing at optimizations; measure first. Korean triggers — 성능, 최적화, 프레임, fps, 끊김, 드로우 콜, 드로우 수, 텍스처 메모리, 프로파일, 스파이크, 용량 분석, 저사양, 레드미, 실기기 측정.
---

# Playworks Performance Measurement

Luna 빌드는 에디터 Profiler 로 잴 수 없다. 이 스킬의 스크립트가 **빌드를 브라우저에서 직접 돌리며** 숫자를 뽑는다.
최적화는 항상 **측정 → 가장 큰 원인 하나 수정 → 재측정** 순서다. 감으로 고치지 않는다.

## Scope

- 다루는 것: 구간별 프레임 시간, 드로우 수, 텍스처/VRAM, 콘솔 경고, CPU 프로파일, 번들 용량 분석, 실기기 측정, 기준치.
- 다루지 않는 것: 무엇을 어떻게 고칠지 → `ui-system`(Luna 렌더링 제약), `playworks-build`(luna.json 압축), `playworks-asset-conversion`(텍스처 변환).

**핵심 파일** — `scripts/lunaperf.py`(공통) · `scripts/perf_run.py` · `scripts/draw_probe.py` · `scripts/tex_probe.py` ·
`scripts/console_probe.py` · `scripts/prof_report.py` · `scripts/size_report.py` · `scripts/scenarios/*.json`

## Critical Rules

- **스로틀 없이 잰 숫자는 보고하지 않는다.** 데스크톱 기본값은 저가폰의 5~10배 빠르다. 기본 `--throttle 4`(중급기), 저가기는 `6`.
- **구간(phase)별로 잰다.** 전체 평균은 끊김을 숨긴다. 튜토리얼·전투·연출·엔드카드처럼 화면이 바뀌는 지점마다 `measure`.
- **같은 시나리오·같은 스로틀로 전/후를 비교한다.** 결과 폴더를 바꿔 두 번 돌리고 `perf.json` 을 나란히 본다.
- Luna 는 UI 를 배칭하지 않는다 — **드로우 수 ≈ 켜진 Graphic 수**. 드로우를 줄이려면 Graphic 을 끄거나 합친다.
- 기준치 판정(FAIL)은 종료 코드 1 이다. 기준치는 [references/metrics-and-thresholds.md](references/metrics-and-thresholds.md).

## 준비

```bash
pip install playwright          # Chrome 은 설치된 것을 쓴다 (channel=chrome). 없으면 playwright install chrome
```

측정 대상(`<target>`)은 다음 중 하나다.

| 대상 | 예 | 비고 |
|------|----|------|
| Develop 빌드 폴더 | `LunaTemp/stage4/develop` 또는 그 안의 `iframe.html` | Playworks 창에서 Develop 한 번 돌리면 생긴다. 로컬 http 서버로 자동 서빙 |
| Playworks 미리보기 URL | `https://playground.lunalabs.io/...` | 로그인 쿠키가 필요하면 `--cdp` 로 로그인된 Chrome 에 붙는다 |
| 네트워크용 단일 HTML / zip | `build/index.html`, `build.zip` | 자동 서빙·압축 해제 |
| 실기기 | `--cdp http://127.0.0.1:9222` | [references/real-device.md](references/real-device.md) |

`LunaTemp/stage4/create-hub/*.zip` 은 Create Hub 가 채워 주는 설정(`LUNA_PLAYGROUND_BUNDLES`)이 비어 있어 **단독 실행이 안 된다.**

## Step 1: 시나리오 작성

게임 흐름을 JSON 으로 적는다. 좌표는 `0~1` 이면 뷰포트 비율, `1` 초과면 px. 템플릿 기본 흐름은 `scripts/scenarios/template.json`.

```json
{ "steps": [
  { "measure": "tutorial", "secs": 4 },
  { "tap": [0.5, 0.5] },
  { "profile": "start" },
  { "measure": "battle", "secs": 6 },
  { "drag": [0.2, 0.75, 0.5, 0.4], "secs": 0.6 },
  { "profile": "stop", "name": "battle" },
  { "wait_for": "EndCardUI(Clone)", "timeout": 30, "optional": true },
  { "measure": "endcard", "secs": 5 }
]}
```

step 종류: `measure`(구간 측정) · `tap` · `drag` · `wait` · `wait_for`(엔티티가 켜질 때까지; 이름은 Unity 오브젝트명, 인스턴스는 `(Clone)`) ·
`profile start/stop`(CPU 프로파일) · `shot`(스크린샷). 루트 `warmup`(기본 1.5초)은 로딩 직후 스파이크를 첫 구간에서 뺀다.

## Step 2: 측정

```bash
cd .claude/skills/playable/skills/playworks-perf/scripts
python perf_run.py      <target> --scenario scenarios/template.json --out out/base   # 프레임 시간·힙 + 기준치 판정
python draw_probe.py    <target> --scenario scenarios/template.json --out out/base   # 구간별 드로우 수·텍스처별·루트별
python tex_probe.py     <target> --scenario scenarios/template.json --out out/base   # 텍스처 목록·VRAM·미사용 후보
python console_probe.py <target> --scenario scenarios/template.json --out out/base   # 에러·경고·핑크 머티리얼·실패 요청
python prof_report.py   out/base/battle.cpuprofile                                   # 함수별 self/total
python prof_report.py   out/base/battle.cpuprofile --spikes 60                       # 60ms 넘긴 프레임 분해
python size_report.py   LunaTemp/stage3/stats.json                                   # 번들 용량 (zip·html 도 받는다)
```

공통 옵션: `--throttle 4` · `--viewport 390x844` · `--dpr 2` · `--input mouse|touch` · `--ready-entity TutorialUI(Clone)` · `--headed`(창 표시).

## Step 3: 읽는 법

| 증상 | 먼저 볼 것 | 흔한 원인 |
|------|-----------|----------|
| 평균 fps 낮음 (p50 높음) | `draw_probe` 드로우 수, `prof_report` total 의 `render*` 비율 | Graphic 과다, 전면 반투명 겹침, 파티클 수 |
| p50 은 괜찮은데 max/p95 큼 | `prof_report --spikes` | 첫 표시 시 `texImage2D`(텍스처 업로드)·`getProgramParameter`(셰이더 컴파일) → 미리 그리기(`BaseUIManager.Preload`), 이펙트 워밍업 |
| 특정 구간만 느림 | 그 구간의 `draw_probe` by root | 그 화면에서만 켜지는 Graphic·이펙트 |
| 힙이 구간마다 증가 | `perf_run` heapMB 추이 | Instantiate/Destroy 반복(→ 풀), 클로저·리스트 누수 |
| 핑크·안 보이는 오브젝트 | `console_probe` 의 `InternalErrorShader`·`Material not found` | 커스텀 셰이더, 빌드 제외된 머티리얼 |
| 용량 초과 | `size_report` 종류별 | 텍스처(→ luna.json), 오디오(→ 22kHz·모노), 폰트(→ alphabet) |

## Common Pitfalls

- 에디터 Play 의 fps 는 아무 의미가 없다 — Luna 런타임은 별개 엔진이다.
- 첫 구간의 `max` 가 크면 로딩 잔여일 수 있다. `warmup` 을 늘리거나 첫 `measure` 앞에 `wait` 를 둔다.
- 브라우저 창이 백그라운드면 rAF 가 멈춘다. headless 기본값이 안전하고, `--headed` 는 창을 앞에 둔다.
- `tex_probe` 의 "업로드되지 않음"은 **이번 플레이에서** 안 쓰였다는 뜻이다. 분기·대시보드 값에 따라 쓰일 수 있다.
- 스로틀은 CPU 만 느리게 한다. GPU 가 약한 저가기(Mali-G52 등)의 오버드로우 문제는 실기기에서만 보인다 → `real-device.md`.
- 미리보기 URL 의 빌드는 Playworks 서버가 다시 패키징한 것이라 로컬 Develop 과 로딩 시간이 다르다. 프레임 시간 비교는 같은 종류끼리.

## Verify

- 수정 전/후를 같은 시나리오·스로틀로 재서 `perf.json` 의 fps·p95·max 와 `draws.json` 의 total 이 개선됐는지 확인한다.
- 기준치 통과(종료 코드 0) + `console_probe` 에러 0.

## References

- [references/metrics-and-thresholds.md](references/metrics-and-thresholds.md) — 지표 정의, 기기별 스로틀 배율, 기준치, 결과 JSON 형식
- [references/real-device.md](references/real-device.md) — 안드로이드 실기기(레드미 13C 등) 를 `--cdp` 로 측정하는 절차
- `ui-system`(Luna 렌더링 제약·UI 이펙트) · `playworks-build`(luna.json·용량 한도) · `playworks-asset-conversion`(텍스처 변환)
