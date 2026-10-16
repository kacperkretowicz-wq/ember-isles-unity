"""Sterowanie pętlą; backend i poprawki są wymienne w testach bez Unity."""
import hashlib
import json
from contextlib import contextmanager
from datetime import datetime, timezone
import fcntl
from dataclasses import dataclass
from pathlib import Path
import tempfile

from .reports import markdown, write_json


class LoopError(RuntimeError):
    pass


@dataclass
class LoopConfig:
    repo: Path
    allowed: list
    protected: list
    output: Path
    review: Path
    max_rounds: int = 3


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def protected_hashes(paths):
    result = {}
    for root in paths:
        if root.is_symlink() or not root.exists():
            raise LoopError("Brak chronionej mapy/sceny lub dowiązanie symboliczne.")
        files = sorted(root.rglob("*")) if root.is_dir() else [root]
        for p in files:
            if p.is_symlink():
                raise LoopError("Dowiązanie w chronionej mapie/scenie.")
            if p.is_file():
                result[str(p)] = digest(p)
    if not result:
        raise LoopError("Pusta lista chronionych plików mapy v3.")
    return result


def snapshot(paths):
    return {p: p.read_bytes() for p in paths}


def restore(data, round_dir):
    """Kopia odrzuconego diffu pozostaje w dowodach; bez git reset/restore."""
    rejected = round_dir / "odrzucone"
    rejected.mkdir(exist_ok=True)
    for i, (path, content) in enumerate(data.items()):
        if path.exists() and not path.is_symlink():
            (rejected / f"{i}-{path.name}").write_bytes(path.read_bytes())
        elif path.is_symlink():
            (rejected / f"{i}-{path.name}.link.txt").write_text(str(path.readlink()), encoding="utf-8")
        else:
            (rejected / f"{i}-{path.name}.missing.txt").write_text("Plik usunięty przez poprawkę.\n", encoding="utf-8")
        temp = path.with_name(path.name + ".autofix-restore")
        temp.write_bytes(content)
        temp.replace(path)


@contextmanager
def exclusive(repo):
    key = hashlib.sha256(str(repo.resolve()).encode()).hexdigest()[:16]
    with open(Path(tempfile.gettempdir()) / f"autofix-loop-{key}.lock", "a") as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise LoopError("AutoFixLoop już działa dla tego worktree.") from None
        yield


def run(config, backend, repair):
    with exclusive(config.repo):
        return _run(config, backend, repair)


