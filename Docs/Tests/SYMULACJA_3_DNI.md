# Symulacja 3 pierwszych dni (16.10.2026)

Decyzja Kacpra 15.10 19:48 p.4: najpierw dopracowujemy 3 pierwsze dni. Ten dokument pokazuje, jak te dni przebiegają **w obecnym kodzie** i gdzie odbiegają od planu. Nie zmieniam balansu — rozbieżności są pytaniami na końcu.

- Test: `Assets/Tests/EditMode/Core/CoreThreeDaySimulationTests.cs`, symulator: `CoreGardenSimulator.cs`.
- Wynik: Unity EditMode, run 2 (po poprawce zapisu): **136/136 PASS**, w tym 5 testów symulacji. XML: `Docs/Evidence/RDZEN/editmode-run2.xml`.
- Te same liczby daje przebieg poza Unity (.NET 8): CSV i tabele są identyczne bajt w bajt. Symulacja jest deterministyczna (stały seed 31051987, stała chwila startu, czas warszawski).
- Pełne dane: `symulacja-3-dni.csv` (438 wierszy) i `SYMULACJA_3_DNI_TABELE.md` (wszystkie warianty godzina po godzinie).

## Jak liczono

**Start** według decyzji (15.10 11:12 i 23:14): 6 pustych rabat, prezentowa stokrotka na rabacie samouczka, 120 monet, Mądrość 0. Uwaga: gra dziś startuje inaczej — z 6 obsadzonymi rabatami ze sceny (pytanie P1 w `KONTRAKT_LOGIKI.md`).

**Każda czynność** gracza to ta sama ścieżka co w `NativeGarden`, wykonana na prawdziwych regułach gry (przez refleksję, bez sceny):

| Czynność | Odwzorowane miejsce w grze | Reguły wywołane naprawdę |
|---|---|---|
| Upływ czasu, wilgotność, wzrost | `NativeGarden.SettleCultivation` (178–186) | `GardenCultivationClock.Ensure/Observe/Advance` |
| Sadzenie (nasiono z koszyka albo zakup) | `HarvestSelected` + `ChangeSelectedSpecies` (310–323, 450–457) | `GardenHarvestState.Begin`, `GardenTutorial.*` |
| Podlewanie, odsączanie | `WaterSelected`, `DrainSelected`, `ReceiveCareCallback` (198–199, 241–287) | `GardenActionCommit.Accept/FinishPresentation` |
| Zbiór | `ReceiveCareCallback` „harvest” (255–264) | `GardenActionCommit`, `GardenProgressionRules.RecordHarvest/HarvestPoints` |
| Awans, odkrycia | `CheckProgression`, `AddCarePoints` (64–71) | `GardenProgressionRules.Advance` |
| Sprzedaż Basi (samouczek) | `PrepareStallOffer/ConfirmStallOffer` (517–527) | `GardenStall.PrepareTutorialOffer/ConfirmPending` |
| Zwykła sprzedaż | kwota jak `SellInventory` (351–357), wykonana partiami | `GardenStall.OpenLot/ConfirmPending` (T14); symulator sprawdza, że stragan płaci tyle co koszyk |
| Prośby Haliny | `GardenNeighborOrders.New/Fulfill/Swap` | RNG gry (`EmberGardenRng`), `GardenCropInventory.ConsumeCheapest` |
| Fabuła | `GardenStory.Record/TaskProgress/Claim` | rozdziały z `GardenStorySource.json` |
| Para rabat | `GardenExpansion.Expand` + `AddPlotPair` | cena `40 + (n − 6) × 20` |

**Czego nie ma w modelu:** deszczu (pogoda stała 18°C, 45% chmur — jak gra bez przełącznika), bukietów, grupowego dotyku T11 (liczba dotknięć jest więc zawyżona), animacji. Gracz w sesji działa co minutę: zbiera dojrzałe, odbiera rozdział, oddaje prośbę, sprzedaje, kupuje parę, sadzi, podlewa suche (przed wyjściem dolewa, jeśli nie przeleje).

