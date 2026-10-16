#!/usr/bin/env python3
"""ReloadPixelParity offline: porównanie PNG piksel w piksel bez Unity.

Ta sama reguła co Assets/Editor/Quality/ReloadPixelParity/PixelParity.cs:
  piksel „różny”, gdy max |Δ| po kanałach R,G,B,A > --count-threshold (domyślnie 0);
  max_channel_delta = największe |Δ| na całym obrazie;
  within_tolerance = changed_pixels <= --max-pixels i max_channel_delta <= --max-delta (domyślnie 0/0);
  bbox = [x0, y0, x1, y1) w pikselach PNG (lewy górny róg), jak PIL getbbox().
Regiony 8-spójne liczy wspólny moduł Tools/EvidenceCompare/imaging.regions (bez duplikacji).

Przykłady:
  python3 Tools/ReloadParity/compare_png.py A.png B.png --name reload --max-pixels 16 --max-delta 2
  python3 Tools/ReloadParity/compare_png.py --base telefon.png \\
      --pair saved=telefon-saved.png --pair reload=telefon-reload.png --pair prefab=telefon-prefab.png \\
      --expect reload-pixels.json --out-json wynik.json --diff-dir roznice/
Kody wyjścia: 0 = wszystkie pary w tolerancji (i zgodne z --expect), 1 = poza tolerancją / niezgodne, 2 = błąd.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

try:
    from PIL import Image, ImageChops
except ImportError:  # pragma: no cover
    print("Potrzebny Pillow: pip install Pillow", file=sys.stderr)
    sys.exit(2)

_TOOLS = Path(__file__).resolve().parents[1]
if str(_TOOLS / "EvidenceCompare") not in sys.path:
    sys.path.insert(0, str(_TOOLS / "EvidenceCompare"))
from imaging import regions  # noqa: E402  (wspólny moduł EvidenceCompare)

ANTI_ALIASING = {"max_pixels": 16, "max_delta": 2}


def pixels_pl(n: int) -> str:
    if n == 1:
        return "1 piksel"
    if 2 <= n % 10 <= 4 and not 12 <= n % 100 <= 14:
        return f"{n} piksele"
    return f"{n} pikseli"


def _different_pl(n: int) -> str:
    if n == 1:
        return "różny"
    return "różne" if 2 <= n % 10 <= 4 and not 12 <= n % 100 <= 14 else "różnych"


def tolerance_text(max_pixels: int, max_delta: int, count_threshold: int = 0) -> str:
    extra = f", liczone od Δ>{count_threshold}" if count_threshold > 0 else ""
    return f"≤{max_pixels} px, Δ≤{max_delta}{extra}"


def summary_pl(r: dict) -> str:
    head = f"{r['name']}: " if r.get("name") else ""
    if r["equal"]:
        return head + "identyczne (0 pikseli różnych)"
    verdict = "w tolerancji" if r["within_tolerance"] else "POZA tolerancją"
    tol = r["tolerance"]
    if r["changed_pixels"] == 0:
        return head + f"0 pikseli ponad próg, maks. Δ{r['max_channel_delta']} – {verdict} ({tol})"
    box = r.get("bbox")
    where = f", obszar x {box[0]}–{box[2] - 1}, y {box[1]}–{box[3] - 1}" if box else ""
    return (head + f"{pixels_pl(r['changed_pixels'])} {_different_pl(r['changed_pixels'])}, "
            f"Δ{r['max_channel_delta']}{where} – {verdict} ({tol})")


def load_rgba(path: Path) -> Image.Image:
    with Image.open(path) as im:
        return im.convert("RGBA")


def channel_max_delta(a: Image.Image, b: Image.Image) -> Image.Image:
    """Obraz L: max |Δ| po kanałach R,G,B,A."""
    if a.size != b.size:
        raise ValueError(f"Wymiary się różnią: {a.size[0]}×{a.size[1]} vs {b.size[0]}×{b.size[1]}")
    r, g, bl, al = ImageChops.difference(a.convert("RGBA"), b.convert("RGBA")).split()
    return ImageChops.lighter(ImageChops.lighter(r, g), ImageChops.lighter(bl, al))


def compare_images(a: Image.Image, b: Image.Image, *, name: str = "", max_pixels: int = 0, max_delta: int = 0,
                   count_threshold: int = 0, region_min_area: int = 1, max_regions: int = 20) -> dict:
    delta = channel_max_delta(a, b)
    peak = delta.getextrema()[1]
    mask = delta.point(lambda v: 255 if v > count_threshold else 0)
    changed = mask.histogram()[255]
    box = mask.getbbox()
    w, h = a.size
    result = {
        "name": name,
        "equal": peak == 0,
        "changed_pixels": changed,
        "max_channel_delta": peak,
        "within_tolerance": changed <= max_pixels and peak <= max_delta,
        "bbox": list(box) if box else None,
        "width": w,
        "height": h,
        "compared_pixels": w * h,
        "changed_percent": round(100.0 * changed / (w * h), 6),
        "tolerance": tolerance_text(max_pixels, max_delta, count_threshold),
        "regions": regions(mask, region_min_area)[:max_regions] if changed else [],
    }
    result["summary_pl"] = summary_pl(result)
    return result


def compare_png(path_a: Path, path_b: Path, **kw) -> dict:
    result = compare_images(load_rgba(Path(path_a)), load_rgba(Path(path_b)), **kw)
    result["a"] = str(path_a)
    result["b"] = str(path_b)
    return result


def diff_map(a: Image.Image, b: Image.Image, count_threshold: int = 0) -> Image.Image:
    """Szary przyciemniony A + różne piksele na czerwono (≥96, ∝ Δ), jak PixelParity.DiffMap."""
    delta = channel_max_delta(a, b)
    mask = delta.point(lambda v: 255 if v > count_threshold else 0)
    base = a.convert("L").point(lambda v: v // 4).convert("RGB")
    red = Image.merge("RGB", (delta.point(lambda v: min(255, 96 + v * 4)),
                              Image.new("L", a.size, 0), Image.new("L", a.size, 0)))
    return Image.composite(red, base, mask)


def check_expected(results: dict, expected: dict) -> list[str]:
    """Porównuje wyniki z wcześniejszym JSON (np. reload-pixels.json z W2): pola equal/changed/delta/tolerancja."""
    problems = []
    for name, exp in expected.items():
        if not isinstance(exp, dict):
            continue
        got = results.get(name)
        if got is None:
            problems.append(f"{name}: brak pary w porównaniu (oczekiwano wg pliku)")
            continue
        for key in ("equal", "changed_pixels", "max_channel_delta", "within_tolerance"):
            if key in exp and exp[key] != got.get(key):
                problems.append(f"{name}.{key}: oczekiwano {exp[key]}, jest {got.get(key)}")
    return problems


def parse_pair(text: str) -> tuple[str, Path]:
    if "=" not in text:
        raise argparse.ArgumentTypeError("--pair wymaga NAZWA=ŚCIEŻKA.png")
    name, path = text.split("=", 1)
    return name.strip(), Path(path)


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(description="Porównanie PNG piksel w piksel (ReloadPixelParity offline).")
    p.add_argument("images", nargs="*", type=Path, help="A.png B.png (tryb pojedynczej pary)")
    p.add_argument("--base", type=Path, help="obraz wzorcowy dla --pair")
    p.add_argument("--pair", action="append", type=parse_pair, default=[], metavar="NAZWA=PNG")
    p.add_argument("--name", default="", help="nazwa pary w trybie A B")
    p.add_argument("--max-pixels", type=int, default=0)
    p.add_argument("--max-delta", type=int, default=0)
    p.add_argument("--count-threshold", type=int, default=0)
    p.add_argument("--aa", action="store_true", help=f"tolerancja antyaliasingu {ANTI_ALIASING} (zamiast 0/0)")
    p.add_argument("--expect", type=Path, help="JSON z oczekiwanymi wynikami (np. reload-pixels.json)")
    p.add_argument("--out-json", type=Path)
    p.add_argument("--diff-dir", type=Path, help="zapisz mapy różnic roznice-<nazwa>.png dla par nierównych")
    return p


def main(argv=None) -> int:
    args = build_parser().parse_args(argv)
    if args.aa:
        args.max_pixels, args.max_delta = ANTI_ALIASING["max_pixels"], ANTI_ALIASING["max_delta"]
    if min(args.max_pixels, args.max_delta, args.count_threshold) < 0:
        print("Progi nie mogą być ujemne", file=sys.stderr)
        return 2
    pairs: list[tuple[str, Path, Path]] = []
    if args.base:
        pairs = [(name, args.base, path) for name, path in args.pair]
    elif len(args.images) == 2:
        pairs = [(args.name or "para", args.images[0], args.images[1])]
    if not pairs:
        print("Podaj A.png B.png albo --base X.png --pair nazwa=Y.png ...", file=sys.stderr)
        return 2
    kw = dict(max_pixels=args.max_pixels, max_delta=args.max_delta, count_threshold=args.count_threshold)
    results = {}
    try:
        for name, a, b in pairs:
            results[name] = compare_png(a, b, name=name, **kw)
            if args.diff_dir and not results[name]["equal"]:
                args.diff_dir.mkdir(parents=True, exist_ok=True)
                out = args.diff_dir / f"roznice-{name}.png"
                diff_map(load_rgba(a), load_rgba(b), args.count_threshold).save(out)
                results[name]["diff_png"] = str(out)
    except (OSError, ValueError) as exc:
        print(f"Błąd: {exc}", file=sys.stderr)
        return 2
    problems = check_expected(results, json.loads(args.expect.read_text())) if args.expect else []
    passed = all(r["within_tolerance"] for r in results.values()) and not problems
    report = {"schema": 1, "tool": "ReloadParity/compare_png.py", "pass": passed, "pairs": results,
              "expected": str(args.expect) if args.expect else None, "expected_mismatches": problems,
              "summary_pl": "; ".join(r["summary_pl"] for r in results.values())}
    if args.out_json:
        args.out_json.parent.mkdir(parents=True, exist_ok=True)
        args.out_json.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
    for r in results.values():
        print(r["summary_pl"])
    if args.expect:
        print("zgodne z " + args.expect.name if not problems else "NIEZGODNE z " + args.expect.name + ": " + "; ".join(problems))
    print("PASS" if passed else "FAIL")
    return 0 if passed else 1


if __name__ == "__main__":
    sys.exit(main())
