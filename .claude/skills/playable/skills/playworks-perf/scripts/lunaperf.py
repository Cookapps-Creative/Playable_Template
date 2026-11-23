"""Playworks(Luna) 빌드 측정 공통 모듈.

모든 측정 도구가 공유한다 — 대상 열기(URL·로컬 폴더·zip), 게임 프레임 찾기, 로딩 대기,
CPU 스로틀, 입력(탭·드래그), 프레임 시간 통계, 시나리오 실행.

대상(target) 은 셋 중 하나다.
  - URL            Playworks 미리보기 / Develop 서버 / 아무 http 주소
  - 폴더 또는 html  로컬 빌드 산출물. 임시 http 서버로 서빙한다 (file:// 는 Luna 가 돌지 않는다)
  - zip            Publish 빌드 zip. 임시 폴더에 풀어 서빙한다

실기기(안드로이드 Chrome) 는 `--cdp http://127.0.0.1:9222` 로 붙는다 (references/real-device.md).
"""
import argparse
import functools
import http.server
import json
import os
import sys
import tempfile
import threading
import time
import zipfile

from playwright.sync_api import sync_playwright

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")


def die(msg):
    """메시지를 콘솔 인코딩과 무관하게 출력하고 종료한다 (예외 메시지의 한국어는 cp949 콘솔에서 깨진다)."""
    print("[lunaperf] " + msg, flush=True)
    sys.exit(2)

CHROME_ARGS = ["--use-angle=d3d11", "--ignore-gpu-blocklist", "--enable-gpu-rasterization",
               "--autoplay-policy=no-user-gesture-required"]

# ---------------------------------------------------------------- 브라우저 쪽 JS
JS_HAS_APP = "() => !!(window.pc && pc.Application && pc.Application.getApplication())"
JS_HAS_ENTITY = "(n) => { const a = pc.Application.getApplication(); const e = a.root.findByName(n); return !!(e && e.enabled); }"
JS_ROOT_COUNT = "() => pc.Application.getApplication().root.children.length"
JS_GL_INFO = r"""() => {
  const c = document.querySelector('canvas'); if (!c) return 'no canvas';
  const gl = c.getContext('webgl2') || c.getContext('webgl'); if (!gl) return 'no gl';
  const e = gl.getExtension('WEBGL_debug_renderer_info');
  return (gl instanceof WebGL2RenderingContext ? 'webgl2 ' : 'webgl1 ') + (e ? gl.getParameter(e.UNMASKED_RENDERER_WEBGL) : '?') + ' canvas=' + c.width + 'x' + c.height; }"""
JS_REC_START = r"""() => {
  window.__ft = []; window.__rec = true; let last = performance.now();
  const loop = (t) => { if (!window.__rec) return; window.__ft.push(t - last); last = t; requestAnimationFrame(loop); };
  requestAnimationFrame(loop); return 'ok'; }"""
JS_REC_FLUSH = r"""() => {
  const a = (window.__ft || []).slice(1); window.__ft = []; if (!a.length) return null;
  const s = a.slice().sort((x, y) => x - y); const avg = a.reduce((p, c) => p + c, 0) / a.length;
  const q = (f) => +s[Math.min(s.length - 1, Math.floor(s.length * f))].toFixed(1);
  return { n: a.length, fps: +(1000 / avg).toFixed(1), avg: +avg.toFixed(1), p50: q(0.5), p95: q(0.95), max: +s[s.length - 1].toFixed(1), over33: a.filter(x => x > 33.4).length }; }"""


# ---------------------------------------------------------------- 로컬 서빙
SERVER_ERRORS = []              # 로컬 서버가 4xx/5xx 로 응답한 (status, path) — 워커에서 온 요청도 잡힌다


class _QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def log_request(self, code="-", size="-"):
        if isinstance(code, int) and code >= 400:
            SERVER_ERRORS.append((code, self.path))

    def do_GET(self):
        if self.path == "/favicon.ico":     # 빌드에 없는 파비콘 — 콘솔 404 소음 제거
            self.send_response(204)
            self.end_headers()
            return
        http.server.SimpleHTTPRequestHandler.do_GET(self)

    def do_POST(self):          # Develop 빌드의 /tracing, /runtime/diagnostics 전송 — 본문을 읽고 204 (501·연결 리셋 소음 제거)
        self.rfile.read(int(self.headers.get("Content-Length") or 0))
        self.send_response(204)
        self.end_headers()