**Warianty:**

| Wariant | Sesje dziennie | Zachowanie |
|---|---|---|
| zachłanny | 8:00 (45 min), 12:00 (20), 16:00 (30), 20:00 (40) — 135 min | Sadzi gatunek z największym zyskiem na godzinę do najbliższego zbioru; parę rabat kupuje, gdy zostaje 40 monet zapasu |
| oszczędny | jak wyżej | Do 150 monet sadzi tylko darmowe (stokrotka, prezenty); potem tanie; parę kupuje przy 3× ceny |
| rozrzutny | jak wyżej | Zawsze najdroższe nasiono, na które go stać; każdą parę od razu |
| powrót po 8 h | 8:00 i 16:30, po 30 min — 60 min | Jak zachłanny, ale wraca dopiero po 8 h przerwy |
| start wg planu (P2) | jak zachłanny | Na starcie odkryta tylko stokrotka (reszta wg progów ze źródła) |
| klikacz (P6, P9) | jak zachłanny | Dodatkowo: podlewa/odsącza co minutę, czerpie ze studni co 60 s, odbiera królika co 2 h |

## Wynik testu

| Kontrola | Wynik (wszystkie 6 wariantów) |
|---|---|
| Softlock (brak monet na nasiona i brak plonów do sprzedania, nic nie rośnie) | **0 minut** — stokrotka jest darmowa i zawsze odkryta, więc gracz zawsze może posadzić. Detektor działa: test `DetectorCatchesARealSoftlock` (tylko róża, 0 monet) go wykrywa. |
| Ujemne monety, plony, nasiona | **0** |
| Monety z niczego (saldo ≠ 120 + wpływy − wydatki z rejestru symulatora) | **0** rozjazdów |
| Dwa zbiory jednego cyklu, partia ≤ 0, koszyk ≠ suma partii | **0** |
| Martwe odblokowanie (odkryty gatunek, którego nie da się posadzić) | **0** |
| Cofnięty poziom albo znikające odkrycie | **0** |
| Stragan płaci inaczej niż cena koszyka | **0** |

Uwagi (nie są błędem technicznym, ale wymagają decyzji):

- **Martwe nagrody awansu:** gracz zachłanny dostaje w dniu 2–3 nasiona z awansów 12, 14, 16, 18 (bambus, figa, szafir, szarotnik). To gatunki szklarniowe/mityczne — w 1.0 nie da się ich posadzić. Pytanie S5.
- **Fabuła staje po rozdziale 2:** rozdział 3 („Ogród pełen gości”) wymaga stanu `decor`, którego gra nie liczy (pytanie P7 w kontrakcie).
- **Paczuszka dnia 1 nie przychodzi:** `GardenFirstDay.Reveal` nie jest wołane w grze (T13). Symulator odwzorowuje to wiernie — paczki nie ma. Ekonomicznie bez znaczenia (3 nasiona stokrotki, która kosztuje 0), ale to obiecana treść samouczka.

## Tabela zbiorcza

| Wariant | Minuty gry | Monety koniec D1 / D2 / D3 | Poziom D1 / D2 / D3 | Rabaty D1 / D2 / D3 | Zbiory D3 | 24 rabaty od | Wszystkie 30 gatunków od | Poziom 5 |
|---|---:|---|---|---|---:|---|---|---|
| zachłanny | 405 | 2286 / 8686 / 14896 | 11 / 16 / 19 | 24 / 24 / 24 | 709 | D1 16:20, 85 min gry | D1 20:10, 105 min | 40 min |
| oszczędny | 405 | 529 / 2728 / 5466 | 10 / 16 / 19 | 20 / 24 / 24 | 413 | D2 12:00, 180 min | D2 12:00, 180 min | 42 min |
| rozrzutny | 405 | 33 / 680 / 2631 | 10 / 13 / 16 | 20 / 24 / 24 | 238 | D2 16:00, 200 min | D2 16:00, 200 min | 31 min |
| powrót po 8 h | 180 | 140 / 1214 / 4501 | 8 / 11 / 13 | 16 / 24 / 24 | 163 | D2 08:26, 86 min | D3 16:00, 150 min | 27 min |
| start wg planu (P2) | 405 | 1543 / 8272 / 14922 | 11 / 15 / 18 | 24 / 24 / 24 | 460 | D1 20:00, 95 min | D2 08:00, 135 min | 32 min |
| klikacz (P6, P9) | 405 | 2483 / 8100 / 13562 | 32 / 46 / 56 | 24 / 24 / 24 | 416 | D1 16:01, 66 min | D2 12:00, 180 min | 5 min |

