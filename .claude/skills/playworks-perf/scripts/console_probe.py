"""브라우저 콘솔 점검 — 시나리오를 돌리는 동안의 에러·경고·셰이더 실패·페이지 예외를 중복 제거해 보여 준다.

  python console_probe.py <target> --scenario scenarios/template.json

핑크(마젠타) 머티리얼, 누락 셰이더, Luna 런타임 경고, 예외는 화면만 봐서는 놓치기 쉽다. 결과: <out>/console.json
"""
import argparse
import collections
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lunaperf as lp  # noqa: E402

FLAG = re.compile(r"error|warn|fail|shader|exception|not supported|deprecated|WebGL|GL_INVALID|out of memory", re.I)
NOISE = re.compile(r"Segment|analytics\.js|favicon|DevTools|Download the React", re.I)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lp.add_common_args(ap)
    ap.add_argument("--all", action="store_true", help="플래그되지 않은 로그도 출력")
    args = ap.parse_args()
    scenario = lp.load_scenario(args.scenario)

    with lp.Session(args) as s:
        print("[console_probe] 시나리오 실행 중 콘솔 수집", flush=True)
        lp.run_scenario(s, scenario)
        logs = list(s.console)
        failed = list(s.failed) + [(code, "(local server) " + path) for code, path in lp.SERVER_ERRORS]

    counts = collections.OrderedDict()
    for kind, text in logs:
        key = (kind, text[:200])
        counts[key] = counts.get(key, 0) + 1

    flagged, other = [], []
    for (kind, text), n in counts.items():
        if NOISE.search(text):
            continue
        row = (n, kind, text)
        (flagged if (kind in ("error", "pageerror", "warning") or FLAG.search(text)) else other).append(row)

    print("\n로그 %d건 · 고유 %d건 · 플래그 %d건 · 실패 요청 %d건\n" % (len(logs), len(counts), len(flagged), len(failed)))
    for status, url in sorted(set(failed)):
        print("  [request %s] %s" % (status, url[-120:]))
    for n, kind, text in sorted(flagged, key=lambda r: (r[1] != "pageerror", r[1] != "error", -r[0])):
        print("  x%-3d [%s] %s" % (n, kind, text.replace("\n", " ")[:300]))
    if args.all and other:
        print("\n기타:")
        for n, kind, text in other:
            print("  x%-3d [%s] %s" % (n, kind, text.replace("\n", " ")[:200]))

    path = lp.save_json(args, "console.json", {"flagged": flagged, "other": other, "failedRequests": failed})
    print("\n→ %s" % path)
    sys.exit(1 if any(k in ("error", "pageerror") for _n, k, _t in flagged) else 0)


if __name__ == "__main__":
    main()
