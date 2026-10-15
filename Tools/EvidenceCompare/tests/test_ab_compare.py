"""Synthetic fixtures only; every image and report lives in TemporaryDirectory."""

import json
from pathlib import Path
import random
import subprocess
import sys
import tempfile
import unittest

from PIL import Image, ImageDraw

TOOL = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOL))
import ab_compare
from imaging import load_image, previous_diff, reference_structure, regions


class AnalysisTests(unittest.TestCase):
    def test_exact_count_bbox_regions_and_heatmap(self):
        previous = Image.new("RGB", (100, 100), "black")
        candidate = previous.copy()
        ImageDraw.Draw(candidate).rectangle((10, 20, 19, 29), fill="red")
        ImageDraw.Draw(candidate).rectangle((70, 80, 74, 83), fill="white")
        overlay, data = previous_diff(candidate, previous, 16, 1)
        self.assertEqual(data["changed_pixels"], 120)
        self.assertEqual(data["changed_percent"], 1.2)
        self.assertEqual(data["bbox"], [10, 20, 75, 84])
        self.assertEqual(data["regions"], [
            {"bbox": [10, 20, 20, 30], "changed_pixels": 100},
            {"bbox": [70, 80, 75, 84], "changed_pixels": 20}])
        self.assertEqual(overlay.getpixel((0, 0)), candidate.getpixel((0, 0)))
        self.assertNotEqual(overlay.getpixel((72, 82)), candidate.getpixel((72, 82)))

    def test_identical_images_have_no_changes(self):
        image = Image.new("RGB", (20, 30), (51, 98, 143))
        overlay, data = previous_diff(image, image, 0, 1)
        self.assertEqual(overlay.tobytes(), image.tobytes())
        self.assertEqual(data["changed_percent"], 0)
        self.assertIsNone(data["bbox"])
        self.assertEqual(data["regions"], [])

    def test_threshold_is_strict_and_uses_max_channel_not_luminance(self):
        prev = Image.new("RGB", (3, 1))
        cand = Image.new("RGB", (3, 1))
        cand.putdata([(16, 0, 0), (0, 0, 17), (0, 200, 0)])
        _, data = previous_diff(cand, prev, 16, 1)
        self.assertEqual(data["changed_pixels"], 2)

    def test_small_region_filter_does_not_remove_pixels_from_metrics(self):
        prev = Image.new("RGB", (10, 10))
        cand = prev.copy()
        cand.putpixel((4, 5), (255, 255, 255))
        _, data = previous_diff(cand, prev, 16, 2)
        self.assertEqual(data["changed_pixels"], 1)
        self.assertEqual(data["bbox"], [4, 5, 5, 6])
        self.assertEqual(data["regions"], [])

    def test_dimension_mismatch_rejected(self):
        with self.assertRaisesRegex(ValueError, "identical oriented dimensions"):
            previous_diff(Image.new("RGB", (10, 20)), Image.new("RGB", (20, 10)), 16, 1)

    def test_structure_preserves_reference_aspect_and_has_no_score(self):
        reference = Image.new("RGB", (80, 40), "white")
        ImageDraw.Draw(reference).rectangle((20, 10, 60, 30), fill="black")
        candidate = Image.new("RGB", (50, 100), "gray")
        overlay, data = reference_structure(candidate, reference)
        self.assertEqual(overlay.size, candidate.size)
        self.assertEqual(data["reference_fit"]["size"], [50, 25])
        self.assertEqual(data["reference_fit"]["offset"], [0, 37])
        self.assertIsNone(data["quality_score"])
        self.assertIsNone(data["changed_percent"])
        self.assertIn("NOT a 1:1", data["note"])
        self.assertNotEqual(overlay.tobytes(), candidate.tobytes())

    def test_components_against_independent_flood_fill(self):
        rng = random.Random(52)
        for _ in range(40):
            width, height = 13, 11
            points = {(x, y) for y in range(height) for x in range(width) if rng.random() < .3}
            mask = Image.new("L", (width, height))
            for point in points:
                mask.putpixel(point, 255)
            expected = []
            while points:
                start = points.pop()
                todo, component = [start], [start]
                while todo:
                    x, y = todo.pop()
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            point = (x + dx, y + dy)
                            if point in points:
                                points.remove(point)
                                component.append(point)
                                todo.append(point)
                xs, ys = zip(*component)
                expected.append({"bbox": [min(xs), min(ys), max(xs) + 1, max(ys) + 1],
                                 "changed_pixels": len(component)})
            expected.sort(key=lambda item: (-item["changed_pixels"], item["bbox"]))
            self.assertEqual(regions(mask, 1), expected)

    def test_explicit_contain_counts_only_overlap_and_preserves_aspect(self):
        previous = Image.new("RGB", (100, 100), "white")
        candidate = Image.new("RGB", (50, 100), "black")
        ImageDraw.Draw(candidate).rectangle((0, 25, 49, 74), fill="white")
        _, data = previous_diff(candidate, previous, 16, 1, "contain")
        self.assertEqual(data["alignment"]["mapped_size"], [50, 50])
        self.assertEqual(data["alignment"]["overlap_bbox"], [0, 25, 50, 75])
        self.assertEqual(data["compared_pixels"], 2500)
        self.assertEqual(data["changed_percent"], 0)
        candidate.putpixel((10, 40), (0, 0, 0))
        _, changed = previous_diff(candidate, previous, 16, 1, "contain")
        self.assertEqual(changed["changed_pixels"], 1)
        self.assertEqual(changed["changed_percent"], .04)
        self.assertEqual(changed["bbox"], [10, 40, 11, 41])


class CliTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.ref = self.make("wzorzec.jpg", (80, 40), "white")
        self.cand = self.make("ogród-żąć.png", (40, 80), "gray")
        self.prev = self.make("prev.png", (40, 80), "gray")

    def make(self, name, size, color):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        Image.new("RGB", size, color).save(path)
        return path

    def run_cli(self, *args, success=True):
        result = subprocess.run([sys.executable, str(TOOL / "ab_compare.py"), *map(str, args)],
                                capture_output=True, encoding="utf-8")
        self.assertEqual(result.returncode, 0 if success else 2, result.stderr)
        self.assertNotIn("Traceback", result.stderr)
        return result

    def test_full_single_cli_metadata_aspects_grid_and_input_hashes(self):
        out, report = self.root / "out.png", self.root / "out.json"
        snapshots = {path: path.read_bytes() for path in (self.ref, self.cand, self.prev)}
        self.run_cli("--ref", self.ref, "--cand", self.cand, "--prev", self.prev,
                     "--out", out, "--json", report, "--height", 100, "--grid", "both",
                     "--card", "T52", "--round", "3", "--date", "2026-10-15T13:00:00+02:00",
                     "--labels", "Inspiracja", "Nowy ogród", "Zmiany")
        data = json.loads(report.read_text(encoding="utf-8"))
        self.assertEqual(data["card"], "T52")
        self.assertEqual(data["round"], "3")
        self.assertEqual(data["date"], "2026-10-15T13:00:00+02:00")
        self.assertEqual(data["labels"], ["Inspiracja", "Nowy ogród", "Zmiany"])
        self.assertEqual(data["analysis"]["changed_pixels"], 0)
        self.assertEqual(data["images"]["candidate"]["filename"], self.cand.name)
        self.assertEqual(len(data["images"]["candidate"]["sha256"]), 64)
        self.assertEqual([p["rendered_size"] for p in data["render"]["panels"]],
                         [[200, 100], [50, 100], [50, 100]])
        with Image.open(out) as image:
            self.assertEqual(list(image.size), data["render"]["size"])
            self.assertEqual(image.format, "PNG")
        for path, contents in snapshots.items():
            self.assertEqual(path.read_bytes(), contents)

    def test_no_prev_json_cannot_be_mistaken_for_quality_score(self):
        self.run_cli("--ref", self.ref, "--cand", self.cand, "--out", self.root / "out.png",
                     "--json", self.root / "out.json")
        data = json.loads((self.root / "out.json").read_text(encoding="utf-8"))
        self.assertEqual(data["analysis"]["mode"], "reference_edges")
        self.assertIsNone(data["images"]["previous"])
        self.assertIsNone(data["analysis"]["quality_score"])

    def test_transparency_and_exif_orientation(self):
        transparent = self.root / "alpha.png"
        Image.new("RGBA", (4, 5), (255, 0, 0, 0)).save(transparent)
        image, _ = load_image(transparent)
        self.assertEqual(image.getpixel((0, 0)), (245, 241, 231))
        oriented = self.root / "rotated.jpg"
        source = Image.new("RGB", (7, 3), "white")
        exif = source.getexif()
        exif[274] = 6
        source.save(oriented, exif=exif)
        image, data = load_image(oriented)
        self.assertEqual(data["size"], [7, 3])
        self.assertEqual(image.size, (3, 7))

    def test_contain_cli_explicitly_accepts_different_previous_aspect(self):
        self.run_cli("--ref", self.ref, "--cand", self.cand, "--prev", self.ref,
                     "--prev-fit", "contain", "--out", self.root / "out.png", "--json", self.root / "out.json")
        data = json.loads((self.root / "out.json").read_text(encoding="utf-8"))
        self.assertEqual(data["analysis"]["alignment"]["method"], "contain")
        self.assertEqual(data["analysis"]["compared_pixels"], 800)
        self.assertEqual(data["analysis"]["changed_percent"], 100)

    def test_manifest_relative_paths_defaults_overrides_and_both_modes(self):
        manifest = self.root / "manifest.json"
        manifest.write_text(json.dumps({"defaults": {"ref": self.ref.name, "card": "T52", "height": 100},
            "jobs": [{"cand": self.cand.name, "prev": self.prev.name, "out": "result/round.png"},
                     {"cand": self.cand.name, "out": "result/structure.png"}]}), encoding="utf-8-sig")
        result = self.run_cli("--batch", manifest, "--round", "4", "--grid")
        self.assertEqual(len(result.stdout.splitlines()), 2)
        data = json.loads((self.root / "result/round.json").read_text(encoding="utf-8"))
        self.assertEqual(data["round"], "4")
        self.assertEqual(data["card"], "T52")
        self.assertEqual(data["render"]["grid"], "thirds")
        self.assertEqual(data["analysis"]["mode"], "previous_round")
        self.assertTrue((self.root / "result/structure.json").is_file())

    def test_directory_batch_and_matching_previous(self):
        source, previous, output = self.root / "input", self.root / "old", self.root / "result"
        self.make("input/after.png", (40, 80), "gray")
        self.make("input/after-empty.png", (40, 80), "black")
        self.make("input/compare-old.png", (40, 80), "red")
        self.make("old/after.png", (40, 80), "gray")
        self.make("old/after-empty.png", (40, 80), "white")
        self.run_cli("--batch", source, "--ref", self.ref, "--prev", previous, "--out", output)
        self.assertEqual(sorted(p.name for p in output.glob("*.png")), ["ab-after-empty.png", "ab-after.png"])
        data = json.loads((output / "ab-after-empty.json").read_text(encoding="utf-8"))
        self.assertEqual(data["analysis"]["changed_percent"], 100)

    def test_batch_preflight_prevents_partial_results_for_bad_later_job(self):
        manifest = self.root / "manifest.json"
        manifest.write_text(json.dumps({"defaults": {"ref": self.ref.name}, "jobs": [
            {"cand": self.cand.name, "out": "first.png"},
            {"cand": "missing.png", "out": "second.png"}]}), encoding="utf-8")
        self.run_cli("--batch", manifest, success=False)
        self.assertFalse((self.root / "first.png").exists())

    def test_batch_cross_job_input_output_collision(self):
        new_input = self.root / "future.png"
        self.make("future.png", (40, 80), "blue")
        manifest = self.root / "manifest.json"
        manifest.write_text(json.dumps({"defaults": {"ref": self.ref.name}, "jobs": [
            {"cand": self.cand.name, "out": new_input.name},
            {"cand": new_input.name, "out": "second.png"}]}), encoding="utf-8")
        self.run_cli("--batch", manifest, success=False)
        self.assertFalse((self.root / "second.png").exists())

    def test_duplicate_batch_output(self):
        source = self.root / "input"
        self.make("input/same.png", (10, 10), "white")
        self.make("input/same.jpg", (10, 10), "white")
        self.run_cli("--batch", source, "--ref", self.ref, "--out", self.root / "result", success=False)
        self.assertFalse((self.root / "result").exists())

    def test_existing_output_and_input_overwrite_are_refused(self):
        for target in (self.ref, self.cand, self.root / "existing.png"):
            if not target.exists():
                target.write_bytes(b"keep me")
            before = target.read_bytes()
            self.run_cli("--ref", self.ref, "--cand", self.cand, "--out", target, success=False)
            self.assertEqual(target.read_bytes(), before)

    def test_existing_json_prevents_png_creation(self):
        report = self.root / "keep.json"
        report.write_text("keep", encoding="utf-8")
        self.run_cli("--ref", self.ref, "--cand", self.cand, "--out", self.root / "new.png",
                     "--json", report, success=False)
        self.assertFalse((self.root / "new.png").exists())
        self.assertEqual(report.read_text(encoding="utf-8"), "keep")

    def test_invalid_options_bad_images_and_missing_previous(self):
        bad = self.root / "bad.png"
        bad.write_text("not an image", encoding="utf-8")
        for extra in (("--height", "0"), ("--threshold", "255"), ("--columns", "1"),
                      ("--min-area", "0"), ("--prev", self.ref), ("--prev", bad)):
            self.run_cli("--ref", self.ref, "--cand", self.cand, "--out", self.root / "out.png",
                         *extra, success=False)
        self.assertFalse((self.root / "out.png").exists())

    def test_manifest_schema_errors(self):
        for data in ([], {}, {"jobs": []}, {"jobs": ["bad"]}, {"default": {}, "jobs": []},
                     {"defaults": {"typo": 1}, "jobs": []},
                     {"jobs": [{"ref": self.ref.name, "cand": self.cand.name, "out": "x.png", "height": True}]}):
            manifest = self.root / "bad.json"
            manifest.write_text(json.dumps(data), encoding="utf-8")
            self.run_cli("--batch", manifest, success=False)

    def test_long_polish_labels_fit_header(self):
        face = ab_compare.font(18)
        lines = ab_compare.wrap("Łąka_" * 40, face, 200)
        self.assertTrue(all(face.getlength(line) <= 200 for line in lines))
        self.assertEqual("".join(lines), "Łąka_" * 40)


if __name__ == "__main__":
    unittest.main()
