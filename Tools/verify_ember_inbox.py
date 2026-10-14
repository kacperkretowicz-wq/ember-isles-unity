"""Verify decoded original pixels, source/cache hashes and complete import ledger."""
import hashlib
import json
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
catalog = json.loads((root / "Docs/AssetImport/t06-source-manifest.json").read_text(encoding="utf-8"))
cache = root / "Library/T06Sources"
failures = []
checked = 0
for entry in catalog["entries"]:
    if entry["importResult"] != "ready": continue
    original, converted = cache / entry["originalCachePath"], cache / entry["cachePath"]
    try:
        assert hashlib.sha256(original.read_bytes()).hexdigest() == entry["sha256"]
        assert hashlib.sha256(converted.read_bytes()).hexdigest() == entry["contentSha256"]
        with Image.open(original) as source, Image.open(converted) as target:
            assert source.size == target.size == (entry["width"], entry["height"])
            assert source.convert("RGBA").tobytes() == target.convert("RGBA").tobytes()
        checked += 1
    except Exception as error: failures.append(dict(assetId=entry["assetId"], error=str(error)))
report_path = root / "Docs/AssetImport/t06-import-report.json"
if report_path.exists():
    report = json.loads(report_path.read_text(encoding="utf-8"))
    assert {r["source"]["assetId"] for r in report["entries"]} == {r["assetId"] for r in catalog["entries"]}, "Incomplete ledger"
    for row in report["entries"]:
        if row["importResult"] not in ("imported", "duplicate"): continue
        target = root / row["unityPath"]
        try:
            assert hashlib.sha256(target.read_bytes()).hexdigest() == row["source"]["contentSha256"]
            assert row["guid"] and target.with_suffix(".png.meta").is_file()
        except Exception as error: failures.append(dict(assetId=row["source"]["assetId"], error=str(error)))
result = dict(checkedDecodedOriginals=checked, failures=failures, passed=not failures)
(root / "Docs/AssetImport/t06-pixel-verification.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps(result))
raise SystemExit(bool(failures))
