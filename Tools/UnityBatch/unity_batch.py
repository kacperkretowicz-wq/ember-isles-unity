#!/usr/bin/env python3
"""UnityBatchRunner — wspólne uruchamianie Unity w batchmode dla wszystkich modeli.

Tryby: editmode, playmode (testy NUnit) oraz execute (-executeMethod).
Kolejność: walidacja wejść -> (blokada flock + RAM + brak innego Unity) -> bieg Unity
-> jedno ponowienie po 137 -> diagnoza logu -> streszczenie wyników.

Tylko biblioteka standardowa Pythona 3. Szczegóły i kody wyjścia: README.md.
"""
from __future__ import annotations

import argparse
import datetime as _dt
import errno
import fcntl
import json
import os
import re
import shlex
import signal
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lock_doctor  # noqa: E402  (nr 16: właściciel blokady + ochrona przed zagnieżdżeniem)

# --- kody wyjścia (opisane w README.md) ------------------------------------
EXIT_OK = 0
EXIT_USAGE = 2            # zły argument (argparse)
EXIT_MISSING_INPUT = 3    # brak pliku z --require (kolejka nie była zajęta)
EXIT_WAIT_TIMEOUT = 4     # nie doczekano się blokady / RAM / końca innego Unity
EXIT_TESTS_FAILED = 5     # co najmniej jeden test FAIL
EXIT_NO_RESULTS = 6       # brak / nieczytelny XML wyników albo 0 testów
EXIT_ENVIRONMENT = 7      # licencja, sandboks Codexa, brak X, system plików tylko do odczytu
EXIT_KILLED = 8           # 137 (SIGKILL/OOM) także po jednym ponowieniu
EXIT_NO_UNITY = 9         # brak binarium Unity
EXIT_UNITY_ERROR = 10     # inny niezerowy kod Unity (np. błędy kompilacji)
EXIT_LOCK_NESTED = 11     # blokadę trzyma przodek tego procesu (zewnętrzny flock) — zakleszczenie
EXIT_INTERRUPTED = 130    # przerwane sygnałem (Ctrl+C / SIGTERM)

EXIT_DESCRIPTIONS = {
    EXIT_OK: "OK",
    EXIT_USAGE: "zły argument wywołania",
    EXIT_MISSING_INPUT: "brak wymaganego pliku wejściowego",
    EXIT_WAIT_TIMEOUT: "przekroczony limit czekania na kolejkę/RAM",
    EXIT_TESTS_FAILED: "testy z wynikiem FAIL",
    EXIT_NO_RESULTS: "brak wyników testów",
    EXIT_ENVIRONMENT: "problem środowiska (licencja / sandboks / X / zapis)",
    EXIT_KILLED: "Unity zabity (137) także po ponowieniu",
    EXIT_NO_UNITY: "brak binarium Unity",
    EXIT_UNITY_ERROR: "Unity zakończył się błędem",
    EXIT_LOCK_NESTED: "zagnieżdżona blokada (zewnętrzny flock) — zakleszczenie",
    EXIT_INTERRUPTED: "przerwane",
}

DEFAULT_UNITY = "/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity"
DEFAULT_LOCK = "/workspace/koordynacja/unity-batch.lock"
DEFAULT_HOME = "/home/box"
DEFAULT_DISPLAY = ":3"

