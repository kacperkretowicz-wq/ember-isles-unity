#!/usr/bin/env python3
"""GoldenFrame: rejestr wzorców kadru + porównanie zrzutu z zatwierdzonym PNG.

Bez Unity. Pillow + stdlib.
  python3 -m Tools.GoldenFrame list --rejestr Docs/Evidence/wzorce/rejestr.json
  python3 -m Tools.GoldenFrame register --id w1-start --zrodlo shot.png --rejestr ...
  python3 -m Tools.GoldenFrame prompt --id w1-start --rejestr ...
  python3 -m Tools.GoldenFrame approve --id w1-start --idealny ideal.png --rejestr ... --katalog Docs/Evidence/wzorce
  python3 -m Tools.GoldenFrame compare --id w1-start --kandydat shot.png --rejestr ... --out out/
Kod: 0 PASS/OK, 1 FAIL, 2 błąd wejścia.
"""
from __future__ import annotations

import argparse
import json
import shutil
import sys
from datetime import datetime
from pathlib import Path

try:
    from PIL import Image, ImageChops, ImageDraw
except ImportError as exc:  # pragma: no cover
    print("Brak Pillow (PIL). Zainstaluj: pip install Pillow", file=sys.stderr)
    raise SystemExit(2) from exc

DEFAULT_MAX_MEAN = 12.0
DEFAULT_FAIL_FRAC = 0.05
DEFAULT_COLS = 8
DEFAULT_ROWS = 8


def now() -> str:
    return datetime.now().strftime("%Y-%m-%dT%H:%M:%S")


def load_registry(path: Path) -> dict:
    if not path.exists():
        return {"wzorce": []}
    data = json.loads(path.read_text(encoding="utf-8"))
    data.setdefault("wzorce", [])
    return data


