# Symulacja 7 dni z odblokowaniami mapy (16.10.2026)

Nowy wynik z kodu gałęzi `claude/odblokowania-mapy`. Testy: `CoreMapUnlockSimulationTests` (+ `CoreMapUnlockTests`). Wynik testów: §8. To symulacja jednego seeda (`31051987`) i 7 dni — nie pełny odbiór T24 (100 seedów × 90 dni).

## 1. Metoda

- **Baza tempa: model T24 z #48** (przyjęty przez Kacpra 16.10 13:14), te same sesje i ten sam seed co `CoreTempoTests`.
- **Profile wersji gry** (`GardenMapBuild`): gra dziś (sprzedaje tylko pary rabat), plan 1.0 (+ szklarnia L1, dom L2; parcela 2 czeka na materiały), plan 1.0 + W2 (+ 20 działek W2 r7) i „co jeśli” plan 1.0 z parcelą 2 za same monety.
- **Gracze:** rozsądny 90 min, 30 min, 1 h, aktywny 135 min, oszczędny 135 min, rozrzutny 135 min — sprzedaż całego koszyka, jak w grze dziś. Osobno: kolejka klientek straganu z #48 („co jeśli”) i przegląd odpoczynku Haliny 0–90 min.
- **Gracz robi prośby Haliny** — sadzi brakujący kwiat na wolnej rabacie. To poprawka symulatora: wcześniej zachłanny gracz od D4 do końca tygodnia nie ruszał prośby o 3 bratki (nie opłacały mu się) i Halina stała — 5 próśb w 7 dni. Tryb sprzed T24 (Legacy) zostaje bez zmian, bo odtwarza zapisany wzorzec CSV.
- **Gracz idzie za jednym celem Haliny** (`GardenMapUnlocks.NextGoal`): kupuje cel, gdy Halina go zaproponuje i gracza na niego stać (zachłanny: cena + 40 monet zapasu, oszczędny: 2× cena, rozrzutny: od razu). Halina proponuje kolejne miejsce najwcześniej 10 min gry po poprzedniej nowości (`GoalPauseMinutes`, arch §8). Pary kupuje rozbudowa, jak w #48.
- **Zakup tylko zabiera monety.** Szklarnia, miejsca straganu i działki W2 jeszcze niczego nie dają (tych systemów nie ma w grze). Przychód po zakupie jest więc zaniżony — z działającymi systemami monet byłoby więcej.
- **„Monety bez celu”** = saldo ponad koszt wszystkiego, co ta wersja gry sprzedaje teraz albo w ciągu 2 stopni.
- Pliki: [CSV godzinowy](symulacja-odblokowania.csv), [tabele i zdarzenia każdego przebiegu](SYMULACJA_ODBLOKOWANIA_TABELE.md), [przegląd Haliny CSV](symulacja-halina.csv). Odtworzenie bez Unity: `bash Tools/Tempo/run-offline.sh CoreMapUnlockSimulationTests` → `/tmp/ogrodek-tempo-offline/sim`.

## 2. Kiedy pojawia się tabliczka, kiedy można kupić, kiedy gracz kupuje

Rozsądny gracz 90 min dziennie, profil „plan 1.0 + W2” (pozostałe profile: [tabele](SYMULACJA_ODBLOKOWANIA_TABELE.md)).

| Kiedy (minuta gry, stopień) | Co się dzieje na mapie |
|---|---|
| start (st. 1) | 22 tabliczki „od stopnia”: szklarnia (5), parcela 2 (8), 20 działek W2 (7–16); 3 „Wkrótce” (kurnik, króliki, owce); para 7–8 z ceną 40 |
| D1 08:01 (2 min) | kupiona para 7–8; nowa tabliczka „2 grządki · od stopnia 4” |
| D1 20:00 (51 min, st. 3) | tabliczki remontu domu (od 5) i łowiska (od 5) |
| D2 08:13 (104 min, st. 4) | kupiona para 9–10; cel Haliny: szklarnia „od stopnia 5”; para 11–12 „od stopnia 10” |
| D2 20:26 (167 min, st. 5) | szklarnia i dom L2 do kupienia; łowisko „Wkrótce” |
| D2 20:35–20:36 (176–177 min) | Halina proponuje szklarnię (10 min po poprzedniej nowości); kupiona (420) |
| D3 08:09–08:10 (190–191 min) | Halina proponuje dom L2; kupiony (400); nowy cel: targ X7-11 „od stopnia 7” |
| D4 13:10 (310 min, st. 7) | targ X7-11 do kupienia i kupiony (800); szklarnia L2 „od stopnia 9” |
| D5 13:10 (401 min, st. 8) | działka pod stodołę X7-12 do kupienia; parcela 2 „Wkrótce” (brak dostaw materiałów) |
| D6 08:26 (476 min) | kupiona działka pod stodołę X7-12 (2350) |
| D7 08:00 (541 min, st. 9) | warsztat bukietów X7-09 do kupienia (1700); szklarnia L2 „Wkrótce” (po premierze) |