# --- wzorce diagnostyczne logu Unity -----------------------------------------
# (kategoria, regex, wyjaśnienie po polsku). Kolejność = priorytet.
LOG_PATTERNS = [
    ("licencja", re.compile(
        r"No valid Unity Editor license found|License is not active|"
        r"\[Licensing::Module\] Error|LicensingClient has failed|"
        r"Failed to (?:activate|validate|initialize) (?:the )?licens|"
        r"Access token is unavailable|licens\w* (?:is )?(?:invalid|expired|not found)|"
        r"Unable to (?:start|launch|connect to) (?:the )?Licensing ?Client|"
        r"Licensing client .*(?:failed|timed out)", re.I),
     "Unity nie dostał licencji (klient licencji niedostępny albo brak aktywacji). "
     "Najczęściej oznacza to bieg w sandboksie Codexa (osobna przestrzeń PID/sieć, "
     "brak dostępu do LicenseClient) albo zły HOME. Uruchom poza sandboksem z HOME=/home/box."),
    ("display", re.compile(
        r"cannot open display|Unable to open display|Failed to open X display|"
        r"No protocol specified|Authorization required, but no authorization protocol|"
        r"Failed to initialize graphics|GLX: Failed|Could not create (?:an )?OpenGL context|"
        r"Unable to find a supported OpenGL core profile", re.I),
     "Unity nie mógł użyć serwera X / OpenGL. Sprawdź DISPLAY (domyślnie :3) i czy "
     "bieg nie jest w sandboksie bez dostępu do /tmp/.X11-unix."),
    ("tylko-odczyt", re.compile(r"Read-only file system|Permission denied.*(?:Library|Temp|Logs)", re.I),
     "System plików tylko do odczytu albo brak praw zapisu (typowe dla sandboksa Codexa). "
     "Unity musi pisać do Library/, Temp/ i katalogu logów."),
    ("projekt-otwarty", re.compile(
        r"another Unity instance is running with this project open|"
        r"Multiple Unity instances cannot open the same project", re.I),
     "Ten projekt jest już otwarty przez inny Unity (Temp/UnityLockfile). "
     "Poczekaj na jego koniec; nie usuwaj blokady na ślepo."),
    ("kompilacja", re.compile(
        r"Scripts have compiler errors|error CS\d{4}|"
        r"compilation errors? .*(?:prevent|must be fixed)", re.I),
     "Błędy kompilacji C# — Unity nie uruchomił testów/metody. Pierwsze błędy CS są niżej."),
    ("brak-metody", re.compile(
        r"executeMethod method .* (?:could not be found|not found)|"
        r"executeMethod class .* could not be found", re.I),
     "Nie znaleziono metody z -executeMethod (zła nazwa klasy/metody albo kod nieskompilowany)."),
    ("pamiec", re.compile(r"Out of memory|Could not allocate memory|std::bad_alloc", re.I),
     "Brak pamięci w trakcie biegu Unity."),
]


class RunnerError(Exception):
    def __init__(self, code: int, message: str):
        super().__init__(message)
        self.code = code
        self.message = message


def now_str() -> str:
    return _dt.datetime.now().strftime("%H:%M:%S")


def say(msg: str) -> None:
    print(f"[unity-batch {now_str()}] {msg}", file=sys.stderr, flush=True)


# --- pamięć i procesy ---------------------------------------------------------
def read_available_gb(meminfo_path: str | None = None) -> float:
    """MemAvailable w GiB (to samo co kolumna `available` w `free`).

    W testach ścieżkę podmienia zmienna UNITY_BATCH_MEMINFO."""
    path = meminfo_path or os.environ.get("UNITY_BATCH_MEMINFO") or "/proc/meminfo"
    with open(path, encoding="ascii", errors="replace") as fh:
        for line in fh:
            if line.startswith("MemAvailable:"):
                kib = int(line.split()[1])
                return kib / (1024 * 1024)
    raise RunnerError(EXIT_ENVIRONMENT, f"Nie umiem odczytać MemAvailable z {path}.")


def find_unity_processes(proc_root: str | None = None) -> list[int]:
    """PID-y procesów Editora Unity (bez Unity.Licensing.Client, UnityShaderCompiler, `unity mcp` itp.).

    W testach katalog /proc podmienia zmienna UNITY_BATCH_PROC_ROOT."""
    root = Path(proc_root or os.environ.get("UNITY_BATCH_PROC_ROOT") or "/proc")
    pids = []
    me = os.getpid()
    try:
        entries = list(root.iterdir())
    except OSError:
        return pids
    for entry in entries:
        if not entry.name.isdigit() or int(entry.name) == me:
            continue
        try:
            comm = (entry / "comm").read_text(errors="replace").strip()
        except OSError:
            continue
        try:
            argv0 = (entry / "cmdline").read_bytes().split(b"\0", 1)[0].decode(errors="replace")
        except OSError:
            argv0 = ""
        # Unity zmienia nazwę głównego wątku na "Unity Main Thre(ad)", więc samo comm=="Unity"
        # nie wystarcza; pierwsze słowo comm albo nazwa pliku argv[0] musi być dokładnie "Unity".
        first = comm.split()[0] if comm.split() else ""
        if first == "Unity" or os.path.basename(argv0) == "Unity":
            pids.append(int(entry.name))
    return sorted(pids)


