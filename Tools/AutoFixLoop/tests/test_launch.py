"""Warunki uruchomienia są testowane bez blokowania wspólnego locka i bez Unity."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import Mock, patch

from Tools.AutoFixLoop import launch
from Tools.AutoFixLoop.backend import Backend
from Tools.AutoFixLoop.loop import LoopError, exclusive


class LaunchTests(unittest.TestCase):
    def test_free_g_available_column_includes_reclaimable_cache(self):
        runner = Mock(return_value=subprocess.CompletedProcess([], 0,
            stdout="              total used free shared buff/cache available\nMem: 15 9 1 0 5 6\nSwap: 0 0 0\n"))
        self.assertEqual(launch.available_gib(runner), 6)
        self.assertEqual(runner.call_args.args[0], ["free", "-g"])

    def test_invalid_memory_output_stops_launch(self):
        with self.assertRaises(RuntimeError):
            launch.available_gib(Mock(return_value=Mock(stdout="brak danych")))

    def test_without_lock_unity_is_never_started(self):
        runner = Mock()
        with patch.object(launch, "owns_lock", return_value=False):
            self.assertEqual(launch.launch(Path("/Unity"), Path("/copy"), Path("/config"), runner), 70)
        runner.assert_not_called()

    def test_four_gib_is_not_enough(self):
        runner = Mock()
        with patch.object(launch, "owns_lock", return_value=True), patch.object(launch, "available_gib", return_value=4):
            self.assertEqual(launch.launch(Path("/Unity"), Path("/copy"), Path("/config"), runner), 75)
        runner.assert_not_called()

    def test_other_unity_is_not_killed_or_overlapped(self):
        runner = Mock()
        with patch.object(launch, "owns_lock", return_value=True), patch.object(launch, "available_gib", return_value=6), \
             patch.object(launch, "unity_processes", return_value=[1234]), patch("os.kill") as kill:
            self.assertEqual(launch.launch(Path("/Unity"), Path("/copy"), Path("/config"), runner), 75)
        runner.assert_not_called()
        kill.assert_not_called()

    def test_approved_launch_is_batch_and_environment_has_no_secrets(self):
        runner = Mock(return_value=Mock(returncode=0))
        with patch.object(launch, "owns_lock", return_value=True), patch.object(launch, "available_gib", return_value=6), \
             patch.object(launch, "unity_processes", return_value=[]), patch.dict(os.environ, SECRET_TEST="hidden"):
            self.assertEqual(launch.launch(Path("/Unity"), Path("/copy"), Path("/config"), runner), 0)
        args = runner.call_args.args[0]
        options = runner.call_args.kwargs
        self.assertIn("-batchmode", args)
        self.assertIn("-force-glcore", args)
        self.assertNotIn("-nographics", args)
        self.assertEqual(options["env"]["HOME"], "/home/box")
        self.assertEqual(options["env"]["AF_UNITY_LOCKED"], "1")
        self.assertNotIn("SECRET_TEST", options["env"])
        self.assertEqual(options["stdout"], subprocess.DEVNULL)
        self.assertEqual(options["stderr"], subprocess.DEVNULL)

    def test_production_root_is_rejected(self):
        runner = Mock()
        self.assertEqual(launch.launch(Path("/Unity"), Path("/workspace/ember-unity"), Path("/config"), runner), 70)
        runner.assert_not_called()

    def test_no_two_autofix_loops_for_the_same_worktree(self):
        with tempfile.TemporaryDirectory() as directory:
            with exclusive(Path(directory)):
                with self.assertRaises(LoopError):
                    with exclusive(Path(directory)):
                        self.fail("Druga pętla uzyskała blokadę")

    def test_missing_quality_tool_blocks_before_process(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            runner = Mock()
            backend = Backend(root, root / "plan.json", root / "registry.json", Path("/Unity"),
                              dict(testBuildApproved=True, calibrated=True), runner)
            with self.assertRaisesRegex(LoopError, "Brak ShadowContact"):
                backend.render_and_check(root)
            runner.assert_not_called()

    def test_backend_invokes_flock_before_launcher(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            for tool in ("ShadowContact", "DepthRule", "ZoomSheet"):
                (root / "Assets/Editor/Quality" / tool).mkdir(parents=True)
            runner = Mock(return_value=Mock(returncode=75))
            backend = Backend(root, root / "plan.json", root / "registry.json", Path("/Unity"),
                              dict(testBuildApproved=True, calibrated=True), runner)
            with self.assertRaisesRegex(LoopError, "pamięć"):
                backend.render_and_check(root)
            command = runner.call_args.args[0]
            self.assertEqual(command[:2], ["flock", "/workspace/koordynacja/unity-batch.lock"])
            self.assertTrue(command[3].endswith("launch.py"))


if __name__ == "__main__":
    unittest.main()
