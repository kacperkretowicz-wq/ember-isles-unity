"""Offline safety tests for the Codex subprocess boundary."""

import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
from unittest.mock import patch


MODULE = Path(__file__).resolve().parents[1] / "repair.py"
SPEC = importlib.util.spec_from_file_location("autofix_repair", MODULE)
repair = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(repair)


class RepairTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="autofix-repair-test-")
        self.root = Path(self.temporary.name)
        self.repo = self.root / "repo"
        self.repo.mkdir()
        self.allowed = [Path("Docs/Plan/scene.plan.json"), Path("Docs/Registry/objects.json")]
        for path in self.allowed:
            target = self.repo / path
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text('{"value": 1}\n', encoding="utf-8")
        self.round = self.root / "r1"
        self.findings = [{"rule": "cień", "object": "stragan", "tile": [7, 12],
                          "pixel": [412, 630], "message": "Brak cienia pod straganem"}]
        self.workspaces = []
        self.calls = []

    def tearDown(self):
        # Test fixtures are temporary copies. Production deliberately retains the workspace.
        for workspace in self.workspaces:
            shutil.rmtree(workspace, ignore_errors=True)
        self.temporary.cleanup()

    def runner(self, action=None, returncode=0):
        def run(command, **options):
            workspace = Path(command[command.index("-C") + 1])
            self.workspaces.append(workspace)
            self.calls.append((command, options))
            if action:
                action(workspace)
            return subprocess.CompletedProcess(command, returncode,
                                                stdout="SUROWY SEKRET stdout", stderr="SUROWY SEKRET stderr")
        return run

    def adapter(self, runner=None, allowed=None, **kwargs):
        return repair.CodexRepair(self.repo, self.allowed if allowed is None else allowed,
                                  runner=runner or self.runner(), **kwargs)

    def read(self, index=0):
        return (self.repo / self.allowed[index]).read_bytes()

    def update(self, workspace, index=0, value=2):
        (workspace / self.allowed[index]).write_text(json.dumps({"value": value}) + "\n", encoding="utf-8")

    def assert_unchanged(self):
        for index in range(2):
            self.assertEqual(self.read(index), b'{"value": 1}\n')

    def test_real_command_uses_isolated_copies_and_discards_process_output(self):
        (self.round / "renders").mkdir(parents=True)
        (self.round / "renders" / "start.png").write_bytes(b"example image")
        adapter = self.adapter(self.runner(self.update), timeout=45)
        self.assertTrue(adapter.apply(self.round, self.findings))
        command, options = self.calls[0]
        workspace = self.workspaces[0]
        self.assertEqual(command, ["codex", "exec", "-C", str(workspace), "-s", "workspace-write",
                                   "--ignore-user-config", "-c", "sandbox_workspace_write.exclude_slash_tmp=true",
                                   "-c", "sandbox_workspace_write.exclude_tmpdir_env_var=true",
                                   "--ephemeral", "--color", "never", "--skip-git-repo-check", "-"])
        self.assertNotEqual(workspace, self.repo)
        self.assertEqual(options["cwd"], workspace)
        self.assertEqual(options["stdout"], subprocess.DEVNULL)
        self.assertEqual(options["stderr"], subprocess.DEVNULL)
        self.assertEqual(options["timeout"], 45)
        self.assertTrue(options["text"])
        self.assertFalse(options["check"])
        self.assertIn("Błędy po polsku", options["input"])
        self.assertIn("412", options["input"])
        self.assertNotIn(str(self.repo), options["input"])
        self.assertIn(self.allowed[0].as_posix(), options["input"])
        self.assertEqual((workspace / "_autofix_context/obrazy/01.png").read_bytes(), b"example image")
        self.assertFalse((workspace / ".git").exists())
        self.assertEqual(json.loads(self.read()), {"value": 2})
        diff = (self.round / "repair.diff").read_text()
        self.assertIn("--- a/Docs/Plan/scene.plan.json", diff)
        self.assertIn('+{"value": 2}', diff)
        self.assertEqual((self.round / "repair-originals" / self.allowed[0]).read_bytes(), b'{"value": 1}\n')
        self.assertEqual((self.round / "repair-workspace.txt").read_text().strip(), str(workspace))
        for artifact in self.round.rglob("*"):
            if artifact.is_file():
                self.assertNotIn(b"SUROWY SEKRET", artifact.read_bytes())

    def test_no_change_is_false_with_empty_diff(self):
        self.assertFalse(self.adapter().apply(self.round, self.findings))
        self.assertEqual((self.round / "repair.diff").read_bytes(), b"")
        self.assert_unchanged()

    def test_approval_change_is_rejected_before_import(self):
        def change(workspace):
            (workspace / self.allowed[0]).write_text('{"zatwierdzenie": {"apply_allowed": true}}')
        with self.assertRaisesRegex(repair.RepairError, "zatwierdzenie"):
            self.adapter(self.runner(change)).apply(self.round, self.findings)
        self.assert_unchanged()

    def test_no_findings_does_not_call_model(self):
        self.assertFalse(self.adapter().apply(self.round, []))
        self.assertEqual(self.calls, [])

    def test_nonzero_exit_does_not_use_stdout_stderr_or_copy_candidate(self):
        with self.assertRaisesRegex(repair.RepairError, "Codex zakończył") as error:
            self.adapter(self.runner(self.update, returncode=7)).apply(self.round, self.findings)
        self.assertNotIn("SUROWY SEKRET", str(error.exception))
        self.assert_unchanged()

    def test_timeout_is_bounded_without_child_text(self):
        def timeout(workspace):
            raise subprocess.TimeoutExpired("sekret", 1, output="tajne", stderr="tajne")
        with self.assertRaisesRegex(repair.RepairError, "limit czasu") as error:
            self.adapter(self.runner(timeout)).apply(self.round, self.findings)
        self.assertNotIn("tajne", str(error.exception))
        self.assert_unchanged()

    def test_missing_binary_oserror_is_sanitized(self):
        def fail(workspace):
            raise OSError("tajny komunikat systemowy")
        with self.assertRaises(repair.RepairError) as error:
            self.adapter(self.runner(fail)).apply(self.round, self.findings)
        self.assertNotIn("tajny", str(error.exception))
        self.assert_unchanged()

    def test_subprocess_exception_does_not_expose_child_output(self):
        def fail(workspace):
            raise subprocess.CalledProcessError(1, "secret command", output="private output",
                                                stderr="private stderr")
        with self.assertRaisesRegex(repair.RepairError, "procesu Codexa") as error:
            self.adapter(self.runner(fail)).apply(self.round, self.findings)
        self.assertNotIn("private", str(error.exception))
        self.assertNotIn("secret", str(error.exception))
        self.assert_unchanged()

    def test_every_result_validates_before_any_source_is_replaced(self):
        for invalid in ["broken", '{"a": 1, "a": 2}', '{"a": NaN}', '{"a": Infinity}', "\ud800"]:
            with self.subTest(invalid=repr(invalid)):
                round_dir = self.root / ("r-invalid-" + str(len(self.calls)))
                def change(workspace):
                    self.update(workspace)
                    (workspace / self.allowed[1]).write_bytes(invalid.encode("utf-8", errors="surrogatepass"))
                with self.assertRaisesRegex(repair.RepairError, "Niepoprawny JSON"):
                    self.adapter(self.runner(change)).apply(round_dir, self.findings)
                self.assert_unchanged()

    def test_unexpected_creation_and_context_edits_are_rejected(self):
        for relative in ["outside.txt", "other/created.json", "_autofix_context/bledy.json"]:
            with self.subTest(relative=relative):
                def change(workspace):
                    self.update(workspace)
                    target = workspace / relative
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_text("changed")
                with self.assertRaisesRegex(repair.RepairError, "poza dozwolonymi"):
                    self.adapter(self.runner(change)).apply(self.root / f"r-extra-{len(self.calls)}", self.findings)
                self.assert_unchanged()

    def test_even_an_unexpected_empty_directory_is_rejected(self):
        with self.assertRaisesRegex(repair.RepairError, "poza dozwolonymi"):
            self.adapter(self.runner(lambda workspace: (workspace / "extra").mkdir())).apply(self.round, self.findings)
        self.assert_unchanged()

    def test_allowed_json_may_not_be_removed_or_replaced_by_link(self):
        for link in [False, True]:
            with self.subTest(link=link):
                def change(workspace):
                    target = workspace / self.allowed[0]
                    target.unlink()
                    if link:
                        target.symlink_to(self.repo / self.allowed[1])
                with self.assertRaisesRegex(repair.RepairError, "usunął JSON|dowiązaniem"):
                    self.adapter(self.runner(change)).apply(self.root / f"r-link-{len(self.calls)}", self.findings)
                self.assert_unchanged()

    def test_new_symlink_directory_is_rejected_without_traversal(self):
        with self.assertRaisesRegex(repair.RepairError, "poza dozwolonymi"):
            self.adapter(self.runner(lambda workspace: (workspace / "escape").symlink_to(self.repo,
                                                                                      target_is_directory=True))).apply(self.round, self.findings)
        self.assert_unchanged()

    def test_hardlinks_are_forbidden_in_inputs_and_outputs(self):
        hardlinked = self.repo / "linked.json"
        os.link(self.repo / self.allowed[0], hardlinked)
        with self.assertRaisesRegex(repair.RepairError, "Dowiązania twarde"):
            self.adapter(allowed=[Path("linked.json")])
        # Preserve a backup before removing this test-only link.
        (self.root / "hardlink.backup").write_bytes(hardlinked.read_bytes())
        hardlinked.unlink()
        def change(workspace):
            candidate = workspace / self.allowed[0]
            candidate.unlink()  # Its backup already exists in repair-originals.
            os.link(workspace / self.allowed[1], candidate)
        with self.assertRaisesRegex(repair.RepairError, "dowiązanie twarde"):
            self.adapter(self.runner(change)).apply(self.round, self.findings)
        self.assert_unchanged()

    def test_diff_handles_json_without_final_newline(self):
        (self.repo / self.allowed[0]).write_text('{"value": 1}')
        self.assertTrue(self.adapter(self.runner(self.update)).apply(self.round, self.findings))
        diff = (self.round / "repair.diff").read_text()
        self.assertIn('-{"value": 1}\n\\ No newline at end of file\n+{"value": 2}', diff)

    def test_concurrent_source_update_is_preserved(self):
        def change(workspace):
            self.update(workspace)
            self.update(workspace, 1)
            (self.repo / self.allowed[1]).write_text('{"value": 99}\n')
        with self.assertRaisesRegex(repair.RepairError, "równolegle"):
            self.adapter(self.runner(change)).apply(self.round, self.findings)
        self.assertEqual(self.read(), b'{"value": 1}\n')
        self.assertEqual(self.read(1), b'{"value": 99}\n')

    def test_constructor_rejects_protected_and_escaping_paths(self):
        outside = self.root / "outside.json"
        outside.write_text("{}")
        banned = [Path("../outside.json"), outside, Path("Assets/file.json"), Path(".git/file.json"),
                  Path("Docs/.codex/file.json"), Path("Docs/Architektura_mapy_v3/map.json"),
                  Path("Docs/map-v3.json"), Path("Docs/file.txt"), Path("Packages/file.json")]
        for path in banned:
            with self.subTest(path=path), self.assertRaises(repair.RepairError):
                self.adapter(allowed=[path])
        for allowed in [[], self.allowed + [Path("other.json")], [self.allowed[0], self.allowed[0]]]:
            with self.subTest(allowed=allowed), self.assertRaises(repair.RepairError):
                self.adapter(allowed=allowed)

    def test_constructor_rejects_symlink_file_and_parent(self):
        (self.repo / "file.json").symlink_to(self.repo / self.allowed[0])
        (self.repo / "linked").symlink_to(self.repo / "Docs", target_is_directory=True)
        for path in [Path("file.json"), Path("linked/Plan/scene.plan.json")]:
            with self.subTest(path=path), self.assertRaisesRegex(repair.RepairError, "Dowiązania"):
                self.adapter(allowed=[path])

    def test_source_symlink_replacement_during_model_is_rejected(self):
        def change(workspace):
            self.update(workspace)
            source = self.repo / self.allowed[0]
            source.rename(source.with_suffix(".backup"))
            source.symlink_to(self.repo / self.allowed[1])
        with self.assertRaisesRegex(repair.RepairError, "Dowiązania"):
            self.adapter(self.runner(change)).apply(self.round, self.findings)
        self.assertEqual(self.read(1), b'{"value": 1}\n')

    def test_copyback_failure_rolls_back_earlier_copy(self):
        def change(workspace):
            self.update(workspace)
            self.update(workspace, 1)
        real_replace = os.replace
        calls = []
        def fail_second(source, destination):
            calls.append(destination)
            if len(calls) == 2:
                raise OSError("secret destination details")
            return real_replace(source, destination)
        with patch.object(repair.os, "replace", side_effect=fail_second):
            with self.assertRaisesRegex(repair.RepairError, "przywrócono własne zmiany"):
                self.adapter(self.runner(change)).apply(self.round, self.findings)
        self.assertEqual(len(calls), 3)
        self.assert_unchanged()
        self.assertTrue((self.round / "repair-originals" / self.allowed[1]).is_file())

    def test_sensitive_results_are_rejected_and_findings_are_redacted(self):
        marker = "sk-" + "a" * 32
        self.findings[0]["message"] = "Błąd " + marker
        self.findings[0]["api_key"] = "hidden-value"
        def change(workspace):
            self.update(workspace)
            (workspace / self.allowed[1]).write_text(json.dumps({"api_key": marker}))
        with self.assertRaisesRegex(repair.RepairError, "poufne"):
            self.adapter(self.runner(change)).apply(self.round, self.findings)
        prompt = self.calls[0][1]["input"]
        self.assertNotIn(marker, prompt)
        self.assertNotIn("hidden-value", prompt)
        context = (self.workspaces[0] / "_autofix_context/bledy.json").read_text()
        self.assertNotIn(marker, context)
        self.assertNotIn("hidden-value", context)
        self.assert_unchanged()

    def test_sensitive_input_is_rejected_before_model_or_copy(self):
        (self.repo / self.allowed[0]).write_text('{"password": "secret"}')
        with self.assertRaisesRegex(repair.RepairError, "poufne"):
            self.adapter().apply(self.round, self.findings)
        self.assertEqual(self.calls, [])
        self.assertFalse((self.round / "repair-workspace.txt").exists())

    def test_evidence_is_not_overwritten_and_symlink_images_are_not_read(self):
        self.round.mkdir()
        outside = self.root / "outside.png"
        outside.write_bytes(b"not copied")
        (self.round / "linked.png").symlink_to(outside)
        self.assertFalse(self.adapter().apply(self.round, self.findings))
        self.assertFalse((self.workspaces[0] / "_autofix_context/obrazy").exists())
        with self.assertRaisesRegex(repair.RepairError, "już istnieją"):
            self.adapter().apply(self.round, self.findings)
        self.assertEqual(len(self.calls), 1)


if __name__ == "__main__":
    unittest.main()
