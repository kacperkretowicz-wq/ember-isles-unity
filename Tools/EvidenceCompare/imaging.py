"""Image analysis and overlays. Pillow and the standard library only."""

from __future__ import annotations

import hashlib
import io
import re
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

BACKGROUND = (245, 241, 231)


def load_image(path: Path) -> tuple[Image.Image, dict]:
    payload = path.read_bytes()
    with Image.open(io.BytesIO(payload)) as source:
        size = source.size
        oriented = ImageOps.exif_transpose(source).convert("RGBA")
        canvas = Image.new("RGBA", oriented.size, BACKGROUND + (255,))
        canvas.alpha_composite(oriented)
        result = canvas.convert("RGB")
    return result, {
        "path": str(path.resolve()), "filename": path.name,
        "size": list(size), "oriented_size": list(result.size),
        "sha256": hashlib.sha256(payload).hexdigest(),
    }


def regions(mask: Image.Image, min_area: int) -> list[dict]:
    """Exact 8-connected components using row runs (no numpy/scipy required)."""
    width, height = mask.size
    pixels = mask.tobytes()
    parents: list[int] = []
    runs: list[tuple[int, int, int, int]] = []
    previous = []

    def root(index: int) -> int:
        while parents[index] != index:
            parents[index] = parents[parents[index]]
            index = parents[index]
        return index

    for y in range(height):
        current = []
        left = 0
        for match in re.finditer(b"\xff+", pixels[y * width:(y + 1) * width]):
            x0, x1 = match.span()  # exclusive upper coordinate, like Pillow
            label = len(parents)
            parents.append(label)
            while left < len(previous) and previous[left][1] < x0:
                left += 1
            other = left
            while other < len(previous) and previous[other][0] <= x1:
                parents[root(previous[other][2])] = root(label)
                other += 1
            current.append((x0, x1, label))
            runs.append((x0, x1, y, label))
        previous = current

    components = {}
    for x0, x1, y, label in runs:
        key = root(label)
        if key not in components:
            components[key] = {"bbox": [x0, y, x1, y + 1], "changed_pixels": 0}
        component = components[key]
        box = component["bbox"]
        box[0], box[1] = min(box[0], x0), min(box[1], y)
        box[2], box[3] = max(box[2], x1), max(box[3], y + 1)
        component["changed_pixels"] += x1 - x0
    return sorted(
        (item for item in components.values() if item["changed_pixels"] >= min_area),
        key=lambda item: (-item["changed_pixels"], item["bbox"]),
    )