# --- sandboks / środowisko --------------------------------------------------------
def sandbox_hints() -> list[str]:
    hints = []
    for var in ("CODEX_SANDBOX", "CODEX_SANDBOX_NETWORK_DISABLED", "CODEX_SANDBOX_ENV"):
        if os.environ.get(var):
            hints.append(f"zmienna {var}={os.environ[var]}")
    return hints


def check_writable(directory: Path) -> str | None:
    """Zwraca opis błędu, gdy w katalogu nie da się utworzyć pliku."""
    try:
        directory.mkdir(parents=True, exist_ok=True)
        probe = directory / f".unity-batch-probe-{os.getpid()}"
        probe.write_text("ok")
        probe.unlink()
        return None
    except OSError as exc:
        return f"{directory}: {exc.strerror or exc}"


def x_display_status(display: str) -> str | None:
    """None gdy wygląda dobrze, inaczej ostrzeżenie."""
    m = re.match(r"^[^:]*:(\d+)(?:\.\d+)?$", display or "")
    if not m:
        return f"DISPLAY={display!r} ma nietypowy format"
    if display.split(":")[0] not in ("", "unix", "localhost"):
        return None  # zdalny X — nie sprawdzamy
    x11_dir = os.environ.get("UNITY_BATCH_X11_DIR", "/tmp/.X11-unix")
    sock = Path(x11_dir) / f"X{m.group(1)}"
    if not sock.exists():
        return (f"brak gniazda serwera X {sock} dla DISPLAY={display} — "
                "Unity z -force-glcore może się wyłożyć (albo jesteś w sandboksie bez /tmp/.X11-unix)")
    return None


