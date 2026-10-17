#!/usr/bin/env python3
"""LockDoctor (narzędzie nr 16): kto trzyma blokadę Unity i czy to nie zakleszczenie.

Wspólna blokada kolejki Unity to `flock` na /workspace/koordynacja/unity-batch.lock.
17.10 07:49–08:04 skrypt owinął `review-w2.sh` zewnętrznym `flock`, a w środku
`review-batch.sh` brał ten sam lock drugi raz → pętla exit 74 / sleep 240, a osierocony
`sleep` (dziedziczony deskryptor) trzymał blokadę dalej. Ten moduł:

* znajduje WSZYSTKICH właścicieli blokady: wpisy /proc/locks + procesy z otwartym
  deskryptorem tego pliku (dziedziczony fd = też trzyma flock), z PID, komendą, czasem
  startu, rodzicem, flagą „przodek mnie” i „osierocony”;
* rozpoznaje zagnieżdżenie: zmienna UNITY_BATCH_LOCK_HELD=<pid> ustawiana przez
  właściciela → zagnieżdżony skrypt nie bierze blokady drugi raz;
* gdy blokadę trzyma mój przodek bez tej zmiennej → natychmiastowy błąd z instrukcją
  (kod 11) zamiast czekania w kółko.

Tylko stdlib. CLI:
  lock_doctor.py status [--lock PATH] [--json]
  lock_doctor.py exec [--lock PATH] [-w SEK] [-E KOD] -- KOMENDA...   (zamiennik `flock -E -w`)
"""
from __future__ import annotations

import argparse
import errno
import fcntl
import json
import os
import subprocess
import sys
import time
from dataclasses import asdict, dataclass, field
from pathlib import Path

DEFAULT_LOCK = "/workspace/koordynacja/unity-batch.lock"
HELD_ENV = "UNITY_BATCH_LOCK_HELD"      # "<pid>" albo "<pid>:<ścieżka>"
EXIT_NESTED = 11                       # przodek trzyma blokadę bez UNITY_BATCH_LOCK_HELD
EXIT_BUSY_DEFAULT = 1                  # jak flock(1) bez -E


def _proc_root() -> Path:
    return Path(os.environ.get("UNITY_BATCH_LOCK_PROC_ROOT") or "/proc")


def _locks_file() -> Path:
    return Path(os.environ.get("UNITY_BATCH_PROC_LOCKS") or (_proc_root() / "locks"))


@dataclass
class Holder:
    pid: int
    ppid: int | None
    comm: str
    cmdline: str
    started: str | None          # czas startu (lokalny), gdy znany
    age_s: float | None
    via: list[str] = field(default_factory=list)   # "proc-locks" / "fd"
    ancestor_of_me: bool = False
    orphaned: bool = False
    is_me: bool = False

    def describe(self) -> str:
        bits = [f"PID {self.pid} ({self.comm})"]
        if self.started:
            bits.append(f"od {self.started}")
        if self.ppid is not None:
            bits.append(f"rodzic {self.ppid}")
        flags = []
        if self.is_me:
            flags.append("to ten proces")
        elif self.ancestor_of_me:
            flags.append("PRZODEK tego procesu")
        if self.orphaned:
            flags.append("OSIEROCONY" + (" (rodzic 1)" if self.ppid == 1 else " (właściciel flocka nie żyje)"))
        if flags:
            bits.append(", ".join(flags))
        cmd = self.cmdline if len(self.cmdline) <= 160 else self.cmdline[:157] + "..."
        return "; ".join(bits) + f" — {cmd}"


# --- odczyt /proc -------------------------------------------------------------
def _read(path: Path, binary=False):
    try:
        return path.read_bytes() if binary else path.read_text(errors="replace")
    except OSError:
        return None


def _stat_fields(pid: int) -> list[str] | None:
    raw = _read(_proc_root() / str(pid) / "stat")
    if not raw:
        return None
    # comm w nawiasach może zawierać spacje — tniemy po ostatnim ')'
    rpar = raw.rfind(")")
    if rpar < 0:
        return None
    return [raw[: raw.find("(")].strip(), raw[raw.find("(") + 1: rpar]] + raw[rpar + 2:].split()


def parent_of(pid: int) -> int | None:
    f = _stat_fields(pid)
    if not f or len(f) < 4:
        return None
    try:
        return int(f[3])
    except ValueError:
        return None


def ancestors(pid: int | None = None, limit: int = 256) -> list[int]:
    """Łańcuch przodków (bez samego pid), od rodzica w górę do 1."""
    pid = os.getpid() if pid is None else pid
    out: list[int] = []
    cur = pid
    for _ in range(limit):
        ppid = parent_of(cur)
        if not ppid or ppid == cur or ppid in out:
            break
        out.append(ppid)
        if ppid == 1:
            break
        cur = ppid
    return out