def _serve(directory):
    """폴더를 임시 http 서버로 서빙하고 base URL 을 돌려준다 (데몬 스레드)."""
    handler = functools.partial(_QuietHandler, directory=directory)
    # 브라우저는 에셋을 6개씩 병렬로 요청한다 — 단일 스레드 서버면 ERR_CONNECTION_REFUSED 가 난다
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
    srv.daemon_threads = True
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    return "http://127.0.0.1:%d/" % srv.server_address[1]


def resolve_target(target):
    """URL·폴더·html·zip 을 열 수 있는 URL 로 바꾼다."""
    if target.startswith("http://") or target.startswith("https://"):
        return target
    path = os.path.abspath(target)
    if path.lower().endswith(".zip"):
        tmp = tempfile.mkdtemp(prefix="lunaperf_")
        with zipfile.ZipFile(path) as z:
            z.extractall(tmp)
        path = tmp
    if os.path.isdir(path):
        for name in ("index.html", "iframe.html"):
            if os.path.exists(os.path.join(path, name)):
                return _serve(path) + name
        for root, _dirs, files in os.walk(path):
            if "index.html" in files:
                return _serve(root) + "index.html"
        die("index.html 을 찾지 못했다: " + path)
    if os.path.isfile(path):
        return _serve(os.path.dirname(path)) + os.path.basename(path)
    die("대상을 열 수 없다: " + target)


# ---------------------------------------------------------------- 공통 인자
def add_common_args(ap):
    ap.add_argument("target", help="URL | 빌드 폴더 | html | zip")
    ap.add_argument("--out", default="perf_out", help="결과 폴더 (기본 perf_out)")
    ap.add_argument("--scenario", help="시나리오 JSON (없으면 로딩 후 한 구간만 측정)")
    ap.add_argument("--throttle", type=float, default=4, help="CPU 스로틀 배율 (기본 4 = 중급기, 6 = 저가기)")
    ap.add_argument("--viewport", default="390x844", help="뷰포트 WxH (기본 390x844)")
    ap.add_argument("--dpr", type=float, default=2, help="devicePixelRatio (기본 2)")
    ap.add_argument("--input", choices=["mouse", "touch"], default="mouse", help="입력 방식 (기본 mouse)")
    ap.add_argument("--ready-entity", help="로딩 완료로 볼 엔티티 이름 (예: TutorialUI(Clone))")
    ap.add_argument("--ready-timeout", type=float, default=90)
    ap.add_argument("--cdp", help="실기기/기존 Chrome 에 CDP 로 연결 (예: http://127.0.0.1:9222)")
    ap.add_argument("--headed", action="store_true", help="브라우저 창을 띄운다")


def load_scenario(path):
    if not path:
        return {"steps": [{"measure": "idle", "secs": 6}]}
    with open(path, encoding="utf-8") as f:
        return json.load(f)


