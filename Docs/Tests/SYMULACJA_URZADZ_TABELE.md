# Symulacja 7 dni — „Urządź” jako cel na monety (tabele generowane przez CoreDecorSimulationTests)

Stragan i tempo jak #58 + T24 (kolejka klientów, tempo miejsc z zegarem, kolejka odkryć). „Nie urządza” = te same przebiegi co #58/T24 (bajt w bajt). „Urządza” = gracz kupuje najtańszą brakującą ozdobę, gdy po zakupie zostaje mu cena bieżącego celu Haliny + 40 monet (oszczędny: 2×; rozrzutny: gdy go stać).

„Bez celu” = monety ponad ceny wszystkiego, co gra sprzedaje teraz albo w ciągu 2 stopni: przed = tylko mapa (gra bez szuflady, #58); z szufladą = mapa + brakujące ozdoby „Urządź”.

## 1. Plan 1.0 i gra dziś (seed 31051987)

| Przebieg | Gracz | Monety D1/D3/D5/D7: nie urządza → urządza | Bez celu D7: przed (bez szuflady) → z szufladą (nie urządza / urządza) | Ozdoby do D7 | Miejsca z mapy: nie urządza → urządza | Stopień D7 | Naruszenia tempa |
|---|---|---|---|---|---|---|---|
| seed 31051987, plan 1.0 | rozsądny 90 min | 170 / 465 / 601 / 1529 → 145 / 275 / 201 / 169 | 1529 → 0 / 0 | 18 szt. / 1360 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 7 / 7 | 0 / 0 |
| seed 31051987, plan 1.0 | 30 min dziennie | 85 / 332 / 432 / 381 → 60 / 335 / 360 / 61 | 381 → 0 / 0 | 10 szt. / 450 monet | stragan D1, szklarnia-1 D5, dom-2 D7 → stragan D1, szklarnia-1 D4, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 31051987, plan 1.0 | 1 h dziennie | 153 / 494 / 480 / 598 → 103 / 444 / 340 / 198 | 598 → 0 / 0 | 10 szt. / 400 monet | stragan D1, szklarnia-1 D4, dom-2 D6 → stragan D1, szklarnia-1 D4, dom-2 D6 | 6 / 6 | 0 / 0 |
| seed 31051987, plan 1.0 | aktywny 135 min | 520 / 1033 / 1697 / 2974 → 430 / 453 / 337 / 774 | 2854 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |
| seed 31051987, plan 1.0 | oszczędny 135 min | 424 / 934 / 1504 / 3050 → 414 / 889 / 494 / 890 | 2930 → 0 / 0 | 19 szt. / 2160 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 8 / 8 | 0 / 0 |
| seed 31051987, plan 1.0 | rozrzutny 135 min | 108 / 615 / 1134 / 2955 → 0 / 14 / 28 / 1 | 2835 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D6 | 9 / 9 | 0 / 0 |
| seed 31051987, gra dziś | rozsądny 90 min | 170 / 885 / 1538 / 2145 → 30 / 385 / 218 / 425 | 2025 → 0 / 0 | 20 szt. / 1720 monet | stragan D1 → stragan D1 | 8 / 8 | 0 / 0 |
| seed 31051987, gra dziś | 30 min dziennie | 85 / 332 / 852 / 1318 → 60 / 169 / 217 / 375 | 1318 → 0 / 0 | 15 szt. / 930 monet | stragan D1 → stragan D1 | 6 / 6 | 0 / 0 |
| seed 31051987, gra dziś | 1 h dziennie | 153 / 494 / 900 / 1306 → 103 / 174 / 400 / 256 | 1306 → 0 / 0 | 16 szt. / 1050 monet | stragan D1 → stragan D1 | 6 / 6 | 0 / 0 |
| seed 31051987, gra dziś | aktywny 135 min | 520 / 1453 / 2427 / 3349 → 330 / 523 / 227 / 249 | 3229 → 169 / 129 | 21 szt. / 3100 monet | stragan D1 → stragan D1 | 9 / 9 | 0 / 0 |
| seed 31051987, gra dziś | oszczędny 135 min | 424 / 1354 / 2210 / 3059 → 234 / 454 / 730 / 1339 | 2939 → 0 / 0 | 20 szt. / 1720 monet | stragan D1 → stragan D1 | 9 / 9 | 0 / 0 |
| seed 31051987, gra dziś | rozrzutny 135 min | 108 / 1035 / 1957 / 2865 → 0 / 174 / 448 / 762 | 2745 → 0 / 0 | 20 szt. / 2200 monet | stragan D1 → stragan D1 | 9 / 9 | 0 / 0 |

## 2. Plan 1.0 na 5 kolejnych seedach (#58)

| Przebieg | Gracz | Monety D1/D3/D5/D7: nie urządza → urządza | Bez celu D7: przed (bez szuflady) → z szufladą (nie urządza / urządza) | Ozdoby do D7 | Miejsca z mapy: nie urządza → urządza | Stopień D7 | Naruszenia tempa |
|---|---|---|---|---|---|---|---|
| seed 7, plan 1.0 | rozsądny 90 min | 290 / 352 / 485 / 1426 → 263 / 88 / 12 / 225 | 1426 → 0 / 0 | 17 szt. / 1200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 7 / 7 | 0 / 0 |
| seed 7, plan 1.0 | 30 min dziennie | 164 / 274 / 417 / 603 → 139 / 285 / 347 / 41 | 603 → 0 / 0 | 10 szt. / 450 monet | stragan D1, szklarnia-1 D4, dom-2 D7 → stragan D1, szklarnia-1 D4, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 7, plan 1.0 | aktywny 135 min | 520 / 1054 / 1584 / 3087 → 430 / 474 / 224 / 887 | 2967 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |
| seed 101, plan 1.0 | rozsądny 90 min | 311 / 431 / 543 / 1329 → 221 / 111 / 53 / 279 | 1329 → 0 / 0 | 16 szt. / 1050 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 7 / 7 | 0 / 0 |
| seed 101, plan 1.0 | 30 min dziennie | 68 / 415 / 415 / 386 → 68 / 415 / 275 / 66 | 386 → 0 / 0 | 9 szt. / 320 monet | stragan D1, szklarnia-1 D5, dom-2 D7 → stragan D1, szklarnia-1 D5, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 101, plan 1.0 | aktywny 135 min | 479 / 906 / 1600 / 2947 → 429 / 496 / 240 / 747 | 2827 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |
| seed 2026, plan 1.0 | rozsądny 90 min | 191 / 382 / 491 / 1644 → 141 / 192 / 171 / 284 | 1524 → 0 / 0 | 18 szt. / 1360 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 8 / 8 | 0 / 0 |
| seed 2026, plan 1.0 | 30 min dziennie | 84 / 278 / 324 / 343 → 84 / 278 / 224 / 63 | 343 → 0 / 0 | 8 szt. / 280 monet | stragan D1, szklarnia-1 D5, dom-2 D7 → stragan D1, szklarnia-1 D5, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 2026, plan 1.0 | aktywny 135 min | 542 / 1018 / 1669 / 3121 → 442 / 518 / 309 / 921 | 3001 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |
| seed 4242, plan 1.0 | rozsądny 90 min | 223 / 494 / 736 / 1638 → 173 / 174 / 160 / 223 | 1518 → 0 / 0 | 18 szt. / 1360 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 8 / 8 | 0 / 0 |
| seed 4242, plan 1.0 | 30 min dziennie | 93 / 144 / 314 / 400 → 68 / 119 / 289 / 184 | 400 → 0 / 0 | 5 szt. / 100 monet | stragan D1, szklarnia-1 D4, dom-2 D6 → stragan D1, szklarnia-1 D5, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 4242, plan 1.0 | aktywny 135 min | 485 / 928 / 1625 / 2837 → 395 / 428 / 265 / 637 | 2717 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |
| seed 99991, plan 1.0 | rozsądny 90 min | 189 / 384 / 466 / 1538 → 42 / 291 / 209 / 263 | 1418 → 0 / 0 | 17 szt. / 1320 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 8 / 8 | 0 / 0 |
| seed 99991, plan 1.0 | 30 min dziennie | 191 / 235 / 362 / 515 → 141 / 275 / 277 / 25 | 515 → 0 / 0 | 9 szt. / 360 monet | stragan D1, szklarnia-1 D4, dom-2 D6 → stragan D1, szklarnia-1 D5, dom-2 D7 | 6 / 6 | 0 / 0 |
| seed 99991, plan 1.0 | aktywny 135 min | 493 / 993 / 1627 / 3009 → 403 / 493 / 267 / 809 | 2889 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |

## 3. Start uszczuplony #55 (12 monet), plan 1.0

| Przebieg | Gracz | Monety D1/D3/D5/D7: nie urządza → urządza | Bez celu D7: przed (bez szuflady) → z szufladą (nie urządza / urządza) | Ozdoby do D7 | Miejsca z mapy: nie urządza → urządza | Stopień D7 | Naruszenia tempa |
|---|---|---|---|---|---|---|---|
| start #55 (12 monet), plan 1.0 | rozsądny 90 min | 126 / 286 / 383 / 1388 → 126 / 136 / 23 / 309 | 1268 → 0 / 0 | 16 szt. / 1160 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 8 / 8 | 0 / 0 |
| start #55 (12 monet), plan 1.0 | 30 min dziennie | 0 / 224 / 300 / 520 → 0 / 224 / 300 / 160 | 520 → 0 / 0 | 9 szt. / 360 monet | stragan D1, szklarnia-1 D4, dom-2 D7 → stragan D1, szklarnia-1 D4, dom-2 D7 | 6 / 6 | 0 / 0 |
| start #55 (12 monet), plan 1.0 | aktywny 135 min | 246 / 793 / 1512 / 2778 → 246 / 473 / 312 / 578 | 2658 → 0 / 0 | 20 szt. / 2200 monet | stragan D1, szklarnia-1 D3, dom-2 D5 → stragan D1, szklarnia-1 D3, dom-2 D5 | 9 / 9 | 0 / 0 |

## 4. Zakupy ozdób rozsądnego gracza (plan 1.0, seed 31051987)

| Kiedy | Min gry | Stopień | Ozdoba | Cena | Monety po zakupie |
|---|---|---|---|---|---|
| D1 13:01 | 31 | 2 | path | 10 | 152 |
| D1 13:01 | 31 | 2 | fence | 15 | 137 |
| D2 20:00 | 140 | 4 | fence_wood | 20 | 466 |
| D2 20:20 | 160 | 4 | stone | 25 | 485 |
| D3 08:00 | 180 | 5 | clover | 30 | 594 |
| D3 08:00 | 180 | 5 | planter | 40 | 554 |
| D3 08:00 | 180 | 5 | planter_sage | 50 | 504 |
| D4 20:00 | 320 | 6 | chair | 60 | 473 |
| D5 08:00 | 360 | 6 | flower_pot | 70 | 511 |
| D5 13:00 | 390 | 6 | flower_pot_sage | 80 | 211 |
| D6 08:00 | 450 | 7 | meadow_cool | 90 | 362 |
| D6 08:00 | 450 | 7 | small_table | 90 | 272 |
| D6 08:00 | 450 | 7 | meadow_warm | 90 | 182 |
| D6 13:00 | 480 | 7 | round_bush | 110 | 302 |
| D6 13:00 | 480 | 7 | flowering_bush | 130 | 172 |
| D7 08:00 | 540 | 7 | lantern_sage | 140 | 336 |
| D7 08:00 | 540 | 7 | bench | 150 | 186 |
| D7 13:00 | 570 | 7 | hedge | 160 | 226 |

„Urządź” otwarte w 27. min gry; dworek kupiony w 370. min gry.

## 5. Katalog: cena, stopień i kto kupił w tygodniu 1 (plan 1.0, seed 31051987)

| Ozdoba | Stopień | Cena | rozsądny | 30 min | aktywny | oszczędny | rozrzutny |
|---|---|---|---|---|---|---|---|
| Ścieżka (`path`) | 2 | 10 | D1 | D1 | D1 | D1 | D1 |
| Zielony płotek (`fence`) | 2 | 15 | D1 | D1 | D1 | D3 | D1 |
| Kamień (`stone`) | 2 | 25 | D2 | D4 | D1 | D4 | D1 |
| Donica z pelargonią (`planter`) | 2 | 40 | D3 | — | D1 | — | D1 |
| Drewniany płotek (`fence_wood`) | 3 | 20 | D2 | D4 | D2 | D3 | D1 |
| Kępka koniczyny (`clover`) | 3 | 30 | D3 | D4 | D2 | D4 | D1 |
| Zielona donica z białą pelargonią (`planter_sage`) | 3 | 50 | D3 | D6 | D2 | D4 | D1 |
| Krzesło ogrodowe (`chair`) | 4 | 60 | D4 | D6 | D2 | D4 | D2 |
| Donica z zawilcami (`flower_pot`) | 4 | 70 | D5 | D6 | D2 | D4 | D2 |
| Łączka chabrowa (`meadow_cool`) | 5 | 90 | D6 | D7 | D2 | D5 | D2 |
| Mały stolik (`small_table`) | 5 | 90 | D6 | — | D2 | D5 | D2 |
| Zielona donica z białymi zawilcami (`flower_pot_sage`) | 6 | 80 | D5 | D7 | D3 | D4 | D3 |
| Łączka słoneczna (`meadow_warm`) | 6 | 90 | D6 | — | D4 | D5 | D3 |
| Krzew kulisty (`round_bush`) | 6 | 110 | D6 | — | D4 | D5 | D4 |
| Latarenka (`lantern`) | 6 | 120 | — | — | — | — | — |
| Zielona ławka (`bench`) | 6 | 150 | D7 | — | D5 | D6 | D4 |
| Kwitnący krzew (`flowering_bush`) | 7 | 130 | D6 | — | D4 | D5 | D4 |
| Zielona latarenka (`lantern_sage`) | 7 | 140 | D7 | — | D4 | D5 | D5 |
| Żywopłot (`hedge`) | 7 | 160 | D7 | — | D5 | D6 | D5 |
| Karmnik (`feeder`) | 7 | 180 | — | — | — | — | — |
| Stolik (`table`) | 8 | 240 | — | — | D6 | D6 | D5 |
| Oczko wodne (`pond`) | 8 | 600 | — | — | D6 | D7 | D7 |
| Pergola z różami (`pergola`) | 9 | 900 | — | — | — | — | — |
