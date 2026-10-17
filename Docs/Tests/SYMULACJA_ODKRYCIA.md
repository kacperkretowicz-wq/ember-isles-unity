# Symulacja 7 dni — tempo odkryć gatunków (T24, 17.10.2026)

Nowy wynik z kodu gałęzi `claude/urzadz-t24` (stos na #58). Zlecenie: decyzje Kacpra 16.10 23:40 pkt 5 i 6 — „strażnik tempa: NIE obniżamy do 7, zostaje 8 chwil w pierwszych 3 h; naprawa przez progi odkryć (T24)” oraz „odkrycia gatunków najwyżej 2 naraz”. Testy: `CoreDiscoveryPaceTests` (+ dopiski w `CoreTempoTests`, `CoreStallTuningTests`, `CoreEconomyModelTests`). Tabele: [SYMULACJA_ODKRYCIA_TABELE.md](SYMULACJA_ODKRYCIA_TABELE.md), CSV: [symulacja-odkrycia.csv](symulacja-odkrycia.csv).

## 1. Problem (przed, kod #58 `12549cb`)

- **Zbiegi odkryć.** Stopień 3 odkrywał naraz miętę i koper, a jeden zbiór kilku roślin przekraczał w tej samej chwili progi szczypiorku (16 zbiorów) i ogórka (20). Wychodziły 3–4 gatunki naraz: w 184 z 288 przebiegów „po” #58 (4 wersje gry × 6 graczy × 6 seedów × start 120/12 monet). Najczęściej: rozsądny w 50. min gry (ogórek, mięta, koper), gracz 30 min po nocy (szczypiorek, mięta, koper), rozrzutny w 65. min (szczypiorek, mięta, koper). Test #58 dopuszczał wyjątek „znany zbieg 4 gatunków”.
- **Mało chwil z nowością.** Odkrycia przychodzą na początku sesji (plony dojrzewają offline, a gra liczy próg zbiorów), więc kilka odkryć zlewa się w jedną chwilę, a potem przez 40 min nic. Rozsądny gracz: 8 chwil na głównym seedzie, **7 na 5 z 6 pozostałych** (cel strażnika #48: 8–14). Gracz sadzący drogie, długie uprawy (rozrzutny): 33–45 zbiorów w 3 h zamiast ~95 i **3–6 chwil**.
- Pełne liczby „przed” są w tabelach (kolumna „przed”) — liczone tym samym symulatorem w trybie `paceDiscoveries: false` (bez tempa odkryć i bez nowych dróg przez stopień; to dokładnie reguły #58).

## 2. Co zmieniłem

| Co | Przed | Po | Gdzie |
|---|---|---|---|
| Ile nowych gatunków w jednej chwili | bez limitu (do 4) | **najwyżej 2** | `GardenProgressionRules.MaxSpeciesAtOnce` |
| Gatunki, które spełniły warunek | wszystkie od razu | **kolejka odkryć**: z kolejki 1 gatunek, najwcześniej **10 min** zegara po poprzednim odkryciu (arch §8 „jedna nowość co 10–15 min”; ta sama przerwa co cel Haliny) | `PaceDiscoveries`, `SpeciesFromQueue`, `SpeciesGapMinutes` |
| Gatunek z prezentu awansu (bazylia 2, cynia 4, dzwonek 6, goździk 8, szałwia 10) | razem z awansem | **bez zmian** — przychodzi z awansem bez czekania, sadzonka od razu rośnie | `Gift`, `GiftsBetween` |
| Awans | osobna chwila | **otwiera kolejkę**: jeden gatunek z kolejki wychodzi razem z awansem (dalej ≤ 2 naraz), żeby odkrycie nie robiło osobnej chwili kilka minut obok | `LevelUpOpensQueue` |
| Kolejność w kolejce | — | kolejność planu (MODEL_EKONOMII §5: próg zbiorów, potem stopień) — kto wcześniej spełnił warunek, wcześniej wychodzi | `Advance(save, nowMs)` |
| Sałata, aksamitka, żonkil, rumianek | tylko 32 / 40 / 52 / 60 zbiorów | **albo te progi, albo stopień 3** (reguła „zbiory ALBO stopień” z biblii r.3.2 bez zmian, progi zbiorów bez zmian) | `GardenEconomyModel.DiscoveryLevels` |
| Zapis | — | 2 pola w `progression`: `speciesAtMs`, `speciesInMoment` (stary zapis = 0/0 → odkrycie od razu; cofnięty zegar nie blokuje) | `GardenProgressionState` |
| Podpowiedź przy gatunku w kolejce | „Jeszcze 0 zbiorów lub stopień 3” | „Ten gatunek już czeka w kolejce odkryć · pojawi się za kilka minut.” | `NativeGarden.SpeciesUnlockHint` |
| Strażnik tempa #48 | 8–14 chwil tylko dla rozsądnego gracza | **≥ 8 chwil dla każdego gracza** (rozsądny dalej 8–14) i **≤ 2 gatunki naraz przez cały tydzień** | `CoreTempoTests.Violations` |

Bez zmian: progi zbiorów (plan × 4), progi Mądrości, ceny, czasy wzrostu, prezenty awansów, `Advance(save)` bez zegara (katalog, testy reguł, dowody — wszystko naraz jak dawniej). Gra woła `Advance(state, NowMs())` co 5 s i po każdej czynności, więc gatunek z kolejki pojawia się najpóźniej kilka sekund po upływie przerwy.

Dlaczego druga droga przez stopień 3: kolejka sama rozkłada zbiegi, ale nie doda odkryć graczowi, który ma ich mało. Rozrzutny gracz po 95. minucie nie miał już nic do odkrycia, bo sałata wymagała 32 zbiorów, a on miał 22. Po stopniu 3 (65. min) czeka na niego kolejka 6 gatunków, wydawana po jednym co 10 min. Szybki gracz i tak przekracza progi zbiorów wcześniej — dla niego zmienia się tylko kolejność, nie tempo.

## 3. Przegląd wariantów (na kopii repo w katalogu tymczasowym; „—” = nie mierzono)

| Wariant | Najmniej chwil (wszyscy, 288 przebiegów) | Start wg planu P2 (cel ≤ 14) | Gatunki naraz | Uwagi |
|---|---:|---:|---:|---|
| przed (#58) | 3 | 13 | 4 | 184 przebiegi z 3+ gatunkami naraz; w `CoreTempoTests.Model` klikacz 5, rozrzutny 3 |
| sama kolejka (10 min) | 5 | — | 2 | rozrzutny 5–6 chwil |
| kolejka + sałata/aksamitka stopień 3, żonkil/rumianek 4 | 7 | — | 2 | rozrzutny 7 |
| kolejka + 4 gatunki na stopniu 3 (10 min) | 9 | **15** | 2 | P2 za dużo |
| j.w., przerwa 12 / 15 min | 9 / 9 | 15 / 17 | 2 | dłuższa przerwa rozprasza bardziej |
| **wybrany: j.w. + awans otwiera kolejkę (10 min)** | **8** | **14** | **2** | 0 naruszeń; na 20 innych seedach (plan 1.0) też min 8 |

## 4. Wynik po zmianie

Szczegóły: [tabele](SYMULACJA_ODKRYCIA_TABELE.md). Podsumowanie 288 przebiegów (4 wersje gry: gra dziś, plan 1.0, plan 1.0 + W2, plan 1.0 z parcelą za monety; 6 seedów `31051987, 7, 101, 2026, 4242, 99991`; start 120 i 12 monet z #55; stragan z kolejką klientów jak w #58):

| Gracz | Chwile z nowością w pierwszych 3 h: przed → po (start 120, plan 1.0, 6 seedów) | Po: wszystkie wersje i oba starty | Gatunki naraz: przed → po |
|---|---|---|---|
| rozsądny 90 min | 7–8 → **9** | 9–11 | 3 → 2 |
| 30 min dziennie | 11–13 → 12–14 | 11–15 | 3 → 2 |
| 1 h dziennie | 7–9 → 9–11 | 9–12 | 3 → 2 |
| aktywny 135 min | 7–8 → 9–10 | 9–11 | 3 → 2 |
| oszczędny 135 min | 7–9 → 8–10 | 8–11 | 3 → 2 |
| rozrzutny 135 min | 3–6 → 8–9 | 8–11 | 3 → 2 |

- **Strażnik tempa #48 bez naruszeń we wszystkich 288 przebiegach**, także w wariantach z `CoreTempoTests.Model` (koszyk, start wg planu P2: 14 chwil, klikacz) i wszystkich przebiegach #53/#58. Wyjątki w testach #58 („znany zbieg 4 gatunków”, „7 chwil na innych seedach”) usunięte — testy są teraz ostrzejsze.
- **Rozwój nie zwalnia:** stopień 5 rozsądnego gracza nadal w D3 na każdym seedzie; monety D7 rozsądnego (plan 1.0) 1700 → 1658 w średniej z 6 seedów (bez zmian w zakupach miejsc: plac D1, szklarnia D3, dworek D5).
- **Pierwsza godzina** po samouczku: najwyżej 7 chwil (cel ≤ 7) — rozsądny ze startem 12 monet ma dokładnie 7.

## 5. Ograniczenia

- Symulator liczy chwile w minutach gry; w grze „chwila” to ta sama minuta zegara. Odstęp 10 min jest zegarowy (przerwa między sesjami też się liczy).
- Nie pełny odbiór T24 (100 seedów × 3 profile × 90 dni) — tu 7 dni, 6 seedów (+ kontrola 20 seedów planu 1.0 w przeglądzie).
- Pozostałe „Zaplanowane funkcje” strażnika (prośba Basi, Okolica, wygodna pielęgnacja) nadal nie są w grze. „Urządź” jest od tej gałęzi w grze (MODEL_URZADZ.md), ale jego nowości nie są liczone jako chwile — strażnik liczy tak samo jak w #48, więc próg 8 nie jest obniżony „po cichu”.

## 6. Odtworzenie

`bash Tools/Tempo/run-offline.sh CoreDiscoveryPace` (bez Unity; raport w `$OGRODEK_SIM_OUT`). W Unity: EditMode, te same testy.