(Czas = chwila zdarzenia i łączne minuty aktywnej gry do tej chwili; „monety/poziom/rabaty D1–D3” = stan na koniec doby.)

Wszystkie warianty: pierwsza moneta (sprzedaż Basi) w **1. minucie** gry, pierwsza para rabat w 1. minucie (z 120 monet startowych), awans na poziom 2 w 1. minucie.

## Porównanie z planem

| Plan | Kod (symulacja) | Źródło planu | Ocena |
|---|---|---|---|
| Pierwsza moneta do 3 min aktywnej gry | 1 min | arch §8 dzień 1 | zgodne |
| Po pierwszej sprzedaży oferta pary za 40, dobrowolna; para osiągalna z monet startowych | Para kupiona w 1. minucie | arch §8 „Uczciwa ekonomia początku” | zgodne |
| Jedna nowość co 10–15 min aktywnej gry przez pierwsze 3 h | 3,5–5,7 nowości na 10 min w 1. godzinie (gatunki + awanse + pary); wszystkie 30 gatunków odkryte po 105–200 min gry, potem tylko awanse | arch §8 „Tempo” | **4–6× za szybko, potem pusto** |
| Tydzień 1: 1–2 pary rabat | Wszystkie 9 par (24 rabaty) w dniu 1 (zachłanny) albo rano w dniu 2 (gracz 60 min/dzień) | arch §8 „Rytm po trzecim dniu” | **za szybko** |
| Dzień 3: druga para za 80 albo oszczędzanie na szklarnię; poziomu 5 nie obiecujemy w dniu 3 | Poziom 5 po 27–42 min gry w dniu 1; 420 monet w dniu 1 (zachłanny) albo dniu 2 | arch §8 dzień 3 | **za szybko** |
| 1.0 obejmuje Mądrość 1–25 | Poziom 13–19 po 3 dniach; klikacz 56 | arch §8 „Jak czytać progresję”; D24 | **za szybko** |
| Uproszczony model biblii (tylko rzodkiewka, 6 rabat, bez rozbudowy): saldo D3 144 (10 min/dzień) i 288 (30 min/dzień) | 4501 (60 min/dzień), 14896 (135 min/dzień) — z rozbudową i całym katalogiem | biblia r.3.4 | inny model, ale różnica rzędu wielkości |
| Brak dochodu offline | 0 — offline tylko rośnie | D15 | zgodne (test `OfflineTimeNeverHarvestsSellsOrPays`) |

### Skąd takie tempo (liczby z kodu)

1. **Mądrość za każdy ruch:** posadzenie +2, podlanie +2, zbiór +4 (rzadki +8). Rzodkiewka (12 min) i stokrotka (15 min) dają ok. 8 pkt na rabatę na cykl; przy 24 rabatach to ok. 13–16 pkt na minutę gry. Progi poziomów 2–10 to 30–860 pkt.
2. **Każdy awans płaci** `poziom × 5` monet (do poziomu 19 razem 945 monet) i sadzonkę co 2 poziomy.
3. **Krótkie, opłacalne uprawy od startu:** rzodkiewka (nasiono 4, plon 3–5 po 2) zwraca się w 12 minut; stokrotka jest darmowa.
4. **Zaokrąglenie ceny tanich plonów:** stokrotka i rzodkiewka „ładne” i „okazałe” kosztują 3 zamiast 2 (+50%), bo `2 × 1,3 = 2,6 → 3`. Dobra opieka podnosi więc przychód z tanich roślin o połowę.
5. **Rozbudowa jest tania względem przychodu:** wszystkie 24 rabaty kosztują łącznie 1800 monet, czyli ok. 1–2 h gry zachłannej.
6. **Woda nie jest zasobem:** podlewanie nic nie kosztuje (P5 w kontrakcie), więc pętla „podlej → przelej → odsącz” daje punkty bez uprawy (klikacz: poziom 56 w 3 dni).
7. **Królik w deszczu:** 12 monet co 2 h przez przełączenie pogody — klikacz przy 4 sesjach dziennie bierze 144 monety w 3 dni bez uprawy (P9).

