# Dowody — odblokowania mapy (16.10.2026)

| Plik | Co | Jak powstał |
|---|---|---|
| `editmode-em2.xml` | Unity EditMode, cały zestaw | `flock /workspace/koordynacja/unity-batch.lock env HOME=/home/box Unity -batchmode -nographics -projectPath <worktree> -runTests -testPlatform EditMode -testResults …` (skrypt `run-em.sh` koordynacji, RAM available > 4 GB, jeden Unity naraz) |
| `offline-final.log` | .NET 8 offline, czyste reguły (bez klas tylko-Unity) | `bash Tools/Tempo/run-offline.sh` (lokalny .NET z Unity, NUnit z `Library/PackageCache`, bez instalacji) |

Wcześniejszy bieg Unity em-1 (commit `8560a45`, 179/179 Passed) jest w `/workspace/koordynacja/noc/claude-odblokowania-b/em-1.xml`. Raporty symulacji z biegu Unity (`OGRODEK_SIM_OUT`) i z .NET były identyczne bajt w bajt; kopie w `Docs/Tests/` pochodzą z .NET.

Uwaga: bieg testów Unity nadpisuje `Docs/Evidence/T02/apply.json` i `dry-run.json` (format liczb przecinek → kropka). Tych zmian nie commitujemy.