Koniec tygodnia: 18 tabliczek „od stopnia”, 6 „Wkrótce”, 1 do kupienia. W „grze dziś” ten sam gracz widzi te same tabliczki, ale szklarnia, dom L2 i działki na swoim stopniu zmieniają się w „Wkrótce”; do końca tygodnia kupuje tylko pary 7–10 i ma 10 „Wkrótce”.

Każdy zakup we wszystkich przebiegach miał wcześniej tabliczkę „od stopnia”, co najmniej stopień przed zakupem (test `SignsAppearBeforeThePlayerCanBuy`).

## 3. Monety i zakupy w tygodniu (sprzedaż koszyka)

| Profil | Gracz | Monety D1 / D3 / D5 / D7 | Stopień D3 / D7 | Kupione miejsca (dzień) | Wydane | Bez celu D3 / D7 |
|---|---|---|---|---|---:|---|
| gra dziś | rozsądny 90 min | 524 / 1992 / 3520 / 5074 | 6 / 9 | — | 0 | 1992 / 4954 |
| plan 1.0 | rozsądny 90 min | 524 / 1172 / 2700 / 4254 | 6 / 9 | szklarnia D2, dom L2 D3 | 820 | 1172 / 4134 |
| plan 1.0 + W2 | rozsądny 90 min | 524 / 1172 / 1900 / 996 | 6 / 9 | + targ X7-11 D4, stodoła X7-12 D6 | 3970 | 0 / 0 |
| parcela za monety | rozsądny 90 min | 524 / 1172 / 1800 / 3354 | 6 / 9 | + parcela 2 D5 | 1720 | 272 / 3234 |
| gra dziś | 30 min dziennie | 127 / 804 / 1993 / 3308 | 4 / 8 | — | 0 | 804 / 3188 |
| plan 1.0 | 30 min dziennie | 127 / 804 / 1173 / 2488 | 4 / 8 | szklarnia, dom L2 D4 | 820 | 0 / 2368 |
| plan 1.0 + W2 | 30 min dziennie | 127 / 804 / 1173 / 1688 | 4 / 8 | + targ D6 | 1620 | 0 / 0 |
| gra dziś | aktywny 135 min | 902 / 3198 / 5828 / 8316 | 7 / 11 | — | 0 | 3198 / 8156 |
| plan 1.0 | aktywny 135 min | 902 / 2378 / 5008 / 7496 | 7 / 11 | szklarnia, dom L2 D2 | 820 | 2378 / 7336 |
| plan 1.0 + W2 | aktywny 135 min | 902 / 1578 / 158 / 3 | 7 / 11 | + 6 działek W2 D3–D7 | 8520 | 0 / 0 |
| parcela za monety | aktywny 135 min | 902 / 2378 / 4108 / 6596 | 7 / 11 | + parcela 2 D4 | 1720 | 1478 / 6436 |