def _run(config, backend, repair):
    if not 1 <= config.max_rounds <= 3:
        raise LoopError("Dozwolone są 1–3 rundy.")
    if config.output.exists():
        raise LoopError("Katalog dowodów już istnieje; wybierz nowy przebieg.")
    if not config.allowed or any(not p.is_file() or p.is_symlink() for p in config.allowed):
        raise LoopError("Plan i rejestr muszą istnieć jako zwykłe pliki JSON.")
    for path in config.allowed:
        if any(path.resolve() == p.resolve() or path.resolve().is_relative_to(p.resolve()) for p in config.protected):
            raise LoopError("Dozwolone pliki poprawek nie mogą obejmować chronionej mapy ani sceny.")
    for path in (config.output, config.review):
        if any(path.resolve() == p.resolve() or path.resolve().is_relative_to(p.resolve()) for p in config.protected):
            raise LoopError("Dowody i status nie mogą być zapisywane w chronionej mapie ani scenie.")
    baseline = protected_hashes(config.protected)
    config.output.mkdir(parents=True)
    config.review.mkdir(parents=True, exist_ok=True)
    write_json(config.output / "hash-przed.json", baseline)
    previous_count, pending, rounds = None, None, []
    accepted_findings = None
    status, reason, current_count = "utknęło", "Osiągnięto limit rund.", None

    def update(text):
        with (config.review / "STATUS.md").open("a", encoding="utf-8") as file:
            file.write(f"\n- {datetime.now(timezone.utc).isoformat(timespec='seconds')}: {text}\n")

    def guard():
        if protected_hashes(config.protected) != baseline:
            raise LoopError("STOP: zmienił się hash chronionej mapy v3 lub sceny produkcyjnej.")

    try:
        for n in range(1, config.max_rounds + 1):
            round_dir = config.output / f"r{n}"
            round_dir.mkdir()
            guard()
            before = protected_hashes(config.protected)
            update(f"Runda {n}/{config.max_rounds}: SceneLogicLint.")
            findings = backend.lint(round_dir)
            guard()
            if not any(f["status"] == "FAIL" for f in findings):
                update(f"Runda {n}: lint PASS; oczekiwanie na flock, render i kontrole #38/#39/#44/#42.")
                findings += backend.render_and_check(round_dir)
                guard()
            current_count = sum(f["status"] == "FAIL" for f in findings)
            report = dict(runda=n, fail=current_count, bledy=findings)
            write_json(round_dir / "bledy.json", report)
            text = markdown(n, findings)
            (round_dir / "raport.md").write_text(text, encoding="utf-8")
            previous_review = config.review / f"r{n}.md"
            if previous_review.exists():
                (round_dir / "poprzedni-review.md").write_bytes(previous_review.read_bytes())
            (config.review / f"r{n}.md").write_text(text, encoding="utf-8")
            rounds.append(dict(runda=n, fail=current_count, przyjeta=True))
            update(f"Runda {n}: {current_count} FAIL. Dowody: {round_dir}.")
            write_json(round_dir / "hash-przed.json", before)
            write_json(round_dir / "hash-po.json", protected_hashes(config.protected))
            if previous_count is not None and current_count > previous_count:
                restore(pending, round_dir)
                pending = None
                rounds[-1]["przyjeta"] = False
                current_count = previous_count
                reason = "Regresja: liczba FAIL wzrosła; cofnięto poprawkę do poprzedniego stanu."
                break
            pending = None  # oceniona poprawka została przyjęta
            previous_count = current_count
            accepted_findings = findings
            if current_count == 0:
                status, reason = "0 FAIL", "Kadry gotowe do oceny właściciela i recenzentów."
                break
            if n == config.max_rounds:
                break
            pending = snapshot(config.allowed)
            update(f"Runda {n}: codex exec na kopiach dozwolonych JSON.")
            changed = repair.apply(round_dir, findings)
            guard()
            write_json(round_dir / "hash-po.json", protected_hashes(config.protected))
            if not changed:
                pending = None
                reason = "Codex nie zmienił dozwolonych danych; brak dalszego postępu."
                break
    except (Exception, KeyboardInterrupt) as error:
        if pending:
            restore(pending, round_dir)
            pending = None
        # Wyjątki bibliotek nie mogą ujawnić stdout, tokenów ani danych środowiska.
        from .repair import RepairError
        reason = str(error) if isinstance(error, (LoopError, RepairError)) else "Błąd narzędzia; przebieg przerwany bez wyniku PASS."
        status = "przerwano"
    finally:
        try:
            after = protected_hashes(config.protected)
            write_json(config.output / "hash-po.json", after)
            if after != baseline:
                status, reason = "przerwano", "STOP: zmieniła się mapa v3 lub scena produkcyjna; nie modyfikowano jej w celu cofnięcia."
        except LoopError:
            status, reason = "przerwano", "STOP: nie można potwierdzić hash mapy v3 lub sceny produkcyjnej."
        if 'round_dir' in locals() and round_dir.exists():
            try:
                write_json(round_dir / "hash-po.json", protected_hashes(config.protected))
            except LoopError:
                pass
        result = dict(status=status, powod=reason, fail=current_count, rundy=rounds)
        write_json(config.output / "wynik.json", result)
        write_json(config.output / "bledy.json", dict(fail=current_count, bledy=accepted_findings,
                                                       uwaga="Ostatni przyjęty stan; odrzucona regresja jest w katalogu rundy."))
        details = markdown(next((r["runda"] for r in reversed(rounds) if r["przyjeta"]), 0), accepted_findings) if accepted_findings is not None else "Brak kompletnej oceny; nie deklarujemy 0 FAIL.\n"
        (config.output / "wynik.md").write_text(f"# AutoFixLoop: {status}\n\n{reason}\n\nFAIL: {current_count if current_count is not None else 'nie ustalono'}\n\n{details}", encoding="utf-8")
        update(f"Wynik: {status}; {reason} FAIL: {current_count if current_count is not None else 'nie ustalono'}. Dowody: {config.output}.")
    return result
