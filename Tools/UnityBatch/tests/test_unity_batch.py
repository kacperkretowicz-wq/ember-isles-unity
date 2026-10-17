"""Testy UnityBatchRunner z fałszywym Unity (bez prawdziwego Editora).

Uruchomienie: python3 -m unittest discover -s Tools/UnityBatch/tests -v
"""
import fcntl
import json
import os
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
RUNNER = HERE.parent / "unity_batch.py"
FAKE = HERE / "fake_unity.py"
sys.path.insert(0, str(HERE.parent))
import unity_batch  # noqa: E402

GB = 1024 * 1024  # kB w 1 GiB


def write_meminfo(path: Path, gb: float) -> None:
    path.write_text(f"MemTotal:       16000000 kB\nMemFree:  1000 kB\nMemAvailable:   {int(gb * GB)} kB\n")


class RunnerCase(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp(prefix="unity-batch-test-"))
        self.project = self.tmp / "proj"
        (self.project / "Assets").mkdir(parents=True)
        (self.project / "ProjectSettings").mkdir()
        self.meminfo = self.tmp / "meminfo"
        write_meminfo(self.meminfo, 8)
        self.proc_root = self.tmp / "proc"
        self.proc_root.mkdir()
        self.x11 = self.tmp / "x11"
        self.x11.mkdir()
        (self.x11 / "X3").touch()
        self.lock = self.tmp / "unity-batch.lock"
        self.out = self.tmp / "out"
        self.counter = self.tmp / "counter"
        self.events = self.tmp / "events"

    def env(self, **extra):
        env = {k: v for k, v in os.environ.items() if not k.startswith(("CODEX_SANDBOX", "FAKE_UNITY_"))}
        env.update({
            "UNITY_BIN": str(FAKE),
            "UNITY_BATCH_MEMINFO": str(self.meminfo),
            "UNITY_BATCH_PROC_ROOT": str(self.proc_root),
            "UNITY_BATCH_X11_DIR": str(self.x11),
            "FAKE_UNITY_COUNTER": str(self.counter),
            "FAKE_UNITY_EVENTS": str(self.events),
        })
        env.update({k: str(v) for k, v in extra.items()})
        return env

    def args(self, mode="editmode", *more, out=None):
        base = [sys.executable, str(RUNNER), mode, "--project", str(self.project),
                "--lock", str(self.lock), "--out-dir", str(out or self.out),
                "--poll-s", "0.05", "--log-every-s", "0", "--max-wait-min", "0.05"]
        if mode == "execute" and "--method" not in more:
            base += ["--method", "Ember.Tools.Smoke.Run"]
        return base + list(more)

    def run_runner(self, *more, mode="editmode", env=None, timeout=60, out=None):
        return subprocess.run(self.args(mode, *more, out=out), env=env or self.env(), capture_output=True,
                              text=True, timeout=timeout)

    def calls(self):
        return int(self.counter.read_text()) if self.counter.exists() else 0

    def summary(self, out=None):
        return json.loads(((out or self.out) / "summary.json").read_text())


class TestInputs(RunnerCase):
    def test_missing_input_fails_before_queue(self):
        present = self.tmp / "ok.txt"
        present.write_text("x")
        missing = self.tmp / "reference-1080x2340.png"
        # blokada trzymana przez "kogoś" — runner nie może nawet próbować jej brać
        with open(self.lock, "a+") as fh:
            fcntl.flock(fh, fcntl.LOCK_EX)
            r = self.run_runner("--require", str(present), "--require", str(missing))
        self.assertEqual(r.returncode, unity_batch.EXIT_MISSING_INPUT, r.stderr)
        self.assertIn("Brak wymaganych plików wejściowych", r.stderr)
        self.assertIn("reference-1080x2340.png", r.stderr)
        self.assertNotIn("ok.txt", r.stderr)
        self.assertEqual(self.calls(), 0)

    def test_missing_unity_binary(self):
        r = self.run_runner(env=self.env(UNITY_BIN=self.tmp / "brak-unity"))
        self.assertEqual(r.returncode, unity_batch.EXIT_NO_UNITY)
        self.assertIn("Nie ma wykonywalnego Unity", r.stderr)

    def test_execute_requires_method(self):
        r = subprocess.run([sys.executable, str(RUNNER), "execute", "--project", str(self.project), "--dry-run"],
                           env=self.env(), capture_output=True, text=True)
        self.assertEqual(r.returncode, unity_batch.EXIT_USAGE)


