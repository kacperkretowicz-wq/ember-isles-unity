# API odblokowań mapy dla planu W2 (16.10.2026)

Jak podłączyć zablokowane działki, przyszłe budynki i pary rabat z planu W2 do logiki gry. Ten dokument **nie stawia niczego na scenie** — opisuje dane i wywołania. Model i uzasadnienie liczb: [`MODEL_ODBLOKOWAN.md`](MODEL_ODBLOKOWAN.md). Wyniki symulacji: [`../Tests/SYMULACJA_ODBLOKOWANIA.md`](../Tests/SYMULACJA_ODBLOKOWANIA.md).

## 1. Jedno źródło prawdy

| Co | Gdzie | Kto pilnuje zgodności |
|---|---|---|
| Katalog, stany, zakup, cel Haliny | `Assets/Scripts/GardenMapUnlocks.cs` | testy `CoreMapUnlockTests` |
| Kontrakt dla planów i narzędzi | [`odblokowania-w2.json`](odblokowania-w2.json) = wynik `GardenMapUnlocks.ExportJson()` | `CoreMapUnlockTests.W2ContractFileMatchesTheCatalog` (plik musi być kopią eksportu) |
| Geometria (pozycje, płoty, tabliczki) | plan W2 (`review/w2-plan/PLAN-r7.json`, Codex) | plan W2 |

**Propozycja dla W2 r8:** plan W2 trzyma geometrię i `id` obiektu, a stopień i cenę bierze z katalogu (pole `w2` poniżej). Dziś W2 r7 powtarza `poziom_propozycja_W7` i `cena.monety` — liczby są zgodne 1:1 (20 działek, razem 34 000 monet, test `CatalogMatchesThePlanAndT24`), ale dwa miejsca do zmiany to ryzyko rozjazdu.

## 2. Wpis katalogu (pola JSON)

| Pole | Znaczenie | Przykład |
|---|---|---|
| `id` | stały identyfikator w grze i w zapisie | `szklarnia-1`, `w2-X7-11`, `para-10` |
| `rodzaj` | `para` (2 rabaty), `budynek` (poziom budynku), `parcela` (teren za bramą), `miejsce` (biblia r.5), `dzialka` (działka W2) | `dzialka` |
| `system` | czego dotyczy; profil wersji gry sprzedaje tylko gotowe systemy | `targ`, `szklarnia`, `rabaty` |
| `stopien` | stopień Mądrości zakupu; `0` = nieustalony (od razu „Wkrótce”) | `7` |
| `monety` | cena w monetach | `800` |
| `materialy` | deski / kamienie / sznurki (z tablicy dostaw — w Unity jeszcze jej nie ma) | `{"deski": 3, …}` |
| `wymaga` | wpisy kupione wcześniej (łańcuch) | `["szklarnia-1"]` |
| `widac_od_stopnia` | od kiedy stoi tabliczka (gdy łańcuch spełniony) | `1` = od startu |
| `rozdzial` | rozdział opowieści Haliny (0 = bez warunku) | `3` |
| `rabaty_po_zakupie` | tylko pary: liczba rabat po zakupie | `10` |
| `wydanie` | `1.0`, `po_premierze`, `do_decyzji` | `do_decyzji` |
| `status_liczb` | skąd liczby (plan / T24 / W2 r7 / założenie) | `W2 r7 — propozycja do zatwierdzenia` |
| `w2` | `id` obiektu w `layout_ogrodu.obiekty` planu W2 r7; dla pary dwie rabaty połączone `+` | `X7-11`, `GH`, `A1+A2` |
| `tabliczka` | tekst tabliczki w stanach `Locked` / `Soon` / `Buyable` | `"Od stopnia 7"`, `"Wkrótce"`, `"800 monet"` |

Nagłówek pliku: `"format": "ogrodek-odblokowania"`, `"wersja": 1`, lista `stany`, `rodzaje` i opis reguły `cel_haliny`. Nowe pola dopisujemy na końcu wpisu; zmiana znaczenia pola = podbicie `wersja`.

## 3. Mapowanie na obiekty planu W2 r7

