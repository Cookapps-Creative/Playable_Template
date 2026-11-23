"""CPU 프로파일 분석 — perf_run 의 {"profile": ...} 구간이 남긴 .cpuprofile 을 읽는다.

  python prof_report.py <out>/battle.cpuprofile            # 함수별 self/total 상위
  python prof_report.py <out>/battle.cpuprofile --spikes 80   # 80ms 이상 걸린 프레임의 호출 스택 분해

DevTools Performance 패널에 드래그해도 같은 파일이 열린다. 여기서는 "어느 함수가 프레임을 먹는가" 와
"끊긴 프레임에서 무엇을 했는가" 두 질문에만 답한다.
"""
import argparse
import collections
import json
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

SKIP = ("(root)", "(program)", "(idle)", "(garbage collector)")


class Profile(object):
    def __init__(self, path):
        with open(path, encoding="utf-8") as f:
            p = json.load(f)
        self.nodes = dict((n["id"], n) for n in p["nodes"])
        self.parent = {}
        for n in p["nodes"]:
            for c in n.get("children", []):
                self.parent[c] = n["id"]
        self.samples = p["samples"]
        self.deltas = p["timeDeltas"]
        self.total_us = sum(self.deltas)

    def name(self, nid):
        cf = self.nodes[nid]["callFrame"]
        return cf["functionName"] or "(anon %s:%s)" % (cf.get("url", "").rsplit("/", 1)[-1][:24], cf.get("lineNumber", 0))

    def stack(self, nid):
        out = []
        while nid is not None:
            out.append(self.name(nid))
            nid = self.parent.get(nid)
        return out


def report_top(p, n):
    self_t, tot = collections.Counter(), collections.Counter()
    for sid, d in zip(p.samples, p.deltas):
        st = p.stack(sid)
        self_t[st[0]] += d
        for f in set(st):
            tot[f] += d
    T = float(p.total_us) or 1
    print("총 %.0f ms   idle %.1f%%   program %.1f%%   gc %.1f%%\n" % (
        T / 1000, self_t["(idle)"] / T * 100, self_t["(program)"] / T * 100, self_t["(garbage collector)"] / T * 100))
    print("-- self (함수 자체 시간)")
    for f, t in [kv for kv in self_t.most_common(n + 4) if kv[0] not in SKIP][:n]:
        print("  %5.1f%%  %s" % (t / T * 100, f))
    print("\n-- total (하위 호출 포함)")
    for f, t in [kv for kv in tot.most_common(n * 2 + 4) if kv[0] not in SKIP][:n * 2]:
        print("  %5.1f%%  %s" % (t / T * 100, f))


def report_spikes(p, min_ms, n):
    """연속된 `_tick`(Luna 프레임 루프) 샘플 묶음을 한 프레임으로 보고, 오래 걸린 프레임을 분해한다."""
    runs, cur, t = [], None, 0
    for sid, d in zip(p.samples, p.deltas):
        t += d
        st = p.stack(sid)
        if "_tick" in st:
            if cur is None:
                cur = [t, t, []]
            cur[1] = t
            cur[2].append((st, d))
        elif cur is not None and p.name(sid) != "(garbage collector)":
            runs.append(cur)
            cur = None
    if cur:
        runs.append(cur)
    big = sorted([r for r in runs if (r[1] - r[0]) / 1000 >= min_ms], key=lambda r: -(r[1] - r[0]))
    print("프레임 %d개 중 %dms 이상 %d개\n" % (len(runs), min_ms, len(big)))
    for r in big[:n]:
        dur = (r[1] - r[0]) / 1000
        tot, self_t = collections.Counter(), collections.Counter()
        for st, d in r[2]:
            self_t[st[0]] += d
            for f in set(st):
                tot[f] += d
        print("=== %.0f ms 프레임 @ %.2fs" % (dur, r[0] / 1e6))
        print("  total: " + ", ".join("%s %.0f" % (f, v / 1000) for f, v in tot.most_common(30) if f not in SKIP + ("_tick",))[:400])
        print("  self : " + ", ".join("%s %.0f" % (f, v / 1000) for f, v in self_t.most_common(10)))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cpuprofile")
    ap.add_argument("--top", type=int, default=15)
    ap.add_argument("--spikes", type=float, metavar="MS", help="이 시간(ms) 이상 걸린 프레임을 분해")
    ap.add_argument("--count", type=int, default=5, help="분해할 스파이크 프레임 수")
    args = ap.parse_args()
    p = Profile(args.cpuprofile)
    if args.spikes:
        report_spikes(p, args.spikes, args.count)
    else:
        report_top(p, args.top)


if __name__ == "__main__":
    main()