class TestDryRun(RunnerCase):
    def test_dry_run_prints_command_and_runs_nothing(self):
        write_meminfo(self.meminfo, 1)  # nawet przy braku RAM dry-run nie czeka
        r = self.run_runner("--test-filter", "Smoke.Tests", "--assembly-names", "A;B", "--dry-run",
                            "--", "-stackTraceLogType", "Full")
        self.assertEqual(r.returncode, 0, r.stderr)
        line = r.stdout.splitlines()[0]
        self.assertTrue(line.startswith("HOME=/home/box DISPLAY=:3 "), line)
        for token in ["-batchmode", "-force-glcore", "-projectPath", "-runTests", "-testPlatform EditMode",
                      "-testResults", "-testFilter Smoke.Tests", "-assemblyNames 'A;B'",
                      "-stackTraceLogType Full", str(FAKE)]:
            self.assertIn(token, line)
        self.assertEqual(self.calls(), 0)
        self.assertFalse((self.out / "summary.json").exists())

    def test_dry_run_execute_and_playmode(self):
        r = self.run_runner("--dry-run", "--", "-mojArg", "1", mode="execute")
        self.assertIn("-executeMethod Ember.Tools.Smoke.Run -quit -mojArg 1", r.stdout)
        r = self.run_runner("--dry-run", "--graphics", "nographics", mode="playmode")
        self.assertIn("-testPlatform PlayMode", r.stdout)
        self.assertIn("-nographics", r.stdout)
        self.assertNotIn("-force-glcore", r.stdout)


class TestRamWait(RunnerCase):
    def test_timeout_when_ram_low(self):
        write_meminfo(self.meminfo, 2)
        t0 = time.monotonic()
        r = self.run_runner("--max-wait-min", "0.01")  # 0,6 s
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT, r.stderr)
        self.assertGreaterEqual(time.monotonic() - t0, 0.5)
        self.assertIn("Przekroczony limit czekania", r.stderr)
        self.assertIn("RAM available 2.0 GB <= 4 GB", r.stderr)
        self.assertIn("czekam", r.stderr)
        self.assertEqual(self.calls(), 0)
        s = self.summary()
        self.assertEqual(s["kod_wyjscia"], unity_batch.EXIT_WAIT_TIMEOUT)
        self.assertEqual(s["proby"], [])

    def test_threshold_is_strict(self):
        write_meminfo(self.meminfo, 4)  # available == 4 -> nie startuje (jak `free -g` > 4)
        r = self.run_runner("--max-wait-min", "0")
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT)

    def test_waits_until_ram_frees(self):
        write_meminfo(self.meminfo, 2)
        timer = threading.Timer(0.7, write_meminfo, args=(self.meminfo, 6))
        timer.start()
        try:
            r = self.run_runner("--max-wait-min", "0.2")
        finally:
            timer.cancel()
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual(self.calls(), 1)
        self.assertGreater(self.summary()["proby"][0]["waited_s"], 0.5)

    def test_waits_for_other_unity_process(self):
        fake = self.proc_root / "4242"
        fake.mkdir()
        (fake / "comm").write_text("Unity\n")
        (self.proc_root / "4243").mkdir()
        (self.proc_root / "4243" / "comm").write_text("Unity.Licensing\n")  # nie liczy się
        r = self.run_runner("--max-wait-min", "0.01")
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT)
        self.assertIn("działa inny Unity (PID 4242)", r.stderr)
        self.assertEqual(self.calls(), 0)

    def test_detects_renamed_main_thread_and_ignores_helpers(self):
        def proc(pid, comm, cmdline):
            d = self.proc_root / str(pid)
            d.mkdir()
            (d / "comm").write_text(comm + "\n")
            (d / "cmdline").write_bytes(cmdline.replace(" ", "\0").encode() + b"\0")
        proc(5001, "Unity Main Thre", "/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode")
        proc(5002, "unity", "/home/box/.local/bin/unity mcp --project-path /x")
        proc(5003, "UnityAutoQuitte", "UnityAutoQuitter --parent 5001")
        proc(5004, "MainThread", "/home/box/Unity/Hub/Editor/x/UnityPackageManager server")
        proc(5005, "Unity.Licensing", "/home/box/Unity/Hub/Editor/x/Unity.Licensing.Client")
        self.assertEqual(unity_batch.find_unity_processes(str(self.proc_root)), [5001])

    def test_min_ram_option(self):
        write_meminfo(self.meminfo, 3)
        r = self.run_runner("--min-ram-gb", "2.5")
        self.assertEqual(r.returncode, 0, r.stderr)


