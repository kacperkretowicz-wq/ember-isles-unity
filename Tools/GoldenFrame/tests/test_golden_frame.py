import json
import sys
import tempfile
import unittest
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))
import golden_frame as gf  # noqa: E402


def solid(path: Path, color, size=(32, 32)):
    Image.new("RGB", size, color).save(path)


class GoldenFrameTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
        self.rejestr = self.root / "rejestr.json"
        self.katalog = self.root / "wzorce"

    def tearDown(self):
        self.tmp.cleanup()

    def test_identical_pass(self):
        a = self.root / "a.png"
        b = self.root / "b.png"
        solid(a, (10, 20, 30))
        solid(b, (10, 20, 30))
        report = gf.compare_images(a, b, wzorzec_id="t")
        self.assertTrue(report["pass"])
        self.assertEqual(report["meanDifference"], 0.0)

    def test_large_diff_fail(self):
        a = self.root / "a.png"
        b = self.root / "b.png"
        solid(a, (200, 0, 0))
        solid(b, (0, 0, 200))
        report = gf.compare_images(a, b, max_mean=12.0, fail_frac=0.05)
        self.assertFalse(report["pass"])
        self.assertGreater(report["meanDifference"], 12.0)

    def test_size_mismatch(self):
        a = self.root / "a.png"
        b = self.root / "b.png"
        solid(a, (1, 1, 1), (16, 16))
        solid(b, (1, 1, 1), (32, 16))
        report = gf.compare_images(a, b)
        self.assertFalse(report["pass"])
        self.assertIn("error", report)

    def test_register_approve_compare_flow(self):
        src = self.root / "shot.png"
        ideal = self.root / "ideal.png"
        solid(src, (80, 120, 60))
        solid(ideal, (80, 120, 60))
        rc = gf.main(["--rejestr", str(self.rejestr), "register", "--id", "w1", "--zrodlo", str(src)])
        self.assertEqual(rc, 0)
        rc = gf.main([
            "--rejestr", str(self.rejestr), "approve", "--id", "w1",
            "--idealny", str(ideal), "--katalog", str(self.katalog),
        ])
        self.assertEqual(rc, 0)
        data = json.loads(self.rejestr.read_text())
        self.assertEqual(data["wzorce"][0]["status"], "zatwierdzony")
        out = self.root / "out"
        cand = self.root / "cand.png"
        solid(cand, (80, 120, 60))
        rc = gf.main([
            "--rejestr", str(self.rejestr), "compare", "--id", "w1",
            "--kandydat", str(cand), "--out", str(out),
        ])
        self.assertEqual(rc, 0)
        self.assertTrue((out / "w1.goldenframe.json").exists())
        self.assertTrue((out / "w1.goldenframe.png").exists())

    def test_compare_rejects_pending(self):
        src = self.root / "shot.png"
        solid(src, (1, 2, 3))
        gf.main(["--rejestr", str(self.rejestr), "register", "--id", "p", "--zrodlo", str(src)])
        rc = gf.main([
            "--rejestr", str(self.rejestr), "compare", "--id", "p",
            "--kandydat", str(src), "--out", str(self.root / "o"),
        ])
        self.assertEqual(rc, 2)

    def test_prompt_contains_path(self):
        src = self.root / "shot.png"
        solid(src, (1, 2, 3))
        gf.main(["--rejestr", str(self.rejestr), "register", "--id", "p", "--zrodlo", str(src)])
        out = self.root / "prompt.md"
        rc = gf.main(["--rejestr", str(self.rejestr), "prompt", "--id", "p", "--out", str(out)])
        self.assertEqual(rc, 0)
        text = out.read_text()
        self.assertIn(str(src.resolve()), text)
        self.assertIn("bez beczek", text)

    def test_list_empty(self):
        rc = gf.main(["--rejestr", str(self.rejestr), "list"])
        self.assertEqual(rc, 0)

    def test_small_tolerance(self):
        a = self.root / "a.png"
        b = self.root / "b.png"
        solid(a, (100, 100, 100))
        solid(b, (105, 100, 100))
        report = gf.compare_images(a, b, max_mean=12.0)
        self.assertTrue(report["pass"])


if __name__ == "__main__":
    unittest.main()
