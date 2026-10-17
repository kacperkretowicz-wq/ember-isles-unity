"""Testy ReloadParity (offline). Uruchomienie:
python3 -m unittest discover -s Tools/ReloadParity/tests -v
"""
import json
import sys
import tempfile
import unittest
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))
import compare_png as cp  # noqa: E402
import nunit_results as nr  # noqa: E402

GRASS = (90, 160, 70, 255)


class ComparePngTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def png(self, name, size=(10, 10), edits=()):
        im = Image.new("RGBA", size, GRASS)
        for xy, color in edits:
            im.putpixel(xy, color)
        path = self.root / name
        im.save(path)
        return path

    def test_identical_equal(self):
        r = cp.compare_png(self.png("a.png"), self.png("b.png"), name="saved")
        self.assertTrue(r["equal"])
        self.assertEqual(r["changed_pixels"], 0)
        self.assertIsNone(r["bbox"])
        self.assertTrue(r["within_tolerance"])
        self.assertEqual(r["summary_pl"], "saved: identyczne (0 pikseli różnych)")

    def test_one_pixel_delta_one(self):
        a = self.png("a.png")
        b = self.png("b.png", edits=[((3, 2), (91, 160, 70, 255))])
        exact = cp.compare_png(a, b, name="reload")
        self.assertFalse(exact["within_tolerance"])
        self.assertEqual((exact["changed_pixels"], exact["max_channel_delta"]), (1, 1))
        aa = cp.compare_png(a, b, name="reload", max_pixels=16, max_delta=2)
        self.assertTrue(aa["within_tolerance"])
        self.assertTrue(aa["summary_pl"].startswith("reload: 1 piksel różny, Δ1"), aa["summary_pl"])
        self.assertIn("w tolerancji", aa["summary_pl"])

    def test_bbox_and_regions(self):
        b = self.png("b.png", edits=[((1, 4), (0, 0, 0, 255)), ((3, 2), (0, 0, 0, 255))])
        r = cp.compare_png(self.png("a.png"), b)
        self.assertEqual(r["bbox"], [1, 2, 4, 5])
        self.assertEqual(r["changed_pixels"], 2)
        self.assertEqual(r["max_channel_delta"], 160)
        self.assertEqual(len(r["regions"]), 2)

    def test_alpha_counts(self):
        b = self.png("b.png", edits=[((0, 0), (90, 160, 70, 250))])
        r = cp.compare_png(self.png("a.png"), b)
        self.assertEqual(r["max_channel_delta"], 5)

    def test_count_threshold(self):
        b = self.png("b.png", edits=[((0, 0), (98, 160, 70, 255))])
        r = cp.compare_png(self.png("a.png"), b, max_delta=8, count_threshold=8)
        self.assertEqual(r["changed_pixels"], 0)
        self.assertFalse(r["equal"])
        self.assertTrue(r["within_tolerance"])

    def test_size_mismatch(self):
        with self.assertRaises(ValueError):
            cp.compare_png(self.png("a.png"), self.png("b.png", size=(11, 10)))

    def test_plural(self):
        self.assertEqual([cp.pixels_pl(n) for n in (1, 2, 5, 12, 22, 112000)],
                         ["1 piksel", "2 piksele", "5 pikseli", "12 pikseli", "22 piksele", "112000 pikseli"])

    def test_cli_pairs_expect_and_diff(self):
        base = self.png("telefon.png")
        saved = self.png("telefon-saved.png")
        reload = self.png("telefon-reload.png", edits=[((5, 5), (91, 160, 70, 255))])
        expect = self.root / "reload-pixels.json"
        expect.write_text(json.dumps({
            "saved": {"equal": True, "changed_pixels": 0, "max_channel_delta": 0, "within_tolerance": True},
            "reload": {"equal": False, "changed_pixels": 1, "max_channel_delta": 1, "within_tolerance": True}}))
        out = self.root / "wynik.json"
        rc = cp.main(["--base", str(base), "--pair", f"saved={saved}", "--pair", f"reload={reload}",
                      "--aa", "--expect", str(expect), "--out-json", str(out), "--diff-dir", str(self.root / "d")])
        self.assertEqual(rc, 0)
        report = json.loads(out.read_text())
        self.assertTrue(report["pass"])
        self.assertEqual(report["expected_mismatches"], [])
        self.assertTrue((self.root / "d" / "roznice-reload.png").exists())
        self.assertFalse((self.root / "d" / "roznice-saved.png").exists())
        # 0/0 → reload poza tolerancją i niezgodny z oczekiwaniem within_tolerance=True
        rc = cp.main(["--base", str(base), "--pair", f"reload={reload}", "--expect", str(expect)])
        self.assertEqual(rc, 1)

    def test_diff_map_marks_red(self):
        a = Image.new("RGBA", (3, 3), GRASS)
        b = a.copy()
        b.putpixel((1, 1), (91, 160, 70, 255))
        m = cp.diff_map(a, b)
        self.assertGreaterEqual(m.getpixel((1, 1))[0], 96)
        self.assertEqual(m.getpixel((1, 1))[1], 0)
        r, g, _ = m.getpixel((0, 0))
        self.assertEqual(r, g)

    def test_cli_errors(self):
        self.assertEqual(cp.main([]), 2)
        self.assertEqual(cp.main([str(self.root / "brak.png"), str(self.root / "brak2.png")]), 2)


