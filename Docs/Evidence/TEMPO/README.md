# Dowody T24 — tempo i ekonomia (16.10.2026)

Unity 6000.6.5f1, batchmode, EditMode, worktree `claude/tempo-ekonomia`. Każdy przebieg przez `flock /workspace/koordynacja/unity-batch.lock`.

| Plik | Stan kodu | Wynik |
|---|---|---|
| `editmode-run1.xml` | commit 87809ba (model + symulator, przed testami modelu) | 144 testy: 142 PASS, 2 FAIL — `CoreGardenRigTests.BuyingSeedsChargesTheExactPriceAndNeverGoesNegative` (przypinał cenę nasiona róży 35; róża wróciła do ceny z planu) i `T03ActionCommitTests.TenRepeatedCallbacksProduceOneResult` (przypinał +2 za podlanie i +4 za zbiór; teraz czyta wartości z GardenEconomyModel) |
| `editmode-run2.xml` | po poprawkach + `CoreEconomyModelTests` | **152/152 PASS** |

Symulacja w Unity (`OGRODEK_SIM_OUT`) i poza Unity (.NET 8, te same pliki) daje identyczne pliki: `Docs/Tests/symulacja-tempo.csv`, `Docs/Tests/SYMULACJA_TEMPO_TABELE.md`.
