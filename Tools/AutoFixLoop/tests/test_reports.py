"""Raporty muszą zawierać pełne dowody i nie zgadywać brakujących pikseli."""
import copy
import json
import re
import tempfile
import unittest
from pathlib import Path

from Tools.AutoFixLoop import reports


class ReportTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.directory = Path(self.temporary.name)
        self.plan = {"layout_ogrodu": {"obiekty": [
            {"id": "stragan", "stopy": [7, 12]},
            {"id": "brama", "wejscie": [2, 3]},
            {"id": "ławka", "podejscie": [4, 5]},
            {"id": "kamień", "x": 6, "y": 7},
        ]}}
        self.frame = {"id": "start", "height": 1000,
                      "mapping": {"origin": [200, 100],
                                  "axisX": [20, 10], "axisY": [-10, 10]}}

    def manifest(self):
        frames = []
        for frame_id in ("start", "overview"):
            image = frame_id + ".png"
            report = frame_id + ".json"
            (self.directory / image).write_bytes(b"render-evidence")
            reports.write_json(self.directory / report, {
                "pass": True, "findings": [{"id": "stragan", "rule": "support", "pass": True}]})
            frame = copy.deepcopy(self.frame)
            frame.update(id=frame_id, image=image, renderCheck=report)
            frames.append(frame)
        checks = []
        for tool in ("ShadowContact", "DepthRule", "ZoomSheet"):
            name = tool + ".json"
            reports.write_json(self.directory / name, {"status": "PASS"})
            checks.append({"tool": tool, "status": "PASS", "report": name})
        return {"schema": 1, "frames": frames, "checks": checks}

    def test_polish_report_limits_list_to_fifteen_and_preserves_total_count(self):
        findings = [reports.finding("ShadowContact", f"cień-{i}", "Brak cienia kontaktowego.",
                                   "stragan", [7, 12], [412, 630]) for i in range(18)]
        findings.append(reports.finding("SceneLogicLint", "uwaga", "Tylko ostrzeżenie.", status="WARN"))
        text = reports.markdown(2, findings)
        self.assertIn("runda 2", text)
        self.assertIn("FAIL: 18", text)
        self.assertEqual(len(re.findall(r"^\d+\. ", text, re.MULTILINE)), 15)
        self.assertIn("kafelek (7, 12); piksel x=412 y=630", text)
        self.assertIn("Pozostałe 3 błędów są w bledy.json", text)
        self.assertNotIn("Tylko ostrzeżenie", text)
        reports.write_json(self.directory / "bledy.json", {"bledy": findings})
        self.assertEqual(json.loads((self.directory / "bledy.json").read_text()), {"bledy": findings})

    def test_zero_fail_report_keeps_human_review_required(self):
        self.assertIn("0 FAIL — kadry wymagają oceny właściciela i recenzentów", reports.markdown(1, []))

    def test_missing_location_is_explicit_and_never_invented(self):
        text = reports.markdown(1, [reports.finding("SceneLogicLint", "droga", "Brak drogi.")])
        self.assertIn("kafelek brak danych", text)
        self.assertIn("piksel brak renderu lub lokalizacji", text)
        self.assertNotIn("x=0", text)

    def test_lint_uses_rule_coordinates_before_object_anchor_without_pixel(self):
        raw = {"1": [{"regula": "przejście", "opis": "Brak przejścia.",
                      "obiekt": "stragan", "xy": [8, 9], "poziom": "BŁĄD"}]}
        finding = reports.lint_findings(raw, self.plan)[0]
        self.assertEqual(finding["kafelek"], [8, 9])
        self.assertIsNone(finding["piksel"])
        self.assertEqual(finding["status"], "FAIL")
        self.assertEqual(finding["etap"], 1)
        self.assertIn("lint poprzedza Unity", finding["uwaga_piksel"])

    def test_lint_coordinate_fallback_covers_all_supported_anchors_and_warning(self):
        entries = [{"regula": "położenie", "opis": "Sprawdź położenie.",
                    "obiekt": obj, "poziom": "OSTRZEŻENIE"}
                   for obj in ("stragan", "brama", "ławka", "kamień", "nieznany")]
        findings = reports.lint_findings({"2": entries}, self.plan)
        self.assertEqual([f["kafelek"] for f in findings], [[7, 12], [2, 3], [4, 5], [6, 7], None])
        self.assertTrue(all(f["status"] == "WARN" and f["piksel"] is None for f in findings))

    def test_invalid_coordinates_fall_back_to_object_anchor(self):
        for tile in ([1], [1, 2, 3], ["1", 2], [float("nan"), 2], [float("inf"), 2]):
            with self.subTest(tile=tile):
                self.assertEqual(reports.location(self.plan, "stragan", tile), ([7, 12], None))

    def test_image_coordinates_are_top_left_and_use_both_grid_axes(self):
        tile, pixel = reports.location(self.plan, "stragan", frame=self.frame)
        self.assertEqual(tile, [7, 12])
        # Unity: (200+20*7-10*12, 100+10*7+10*12) = (220,290).
        # PNG od góry: height - 1 - y = 709.
        self.assertEqual(pixel, [220, 709])
        self.assertEqual(reports.location({}, None, [0, 0], self.frame), ([0, 0], [200, 899]))

    def test_complete_passing_manifest_returns_no_failures(self):
        self.assertEqual(reports.batch_findings(self.manifest(), self.plan, self.directory), [])

    def test_measured_render_location_overrides_object_anchor(self):
        batch = self.manifest()
        reports.write_json(self.directory / "start.json", {
            "pass": False, "findings": [{"id": "stragan", "rule": "ground", "pass": False,
                "tile": [8, 9], "pixel": [412, 630], "message": "Brak podparcia.", "location": "pomiar"}]})
        item = reports.batch_findings(batch, self.plan, self.directory)[0]
        self.assertEqual((item["kafelek"], item["piksel"]), ([8, 9], [412, 630]))
        self.assertIn("pomiar", reports.markdown(1, [item]))

    def test_render_failure_is_localized_and_preserves_value(self):
        batch = self.manifest()
        reports.write_json(self.directory / "start.json", {
            "pass": False, "findings": [{"id": "stragan", "rule": "shadow", "pass": False, "value": 0.12}]})
        findings = reports.batch_findings(batch, self.plan, self.directory)
        self.assertEqual(len(findings), 1)
        self.assertEqual(findings[0]["zrodlo"], "RenderCheck")
        self.assertEqual(findings[0]["kafelek"], [7, 12])
        self.assertEqual(findings[0]["piksel"], [220, 709])
        self.assertEqual(findings[0]["wartosc"], 0.12)
        self.assertIn("cień kontaktowy", findings[0]["opis"])

    def test_auxiliary_failures_keep_explicit_pixel_and_object(self):
        batch = self.manifest()
        batch["checks"][0].update(status="FAIL", object="stragan", rule="brak_cienia",
                                  message="Brak cienia pod straganem.", tile=[7, 12],
                                  pixel=[412, 630], frame="start")
        findings = reports.batch_findings(batch, self.plan, self.directory)
        self.assertEqual(len(findings), 1)
        self.assertEqual(findings[0]["piksel"], [412, 630])
        self.assertEqual(findings[0]["kafelek"], [7, 12])
        self.assertEqual(findings[0]["kadr"], "start")
        self.assertEqual(findings[0]["opis"], "Brak cienia pod straganem.")

    def test_auxiliary_failure_maps_tile_to_pixel_using_its_frame(self):
        batch = self.manifest()
        batch["checks"][1].update(status="FAIL", object="stragan", frame="start")
        finding = reports.batch_findings(batch, self.plan, self.directory)[0]
        self.assertEqual(finding["kafelek"], [7, 12])
        self.assertEqual(finding["piksel"], [220, 709])

    def test_missing_required_frame_never_passes(self):
        batch = self.manifest()
        for frame in ("start", "overview"):
            with self.subTest(frame=frame):
                incomplete = copy.deepcopy(batch)
                incomplete["frames"] = [f for f in incomplete["frames"] if f["id"] != frame]
                with self.assertRaises(ValueError):
                    reports.batch_findings(incomplete, self.plan, self.directory)

    def test_each_required_image_tool_must_supply_a_check(self):
        batch = self.manifest()
        for tool in ("ShadowContact", "DepthRule", "ZoomSheet"):
            with self.subTest(tool=tool):
                incomplete = copy.deepcopy(batch)
                incomplete["checks"] = [c for c in incomplete["checks"] if c["tool"] != tool]
                with self.assertRaises(ValueError):
                    reports.batch_findings(incomplete, self.plan, self.directory)

    def test_missing_images_render_reports_or_check_artifacts_never_pass(self):
        batch = self.manifest()
        for name in ("start.png", "overview.png", "start.json", "ShadowContact.json", "DepthRule.json", "ZoomSheet.json"):
            with self.subTest(name=name):
                path = self.directory / name
                original = path.read_bytes()
                path.unlink()
                with self.assertRaises(ValueError):
                    reports.batch_findings(batch, self.plan, self.directory)
                path.write_bytes(original)

    def test_empty_frame_image_never_passes(self):
        batch = self.manifest()
        (self.directory / "start.png").write_bytes(b"")
        with self.assertRaises(ValueError):
            reports.batch_findings(batch, self.plan, self.directory)

    def test_invalid_or_contradictory_render_result_never_passes(self):
        batch = self.manifest()
        for report in ({}, {"pass": True, "findings": []},
                       {"pass": "true", "findings": [{"pass": True}]},
                       {"pass": True, "findings": [{"pass": 1}]},
                       {"pass": True, "findings": [{"pass": False}]},
                       {"pass": False, "findings": [{"pass": True}]}):
            with self.subTest(report=report):
                reports.write_json(self.directory / "start.json", report)
                with self.assertRaises(ValueError):
                    reports.batch_findings(batch, self.plan, self.directory)

    def test_invalid_tool_status_or_pass_without_report_never_passes(self):
        batch = self.manifest()
        for check in ({"tool": "DepthRule", "status": "SKIP", "report": "DepthRule.json"},
                      {"tool": "DepthRule", "status": "PASS"}):
            with self.subTest(check=check):
                invalid = copy.deepcopy(batch)
                invalid["checks"][1] = check
                with self.assertRaises(ValueError):
                    reports.batch_findings(invalid, self.plan, self.directory)

    def test_artifacts_cannot_escape_evidence_directory_by_path_or_symlink(self):
        outside = self.directory.parent / (self.directory.name + "-outside.json")
        outside.write_bytes(b"external evidence")
        self.addCleanup(outside.unlink)
        (self.directory / "link.json").symlink_to(outside)
        for name in (outside, "../" + outside.name, "link.json", "missing.json", "."):
            with self.subTest(name=name):
                with self.assertRaises(ValueError):
                    reports.artifact(self.directory, name)


if __name__ == "__main__":
    unittest.main()
