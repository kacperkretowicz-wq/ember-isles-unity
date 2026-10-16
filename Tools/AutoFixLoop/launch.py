"""Uruchamiane wyłącznie jako dziecko `flock unity-batch.lock ...`."""
import argparse
import os
from pathlib import Path
import subprocess

LOCK = Path("/workspace/koordynacja/unity-batch.lock")


def available_gib(runner=subprocess.run):
    # free -g: available uwzględnia pamięć cache możliwą do odzyskania przez Linux.
    result = runner(["free", "-g"], capture_output=True, text=True, check=True)
    for line in result.stdout.splitlines():
        columns = line.split()
        if columns and columns[0] == "Mem:":
            return int(columns[-1])
    raise RuntimeError("Nie można odczytać dostępnej pamięci.")


def unity_processes(proc=Path("/proc")):
    result = []
    for directory in proc.iterdir():
        if not directory.name.isdigit():
            continue
        try:
            executable = (directory / "exe").resolve(strict=True)
            if executable.name.lower() in ("unity", "unity.exe"):
                result.append(int(directory.name))
        except (PermissionError, FileNotFoundError, ProcessLookupError):
            continue
    return result


def owns_lock():
    """flock CLI dziedziczy do dziecka otwarty deskryptor trzymanej blokady."""
    import fcntl
    # Nie otwieramy ponownie locka: nowy open miałby inny flock i zablokowałby nas.
    for entry in Path("/proc/self/fd").iterdir():
        try:
            if entry.resolve() == LOCK.resolve():
                fd = int(entry.name)
                fcntl.flock(fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
                return True
        except (OSError, ValueError):
            continue
    return False


def launch(unity, project, config, runner=subprocess.run):
    if project.resolve() == Path("/workspace/ember-unity").resolve():
        return 70
    if not owns_lock():
        return 70
    if available_gib(runner) <= 4 or unity_processes():
        return 75
    env = {key: os.environ[key] for key in ("PATH", "LD_LIBRARY_PATH") if key in os.environ}
    env.update(HOME="/home/box", LC_ALL="C", EMBER_AGENT_MODE="1", AF_UNITY_LOCKED="1",
               DISPLAY=os.environ.get("DISPLAY_UNITY", ":3"))
    # Surowe logi Unity nie są zapisywane: zawierają dane konta i usług.
    args = [str(unity), "-batchmode", "-force-glcore", "-job-worker-count", "2",
            "-projectPath", str(project), "-logFile", "/dev/null",
            "-executeMethod", "Ember.SceneBuild.AutoFixBatch.Run", "-autoFixConfig", str(config)]
    # Bez -nographics: Camera.Render wymaga urządzenia graficznego.
    return runner(args, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                  check=False).returncode


def main():
    parser = argparse.ArgumentParser(description="Wewnętrzny strażnik Unity batch pod flock.")
    parser.add_argument("--unity", required=True)
    parser.add_argument("--project", required=True)
    parser.add_argument("--config", required=True)
    args = parser.parse_args()
    try:
        return launch(Path(args.unity), Path(args.project), Path(args.config))
    except (OSError, ValueError, subprocess.SubprocessError, RuntimeError):
        return 70


if __name__ == "__main__":
    raise SystemExit(main())
