"""Build labelled reference | candidate | diagnostic PNG strips without Unity."""

from __future__ import annotations

import argparse
from datetime import datetime
import json
import os
from pathlib import Path
import sys

from PIL import Image, ImageDraw, ImageFont

if __package__:
    from .imaging import BACKGROUND, draw_grid, load_image, previous_diff, reference_structure
else:
    from imaging import BACKGROUND, draw_grid, load_image, previous_diff, reference_structure

DEFAULTS = {
    "height": 900, "threshold": 16, "min_area": 16, "grid": None,
    "columns": 6, "card": "—", "round": "—", "labels": ["WZORZEC", "KANDYDAT", "DIFF"], "prev_fit": "strict",
}
PATH_KEYS = {"ref", "cand", "prev", "out", "json"}
ALLOWED_KEYS = PATH_KEYS | set(DEFAULTS) | {"date"}
IMAGE_EXTENSIONS = {".png", ".jpg", ".jpeg", ".webp", ".bmp", ".tif", ".tiff", ".jfif"}


def font(size: int) -> ImageFont.ImageFont:
    candidates = [Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts/segoeui.ttf", "DejaVuSans.ttf"]
    for candidate in candidates:
        try:
            return ImageFont.truetype(str(candidate), size)
        except OSError:
            pass
    return ImageFont.load_default(size=size)


def wrap(text: str, face: ImageFont.ImageFont, width: int) -> list[str]:
    """Wrap even long filenames without losing their content."""
    lines, line = [], ""
    for char in text.replace("\n", " ").replace("\r", " "):
        if line and face.getlength(line + char) > width:
            boundary = line.rfind(" ")
            if boundary > 0:
                lines.append(line[:boundary])
                line = line[boundary + 1:]
            else:
                lines.append(line.rstrip())
                line = ""
        line += char
    return lines + [line]


def render_strip(images: list[Image.Image], info: list[dict], analysis: dict, job: dict) -> tuple[Image.Image, list[dict]]:
    height = job["height"]
    face = font(18)
    panels, headings = [], []
    for index, source in enumerate(images):
        width = max(1, round(source.width * height / source.height))
        resized = source.resize((width, height), Image.Resampling.LANCZOS)
        resized = draw_grid(resized, job["grid"], job["columns"])
        if index == 2 and analysis["mode"] == "previous_round":
            pen = ImageDraw.Draw(resized)
            sx, sy = width / source.width, height / source.height
            for region in analysis["regions"]:
                x0, y0, x1, y1 = region["bbox"]
                pen.rectangle((int(x0 * sx), int(y0 * sy), max(int(x0 * sx), round(x1 * sx) - 1),
                               max(int(y0 * sy), round(y1 * sy) - 1)), outline=(255, 228, 75), width=2)
        # Narrow portrait sources get a header gutter, never a stretched image.
        panel_width = max(300, width)
        panels.append((resized, panel_width))
        title = job["labels"][index]
        if index == 2:
            if analysis["mode"] == "previous_round":
                detail = f"ZMIANY vs {info[2]['filename']}: {analysis['changed_percent']:.3f}%"
                legend = "Żółty→czerwony: zmiana; ramki: obszary. To nie ocena jakości."
                if analysis["alignment"]["method"] == "contain":
                    legend += " CONTAIN: % tylko wspólnej części; ciemne marginesy pominięte."
            else:
                detail = "STRUKTURA — cyan: krawędzie wzorca"
                legend = "Pomoc w ocenie układu; NIE ocena 1:1."
        else:
            detail = f"{info[index]['filename']} | {images[index].width}×{images[index].height}"
            legend = "Inspiracja: układ i proporcje" if index == 0 else "Bieżący kadr do samokontroli"
        metadata = f"Karta: {job['card']} | Runda: {job['round']} | {job['date']}"
        headings.append([line for text in (title, detail, metadata, legend)
                         for line in wrap(str(text), face, panel_width - 24)])
    line_height, gap = 25, 10
    header = max(len(lines) for lines in headings) * line_height + 24
    canvas = Image.new("RGB", (sum(width for _, width in panels) + gap * 2, height + header), BACKGROUND)
    draw = ImageDraw.Draw(canvas)
    positions, x = [], 0
    for (panel, width), lines in zip(panels, headings):
        draw.rectangle((x, 0, x + width - 1, header - 1), fill=(31, 43, 48))
        for line_index, line in enumerate(lines):
            draw.text((x + 12, 10 + line_index * line_height), line, font=face,
                      fill=(255, 213, 127) if line_index == 0 else (244, 244, 240))
        left = x + (width - panel.width) // 2
        canvas.paste(panel, (left, header))
        positions.append({"image_bbox": [left, header, left + panel.width, header + height],
                          "rendered_size": [panel.width, height]})
        x += width + gap
    return canvas, positions


def validate(job: dict) -> dict:
    unknown = set(job) - ALLOWED_KEYS
    if unknown:
        raise ValueError(f"Unknown manifest keys: {', '.join(sorted(unknown))}")
    result = {**DEFAULTS, **job}
    for key in ("ref", "cand", "out"):
        if not result.get(key):
            raise ValueError(f"Missing {key}; specify --{key} or a manifest value")
    for key in PATH_KEYS:
        if result.get(key) is not None:
            result[key] = Path(result[key]).resolve()
    for key, low, high in (("height", 64, 4096), ("threshold", 0, 254),
                           ("min_area", 1, 1000000000), ("columns", 2, 64)):
        value = result[key]
        if type(value) is not int or not low <= value <= high:
            raise ValueError(f"{key} must be an integer in [{low}, {high}]")
    if result["grid"] not in (None, "thirds", "columns", "both"):
        raise ValueError("grid must be thirds, columns or both")
    if result["prev_fit"] not in ("strict", "contain"):
        raise ValueError("prev_fit must be strict or contain")
    if not isinstance(result["labels"], list) or len(result["labels"]) != 3 or any(
            not isinstance(label, str) or not label.strip() for label in result["labels"]):
        raise ValueError("labels must contain exactly three nonempty strings")
    for key in ("card", "round", "date"):
        if key in result and (not isinstance(result[key], str) or not result[key].strip()):
            raise ValueError(f"{key} must be a nonempty string")
    result.setdefault("date", datetime.now().astimezone().isoformat(timespec="seconds"))
    if result["out"].suffix.lower() != ".png":
        raise ValueError("out must have the .png extension")
    return result


def preflight(jobs: list[dict], manifest: Path | None = None) -> None:
    """Check every input and output before writing the first batch item."""
    sources = {job[key] for job in jobs for key in ("ref", "cand", "prev") if job.get(key)}
    if manifest:
        sources.add(manifest.resolve())
    destinations = set()
    for job in jobs:
        for key in ("ref", "cand", "prev"):
            if job.get(key):
                image, _ = load_image(job[key])
                if key == "cand":
                    candidate_size = image.size
                if key == "prev" and image.size != candidate_size and job["prev_fit"] == "strict":
                    raise ValueError(f"--prev requires identical oriented dimensions: {job['cand']} vs {job['prev']}")
        for key in ("out", "json"):
            target = job.get(key)
            if target is None:
                continue
            if target in sources or target in destinations:
                raise ValueError(f"Output collides with an input or another output: {target}")
            if target.exists():
                raise ValueError(f"Output already exists; choose a new round/name: {target}")
            destinations.add(target)


def compare(job: dict) -> dict:
    reference, ref_info = load_image(job["ref"])
    candidate, cand_info = load_image(job["cand"])
    prev_info = None
    if job.get("prev"):
        previous, prev_info = load_image(job["prev"])
        diagnostic, analysis = previous_diff(candidate, previous, job["threshold"], job["min_area"], job["prev_fit"])
    else:
        diagnostic, analysis = reference_structure(candidate, reference)
    strip, panels = render_strip([reference, candidate, diagnostic], [ref_info, cand_info, prev_info], analysis, job)
    report = {
        "schema_version": 1, "card": job["card"], "round": job["round"], "date": job["date"],
        "labels": job["labels"], "images": {"reference": ref_info, "candidate": cand_info, "previous": prev_info},
        "analysis": analysis, "render": {"size": list(strip.size), "panels": panels,
                                          "grid": job["grid"], "columns": job["columns"]},
        "output": str(job["out"]),
    }
    job["out"].parent.mkdir(parents=True, exist_ok=True)
    with job["out"].open("xb") as output:
        strip.save(output, format="PNG")
    if job.get("json"):
        job["json"].parent.mkdir(parents=True, exist_ok=True)
        with job["json"].open("x", encoding="utf-8") as output:
            json.dump(report, output, ensure_ascii=False, indent=2)
            output.write("\n")
    return report


def plan(args: argparse.Namespace) -> list[dict]:
    cli = {key: value for key, value in vars(args).items() if key != "batch" and value is not None}
    if not args.batch:
        return [validate(cli)]
    source = Path(args.batch).resolve()
    if source.is_dir():
        if not cli.get("ref") or not cli.get("out"):
            raise ValueError("Directory batch requires --ref IMAGE --out DIRECTORY")
        if cli.get("json"):
            raise ValueError("Directory batch writes a JSON beside each PNG; omit --json")
        ref = Path(cli["ref"]).resolve()
        previous_dir = Path(cli["prev"]).resolve() if cli.get("prev") else None
        if previous_dir and not previous_dir.is_dir():
            raise ValueError("Directory batch --prev must be a directory with matching filenames")
        jobs = []
        for path in sorted(source.iterdir()):
            if (not path.is_file() or path.suffix.lower() not in IMAGE_EXTENSIONS
                    or path.resolve() == ref or path.name.lower().startswith(("ab-", "compare-"))):
                continue
            out = Path(cli["out"]) / f"ab-{path.stem}.png"
            jobs.append(validate({**cli, "cand": path, "out": out, "json": out.with_suffix(".json"),
                                  "prev": previous_dir / path.name if previous_dir else None}))
    else:
        data = json.loads(source.read_text(encoding="utf-8-sig"))
        if not isinstance(data, dict) or set(data) - {"defaults", "jobs"}:
            raise ValueError("Manifest must be an object with defaults and jobs")
        defaults, entries = data.get("defaults", {}), data.get("jobs")
        if not isinstance(defaults, dict) or not isinstance(entries, list):
            raise ValueError("Manifest defaults must be an object and jobs a list")
        if set(defaults) - ALLOWED_KEYS:
            raise ValueError("Unknown keys in manifest defaults")
        jobs = []
        for entry in entries:
            if not isinstance(entry, dict):
                raise ValueError("Each manifest job must be an object")
            raw = {**defaults, **entry}
            if set(raw) - ALLOWED_KEYS:
                raise ValueError("Unknown keys in manifest job")
            for key in PATH_KEYS:
                if raw.get(key) is not None:
                    raw[key] = source.parent / raw[key]
            # CLI metadata/settings override manifest values; --out is a fallback directory.
            raw.update({key: value for key, value in cli.items() if key not in {"out", "json"}})
            if not raw.get("out") and cli.get("out") and raw.get("cand"):
                raw["out"] = Path(cli["out"]) / f"ab-{Path(raw['cand']).stem}.png"
            if not raw.get("json") and raw.get("out"):
                raw["json"] = Path(raw["out"]).with_suffix(".json")
            if cli.get("json"):
                raise ValueError("Manifest batch writes one JSON per job; omit --json")
            jobs.append(validate(raw))
    if not jobs:
        raise ValueError("Batch contains no candidate images/jobs")
    return jobs


def main(argv: list[str] | None = None) -> int:
    # Keep redirected diagnostics readable for Polish paths on Windows as well.
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="backslashreplace")
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ("ref", "cand", "prev", "out", "json", "card", "round", "date", "batch"):
        parser.add_argument(f"--{key}")
    parser.add_argument("--labels", nargs=3, metavar=("REF", "CAND", "DIFF"))
    parser.add_argument("--grid", nargs="?", const="thirds", choices=("thirds", "columns", "both"))
    parser.add_argument("--prev-fit", choices=("strict", "contain"))
    for key in ("height", "columns", "threshold", "min-area"):
        parser.add_argument(f"--{key}", type=int)
    args = parser.parse_args(argv)
    try:
        if args.batch and args.cand:
            raise ValueError("Use --cand for single mode or --batch for batch mode")
        jobs = plan(args)
        manifest = Path(args.batch) if args.batch and Path(args.batch).is_file() else None
        preflight(jobs, manifest)
        for job in jobs:
            report = compare(job)
            print(json.dumps({"output": report["output"], "mode": report["analysis"]["mode"],
                              "changed_percent": report["analysis"]["changed_percent"]}, ensure_ascii=True))
    except (OSError, ValueError, TypeError, Image.DecompressionBombError) as error:
        parser.error(str(error))
    return 0


if __name__ == "__main__":
    sys.exit(main())
