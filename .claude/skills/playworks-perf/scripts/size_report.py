"""빌드 용량 리포트 — 무엇이 번들을 차지하는지 종류별·상위 에셋별로 본다.

  python size_report.py LunaTemp/stage3/stats.json       # Build & Estimate 가 남긴 통계 (base64 기준, 가장 정확)
  python size_report.py build.zip                         # Publish zip — 항목별 압축 전 크기
  python size_report.py path/to/index.html                # 단일 HTML — 인라인 base64 에셋을 MIME 별로 집계

용량 한도는 네트워크별로 2~5MB (playworks-build 의 업로드 전 체크리스트). 기본 상한은 --limit-mb 5.
"""
import argparse
import collections
import json
import os
import re
import sys
import zipfile

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

EXT_KIND = {".png": "texture", ".jpg": "texture", ".jpeg": "texture", ".webp": "texture", ".mp3": "audio", ".ogg": "audio",
            ".wav": "audio", ".js": "code", ".html": "html", ".json": "data", ".ttf": "font", ".otf": "font", ".bin": "mesh"}


def mb(n):
    return "%.2f" % (n / 1048576.0)


def report(rows, top, limit_mb):
    """rows: (kind, name, bytes)."""
    total = sum(r[2] for r in rows)
    by_kind = collections.Counter()
    for k, _n, b in rows:
        by_kind[k] += b
    print("총 %s MB (%d 항목)   한도 %g MB → %s\n" % (mb(total), len(rows), limit_mb, "OK" if total <= limit_mb * 1048576 else "초과"))
    print("종류별:")
    for k, b in by_kind.most_common():
        print("  %-8s %7s MB  %4.1f%%" % (k, mb(b), b * 100.0 / total if total else 0))
    print("\n상위 %d:" % top)
    for k, n, b in sorted(rows, key=lambda r: -r[2])[:top]:
        print("  %7s MB  %-8s %s" % (mb(b), k, n))
    return total


def from_stats(path):
    with open(path, encoding="utf-8") as f:
        d = json.load(f)
    rows = []
    for grp in d.get("types", []):
        kind = (grp.get("title") or grp.get("type") or "?").lower()
        for a in grp.get("assets", []):
            rows.append((kind, a.get("title") or os.path.basename(a.get("path", "?")), int(a.get("size", 0))))
    return rows


def from_zip(path):
    rows = []
    with zipfile.ZipFile(path) as z:
        for i in z.infolist():
            if i.is_dir():
                continue
            ext = os.path.splitext(i.filename)[1].lower()
            rows.append((EXT_KIND.get(ext, ext or "?"), i.filename, i.file_size))
    return rows


def from_html(path):
    with open(path, "rb") as f:
        html = f.read()
    rows = []
    for m in re.finditer(rb"data:([a-z]+/[a-z0-9.+-]+);base64,([A-Za-z0-9+/=]+)", html):
        mime = m.group(1).decode()
        rows.append((mime.split("/")[0], mime + " #%d" % (len(rows) + 1), len(m.group(2))))
    inline = sum(r[2] for r in rows)
    rows.append(("html", os.path.basename(path) + " (에셋 제외)", len(html) - inline))
    return rows


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("path", help="stats.json | build.zip | index.html")
    ap.add_argument("--top", type=int, default=20)
    ap.add_argument("--limit-mb", type=float, default=5)
    args = ap.parse_args()
    p = args.path.lower()
    rows = from_stats(args.path) if p.endswith(".json") else from_zip(args.path) if p.endswith(".zip") else from_html(args.path)
    total = report(rows, args.top, args.limit_mb)
    sys.exit(1 if total > args.limit_mb * 1048576 else 0)


if __name__ == "__main__":
    main()