## Pytania do Kacpra (tak/nie) — do karty T24

| ID | Pytanie |
|---|---|
| S1 | Czy przyjmujemy tempo z planu (jedna nowość co 10–15 min, 1–2 pary w tygodniu 1, poziom 5 nie w dniu 3) jako cel, do którego T24 ma dostroić liczby? |
| S2 | Czy Mądrość ma rosnąć tylko za zbiór i zadania (bez +2 za każde posadzenie i podlanie)? |
| S3 | Czy cena kolejnej pary rabat ma rosnąć szybciej niż +40 za parę (dziś 24 rabaty kosztują 1800 monet, ok. 1–2 h gry)? |
| S4 | Czy tanie plony (cena 2) mają mieć ten sam przelicznik jakości (dziś ładna = okazała = 3, czyli +50%)? |
| S5 | Czy nagrody awansów 12–20 (nasiona szklarniowe i mityczne) zastąpić czymś, co w 1.0 da się użyć? |
| S6 | Czy po odkryciu wszystkich 30 gatunków (2–4 h gry) mają czekać kolejne cele w 3 pierwszych dniach (np. prośby Basi, Urządź), skoro fabuła staje na rozdziale 3? |
| S7 | Czy symulator ma zostać stałym testem T24 (każda zmiana balansu pokazuje nową tabelę)? |

## Godzina po godzinie

Kolumny: monety, punkty Mądrości, poziom, odkryte gatunki (i nowe w tej godzinie), rabaty i wolne rabaty, dojrzałe, plony w koszyku, nasiona, zbiory, sprzedaż (monety narastająco), oddane prośby Haliny, bieżący rozdział fabuły. Wiersz to stan o pełnej godzinie (przed czynnościami tej minuty). Pozostałe warianty: `SYMULACJA_3_DNI_TABELE.md`.

### Wariant zachłanny (135 min gry dziennie)