NUNIT = """<?xml version="1.0" encoding="utf-8"?>
<test-run id="2" testcasecount="{total}" result="Passed" total="{total}" passed="{passed}" failed="{failed}" inconclusive="{inc}" skipped="{skipped}" duration="1.0">
  <test-suite type="Assembly" name="T.dll">
{cases}
  </test-suite>
</test-run>
"""


def nunit(path: Path, passed=0, failed=0, skipped=0, inc=0):
    cases = []
    for i in range(passed):
        cases.append(f'<test-case id="p{i}" name="P{i}" fullname="T.P{i}" result="Passed"/>')
    for i in range(failed):
        cases.append(f'<test-case id="f{i}" name="F{i}" fullname="T.F{i}" result="Failed"><failure><message>zle</message></failure></test-case>')
    for i in range(skipped):
        cases.append(f'<test-case id="s{i}" name="S{i}" fullname="T.S{i}" result="Skipped" label="Ignored"/>')
    for i in range(inc):
        cases.append(f'<test-case id="i{i}" name="I{i}" fullname="T.I{i}" result="Inconclusive"/>')
    path.write_text(NUNIT.format(total=passed + failed + skipped + inc, passed=passed, failed=failed,
                                 skipped=skipped, inc=inc, cases="\n".join(cases)))
    return path


class NunitResultsTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def test_w1_case_143_pass_2_skipped_is_pass(self):
        r = nr.evaluate(nunit(self.root / "r.xml", passed=143, skipped=2))
        self.assertEqual((r["passed"], r["failed"], r["skipped"], r["inconclusive"]), (143, 0, 2, 0))
        self.assertTrue(r["pass"])
        self.assertEqual(r["skipped_tests"], ["T.S0", "T.S1"])
        self.assertIn("143 PASS / 0 FAIL / 2 pominięte → PASS", r["summary_pl"])

    def test_strict_skipped_fails(self):
        x = nunit(self.root / "r.xml", passed=3, skipped=1)
        self.assertFalse(nr.evaluate(x, strict_skipped=True)["pass"])
        self.assertEqual(nr.main([str(x), "--strict-skipped"]), 1)
        self.assertEqual(nr.main([str(x)]), 0)

    def test_failed_and_inconclusive_fail(self):
        self.assertFalse(nr.evaluate(nunit(self.root / "f.xml", passed=3, failed=1))["pass"])
        self.assertFalse(nr.evaluate(nunit(self.root / "i.xml", passed=3, inc=1))["pass"])

    def test_zero_tests_fail(self):
        self.assertFalse(nr.evaluate(nunit(self.root / "z.xml"))["pass"])

    def test_json_and_broken(self):
        x = nunit(self.root / "r.xml", passed=2)
        out = self.root / "o.json"
        self.assertEqual(nr.main([str(x), "--json", str(out)]), 0)
        self.assertEqual(json.loads(out.read_text())["verdict"], "PASS")
        broken = self.root / "b.xml"
        broken.write_text("<test-run total=")
        self.assertEqual(nr.main([str(broken)]), 2)


if __name__ == "__main__":
    unittest.main()