# --- blokada + czekanie ----------------------------------------------------------
class QueueLock:
    """Wspólna blokada flock (ta sama co `flock /workspace/koordynacja/unity-batch.lock`)."""

    def __init__(self, path: str):
        self.path = path
        self.fh = None

    def try_acquire(self) -> bool:
        if self.fh is None:
            Path(self.path).parent.mkdir(parents=True, exist_ok=True)
            self.fh = open(self.path, "a+")
        try:
            fcntl.flock(self.fh.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
            return True
        except OSError as exc:
            if exc.errno in (errno.EAGAIN, errno.EACCES, errno.EWOULDBLOCK):
                return False
            raise

    def release(self) -> None:
        if self.fh is not None:
            try:
                fcntl.flock(self.fh.fileno(), fcntl.LOCK_UN)
            finally:
                self.fh.close()
                self.fh = None


class InheritedLock:
    """Blokadę trzyma już przodek (UNITY_BATCH_LOCK_HELD) — nie bierzemy jej drugi raz."""

    def __init__(self, path: str, holder_pid: int):
        self.path = path
        self.holder_pid = holder_pid

    def try_acquire(self) -> bool:
        return True

    def release(self) -> None:
        pass


def lock_busy_reason(path: str) -> str:
    try:
        return lock_doctor.busy_reason(path)
    except Exception as exc:  # diagnostyka nie może zatrzymać kolejki
        return f"blokada {path} zajęta przez inny bieg (diagnoza niedostępna: {exc})"


def wait_for_slot(args, lock: QueueLock, label: str) -> dict:
    """Czeka (z limitem) aż: blokada wolna, RAM > próg i brak innego Unity.

    Po powrocie blokada jest TRZYMANA. Zwraca statystyki czekania."""
    start = time.monotonic()
    deadline = start + args.max_wait_min * 60.0
    last_log = -1e9
    reason = ""
    while True:
        elapsed = time.monotonic() - start
        if lock.try_acquire():
            ram = read_available_gb()
            others = find_unity_processes()
            if ram > args.min_ram_gb and not others:
                say(f"{label}: kolejka wolna, RAM available {ram:.1f} GB > {args.min_ram_gb:g} GB, "
                    f"brak innego Unity (czekano {elapsed/60:.1f} min)")
                return {"waited_s": round(elapsed, 1), "ram_gb_at_start": round(ram, 2)}
            lock.release()
            parts = []
            if ram <= args.min_ram_gb:
                parts.append(f"RAM available {ram:.1f} GB <= {args.min_ram_gb:g} GB")
            if others:
                parts.append(f"działa inny Unity (PID {', '.join(map(str, others))})")
            reason = "; ".join(parts)
        else:
            reason = lock_busy_reason(lock.path)
        if time.monotonic() >= deadline:
            raise RunnerError(
                EXIT_WAIT_TIMEOUT,
                f"Przekroczony limit czekania {args.max_wait_min:g} min ({label}). "
                f"Ostatni powód: {reason}. Unity NIE został uruchomiony w tej próbie. "
                f"Spróbuj później albo zwiększ --max-wait-min.")
        if elapsed - last_log >= args.log_every_s:
            say(f"{label}: czekam {elapsed/60:.1f}/{args.max_wait_min:g} min — {reason}")
            last_log = elapsed
        time.sleep(max(0.01, min(args.poll_s, deadline - time.monotonic())))


# --- komenda Unity -------------------------------------------------------------------
def build_command(args, unity_bin: str, log_path: Path, results_path: Path | None) -> list[str]:
    cmd = [unity_bin, "-batchmode"]
    if args.graphics == "glcore":
        cmd.append("-force-glcore")
    else:
        cmd.append("-nographics")
    cmd += ["-projectPath", str(args.project), "-logFile", str(log_path)]
    if args.mode in ("editmode", "playmode"):
        cmd += ["-runTests", "-testPlatform", "EditMode" if args.mode == "editmode" else "PlayMode",
                "-testResults", str(results_path)]
        if args.test_filter:
            cmd += ["-testFilter", args.test_filter]
        if args.test_category:
            cmd += ["-testCategory", args.test_category]
        if args.assembly_names:
            cmd += ["-assemblyNames", args.assembly_names]
    else:
        cmd += ["-executeMethod", args.method]
        if not args.no_quit:
            cmd.append("-quit")
    cmd += list(args.unity_args)
    return cmd


def build_env(args, out_dir: Path) -> dict:
    env = dict(os.environ)
    env["HOME"] = args.home
    env["DISPLAY"] = args.display
    env["UNITY_BATCH_RUNNER"] = "1"
    env["UNITY_BATCH_RUNNER_OUT"] = str(out_dir)
    return env


def run_unity(cmd: list[str], env: dict, stdout_path: Path, timeout_min: float | None) -> int:
    with open(stdout_path, "ab") as out:
        out.write(f"\n=== {now_str()} {shlex.join(cmd)}\n".encode())
        out.flush()
        proc = subprocess.Popen(cmd, env=env, stdout=out, stderr=subprocess.STDOUT,
                                stdin=subprocess.DEVNULL, start_new_session=True)
        _CURRENT["proc"] = proc
        try:
            return proc.wait(timeout=timeout_min * 60 if timeout_min else None)
        except subprocess.TimeoutExpired:
            say(f"Unity przekroczył --run-timeout-min={timeout_min:g}; wysyłam SIGTERM")
            _terminate(proc)
            raise RunnerError(EXIT_UNITY_ERROR,
                              f"Unity działał dłużej niż {timeout_min:g} min i został zatrzymany.")
        finally:
            _CURRENT["proc"] = None


_CURRENT: dict = {"proc": None}


def _terminate(proc: subprocess.Popen) -> None:
    try:
        os.killpg(proc.pid, signal.SIGTERM)
        proc.wait(timeout=30)
    except (ProcessLookupError, subprocess.TimeoutExpired):
        try:
            os.killpg(proc.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass


def _on_signal(signum, _frame):
    proc = _CURRENT.get("proc")
    if proc is not None and proc.poll() is None:
        say(f"sygnał {signum}: zatrzymuję Unity PID {proc.pid}")
        _terminate(proc)
    raise RunnerError(EXIT_INTERRUPTED, f"Przerwane sygnałem {signum}.")


def normalize_rc(rc: int) -> int:
    """Popen zwraca -9 dla SIGKILL; powłoka pokazuje 137."""
    return 128 - rc if rc < 0 else rc


# --- diagnoza logu ---------------------------------------------------------------------
def read_text(path: Path, limit: int = 8_000_000) -> str:
    try:
        with open(path, "rb") as fh:
            data = fh.read(limit + 1)
        if len(data) > limit:  # ogon jest ważniejszy niż początek
            with open(path, "rb") as fh:
                fh.seek(-limit, os.SEEK_END)
                data = fh.read()
        return data.decode("utf-8", errors="replace")
    except OSError:
        return ""


def diagnose_log(text: str) -> list[dict]:
    found = []
    for category, rx, explanation in LOG_PATTERNS:
        lines = [ln.strip()[:300] for ln in text.splitlines() if rx.search(ln)]
        if lines:
            found.append({"kategoria": category, "wyjasnienie": explanation, "linie": lines[:5]})
    return found


# --- streszczenie NUnit ------------------------------------------------------------------
def summarize_nunit(xml_path: Path) -> dict:
    """Streszcza plik NUnit 3 (format Unity Test Framework)."""
    root = ET.parse(xml_path).getroot()
    run = root if root.tag == "test-run" else root.find(".//test-run")
    if run is None:
        run = root
    cases = list(root.iter("test-case"))

    def attr_int(name, default=None):
        val = run.get(name)
        try:
            return int(val)
        except (TypeError, ValueError):
            return default

    passed = sum(1 for c in cases if c.get("result") == "Passed")
    failed_cases = [c for c in cases if c.get("result") == "Failed"]
    skipped = sum(1 for c in cases if c.get("result") in ("Skipped", "Ignored"))
    inconclusive = sum(1 for c in cases if c.get("result") == "Inconclusive")
    total = attr_int("total", len(cases))
    if total is None or (total == 0 and cases):
        total = len(cases)
    failures = []
    for c in failed_cases:
        msg = (c.findtext("failure/message") or c.findtext(".//message") or "").strip()
        stack = (c.findtext("failure/stack-trace") or "").strip()
        failures.append({
            "nazwa": c.get("fullname") or c.get("name") or "?",
            "komunikat": msg[:2000],
            "stos": "\n".join(stack.splitlines()[:6]),
            "czas_s": _float(c.get("duration")),
        })
    duration = _float(run.get("duration"))
    if duration is None:
        duration = round(sum(_float(c.get("duration")) or 0 for c in cases), 3)
    return {
        "razem": total,
        "pass": attr_int("passed", passed) if run.get("passed") is not None else passed,
        "fail": attr_int("failed", len(failed_cases)) if run.get("failed") is not None else len(failed_cases),
        "pominiete": attr_int("skipped", skipped) if run.get("skipped") is not None else skipped,
        "niejednoznaczne": attr_int("inconclusive", inconclusive) if run.get("inconclusive") is not None else inconclusive,
        "wynik_nunit": run.get("result"),
        "czas_s": duration,
        "start": run.get("start-time"),
        "koniec": run.get("end-time"),
        "faile": failures,
    }


def _float(val):
    try:
        return round(float(val), 3)
    except (TypeError, ValueError):
        return None


def format_summary(s: dict, mode: str) -> str:
    lines = [f"Testy {mode}: {s['pass']}/{s['razem']} PASS, FAIL {s['fail']}, "
             f"pominięte {s['pominiete']}, niejednoznaczne {s['niejednoznaczne']}, "
             f"czas {s['czas_s']} s (NUnit: {s['wynik_nunit']})"]
    for f in s["faile"]:
        lines.append(f"  FAIL {f['nazwa']}: {f['komunikat'].splitlines()[0] if f['komunikat'] else '(brak komunikatu)'}")
    return "\n".join(lines)


# --- główna logika ---------------------------------------------------------------------------
def parse_args(argv):
    p = argparse.ArgumentParser(
        prog="unity_batch.py",
        description="Wspólny runner Unity batchmode (testy EditMode/PlayMode, -executeMethod).",
        epilog="Argumenty po '--' trafiają wprost do Unity. Kody wyjścia: README.md.")
    p.add_argument("mode", choices=["editmode", "playmode", "execute"])
    p.add_argument("--project", default=None,
                   help="katalog projektu Unity (domyślnie: korzeń repo, w którym leży skrypt)")
    p.add_argument("--method", help="tryb execute: Klasa.Metoda dla -executeMethod")
    p.add_argument("--test-filter", help="-testFilter (nazwy/regex testów, rozdzielone ';')")
    p.add_argument("--test-category", help="-testCategory")
    p.add_argument("--assembly-names", help="-assemblyNames (asemblery testów, rozdzielone ';')")
    p.add_argument("--require", action="append", default=[], metavar="PATH",
                   help="plik/katalog, który musi istnieć przed startem (można wielokrotnie)")
    p.add_argument("--min-ram-gb", type=float, default=4.0,
                   help="start dopiero gdy MemAvailable > próg w GB (domyślnie 4)")
    p.add_argument("--max-wait-min", type=float, default=90.0,
                   help="maks. czekanie na kolejkę/RAM w minutach (domyślnie 90)")
    p.add_argument("--poll-s", type=float, default=20.0, help="co ile sekund sprawdzać (domyślnie 20)")
    p.add_argument("--log-every-s", type=float, default=240.0,
                   help="co ile sekund wypisać, na co czekamy (domyślnie 240)")
    p.add_argument("--run-timeout-min", type=float, default=None,
                   help="opcjonalny limit czasu samego biegu Unity")
    p.add_argument("--out-dir", help="katalog na log/XML/JSON (domyślnie <projekt>/Logs/UnityBatch/<czas>-<tryb>)")
    p.add_argument("--lock", default=os.environ.get("UNITY_BATCH_LOCK", DEFAULT_LOCK),
                   help=f"plik blokady flock (domyślnie {DEFAULT_LOCK})")
    p.add_argument("--display", default=os.environ.get("UNITY_BATCH_DISPLAY", DEFAULT_DISPLAY),
                   help="DISPLAY dla Unity (domyślnie :3)")
    p.add_argument("--home", default=DEFAULT_HOME, help="HOME dla Unity (domyślnie /home/box)")
    p.add_argument("--graphics", choices=["glcore", "nographics"], default="glcore",
                   help="glcore = -force-glcore (domyślnie), nographics = -nographics")
    p.add_argument("--no-quit", action="store_true", help="tryb execute: nie dodawaj -quit")
    p.add_argument("--no-retry", action="store_true", help="nie ponawiaj po 137")
    p.add_argument("--dry-run", action="store_true", help="wypisz komendę i nic nie uruchamiaj")
    p.add_argument("unity_args", nargs="*", help="dodatkowe argumenty Unity (po --)")
    args = p.parse_args(argv)
    if args.mode == "execute" and not args.method:
        p.error("tryb execute wymaga --method Klasa.Metoda")
    if args.mode != "execute" and args.method:
        p.error("--method działa tylko w trybie execute")
    if args.max_wait_min < 0 or args.poll_s <= 0:
        p.error("--max-wait-min musi być >= 0, a --poll-s > 0")
    if args.project is None:
        args.project = str(Path(__file__).resolve().parents[2])
    args.project = str(Path(args.project).resolve())
    return args


def main(argv=None) -> int:
    try:
        args = parse_args(sys.argv[1:] if argv is None else argv)
    except SystemExit as exc:
        return EXIT_USAGE if exc.code not in (0, None) else 0
    try:
        return _main(args)
    except RunnerError as err:
        say(f"BŁĄD [{err.code}: {EXIT_DESCRIPTIONS.get(err.code, '?')}] {err.message}")
        return err.code
    except KeyboardInterrupt:
        say("przerwane (Ctrl+C)")
        return EXIT_INTERRUPTED


def _main(args) -> int:
    stamp = _dt.datetime.now().strftime("%Y%m%d-%H%M%S")
    out_dir = Path(args.out_dir).resolve() if args.out_dir else Path(args.project) / "Logs" / "UnityBatch" / f"{stamp}-{args.mode}"
    log_path = out_dir / "unity.log"
    results_path = out_dir / "results.xml" if args.mode != "execute" else None
    summary_path = out_dir / "summary.json"
    unity_bin = os.environ.get("UNITY_BIN") or DEFAULT_UNITY
    cmd = build_command(args, unity_bin, log_path, results_path)

    # 1. wejścia — zanim zajmiemy kolejkę
    missing = [r for r in args.require if not Path(r).exists()]
    if args.dry_run:
        print(f"HOME={shlex.quote(args.home)} DISPLAY={shlex.quote(args.display)} UNITY_BATCH_RUNNER=1 "
              f"{shlex.join(cmd)}", flush=True)
        print(f"# blokada: {args.lock}; start gdy RAM available > {args.min_ram_gb:g} GB i brak innego Unity; "
              f"limit czekania {args.max_wait_min:g} min; wyniki: {out_dir}", flush=True)
    if missing:
        raise RunnerError(EXIT_MISSING_INPUT,
                          "Brak wymaganych plików wejściowych (kolejka Unity nie została zajęta):\n  - "
                          + "\n  - ".join(missing)
                          + "\nSkopiuj/wygeneruj je i uruchom ponownie.")
    if not Path(args.project, "ProjectSettings").is_dir() or not Path(args.project, "Assets").is_dir():
        raise RunnerError(EXIT_USAGE, f"{args.project} nie wygląda na projekt Unity (brak Assets/ lub ProjectSettings/).")
    if args.dry_run:
        return EXIT_OK

    # 2. środowisko — też przed kolejką
    if not (os.path.isfile(unity_bin) and os.access(unity_bin, os.X_OK)):
        raise RunnerError(EXIT_NO_UNITY, f"Nie ma wykonywalnego Unity: {unity_bin} (ustaw UNITY_BIN).")
    hints = sandbox_hints()
    if hints:
        say("UWAGA: wygląda na sandboks Codexa (" + ", ".join(hints) + "). Unity zwykle kończy się tu "
            "kodem 1 (licencja/X). Jeśli się nie uda — uruchom poza sandboksem.")
    for directory in (out_dir, Path(args.project) / "Library", Path(args.project) / "Temp"):
        problem = check_writable(directory)
        if problem:
            raise RunnerError(EXIT_ENVIRONMENT,
                              f"Brak prawa zapisu ({problem}). To typowe dla sandboksa Codexa z systemem "
                              "plików tylko do odczytu — uruchom runner poza sandboksem.")
    if args.graphics == "glcore":
        warn = x_display_status(args.display)
        if warn:
            say("UWAGA: " + warn)

    env = build_env(args, out_dir)
    stdout_path = out_dir / "unity-stdout.log"
    summary: dict = {"tryb": args.mode, "projekt": args.project, "komenda": cmd, "log": str(log_path),
                     "proby": [], "kod_wyjscia": None}

    for sig in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(sig, _on_signal)

    pf = lock_doctor.preflight(args.lock)
    if pf.action == "nested-error":
        summary.update({"kod_wyjscia": EXIT_LOCK_NESTED, "opis_kodu": EXIT_DESCRIPTIONS[EXIT_LOCK_NESTED],
                        "komunikat": pf.message,
                        "blokada": {"tryb": "zagniezdzona", "pid": pf.held_by,
                                    "wlasciciele": [h.describe() for h in pf.holders]}})
        out_dir.mkdir(parents=True, exist_ok=True)
        summary_path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
        raise RunnerError(EXIT_LOCK_NESTED, pf.message)
    if pf.action == "inherited":
        say(pf.message)
        lock = InheritedLock(args.lock, pf.held_by)
        summary["blokada"] = {"tryb": "odziedziczona", "pid": pf.held_by}
    else:
        lock = QueueLock(args.lock)
        env[lock_doctor.HELD_ENV] = lock_doctor.held_env_value(os.getpid(), args.lock)
        summary["blokada"] = {"tryb": "wlasna", "pid": os.getpid()}
    attempts = 1 if args.no_retry else 2
    rc = None
    try:
        rc = _run_attempts(args, lock, attempts, cmd, env, stdout_path, results_path, summary)
    except RunnerError as err:
        summary.update({"kod_wyjscia": err.code, "opis_kodu": EXIT_DESCRIPTIONS.get(err.code),
                        "komunikat": err.message})
        summary_path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
        raise

    code, message = evaluate(args, rc, log_path, stdout_path, results_path, summary)
    summary["kod_wyjscia"] = code
    summary["opis_kodu"] = EXIT_DESCRIPTIONS.get(code)
    summary["komunikat"] = message
    summary_path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    stream = sys.stdout if code == EXIT_OK else sys.stderr
    print(message, file=stream, flush=True)
    print(f"Streszczenie JSON: {summary_path}\nLog Unity: {log_path}", file=stream, flush=True)
    return code


def _run_attempts(args, lock, attempts, cmd, env, stdout_path, results_path, summary) -> int:
    """Czekanie + bieg Unity; jedno ponowienie po 137. Zwraca znormalizowany kod Unity."""
    rc = None
    try:
        for attempt in range(1, attempts + 1):
            label = f"próba {attempt}/{attempts}"
            stats = wait_for_slot(args, lock, label)
            if results_path is not None and results_path.exists():
                results_path.unlink()
            say(f"{label}: start Unity — {shlex.join(cmd)}")
            t0 = time.monotonic()
            try:
                rc = normalize_rc(run_unity(cmd, env, stdout_path, args.run_timeout_min))
            finally:
                lock.release()
            dur = round(time.monotonic() - t0, 1)
            summary["proby"].append({"proba": attempt, "kod_unity": rc, "czas_s": dur, **stats})
            say(f"{label}: Unity zakończył się kodem {rc} po {dur:.0f} s")
            if rc == 137 and attempt < attempts:
                say("kod 137 = SIGKILL (najczęściej OOM killer). Ponawiam JEDEN raz po ponownym odczekaniu na RAM.")
                continue
            break
    finally:
        lock.release()
    return rc


def evaluate(args, rc, log_path, stdout_path, results_path, summary) -> tuple[int, str]:
    log_text = read_text(log_path) + "\n" + read_text(stdout_path)
    diags = diagnose_log(log_text)
    summary["diagnoza"] = diags
    diag_txt = "".join(f"\n  [{d['kategoria']}] {d['wyjasnienie']}\n      np.: {d['linie'][0]}" for d in diags)

    if rc == 137:
        return EXIT_KILLED, ("Unity zabity sygnałem SIGKILL (137) także po jednym ponowieniu — "
                             "prawdopodobnie OOM killer. Zwolnij RAM albo podnieś --min-ram-gb." + diag_txt)

    if args.mode in ("editmode", "playmode"):
        if results_path is not None and results_path.exists() and results_path.stat().st_size > 0:
            try:
                s = summarize_nunit(results_path)
            except ET.ParseError as exc:
                return EXIT_NO_RESULTS, f"Nieczytelny XML wyników {results_path}: {exc}" + diag_txt
            summary["testy"] = s
            text = format_summary(s, args.mode)
            if s["razem"] == 0:
                return EXIT_NO_RESULTS, text + "\nZero testów — filtr/asemblery nic nie wybrały."
            if s["fail"] > 0 or s["pass"] + s["pominiete"] + s["niejednoznaczne"] < s["razem"]:
                return EXIT_TESTS_FAILED, text
            if s["pominiete"] or s["niejednoznaczne"]:
                return EXIT_TESTS_FAILED, text + "\nNie wszystkie testy PASS (pominięte/niejednoznaczne)."
            return EXIT_OK, text
        # brak XML
        return _env_or_error(rc, diags, diag_txt,
                             f"Brak pliku wyników {results_path} (Unity kod {rc}).", EXIT_NO_RESULTS)

    if rc == 0:
        return EXIT_OK, f"executeMethod {args.method}: OK (kod 0)."
    return _env_or_error(rc, diags, diag_txt, f"executeMethod {args.method}: Unity kod {rc}.", EXIT_UNITY_ERROR)


def _env_or_error(rc, diags, diag_txt, base, fallback) -> tuple[int, str]:
    cats = {d["kategoria"] for d in diags}
    if cats & {"licencja", "display", "tylko-odczyt"}:
        hint = ""
        if sandbox_hints():
            hint = "\n  Wykryto zmienne sandboksa Codexa — to najpewniej przyczyna."
        return EXIT_ENVIRONMENT, base + " Przyczyna: problem środowiska." + diag_txt + hint
    if rc == 1 and not diags and sandbox_hints():
        return EXIT_ENVIRONMENT, (base + " Kod 1 bez czytelnej przyczyny w logu przy zmiennych sandboksa "
                                  "Codexa — najpewniej brak licencji/X w sandboksie. Uruchom poza sandboksem.")
    if rc == 0 and fallback == EXIT_NO_RESULTS:
        return EXIT_NO_RESULTS, base + diag_txt
    return (EXIT_UNITY_ERROR if rc not in (0, None) else fallback), base + (diag_txt or " Zobacz log Unity.")


if __name__ == "__main__":
    sys.exit(main())
