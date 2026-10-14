"""Freeze approved A-H originals from pinned Git blobs; never writes Unity assets.

Run with Python + Pillow. Cache is local under Library/T06Sources; the source
catalog and diagnostics under Docs/AssetImport are reviewable project artifacts.
No checkout, merge, fetch, asset generation or source modification is performed.
"""
import argparse
import hashlib
import io
import json
import re
import subprocess
from collections import Counter
from pathlib import Path
from PIL import Image

MAIN = "ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff"
EXTRA = [
    ("fbc245b46", "spizarnia", "ludo-spizarnia"),
    ("4d9e6a7a8", "konewka-r2", "w7-or-1"),
    ("d00799821", "halina-prosba", "w7-ha-1"),
    ("2ddd97c0c", "halina-dziekuje", "w7-ha-1"),
    *[(c, "owoce-pnacza", "plants") for c in ["a72bca33f", "d453fa84d", "816d99e4a", "469b3de7f", "ab68eb0f0", "a544c7e3b", "026b42f27"]],
    ("393bbbba6", "mak", "plants"), ("899bc2aea", "tulipan-piwonia", "plants"),
    ("5d9f04f39", "lawenda", "plants"), ("40fe60094", "borowka-pass", "plants"),
]
PUBLIC = {
    "public/assets/icons/sprite25/": "Icons",
    "public/assets/ui/kit/": "UI",
    "public/assets/sprites/ui-u4-01/": "UI",
    "public/assets/sprites/weather/": "Weather",
    "public/assets/sprites/w7-buildings/": "Buildings",
    "public/assets/sprites/house/": "House",
    "public/assets/sprites/house-l2-default/": "House",
    "public/assets/sprites/plants/": "Plants",
    "public/assets/sprites/w7-an-1/": "Animals",
    "public/assets/sprites/w1-map/": "Map",
}
SPRITE_FAMILIES = ["w7-or-1", "w7-or-2", "w7-or-3", "a2-04", "a5-02ar2", "w7-cr-1", "w7-cr-2", "w7-cr-3", "art-composition", "art-scale", "materials", "ground", "golden-v1", "golden-v2"]
IMAGES = {".png", ".webp", ".jpg", ".jpeg", ".tga"}

def classify(path, qualified_branch=False):
    if any(x in path.lower() for x in ["/raw/", "girl", "player", "gardener", "avatar", "wardrobe"]):
        return None
    if "/exports/" in path:
        if not qualified_branch: return None
        if re.match(r"art-source/plants/[^/]+/exports/(bud|ready|weak|growing|sprout)/", path): return "Plants"
        if path.startswith("art-source/sprites/w7-ha-1") and "/exports/" in path: return "NPC"
        if path.startswith("art-source/sprites/w7-or-1") and "/exports/" in path: return "Props"
        return None
    for prefix, family in PUBLIC.items():
        if path.startswith(prefix): return family
    for name in SPRITE_FAMILIES:
        if path.startswith("public/assets/sprites/" + name + "/") or path.startswith("art-source/sprites/" + name + "/"):
            return "Archive" if name.startswith("golden") else "Props"
    if re.match(r"art-source/(icons/(a5-02|u4-02|w7-se-1/tools|ludo-spizarnia)|fences/art-scale|house)/", path):
        return "House" if "/house/" in path else "Icons" if "/icons/" in path else "Props"
    if "w7-ha-1" in path and path.startswith("public/assets/sprites/"): return "NPC"
    return None