| W2 r7 (`layout_ogrodu.obiekty`) | Wpisy katalogu | Uwaga |
|---|---|---|
| `X7-01` … `X7-20` (tabliczka `X7-nn-lock`) | `w2-X7-01` … `w2-X7-20` (`dzialka`) | stopnie 7–16 i ceny 800–2750 = propozycja r7; `system` „stodoła” w r7 = `stodola` w katalogu (identyfikator bez polskich znaków) |
| `GH` Szklarnia | `szklarnia-1` → `-2` → `-3` | r7: „wg zatwierdzonej karty” — karta = stopień 5, 420 monet (plan, `greenhouse.js`) |
| `G01` Dom | `dom-2` → `-3` → `-4` (remonty; dom L1 jest od startu) | tabliczka remontu od stopnia 3 |
| `G-NE`, `G-SE`, `G-NW` bramy | `parcela-2/3/4`; za nimi `pasieka`, `herbaciarnia`, `przystan`, `mlyn`, `wzgorze`, `oranzeria`, `lowisko` | materiały bez źródła w Unity |
| `G-SW` brama | `polana` | |
| `K`, `KR`, `OW` zagrody | `w2-K`, `w2-KR`, `w2-OW` (`budynek`, system `zwierzeta`) | stopień nieustalony → „Wkrótce” od startu |
| `A1`+`A2`, `R9`+`R10`, `R11`+`L1`, `L2`+`M1`, `U7-1`+`U7-2`, `U7-3`+`U7-4`, `U7-5`+`U7-6`, `V7-1`+`V7-2` | `para-08` … `para-22` | propozycja przypisania; w v3 pierwsza para to obrys `G09` (sloty B01/B02) |
| — | `para-24` (rabaty 23–24) | **w r7 brakuje miejsca** na tę parę |
| `S` Stragan, „poziom 7” | — (nie jest zablokowany) | sprzedaż Basi jest w samouczku; zapowiedzią targu może być `X7-11` (stopień 7) |

Rabaty 1–6 (`R1`–`R6`) są od startu i nie są w katalogu. Rabaty R9–R11 i L1/L2/M1 to grupy po trzy, a gra sprzedaje **pary** — para 11–12 łączy R11 (rząd przy domu) z L1 (grupa zachodnia). Propozycja do r8: układ rabat 7–24 w parach albo zgoda, że jedna para jest rozdzielona.

## 4. Stany i co rysuje scena

| Stan | Co widać | Dotyk |
|---|---|---|
| `Hidden` | nic: trawa, poprzedni poziom budynku, sama brama | — |
| `Locked` | tabliczka (`lock-sign` W4) z tekstem „Od stopnia X” (pary: „2 grządki · od stopnia X”, fabuła: „Od rozdziału N”) | krótki opis warunku (`reason`) |
| `Soon` | ta sama tabliczka z napisem „Wkrótce” | opis, **bez przycisku zakupu** (biblia r.27) |
| `Buyable` | tabliczka z ceną („800 monet”, „900 monet + 3 deski, 2 kamienie, 1 sznurek”), spokojne wyróżnienie | zakup; gdy brakuje monet — „Brakuje N monet na: …” |
| `Unlocked` | obiekt docelowy bez tabliczki | normalna funkcja |

Zasady z planu (arch §9 „Stany sceny”): bez napisu „Na sprzedaż”, bez migania i licznika utraty okazji, brakujące materiały nazwane. Tekst stopnia/ceny jest poza maską alfa (decyzja W2 r7).

## 5. Wywołania w grze

| Wywołanie | Wynik | Do czego |
|---|---|---|
| `NativeGarden.MapUnlocks()` | `GardenMapStatus[]` w kolejności katalogu: `id`, `state`, `sign`, `reason`, `affordable`, `missingCoins` | narysuj wszystkie tabliczki |
| `NativeGarden.MapUnlock(id)` | `GardenMapStatus` jednego wpisu | dotyk tabliczki: pokaż `reason` |
| `NativeGarden.BuyMapUnlock(id)` | `true` = kupione i zapisane | przycisk zakupu; para idzie przez `GardenExpansion`, reszta przez `GardenMapUnlocks.TryBuy` (atomowo: monety + `save.map.bought`) |
| `NativeGarden.MapUnlocked` (zdarzenie, `id`) | po udanym zakupie | odsłonięcie: mgła ok. 600 ms, obiekt ok. 450 ms; **jedno odsłonięcie naraz** (kolejka) |
| `NativeGarden.MapGoal()` | `GardenMapStatus?` — jeden bieżący cel | Halina/HUD: „Następny cel: …” |
| `NativeGarden.MapBuild` | profil wersji gry (`GardenMapBuild`) | domyślnie `Today` |
| `GardenMapUnlocks.HouseLevel`, `StallSlots`, `GreenhouseLevel`, `GreenhouseBeds`, `LandLevel`, `IsUnlocked` | efekty zakupów | stragan 2/4/6/10 miejsc, szklarnia 0/4/6/8 grządek, poziom terenu |

**Cel Haliny (`MapGoal`)** — jeden naraz (arch §8: „jeden widoczny bieżący cel”, „inne czekają”): najpierw to, co można kupić (nowa para, potem najniższy stopień, potem kolejność katalogu), a gdy nic — najbliższa tabliczka „od stopnia”, którą ta wersja gry sprzeda. „Wkrótce” nie jest celem. Cel trzyma się, dopóki gracz go nie kupi — wyprzedza go tylko nowa para albo wpis z niższym stopniem. Halina pokazuje nowy cel najwcześniej `GardenMapUnlocks.GoalPauseMinutes` = 10 min gry po poprzedniej nowości. Pozostałe tabliczki zostają na mapie i da się je kupić dotykiem.

