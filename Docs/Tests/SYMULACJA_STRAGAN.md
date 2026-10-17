# Symulacja 7 dni — strojenie straganu (16.10.2026)

Nowy wynik z kodu gałęzi `claude/stragan-ekonomia`. Testy: `CoreStallTuningTests` (+ `CoreStallStoryTests` w Unity). Model i uzasadnienie liczb: `Docs/Plan/MODEL_STRAGANU.md`. Główny seed `31051987` i 7 dni, do tego kontrola na 6 seedach i maraton 6–8 h dziennie przez 14 dni (§6) — nie pełny odbiór T24 (100 seedów × 90 dni). Uzupełnienia konta B (16.10, 21:31–) są oznaczone.

## 0. Zmiana modelu po decyzji Kacpra 16.10 22:36 i 22:39 (konto B)

- **Stragan sprzedaje każdemu klientowi w kolejce** (22:36). Zamiast „kupców przy straganie” jest kolejka klientów: mieści 2 osoby przy domu L1 i 4 przy dworku L2, kolejny klient przychodzi co 20 min (offline tylko do pełnej kolejki), **każdy klient w kolejce kupuje z koszyka** jedną partię (do 10 szt. i 60 monet). Gra obsługuje kolejkę **sama** (`GardenStallDemand.ServeQueue`, w `NativeGarden.Update` co 2 s, poza samouczkiem), zostawiając plony na bieżącą prośbę Haliny; „Sprzedaj” robi to od ręki. Licznik „W kolejce: N” (`QueueText`) do panelu T14.
- **Stragan = plac targowy, wczesne odblokowanie** (22:39). Nowy wpis katalogu mapy `stragan` („Plac targowy”): stopień 1, **10 monet**, tabliczka od startu, w każdej wersji gry, pierwszy cel Haliny (przed parą 7–8). Bez niego w kolejce nie ma klientów. Gracz w symulacji kupuje go **zaraz po samouczku** (rozsądny: D1, 11. min gry; start #55 z 12 monetami też go stać). Po odblokowaniu kolejka jest od razu pełna. (W modelu `1cb0ab8` plac liczył się do tempa miejsc — zmienione w rundzie 2, punkt niżej.)
- **Runda 2 (kod `7c6e164`, Kacper 16.10 23:40 pkt 4 i 7):** plac otwiera samouczek (krok „market” przed sprzedażą Basi; gracz w symulacji kupuje go w 1. minucie gry) i plac jest **poza tempem miejsc** — nie liczy się do 3 miejsc w 7 dniach i nie zaczyna przerwy 48 h. Tabele niżej przeliczone 17.10 rano na kodzie `c481a3b` (= `7c6e164` + poprawka testu; Unity em-7 = .NET bajt w bajt). Skutki: rozsądny gracz bez zmian (170 / 467 / 603 / 1700, sprzedaż 2830, szklarnia D3, dworek D5); w planie W2 po placu są jeszcze 3 miejsca w tygodniu 1 (szklarnia D3, dworek D5, targ X7-11 D7); aktywny 135 min kupuje szklarnię D2 i dworek D4 (wcześniej D3 / D5); maraton: szklarnia D1, dworek D3, targ D5.
- **„Przed”** = świat #53 (stragan od startu, w symulatorze wpisany jako kupiony za 0 w chwili startu). Wszystkie CSV „przed” są dalej bajt w bajt jak na bazie `ed3b191`. Wszystkie tabele „po” niżej są przeliczone na modelu z rundy 2 (kod `7c6e164`).
- **Balans zachowany:** rozsądny gracz w planie 1.0 ma 170 / 467 / 603 / 1700 monet w D1/D3/D5/D7 (poprzedni model: 180 / 477 / 613 / 1710 — różnica to 10 monet za plac), sprzedaż w tygodniu 2830 zamiast 7777, szklarnia D3, dworek D5.

## 1. Metoda

- **Baza:** model tempa T24 z #48 i odblokowania z #53 (te same sesje, seed, gracze i profile wersji gry: gra dziś, plan 1.0, plan 1.0 + W2, plan 1.0 z parcelą za monety). Halina: 45 min odpoczynku, nagroda bez zmian.
- **„Przed”** = przebiegi #53 (sprzedaż całego koszyka) i kolejka klientek #48. Wynik „przed” jest bajt w bajt taki sam jak na bazie `ed3b191` (sprawdzone ponownie przez konto B na kodzie końcowym: `symulacja-odblokowania.csv`, `symulacja-halina.csv`, `symulacja-tempo.csv`, `symulacja-tempo-3-dni.csv`, `symulacja-3-dni.csv` wygenerowane z `ed3b191` i z tej gałęzi). Uwaga: `Docs/Tests/symulacja-tempo.csv`, `symulacja-tempo-3-dni.csv` i `symulacja-3-dni.csv` w repo są starsze niż kod już na bazie #53 (zostały z #48) — ta gałąź ich nie zmienia.
- **„Po”** = gra po zmianie: kolejka klientów (`GardenStallDemand.ServeQueue` → `SellBasket`) po odblokowaniu placu targowego, mapa z zegarem (`PlaceGapHours` = 48 h, `PlacesPerWeek` = 3). Wszystkie liczby straganu w jednym miejscu: `GardenStallTuning.Default`.
- **Gracz przy straganie z kolejką klientów** nie kupuje nasion gatunku, którego ma w koszyku na dwie pełne partie, a gdy w koszyku leży więcej, niż kupcy wezmą przy dwóch pełnych straganach, sadzi tylko darmowe albo posiadane nasiona. Odkłada dla Haliny najtańsze sztuki jej kwiatu. Bez tej reguły zachłanny gracz kupował drogie nasiona do plonów, których nikt nie kupi, i kończył dzień z 0–5 monetami. Gracz sprzedaje co minutę aktywnej gry — tak jak automatyczna obsługa kolejki w grze.
- **Nowe miary:** sprzedane sztuki i partie, zalegające plony (koszyk D7 i maksimum), minuty z mniej niż 10 monetami (głód), miejsca kupione w tygodniu 1.
- Pliki: [tabele i zdarzenia każdego przebiegu](SYMULACJA_STRAGAN_TABELE.md), [CSV dzienny](symulacja-stragan.csv). Odtworzenie bez Unity: `bash Tools/Tempo/run-offline.sh CoreStallTuningTests` → `/tmp/ogrodek-tempo-offline/sim`.

## 2. Przegląd kandydatów i wybór

Gracz rozsądny 90 min dziennie, plan 1.0 (nowy model z placem targowym; pełna tabela kandydatów × 6 graczy × 2 profile: [tabele](SYMULACJA_STRAGAN_TABELE.md#przegląd-kandydatów-plan-10-i-plan-10--w2)).

| Kandydat | Sprzedaż w tyg. | Monety D1 / D3 / D5 / D7 | Szklarnia / dworek | Koszyk D7 | Tempo (8–14 chwil do 180 min) |
|---|---:|---|---|---:|---|
| przed: cały koszyk (#53) | 7777 | 524 / 1172 / 2700 / 4254 | D2 / D3 | 0 | OK |
| przed: klientki #48 | 1772 | 20 / 10 / 92 / 73 | — / — | 666 | OK |
| D: partia 10 szt., co 15 min | 4409 | 425 / 823 / 1042 / 2534 | D3 / D5 | 36 | OK |
| D30: partia 10 szt., co 30 min | 3991 | 306 / 705 / 980 / 2217 | D3 / D5 | 143 | 7 chwil |
| H40: 10 szt. i 40 monet, co 15 min | 2282 | 334 / 494 / 705 / 1615 | D3 / D5 | 133 | 7 chwil |
| H50: 10 szt. i 50 monet, co 20 min | 2020 | 264 / 402 / 570 / 1334 | D3 / D5 | 194 | 7 chwil |
| **H60: 10 szt. i 60 monet, co 20 min** | **2830** | **170 / 467 / 603 / 1700** | **D3 / D5** | **216** | **OK** |
| H60, co 22 min (`stall.js`) | 2830 | 170 / 467 / 603 / 1700 | D3 / D5 | 216 | OK |
| H70: 10 szt. i 70 monet, co 20 min | 3206 | 214 / 564 / 673 / 1774 | D3 / D5 | 125 | 7 chwil |
| H60 z 1/2 miejscami | 1401 | 230 / 197 / 226 / 913 | D3 / D5 | 339 | OK |

Wcześniejsze przebiegi z prostszym graczem (kupował nasiona, nie patrząc na stragan; nie ma ich w tabeli testu): sam limit monet 25–40 — zachłanny gracz wydawał wszystko na nasiona i kończył dni z 0–5 monetami; sam limit sztuk 4–6 — do 670 plonów w koszyku aktywnego gracza. Dlatego gracz w symulacji dostał regułę z §1. **Wybrany H60**, bo jako jedyny spełnia wszystkie kryteria naraz (MODEL_STRAGANU §4): tnie sprzedaż o 50–77% (rozsądny gracz: 64–75%), szklarnia i dworek w tygodniu 1, rytm rozsądnego gracza bez naruszeń na głównym seedzie, 0–3 minuty głodu u rozsądnego i aktywnego (3 minuty po zapłacie 10 monet za plac), koszyk D7 trzy razy mniejszy niż w kolejce #48. Miejsca 2/4 zostają z `house.js` — wariant 1/2 daje mniej monet, ale łamie plan domu.

## 3. Przed → po: wszystkie profile i gracze

| Profil | Gracz | Monety D1/D3/D5/D7: przed → po | Bez celu D7: przed → po | Sprzedaż w tygodniu: przed → po | Zakupy miejsc (dzień): przed → po | Koszyk D7 po | Halina po | Naruszenia tempa po |
|---|---|---|---|---|---|---:|---|---|
| gra dziś | rozsądny 90 min | 524 / 1992 / 3520 / 5074 → 170 / 887 / 1540 / 2147 | 4954 → 2027 | 7777 → 1971 | — → stragan D1 | 257 | 15 / 285 / 11% | brak |
| gra dziś | 30 min dziennie | 127 / 804 / 1993 / 3308 → 85 / 332 / 852 / 1318 | 3188 → 1318 | 5167 → 1679 | — → stragan D1 | 104 | 13 / 247 / 11% | brak |
| gra dziś | 1 h dziennie | 243 / 857 / 2139 / 3067 → 153 / 494 / 900 / 1306 | 3067 → 1306 | 4886 → 1333 | — → stragan D1 | 143 | 10 / 197 / 11% | brak |
| gra dziś | aktywny 135 min | 902 / 3198 / 5828 / 8316 → 476 / 1385 / 2305 / 3238 | 8156 → 3118 | 12674 → 2871 | — → stragan D1 | 285 | 23 / 429 / 12% | brak |
| gra dziś | oszczędny 135 min | 795 / 2693 / 4380 / 6178 → 426 / 1375 / 2227 / 3070 | 6178 → 2950 | 8994 → 2836 | — → stragan D1 | 238 | 20 / 378 / 11% | brak |
| gra dziś | rozrzutny 135 min | 249 / 1156 / 2368 / 3574 → 108 / 1035 / 1957 / 2865 | 3454 → 2745 | 7793 → 2754 | — → stragan D1 | 259 | 20 / 378 / 11% | brak |
| plan 1.0 | rozsądny 90 min | 524 / 1172 / 2700 / 4254 → 170 / 467 / 603 / 1700 | 4134 → 1580 | 7777 → 2830 | szklarnia-1 D2, dom-2 D3 → stragan D1, szklarnia-1 D3, dom-2 D5 | 216 | 15 / 285 / 8% | brak |
| plan 1.0 | 30 min dziennie | 127 / 804 / 1173 / 2488 → 85 / 332 / 432 / 381 | 2368 → 381 | 5167 → 1832 | szklarnia-1 D4, dom-2 D4 → stragan D1, szklarnia-1 D5, dom-2 D7 | 108 | 13 / 247 / 11% | brak |
| plan 1.0 | 1 h dziennie | 243 / 857 / 1319 / 2247 → 153 / 494 / 480 / 598 | 2247 → 598 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4 → stragan D1, szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0 | aktywny 135 min | 902 / 2378 / 5008 / 7496 → 476 / 965 / 1662 / 3062 | 7336 → 2942 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2 → stragan D1, szklarnia-1 D2, dom-2 D4 | 250 | 22 / 414 / 9% | brak |
| plan 1.0 | oszczędny 135 min | 795 / 1873 / 3560 / 5358 → 426 / 955 / 1404 / 2716 | 5358 → 2596 | 8994 → 4101 | szklarnia-1 D2, dom-2 D2 → stragan D1, szklarnia-1 D3, dom-2 D5 | 175 | 19 / 370 / 8% | brak |
| plan 1.0 | rozrzutny 135 min | 249 / 336 / 1548 / 2754 → 108 / 615 / 1134 / 2955 | 2634 → 2835 | 7793 → 4341 | szklarnia-1 D3, dom-2 D3 → stragan D1, szklarnia-1 D3, dom-2 D5 | 208 | 17 / 332 / 7% | brak |
| plan 1.0 + W2 | rozsądny 90 min | 524 / 1172 / 1900 / 996 → 170 / 467 / 603 / 900 | 0 → 0 | 7611 → 2830 | szklarnia-1 D2, dom-2 D3, w2-X7-11 D4, w2-X7-12 D6 → stragan D1, szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 216 | 15 / 285 / 8% | brak |
| plan 1.0 + W2 | 30 min dziennie | 127 / 804 / 1173 / 1688 → 85 / 332 / 432 / 381 | 0 → 0 | 5167 → 1832 | szklarnia-1 D4, dom-2 D4, w2-X7-11 D6 → stragan D1, szklarnia-1 D5, dom-2 D7 | 108 | 13 / 247 / 11% | brak |
| plan 1.0 + W2 | 1 h dziennie | 243 / 857 / 1319 / 1447 → 153 / 494 / 480 / 598 | 0 → 0 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4, w2-X7-11 D6 → stragan D1, szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0 + W2 | aktywny 135 min | 902 / 1578 / 158 / 3 → 476 / 965 / 1662 / 2262 | 0 → 0 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2, w2-X7-11 D3, w2-X7-12 D4, w2-X7-09 D5, w2-X7-10 D6, w2-X7-13 D7, w2-X7-07 D7 → stragan D1, szklarnia-1 D2, dom-2 D4, w2-X7-11 D6 | 250 | 22 / 414 / 9% | brak |
| plan 1.0 + W2 | oszczędny 135 min | 795 / 1873 / 2760 / 4558 → 426 / 955 / 1404 / 1916 | 0 → 0 | 8994 → 4101 | szklarnia-1 D2, dom-2 D2, w2-X7-11 D4 → stragan D1, szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 175 | 19 / 370 / 8% | brak |
| plan 1.0 + W2 | rozrzutny 135 min | 249 / 336 / 748 / 1954 → 108 / 615 / 1134 / 2155 | 0 → 0 | 7793 → 4341 | szklarnia-1 D3, dom-2 D3, w2-X7-11 D5 → stragan D1, szklarnia-1 D3, dom-2 D5, w2-X7-11 D7 | 208 | 17 / 332 / 7% | brak |
| plan 1.0, parcela za monety | rozsądny 90 min | 524 / 1172 / 1800 / 3354 → 170 / 467 / 603 / 800 | 3234 → 680 | 7777 → 2830 | szklarnia-1 D2, dom-2 D3, parcela-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 216 | 15 / 285 / 8% | brak |
| plan 1.0, parcela za monety | 30 min dziennie | 127 / 804 / 1173 / 2488 → 85 / 332 / 432 / 381 | 1468 → 0 | 5167 → 1832 | szklarnia-1 D4, dom-2 D4 → stragan D1, szklarnia-1 D5, dom-2 D7 | 108 | 13 / 247 / 11% | brak |
| plan 1.0, parcela za monety | 1 h dziennie | 243 / 857 / 1319 / 2247 → 153 / 494 / 480 / 598 | 1347 → 0 | 4886 → 1625 | szklarnia-1 D4, dom-2 D4 → stragan D1, szklarnia-1 D4, dom-2 D6 | 69 | 10 / 197 / 10% | brak |
| plan 1.0, parcela za monety | aktywny 135 min | 902 / 2378 / 4108 / 6596 → 476 / 965 / 1662 / 2162 | 6436 → 2042 | 12674 → 4083 | szklarnia-1 D2, dom-2 D2, parcela-2 D4 → stragan D1, szklarnia-1 D2, dom-2 D4, parcela-2 D6 | 250 | 22 / 414 / 9% | brak |
| plan 1.0, parcela za monety | oszczędny 135 min | 795 / 1873 / 2660 / 4458 → 426 / 955 / 1404 / 1816 | 4458 → 1696 | 8994 → 4101 | szklarnia-1 D2, dom-2 D2, parcela-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 175 | 19 / 370 / 8% | brak |
| plan 1.0, parcela za monety | rozrzutny 135 min | 249 / 336 / 1548 / 1854 → 108 / 615 / 1134 / 2055 | 1734 → 1935 | 7793 → 4341 | szklarnia-1 D3, dom-2 D3, parcela-2 D7 → stragan D1, szklarnia-1 D3, dom-2 D5, parcela-2 D7 | 208 | 17 / 332 / 7% | brak |

Co z tego wynika:

1. **Koniec tonięcia w koszyku.** Gracze zachłanni i oszczędni sprzedają w tygodniu 23–50% dawnej kwoty (rozsądny: 7777 → 2830 w planie 1.0, 1971 w grze dziś). Monety D7 w grze dziś: rozsądny 5074 → 2147, aktywny 8316 → 3238, 30 min 3308 → 1318.
2. **Zakupy zostają w planie tygodnia 1.** Rozsądny: plac targowy D1, szklarnia D3, dworek D5 (przed: szklarnia D2 i dworek D3). Aktywny: D2 i D4 (plac nie zaczyna już przerwy 48 h). 30 min: szklarnia D5, dworek D7. Szklarnia nigdy w dniu 1 i nigdy przed stopniem 5 (poza maratonem z §6, który ma stopień 5 w dniu 1).
3. **Dworek L2 wydłuża kolejkę.** Rozsądny w planie 1.0 (dworek D5) sprzedaje 2830 monet, w grze dziś (bez dworku) 1971 — +44%. Aktywny: 4083 wobec 2871 (+42%).
4. **Tydzień 1 = najwyżej 3 nowe miejsca** (przed: aktywny w planie W2 — 8). Po: plac targowy (poza limitem — otwiera go samouczek) i najwyżej 3 miejsca; w planie W2: szklarnia, dworek i targ X7-11 (rozsądny D3 / D5 / D7, aktywny D2 / D4 / D6).
5. **„Bez celu” w planie 1.0 dalej ok. 1600 monet w D7** u rozsądnego gracza (1580) — po szklarni i dworku następny cel to para 11–12 na stopniu 10. Dekoracji („Urządź”, arch §8) w Unity jeszcze nie ma. W planie W2 i z parcelą za monety monety mają cel (0 / 680).
6. **Rozrzutny gracz** sprzedaje 35–56% dawnej kwoty; w planie 1.0 kończy tydzień z 2955 monetami wobec 2754 przed (stragan nie weźmie wszystkiego, więc przestaje kupować drogie nasiona) — efekt prostej strategii symulatora.

## 4. Głód z kolejki #48 — przed i po

| Profil | Gracz | Monety D1 / D3 / D5 / D7: kolejka #48 → po | Szklarnia / dworek | Koszyk D7 | Min. z < 10 monetami | Halina (udział) |
|---|---|---|---|---|---|---|
| plan 1.0 | rozsądny 90 min | 20 / 10 / 92 / 73 → 170 / 467 / 603 / 1700 | — / — → D3 / D5 | 666 → 216 | 41 → 3 | 15% → 8% |
| plan 1.0 | 30 min dziennie | 16 / 1 / 33 / 12 → 85 / 332 / 432 / 381 | — / — → D5 / D7 | 358 → 108 | 152 → 9 | 31% → 11% |
| plan 1.0 | aktywny 135 min | 53 / 25 / 14 / 44 → 476 / 965 / 1662 / 3062 | D5 / D7 → D2 / D4 | 936 → 250 | 42 → 0 | 14% → 9% |

Kolejka #48 dawała 1–3 sztuki na klientkę co 22 min; teraz każdy klient w kolejce kupuje partię do 10 sztuk i 60 monet, a po powrocie do gry kolejka jest pełna. Halina zostaje pobocznym przychodem (6–12%, co najmniej jedna prośba dziennie) — bez zmiany jej odpoczynku i nagrody.

## 5. Start uszczuplony z PR #55

Wariant liczony dodatkowo: 12 monet na start zamiast 120 (stokrotka i tak kosztuje 0; 1+5 nasion i 24 wody z #55 nie zmieniają symulacji — darmowe nasiona i podlewanie bez kosztu). Halina i pary jak w #53. Plac targowy (10 monet) gracz kupuje zaraz po samouczku.

| Profil | Gracz | Monety D1 / D3 / D5 / D7 | Zakupy | Min. z < 10 monetami | Tempo |
|---|---|---|---|---:|---|
| gra dziś | rozsądny 90 min | 138 / 747 / 1295 / 1945 | stragan D1 | 14 | OK |
| gra dziś | 30 min dziennie | 0 / 224 / 720 / 1265 | stragan D1 | 29 | 30 min dziennie: 4 nowości naraz (cel ≤ 3) |
| gra dziś | 1 h dziennie | 51 / 448 / 852 / 1221 | stragan D1 | 14 | OK |
| gra dziś | aktywny 135 min | 378 / 1259 / 2154 / 3118 | stragan D1 | 13 | OK |
| plan 1.0 | rozsądny 90 min | 138 / 327 / 277 / 1425 | stragan D1, szklarnia-1 D3, dom-2 D5 | 14 | OK |
| plan 1.0 | 30 min dziennie | 0 / 224 / 300 / 520 | stragan D1, szklarnia-1 D4, dom-2 D7 | 29 | 30 min dziennie: 4 nowości naraz (cel ≤ 3) |
| plan 1.0 | 1 h dziennie | 51 / 448 / 432 / 432 | stragan D1, szklarnia-1 D4, dom-2 D6 | 14 | OK |
| plan 1.0 | aktywny 135 min | 378 / 839 / 1608 / 2798 | stragan D1, szklarnia-1 D2, dom-2 D4 | 13 | OK |

Start z 12 monetami nie blokuje gry (0 minut softlocka): po placu targowym gracz ma 2 monety, sadzi darmowe stokrotki, a kolejka daje monety. W tygodniu ma 13–29 minut gry z mniej niż 10 monetami (przy 120 monetach na start: 0–9). Gracz 30 min ma tu zbieg 4 odkryć gatunków naraz (szczypiorek, ogórek, mięta, koper w D2 09:00) — ten sam zbieg progów T24 co opisany w §6.

Rozbieżności z #55 (do decyzji, nie rozstrzygam): (1) #55 nie włącza próśb sąsiadów w D1–D7, #53 ma prośby Haliny od startu z 45 min odpoczynku; (2) #55 udostępnia rozbudowę od D2 po zapowiedzi i 600 s aktywnej gry, #53/#48 — parę 7–8 od razu po pierwszej sprzedaży (stopień 1); (3) #55 liczy 3 systemy w tygodniu 1 (uprawa, stragan, rozbudowa), plan 1.0 w #53 dokłada szklarnię i dworek; (4) #55 ma „model sprzedaży co 120 s” (`modelSaleIntervalSeconds`), a ten PR — klienta co 20 min; (6) #55 i T14 mają limit „max 2 gatunki naraz” (sklep nasion) — symulator go nie modeluje (gracze sadzą więcej gatunków); (7) #55 nie zna placu targowego jako odblokowania — samouczek musi doprowadzić gracza do zakupu za 10 monet; (5) woda 24 w #55 jest polem bez zużycia, w symulatorze podlewanie nic nie kosztuje.

## 6. Tempo, jeden cel i liczba nowości

- **Strażnik tempa #48** (`CoreTempoTests.Violations`) na wszystkich 32 przebiegach „po”: brak naruszeń u rozsądnego, 30 min, 1 h, aktywnego i oszczędnego gracza we wszystkich profilach oraz w starcie #55.
- **Jeden wyjątek: zbieg 4 odkryć naraz** — szczypiorek 16 i ogórek 20 zbiorów w tej samej minucie, w której stopień 3 odkrywa miętę i koper: **4 gatunki naraz** (cel ≤ 3). W poprzednim modelu miał go rozrzutny 135 min (65. min gry), w nowym (plac targowy) — gracz 30 min ze startem #55 (D2 09:00, zbiór po nocy). Bez par i bez miejsc. To zbieg progów T24 (mięta i koper mają ten sam stopień 3; rozsądny gracz ma tu dokładnie 3 naraz), który dotąd ukrywał drogi koszyk rozrzutnego gracza. Test `TempoGuardHoldsWithTheTunedStall` dopuszcza tylko ten jeden zestaw (szczypiorek, ogórek, mięta, koper — u dowolnego gracza) i nic więcej. Propozycja: rozłożyć odkrycia (np. najwyżej 2 gatunki na chwilę albo koper na stopień 4) — pytanie do Kacpra.
- **Krawędź rytmu rozsądnego gracza (główny seed):** 8 chwil z nowością do 180 min przy H60 (przed: 10), czyli dokładnie dolna granica strażnika (8–14); przy 50 i 70 monetach 7 — te same nowości, ale dwie wypadają w minucie awansu.
- **Inne seedy (konto B):** na 5 z 6 seedów rozsądny gracz po strojeniu ma **7 chwil** (przed: 8–11; nowy model z placem targowym daje te same chwile). Stopień 5 zostaje w dniu 3 (plan: „w okolicy dnia 3”), plac D1, szklarnia D3 i dworek D5 na każdym seedzie, sprzedaż 27–43% dawnej. Przyczyna: przy ograniczonym popycie gracz sadzi tańsze rośliny, więc stopień 4 przychodzi ok. 135. min zamiast 90., a stopień 5 z dalią tuż po 180. min; nowości zlewają się z minutą awansu. Przegląd 8 ustawień straganu na tych samych 6 seedach (`bash Tools/Tempo/run-stall-sweep.sh`, gracze rozsądny, 30 min, aktywny; plan 1.0; nowy model z placem targowym, kod `1cb0ab8`):

| Ustawienie (partia sztuk / odstęp klienta / budżet partii) | Chwile rozsądnego do 180 min (6 seedów) | Seedy z naruszeniem | Sprzedaż rozsądnego w tyg. (średnio) | Sprzedaż po / przed (18 przebiegów) | Zakupy rozsądnego |
|---|---|---:|---:|---|---|
| **10 szt. / 20 min / 60 monet (wybrane)** | 8, 7, 7, 7, 7, 7 | 5 | 2724 | 0,27–0,43 | plac D1, szklarnia D3, dworek D5 na każdym seedzie |
| 12 szt. / 20 min / 60 | 7, 7, 7, 7, 7, 7 | 6 | 2848 | 0,31–0,43 | jw. |
| 15 szt. / 20 min / 60 | 7, 9, 7, 7, 7, 7 | 5 | 3064 | 0,37–0,43 | jw. |
| 20 szt. / 20 min / 60 | 7, 9, 8, 9, 8, 8 | 1 (główny seed) | 3479 | 0,38–0,49 | jw. |
| 10 szt. / 15 min / 60 | 7, 8, 7, 8, 7, 7 | 4 | 3151 | 0,34–0,46 | jw. |
| 15 szt. / 15 min / 60 | 8, 8, 7, 7, 7, 9 | 3 | 3761 | 0,37–0,54 | jw. |
| 15 szt. / 20 min / 50 | 7, 8, 8, 7, 7, 8 | 3 | 2678 | 0,31–0,38 | jw. |
| 15 szt. / 20 min / 70 | 7, 7, 7, 7, 7, 7 | 6 | 3454 | 0,40–0,60 | jw. |

  Kolejność seedów: 31051987, 7, 101, 2026, 4242, 99991. Żadne ustawienie nie trzyma 8 chwil na wszystkich seedach, a jedyne bliskie (20 sztuk) łamie główny seed i sprzedaje więcej. Liczba chwil skacze o ±1 przy każdej zmianie — to granica strażnika przy straganie z ograniczonym popytem, nie błąd jednego ustawienia. Zostaje wybór z §2; test `OtherSeedsKeepTheWeekOneShape` dopuszcza na innych seedach tylko to jedno naruszenie (7 chwil u rozsądnego) i pilnuje stopnia 5 w dniu 3. Do decyzji: odbiór strażnika na wielu seedach i czy dolna granica 8 ma obowiązywać przy kupcach (albo rozłożyć progi odkryć T24).
- **Jeden cel Haliny + 10 min przerwy:** w każdym przebiegu „po” oferta miejsca przychodzi co najmniej 10 min po poprzedniej nowości i kolejna oferta dopiero po zakupie poprzedniej (test `HalinaShowsOneGoalAtATimeWithTheTenMinutePause`). Wyjątek: plac targowy — otwiera go samouczek (tabliczka od startu), nie Halina; test `EveryPlayerOpensTheStallRightAfterTheTutorial` pilnuje, że każdy gracz kupuje go w D1 najpóźniej 10 min gry po samouczku.
- **Miejsca w tygodniu 1:** najwyżej 3 we wszystkich przebiegach, każde co najmniej 48 h po poprzednim (test `WeekOneHasAtMostThreeNewPlacesTwoDaysApart`).
- **Maraton 6–8 h dziennie (konto B):** taki gracz ma stopień 5 już w dniu 1. Przy samej przerwie 48 h kupował w planie W2 **4 miejsca w tygodniu 1** (szklarnia D1, dworek D3, targ D5, działka pod stodołę D7 — przebieg kontrolny na kodzie `53118f9`). Dlatego doszła druga reguła: najwyżej 3 miejsca w dowolnych 7 dniach (`GardenMapUnlocks.PlacesPerWeek`). Po zmianie (nowy model z placem targowym), 14 dni planu W2:

| Gracz | Stopień 5 | Zakupy (dzień) | Miejsca w tyg. 1 | Najwięcej w 7 dniach | Monety D7 / D14 |
|---|---:|---|---:|---:|---|
| maraton 6 h dziennie | D1 | plac targowy D1, szklarnia D1, dworek D3, targ X7-11 D5, X7-12 D8, X7-09 D10, X7-10 D12 | 3 (bez placu) | 3 | 4775 / 6175 |
| maraton 8 h dziennie | D1 | jw. | 3 (bez placu) | 3 | 5892 / 8464 |

  Test `MarathonPlayersGetAtMostThreePlacesInAnySevenDays` (i jednostkowy `FourthPlaceWaitsUntilTheOldestOfThreeIsAWeekOld`). Szklarnia w D1 to skutek stopnia 5 w dniu 1 (progi T24). W modelu `1cb0ab8` plac liczył się do tempa i przesuwał szklarnię na D3; od rundy 2 (`7c6e164`) plac jest poza tempem, więc maraton wraca do układu z kodu `6bfb5df` (szklarnia D1, dworek D3, targ D5) i dopiero 4. miejsce czeka do D8. Przebiegi graczy z §3–§5 dawały z regułą 3/7 dni ten sam wynik co bez niej.
- **Softlock:** 0 minut w każdym przebiegu; bilans monet zgadza się co godzinę; offline nic się nie sprzedaje ani nie kupuje.

## 7. T14 — sprzedaż w panelu a rozdział 2

Potwierdzenie partii w panelu (`NativeGarden.ConfirmStallOffer`) zapisuje `sell` z kwotą — jak „Sprzedaj” i automatyczna obsługa kolejki (`NativeGarden.ServeStallQueue`). Test Unity `CoreStallStoryTests.PanelSaleCountsForTheSecondChapterLikeTheSellButton`: prawdziwy `NativeGarden` i `GardenStory` z księgą fabuły, rozdział 2: partia 10 tulipanów → zadanie „sell” = 50; ponowne potwierdzenie nic nie dolicza; „Sprzedaj” → 60; bez kupców nic się nie sprzedaje i nic nie zapisuje. Symulator odwzorowuje to samo (`StallSaleCountsForTheSecondChapterInTheSimulator`).

## 8. Testy

| Uruchomienie | Wynik | Dowód |
|---|---|---|
| .NET 8 offline (`Tools/Tempo/run-offline.sh`), czyste reguły | 79/79 PASS (69 dawnych + 10 nowych) | `Docs/Evidence/STRAGAN/offline-full.log` |
| Unity EditMode em-1 (batchmode, flock; kod `e4915e0`) | **190/190 Passed** (179 dawnych + 11 nowych), 408 s | `Docs/Evidence/STRAGAN/editmode-em1.xml` |
| Unity EditMode em-2 (kod `6cf7ec1`) | **190/190 Passed** | `Docs/Evidence/STRAGAN/editmode-em2.xml` |
| .NET 8 offline, kod `6bfb5df` (konto B: + 6 seedów, maraton, reguła 3 miejsc w 7 dniach) | 82/82 PASS | log z tego przebiegu zastąpiony nowszym |
| Unity EditMode em-3 (kod `6bfb5df`: + 6 seedów, maraton, 3 miejsca w 7 dniach) | **193/193 Passed** | `Docs/Evidence/STRAGAN/editmode-em3.xml` |
| .NET 8 offline, nowy model (`1cb0ab8`: kolejka klientów, plac targowy) | 85/85 PASS | `Docs/Evidence/STRAGAN/offline-full.log` |
| Unity EditMode em-4 (kod `1cb0ab8`) | **195/196 — 1 FAIL**: `CoreSimulatorParityTests.SimulatorDoesWhatNativeGardenDoes` (test zgodności nie kupował placu targowego, więc „Sprzedaj” w grze zwracało „Stragan zamknięty”); poprawka testu `173423a` | `Docs/Evidence/STRAGAN/editmode-em4-fail.xml` |
| Unity EditMode em-5 (kod `173423a`) | **196/196 Passed** (179 dawnych + 17 nowych) | `Docs/Evidence/STRAGAN/editmode-em5.xml` |
| .NET 8 offline, runda 2 (kod `7c6e164`: plac w samouczku i poza tempem, progi ≤ 50% / +25%) | 86/86 PASS | przebieg z 17.10 rano na `c481a3b` (ten sam kod gry) |
| Unity EditMode em-6 (kod `7c6e164`) | **196/197 — 1 FAIL**: `T13TutorialTests.ExistingProfileStaysUntouchedAndBasiaDoesNotCompleteTheSale` — „Expected (sell, True, 9) But was (sell, True, 9)”: krotka z refleksji `(string, object, object)` porównana z `(string, bool, int)`; NUnit 3.5 w Unity porównuje krotki przez `Equals`, więc różne typy = FAIL mimo równych wartości. Kod gry dobry; poprawka testu (rzutowanie) w `c481a3b` | `Docs/Evidence/STRAGAN/editmode-em6-fail.xml` |
| **Unity EditMode em-7 (kod `c481a3b`)** | **197/197 Passed** | `Docs/Evidence/STRAGAN/editmode-em7.xml` |

Raporty symulacji z Unity (em-1, em-5, em-7) i z .NET są identyczne bajt w bajt (`symulacja-stragan.csv`, `symulacja-stragan-tabele.md`, `symulacja-odblokowania.csv`, `symulacja-tempo.csv`). Tabele `Docs/Tests/symulacja-stragan.csv` i `SYMULACJA_STRAGAN_TABELE.md` przeliczone 17.10 z em-7 (wcześniej były z `7c93872`, sprzed rundy 2).

## 9. Ograniczenia

- Główny seed i 6 seedów kontrolnych, 7 dni (maraton 14), stała pogoda, proste strategie gracza (w tym nowa reguła „nie kupuje nasion do plonów, których nikt nie kupi” — od niej zależy tempo Mądrości przy kupcach, §6).
- Szklarnia, dworek i działki niczego nie produkują (poza miejscami straganu z dworku). Dekoracji („Urządź”) nie ma w symulacji ani w Unity.
- Klient nie ma życzenia (gatunku), imienia ani premii — to dalsze karty (T14+, `stall.js`). Automatyczna obsługa kolejki w grze (`Update` co 2 s) nie ma jeszcze testu PlayMode — test EditMode woła `ServeStallQueue` przez `SellInventory`/logikę.
- Nie badano ceny malejącej przy zalewie (`market.js`).
