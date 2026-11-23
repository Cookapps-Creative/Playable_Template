"""구간별 프레임 시간 측정 — fps · p50 · p95 · 최대 프레임 · 33ms 초과 수 · JS 힙.

  python perf_run.py <target> --scenario scenarios/template.json --throttle 4
  python perf_run.py <target> --cdp http://127.0.0.1:9222        # 실기기

결과: <out>/perf.json, 구간별 스크린샷, 기준치 판정 표. 기준치는 --fps-min / --p95-max / --frame-max 로 바꾼다.
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lunaperf as lp  # noqa: E402


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lp.add_common_args(ap)
    ap.add_argument("--fps-min", type=float, default=45, help="평균 fps 하한 (기본 45)")
    ap.add_argument("--p95-max", type=float, default=40, help="p95 프레임 시간 상한 ms (기본 40)")
    ap.add_argument("--frame-max", type=float, default=60, help="최대 프레임 시간 상한 ms (기본 60)")
    ap.add_argument("--heap-max", type=float, default=200, help="JS 힙 상한 MB (기본 200)")
    args = ap.parse_args()
    scenario = lp.load_scenario(args.scenario)

    with lp.Session(args) as s:
        print("[perf_run] 구간 측정 시작", flush=True)
        results = lp.run_scenario(s, scenario)
        info = {"target": args.target, "gl": s.gl_info(), "loadSeconds": s.load_seconds,
                "throttle": None if args.cdp else args.throttle, "viewport": s.size}

    rows, fails = [], 0
    for name, st in results.items():
        if "fps" not in st:
            rows.append((name, "-", "-", "-", "-", "-", "no frames"))
            continue
        bad = []
        if st["fps"] < args.fps_min: bad.append("fps")
        if st["p95"] > args.p95_max: bad.append("p95")
        if st["max"] > args.frame_max: bad.append("max")
        if st.get("heapMB", 0) > args.heap_max: bad.append("heap")
        fails += bool(bad)
        rows.append((name, st["fps"], st["p50"], st["p95"], st["max"], st["heapMB"], "FAIL " + ",".join(bad) if bad else "ok"))

    print()
    print("target  : %s" % info["target"])
    print("gl      : %s" % info["gl"])
    print("load    : %ss   throttle: %s   viewport: %sx%s" % (info["loadSeconds"], info["throttle"] or "device", info["viewport"][0], info["viewport"][1]))
    print("limits  : fps>=%g  p95<=%gms  max<=%gms  heap<=%gMB" % (args.fps_min, args.p95_max, args.frame_max, args.heap_max))
    print()
    lp.print_table(("phase", "fps", "p50", "p95", "max", "heapMB", "verdict"), rows)
    path = lp.save_json(args, "perf.json", {"info": info, "phases": results})
    print("\n%d/%d 구간 기준 미달 → %s" % (fails, len(rows), path))
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
