# Symulacja 7 dni — „Urządź” jako cel na monety po dworku (17.10.2026)

Nowy wynik z kodu gałęzi `claude/urzadz-t24` (stos na #58, po T24). Zlecenie: decyzja Kacpra 16.10 23:40 pkt 8 i luka z #58 („w planie 1.0 po dworku brakuje celu na monety — ok. 1600 bez celu w D7”). Model: [MODEL_URZADZ.md](../Plan/MODEL_URZADZ.md). Test: `CoreDecorSimulationTests` (7/7 PASS offline). Tabele wygenerowane przez test: [SYMULACJA_URZADZ_TABELE.md](SYMULACJA_URZADZ_TABELE.md), CSV: [symulacja-urzadz.csv](symulacja-urzadz.csv).

## 1. Jak liczone

- Ten sam seed, sesje i gracze co #58 (`CoreStallTuningTests` „po”): kolejka klientów przy straganie, tempo miejsc z zegarem (48 h, 3 w 7 dniach), tempo odkryć T24. Profile wersji: plan 1.0 (tu była luka) i gra dziś; dodatkowo 5 kolejnych seedów planu 1.0 (rozsądny, 30 min, aktywny) i start #55 (12 monet).
- **„Nie urządza”** = przebiegi #58/T24 bajt w bajt (gracz nie kupuje ozdób). **„Urządza”** = gracz kupuje najtańszą ozdobę, której jeszcze nie ma, gdy po zakupie zostaje mu cena bieżącego celu Haliny albo najbliższego sprzedawanego miejsca z tabliczką (do 2 stopni wcześniej) + 40 monet na nasiona. Oszczędny: dwa razy większa rezerwa. Rozrzutny: kupuje, gdy go stać. Ozdoby stają w wolnych polach (walidacja jak w grze, bez sceny).
- **„Bez celu”** = monety ponad ceny wszystkiego, co gra sprzedaje teraz albo w ciągu 2 stopni. **Przed** = tylko mapa (gra bez szuflady, jak #58). **Z szufladą** = mapa + ozdoby, których gracz jeszcze nie ma (każda pozycja raz).
- Prezenty Haliny (co 3. prośba) trafiają do schowka jak w grze — gracz nie kupuje drugi raz donicy, latarenki ani karmnika, które dostał.

## 2. Wynik — plan 1.0 (seed 31051987)

| Gracz | Monety D1/D3/D5/D7: nie urządza → urządza | Bez celu D7: przed → z szufladą | Ozdoby do D7 | Plac / szklarnia / dworek: nie urządza → urządza |
|---|---|---|---|---|
| rozsądny 90 min | 170/465/601/1529 → 145/275/201/169 | **1529 → 0** | 18 szt. / 1360 monet | D1/D3/D5 → D1/D3/D5 |
| 30 min dziennie | 85/332/432/381 → 60/335/360/61 | 381 → 0 | 10 / 450 | D1/D5/D7 → D1/D4/D7 |
| 1 h dziennie | 153/494/480/598 → 103/444/340/198 | 598 → 0 | 10 / 400 | D1/D4/D6 → D1/D4/D6 |
| aktywny 135 min | 520/1033/1697/2974 → 430/453/337/774 | 2854 → 0 | 20 / 2200 | D1/D3/D5 → D1/D3/D5 |
| oszczędny 135 min | 424/934/1504/3050 → 414/889/494/890 | 2930 → 0 | 19 / 2160 | D1/D3/D5 → D1/D3/D5 |
| rozrzutny 135 min | 108/615/1134/2955 → 0/14/28/1 | 2835 → 0 | 20 / 2200 | D1/D3/D5 → D1/D3/**D6** |

Gra dziś (bez szklarni i dworku w sprzedaży): „bez celu” w D7 spada z 1306–3229 do 0–129 monet; aktywny gracz kupuje cały katalog (3100 monet) — w grze dziś ozdoby są jedynym celem po placu targowym.

## 3. Odporność

- **6 seedów planu 1.0** (rozsądny, 30 min, aktywny): rozsądny kupuje plac, szklarnię i dworek tego samego dnia co bez ozdób na każdym seedzie; ozdoby 1050–1360 monet do D7, „bez celu” z szufladą 0. Gracz 30 min na 2 z 6 seedów (4242, 99991) ma szklarnię i dworek dzień później: wydaje na ozdoby 100–360 monet w tygodniu, pierwsze już w D1–D2, więc kupuje tańsze nasiona i wolniej zbiera Mądrość. To koszt wyboru gracza, nie blokada.
- **Start #55 (12 monet)**: plac D1, szklarnia i dworek bez zmian u rozsądnego, 30 min i aktywnego; „bez celu” z szufladą 0.
- **Strażnik tempa #48** (≥ 8 chwil z nowością w 3 h u każdego gracza, ≤ 2 gatunki naraz, poziom 5 nie w D1, 1–2 pary w tygodniu): 0 naruszeń we wszystkich przebiegach z ozdobami i bez nich.
- **Bilans**: monety = start + sprzedaż + Halina + fabuła + awanse + królik − nasiona − pary − miejsca − ozdoby w każdej godzinie; brak softlocka.

## 4. Kiedy rozsądny gracz kupuje ozdoby

„Urządź” otwiera się w 27. min gry (stopień 2). Do dworku (370. min gry, D5) rozsądny wydaje na ozdoby 320 z 1360 monet — drobne płotki, kamień, donice. Po dworku kupuje krzesło, łączki, krzewy, ławkę, latarenkę i żywopłot. W D7 w szufladzie zostają: stolik (240), oczko wodne (600) i pergola (900) — 1740 monet celu na tydzień 2. Pełna oś czasu: tabele §4 i §5.

## 5. Wnioski

1. **Luka zamknięta:** w planie 1.0 żaden gracz nie ma w D7 monet „bez celu” (było 381–2930); rozsądny ma 169 monet i 1740 monet celów w szufladzie.
2. **Ozdoby nie zabierają celów Haliny:** rozsądny, oszczędny i aktywny kupują plac, szklarnię i dworek tego samego dnia; rozrzutny dworek dzień później; gracz 30 min czasem dzień później (2 z 6 seedów).
3. **Ujście po dworku, nie przed nim:** przed stopniem 6 w szufladzie jest 500 monet ozdób, po nim 2900; co najmniej połowa wydatków rozsądnego gracza przypada po dworku (seed główny: 77%).
4. **Tydzień 2 ma cel:** duże ozdoby (oczko 600, pergola 900) czekają na stopnie 8–9 — rozsądny dochodzi do nich w drugim tygodniu.
5. **Tempo bez zmian:** strażnik #48 zielony; „Urządź” nie dokłada nowości poza otwarciem szuflady na stopniu 2.
