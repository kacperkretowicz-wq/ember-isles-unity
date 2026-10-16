"""Testy sterowania pętlą na plikach tymczasowych, bez Unity i Codexa."""
import json
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from Tools.AutoFixLoop import loop
from Tools.AutoFixLoop.reports import finding


def failures(count):
    return [finding("SceneLogicLint", "podparcie", "Brak podparcia.",
                    f"obiekt-{i}", [i, 2]) for i in range(count)]


class AutoFixLoopTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.repo = Path(self.temporary.name) / "repo"
        self.repo.mkdir()
        self.plan = self.repo / "plan.json"
        self.registry = self.repo / "registry.json"
        self.plan.write_bytes(b'{"wersja": 0}\n')
        self.registry.write_bytes(b'{"asset": "original"}\n')
        self.map_dir = self.repo / "mapa-v3"
        self.map_dir.mkdir()
        self.map_file = self.map_dir / "mapa.json"
        self.map_file.write_bytes(b'{"zatwierdzona": true}\n')
        self.scene = self.repo / "chroniona.unity"
        self.scene.write_bytes(b"production-scene-do-not-change\n")
        self.original_allowed = loop.snapshot([self.plan, self.registry])
        self.original_protected = loop.protected_hashes([self.map_dir, self.scene])
        self.config = loop.LoopConfig(self.repo, [self.plan, self.registry],
                                      [self.map_dir, self.scene],
                                      self.repo / "evidence", self.repo / "review")
        self.backend = mock.Mock(spec=["lint", "render_and_check"])
        self.backend.lint.return_value = []
        self.backend.render_and_check.return_value = []
        self.repair = mock.Mock(spec=["apply"])
        self.edit_count = 0

        def edit(_round_dir, _findings):
            self.edit_count += 1
            self.plan.write_text(json.dumps({"wersja": self.edit_count}), encoding="utf-8")
            self.registry.write_text(json.dumps({"asset": self.edit_count}), encoding="utf-8")
            return True

        self.repair.apply.side_effect = edit

    def run_loop(self):
        # Nie dopuść przypadkowego uruchomienia narzędzi z testu jednostkowego.
        with mock.patch("subprocess.run", side_effect=AssertionError("Niedozwolony proces w teście")):
            return loop.run(self.config, self.backend, self.repair)

    def read_json(self, relative):
        return json.loads((self.config.output / relative).read_text(encoding="utf-8"))

    def assert_protected_unchanged(self):
        self.assertEqual(self.original_protected,
                         loop.protected_hashes(self.config.protected))

    def test_zero_fail_requires_render_and_stops_without_repair(self):
        warning = finding("SceneLogicLint", "uwaga", "Uwaga diagnostyczna.", status="WARN")
        self.backend.lint.return_value = [warning]
        result = self.run_loop()
        self.assertEqual(result["status"], "0 FAIL")
        self.assertEqual(result["fail"], 0)
        self.assertEqual(result["rundy"], [{"runda": 1, "fail": 0, "przyjeta": True}])
        self.backend.lint.assert_called_once_with(self.config.output / "r1")
        self.backend.render_and_check.assert_called_once_with(self.config.output / "r1")
        self.repair.apply.assert_not_called()
        self.assertEqual(self.read_json("r1/bledy.json")["bledy"], [warning])
        self.assertEqual(self.read_json("wynik.json"), result)
        self.assert_protected_unchanged()

    def test_lint_fail_skips_unity_and_goes_directly_to_codex(self):
        initial = failures(2)
        self.backend.lint.side_effect = [initial, []]
        result = self.run_loop()
        self.assertEqual(result["status"], "0 FAIL")
        self.backend.render_and_check.assert_called_once_with(self.config.output / "r2")
        self.repair.apply.assert_called_once_with(self.config.output / "r1", initial)
        self.assertEqual(self.read_json("r1/bledy.json")["bledy"], initial)

    def test_at_most_three_rounds_and_two_repairs(self):
        self.backend.lint.side_effect = [failures(3), failures(2), failures(1)]
        result = self.run_loop()
        self.assertEqual(result["status"], "utknęło")
        self.assertEqual(result["fail"], 1)
        self.assertEqual([r["fail"] for r in result["rundy"]], [3, 2, 1])
        self.assertEqual(self.backend.lint.call_count, 3)
        self.assertEqual(self.repair.apply.call_count, 2)
        self.backend.render_and_check.assert_not_called()
        self.assertFalse((self.config.output / "r4").exists())
        self.assert_protected_unchanged()

    def test_stops_early_after_successful_image_checks(self):
        self.backend.lint.side_effect = [[], []]
        self.backend.render_and_check.side_effect = [failures(1), []]
        result = self.run_loop()
        self.assertEqual(result["status"], "0 FAIL")
        self.assertEqual(len(result["rundy"]), 2)
        self.assertEqual(self.repair.apply.call_count, 1)
        self.assertFalse((self.config.output / "r3").exists())

    def test_single_round_limit_never_requests_unverifiable_repair(self):
        self.config.max_rounds = 1
        self.backend.lint.return_value = failures(1)
        self.assertEqual(self.run_loop()["status"], "utknęło")
        self.repair.apply.assert_not_called()

    def test_unchanged_repair_stops_for_lack_of_progress(self):
        self.backend.lint.return_value = failures(2)
        self.repair.apply.side_effect = None
        self.repair.apply.return_value = False
        result = self.run_loop()
        self.assertEqual(result["status"], "utknęło")
        self.assertIn("brak dalszego postępu", result["powod"])
        self.backend.lint.assert_called_once()
        self.repair.apply.assert_called_once()
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)

    def test_regression_restores_plan_and_registry_without_git_and_keeps_rejected_bytes(self):
        self.backend.lint.side_effect = [failures(1), failures(3)]
        result = self.run_loop()
        self.assertEqual(result["status"], "utknęło")
        self.assertIn("Regresja", result["powod"])
        self.assertEqual(result["fail"], 1)
        self.assertFalse(result["rundy"][-1]["przyjeta"])
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)
        rejected = self.config.output / "r2" / "odrzucone"
        self.assertEqual(json.loads((rejected / "0-plan.json").read_text()), {"wersja": 1})
        self.assertEqual(json.loads((rejected / "1-registry.json").read_text()), {"asset": 1})
        self.assertEqual(self.read_json("r2/bledy.json")["fail"], 3)
        self.assert_protected_unchanged()

    def test_regression_rolls_back_only_latest_repair(self):
        self.backend.lint.side_effect = [failures(3), failures(2), failures(4)]
        result = self.run_loop()
        self.assertEqual(result["fail"], 2)
        self.assertEqual(json.loads(self.plan.read_text()), {"wersja": 1})
        self.assertEqual(json.loads(self.registry.read_text()), {"asset": 1})
        self.assertEqual(json.loads((self.config.output / "r3/odrzucone/0-plan.json").read_text()),
                         {"wersja": 2})

    def test_every_completed_round_has_matching_before_and_after_hashes(self):
        self.backend.lint.side_effect = [failures(2), failures(1), []]
        self.run_loop()
        for prefix in ("", "r1/", "r2/", "r3/"):
            with self.subTest(prefix=prefix):
                self.assertEqual(self.read_json(prefix + "hash-przed.json"), self.original_protected)
                self.assertEqual(self.read_json(prefix + "hash-po.json"), self.original_protected)
        for n in range(1, 4):
            self.assertEqual((self.config.output / f"r{n}/raport.md").read_bytes(),
                             (self.config.review / f"r{n}.md").read_bytes())

    def test_guard_checks_protected_files_around_each_backend_stage(self):
        seen = []
        actual = loop.protected_hashes

        def hashes(paths):
            seen.append("hash")
            return actual(paths)

        def lint(_round_dir):
            seen.append("lint")
            return []

        def render(_round_dir):
            seen.append("render")
            return failures(1)

        def repair(_round_dir, _findings):
            seen.append("repair")
            return False

        self.backend.lint.side_effect = lint
        self.backend.render_and_check.side_effect = render
        self.repair.apply.side_effect = repair
        with mock.patch.object(loop, "protected_hashes", side_effect=hashes):
            self.run_loop()
        for stage in ("lint", "render", "repair"):
            index = seen.index(stage)
            self.assertEqual(seen[index - 1], "hash", seen)
            self.assertEqual(seen[index + 1], "hash", seen)

    def test_guard_aborts_after_lint_mutation_and_never_restores_v3(self):
        def mutate(_round_dir):
            self.map_file.write_bytes(b"unexpected external map mutation")
            return []
        self.backend.lint.side_effect = mutate
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertIn("mapa v3", result["powod"])
        self.backend.render_and_check.assert_not_called()
        self.repair.apply.assert_not_called()
        self.assertEqual(self.map_file.read_bytes(), b"unexpected external map mutation")

    def test_guard_aborts_after_render_changes_protected_scene(self):
        def mutate(_round_dir):
            self.scene.write_bytes(b"unexpected external scene mutation")
            return []
        self.backend.render_and_check.side_effect = mutate
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.repair.apply.assert_not_called()
        self.assertEqual(self.scene.read_bytes(), b"unexpected external scene mutation")

    def test_guard_after_repair_restores_only_allowed_files(self):
        self.backend.lint.return_value = failures(1)

        def mutate(_round_dir, _findings):
            self.plan.write_bytes(b"changed-plan")
            self.registry.write_bytes(b"changed-registry")
            self.map_file.write_bytes(b"unauthorized-map-change")
            return True

        self.repair.apply.side_effect = mutate
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)
        self.assertEqual(self.map_file.read_bytes(), b"unauthorized-map-change")
        self.assertEqual(self.backend.lint.call_count, 1)

    def test_deleted_protected_file_fails_closed(self):
        def remove(_round_dir):
            self.scene.unlink()
            return []
        self.backend.lint.side_effect = remove
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertIn("nie można potwierdzić hash", result["powod"])
        self.assertFalse(self.scene.exists())

    def test_tool_exception_never_leaks_sensitive_exception_text(self):
        self.backend.render_and_check.side_effect = RuntimeError("SECRET_VALUE_DO_NOT_LOG")
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        for path in self.config.output.rglob("*"):
            if path.is_file():
                self.assertNotIn("SECRET_VALUE_DO_NOT_LOG", path.read_text(encoding="utf-8"))
        self.repair.apply.assert_not_called()
        self.assert_protected_unchanged()

    def test_repair_exception_rolls_back_partial_changes_and_keeps_evidence(self):
        self.backend.lint.return_value = failures(1)

        def crash(_round_dir, _findings):
            self.plan.write_bytes(b"half-written-plan")
            self.registry.write_bytes(b"half-written-registry")
            raise RuntimeError("secret failure details")

        self.repair.apply.side_effect = crash
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)
        self.assertEqual((self.config.output / "r1/odrzucone/0-plan.json").read_bytes(),
                         b"half-written-plan")
        self.assert_protected_unchanged()

    def test_failed_validation_of_pending_repair_restores_previous_state(self):
        self.backend.lint.side_effect = [failures(1), RuntimeError("lint crashed")]
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)
        self.assertTrue((self.config.output / "r2/odrzucone/0-plan.json").exists())

    def test_repair_deleting_allowed_file_is_rolled_back(self):
        self.backend.lint.return_value = failures(1)

        def crash(_round_dir, _findings):
            self.plan.unlink()
            self.registry.write_bytes(b"partial-registry")
            raise RuntimeError("repair deleted file")

        self.repair.apply.side_effect = crash
        result = self.run_loop()
        self.assertEqual(result["status"], "przerwano")
        self.assertEqual(loop.snapshot(self.config.allowed), self.original_allowed)
        self.assertEqual((self.config.output / "r1/odrzucone/1-registry.json").read_bytes(),
                         b"partial-registry")

    def test_invalid_round_limits_do_not_start_backend(self):
        for value in (0, -1, 4, 100):
            with self.subTest(value=value):
                self.config.max_rounds = value
                with self.assertRaises(loop.LoopError):
                    self.run_loop()
        self.backend.lint.assert_not_called()
        self.assertFalse(self.config.output.exists())

    def test_existing_output_is_rejected_without_overwriting_evidence(self):
        self.config.output.mkdir()
        marker = self.config.output / "wynik.json"
        marker.write_bytes(b"old evidence")
        with self.assertRaises(loop.LoopError):
            self.run_loop()
        self.assertEqual(marker.read_bytes(), b"old evidence")
        self.backend.lint.assert_not_called()

    def test_missing_or_symlinked_allowed_files_are_rejected(self):
        missing = self.repo / "missing.json"
        symbolic = self.repo / "symbolic.json"
        symbolic.symlink_to(self.plan)
        for files in ([], [missing], [symbolic]):
            with self.subTest(files=files):
                self.config.allowed = files
                with self.assertRaises(loop.LoopError):
                    self.run_loop()
        self.backend.lint.assert_not_called()

    def test_allowed_files_cannot_overlap_protected_map_or_scene(self):
        for path in (self.map_file, self.scene):
            with self.subTest(path=path):
                self.config.allowed = [self.plan, path]
                with self.assertRaises(loop.LoopError):
                    self.run_loop()
        self.backend.lint.assert_not_called()
        self.assert_protected_unchanged()

    def test_protected_hashes_require_nonempty_real_files(self):
        empty = self.repo / "empty"
        empty.mkdir()
        symbolic = self.repo / "map-link"
        symbolic.symlink_to(self.map_dir, target_is_directory=True)
        for paths in ([], [empty], [self.repo / "missing"], [symbolic]):
            with self.subTest(paths=paths):
                with self.assertRaises(loop.LoopError):
                    loop.protected_hashes(paths)
        (self.map_dir / "link").symlink_to(self.scene)
        with self.assertRaises(loop.LoopError):
            loop.protected_hashes([self.map_dir])

    def test_status_is_appended_and_preserves_existing_pr_link(self):
        self.config.review.mkdir()
        status = self.config.review / "STATUS.md"
        status.write_text("PR: https://example.test/pr\n")
        self.run_loop()
        text = status.read_text()
        self.assertIn("PR: https://example.test/pr", text)
        self.assertIn("Wynik: 0 FAIL", text)

    def test_final_list_refers_to_accepted_state_after_rollback(self):
        self.backend.lint.side_effect = [failures(2), failures(3)]
        result = self.run_loop()
        self.assertEqual(result["status"], "utknęło")
        self.assertEqual(len(self.read_json("bledy.json")["bledy"]), 2)
        self.assertEqual(len(self.read_json("r2/bledy.json")["bledy"]), 3)
        self.assertIn("kafelek", (self.config.output / "wynik.md").read_text())

    def test_review_cannot_be_inside_protected_directory(self):
        self.config.review = self.map_dir / "review"
        with self.assertRaises(loop.LoopError):
            self.run_loop()
        self.assert_protected_unchanged()


if __name__ == "__main__":
    unittest.main()
