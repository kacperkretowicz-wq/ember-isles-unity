"""Lossless format conversion only; no drawing, recoloring, cropping, or resampling."""
from pathlib import Path
from hashlib import sha256
import json
import shutil
import subprocess
from PIL import Image

project = Path(__file__).resolve().parents[1]
repository = project / "source-snapshot" / "ember-isles"
source_folder = repository / "public/assets/sprites/w7-an-1/rabbit"
destination = project / "Assets/ImportedEmber/Animals/Rabbit"
destination.mkdir(parents=True, exist_ok=True)
layout_path = source_folder / "layout.json"
layout_bytes = layout_path.read_bytes()
layout = json.loads(layout_bytes)
expected = {"body", "head", "ear-far", "ear-near", "foreleg-far", "foreleg-near", "hindleg-far", "hindleg-near", "tail"}
if layout["species"] != "rabbit" or {layer["id"] for layer in layout["layers"]} != expected:
    raise ValueError("Unexpected original rabbit layout.")
commit = subprocess.check_output(["git", "-c", f"safe.directory={repository}", "-C", str(repository), "rev-parse", "HEAD"], text=True).strip()
records = []
for layer in layout["layers"]:
    source = repository / "public" / layer["file_2x"].lstrip("/")
    rgba = Image.open(source).convert("RGBA")
    if rgba.size != tuple(round(value * 2) for value in layer["size_px_1x"]):
        raise ValueError(f"Layout dimensions differ from original bitmap: {layer['id']}")
    target = destination / (source.stem + ".png")
    if target.exists():
        existing = Image.open(target).convert("RGBA")
        if existing.size != rgba.size or existing.tobytes() != rgba.tobytes():
            raise ValueError(f"Existing PNG differs from source; refusing to replace it: {target}")
    else:
        rgba.save(target, format="PNG", compress_level=9)
    decoded = Image.open(target).convert("RGBA")
    exact = decoded.size == rgba.size and decoded.tobytes() == rgba.tobytes()
    if not exact:
        raise ValueError(f"RGBA conversion is not exact: {layer['id']}")
    anchor = source_folder / ("w7-an-1-rabbit-" + layer["id"] + ".anchor.json")
    shutil.copyfile(anchor, destination / anchor.name)
    records.append({
        "id": layer["id"], "sourcePath": source.relative_to(repository).as_posix(),
        "sourceSha256": sha256(source.read_bytes()).hexdigest(),
        "anchorSourcePath": anchor.relative_to(repository).as_posix(),
        "anchorSha256": sha256(anchor.read_bytes()).hexdigest(),
        "assetPath": target.relative_to(project).as_posix(),
        "pngSha256": sha256(target.read_bytes()).hexdigest(),
        "rgbaSha256": sha256(rgba.tobytes()).hexdigest(),
        "width": rgba.width, "height": rgba.height, "rgbaExact": exact,
    })
(destination / "RabbitLayoutSource.json").write_bytes(layout_bytes)
provenance = {
    "sourceCommit": commit,
    "sourceLayoutPath": layout_path.relative_to(repository).as_posix(),
    "sourceLayoutSha256": sha256(layout_bytes).hexdigest(),
    "sourceContractPath": "docs/plan-25d/w7-an-1/README.md",
    "license": "CC0 for original generated animal sheets and derivatives; declared by repository CREDITS and W7 README",
    "conversion": "Pillow WebP RGBA decode -> lossless PNG; identical width, height and every RGBA byte",
    "entries": records,
}
(destination / "RabbitProvenance.json").write_text(json.dumps(provenance, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"sourceCommit": commit, "parts": len(records), "rgbaExact": all(record["rgbaExact"] for record in records), "layoutSha256": provenance["sourceLayoutSha256"]}))