| Godz. | Zegar | Min. gry | Monety | Punkty | Poziom | Odkryte | Nowe | Rabaty | Wolne | Dojrzałe | Koszyk | Nasiona | Zbiory | Sprzedaż | Prośby | Rozdział |
|---:|---|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | D1 08:00 | 0 | 120 | 0 | 1 | 7 |  | 6 | 6 | 0 | 0 | 0 | 0 | 0 | 0 | 1 |
| 1 | D1 09:00 | 45 | 11 | 255 | 5 | 18 | basil chives cucumber lettuce mint dill marigold zinnia daffodil chamomile dahlia | 14 | 0 | 2 | 0 | 0 | 19 | 313 | 0 | 3 |
| 2 | D1 10:00 | 45 | 11 | 255 | 5 | 18 |  | 14 | 0 | 3 | 0 | 0 | 19 | 313 | 0 | 3 |
| 3 | D1 11:00 | 45 | 11 | 255 | 5 | 18 |  | 14 | 0 | 13 | 0 | 0 | 19 | 313 | 0 | 3 |
| 4 | D1 12:00 | 45 | 11 | 255 | 5 | 18 |  | 14 | 0 | 13 | 0 | 0 | 19 | 313 | 0 | 3 |
| 5 | D1 13:00 | 65 | 130 | 499 | 7 | 22 | bellflower carrot wild_rose strawberry | 18 | 0 | 16 | 0 | 0 | 47 | 896 | 2 | 3 |
| 6 | D1 14:00 | 65 | 130 | 499 | 7 | 22 |  | 18 | 0 | 16 | 0 | 0 | 47 | 896 | 2 | 3 |
| 7 | D1 15:00 | 65 | 130 | 499 | 7 | 22 |  | 18 | 0 | 17 | 0 | 0 | 47 | 896 | 2 | 3 |
| 8 | D1 16:00 | 65 | 130 | 499 | 7 | 22 |  | 18 | 0 | 18 | 0 | 0 | 47 | 896 | 2 | 3 |
| 9 | D1 17:00 | 95 | 233 | 797 | 9 | 29 | carnation hydrangea iris pumpkin tomato peony sage | 24 | 0 | 17 | 0 | 0 | 100 | 1992 | 2 | 3 |
| 10 | D1 18:00 | 95 | 233 | 797 | 9 | 29 |  | 24 | 0 | 19 | 0 | 0 | 100 | 1992 | 2 | 3 |
| 11 | D1 19:00 | 95 | 233 | 797 | 9 | 29 |  | 24 | 0 | 19 | 0 | 0 | 100 | 1992 | 2 | 3 |
| 12 | D1 20:00 | 95 | 233 | 797 | 9 | 29 |  | 24 | 0 | 24 | 0 | 0 | 100 | 1992 | 2 | 3 |
| 13 | D1 21:00 | 135 | 2286 | 1191 | 11 | 30 | wildstrawberry | 24 | 0 | 17 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 14 | D1 22:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 23 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 15 | D1 23:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 23 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 16 | D1 00:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 23 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 17 | D1 01:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 23 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 18 | D1 02:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 19 | D1 03:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 20 | D1 04:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 21 | D1 05:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 22 | D1 06:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 23 | D1 07:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 24 | D2 08:00 | 135 | 2286 | 1191 | 11 | 30 |  | 24 | 0 | 24 | 0 | 0 | 177 | 3952 | 2 | 3 |
| 25 | D2 09:00 | 180 | 4271 | 1677 | 13 | 30 |  | 24 | 0 | 17 | 0 | 1 | 269 | 5812 | 2 | 3 |
| 26 | D2 10:00 | 180 | 4271 | 1677 | 13 | 30 |  | 24 | 0 | 23 | 0 | 1 | 269 | 5812 | 2 | 3 |
| 27 | D2 11:00 | 180 | 4271 | 1677 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 269 | 5812 | 2 | 3 |
| 28 | D2 12:00 | 180 | 4271 | 1677 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 269 | 5812 | 2 | 3 |
| 29 | D2 13:00 | 200 | 5443 | 1909 | 14 | 30 |  | 24 | 0 | 17 | 0 | 2 | 310 | 6914 | 2 | 3 |
| 30 | D2 14:00 | 200 | 5443 | 1909 | 14 | 30 |  | 24 | 0 | 23 | 0 | 2 | 310 | 6914 | 2 | 3 |
| 31 | D2 15:00 | 200 | 5443 | 1909 | 14 | 30 |  | 24 | 0 | 24 | 0 | 2 | 310 | 6914 | 2 | 3 |
| 32 | D2 16:00 | 200 | 5443 | 1909 | 14 | 30 |  | 24 | 0 | 24 | 0 | 2 | 310 | 6914 | 2 | 3 |
| 33 | D2 17:00 | 230 | 6861 | 2215 | 15 | 30 |  | 24 | 0 | 17 | 0 | 2 | 368 | 8257 | 2 | 3 |
| 34 | D2 18:00 | 230 | 6861 | 2215 | 15 | 30 |  | 24 | 0 | 23 | 0 | 2 | 368 | 8257 | 2 | 3 |
| 35 | D2 19:00 | 230 | 6861 | 2215 | 15 | 30 |  | 24 | 0 | 24 | 0 | 2 | 368 | 8257 | 2 | 3 |
| 36 | D2 20:00 | 230 | 6861 | 2215 | 15 | 30 |  | 24 | 0 | 24 | 0 | 2 | 368 | 8257 | 2 | 3 |
| 37 | D2 21:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 17 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 38 | D2 22:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 23 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 39 | D2 23:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 40 | D2 00:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 41 | D2 01:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 42 | D2 02:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 43 | D2 03:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 44 | D2 04:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 45 | D2 05:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 46 | D2 06:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 47 | D2 07:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 48 | D3 08:00 | 270 | 8686 | 2591 | 16 | 30 |  | 24 | 0 | 24 | 0 | 3 | 443 | 10002 | 2 | 3 |
| 49 | D3 09:00 | 315 | 10758 | 3069 | 17 | 30 |  | 24 | 0 | 17 | 0 | 3 | 535 | 11989 | 2 | 3 |
| 50 | D3 10:00 | 315 | 10758 | 3069 | 17 | 30 |  | 24 | 0 | 23 | 0 | 3 | 535 | 11989 | 2 | 3 |
| 51 | D3 11:00 | 315 | 10758 | 3069 | 17 | 30 |  | 24 | 0 | 24 | 0 | 3 | 535 | 11989 | 2 | 3 |
| 52 | D3 12:00 | 315 | 10758 | 3069 | 17 | 30 |  | 24 | 0 | 24 | 0 | 3 | 535 | 11989 | 2 | 3 |
| 53 | D3 13:00 | 335 | 11838 | 3275 | 18 | 30 |  | 24 | 0 | 17 | 0 | 4 | 576 | 12979 | 2 | 3 |
| 54 | D3 14:00 | 335 | 11838 | 3275 | 18 | 30 |  | 24 | 0 | 23 | 0 | 4 | 576 | 12979 | 2 | 3 |
| 55 | D3 15:00 | 335 | 11838 | 3275 | 18 | 30 |  | 24 | 0 | 24 | 0 | 4 | 576 | 12979 | 2 | 3 |
| 56 | D3 16:00 | 335 | 11838 | 3275 | 18 | 30 |  | 24 | 0 | 24 | 0 | 4 | 576 | 12979 | 2 | 3 |
| 57 | D3 17:00 | 365 | 13238 | 3581 | 19 | 30 |  | 24 | 0 | 17 | 0 | 4 | 634 | 14284 | 2 | 3 |
| 58 | D3 18:00 | 365 | 13238 | 3581 | 19 | 30 |  | 24 | 0 | 23 | 0 | 4 | 634 | 14284 | 2 | 3 |
| 59 | D3 19:00 | 365 | 13238 | 3581 | 19 | 30 |  | 24 | 0 | 23 | 0 | 4 | 634 | 14284 | 2 | 3 |
| 60 | D3 20:00 | 365 | 13238 | 3581 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 634 | 14284 | 2 | 3 |
| 61 | D3 21:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 17 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 62 | D3 22:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 23 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 63 | D3 23:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 64 | D3 00:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 65 | D3 01:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 66 | D3 02:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 67 | D3 03:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 68 | D3 04:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 69 | D3 05:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 70 | D3 06:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 71 | D3 07:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |
| 72 | D4 08:00 | 405 | 14896 | 3953 | 19 | 30 |  | 24 | 0 | 24 | 0 | 4 | 709 | 15942 | 2 | 3 |

