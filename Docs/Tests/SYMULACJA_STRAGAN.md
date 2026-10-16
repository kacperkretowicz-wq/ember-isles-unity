# Symulacja 7 dni — strojenie straganu (16.10.2026)

Nowy wynik z kodu gałęzi `claude/stragan-ekonomia`. Testy: `CoreStallTuningTests` (+ `CoreStallStoryTests` w Unity). Model i uzasadnienie liczb: `Docs/Plan/MODEL_STRAGANU.md`. Główny seed `31051987` i 7 dni, do tego kontrola na 6 seedach i maraton 6–8 h dziennie przez 14 dni (§6) — nie pełny odbiór T24 (100 seedów × 90 dni). Uzupełnienia konta B (16.10, 21:31–) są oznaczone.

## 1. Metoda

- **Baza:** model tempa T24 z #48 i odblokowania z #53 (te same sesje, seed, gracze i profile wersji gry: gra dziś, plan 1.0, plan 1.0 + W2, plan 1.0 z parcelą za monety). Halina: 45 min odpoczynku, nagroda bez zmian.
- **„Przed”** = przebiegi #53 (sprzedaż całego koszyka) i kolejka klientek #48. Wynik „przed” jest bajt w bajt taki sam jak na bazie `ed3b191` (sprawdzone ponownie przez konto B na kodzie końcowym: `symulacja-odblokowania.csv`, `symulacja-halina.csv`, `symulacja-tempo.csv`, `symulacja-tempo-3-dni.csv`, `symulacja-3-dni.csv` wygenerowane z `ed3b191` i z tej gałęzi). Uwaga: `Docs/Tests/symulacja-tempo.csv`, `symulacja-tempo-3-dni.csv` i `symulacja-3-dni.csv` w repo są starsze niż kod już na bazie #53 (zostały z #48) — ta gałąź ich nie zmienia.
- **„Po”** = gra po zmianie: przycisk „Sprzedaj” woła `GardenStallDemand.SellBasket` (kupcy przy straganie), mapa z zegarem (`PlaceGapHours` = 48 h). Wszystkie liczby straganu w jednym miejscu: `GardenStallTuning.Default`.
- **Gracz przy straganie z kupcami** nie kupuje nasion gatunku, którego ma w koszyku na dwie pełne partie, a gdy w koszyku leży więcej, niż kupcy wezmą przy dwóch pełnych straganach, sadzi tylko darmowe albo posiadane nasiona. Odkłada dla Haliny najtańsze sztuki jej kwiatu. Bez tej reguły zachłanny gracz kupował drogie nasiona do plonów, których nikt nie kupi, i kończył dzień z 0–5 monetami.
- **Nowe miary:** sprzedane sztuki i partie, zalegające plony (koszyk D7 i maksimum), minuty z mniej niż 10 monetami (głód), miejsca kupione w tygodniu 1.
- Pliki: [tabele i zdarzenia każdego przebiegu](SYMULACJA_STRAGAN_TABELE.md), [CSV dzienny](symulacja-stragan.csv). Odtworzenie bez Unity: `bash Tools/Tempo/run-offline.sh CoreStallTuningTests` → `/tmp/ogrodek-tempo-offline/sim`.

## 2. Przegląd kandydatów i wybór