def previous_diff(candidate: Image.Image, previous: Image.Image,
                  threshold: int, min_area: int, prev_fit: str = "strict") -> tuple[Image.Image, dict]:
    original_size = previous.size
    coverage = Image.new("L", candidate.size, 255)
    alignment = {"method": "identity", "previous_size": list(original_size),
                 "mapped_size": list(original_size), "offset": [0, 0]}
    if candidate.size != previous.size and prev_fit == "strict":
        raise ValueError(
            f"--prev requires identical oriented dimensions: candidate {candidate.size}, "
            f"previous {previous.size}. Capture the same viewport or explicitly use --prev-fit contain."
        )
    if candidate.size != previous.size:
        fitted = ImageOps.contain(previous, candidate.size, Image.Resampling.LANCZOS)
        offset = ((candidate.width - fitted.width) // 2, (candidate.height - fitted.height) // 2)
        previous = Image.new("RGB", candidate.size, BACKGROUND)
        previous.paste(fitted, offset)
        coverage = Image.new("L", candidate.size)
        coverage.paste(255, (offset[0], offset[1], offset[0] + fitted.width, offset[1] + fitted.height))
        alignment = {"method": "contain", "previous_size": list(original_size),
                     "mapped_size": list(fitted.size), "offset": list(offset)}
    alignment["overlap_bbox"] = list(coverage.getbbox())
    compared_pixels = coverage.histogram()[255]
    delta = ImageChops.difference(candidate, previous)
    red, green, blue = delta.split()
    intensity = ImageChops.lighter(ImageChops.lighter(red, green), blue)
    mask = ImageChops.multiply(coverage, intensity.point(lambda value: 255 if value > threshold else 0))
    count = mask.histogram()[255]
    boxes = regions(mask, min_area)
    heat = ImageOps.colorize(intensity, (255, 212, 65), (255, 38, 36)).convert("RGBA")
    heat.putalpha(ImageChops.multiply(
        mask, intensity.point(lambda value: 80 + round(value * 0.5))))
    overlay = Image.alpha_composite(candidate.convert("RGBA"), heat).convert("RGB")
    if alignment["method"] == "contain":
        shade = Image.blend(overlay, Image.new("RGB", candidate.size, (31, 43, 48)), .55)
        overlay = Image.composite(overlay, shade, coverage)
    return overlay, {
        "mode": "previous_round", "quality_score": None,
        "threshold": threshold, "threshold_rule": "max(abs(RGB difference)) > threshold",
        "coordinate_space": "oriented candidate pixels; bbox [left, top, right, bottom), 8-connected",
        "analysis_size": list(candidate.size),
        "changed_pixels": count,
        "changed_percent": round(100 * count / compared_pixels, 6),
        "compared_pixels": compared_pixels, "alignment": alignment,
        "bbox": list(mask.getbbox()) if mask.getbbox() else None,
        "region_min_area": min_area, "regions": boxes,
        "note": ("Descriptive changes only. Same camera, time, seed and animation state required for interpretation. "
                 + ("Explicit contain: resized previous, centered; only overlap counted. Dark margins excluded; not a like-for-like capture."
                    if alignment["method"] == "contain" else "No resizing for analysis.")),
    }


def reference_structure(candidate: Image.Image, reference: Image.Image) -> tuple[Image.Image, dict]:
    fitted = ImageOps.contain(reference, candidate.size, Image.Resampling.LANCZOS)
    offset = ((candidate.width - fitted.width) // 2, (candidate.height - fitted.height) // 2)
    edges = fitted.convert("L").filter(ImageFilter.GaussianBlur(1)).filter(ImageFilter.FIND_EDGES)
    # FIND_EDGES leaves a false frame at the image boundary.
    ImageDraw.Draw(edges).rectangle((0, 0, edges.width - 1, edges.height - 1), outline=0, width=2)
    edges = edges.point(lambda value: min(220, value * 3) if value > 24 else 0)
    mask = Image.new("L", candidate.size)
    mask.paste(edges, offset)
    ink = Image.new("RGBA", candidate.size, (0, 235, 255, 0))
    ink.putalpha(mask)
    overlay = Image.alpha_composite(candidate.convert("RGBA"), ink).convert("RGB")
    return overlay, {
        "mode": "reference_edges", "quality_score": None,
        "changed_pixels": None, "changed_percent": None, "bbox": None, "regions": [],
        "coordinate_space": "oriented candidate pixels",
        "analysis_size": list(candidate.size),
        "reference_fit": {"size": list(fitted.size), "offset": list(offset), "method": "contain; centered; preserve aspect ratio"},
        "note": "Cyan reference edges over candidate. Structural aid, NOT a 1:1 comparison or quality score.",
    }


def draw_grid(image: Image.Image, mode: str | None, columns: int) -> Image.Image:
    result = image.convert("RGBA")
    layer = Image.new("RGBA", image.size)
    draw = ImageDraw.Draw(layer)
    if mode in ("thirds", "both"):
        for index in (1, 2):
            x, y = round(image.width * index / 3), round(image.height * index / 3)
            draw.line((x, 0, x, image.height - 1), fill=(255, 255, 255, 145))
            draw.line((0, y, image.width - 1, y), fill=(255, 255, 255, 145))
    if mode in ("columns", "both"):
        for index in range(1, columns):
            x = round(image.width * index / columns)
            draw.line((x, 0, x, image.height - 1), fill=(255, 205, 85, 145))
    return Image.alpha_composite(result, layer).convert("RGB")