def _btime() -> float | None:
    raw = _read(_proc_root() / "stat")
    if not raw:
        return None
    for line in raw.splitlines():
        if line.startswith("btime "):
            return float(line.split()[1])
    return None


def _start_epoch(pid: int) -> float | None:
    f = _stat_fields(pid)
    bt = _btime()
    if not f or bt is None or len(f) < 22:
        return None
    try:
        ticks = int(f[21])
    except ValueError:
        return None
    return bt + ticks / os.sysconf("SC_CLK_TCK")


def _describe_pid(pid: int) -> Holder:
    f = _stat_fields(pid)
    comm = f[1] if f else (_read(_proc_root() / str(pid) / "comm") or "?").strip()
    cmd_raw = _read(_proc_root() / str(pid) / "cmdline", binary=True) or b""
    cmdline = " ".join(p.decode(errors="replace") for p in cmd_raw.split(b"\0") if p) or f"[{comm}]"
    ppid = parent_of(pid)
    st = _start_epoch(pid)
    started = time.strftime("%H:%M:%S", time.localtime(st)) if st else None
    age = round(time.time() - st, 1) if st else None
    return Holder(pid=pid, ppid=ppid, comm=comm, cmdline=cmdline, started=started, age_s=age,
                  orphaned=(ppid == 1))


def _dev_ino(lock_path: str) -> tuple[int, int, int] | None:
    try:
        st = os.stat(lock_path)
    except OSError:
        return None
    return os.major(st.st_dev), os.minor(st.st_dev), st.st_ino


def proc_locks_pids(lock_path: str) -> tuple[list[int], list[int]]:
    """(trzymający, czekający) wg /proc/locks dla inode pliku blokady."""
    key = _dev_ino(lock_path)
    raw = _read(_locks_file())
    if key is None or not raw:
        return [], []
    major, minor, ino = key
    holders, waiters = [], []
    for line in raw.splitlines():
        parts = line.split()
        waiting = "->" in parts
        parts = [p for p in parts if p != "->"]
        # "1: FLOCK ADVISORY WRITE 9543 fe:10:1557403 0 EOF"
        if len(parts) < 6 or parts[1] != "FLOCK":
            continue
        try:
            pid = int(parts[4])
            maj, mnr, i = parts[5].split(":")
            if (int(maj, 16), int(mnr, 16), int(i)) != (major, minor, ino):
                continue
        except ValueError:
            continue
        (waiters if waiting else holders).append(pid)
    return sorted(set(holders)), sorted(set(waiters))


def fd_pids(lock_path: str) -> tuple[list[int], list[int]]:
    """(trzymający, tylko-otwarte): procesy z deskryptorem pliku blokady.

    Dziedziczony fd (np. osierocony `sleep` po `flock`) też trzyma flock — rozpoznajemy to
    po wierszu `lock:` w /proc/PID/fdinfo/FD. Deskryptor bez tego wiersza = proces czeka
    albo tylko otworzył plik (np. runner w pętli czekania)."""
    key = _dev_ino(lock_path)
    if key is None:
        return [], []
    real = os.path.realpath(lock_path)
    holding, open_only = [], []
    try:
        entries = list(_proc_root().iterdir())
    except OSError:
        return [], []
    for entry in entries:
        if not entry.name.isdigit():
            continue
        try:
            fds = list((entry / "fd").iterdir())
        except OSError:
            continue
        state = None
        for fd in fds:
            try:
                target = os.readlink(fd)
            except OSError:
                continue
            if target not in (real, lock_path):
                continue
            info = _read(entry / "fdinfo" / fd.name) or ""
            if any(line.startswith("lock:") and "FLOCK" in line for line in info.splitlines()):
                state = "holding"
                break
            state = state or "open"
        if state == "holding":
            holding.append(int(entry.name))
        elif state == "open":
            open_only.append(int(entry.name))
    return sorted(holding), sorted(open_only)


