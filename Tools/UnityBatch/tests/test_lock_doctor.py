"""Testy LockDoctor (nr 16) na prawdziwych i fałszywych blokadach — bez Unity.

Uruchomienie: python3 -m unittest discover -s Tools/UnityBatch/tests -v
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
TOOLS = HERE.parent
DOCTOR = TOOLS / "lock_doctor.py"
RUNNER = TOOLS / "unity_batch.py"
LOCK_EXEC = TOOLS / "lock-exec.sh"
FAKE = HERE / "fake_unity.py"
sys.path.insert(0, str(TOOLS))
import lock_doctor  # noqa: E402
import unity_batch  # noqa: E402

FLOCK = shutil.which("flock")


def wait_until(pred, timeout=5.0):
    end = time.monotonic() + timeout
    while time.monotonic() < end:
        if pred():
            return True
        time.sleep(0.05)
    return False


class Base(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp(prefix="lock-doctor-test-"))
        self.lock = self.tmp / "unity-batch.lock"
        self.lock.touch()
        self.procs = []

    def tearDown(self):
        for p in self.procs:
            if p.poll() is None:
                p.kill()
                p.wait()
        subprocess.run(["pkill", "-f", f"lockdoctor-test-sleep-{os.getpid()}"], capture_output=True)
        shutil.rmtree(self.tmp, ignore_errors=True)

    def spawn(self, *cmd, **kw):
        p = subprocess.Popen(list(cmd), **kw)
        self.procs.append(p)
        return p

    def sleeper(self, seconds=30):
        # unikalna nazwa w argv, żeby tearDown sprzątnął także sieroty
        return ["bash", "-c", f"exec -a lockdoctor-test-sleep-{os.getpid()} sleep {seconds}"]

    def env(self, **extra):
        env = {k: v for k, v in os.environ.items() if k != lock_doctor.HELD_ENV}
        env.update({k: str(v) for k, v in extra.items()})
        return env


class TestParsing(Base):
    def test_proc_locks_matches_inode_and_separates_waiters(self):
        st = os.stat(self.lock)
        dev = f"{os.major(st.st_dev):02x}:{os.minor(st.st_dev):02x}:{st.st_ino}"
        fake = self.tmp / "locks"
        fake.write_text(
            f"1: FLOCK  ADVISORY  WRITE 4242 {dev} 0 EOF\n"
            f"1: -> FLOCK  ADVISORY  WRITE 4343 {dev} 0 EOF\n"
            f"2: FLOCK  ADVISORY  WRITE 5555 {os.major(st.st_dev):02x}:{os.minor(st.st_dev):02x}:{st.st_ino + 1} 0 EOF\n"
            f"3: POSIX  ADVISORY  READ 6666 {dev} 128 128\n")
        with mock.patch.dict(os.environ, {"UNITY_BATCH_PROC_LOCKS": str(fake)}):
            held, waiting = lock_doctor.proc_locks_pids(str(self.lock))
        self.assertEqual(held, [4242])
        self.assertEqual(waiting, [4343])

    def test_missing_lock_file_has_no_holders(self):
        self.assertEqual(lock_doctor.holders(str(self.tmp / "brak.lock")), [])
        pf = lock_doctor.preflight(str(self.tmp / "brak.lock"), env={})
        self.assertEqual(pf.action, "acquire")

    def test_held_env_parsing(self):
        lk = str(self.lock)
        self.assertEqual(lock_doctor.parse_held_env("123", lk), 123)
        self.assertEqual(lock_doctor.parse_held_env(f"123:{lk}", lk), 123)
        self.assertIsNone(lock_doctor.parse_held_env("123:/inna/blokada.lock", lk))
        self.assertIsNone(lock_doctor.parse_held_env("abc", lk))
        self.assertIsNone(lock_doctor.parse_held_env("", lk))

    def test_ancestors_of_self_contains_parent(self):
        self.assertIn(os.getppid(), lock_doctor.ancestors())


@unittest.skipUnless(FLOCK, "brak flock(1)")
class TestRealLocks(Base):
    def test_free_lock_status(self):
        r = subprocess.run([sys.executable, str(DOCTOR), "status", "--lock", str(self.lock), "--json"],
                           capture_output=True, text=True, env=self.env())
        self.assertEqual(r.returncode, 0, r.stderr)
        data = json.loads(r.stdout)
        self.assertTrue(data["wolna"])
        self.assertEqual(data["wlasciciele"], [])
        self.assertEqual(data["decyzja"], "acquire")

    def test_holder_and_inherited_fd_reported(self):
        p = self.spawn(FLOCK, str(self.lock), *self.sleeper())
        self.assertTrue(wait_until(lambda: not lock_doctor.lock_is_free(str(self.lock))))
        self.assertTrue(wait_until(lambda: len(lock_doctor.holders(str(self.lock))) >= 2))
        hs = {h.pid: h for h in lock_doctor.holders(str(self.lock))}
        self.assertIn(p.pid, hs)
        self.assertIn("proc-locks", hs[p.pid].via)
        child = [h for h in hs.values() if h.pid != p.pid]
        self.assertEqual(len(child), 1)
        self.assertEqual(child[0].via, ["fd"])
        self.assertEqual(child[0].ppid, p.pid)
        self.assertFalse(any(h.ancestor_of_me for h in hs.values()))
        reason = lock_doctor.busy_reason(str(self.lock))
        self.assertIn(f"PID {p.pid}", reason)

    def test_waiter_with_open_fd_is_not_a_holder(self):
        p = self.spawn(FLOCK, str(self.lock), *self.sleeper())
        self.assertTrue(wait_until(lambda: not lock_doctor.lock_is_free(str(self.lock))))
        w = self.spawn(FLOCK, str(self.lock), "true")
        self.assertTrue(wait_until(lambda: w.pid in lock_doctor.proc_locks_pids(str(self.lock))[1]
                                   or w.pid in lock_doctor.fd_pids(str(self.lock))[1]))
        self.assertNotIn(w.pid, [h.pid for h in lock_doctor.holders(str(self.lock))])
        p.kill()

    def test_orphaned_sleep_keeps_lock_and_is_flagged(self):
        # wpadka 17.10 08:04: flock skończył się, a odziedziczony fd został w osieroconym sleep
        inner = " ".join(self.sleeper()[:2]) + " '" + self.sleeper()[2] + " & exit 0'"
        subprocess.run([FLOCK, "-n", str(self.lock), "bash", "-c", inner], check=True, timeout=10)
        self.assertTrue(wait_until(lambda: not lock_doctor.lock_is_free(str(self.lock))))
        hs = lock_doctor.holders(str(self.lock))
        self.assertEqual(len(hs), 1, [h.describe() for h in hs])
        self.assertTrue(hs[0].orphaned)
        self.assertIn("sleep", hs[0].cmdline)
        reason = lock_doctor.busy_reason(str(self.lock))
        self.assertIn("osierocony proces", reason)
        self.assertIn(f"kill {hs[0].pid}", reason)

    def test_nested_flock_is_immediate_error_not_endless_wait(self):
        t0 = time.monotonic()
        r = subprocess.run([FLOCK, str(self.lock), sys.executable, str(DOCTOR), "exec", "--lock", str(self.lock),
                            "-w", "30", "-E", "74", "--", "true"], capture_output=True, text=True,
                           env=self.env(), timeout=20)
        self.assertEqual(r.returncode, lock_doctor.EXIT_NESTED, r.stderr)
        self.assertLess(time.monotonic() - t0, 10)
        self.assertIn("ZAKLESZCZENIE", r.stderr)
        self.assertIn("PRZODEK", r.stderr)

    def test_status_reports_nested_from_inside_flock(self):
        r = subprocess.run([FLOCK, str(self.lock), sys.executable, str(DOCTOR), "status", "--lock", str(self.lock),
                            "--json"], capture_output=True, text=True, env=self.env(), timeout=20)
        self.assertEqual(r.returncode, lock_doctor.EXIT_NESTED, r.stderr)
        self.assertEqual(json.loads(r.stdout)["decyzja"], "nested-error")

    def test_exec_sets_env_so_nested_exec_does_not_retake_lock(self):
        marker = self.tmp / "inner-ran"
        inner = (f"{sys.executable} {DOCTOR} exec --lock {self.lock} -w 2 -E 74 -- "
                 f"bash -c 'echo \"$UNITY_BATCH_LOCK_HELD\" > {marker}'")
        r = subprocess.run([str(LOCK_EXEC), "--lock", str(self.lock), "-w", "5", "-E", "74", "--",
                            "bash", "-c", inner], capture_output=True, text=True, env=self.env(), timeout=30)
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertTrue(marker.exists())
        self.assertIn(str(self.lock.resolve()), marker.read_text())
        self.assertIn("nie biorę jej drugi raz", r.stderr)
        self.assertTrue(lock_doctor.lock_is_free(str(self.lock)))

    def test_exec_busy_timeout_uses_conflict_code_and_names_holder(self):
        p = self.spawn(FLOCK, str(self.lock), *self.sleeper())
        self.assertTrue(wait_until(lambda: not lock_doctor.lock_is_free(str(self.lock))))
        r = subprocess.run([sys.executable, str(DOCTOR), "exec", "--lock", str(self.lock), "-w", "0.3",
                            "-E", "74", "--poll", "0.05", "--", "true"], capture_output=True, text=True,
                           env=self.env(), timeout=20)
        self.assertEqual(r.returncode, 74)
        self.assertIn(f"PID {p.pid}", r.stderr)

    def test_stale_held_env_is_ignored(self):
        env = self.env(**{lock_doctor.HELD_ENV: f"999999:{self.lock}"})
        r = subprocess.run([sys.executable, str(DOCTOR), "exec", "--lock", str(self.lock), "-w", "2", "--",
                            "true"], capture_output=True, text=True, env=env, timeout=20)
        self.assertEqual(r.returncode, 0, r.stderr)

    def test_exec_child_does_not_inherit_lock_fd(self):
        marker = self.tmp / "fds"
        r = subprocess.run([sys.executable, str(DOCTOR), "exec", "--lock", str(self.lock), "-w", "2", "--",
                            "bash", "-c", f"ls -l /proc/$$/fd > {marker}"], capture_output=True, text=True,
                           env=self.env(), timeout=20)
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertNotIn(str(self.lock), marker.read_text())


@unittest.skipUnless(FLOCK, "brak flock(1)")
class TestRunnerIntegration(Base):
    def setUp(self):
        super().setUp()
        self.project = self.tmp / "proj"
        (self.project / "Assets").mkdir(parents=True)
        (self.project / "ProjectSettings").mkdir()
        self.meminfo = self.tmp / "meminfo"
        self.meminfo.write_text(f"MemAvailable:   {8 * 1024 * 1024} kB\n")
        (self.tmp / "proc").mkdir()
        (self.tmp / "x11").mkdir()
        (self.tmp / "x11" / "X3").touch()
        self.out = self.tmp / "out"

    def runner_env(self, **extra):
        env = {k: v for k, v in os.environ.items()
               if not k.startswith(("CODEX_SANDBOX", "FAKE_UNITY_")) and k != lock_doctor.HELD_ENV}
        env.update({"UNITY_BIN": str(FAKE), "UNITY_BATCH_MEMINFO": str(self.meminfo),
                    "UNITY_BATCH_PROC_ROOT": str(self.tmp / "proc"), "UNITY_BATCH_X11_DIR": str(self.tmp / "x11"),
                    "FAKE_UNITY_COUNTER": str(self.tmp / "counter"), "FAKE_UNITY_EVENTS": str(self.tmp / "events")})
        env.update({k: str(v) for k, v in extra.items()})
        return env

    def runner(self):
        return [sys.executable, str(RUNNER), "editmode", "--project", str(self.project), "--lock", str(self.lock),
                "--out-dir", str(self.out), "--poll-s", "0.05", "--log-every-s", "0", "--max-wait-min", "0.05"]

    def test_runner_under_outer_flock_fails_fast_with_code_11(self):
        t0 = time.monotonic()
        r = subprocess.run([FLOCK, str(self.lock)] + self.runner(), capture_output=True, text=True,
                           env=self.runner_env(), timeout=30)
        self.assertEqual(r.returncode, unity_batch.EXIT_LOCK_NESTED, r.stderr)
        self.assertLess(time.monotonic() - t0, 10)
        self.assertIn("ZAKLESZCZENIE", r.stderr)
        self.assertFalse((self.tmp / "counter").exists(), "Unity nie mógł wystartować")
        self.assertEqual(json.loads((self.out / "summary.json").read_text())["kod_wyjscia"], 11)

    def test_runner_under_lock_exec_inherits_lock_and_runs(self):
        r = subprocess.run([str(LOCK_EXEC), "--lock", str(self.lock), "-w", "5", "--"] + self.runner(),
                           capture_output=True, text=True, env=self.runner_env(), timeout=60)
        self.assertEqual(r.returncode, 0, r.stderr + r.stdout)
        summary = json.loads((self.out / "summary.json").read_text())
        self.assertEqual(summary["blokada"]["tryb"], "odziedziczona")
        self.assertEqual((self.tmp / "counter").read_text().strip(), "1")

    def test_runner_alone_owns_lock_and_names_foreign_holder_while_waiting(self):
        p = self.spawn(FLOCK, str(self.lock), *self.sleeper())
        self.assertTrue(wait_until(lambda: not lock_doctor.lock_is_free(str(self.lock))))
        r = subprocess.run(self.runner(), capture_output=True, text=True, env=self.runner_env(), timeout=60)
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT, r.stderr)
        self.assertIn(f"PID {p.pid}", r.stderr)
        p.kill(); p.wait()
        subprocess.run(["pkill", "-f", f"lockdoctor-test-sleep-{os.getpid()}"], capture_output=True)
        self.assertTrue(wait_until(lambda: lock_doctor.lock_is_free(str(self.lock))))
        r = subprocess.run(self.runner(), capture_output=True, text=True, env=self.runner_env(), timeout=60)
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual(json.loads((self.out / "summary.json").read_text())["blokada"]["tryb"], "wlasna")


if __name__ == "__main__":
    unittest.main()