def prepare(repo, project):
    def git(*args, binary=False):
        data = subprocess.check_output(["git", "-C", str(repo), *args], stderr=subprocess.PIPE)
        return data if binary else data.decode("utf-8")
    cache = project / "Library/T06Sources"
    cache.mkdir(parents=True, exist_ok=True)
    records, blockers, commits = {}, [], []
    def collect(ref, label, only=None):
        try:
            commit = git("rev-parse", "--verify", ref + "^{commit}").strip()
            files = git("ls-tree", "-r", "--name-only", commit).splitlines()
            if only:
                changed = set(git("diff-tree", "--no-commit-id", "--name-only", "--diff-filter=AM", "-r", commit).splitlines())
                files = [p for p in files if p in changed]
        except subprocess.CalledProcessError as e:
            blockers.append(dict(assetId=label, family="Unavailable", sourceRepo="kacperkretowicz-wq/ember-isles", sourcePath=only or "", commit=ref, importResult="source-unavailable", error=e.stderr.decode("utf-8", errors="replace")))
            return
        commits.append(dict(label=label, commit=commit))
        for fullpath in files:
            path = fullpath.removeprefix("ember-isles/")
            family = classify(path, bool(only))
            if only and only not in path: continue
            if not family: continue
            suffix = Path(path).suffix.lower()
            if suffix not in IMAGES and suffix not in {".rgba", ".mask", ".tint"}: continue
            if suffix in {".rgba", ".mask", ".tint"} or ".mask" in Path(path).stem:
                family = "Masks"
            # Same logical path keeps high-resolution original; commit variants remain distinct.
            logical = re.sub(r"@(?:1|2)x(?=\.)", "", path)
            logical = str(Path(logical).with_suffix("")).replace("\\", "/")
            key = family + ":" + label + ":" + logical
            score = (2 if "@2x" in path else 1, 1 if suffix == ".png" else 0)
            if key in records:
                old = records[key]
                old["variants"].append(path)
                if score <= old["_score"]: continue
            variants = records.get(key, {}).get("variants", []) + [path]
            records[key] = dict(assetId=key, family=family, sourceRepo="kacperkretowicz-wq/ember-isles", sourcePath=fullpath, commit=commit, variants=sorted(set(variants)), _score=score, _best=score)
    collect(MAIN, "master-snapshot")
    for ref, label, only in EXTRA: collect(ref, label, only)
    tree_cache = {}
    for row in records.values():
        row.pop("_score", None); row.pop("_best", None)
        row.update(licenseStatus="do-weryfikacji", releaseScope="Inbox-only", workingStatus="archival" if row["family"] == "Archive" else "candidate")
        try:
            raw = git("show", row["commit"] + ":" + row["sourcePath"], binary=True)
            row["sha256"] = hashlib.sha256(raw).hexdigest()
            row["format"] = Path(row["sourcePath"]).suffix.lower()
            raw_path = cache / "Originals" / (row["sha256"] + row["format"])
            raw_path.parent.mkdir(exist_ok=True)
            if not raw_path.exists(): raw_path.write_bytes(raw)
            row["originalCachePath"] = raw_path.relative_to(cache).as_posix()
            if row["family"] == "Masks":
                row.update(importResult="deferred-T49", error="Mask/tint retained verbatim; dimensions/channel contract required in T49")
                continue
            with Image.open(io.BytesIO(raw)) as original:
                image = original.convert("RGBA")
                row["width"], row["height"] = image.size
                row["alpha"] = image.getextrema()[3][0] < 255
                png = io.BytesIO(); image.save(png, format="PNG")
                pixels = png.getvalue()
            row["contentSha256"] = hashlib.sha256(pixels).hexdigest()
            row["cachePath"] = row["contentSha256"] + ".png"
            target = cache / row["cachePath"]
            if not target.exists(): target.write_bytes(pixels)
            row.update(importResult="ready", pivotX=.5, pivotY=.5, ppu=100, anchor="", tintMask="", border=[0, 0, 0, 0])
            commit = row["commit"]
            if commit not in tree_cache:
                tree_cache[commit] = set(git("ls-tree", "-r", "--name-only", commit).splitlines())
            stem = re.sub(r"@(?:1|2)x(?=\.)", "", row["sourcePath"])
            stem = str(Path(stem).with_suffix("" )).replace("\\", "/")
            anchor_path = stem + ".anchor.json"
            if anchor_path in tree_cache[commit]:
                anchor = json.loads(git("show", commit + ":" + anchor_path))
                row["anchor"] = json.dumps(anchor, ensure_ascii=False)
                # Source normalized pivots; do not guess pixel-based anchors.
                pivot = anchor.get("pivot")
                if isinstance(pivot, list) and len(pivot) == 2 and all(isinstance(v, (float, int)) and 0 <= v <= 1 for v in pivot):
                    row["pivotX"], row["pivotY"] = pivot
                elif isinstance(anchor.get("anchor_uv"), list) and len(anchor["anchor_uv"]) == 2:
                    # Web anchors have downward Y; Unity pivots have upward Y.
                    x, y = anchor["anchor_uv"]
                    if 0 <= x <= 1 and 0 <= y <= 1: row["pivotX"], row["pivotY"] = x, 1 - y
                for name in [".tint", ".rgba", ".mask"]:
                    if stem + name in tree_cache[commit]: row["tintMask"] = stem + name
        except Exception as e:
            row.update(importResult="conversion-error", error=str(e))
    entries = sorted([*records.values(), *blockers], key=lambda r: r["assetId"])
    registry = json.loads(git("show", MAIN + ":ember-isles/art-source/REGISTRY.json"))
    main_tree = set(git("ls-tree", "-r", "--name-only", MAIN).splitlines())
    registry_rows = registry.get("entries", [])
    registry_summary = dict(commit=MAIN, count=len(registry_rows), statuses=dict(Counter(str(r.get("status", "unknown")) for r in registry_rows)), missingPaths=[r.get("file") for r in registry_rows if r.get("file") and "ember-isles/" + r["file"] not in main_tree], licenseStatus="Individual evidence still required before release")
    result = dict(schema=1, reportSource="Docs/Plan/brakujace-assety.md A-H; 05_ASSETY_I_IMPORT.md", commits=commits, registry=registry_summary, entries=entries)
    out = project / "Docs/AssetImport/t06-source-manifest.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(catalog=str(out), cache=str(cache), logicalEntries=len(entries), ready=sum(r["importResult"] == "ready" for r in entries), masks=sum(r["importResult"] == "deferred-T49" for r in entries), blockers=len(blockers)), ensure_ascii=False))

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--repo", required=True, type=Path)
    parser.add_argument("--project", default=Path(__file__).resolve().parents[1], type=Path)
    args = parser.parse_args()
    prepare(args.repo.resolve(), args.project.resolve())
