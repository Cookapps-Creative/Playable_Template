"""GPU 텍스처 점검 — 시나리오를 끝까지 돌린 뒤 로드된 텍스처 전부를 나열한다.

  python tex_probe.py <target> --scenario scenarios/template.json

보여 주는 것: 이름 · 크기 · 포맷 · 밉맵 · GPU 업로드 여부 · 추정 VRAM. 끝까지 한 번도 업로드되지 않은 텍스처는
"이번 플레이에서 안 쓰인" 후보다 (분기·대시보드 설정에 따라 쓰일 수 있으니 바로 지우지 말고 확인한다).
결과: <out>/textures.json
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lunaperf as lp  # noqa: E402

JS_TEXTURES = r"""() => {
  const d = pc.Application.getApplication().graphicsDevice;
  return (d.textures || []).map(t => ({ name: t.name || '?', w: t.width, h: t.height, format: t.format, mip: !!t.mipmaps,
    cube: !!t.cubemap, rt: !!(t._isRenderTarget || t.isRenderTarget),
    uploaded: !!(t.impl ? t.impl._glTexture : t._glTexture) })); }"""


def est_mb(t):
    px = t["w"] * t["h"] * (6 if t["cube"] else 1)
    bytes_ = px * 4 * (4 / 3 if t["mip"] else 1)
    return bytes_ / 1048576


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    lp.add_common_args(ap)
    ap.add_argument("--vram-max", type=float, default=96, help="업로드 텍스처 추정 VRAM 상한 MB (기본 96)")
    ap.add_argument("--top", type=int, default=25)
    args = ap.parse_args()
    scenario = lp.load_scenario(args.scenario)

    with lp.Session(args) as s:
        print("[tex_probe] 시나리오 실행 후 텍스처 수집", flush=True)
        lp.run_scenario(s, scenario)
        texs = s.eval(JS_TEXTURES)

    for t in texs:
        t["mb"] = round(est_mb(t), 2)
    up = [t for t in texs if t["uploaded"]]
    not_up = [t for t in texs if not t["uploaded"] and not t["rt"]]
    total = sum(t["mb"] for t in up)

    print("\n텍스처 %d개 · 업로드 %d개 · 추정 VRAM %.1f MB (상한 %g)\n" % (len(texs), len(up), total, args.vram_max))
    rows = [(t["name"][:48], "%dx%d" % (t["w"], t["h"]), "mip" if t["mip"] else "", "RT" if t["rt"] else "", t["mb"])
            for t in sorted(up, key=lambda x: -x["mb"])[:args.top]]
    lp.print_table(("name", "size", "mip", "rt", "MB"), rows)
    if not_up:
        print("\n한 번도 업로드되지 않음 (%d개, 이번 플레이 기준 미사용 후보):" % len(not_up))
        for t in sorted(not_up, key=lambda x: -x["mb"])[:args.top]:
            print("  %-48s %dx%d  %.2f MB" % (t["name"][:48], t["w"], t["h"], t["mb"]))
    big = [t for t in texs if max(t["w"], t["h"]) > 1024]
    if big:
        print("\n1024 초과 텍스처 (저가기 GPU 메모리·대역폭 부담): " + ", ".join("%s %dx%d" % (t["name"], t["w"], t["h"]) for t in big))

    path = lp.save_json(args, "textures.json", {"vramMB": round(total, 1), "textures": texs})
    print("\n→ %s" % path)
    sys.exit(1 if total > args.vram_max else 0)


if __name__ == "__main__":
    main()