# ---------------------------------------------------------------- 세션
class Session(object):
    """브라우저 한 개 + 게임 프레임 한 개. `with Session(args) as s:` 로 쓴다."""

    def __init__(self, args):
        self.args = args
        self.url = resolve_target(args.target)
        self.frame = None
        self.console = []           # (type, text)
        self.failed = []            # (status|failure, url) — 404·5xx·연결 실패
        self.load_seconds = None
        os.makedirs(args.out, exist_ok=True)

    # -- 수명 --
    def __enter__(self):
        self._pw = sync_playwright().start()
        a = self.args
        if a.cdp:
            self.browser = self._pw.chromium.connect_over_cdp(a.cdp)
            self.context = self.browser.contexts[0] if self.browser.contexts else self.browser.new_context()
        else:
            w, h = (int(v) for v in a.viewport.lower().split("x"))
            self.browser = self._pw.chromium.launch(channel="chrome", headless=not a.headed, args=CHROME_ARGS)
            self.context = self.browser.new_context(viewport={"width": w, "height": h}, device_scale_factor=a.dpr,
                                                    is_mobile=True, has_touch=(a.input == "touch"))
        self.page = self.context.new_page()
        self.page.on("console", lambda m: self.console.append((m.type, m.text)))
        self.page.on("pageerror", lambda e: self.console.append(("pageerror", str(e))))
        self.page.on("response", lambda r: self.failed.append((r.status, r.url)) if r.status >= 400 else None)
        self.page.on("requestfailed", lambda r: self.failed.append((r.failure or "failed", r.url)))
        self.cdp = self.context.new_cdp_session(self.page)
        self.cdp.send("Performance.enable")
        self._open_and_wait()
        return self

    def __exit__(self, *exc):
        try:
            if not self.args.cdp:
                self.browser.close()
            else:
                self.page.close()
        finally:
            self._pw.stop()

    # -- 로딩 --
    def _open_and_wait(self):
        a = self.args
        t0 = time.time()
        self.page.goto(self.url)
        deadline = t0 + a.ready_timeout
        while time.time() < deadline:
            time.sleep(0.5)
            self.frame = self._find_game_frame()
            if self.frame is None:
                continue
            try:
                if self.frame.evaluate(JS_ROOT_COUNT) == 0:
                    continue
                if a.ready_entity and not self.frame.evaluate(JS_HAS_ENTITY, a.ready_entity):
                    continue
            except Exception:
                continue
            break
        else:
            die("로딩 대기 초과 (%ds) — 게임 프레임: %s. Create Hub 용 zip 은 단독 실행이 안 된다 (SKILL.md 대상 종류)" % (a.ready_timeout, self.frame and self.frame.url))
        self.load_seconds = round(time.time() - t0, 1)
        self.size = self.page.evaluate("() => [window.innerWidth, window.innerHeight]")
        print("[lunaperf] loaded in %ss  %s  viewport=%sx%s" % (self.load_seconds, self.gl_info(), self.size[0], self.size[1]), flush=True)
        if a.throttle and a.throttle > 1 and not a.cdp:
            self.cdp.send("Emulation.setCPUThrottlingRate", {"rate": a.throttle})
            print("[lunaperf] cpu throttle x%g" % a.throttle, flush=True)

    def _find_game_frame(self):
        for f in self.page.frames:
            try:
                if f.evaluate(JS_HAS_APP):
                    return f
            except Exception:
                pass
        return None

    # -- 조회 --
    def eval(self, js, arg=None):
        return self.frame.evaluate(js, arg) if arg is not None else self.frame.evaluate(js)

    def gl_info(self):
        try:
            return self.eval(JS_GL_INFO)
        except Exception:
            return "?"

    def has_entity(self, name):
        try:
            return bool(self.eval(JS_HAS_ENTITY, name))
        except Exception:
            return False

    def heap_mb(self):
        m = self.cdp.send("Performance.getMetrics")["metrics"]
        mm = dict((x["name"], x["value"]) for x in m)
        return round(mm.get("JSHeapUsedSize", 0) / 1048576, 1)

    def screenshot(self, name):
        self.page.screenshot(path=os.path.join(self.args.out, name + ".png"))

    # -- 프레임 통계 --
    def rec_start(self):
        self.eval(JS_REC_START)

    def rec_flush(self):
        """직전 flush 이후의 프레임 통계. {n, fps, avg, p50, p95, max, over33} 또는 None."""
        return self.eval(JS_REC_FLUSH)

    # -- 입력 --
    def _px(self, x, y):
        w, h = self.size
        return (x * w if 0 <= x <= 1 else x, y * h if 0 <= y <= 1 else y)

    def tap(self, x, y, hold=0.12):
        x, y = self._px(x, y)
        if self.args.input == "touch":
            self._touch("touchStart", [(x, y)]); time.sleep(hold); self._touch("touchEnd", [])
        else:
            self.page.mouse.move(x, y); self.page.mouse.down(); time.sleep(hold); self.page.mouse.up()

    def drag(self, x0, y0, x1, y1, steps=20, secs=0.6):
        x0, y0 = self._px(x0, y0); x1, y1 = self._px(x1, y1)
        dt = secs / steps
        if self.args.input == "touch":
            self._touch("touchStart", [(x0, y0)]); time.sleep(0.1)
            for k in range(1, steps + 1):
                self._touch("touchMove", [(x0 + (x1 - x0) * k / steps, y0 + (y1 - y0) * k / steps)]); time.sleep(dt)
            time.sleep(0.1); self._touch("touchEnd", [])
        else:
            self.page.mouse.move(x0, y0); self.page.mouse.down(); time.sleep(0.1)
            for k in range(1, steps + 1):
                self.page.mouse.move(x0 + (x1 - x0) * k / steps, y0 + (y1 - y0) * k / steps); time.sleep(dt)
            time.sleep(0.1); self.page.mouse.up()

    def _touch(self, kind, points):
        self.cdp.send("Input.dispatchTouchEvent", {"type": kind, "touchPoints": [{"x": x, "y": y} for x, y in points]})

    # -- CPU 프로파일 --
    def profile_start(self, interval_us=500):
        self.cdp.send("Profiler.enable")
        self.cdp.send("Profiler.setSamplingInterval", {"interval": interval_us})
        self.cdp.send("Profiler.start")

    def profile_stop(self, name):
        prof = self.cdp.send("Profiler.stop")["profile"]
        path = os.path.normpath(os.path.join(self.args.out, name + ".cpuprofile"))
        with open(path, "w") as f:
            json.dump(prof, f)
        return path