**Plac targowy (Kacper 16.10 22:39, `MODEL_STRAGANU.md` §0):** nowy wpis `stragan` („Plac targowy”, rodzaj `miejsce`, stopień 1, 10 monet, `revealLevel` 0) — tabliczka z ceną od startu w każdej wersji gry (`MapUnlock("stragan")` = `Buyable`, „10 monet”), pierwszy cel `MapGoal()`. Scena: duży plac ze stoiskiem z dala od domu, przy drodze; do odblokowania kłódka/tabliczka, po `MapUnlocked("stragan")` odsłonięcie i kolejka klientów. Pole `w2` jest puste — miejsca placu w planie W2 nie ma jeszcze w `PLAN-r7.json`.

**Tempo miejsc (16.10 wieczór, `MODEL_STRAGANU.md` §6):** `MapUnlocks()`, `MapUnlock(id)`, `MapGoal()` i `BuyMapUnlock(id)` liczą z zegarem gry. Po zakupie miejsca (poza parami rabat) kolejne miejsce ma przez `GardenMapUnlocks.PlaceGapHours` = 48 h stan `Locked` z napisem „Za N h” (np. „Za 47 h”) i powodem „…ogród urządza jeszcze poprzednie miejsce. Kolejne miejsce za ok. N h.”. Druga reguła: najwyżej `GardenMapUnlocks.PlacesPerWeek` = 3 miejsca w dowolnych 7 dniach — czwarte czeka (też „Za N h”) z powodem „…w ostatnich 7 dniach ogród dostał już 3 nowe miejsca. Kolejne miejsce za ok. N h.”. Scena rysuje to jak zwykłą tabliczkę `Locked`. Eksport `odblokowania-w2.json` (sam katalog) się nie zmienia.

**Profile wersji (`GardenMapBuild`)** — co dana wersja sprzedaje; reszta po progu pokazuje „Wkrótce”:

| Profil | Sprzedaje | Do czego |
|---|---|---|
| `Today` | pary rabat | gra dziś (domyślny) |
| `Plan10` | + szklarnia L1, dom L2, parcela 2 (gdy będą materiały) | plan 1.0 |
| `Plan10NoMaterials` | jak `Plan10`, parcela 2 za same monety | „co jeśli” do pytania o materiały |
| `PlanW2` | + 20 działek W2 r7 | „co jeśli” planu W2 |
| `Full` | wszystko, bez materiałów | testy ścieżki zakupu |

## 6. Przykład: nowa gra, profil `Today`

Stopień 1, 6 rabat, 120 monet. `MapUnlocks()` daje m.in.:

```json
[
  {"id": "para-08",     "state": "Buyable", "sign": "2 grządki · 40",  "affordable": true,  "missingCoins": 0},
  {"id": "szklarnia-1", "state": "Locked",  "sign": "Od stopnia 5",    "affordable": false, "missingCoins": 0},
  {"id": "dom-2",       "state": "Hidden",  "sign": "",                "affordable": false, "missingCoins": 0},
  {"id": "parcela-2",   "state": "Locked",  "sign": "Od stopnia 8",    "affordable": false, "missingCoins": 0},
  {"id": "w2-X7-11",    "state": "Locked",  "sign": "Od stopnia 7",    "affordable": false, "missingCoins": 0},
  {"id": "w2-K",        "state": "Soon",    "sign": "Wkrótce",         "affordable": false, "missingCoins": 0}
]
```

Na mapie od startu: 22 tabliczki „od stopnia” (szklarnia, parcela 2, 20 działek W2), 3 „Wkrótce” (zagrody) i pierwsza para z ceną. Po pierwszej parze dochodzi „2 grządki · od stopnia 4”, na stopniu 3 tabliczka remontu domu i łowiska. W profilu `Today` szklarnia i działki W2 na swoim stopniu zmieniają się w „Wkrótce” (system jeszcze nie działa). Pełna oś czasu z symulacji: `SYMULACJA_ODBLOKOWANIA.md` §2.

## 7. Zapis

`UnityGardenSave.map` (schema 6): `initialized`, `bought[]` = `{id, atMs, coins}`. Pary nie są tu zapisywane — wynikają z liczby rabat (`plants.Length`). Nieznane `id` (nowszy katalog) zostają w zapisie. Starsza gra nie wczyta zapisu 6 i go nie nadpisze. Migracja 5 → 6 dokłada pustą domenę; test `CoreSaveTests`.
