# 실기기 측정 — 안드로이드 Chrome 을 CDP 로

스로틀 추정보다 실측이 정확하다. 특히 GPU 가 약한 저가기(Redmi 13C · Galaxy A14 등)의 오버드로우 문제는 데스크톱에서
재현되지 않는다. 같은 스크립트를 `--cdp` 로 실기기에 붙여 돌린다.

## 준비 (한 번)

1. 폰: 설정 > 휴대전화 정보 > 빌드 번호 7번 탭 → 개발자 옵션 > **USB 디버깅** 켬.
2. PC: `adb` (Android SDK platform-tools, 또는 `winget install Google.PlatformTools`).
3. 폰 Chrome 을 실행해 둔다 (게임 탭은 스크립트가 새로 연다).

## 연결

```bash
adb devices                                                   # 기기가 'device' 로 보여야 한다 (폰에서 RSA 허용)
adb forward tcp:9222 localabstract:chrome_devtools_remote     # 폰 Chrome 의 DevTools 포트를 PC 9222 로
curl http://127.0.0.1:9222/json/version                       # Browser 버전이 나오면 OK
```

빌드가 PC 로컬 서버(`LunaTemp/stage4/develop`)에 있으면 폰에서 PC 로 접근할 수 있어야 한다.
`adb reverse tcp:8000 tcp:8000` 뒤 `python -m http.server 8000 -d LunaTemp/stage4/develop` 로 띄우고
대상 URL 은 `http://127.0.0.1:8000/iframe.html` 로 준다 (폰 입장의 127.0.0.1 이 reverse 로 PC 에 닿는다).
Playworks 미리보기 URL 은 그대로 쓴다.

## 측정

```bash
python perf_run.py   http://127.0.0.1:8000/iframe.html --cdp http://127.0.0.1:9222 --scenario scenarios/template.json --out out/redmi13c --fps-min 30
python draw_probe.py http://127.0.0.1:8000/iframe.html --cdp http://127.0.0.1:9222 --scenario scenarios/template.json --out out/redmi13c
```

- `--cdp` 에서는 `--throttle`·`--viewport`·`--dpr` 가 무시된다 (기기 값). 좌표 `0~1` 은 기기 화면 비율로 환산된다.
- 입력은 `--input touch` 를 권장한다 — 실기기에서 마우스 이벤트 경로는 실제 사용자와 다르다.
- 화면이 꺼지거나 Chrome 이 백그라운드로 가면 rAF 가 멈춘다. 측정 중 폰을 켜 둔다.
- `heapMB` 는 폰 Chrome 의 값이다. 64비트 폰이 아니면 32비트 힙 한도(≈ 1 GB 미만)를 염두에 둔다.

## 수동 확인 (스크립트 없이)

PC Chrome 에서 `chrome://inspect/#devices` → 폰 탭의 **inspect** → Performance 패널로 녹화. 프레임 차트와 GPU 트랙을
볼 수 있고, `.cpuprofile` 대신 trace 를 저장한다. 빠르게 확인할 땐 빌드 URL 에 `?fps` 를 붙이면 Luna 의 FPS 오버레이가 뜬다.

## 레드미 13C 참고

- Helio G85 (A75×2 + A55×6, 2020년 칩), Mali-G52 MC2, RAM 4~8 GB. Galaxy A14 4G 와 같은 급, A24/A25 보다 한 단계 아래.
- 데스크톱 스로틀로는 **×6** 에 가깝다. 기준은 평균 30fps 이상, max 100ms 이하로 본다.
- GPU 가 병목이면 CPU 프로파일에 안 보인다 — `prof_report` 의 `render*` 가 작아도 fps 가 낮으면 드로우·오버드로우를 의심한다.