# ---------------------------------------------------------------- 시나리오
def run_scenario(s, scenario, on_measure=None):
    """시나리오 steps 를 순서대로 실행한다.

    step 종류 (좌표는 0~1 이면 뷰포트 비율, 1 초과면 px):
      {"measure": "이름", "secs": 5}            구간 측정 → on_measure(이름, stats)
      {"tap": [x, y]}                           탭
      {"drag": [x0, y0, x1, y1], "secs": 0.6}   드래그
      {"wait": 2}                               대기
      {"wait_for": "Entity(Clone)", "timeout": 30, "optional": true}   엔티티가 켜질 때까지
      {"profile": "start"} / {"profile": "stop", "name": "battle"}      CPU 프로파일 구간
      {"shot": "이름"}                          스크린샷
    시나리오 루트의 "warmup"(초, 기본 1.5) 만큼 쉬고 시작한다.
    반환: {구간이름: stats} (stats 에 heapMB 포함).
    """
    results = {}
    s.rec_start()
    time.sleep(scenario.get("warmup", 1.5))     # 로딩 직후 첫 프레임 스파이크를 첫 구간에서 뺀다
    s.rec_flush()
    for i, st in enumerate(scenario.get("steps", [])):
        if "measure" in st:
            s.rec_flush()
            time.sleep(st.get("secs", 5))
            stats = s.rec_flush() or {}
            stats["heapMB"] = s.heap_mb()
            results[st["measure"]] = stats
            s.screenshot(st["measure"])
            print("  %-22s %s" % (st["measure"], _fmt_stats(stats)), flush=True)
            if on_measure:
                on_measure(st["measure"], stats)
        elif "tap" in st:
            s.tap(*st["tap"])
        elif "drag" in st:
            s.drag(*st["drag"], secs=st.get("secs", 0.6))
        elif "wait" in st:
            time.sleep(st["wait"])
        elif "wait_for" in st:
            deadline = time.time() + st.get("timeout", 30)
            while time.time() < deadline and not s.has_entity(st["wait_for"]):
                time.sleep(0.5)
            if not s.has_entity(st["wait_for"]):
                msg = "wait_for 시간 초과: " + st["wait_for"]
                if st.get("optional"):
                    print("  [skip] " + msg, flush=True)
                else:
                    die(msg)
        elif "profile" in st:
            if st["profile"] == "start":
                s.profile_start()
            else:
                print("  cpuprofile → " + s.profile_stop(st.get("name", "profile_%d" % i)), flush=True)
        elif "shot" in st:
            s.screenshot(st["shot"])
        else:
            die("알 수 없는 step: %r" % st)
    return results


def _fmt_stats(st):
    if not st or "fps" not in st:
        return "(no frames)"
    return "fps %5.1f  p50 %5.1f  p95 %5.1f  max %6.1f ms  >33ms %3d  heap %s MB" % (
        st["fps"], st["p50"], st["p95"], st["max"], st["over33"], st.get("heapMB", "?"))


def save_json(args, name, data):
    path = os.path.normpath(os.path.join(args.out, name))
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1, ensure_ascii=False)
    return path


def print_table(headers, rows):
    widths = [max(len(str(h)), *(len(str(r[i])) for r in rows)) if rows else len(str(h)) for i, h in enumerate(headers)]
    line = "  ".join(str(h).ljust(widths[i]) for i, h in enumerate(headers))
    print(line); print("-" * len(line))
    for r in rows:
        print("  ".join(str(c).ljust(widths[i]) for i, c in enumerate(r)))