class TestRetry(RunnerCase):
    def test_retries_exactly_once_after_137(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_PLAN="137,0"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual(self.calls(), 2)
        self.assertIn("Ponawiam JEDEN raz", r.stderr)
        self.assertEqual([p["kod_unity"] for p in self.summary()["proby"]], [137, 0])

    def test_real_sigkill_counts_as_137(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_PLAN="-9,0"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual([p["kod_unity"] for p in self.summary()["proby"]], [137, 0])

    def test_gives_up_after_second_137(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_PLAN="137,137,0"))
        self.assertEqual(r.returncode, unity_batch.EXIT_KILLED, r.stderr)
        self.assertEqual(self.calls(), 2)  # dokładnie jedno ponowienie
        self.assertIn("SIGKILL (137)", r.stderr)

    def test_retry_waits_for_ram_again(self):
        # po pierwszym 137 RAM spada; ponowienie musi czekać, a po limicie zwrócić timeout
        def drop_ram_on_first_call():
            for _ in range(400):
                if self.counter.exists():
                    write_meminfo(self.meminfo, 1)
                    return
                time.sleep(0.005)
        t = threading.Thread(target=drop_ram_on_first_call)
        t.start()
        r = self.run_runner("--max-wait-min", "0.01",
                            env=self.env(FAKE_UNITY_PLAN="137,0", FAKE_UNITY_SLEEP="0.3"))
        t.join()
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT, r.stderr)
        self.assertEqual(self.calls(), 1)
        self.assertIn("próba 2/2", r.stderr)

    def test_no_retry_option(self):
        r = self.run_runner("--no-retry", env=self.env(FAKE_UNITY_PLAN="137,0"))
        self.assertEqual(r.returncode, unity_batch.EXIT_KILLED)
        self.assertEqual(self.calls(), 1)