Gracz rozsądny 90 min dziennie, plan 1.0 (pełna tabela kandydatów × 6 graczy × 2 profile: [tabele](SYMULACJA_STRAGAN_TABELE.md#przegląd-kandydatów-plan-10-i-plan-10--w2)).

| Kandydat | Sprzedaż w tyg. | Monety D1 / D3 / D5 / D7 | Szklarnia / dworek | Koszyk D7 | Tempo (8–14 chwil do 180 min) |
|---|---:|---|---|---:|---|
| przed: cały koszyk (#53) | 7777 | 524 / 1172 / 2700 / 4254 | D2 / D3 | 0 | OK |
| przed: klientki #48 | 1772 | 20 / 10 / 92 / 73 | — / — | 666 | OK |
| D: partia 10 szt., co 15 min | 4409 | 435 / 833 / 1052 / 2544 | D3 / D5 | 36 | OK |
| D30: partia 10 szt., co 30 min | 3991 | 316 / 715 / 990 / 2227 | D3 / D5 | 143 | 7 chwil |
| H40: 10 szt. i 40 monet, co 15 min | 2282 | 344 / 504 / 715 / 1625 | D3 / D5 | 133 | 7 chwil |
| H50: 10 szt. i 50 monet, co 20 min | 2020 | 274 / 412 / 580 / 1344 | D3 / D5 | 194 | 7 chwil |
| **H60: 10 szt. i 60 monet, co 20 min** | **2830** | **180 / 477 / 613 / 1710** | **D3 / D5** | **216** | **OK** |
| H60, co 22 min (`stall.js`) | 2830 | 180 / 477 / 613 / 1710 | D3 / D5 | 216 | OK |
| H70: 10 szt. i 70 monet, co 20 min | 3206 | 224 / 574 / 683 / 1784 | D3 / D5 | 125 | 7 chwil |
| H60 z 1/2 miejscami | 1393 | 232 / 172 / 218 / 905 | D3 / D5 | 339 | OK |

Wcześniejsze przebiegi z prostszym graczem (kupował nasiona, nie patrząc na stragan; nie ma ich w tabeli testu): sam limit monet 25–40 — zachłanny gracz wydawał wszystko na nasiona i kończył dni z 0–5 monetami; sam limit sztuk 4–6 — do 670 plonów w koszyku aktywnego gracza. Dlatego gracz w symulacji dostał regułę z §1. **Wybrany H60**, bo jako jedyny spełnia wszystkie kryteria naraz (MODEL_STRAGANU §4): tnie sprzedaż o 53–77% (rozsądny gracz: 64–75%), szklarnia i dworek w tygodniu 1, rytm rozsądnego gracza bez naruszeń, 0 minut głodu u rozsądnego i aktywnego, koszyk D7 trzy razy mniejszy niż w kolejce #48. Miejsca 2/4 zostają z `house.js` — wariant 1/2 daje mniej monet, ale łamie plan domu.

## 3. Przed → po: wszystkie profile i gracze

| Profil | Gracz | Monety D1/D3/D5/D7: przed → po | Bez celu D7: przed → po | Sprzedaż w tygodniu: przed → po | Zakupy miejsc (dzień): przed → po | Koszyk D7 po | Halina po | Naruszenia tempa po |
|---|---|---|---|---|---|---:|---|---|
| gra dziś | rozsądny 90 min | 524 / 1992 / 3520 / 5074 → 180 / 897 / 1550 / 2157 | 4954 → 2037 | 7777 → 1971 | — → — | 257 | 15 / 285 / 11% | brak |
| gra dziś | 30 min dziennie | 127 / 804 / 1993 / 3308 → 89 / 265 / 795 / 1283 | 3188 → 1283 | 5167 → 1662 | — → — | 110 | 12 / 235 / 11% | brak |
| gra dziś | 1 h dziennie | 243 / 857 / 2139 / 3067 → 163 / 504 / 910 / 1316 | 3067 → 1316 | 4886 → 1333 | — → — | 143 | 10 / 197 / 11% | brak |
| gra dziś | aktywny 135 min | 902 / 3198 / 5828 / 8316 → 486 / 1395 / 2315 / 3248 | 8156 → 3128 | 12674 → 2871 | — → — | 285 | 23 / 429 / 12% | brak |
| gra dziś | oszczędny 135 min | 795 / 2693 / 4380 / 6178 → 473 / 1340 / 2226 / 3033 | 6178 → 2913 | 8994 → 2713 | — → — | 256 | 20 / 378 / 11% | brak |
| gra dziś | rozrzutny 135 min | 249 / 1156 / 2368 / 3574 → 175 / 1543 / 3095 / 4621 | 3454 → 4501 | 7793 → 4443 | — → — | 321 | 19 / 370 / 7% | 4 nowości naraz (cel ≤ 3) |
| plan 1.0 | rozsądny 90 min | 524 / 1172 / 2700 / 4254 → 180 / 477 / 613 / 1710 | 4134 → 1590 | 7777 → 2830 | szklarnia-1 D2, dom-2 D3 → szklarnia-1 D3, dom-2 D5 | 216 | 15 / 285 / 8% | brak |
| plan 1.0 | 30 min dziennie | 127 / 804 / 1173 / 2488 → 89 / 265 / 375 / 361 | 2368 → 361 | 5167 → 1815 | szklarnia-1 D4, dom-2 D4 → szklarnia-1 D5, dom-2 D7 | 113 | 12 / 235 / 10% | brak |
| plan 1.0 | 1 h dziennie | 243 / 857 / 1319 / 2247 → 163 / 504 / 490 / 608 | 2247 → 608 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4 → szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0 | aktywny 135 min | 902 / 2378 / 5008 / 7496 → 486 / 975 / 1672 / 3072 | 7336 → 2952 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2 → szklarnia-1 D2, dom-2 D4 | 250 | 22 / 414 / 9% | brak |
| plan 1.0 | oszczędny 135 min | 795 / 1873 / 3560 / 5358 → 473 / 920 / 1500 / 2884 | 5358 → 2764 | 8994 → 4213 | szklarnia-1 D2, dom-2 D2 → szklarnia-1 D3, dom-2 D5 | 151 | 20 / 378 / 8% | brak |
| plan 1.0 | rozrzutny 135 min | 249 / 336 / 1548 / 2754 → 175 / 1123 / 2575 / 4857 | 2634 → 4737 | 7793 → 5499 | szklarnia-1 D3, dom-2 D3 → szklarnia-1 D3, dom-2 D5 | 255 | 19 / 370 / 6% | 4 nowości naraz (cel ≤ 3) |
| plan 1.0 + W2 | rozsądny 90 min | 524 / 1172 / 1900 / 996 → 180 / 477 / 613 / 910 | 0 → 0 | 7611 → 2830 | szklarnia-1 D2, dom-2 D3, w2-X7-11 D4, w2-X7-12 D6 → szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 216 | 15 / 285 / 8% | brak |
| plan 1.0 + W2 | 30 min dziennie | 127 / 804 / 1173 / 1688 → 89 / 265 / 375 / 361 | 0 → 0 | 5167 → 1815 | szklarnia-1 D4, dom-2 D4, w2-X7-11 D6 → szklarnia-1 D5, dom-2 D7 | 113 | 12 / 235 / 10% | brak |
| plan 1.0 + W2 | 1 h dziennie | 243 / 857 / 1319 / 1447 → 163 / 504 / 490 / 608 | 0 → 0 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4, w2-X7-11 D6 → szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0 + W2 | aktywny 135 min | 902 / 1578 / 158 / 3 → 486 / 975 / 1672 / 2272 | 0 → 0 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2, w2-X7-11 D3, w2-X7-12 D4, w2-X7-09 D5, w2-X7-10 D6, w2-X7-13 D7, w2-X7-07 D7 → szklarnia-1 D2, dom-2 D4, w2-X7-11 D6 | 250 | 22 / 414 / 9% | brak |
| plan 1.0 + W2 | oszczędny 135 min | 795 / 1873 / 2760 / 4558 → 473 / 920 / 1500 / 2084 | 0 → 0 | 8994 → 4213 | szklarnia-1 D2, dom-2 D2, w2-X7-11 D4 → szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 151 | 20 / 378 / 8% | brak |
| plan 1.0 + W2 | rozrzutny 135 min | 249 / 336 / 748 / 1954 → 175 / 1123 / 2575 / 4057 | 0 → 0 | 7793 → 5499 | szklarnia-1 D3, dom-2 D3, w2-X7-11 D5 → szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 255 | 19 / 370 / 6% | 4 nowości naraz (cel ≤ 3) |
| plan 1.0, parcela za monety | rozsądny 90 min | 524 / 1172 / 1800 / 3354 → 180 / 477 / 613 / 810 | 3234 → 690 | 7777 → 2830 | szklarnia-1 D2, dom-2 D3, parcela-2 D5 → szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 216 | 15 / 285 / 8% | brak |
| plan 1.0, parcela za monety | 30 min dziennie | 127 / 804 / 1173 / 2488 → 89 / 265 / 375 / 361 | 1468 → 0 | 5167 → 1815 | szklarnia-1 D4, dom-2 D4 → szklarnia-1 D5, dom-2 D7 | 113 | 12 / 235 / 10% | brak |
| plan 1.0, parcela za monety | 1 h dziennie | 243 / 857 / 1319 / 2247 → 163 / 504 / 490 / 608 | 1347 → 0 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4 → szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0, parcela za monety | aktywny 135 min | 902 / 2378 / 4108 / 6596 → 486 / 975 / 1672 / 2172 | 6436 → 2052 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2, parcela-2 D4 → szklarnia-1 D2, dom-2 D4, parcela-2 D6 | 250 | 22 / 414 / 9% | brak |
| plan 1.0, parcela za monety | oszczędny 135 min | 795 / 1873 / 2660 / 4458 → 473 / 920 / 1500 / 1984 | 4458 → 1864 | 8994 → 4213 | szklarnia-1 D2, dom-2 D2, parcela-2 D5 → szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 151 | 20 / 378 / 8% | brak |
| plan 1.0, parcela za monety | rozrzutny 135 min | 249 / 336 / 1548 / 1854 → 175 / 1123 / 2575 / 3957 | 1734 → 3837 | 7793 → 5499 | szklarnia-1 D3, dom-2 D3, parcela-2 D7 → szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 255 | 19 / 370 / 6% | 4 nowości naraz (cel ≤ 3) |

Co z tego wynika:

1. **Koniec tonięcia w koszyku.** Gracze zachłanni i oszczędni sprzedają w tygodniu 23–47% dawnej kwoty (rozsądny: 7777 → 2830 w planie 1.0, 1971 w grze dziś). Monety D7 w grze dziś: rozsądny 5074 → 2157, aktywny 8316 → 3248, 30 min 3308 → 1283.
2. **Zakupy zostają w planie tygodnia 1.** Rozsądny: szklarnia D3, dworek D5 (przed: D2 i D3). Aktywny: D2 i D4. 30 min: szklarnia D5, dworek D7. Szklarnia nigdy w dniu 1 i nigdy przed stopniem 5.
3. **Dworek L2 dokłada kupców.** Rozsądny w planie 1.0 (dworek D5) sprzedaje 2830 monet, w grze dziś (bez dworku) 1971 — +44%. Aktywny: 4083 wobec 2871.
4. **Działki W2: najwyżej 3 miejsca w tygodniu 1** (przed: aktywny 8 — szklarnia, dworek i 6 działek). Po: szklarnia, dworek, targ X7-11.
5. **„Bez celu” w planie 1.0 dalej ok. 1600 monet w D7** u rozsądnego gracza — po szklarni i dworku następny cel to para 11–12 na stopniu 10. Dekoracji („Urządź”, arch §8) w Unity jeszcze nie ma. W planie W2 i z parcelą za monety monety mają cel (0 / 690).
6. **Rozrzutny gracz** kończy tydzień z większą liczbą monet niż przed (4621 wobec 3574 w grze dziś): stragan nie weźmie wszystkiego, więc przestaje kupować drogie nasiona. To efekt prostej strategii symulatora, nie błąd zapisu.

## 4. Głód z kolejki #48 — przed i po

| Profil | Gracz | Monety D1 / D3 / D5 / D7: kolejka #48 → po | Szklarnia / dworek | Koszyk D7 | Min. z < 10 monetami | Halina (udział) |
|---|---|---|---|---|---|---|
| plan 1.0 | rozsądny 90 min | 20 / 10 / 92 / 73 → 180 / 477 / 613 / 1710 | — → D3 / D5 | 666 → 216 | 41 → 0 | 15% → 8% |
| plan 1.0 | 30 min dziennie | 16 / 1 / 33 / 12 → 89 / 265 / 375 / 361 | — → D5 / D7 | 358 → 113 | 152 → 9 | 31% → 10% |
| plan 1.0 | aktywny 135 min | 53 / 25 / 14 / 44 → 486 / 975 / 1672 / 3072 | D5 / D7 → D2 / D4 | 936 → 250 | 42 → 0 | 14% → 9% |

Kolejka #48 dawała 1–3 sztuki na klientkę co 22 min; teraz kupiec bierze partię do 10 sztuk i 60 monet, a po powrocie do gry czeka pełny stragan. Halina zostaje pobocznym przychodem (6–12%, co najmniej jedna prośba dziennie) — bez zmiany jej odpoczynku i nagrody.

## 5. Start uszczuplony z PR #55

Wariant liczony dodatkowo: 12 monet na start zamiast 120 (stokrotka i tak kosztuje 0). Halina i pary jak w #53.

| Profil | Gracz | Monety D1 / D3 / D5 / D7 | Zakupy | Min. z < 10 monetami | Tempo |
|---|---|---|---|---:|---|
| gra dziś | rozsądny 90 min | 201 / 755 / 1372 / 2014 | — | 21 | OK |
| gra dziś | 30 min dziennie | 3 / 331 / 719 / 1199 | — | 29 | OK |
| gra dziś | 1 h dziennie | 51 / 308 / 825 / 1262 | — | 14 | OK |
| gra dziś | aktywny 135 min | 360 / 1273 / 2227 / 3159 | — | 16 | OK |
| plan 1.0 | rozsądny 90 min | 201 / 335 / 417 / 1449 | szklarnia D3, dworek D5 | 21 | OK |
| plan 1.0 | 30 min dziennie | 3 / 331 / 299 / 262 | szklarnia D5, dworek D7 | 29 | OK |
| plan 1.0 | 1 h dziennie | 51 / 308 / 405 / 444 | szklarnia D4, dworek D6 | 14 | OK |
| plan 1.0 | aktywny 135 min | 360 / 853 / 1589 / 2813 | szklarnia D2, dworek D4 | 16 | OK |

Start z 12 monetami nie blokuje gry (0 minut softlocka): gracz sadzi darmowe stokrotki, a stragan daje monety. W tygodniu ma 14–29 minut gry z mniej niż 10 monetami (przy 120 monetach na start: 0–9).

Rozbieżności z #55 (do decyzji, nie rozstrzygam): (1) #55 nie włącza próśb sąsiadów w D1–D7, #53 ma prośby Haliny od startu z 45 min odpoczynku; (2) #55 udostępnia rozbudowę od D2 po zapowiedzi i 600 s aktywnej gry, #53/#48 — parę 7–8 od razu po pierwszej sprzedaży (stopień 1); (3) #55 liczy 3 systemy w tygodniu 1 (uprawa, stragan, rozbudowa), plan 1.0 w #53 dokłada szklarnię i dworek; (4) #55 ma „model sprzedaży co 120 s” (`modelSaleIntervalSeconds`), a ten PR — kupca co 20 min; (5) woda 24 w #55 jest polem bez zużycia, w symulatorze podlewanie nic nie kosztuje.

## 6. Tempo, jeden cel i liczba nowości

- **Strażnik tempa #48** (`CoreTempoTests.Violations`) na wszystkich 32 przebiegach „po”: brak naruszeń u rozsądnego, 30 min, 1 h, aktywnego i oszczędnego gracza we wszystkich profilach oraz w starcie #55.
- **Jeden wyjątek: rozrzutny 135 min** — w 65. min gry (D1 16:00) zbiór kilku stokrotek naraz przekracza dwa progi zbiorów (szczypiorek 16, ogórek 20) w tej samej minucie, w której stopień 3 odkrywa miętę i koper: **4 gatunki naraz** (cel ≤ 3). Bez par i bez miejsc. To zbieg progów T24 (mięta i koper mają ten sam stopień 3; rozsądny gracz ma tu dokładnie 3 naraz), który dotąd ukrywał drogi koszyk rozrzutnego gracza. Test `TempoGuardHoldsWithTheTunedStall` dopuszcza tylko ten jeden zbieg (4 gatunki, nic więcej) i opisuje go. Propozycja: rozłożyć odkrycia (np. najwyżej 2 gatunki na chwilę albo koper na stopień 4) — pytanie do Kacpra.
- **Krawędź rytmu rozsądnego gracza (główny seed):** 8 chwil z nowością do 180 min przy H60 (przed: 10), czyli dokładnie dolna granica strażnika (8–14); przy 50 i 70 monetach 7 — te same nowości, ale dwie wypadają w minucie awansu.
- **Inne seedy (konto B):** na 5 z 6 seedów rozsądny gracz po strojeniu ma **7 chwil** (przed: 8–11). Stopień 5 zostaje w dniu 3 (plan: „w okolicy dnia 3”), szklarnia D3 i dworek D5 na każdym seedzie, sprzedaż 28–43% dawnej. Przyczyna: przy ograniczonym popycie gracz sadzi tańsze rośliny, więc stopień 4 przychodzi ok. 135. min zamiast 90., a stopień 5 z dalią tuż po 180. min; nowości zlewają się z minutą awansu. Przegląd 8 ustawień straganu na tych samych 6 seedach (`bash Tools/Tempo/run-stall-sweep.sh`, gracze rozsądny, 30 min, aktywny; plan 1.0):

| Ustawienie (partia sztuk / odstęp kupca / budżet partii) | Chwile rozsądnego do 180 min (6 seedów) | Seedy z naruszeniem | Sprzedaż rozsądnego w tyg. (średnio) | Sprzedaż po / przed (18 przebiegów) | Zakupy rozsądnego |
|---|---|---:|---:|---|---|
| **10 szt. / 20 min / 60 monet (wybrane)** | 8, 7, 7, 7, 7, 7 | 5 | 2748 | 0,28–0,43 | D3 + D5 na każdym seedzie |
| 12 szt. / 20 min / 60 | 7, 7, 7, 7, 7, 7 | 6 | 2841 | 0,33–0,44 | jw. |
| 15 szt. / 20 min / 60 | 7, 8, 7, 7, 7, 7 | 5 | 3043 | 0,37–0,44 | jw. |
| 20 szt. / 20 min / 60 | 7, 8, 8, 9, 8, 8 | 1 (główny seed) | 3461 | 0,38–0,49 | jw. |
| 10 szt. / 15 min / 60 | 7, 8, 7, 8, 7, 7 | 4 | 3151 | 0,35–0,46 | jw. |
| 15 szt. / 15 min / 60 | 8, 8, 7, 7, 7, 9 | 3 | 3761 | 0,38–0,54 | jw. |
| 15 szt. / 20 min / 50 | 7, 8, 8, 7, 7, 8 | 3 | 2668 | 0,33–0,41 | jw. |
| 15 szt. / 20 min / 70 | 7, 8, 7, 7, 7, 7 | 5 | 3472 | 0,42–0,59 | jw. |

  Kolejność seedów: 31051987, 7, 101, 2026, 4242, 99991. Żadne ustawienie nie trzyma 8 chwil na wszystkich seedach, a jedyne bliskie (20 sztuk) łamie główny seed i sprzedaje więcej. Liczba chwil skacze o ±1 przy każdej zmianie — to granica strażnika przy straganie z ograniczonym popytem, nie błąd jednego ustawienia. Zostaje wybór z §2; test `OtherSeedsKeepTheWeekOneShape` dopuszcza na innych seedach tylko to jedno naruszenie (7 chwil u rozsądnego) i pilnuje stopnia 5 w dniu 3. Do decyzji: odbiór strażnika na wielu seedach i czy dolna granica 8 ma obowiązywać przy kupcach (albo rozłożyć progi odkryć T24).
- **Jeden cel Haliny + 10 min przerwy:** w każdym przebiegu „po” oferta miejsca przychodzi co najmniej 10 min po poprzedniej nowości i kolejna oferta dopiero po zakupie poprzedniej (test `HalinaShowsOneGoalAtATimeWithTheTenMinutePause`).
- **Miejsca w tygodniu 1:** najwyżej 3 we wszystkich przebiegach, każde co najmniej 48 h po poprzednim (test `WeekOneHasAtMostThreeNewPlacesTwoDaysApart`).
- **Maraton 6–8 h dziennie (konto B):** taki gracz ma stopień 5 już w dniu 1. Przy samej przerwie 48 h kupował w planie W2 **4 miejsca w tygodniu 1** (szklarnia D1, dworek D3, targ D5, działka pod stodołę D7 — przebieg kontrolny na kodzie `53118f9`). Dlatego doszła druga reguła: najwyżej 3 miejsca w dowolnych 7 dniach (`GardenMapUnlocks.PlacesPerWeek`). Po zmianie, 14 dni planu W2:

| Gracz | Stopień 5 | Zakupy (dzień) | Miejsca w tyg. 1 | Najwięcej w 7 dniach | Monety D7 / D14 |
|---|---:|---|---:|---:|---|
| maraton 6 h dziennie | D1 | szklarnia D1, dworek D3, targ X7-11 D5, X7-12 D8, X7-09 D10, X7-10 D12 | 3 | 3 | 4785 / 6185 |
| maraton 8 h dziennie | D1 | jw. | 3 | 3 | 5902 / 8474 |

  Test `MarathonPlayersGetAtMostThreePlacesInAnySevenDays` (i jednostkowy `FourthPlaceWaitsUntilTheOldestOfThreeIsAWeekOld`). Szklarnia w dniu 1 u maratończyka to skutek stopnia 5 w dniu 1 (progi T24), nie straganu — do wiadomości. Wszystkie przebiegi z §3–§5 dają z nową regułą ten sam wynik bajt w bajt (CSV bez zmian).
- **Softlock:** 0 minut w każdym przebiegu; bilans monet zgadza się co godzinę; offline nic się nie sprzedaje ani nie kupuje.

## 7. T14 — sprzedaż w panelu a rozdział 2

Potwierdzenie partii w panelu (`NativeGarden.ConfirmStallOffer`) zapisuje `sell` z kwotą — jak „Sprzedaj”. Test Unity `CoreStallStoryTests.PanelSaleCountsForTheSecondChapterLikeTheSellButton`: prawdziwy `NativeGarden` i `GardenStory` z księgą fabuły, rozdział 2: partia 10 tulipanów → zadanie „sell” = 50; ponowne potwierdzenie nic nie dolicza; „Sprzedaj” → 60; bez kupców nic się nie sprzedaje i nic nie zapisuje. Symulator odwzorowuje to samo (`StallSaleCountsForTheSecondChapterInTheSimulator`).

## 8. Testy

| Uruchomienie | Wynik | Dowód |
|---|---|---|
| .NET 8 offline (`Tools/Tempo/run-offline.sh`), czyste reguły | 79/79 PASS (69 dawnych + 10 nowych) | `Docs/Evidence/STRAGAN/offline-full.log` |
| Unity EditMode em-1 (batchmode, flock; kod `e4915e0`) | **190/190 Passed** (179 dawnych + 11 nowych), 408 s | `Docs/Evidence/STRAGAN/editmode-em1.xml` |
| Unity EditMode em-2 (kod `6cf7ec1`) | **190/190 Passed** | `Docs/Evidence/STRAGAN/editmode-em2.xml` |
| .NET 8 offline, kod końcowy (konto B: + 6 seedów, maraton, reguła 3 miejsc w 7 dniach) | 82/82 PASS | `Docs/Evidence/STRAGAN/offline-full.log` |
| Unity EditMode em-3 (kod końcowy) | wpisane po uruchomieniu | `Docs/Evidence/STRAGAN/` |

Raporty symulacji z Unity (em-1) i z .NET są identyczne bajt w bajt (`symulacja-stragan.csv`, `symulacja-stragan-tabele.md`, `symulacja-odblokowania.csv`, `symulacja-tempo.csv`).

## 9. Ograniczenia

- Główny seed i 6 seedów kontrolnych, 7 dni (maraton 14), stała pogoda, proste strategie gracza (w tym nowa reguła „nie kupuje nasion do plonów, których nikt nie kupi” — od niej zależy tempo Mądrości przy kupcach, §6).
- Szklarnia, dworek i działki niczego nie produkują (poza miejscami straganu z dworku). Dekoracji („Urządź”) nie ma w symulacji ani w Unity.
- Kupiec nie ma życzenia (gatunku), imienia ani premii — to dalsze karty (T14+, `stall.js`).
- Nie badano ceny malejącej przy zalewie (`market.js`).