def save_registry(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def find_entry(data: dict, id_: str):
    for e in data["wzorce"]:
        if e.get("id") == id_:
            return e
    return None


def load_rgb(path: Path) -> Image.Image:
    with Image.open(path) as im:
        return im.convert("RGB")


def mean_abs_diff(a: Image.Image, b: Image.Image) -> float:
    if a.size != b.size:
        raise ValueError(f"Różny rozmiar: {a.size} vs {b.size}")
    delta = ImageChops.difference(a, b)
    hist = delta.histogram()
    # hist length 768 for RGB
    total = 0
    weight = 0
    for channel in range(3):
        base = channel * 256
        for value in range(256):
            count = hist[base + value]
            total += value * count
            weight += count
    return 0.0 if weight == 0 else total / weight


def cell_means(a: Image.Image, b: Image.Image, cols: int, rows: int) -> list[float]:
    w, h = a.size
    if cols < 1 or rows < 1 or cols > w or rows > h:
        raise ValueError("Niepoprawna siatka")
    pa, pb = a.load(), b.load()
    sums = [0.0] * (cols * rows)
    counts = [0] * (cols * rows)
    for y in range(h):
        row = y * rows // h
        for x in range(w):
            col = x * cols // w
            idx = row * cols + col
            ca, cb = pa[x, y], pb[x, y]
            sums[idx] += (abs(ca[0] - cb[0]) + abs(ca[1] - cb[1]) + abs(ca[2] - cb[2])) / 3.0
            counts[idx] += 1
    return [0.0 if counts[i] == 0 else sums[i] / counts[i] for i in range(len(sums))]


def difference_map(a: Image.Image, b: Image.Image) -> Image.Image:
    delta = ImageChops.difference(a, b)
    # amplify to red heatmap
    out = Image.new("RGB", a.size)
    px = out.load()
    dpx = delta.load()
    for y in range(a.size[1]):
        for x in range(a.size[0]):
            r, g, b_ = dpx[x, y]
            v = min(255, ((r + g + b_) // 3) * 4)
            px[x, y] = (v, 0, 0)
    return out


def compare_images(
    candidate: Path,
    golden: Path,
    *,
    max_mean: float = DEFAULT_MAX_MEAN,
    fail_frac: float = DEFAULT_FAIL_FRAC,
    cols: int = DEFAULT_COLS,
    rows: int = DEFAULT_ROWS,
    wzorzec_id: str = "",
) -> dict:
    a = load_rgb(candidate)
    b = load_rgb(golden)
    if a.size != b.size:
        return {
            "pass": False,
            "wzorzecId": wzorzec_id,
            "candidatePath": str(candidate),
            "goldenPath": str(golden),
            "error": f"Różny rozmiar: kandydat {a.size[0]}×{a.size[1]}, wzorzec {b.size[0]}×{b.size[1]}",
            "findings": [{"id": "rozmiar", "pass": False, "message": "Różny rozmiar"}],
        }
    mean = mean_abs_diff(a, b)
    means = cell_means(a, b, cols, rows)
    fail_cells = sum(1 for m in means if m > max_mean)
    frac = 0.0 if not means else fail_cells / len(means)
    findings = [
        {"id": "rozmiar", "pass": True, "message": f"Rozmiar zgodny: {a.size[0]}×{a.size[1]}"},
        {
            "id": "srednia",
            "pass": mean <= max_mean,
            "value": mean,
            "message": f"Średnia Δ={'OK' if mean <= max_mean else 'FAIL'}: {mean:.3f}",
        },
        {
            "id": "udzial-fail",
            "pass": frac <= fail_frac,
            "value": frac,
            "message": f"Komórki FAIL: {fail_cells}/{len(means)} ({frac:.3f})",
        },
    ]
    for i, m in enumerate(means):
        col, row = i % cols, i // cols
        ok = m <= max_mean
        if not ok:
            findings.append({
                "id": f"komorka-{col}-{row}",
                "pass": False,
                "value": m,
                "x": col * a.size[0] // cols,
                "y": row * a.size[1] // rows,
                "message": f"Komórka ({col},{row}) FAIL Δ={m:.3f}",
            })
    passed = all(f["pass"] for f in findings)
    return {
        "pass": passed,
        "wzorzecId": wzorzec_id,
        "candidatePath": str(candidate),
        "goldenPath": str(golden),
        "width": a.size[0],
        "height": a.size[1],
        "meanDifference": mean,
        "failCells": fail_cells,
        "totalCells": len(means),
        "findings": findings,
        "_images": (a, b),
    }


def format_report(report: dict) -> str:
    lines = [
        "WYNIK: PASS" if report.get("pass") else "WYNIK: FAIL",
        f"Wzorzec: {report.get('wzorzecId', '')}",
        f"Kandydat: {report.get('candidatePath', '')}",
        f"Złoty kadr: {report.get('goldenPath', '')}",
    ]
    if report.get("error"):
        lines.append(report["error"])
    else:
        lines += [
            f"Rozmiar: {report.get('width')}×{report.get('height')}",
            f"Średnia Δ: {report.get('meanDifference', 0):.3f}",
            f"Komórki FAIL: {report.get('failCells')}/{report.get('totalCells')}",
            "",
        ]
    for f in report.get("findings", []):
        if not f.get("pass"):
            xy = ""
            if "x" in f:
                xy = f" x={f['x']} y={f['y']}"
            lines.append(f"- BŁĄD [{f['id']}]{xy}: {f['message']}")
    if report.get("pass"):
        lines.append("Brak błędów względem zatwierdzonego wzorca.")
    return "\n".join(lines)


def cmd_list(args):
    data = load_registry(Path(args.rejestr))
    if not data["wzorce"]:
        print("Brak wzorców w rejestrze.")
        return 0
    for e in data["wzorce"]:
        print(f"{e.get('id')}\t{e.get('status')}\t{e.get('zatwierdzony') or e.get('zrodlo') or ''}")
    return 0


def cmd_register(args):
    path = Path(args.rejestr)
    data = load_registry(path)
    if find_entry(data, args.id):
        print(f"Wzorzec '{args.id}' już jest w rejestrze.", file=sys.stderr)
        return 2
    zrodlo = str(Path(args.zrodlo).resolve())
    if not Path(zrodlo).is_file():
        print(f"Brak pliku źródłowego: {zrodlo}", file=sys.stderr)
        return 2
    data["wzorce"].append({
        "id": args.id,
        "status": "oczekuje",
        "zrodlo": zrodlo,
        "idealny": "",
        "zatwierdzony": "",
        "notatki": args.notatki or "",
        "data": now(),
    })
    save_registry(path, data)
    print(f"Zarejestrowano '{args.id}' (status: oczekuje).")
    return 0


def cmd_prompt(args):
    data = load_registry(Path(args.rejestr))
    e = find_entry(data, args.id)
    if not e:
        print(f"Brak wzorca '{args.id}'.", file=sys.stderr)
        return 2
    text = f"""Zadanie: złoty kadr (GoldenFrame) dla Ember Isles / Mój Ogródek.

Wejście: zrzut z gry pod ścieżką:
  {e.get('zrodlo')}

Zrób wersję IDEALNĄ tego samego kadru (te same obiekty, ta sama kompozycja i rozdzielczość):
- popraw cienie (styk z podstawą, widoczne na trawie, bez wycieków),
- popraw skalę i styki obiektów z podłożem,
- ścieżki wąskie i ciągłe, bez szerokich wstęg,
- bez dodawania nowych budynków ani postaci,
- bez beczek przy straganie,
- styl spójny z kurnikiem/domem (nasze assety),
- nie ruszaj mapy v3 ani kodu.

Wyjście: jeden PNG o identycznym rozmiarze co wejście + krótka lista zmian po polsku.
Po akceptacji Kacpra plik trafi do Docs/Evidence/wzorce/ jako zatwierdzony wzorzec id={args.id}.
"""
    out = Path(args.out) if args.out else None
    if out:
        out.write_text(text, encoding="utf-8")
        print(f"Zapisano prompt: {out}")
    else:
        print(text)
    return 0


def cmd_approve(args):
    path = Path(args.rejestr)
    data = load_registry(path)
    e = find_entry(data, args.id)
    if not e:
        print(f"Brak wzorca '{args.id}'.", file=sys.stderr)
        return 2
    ideal = Path(args.idealny).resolve()
    if not ideal.is_file():
        print(f"Brak pliku idealnego: {ideal}", file=sys.stderr)
        return 2
    katalog = Path(args.katalog)
    katalog.mkdir(parents=True, exist_ok=True)
    dest = katalog / f"{args.id}.png"
    shutil.copy2(ideal, dest)
    # also keep source next to it if useful
    e["idealny"] = str(ideal)
    e["zatwierdzony"] = str(dest.resolve())
    e["status"] = "zatwierdzony"
    e["data"] = now()
    if args.notatki:
        e["notatki"] = args.notatki
    save_registry(path, data)
    print(f"Zatwierdzono '{args.id}' → {dest}")
    return 0


def cmd_compare(args):
    data = load_registry(Path(args.rejestr))
    e = find_entry(data, args.id)
    if not e:
        print(f"Brak wzorca '{args.id}'.", file=sys.stderr)
        return 2
    if e.get("status") != "zatwierdzony" or not e.get("zatwierdzony"):
        print(f"Wzorzec '{args.id}' nie jest zatwierdzony — najpierw approve.", file=sys.stderr)
        return 2
    golden = Path(e["zatwierdzony"])
    candidate = Path(args.kandydat)
    if not candidate.is_file() or not golden.is_file():
        print("Brak pliku kandydata lub wzorca.", file=sys.stderr)
        return 2
    report = compare_images(
        candidate, golden,
        max_mean=args.max_mean,
        fail_frac=args.fail_frac,
        cols=args.cols,
        rows=args.rows,
        wzorzec_id=args.id,
    )
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    images = report.pop("_images", None)
    json_path = out / f"{args.id}.goldenframe.json"
    md_path = out / f"{args.id}.goldenframe.md"
    png_path = out / f"{args.id}.goldenframe.png"
    json_path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    md_path.write_text(format_report(report) + "\n", encoding="utf-8")
    if images:
        difference_map(images[0], images[1]).save(png_path)
    print(format_report(report))
    print(f"Zapisano: {json_path}, {md_path}, {png_path}")
    return 0 if report.get("pass") else 1


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(description="GoldenFrame — wzorce kadrów")
    p.add_argument("--rejestr", default="Docs/Evidence/wzorce/rejestr.json")
    sub = p.add_subparsers(dest="cmd", required=True)

    s = sub.add_parser("list", help="Lista wzorców")
    s.set_defaults(func=cmd_list)

    s = sub.add_parser("register", help="Dodaj oczekujący wzorzec ze zrzutu")
    s.add_argument("--id", required=True)
    s.add_argument("--zrodlo", required=True)
    s.add_argument("--notatki", default="")
    s.set_defaults(func=cmd_register)

    s = sub.add_parser("prompt", help="Prompt dla Codexa do dorysowania idealnego kadru")
    s.add_argument("--id", required=True)
    s.add_argument("--out", default="")
    s.set_defaults(func=cmd_prompt)

    s = sub.add_parser("approve", help="Zatwierdź idealny PNG (po OK Kacpra)")
    s.add_argument("--id", required=True)
    s.add_argument("--idealny", required=True)
    s.add_argument("--katalog", default="Docs/Evidence/wzorce")
    s.add_argument("--notatki", default="")
    s.set_defaults(func=cmd_approve)

    s = sub.add_parser("compare", help="Porównaj zrzut z zatwierdzonym wzorcem")
    s.add_argument("--id", required=True)
    s.add_argument("--kandydat", required=True)
    s.add_argument("--out", required=True)
    s.add_argument("--max-mean", type=float, default=DEFAULT_MAX_MEAN)
    s.add_argument("--fail-frac", type=float, default=DEFAULT_FAIL_FRAC)
    s.add_argument("--cols", type=int, default=DEFAULT_COLS)
    s.add_argument("--rows", type=int, default=DEFAULT_ROWS)
    s.set_defaults(func=cmd_compare)

    return p


def main(argv=None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    # re-bind rejestr onto args for subcommands that need Path from parent
    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
