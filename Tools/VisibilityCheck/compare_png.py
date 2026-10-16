#!/usr/bin/env python3
"""Porównanie pełny vs izolowany PNG bez Unity (ta sama logika co VisibilityAnalyzer)."""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

try:
    from PIL import Image
except ImportError:
    print("Potrzebny Pillow: pip install Pillow", file=sys.stderr)
    sys.exit(2)


def compare(
    full_path: Path,
    isolated_path: Path,
    *,
    alpha_thr: int = 250,
    delta_thr: int = 6,
    min_visible: float = 0.95,
    min_opaque: int = 100,
    max_samples: int = 12,
) -> dict:
    full = Image.open(full_path).convert("RGBA")
    iso = Image.open(isolated_path).convert("RGBA")
    if full.size != iso.size:
        raise SystemExit(f"Wymiary się różnią: {full.size} vs {iso.size}")
    w, h = full.size
    fp = list(full.getdata())
    ip = list(iso.getdata())
    opaque = obscured = 0
    samples = []
    for y in range(h):
        for x in range(w):
            i = y * w + x
            r, g, b, a = ip[i]
            if a < alpha_thr:
                continue
            opaque += 1
            fr, fg, fb, _ = fp[i]
            delta = abs(fr - r) + abs(fg - g) + abs(fb - b)
            if delta > delta_thr:
                obscured += 1
                if len(samples) < max_samples:
                    samples.append({"x": x, "y": y, "note": f"Δ={delta}"})
    visible = max(0, opaque - obscured)
    frac = 0.0 if opaque == 0 else visible / opaque
    issues = []
    if opaque < min_opaque:
        issues.append(
            {
                "severity": "FAIL",
                "code": "za-malo-rdzenia",
                "description": f"Rdzeń ma tylko {opaque} px (wymagane ≥ {min_opaque}).",
            }
        )
    if opaque >= min_opaque and frac < min_visible:
        issues.append(
            {
                "severity": "FAIL",
                "code": "zasloniety",
                "description": f"Widoczne {frac:.1%} ({visible}/{opaque}), wymagane ≥ {min_visible:.0%}.",
            }
        )
    verdict = "FAIL" if issues else "PASS"
    return {
        "schema": 1,
        "width": w,
        "height": h,
        "opaquePixels": opaque,
        "obscuredPixels": obscured,
        "visiblePixels": visible,
        "visibleFraction": frac,
        "verdict": verdict,
        "samples": samples,
        "issues": issues,
    }


def main() -> int:
    p = argparse.ArgumentParser(description="VisibilityCheck PNG (pełny vs izolowany)")
    p.add_argument("full")
    p.add_argument("isolated")
    p.add_argument("--min-visible", type=float, default=0.95)
    p.add_argument("--delta", type=int, default=6)
    p.add_argument("--min-opaque", type=int, default=100)
    p.add_argument("--out", type=Path, default=None)
    args = p.parse_args()
    result = compare(
        Path(args.full),
        Path(args.isolated),
        delta_thr=args.delta,
        min_visible=args.min_visible,
        min_opaque=args.min_opaque,
    )
    text = json.dumps(result, ensure_ascii=False, indent=2)
    print(text)
    if args.out:
        args.out.mkdir(parents=True, exist_ok=True)
        (args.out / "visibility.json").write_text(text, encoding="utf-8")
        md = [
            f"# VisibilityCheck",
            f"Werdykt: **{result['verdict']}**",
            f"- Rdzeń: {result['opaquePixels']}",
            f"- Zasłonięte: {result['obscuredPixels']}",
            f"- Widoczne: {result['visibleFraction']:.1%}",
        ]
        (args.out / "raport.md").write_text("\n".join(md) + "\n", encoding="utf-8")
    return 0 if result["verdict"] == "PASS" else 1


if __name__ == "__main__":
    sys.exit(main())
