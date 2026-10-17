#!/usr/bin/env python3
"""Verify this task's protected files against HEAD, including resolved Git LFS objects."""
import hashlib
import json
import re
import subprocess
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ALLOWED = {
    "Assets/Scripts/Onboarding/OnboardingData.cs",
    "Assets/Scripts/Onboarding/OnboardingMachine.cs",
    "Tools/OnboardingSim/SimulationWorld.cs",
    "Docs/STAN_PROJEKTU.md",
}
ART = {".png", ".jpg", ".jpeg", ".jfif", ".webp", ".tga", ".psd", ".wav", ".mp3", ".ogg"}
ASSET = ART | {".unity", ".prefab", ".meta", ".asset", ".mat", ".anim", ".controller", ".shader", ".cs", ".asmdef", ".tint"}


def git(*args, **kwargs):
    return subprocess.run(["git", *args], cwd=ROOT, check=True, stdout=subprocess.PIPE, **kwargs).stdout


def main():
    tracked = git("ls-files", "-z").decode().split("\0")
    protected = [path for path in tracked if path and path not in ALLOWED and
                 ((path.startswith("Assets/") and Path(path).suffix.lower() in ASSET) or
                  path.startswith(("Packages/", "ProjectSettings/")))]
    # Batch reading blobs avoids invoking LFS filters/network, and never reads account/config files.
    raw = git("cat-file", "--batch", input="".join("HEAD:" + path + "\n" for path in protected).encode())
    offset = 0
    expected_rows, actual_rows, mismatches = [], [], []
    categories = Counter()
    for path in protected:
        end = raw.index(b"\n", offset)
        size = int(raw[offset:end].split()[-1])
        original = raw[end + 1:end + 1 + size]
        offset = end + size + 2
        current = (ROOT / path).read_bytes()
        oid = re.search(rb"^oid sha256:([0-9a-f]{64})$", original, re.M) if original.startswith(b"version https://git-lfs.github.com/spec/v1\n") else None
        expected = oid.group(1).decode() if oid else hashlib.sha256(original).hexdigest()
        actual = expected if oid and current == original else hashlib.sha256(current).hexdigest()
        if actual != expected:
            mismatches.append(path)
        expected_rows.append(path + "\0" + expected)
        actual_rows.append(path + "\0" + actual)
        categories["art" if Path(path).suffix.lower() in ART else Path(path).suffix.lower()] += 1
    changes = git("diff", "--name-only").decode().splitlines()
    unexpected = sorted(set(changes) - ALLOWED)
    assert not mismatches, mismatches
    assert not unexpected, unexpected
    git("diff", "--check")
    result = dict(referenceCommit=git("rev-parse", "HEAD").decode().strip(),
                  protectedFiles=len(protected), categories=dict(sorted(categories.items())),
                  expectedAggregateSha256=hashlib.sha256("\n".join(expected_rows).encode()).hexdigest(),
                  actualAggregateSha256=hashlib.sha256("\n".join(actual_rows).encode()).hexdigest(),
                  mismatches=mismatches, changedTrackedFiles=changes, unexpectedTrackedChanges=unexpected,
                  note="Porównanie bieżących plików z HEAD; LFS po OID lub identycznym pointerze. Bez odczytu profilu i plików uwierzytelniających. Brak procesu Unity.")
    output = ROOT / "Tools/W2UnlocksSim/Results/protected-files-audit.json"
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
    print(f"PASS: {len(protected)} chronionych plików zgodnych z HEAD, bez nieoczekiwanych zmian.")


if __name__ == "__main__":
    main()
