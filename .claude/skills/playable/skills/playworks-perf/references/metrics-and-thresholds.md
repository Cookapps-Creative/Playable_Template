# 지표 · 스로틀 · 기준치

## 지표 정의

| 지표 | 출처 | 의미 |
|------|------|------|
| `fps` | 게임 프레임의 `requestAnimationFrame` 간격 평균 | 체감 부드러움. 60Hz 화면에서 60 이 상한 |
| `p50` / `p95` | 프레임 간격 분포 (ms) | p50 = 평소, p95 = 가끔 오는 긴 프레임 |
| `max` | 구간 내 가장 긴 프레임 (ms) | 한 번의 끊김(히치). 첫 표시·셰이더 컴파일·텍스처 업로드가 주범 |
| `over33` | 33.4ms(30fps) 를 넘긴 프레임 수 | 구간 길이에 비례하므로 비율로 본다 |
| `heapMB` | CDP `Performance.getMetrics` 의 `JSHeapUsedSize` | 구간마다 계속 오르면 누수 또는 풀 미사용 |
| `draws` | 한 프레임의 `graphicsDevice.draw` 호출 수 | Luna 는 UI 배칭이 없어 ≈ 켜진 Graphic 수 + 스프라이트/메쉬/파티클 |
| `verts` | 그 프레임의 정점 수 합 | TMP 텍스트·파티클이 크다 |
| VRAM | `w × h × 4`(밉맵 ×4/3) 합 | 압축 텍스처가 없으므로 RGBA8 기준 추정치 |

## 스로틀 배율 ↔ 기기

데스크톱 Chrome 의 CPU 스로틀(`Emulation.setCPUThrottlingRate`)은 메인 스레드만 느리게 한다. 대략의 대응:

| 배율 | 대응 기기 (Geekbench 6 단일코어 기준) | 용도 |
|------|---------------------------------------|------|
| 1 | 데스크톱 | 기능 확인용. 성능 수치로 쓰지 않는다 |
| 2 | 상급 폰 (iPhone 13+, Galaxy S22+) | — |
| 4 | **중급기** — Galaxy A24/A25 (Helio G99 / Exynos 1280), iPhone 8~XR | **기본값**. 트래픽의 중앙값 |
| 6 | **저가기** — Redmi 13C (Helio G85), Galaxy A14 4G (Helio G80), Redmi 9A | 하위 20~30%. 여기서 돌면 거의 다 돈다 |

GPU 는 스로틀되지 않는다. Mali-G52(Redmi 13C) 급은 오버드로우(전면 반투명 이미지 겹침)에 특히 약하므로
드로우 수와 전면 레이어 수는 실기기로 확인한다 ([real-device.md](real-device.md)).

## 기준치 (기본값)

| 지표 | 기준 | 옵션 |
|------|------|------|
| 평균 fps | ≥ 45 (스로틀 4) / ≥ 30 (스로틀 6, 실기기 저가폰) | `perf_run --fps-min` |
| p95 | ≤ 40 ms | `perf_run --p95-max` |
| max | ≤ 60 ms (연출 구간은 100 까지 허용) | `perf_run --frame-max` |
| JS 힙 | ≤ 200 MB, 구간 간 단조 증가 없음 | `perf_run --heap-max` |
| 드로우 | ≤ 120 / 구간 | `draw_probe --draws-max` |
| 추정 VRAM | ≤ 96 MB | `tex_probe --vram-max` |
| 콘솔 | error / pageerror 0, `InternalErrorShader` 0 | `console_probe` |
| 번들 | 네트워크 한도 (대부분 5 MB, Meta 2 MB) | `size_report --limit-mb` |

Luna 의 Performance Indicator(RAM 256 MB 이하 · 추정 FPS 30 이상이 Good) 와 같은 방향이지만 더 엄격하다.
기준은 프로젝트 상황에 맞게 옵션으로 조정하되, **완화했다면 보고서에 적는다.**

## 결과 JSON

- `perf.json` — `{"info": {gl, loadSeconds, throttle, viewport}, "phases": {이름: {n, fps, avg, p50, p95, max, over33, heapMB}}}`
- `draws.json` — `{이름: {"summary": {total, verts, byMaterial, byTexture, byRoot}, "draws": [{node, mat, tex, verts}]}}`
- `textures.json` — `{"vramMB", "textures": [{name, w, h, format, mip, cube, rt, uploaded, mb}]}`
- `console.json` — `{"flagged": [[count, kind, text]], "other": [...], "failedRequests": [[status, url]]}`
- `*.cpuprofile` — Chrome DevTools Performance 패널에 드래그해서 열 수 있다

## 전/후 비교 예

```bash
python perf_run.py  <target> --scenario s.json --out out/before
# ... 수정 ...
python perf_run.py  <target> --scenario s.json --out out/after
python - <<'EOF'
import json
a, b = (json.load(open("out/%s/perf.json" % k, encoding="utf-8"))["phases"] for k in ("before", "after"))
for k in a:
    print("%-16s fps %5.1f → %5.1f   p95 %5.1f → %5.1f   max %6.1f → %6.1f" % (k, a[k]["fps"], b[k]["fps"], a[k]["p95"], b[k]["p95"], a[k]["max"], b[k]["max"]))
EOF
```