class TestResults(RunnerCase):
    def test_all_pass(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="pass"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertIn("Testy editmode: 2/2 PASS, FAIL 0", r.stdout)
        s = self.summary()
        self.assertEqual(s["testy"]["razem"], 2)
        self.assertEqual(s["testy"]["czas_s"], 1.25)
        self.assertEqual(s["kod_wyjscia"], 0)

    def test_fail_listed_with_message(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="fail", FAKE_UNITY_PLAN="2"))
        self.assertEqual(r.returncode, unity_batch.EXIT_TESTS_FAILED, r.stderr)
        self.assertIn("2/3 PASS, FAIL 1", r.stderr)
        self.assertIn("FAIL Smoke.Tests.Zepsuty: Expected: 4", r.stderr)
        f = self.summary()["testy"]["faile"][0]
        self.assertEqual(f["nazwa"], "Smoke.Tests.Zepsuty")
        self.assertIn("But was:  5", f["komunikat"])
        self.assertIn("Smoke.cs:12", f["stos"])

    def test_zero_tests_is_not_success(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="empty"))
        self.assertEqual(r.returncode, unity_batch.EXIT_NO_RESULTS)
        self.assertIn("Zero testów", r.stderr)

    def test_missing_and_broken_xml(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="none"))
        self.assertEqual(r.returncode, unity_batch.EXIT_NO_RESULTS)
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="broken"), out=self.tmp / "out2")
        self.assertEqual(r.returncode, unity_batch.EXIT_NO_RESULTS)
        self.assertIn("Nieczytelny XML", r.stderr)

    def test_compile_errors_diagnosed(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_XML="none", FAKE_UNITY_PLAN="1",
                                         FAKE_UNITY_LOG="Assets/X.cs(3,1): error CS0246: brak typu\n"
                                                        "Scripts have compiler errors."))
        self.assertEqual(r.returncode, unity_batch.EXIT_UNITY_ERROR)
        self.assertIn("[kompilacja]", r.stderr)

    def test_execute_mode(self):
        r = self.run_runner("--", "-mojArg", "7", mode="execute",
                            env=self.env(FAKE_UNITY_ENVDUMP=self.tmp / "env.json"))
        self.assertEqual(r.returncode, 0, r.stderr)
        dump = json.loads((self.tmp / "env.json").read_text())
        self.assertEqual(dump["HOME"], "/home/box")
        self.assertEqual(dump["DISPLAY"], ":3")
        self.assertEqual(dump["UNITY_BATCH_RUNNER"], "1")
        self.assertIn("-executeMethod", dump["argv"])
        self.assertEqual(dump["argv"][-2:], ["-mojArg", "7"])
        r = self.run_runner(mode="execute", env=self.env(FAKE_UNITY_PLAN="3"), out=self.tmp / "o3")
        self.assertEqual(r.returncode, unity_batch.EXIT_UNITY_ERROR)


class TestEnvironment(RunnerCase):
    def test_license_failure_explained(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_PLAN="1", FAKE_UNITY_XML="none",
                                         FAKE_UNITY_LOG="No valid Unity Editor license found. Please activate your license."))
        self.assertEqual(r.returncode, unity_batch.EXIT_ENVIRONMENT, r.stderr)
        self.assertIn("[licencja]", r.stderr)
        self.assertIn("sandboksie Codexa", r.stderr)

    def test_codex_sandbox_code_1_without_log(self):
        r = self.run_runner(mode="execute", env=self.env(FAKE_UNITY_PLAN="1", CODEX_SANDBOX="seatbelt",
                                                         CODEX_SANDBOX_NETWORK_DISABLED="1"))
        self.assertEqual(r.returncode, unity_batch.EXIT_ENVIRONMENT, r.stderr)
        self.assertIn("UWAGA: wygląda na sandboks Codexa", r.stderr)
        self.assertIn("Uruchom poza sandboksem", r.stderr)

    def test_display_failure_explained(self):
        r = self.run_runner(env=self.env(FAKE_UNITY_PLAN="1", FAKE_UNITY_XML="none",
                                         FAKE_UNITY_LOG="Unable to open display :3"))
        self.assertEqual(r.returncode, unity_batch.EXIT_ENVIRONMENT)
        self.assertIn("[display]", r.stderr)

    def test_missing_x_socket_warns(self):
        (self.x11 / "X3").unlink()
        r = self.run_runner()
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertIn("brak gniazda serwera X", r.stderr)

    @unittest.skipIf(os.geteuid() == 0, "root omija prawa plików")
    def test_read_only_project_detected_before_queue(self):
        (self.project / "Library").mkdir()
        os.chmod(self.project / "Library", 0o555)
        try:
            r = self.run_runner()
        finally:
            os.chmod(self.project / "Library", 0o755)
        self.assertEqual(r.returncode, unity_batch.EXIT_ENVIRONMENT)
        self.assertIn("Brak prawa zapisu", r.stderr)
        self.assertEqual(self.calls(), 0)