def lock_is_free(lock_path: str) -> bool:
    """Próba LOCK_NB na nowym deskryptorze (nie zostawia blokady)."""
    try:
        fh = open(lock_path, "a+")
    except OSError:
        return False
    try:
        fcntl.flock(fh.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
        fcntl.flock(fh.fileno(), fcntl.LOCK_UN)
        return True
    except OSError as exc:
        if exc.errno in (errno.EAGAIN, errno.EACCES, errno.EWOULDBLOCK):
            return False
        raise
    finally:
        fh.close()


def holders(lock_path: str, me: int | None = None) -> list[Holder]:
    me = os.getpid() if me is None else me
    anc = set(ancestors(me))
    locked, _ = proc_locks_pids(lock_path)
    with_fd, _ = fd_pids(lock_path)
    alive = {p for p in set(locked) | set(with_fd) if (_proc_root() / str(p)).exists()}
    # /proc/locks podaje PID, który WZIĄŁ blokadę; gdy on nie żyje, a fd trzyma potomek,
    # to ten potomek jest sierotą po flocku (niezależnie od subreapera).
    dead_locker = any(p not in alive for p in locked)
    out = []
    for pid in sorted(alive):
        h = _describe_pid(pid)
        if dead_locker and pid not in locked:
            h.orphaned = True
        if pid in locked:
            h.via.append("proc-locks")
        if pid in with_fd:
            h.via.append("fd")
        h.is_me = pid == me
        h.ancestor_of_me = pid in anc
        out.append(h)
    return out


# --- zagnieżdżenie ---------------------------------------------------------------
def parse_held_env(value: str | None, lock_path: str) -> int | None:
    """PID z UNITY_BATCH_LOCK_HELD, jeśli dotyczy tej blokady."""
    if not value:
        return None
    pid_s, _, path = value.partition(":")
    if path and os.path.realpath(path) != os.path.realpath(lock_path):
        return None
    try:
        return int(pid_s)
    except ValueError:
        return None


@dataclass
class Preflight:
    action: str                    # "acquire" | "inherited" | "nested-error"
    message: str
    holders: list[Holder]
    held_by: int | None = None

    def to_json(self) -> dict:
        d = asdict(self)
        return d


def preflight(lock_path: str, env: dict | None = None, me: int | None = None) -> Preflight:
    """Decyzja przed wzięciem blokady.

    * "inherited": UNITY_BATCH_LOCK_HELD wskazuje żywego przodka (albo mnie), który
      trzyma blokadę → NIE brać jej drugi raz.
    * "nested-error": blokadę trzyma mój przodek, ale bez zmiennej → każde czekanie to
      zakleszczenie; natychmiastowy błąd.
    * "acquire": normalna ścieżka (blokada wolna albo trzyma ją ktoś obcy — czekać).
    """
    env = os.environ if env is None else env
    me = os.getpid() if me is None else me
    hs = holders(lock_path, me=me)
    anc = set(ancestors(me)) | {me}
    held_pid = parse_held_env(env.get(HELD_ENV), lock_path)
    if held_pid is not None:
        if held_pid in anc and any(h.pid in anc for h in hs):
            return Preflight("inherited",
                             f"blokadę {lock_path} trzyma już przodek PID {held_pid} ({HELD_ENV}) — "
                             "nie biorę jej drugi raz", hs, held_by=held_pid)
        stale = (f"{HELD_ENV}={env.get(HELD_ENV)} nieaktualne (PID {held_pid} nie jest przodkiem "
                 "albo nie trzyma blokady) — ignoruję")
    else:
        stale = ""
    anc_holders = [h for h in hs if h.ancestor_of_me and not h.is_me]
    if anc_holders:
        who = "\n  - ".join(h.describe() for h in anc_holders)
        msg = (f"ZAKLESZCZENIE: blokadę {lock_path} trzyma PRZODEK tego procesu:\n  - {who}\n"
               "Ten skrypt jest uruchomiony pod zewnętrznym `flock` i sam próbuje wziąć ten sam lock — "
               "czekałby w nieskończoność. Napraw: usuń zewnętrzny `flock` (review-w2.sh / review-batch.sh "
               "same biorą blokadę) albo uruchamiaj przez `lock_doctor.py exec`, który ustawia "
               f"{HELD_ENV} dla procesów potomnych.")
        if stale:
            msg = stale + "\n" + msg
        return Preflight("nested-error", msg, hs, held_by=anc_holders[0].pid)
    msg = "blokada wolna" if not hs else "blokadę trzyma inny bieg: " + "; ".join(h.describe() for h in hs)
    if stale:
        msg = stale + "; " + msg
    return Preflight("acquire", msg, hs)


def busy_reason(lock_path: str) -> str:
    """Krótki opis do logu czekania: kto trzyma, czy osierocony (z podpowiedzią)."""
    hs = [h for h in holders(lock_path) if not h.is_me]
    if not hs:
        return f"blokada {lock_path} zajęta (właściciel niewidoczny — inna przestrzeń PID/sandboks?)"
    parts = []
    for h in hs:
        d = h.describe()
        if h.orphaned and "proc-locks" not in h.via:
            d += " ← osierocony proces trzyma odziedziczony deskryptor; sprawdź i zakończ: kill " + str(h.pid)
        parts.append(d)
    return f"blokada {lock_path} zajęta przez inny bieg: " + " | ".join(parts)


def held_env_value(pid: int, lock_path: str) -> str:
    return f"{pid}:{os.path.realpath(lock_path)}"


# --- CLI --------------------------------------------------------------------------
def _cmd_status(a) -> int:
    hs = holders(a.lock)
    _, waiters = proc_locks_pids(a.lock)
    _, open_only = fd_pids(a.lock)
    free = lock_is_free(a.lock) if os.path.exists(a.lock) else True
    pf = preflight(a.lock)
    if a.json:
        print(json.dumps({"blokada": a.lock, "wolna": free, "wlasciciele": [asdict(h) for h in hs],
                          "czekajacy_pid": waiters, "otwarte_bez_blokady_pid": open_only, "decyzja": pf.action, "komunikat": pf.message},
                         ensure_ascii=False, indent=2))
    else:
        print(f"Blokada: {a.lock} — {'WOLNA' if free else 'ZAJĘTA'}")
        for h in hs:
            print("  trzyma: " + h.describe() + f" [{'+'.join(h.via)}]")
        if waiters:
            print("  czekają (flock): PID " + ", ".join(map(str, waiters)))
        if open_only:
            print("  plik otwarty bez blokady (czekają/sprawdzają): PID " + ", ".join(map(str, open_only)))
        print(f"Decyzja dla tego procesu: {pf.action} — {pf.message}")
    return EXIT_NESTED if pf.action == "nested-error" else 0


def _cmd_exec(a) -> int:
    cmd = a.command
    if cmd and cmd[0] == "--":
        cmd = cmd[1:]
    if not cmd:
        print("lock_doctor exec: brak komendy po --", file=sys.stderr)
        return 2
    pf = preflight(a.lock)
    if pf.action == "inherited":
        print(f"[lock-doctor] {pf.message}", file=sys.stderr, flush=True)
        return subprocess.call(cmd)
    if pf.action == "nested-error":
        print(f"[lock-doctor] {pf.message}", file=sys.stderr, flush=True)
        return EXIT_NESTED
    Path(a.lock).parent.mkdir(parents=True, exist_ok=True)
    fh = open(a.lock, "a+")
    deadline = None if a.wait is None else time.monotonic() + a.wait
    last = -1e9
    while True:
        try:
            fcntl.flock(fh.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
            break
        except OSError as exc:
            if exc.errno not in (errno.EAGAIN, errno.EACCES, errno.EWOULDBLOCK):
                raise
        now = time.monotonic()
        if deadline is not None and now >= deadline:
            print(f"[lock-doctor] nie doczekano się blokady w {a.wait:g} s — {busy_reason(a.lock)}",
                  file=sys.stderr, flush=True)
            fh.close()
            return a.conflict_exit_code
        if now - last >= a.log_every:
            print(f"[lock-doctor] czekam — {busy_reason(a.lock)}", file=sys.stderr, flush=True)
            last = now
        time.sleep(a.poll)
    env = dict(os.environ)
    env[HELD_ENV] = held_env_value(os.getpid(), a.lock)
    try:
        # fd blokady NIE przechodzi do potomków (close_fds) — osierocony potomek nie zatrzyma kolejki
        return subprocess.call(cmd, env=env, close_fds=True)
    finally:
        fcntl.flock(fh.fileno(), fcntl.LOCK_UN)
        fh.close()


def main(argv=None) -> int:
    p = argparse.ArgumentParser(description="LockDoctor: właściciel blokady Unity i ochrona przed zagnieżdżeniem")
    sub = p.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("status", help="kto trzyma blokadę")
    s.add_argument("--lock", default=os.environ.get("UNITY_BATCH_LOCK", DEFAULT_LOCK))
    s.add_argument("--json", action="store_true")
    e = sub.add_parser("exec", help="uruchom komendę pod blokadą (zamiennik flock -E -w)")
    e.add_argument("--lock", default=os.environ.get("UNITY_BATCH_LOCK", DEFAULT_LOCK))
    e.add_argument("-w", "--wait", type=float, default=None, help="maks. sekund czekania (domyślnie bez limitu)")
    e.add_argument("-E", "--conflict-exit-code", type=int, default=EXIT_BUSY_DEFAULT)
    e.add_argument("--poll", type=float, default=0.5)
    e.add_argument("--log-every", type=float, default=60.0)
    e.add_argument("command", nargs=argparse.REMAINDER)
    a = p.parse_args(argv)
    return _cmd_status(a) if a.cmd == "status" else _cmd_exec(a)


if __name__ == "__main__":
    sys.exit(main())
