# Dowody T24 — tempo i ekonomia (16.10.2026)

Historyczne przebiegi Claude: Unity 6000.6.5f1, batchmode, EditMode, worktree `claude/tempo-ekonomia`, przez `flock /workspace/koordynacja/unity-batch.lock`.

| Plik | Stan kodu | Wynik |
|---|---|---|
| `editmode-run1.xml` | commit 87809ba (model + symulator, przed testami modelu) | 144 testy: 142 PASS, 2 FAIL — `CoreGardenRigTests.BuyingSeedsChargesTheExactPriceAndNeverGoesNegative` (przypinał cenę nasiona róży 35; róża wróciła do ceny z planu) i `T03ActionCommitTests.TenRepeatedCallbacksProduceOneResult` (przypinał +2 za podlanie i +4 za zbiór; teraz czyta wartości z GardenEconomyModel) |
| `editmode-run2.xml` | po poprawkach + `CoreEconomyModelTests` | **152/152 PASS** |

Historyczny raport Claude podaje zgodność plików symulacji Unity i .NET dla tamtej wersji. Nowe CSV i tabele po dodaniu klientek powstały wyłącznie w .NET; nie mają nowego potwierdzenia Unity.

## Dokończenie Codex — nowe dowody

| Plik | Wynik / przeznaczenie |
|---|---|
| `offline-final.log` | 51 PASS, 0 FAIL, 0 pominiętych w skompilowanym podzbiorze .NET; bez klas wymagających Unity |
| `validation-manifest.json` | SHA256 źródeł, zakres i wynik walidacji; punkt startowy `7aed89e` |
| `run-editmode-final.sh` | Dokładne polecenie próby: `flock -n`, HOME=/home/box, DISPLAY=:3, -force-glcore, -batchmode |
| `unity-final-memory-before.txt` | Przed próbą available 10 GB, wymagane >4 |
| `unity-final-editmode-final.log` | Unity wystartowało po uzyskaniu locka, ale licencja IPC i X display :3 niedostępne; bez nowego XML |
| `unity-final-launch.log`, `unity-final-exit-code.txt` | Komunikaty startu i kod zakończenia 1; nie jest to wynik testów |
| `CLAUDE_TEMPO.md`, `STATUS.md` | Lokalne kopie do przekazania koordynatorowi; oryginały w `/workspace/koordynacja/` pozostają poza writable roots |
| `DRAFT_PR.md` | Gotowy opis draft PR na bazę `claude/testy-rdzenia`; publikacja wymaga działającej sieci GitHub |

Odtworzenie offline: `bash Tools/Tempo/run-offline.sh`. Szczegóły wyników, założeń klientek i wykrytego naruszenia celu rabat: `Docs/Tests/SYMULACJA_TEMPO.md`.