HOLDER = ("import fcntl, sys\n"
          "fh = open(sys.argv[1], 'a+')\n"
          "fcntl.flock(fh, fcntl.LOCK_EX)\n"
          "print('ok', flush=True)\n"
          "sys.stdin.read()\n")


class TestLock(RunnerCase):
    def hold_lock(self):
        """Blokada w OSOBNYM procesie (jak `flock unity-batch.lock ...` innego modelu).

        Od nr 16 (LockDoctor) blokada trzymana przez przodka runnera = zakleszczenie (kod 11),
        więc obcy właściciel nie może być procesem testu."""
        holder = subprocess.Popen([sys.executable, "-c", HOLDER, str(self.lock)], stdin=subprocess.PIPE,
                                  stdout=subprocess.PIPE, text=True)
        self.assertEqual(holder.stdout.readline().strip(), "ok")
        def cleanup():
            if holder.poll() is None:
                holder.kill()
                holder.wait()
            holder.stdout.close()
            if holder.stdin and not holder.stdin.closed:
                holder.stdin.close()
        self.addCleanup(cleanup)
        return holder

    @staticmethod
    def release(holder):
        holder.stdin.close()
        holder.wait(timeout=10)

    def test_waits_for_external_flock_holder(self):
        holder = self.hold_lock()
        p = subprocess.Popen(self.args("editmode", "--max-wait-min", "0.3"), env=self.env(),
                             stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
        try:
            time.sleep(0.8)
            self.assertEqual(self.calls(), 0, "Unity wystartował mimo zajętej blokady")
            self.release(holder)
            out, err = p.communicate(timeout=30)
        finally:
            if p.poll() is None:
                p.kill()
        self.assertEqual(p.returncode, 0, err)
        self.assertIn("zajęta przez inny bieg", err)
        self.assertIn(f"PID {holder.pid}", err)  # nr 16: runner mówi, KTO trzyma blokadę
        self.assertEqual(self.calls(), 1)

    def test_lock_timeout(self):
        holder = self.hold_lock()
        r = self.run_runner("--max-wait-min", "0.01")
        self.release(holder)
        self.assertEqual(r.returncode, unity_batch.EXIT_WAIT_TIMEOUT)
        self.assertIn("blokada", r.stderr)

    def test_two_runners_never_overlap(self):
        env = self.env(FAKE_UNITY_SLEEP="0.6", FAKE_UNITY_COUNTER="")
        env.pop("FAKE_UNITY_COUNTER")
        procs = [subprocess.Popen(self.args("editmode", "--max-wait-min", "0.3", out=self.tmp / f"o{i}"),
                                  env=env, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
                 for i in range(2)]
        results = [p.communicate(timeout=60) for p in procs]
        for p, (_, err) in zip(procs, results):
            self.assertEqual(p.returncode, 0, err)
        ev = [ln.split() for ln in self.events.read_text().splitlines()]
        self.assertEqual([e[0] for e in ev], ["start", "end", "start", "end"])
        self.assertLessEqual(float(ev[1][1]), float(ev[2][1]))


class TestUnits(unittest.TestCase):
    def test_meminfo_parse(self):
        with tempfile.NamedTemporaryFile("w", delete=False) as fh:
            fh.write("MemAvailable:    5242880 kB\n")
        self.assertAlmostEqual(unity_batch.read_available_gb(fh.name), 5.0)
        os.unlink(fh.name)

    def test_normalize_rc(self):
        self.assertEqual(unity_batch.normalize_rc(-9), 137)
        self.assertEqual(unity_batch.normalize_rc(2), 2)

    def test_diagnose_categories(self):
        text = "foo\nLicensingClient has failed validation; ignoring\nerror CS1002: ; expected\n"
        cats = [d["kategoria"] for d in unity_batch.diagnose_log(text)]
        self.assertEqual(cats, ["licencja", "kompilacja"])
        normal = "[Licensing::Module] Successfully launched the LicensingClient (PId: 1)\n"
        self.assertEqual(unity_batch.diagnose_log(normal), [])


if __name__ == "__main__":
    unittest.main()
