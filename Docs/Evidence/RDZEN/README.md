# Dowody — testy rdzenia (16.10.2026)

| Plik | Co pokazuje |
|---|---|
| `editmode-run1-przed-poprawka.xml` | Unity 6000.6.5f1, batchmode, pełny EditMode na `6ac099b`+symulator: 131 testów, 130 PASS, 1 FAIL — `CoreGardenRigTests.EmptyOrderFromTheSceneDoesNotStopSaving` łapie zapas „” po pustym zamówieniu ze sceny. |
| `editmode-run2.xml` | Ten sam zestaw po poprawce `c3871c3` i z testami symulacji: 136/136 PASS. |

Dane symulacji (`Docs/Tests/symulacja-3-dni.csv`, `SYMULACJA_3_DNI_TABELE.md`) pochodzą z run 2 (zmienna `OGRODEK_SIM_OUT`). Ten sam test poza Unity (.NET 8) daje pliki identyczne bajt w bajt.