### Wariant „powrót po 8 h” (60 min gry dziennie)

| Godz. | Zegar | Min. gry | Monety | Punkty | Poziom | Odkryte | Nowe | Rabaty | Wolne | Dojrzałe | Koszyk | Nasiona | Zbiory | Sprzedaż | Prośby | Rozdział |
|---:|---|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | D1 08:00 | 0 | 120 | 0 | 1 | 7 |  | 6 | 6 | 0 | 0 | 0 | 0 | 0 | 0 | 1 |
| 1 | D1 09:00 | 30 | 15 | 245 | 5 | 18 | basil chives cucumber lettuce mint dill marigold zinnia daffodil chamomile dahlia | 12 | 0 | 1 | 0 | 0 | 19 | 191 | 0 | 3 |
| 2 | D1 10:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 3 | 0 | 0 | 19 | 191 | 0 | 3 |
| 3 | D1 11:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 4 | 0 | 0 | 19 | 191 | 0 | 3 |
| 4 | D1 12:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 4 | 0 | 0 | 19 | 191 | 0 | 3 |
| 5 | D1 13:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 4 | 0 | 0 | 19 | 191 | 0 | 3 |
| 6 | D1 14:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 4 | 0 | 0 | 19 | 191 | 0 | 3 |
| 7 | D1 15:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 9 | 0 | 0 | 19 | 191 | 0 | 3 |
| 8 | D1 16:00 | 30 | 15 | 245 | 5 | 18 |  | 12 | 0 | 9 | 0 | 0 | 19 | 191 | 0 | 3 |
| 9 | D1 17:00 | 60 | 140 | 559 | 8 | 23 | carrot bellflower wild_rose strawberry carnation | 16 | 0 | 4 | 0 | 1 | 49 | 830 | 2 | 3 |
| 10 | D1 18:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 4 | 0 | 1 | 49 | 830 | 2 | 3 |
| 11 | D1 19:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 5 | 0 | 1 | 49 | 830 | 2 | 3 |
| 12 | D1 20:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 13 | D1 21:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 14 | D1 22:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 15 | D1 23:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 16 | D1 00:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 17 | D1 01:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 18 | D1 02:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 19 | D1 03:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 20 | D1 04:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 21 | D1 05:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 22 | D1 06:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 23 | D1 07:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 24 | D2 08:00 | 60 | 140 | 559 | 8 | 23 |  | 16 | 0 | 16 | 0 | 1 | 49 | 830 | 2 | 3 |
| 25 | D2 09:00 | 90 | 0 | 849 | 9 | 26 | hydrangea iris pumpkin | 24 | 0 | 9 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 26 | D2 10:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 21 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 27 | D2 11:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 21 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 28 | D2 12:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 24 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 29 | D2 13:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 24 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 30 | D2 14:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 24 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 31 | D2 15:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 24 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 32 | D2 16:00 | 90 | 0 | 849 | 9 | 26 |  | 24 | 0 | 24 | 0 | 0 | 76 | 1961 | 2 | 3 |
| 33 | D2 17:00 | 120 | 1214 | 1157 | 11 | 29 | sage tomato peony | 24 | 0 | 1 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 34 | D2 18:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 15 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 35 | D2 19:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 15 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 36 | D2 20:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 23 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 37 | D2 21:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 23 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 38 | D2 22:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 39 | D2 23:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 40 | D2 00:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 41 | D2 01:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 42 | D2 02:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 43 | D2 03:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 44 | D2 04:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 45 | D2 05:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 46 | D2 06:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 47 | D2 07:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 48 | D3 08:00 | 120 | 1214 | 1157 | 11 | 29 |  | 24 | 0 | 24 | 0 | 0 | 111 | 3302 | 2 | 3 |
| 49 | D3 09:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 1 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 50 | D3 10:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 23 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 51 | D3 11:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 23 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 52 | D3 12:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 24 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 53 | D3 13:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 24 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 54 | D3 14:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 24 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 55 | D3 15:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 24 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 56 | D3 16:00 | 150 | 2665 | 1447 | 12 | 29 |  | 24 | 0 | 24 | 0 | 1 | 137 | 4693 | 2 | 3 |
| 57 | D3 17:00 | 180 | 4501 | 1693 | 13 | 30 | wildstrawberry | 24 | 0 | 1 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 58 | D3 18:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 23 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 59 | D3 19:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 23 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 60 | D3 20:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 61 | D3 21:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 62 | D3 22:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 63 | D3 23:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 64 | D3 00:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 65 | D3 01:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 66 | D3 02:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 67 | D3 03:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 68 | D3 04:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 69 | D3 05:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 70 | D3 06:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 71 | D3 07:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
| 72 | D4 08:00 | 180 | 4501 | 1693 | 13 | 30 |  | 24 | 0 | 24 | 0 | 1 | 163 | 6464 | 2 | 3 |