Wszyscy gracze i profile: [tabela pełna](SYMULACJA_ODBLOKOWANIA_TABELE.md#zakupy-i-monety-7-dni-sprzedaż-koszyka--gra-dziś). W każdym przebiegu 0 problemów stanu i 0 minut softlocka; bilans monet zgadza się co godzinę (z wydatkami na miejsca), offline nic się nie kupuje.

Co z tego wynika:

1. **Gra dziś i plan 1.0 toną w monetach od D3.** Plan 1.0 dokłada tylko 820 monet celów (szklarnia L1 + dom L2) i gracz kupuje je już w D2–D4; potem do stopnia 10 (para 11–12 za 120) nie ma nic. Źródło nadmiaru to sprzedaż całego koszyka po cenie katalogu — rozsądny gracz sprzedaje plony za 7777 monet w tygodniu, Halina daje 235 (3%).
2. **Działki W2 r7 wchłaniają nadmiar** rozsądnego gracza (2 działki w tygodniu, 0 monet bez celu), ale aktywny gracz kupuje w tygodniu **6 z 20 działek** (stopnie 7–11). Jeśli za działkami staną prawdziwe systemy (pola, sad, warsztaty), to dużo więcej nowości w tygodniu 1, niż zakłada plan („1–2 pary, dom L2 / szklarnia L1 w zasięgu”).
3. **Parcela 2 za same monety** (pytanie o materiały) to kolejne ujście 900 monet: rozsądny gracz kupuje ją w D5, aktywny w D4. Nie zamyka luki sama.
4. Cel planu „dom L2 / szklarnia L1 w zasięgu przy aktywnej grze” w tygodniu 1 jest spełniony we wszystkich profilach planu (test `PlanWeekOneReachesHouseAndGreenhouse`); szklarnia nigdy przed stopniem 5 i nigdy w dniu 1.

## 4. Odpoczynek Haliny — przegląd i decyzja

Prośby / monety od Haliny / udział w przychodzie przez 7 dni (zachłanny gracz robiący prośby):

| Gracz | 0 min | 15 min | 30 min | **45 min** | 60 min | 90 min |
|---|---|---|---|---|---|---|
| rozsądny 90 min (koszyk) | 27 / 526 / 7% | 14 / 273 / 3% | 12 / 235 / 3% | **12 / 235 / 3%** | 12 / 235 / 3% | 12 / 235 / 3% |
| aktywny 135 min (koszyk) | 40 / 731 / 6% | 22 / 414 / 3% | 20 / 378 / 3% | **16 / 306 / 2%** | 16 / 306 / 2% | 16 / 306 / 2% |
| maraton 3 h (koszyk) | 32 / 669 / 7% | 20 / 378 / 3% | 15 / 285 / 2% | **15 / 285 / 2%** | 13 / 247 / 2% | 9 / 182 / 2% |
| klientki: 30 min | 38 / 1246 / 56% | 18 / 358 / 31% | 18 / 358 / 31% | **18 / 358 / 31%** | 18 / 358 / 31% | 18 / 358 / 31% |
| klientki: rozsądny 90 min | 112 / 3599 / 62% | 23 / 429 / 17% | 22 / 414 / 16% | **19 / 370 / 15%** | 19 / 370 / 15% | 19 / 370 / 15% |
| klientki: aktywny 135 min | 158 / 3882 / 49% | 64 / 1078 / 23% | 38 / 659 / 16% | **26 / 486 / 13%** | 26 / 486 / 13% | 26 / 486 / 13% |
| klientki: maraton 3 h | 98 / 2379 / 37% | 41 / 710 / 14% | 28 / 510 / 10% | **21 / 393 / 8%** | 18 / 358 / 8% | 9 / 182 / 4% |

Monety D7, stopień D7 i dzień poziomu 5 dla tych samych przebiegów: [tabele](SYMULACJA_ODBLOKOWANIA_TABELE.md#odpoczynek-haliny--przegląd-7-dni-zachłanny-gracz-robiący-prośby). Żadna wartość nie łamie strażnika tempa.

**Decyzja: zostaje 45 min, nagroda bez zmian.** Uzasadnienie z danych:

- W grze dziś (sprzedaż koszyka) Halina **nie jest źródłem nadmiaru**: 2–7% przychodu przy każdej wartości. Odpoczynek tego nie naprawi.
- Problem pojawia się, gdy sprzedaż jest ograniczona (kolejka klientek): bez odpoczynku Halina daje 37–62% monet i do 158 próśb w tygodniu — staje się głównym ujściem plonów po 1,6× ceny. Z odpoczynkiem 45 min: 13–15% dla 90/135 min i 8% dla maratonu.
- 45 min = najdłuższa typowa sesja w profilach (rano 45 min). Dlatego przy sesjach ≤ 45 min po prośbie czekającej na start przychodzi najwyżej jedna nowa na wizytę — to „1 proste zadanie”, „proste cele dnia” z arch §8. Wartości 60–90 min zmieniają coś tylko w sesjach dłuższych niż 45 min (maraton), a krótsze niż 45 min dają aktywnemu graczowi drugą prośbę w tej samej sesji. Test `HalinaRestKeepsHerASideIncome` pilnuje: z bieżącą wartością Halina ≤ 1/3 przychodu przy klientkach i ≤ 10% przy koszyku, średnio ≥ 1 prośba dziennie i nie więcej próśb dziennie niż wizyt.
- Gracz 30 min z klientkami ma 31% od Haliny przy każdej wartości ≥ 15 min — bo jego stragan sprzedaje mało (sesje po 10 min). To sprawa straganu, nie Haliny.
- Nagroda `round(cena × liczba × 1,6) + 2` zostaje (zgodność z `orders.js`): 1,6× ceny to tyle co klientka straganu (`stall.js`: 1,5–1,8×), więc Halina płaci jak jedna klientka więcej, nie jak premia.

## 5. „Co jeśli” kolejka klientek (#48) z odpoczynkiem Haliny

| Profil | Gracz | Monety D1 / D3 / D5 / D7 | Stopień D7 | Kupione miejsca | Halina |
|---|---|---|---:|---|---|
| plan 1.0 | rozsądny 90 min | 20 / 10 / 92 / 73 | 8 | — | 19 próśb, 15% |
| plan 1.0 | 30 min dziennie | 16 / 1 / 33 / 12 | 6 | — | 18 próśb, 31% |
| plan 1.0 | aktywny 135 min | 53 / 25 / 14 / 44 | 10 | szklarnia D5, dom L2 D7 | 26 próśb, 14% |

Przy kolejce klientek i odpoczynku Haliny gracz ma za mało monet: rozsądny gracz przez cały tydzień trzyma 10–92 monet i nie kupuje ani szklarni, ani domu L2, a w koszyku zalega ok. 670 niesprzedanych plonów. Wniosek: przy straganie z klientkami monety trzeba stroić **po stronie straganu** (liczba miejsc, odstęp klientek, dom L2 = 4 miejsca wg planu 8.2), nie przez Halinę. Dziś to tylko wariant badawczy — gra sprzedaje cały koszyk.

## 6. Softlock i tempo

- 0 minut softlocka we wszystkich 75 przebiegach, także u rozrzutnego gracza, który wydaje monety od razu. Zabezpieczenie: stokrotka ma nasiono za 0 monet, więc po każdym zakupie da się coś posadzić.
- Strażnik tempa z #48 (`CoreTempoTests.Violations`) jest zielony we wszystkich 4 profilach × 6 graczach (test `TempoGuardHoldsWithPurchases`). Bez zasady „jeden cel naraz + 10 min przerwy” gracz 30 min w planie 1.0 kupował szklarnię i dom L2 w tej samej minucie co odkrycie gatunków — **4 nowości naraz** (cel ≤ 3).
- „Gra dziś” to dokładnie ten sam przebieg co strażnik tempa #48 (test `TodayIsTheT24Baseline` porównuje CSV) — katalog mapy niczego nie zmienia w obecnej grze.

## 7. Zmiana liczb bazy #48

Odpoczynek Haliny i poprawka gracza (robi prośby) zmieniają liczby z `SYMULACJA_TEMPO.md` (#48). Strażnik tempa nadal przechodzi.

| Gracz | Monety D1 / D3 / D7 (#48 → teraz) | Poziom 5 (#48 → teraz) | Rabaty D7 | Halina: prośby (#48 → teraz) |
|---|---|---|---|---|
| rozsądny 90 min | 500 / 1766 / 4742 → 524 / 1992 / 5074 | D3, 180 min → D2, 166 min | 10 → 10 | 15 → 12 |
| 30 min dziennie | 102 / 702 / 3275 → 127 / 804 / 3308 | D4 → D4 (90 min) | 10 → 10 | 8 → 10 |
| aktywny 135 min | 816 / 2968 / 8330 → 902 / 3198 / 8316 | D2, 179 min → D2, 135 min | 12 → 12 | — → 16 |
| klientki: rozsądny 90 min | 25 / 550 / 1401 → 20 / 10 / 73 | D2 → D3 (225 min) | **12 → 10** | 67 → 19 |

Poziom 5 przychodzi u rozsądnego gracza o 14 min wcześniej, bo gracz oddaje prośby (Mądrość za prośbę) i odbiera rozdział 2 fabuły. Rozdział 2 („Bukiet na sprzedaż”) w #48 stał, bo przy aktywnej prośbie symulowana sprzedaż z rezerwą idzie przez panel straganu (`GardenStall.OpenLot` + `ConfirmPending`), który nie zapisuje zdarzenia fabuły `sell`; gdy Halina odpoczywa, gracz sprzedaje cały koszyk (`SellInventory`, zapisuje `sell`) i rozdział się zamyka. W grze dziś panel wyboru partii nie ma jeszcze przycisku (sprzedaż = cały koszyk), więc fabuła nie stoi — ale gdy panel dostanie przycisk (T14), jego potwierdzenie musi zapisywać `sell`. Wariant klientek 90 min nie łamie już celu rabat (10 zamiast 12 w D7).

## 8. Testy

| Uruchomienie | Wynik | Dowód |
|---|---|---|
| .NET 8 offline (`Tools/Tempo/run-offline.sh`), czyste reguły | 69/69 PASS | log w `Docs/Evidence/ODBLOKOWANIA/` |
| Unity EditMode (batchmode, flock) | wpisane po uruchomieniu | XML w `Docs/Evidence/ODBLOKOWANIA/` |

Nowe testy: `CoreMapUnlockSimulationTests` (7: bilans i softlock, gra dziś = baza #48, tabliczka przed zakupem i przerwa celu, strażnik tempa, tydzień 1 planu, odpoczynek Haliny, raport) i `CoreMapUnlockTests.HalinaShowsOneGoalAtATime`.

## 9. Ograniczenia

- Jeden seed, 7 dni, stała pogoda; strategie gracza są proste (zachłanny / oszczędny / rozrzutny).
- Zakupy niczego nie produkują (systemów nie ma) — po zakupie przychód zaniżony.
- Działki W2 r7 i ich ceny to propozycja planu W2, nie zatwierdzona ekonomia.
- Kolejka klientek to wariant badawczy z #48, nie gra.
