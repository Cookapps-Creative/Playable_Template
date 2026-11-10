"""드로우 콜 측정 — 시나리오의 각 measure 구간에서 한 프레임의 드로우를 전부 잡는다.

  python draw_probe.py <target> --scenario scenarios/template.json

Luna 는 UI 를 배칭하지 않으므로 드로우 수 ≈ 켜진 Graphic 수다. 구간별로 총 드로우, 머티리얼/텍스처별 묶음,
드로우를 내는 노드 경로를 보여 준다. 결과: <out>/draws.json (구간별 전체 목록), 요약 표.
"""
import argparse
import collections
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lunaperf as lp  # noqa: E402

# 한 프레임(rAF 경계 사이)의 draw 를 잡는다. renderer.renderMeshInstance 로 어떤 메쉬 인스턴스인지 알아낸다.
JS_CAPTURE_FRAME = r"""() => new Promise((resolve) => {
  const app = pc.Application.getApplication(), r = app.renderer, d = app.graphicsDevice;
  const path = (n) => { const s = []; let x = n; for (let k = 0; k < 5 && x; k++) { s.unshift(x.name); x = x.parent; } return s.join('/'); };
  // UI 는 인스턴스 파라미터 _MainTex 가 스프라이트 텍스처다 (머티리얼의 _MainTex 는 'white' 기본값). 그 외는 머티리얼 쪽.
  const texOf = (i) => { const pick = (ps) => { const v = ps && ps._MainTex && ps._MainTex.data; return v && v.width ? (v.name || '?') : null; };
    const t = pick(i.parameters); if (t && t !== 'white') return t; return pick(i.material && i.material.parameters) || t || ''; };
  let last = null, rec = false; const out = [];
  const oR = r.renderMeshInstance, oD = d.draw;
  r.renderMeshInstance = function (e, t, s, i, a) { last = i; return oR.call(this, e, t, s, i, a); };
  d.draw = function (p) {
    if (rec) { const i = last; out.push({ node: i ? path(i.node) : '?', mat: i && i.material ? (i.material.name || '?') : '?', tex: i ? texOf(i) : '',
      verts: i && i.mesh && i.mesh.vertexBuffer ? i.mesh.vertexBuffer.numVertices : 0 }); }
    return oD.apply(this, arguments);
  };
  requestAnimationFrame(() => { rec = true; out.length = 0; requestAnimationFrame(() => { rec = false; r.renderMeshInstance = oR; d.draw = oD; resolve(out); }); });
})"""


def summarize(draws, top=12):
    by_mat = collections.Counter(d["mat"] for d in draws)
    by_tex = collections.Counter(d["tex"] or "(none)" for d in draws)
    by_root = collections.Counter(d["node"].split("/")[0] for d in draws)
    verts = sum(d["verts"] for d in draws)
    return {"total": len(draws), "verts": verts, "materials": len(by_mat), "textures": len(by_tex),
            "byMaterial": by_mat.most_common(top), "byTexture": by_tex.most_common(top), "byRoot": by_root.most_common(top)}


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lp.add_common_args(ap)
    ap.add_argument("--draws-max", type=int, default=120, help="구간별 드로우 상한 (기본 120)")
    ap.add_argument("--list", action="store_true", help="구간별 전체 드로우 목록도 출력")
    args = ap.parse_args()
    scenario = lp.load_scenario(args.scenario)
    captured = collections.OrderedDict()

    with lp.Session(args) as s:
        def on_measure(name, _stats):
            captured[name] = s.eval(JS_CAPTURE_FRAME)
        print("[draw_probe] 구간별 드로우 캡처", flush=True)
        lp.run_scenario(s, scenario, on_measure=on_measure)

    rows, fails = [], 0
    for name, draws in captured.items():
        sm = summarize(draws)
        bad = sm["total"] > args.draws_max
        fails += bad
        rows.append((name, sm["total"], sm["verts"], sm["materials"], sm["textures"], "FAIL" if bad else "ok"))
    print("\nlimits: draws<=%d\n" % args.draws_max)
    lp.print_table(("phase", "draws", "verts", "materials", "textures", "verdict"), rows)

    for name, draws in captured.items():
        sm = summarize(draws)
        print("\n## %s — %d draws" % (name, sm["total"]))
        print("  by root   : " + ", ".join("%s %d" % kv for kv in sm["byRoot"]))
        print("  by texture: " + ", ".join("%s %d" % kv for kv in sm["byTexture"]))
        print("  by material: " + ", ".join("%s %d" % kv for kv in sm["byMaterial"]))
        if args.list:
            for d in draws:
                print("    %-60s %-28s %s" % (d["node"][-60:], d["mat"][:28], d["tex"]))

    path = lp.save_json(args, "draws.json", dict((k, {"summary": summarize(v, 50), "draws": v}) for k, v in captured.items()))
    print("\n%d/%d 구간 기준 초과 → %s" % (fails, len(rows), path))
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
