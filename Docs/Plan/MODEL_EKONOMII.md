# Model ekonomii i tempa — poziomy 1–10 (T24, 16.10.2026)

Ten dokument opisuje, **jak gra liczy czas, monety i Mądrość** po zmianie T24 i dlaczego. Kod: `Assets/Scripts/GardenEconomyModel.cs` (jedno miejsce wszystkich liczb strojenia). Symulacja i porównanie przed/po: `Docs/Tests/SYMULACJA_TEMPO.md`.

Oznaczenia statusu liczb:

- **potwierdzone (plan)** — liczba z planu (`PLAN_PRODUKCJI`, arch §8) albo decyzji Kacpra;
- **potwierdzone (GDC)** — liczba z relacji 4Gamer z wykładu GDC 2018 (źródło wtórne, slajdów nie widzieliśmy);
- **potwierdzone (film)** — pomiar z nagrań Hay Day (`/workspace/hayday/POMIARY.md`);
- **dopasowane (dane planu)** — wynik dopasowania do liczb z planu, nie wymyślone;
- **założenie** — moja propozycja, do decyzji Kacpra (pytania na końcu).

## 1. Skąd problem

Symulacja z PR #43 (`Docs/Tests/SYMULACJA_3_DNI.md`) pokazała tempo **4–6× szybsze niż plan**: poziom 5 po 27–42 min gry, wszystkie 24 rabaty w dniu 1, 30 gatunków po ok. 1,5 h, 3,5–5,7 nowości na 10 minut (plan: jedna na 10–15 min). Przyczyny w kodzie: Mądrość za każde dotknięcie (+2 posadzenie, +2 podlanie, +2 odsączenie, +7 studnia), rozbudowa ograniczona tylko monetami, progi odkryć 3–140 zbiorów przy kilkudziesięciu zbiorach na godzinę, jedna wyjątkowo opłacalna bylina (szczypiorek).

## 2. Model Supercell (GDC 2018 „Design in Depth”, Hay Day)

Źródła: notatka `/workspace/hayday/ZRODLA_LEGALNE.md` (nr 1) i relacja 4Gamer z wykładu (https://www.4gamer.net/games/243/G024362/20180323168/, odczyt 16.10).

| Co mówi wykład (relacja 4Gamer) | Status |
|---|---|
| Czas potrzebny na produkt przelicza się na diamenty (walutę premium). Wartość produktu = wartość składników + wartość własnego czasu. | potwierdzone (GDC) |
| Pszenica: 2 min = 1 diament. | potwierdzone (GDC) |
| Ciastko: 2 × pszenica (1) + 2 × jajko (4) + cukier (5) + własne 60 min (6) = **21 diamentów → 54 monety + 52 XP**. | potwierdzone (GDC) |
| Diamenty zamienia się na monety i XP przez **dwa kursy ustalone z góry**; zmiana tych dwóch kursów stroi całą ekonomię. | potwierdzone (GDC) |
| Przybliżone wartości chronią przed „wyjątkowo opłacalną uprawą, którą wszyscy sadzą bez przerwy” — ale wyjątki są nieuniknione i każdy produkt dostaje potem ręczną korektę. | potwierdzone (GDC) |
| Kursy wychodzące z przykładu: ok. 2,6 monety i 2,5 XP za diament. | moje wyliczenie z przykładu (wykład ich nie podaje) |
| Krzywa czasu: 2 min = 1, 60 min = 6 → wartość czasu rośnie mniej więcej jak pierwiastek z czasu. | moje wyliczenie (wykład nie podaje wzoru) |

Tak samo w Hay Day (filmy): każdy licznik ma przycisk przyspieszenia za diamenty (`ANALIZA_FILMY.md` §5, potwierdzone film), XP z zamówień to 0,3–1,1 × monet (potwierdzone film).

## 3. Nasz kurs wymiany

U nas „diament” (D) to tylko **jednostka rachunkowa** — nie sprzedajemy przyspieszeń (arch §8: „czego nie sprzedajemy jako pay-to-win”). Przyda się przy wycenie super nawozu (O09).

| Wzór / liczba | Wartość | Status | Skąd |
|---|---|---|---|
| Wartość czasu D(t) | √(t / 2 min) — 2 min = 1 D, 12 min = 2,45 D, 60 min = 5,5 D, 5 h = 12,2 D | dopasowane (GDC + dane planu) | kotwica pszenicy z GDC; ceny 20 gatunków 1.0 z planu leżą na tej krzywej (wykładnik dopasowania ≈ 0,5) |
| Cykl byliny | 55% czasu wzrostu | potwierdzone (kod) | po zbiorze bylina zostaje i odrasta od 45% (`GardenActionCommit`) |
| Kurs monet | 3,3 monety brutto za 1 D (plon zwykłej jakości) | dopasowane (dane planu) | mediana cen planu; w Hay Day ok. 2,6 |
| Kurs Mądrości | 0,35 Mądrości za 1 D zbioru | założenie (strojone symulacją) | jedyne pokrętło tempa poziomów |
| Nasiono rośliny jednorocznej | ½ plonu brutto | potwierdzone (plan) / GDC-podobne | tak ma większość cen planu (rzodkiewka 4 z 8, żonkil 12 z 24); w Hay Day zasiew zabiera jeden z dwóch kłosów |
| Prośba Haliny | 1,6 × wartość oddanych sztuk — monety (bez zmian) i Mądrość (nowe) | potwierdzone (kod źródła) / założenie dla Mądrości | `GardenNeighborOrders` |

Przykład — rzodkiewka (12 min): 2,45 D → 8,1 monety brutto (plan: 8) → 1 Mądrość za zbiór. Róża (5 h): 12,2 D → 40 monet (plan: 48) → 4 Mądrości. Krótkie uprawy płacą więcej na godzinę rabaty (dla grających aktywnie), długie — więcej za jeden zbiór (dla wracających rzadko). To jest zamierzone.

## 4. Co zmieniamy w grze (reguły)

| Reguła | Przed T24 (źródło JS) | Po T24 | Status |
|---|---|---|---|
| Mądrość za posadzenie / podlanie / odsączenie / studnię | +2 / +2 / +2 / +7 | 0 | założenie (pytania S2, P6) |
| Mądrość za zbiór | +4 / +8 / +14 / +25 wg rzadkości | D(cyklu) × 0,35, min. 1 | założenie (model GDC) |
| Mądrość za prośbę Haliny | +15 | 1,6 × D oddanych sztuk × 0,35 | założenie (model GDC) |
| Para rabat | tylko monety | monety (ceny z planu) **i** stopień: 1, 4, 10, 13, 15, 17, 19, 21, 23 | ceny potwierdzone (plan); progi stopni — założenie (wzór Hay Day: limit pól rośnie z poziomem, `HAYDAY_ZASADY.md` 35; arch §8: tydzień 1 = 1–2 pary) |
| Progi odkryć gatunków | 3–140 zbiorów | plan × 4 (12–560), kolejność z planu, reguła „zbiory ALBO stopień” bez zmian | założenie |
| Plon/nasiono gatunków przeszacowanych o > 25% | plan | z kursu (tabela w §5) | założenie (model GDC) |
| Nasiono droższe niż ¾ plonu | plan | ½ plonu (hortensja, irys) | założenie |

Bez zmian (plan): start 120 monet, progi Mądrości 1–100, ceny par 40…360, dom, szklarnia, parcele, awans płaci stopień × 5 monet i prezent co 2 stopnie, stokrotka i rzodkiewka jak w arch §8 („Rośliny na start”), nagrody rozdziałów fabuły, kurs monet za sprzedaż (cena × jakość).

Dane źródłowe nie są ruszane: `GardenRulesSource.json`, `GardenSpeciesCatalog.asset` i `GardenProgressionSourceData` dalej równają się `rosliny.csv` (test `CoreDataContractTests`). Gra nakłada na nie warstwę `GardenEconomyModel` (`RuleForSpecies`, `Advance`, `GardenExpansion`). Każda różnica jest na liście `GardenEconomyModel.Changes` i musi mieć powód (test `CoreEconomyModelTests`).

## 5. Gatunki — plan → gra (tabela z kodu)

Tabela jest generowana przez test `CoreEconomyModelTests.WritesTheModelTable` z tych samych liczb, których używa gra. Kolejność = kolejność odkryć. „Plan/kurs” > 1,25 = gatunek przeszacowany (dostaje plon z kursu); < 0,75 = niedoszacowany (zostaje, nie przyspiesza tempa). „Mądrość przed” to zbiór + posadzenie + podlanie z dawnych zasad. Pogrubienie = zmiana T24 (wszystkie: **założenie**, do decyzji).

| Gatunek | 1.0 | Rodzaj | Czas (min) | Cykl (min) | D | Nasiono plan → gra | Plon plan → gra | Cena szt. | Brutto plan → gra | Kurs (D × 3,3) | Plan/kurs | Mądrość/zbiór przed → po | Próg zbiorów plan → gra | Stopień |
|---|---|---|---:|---:|---:|---|---|---:|---|---:|---:|---|---|---:|
| Stokrotka (`daisy`) | tak | jednoroczna | 15 | 15 | 2.7 | 0 | 1–2 | 2 | 3 | 9 | 0.33 | ~8 → 1 | 0 | — |
| Rzodkiewka (`radish`) | tak | jednoroczna | 12 | 12 | 2.5 | 4 | 3–5 | 2 | 8 | 8.1 | 0.99 | ~8 → 1 | 0 | — |
| Tulipan (`tulip`) | tak | jednoroczna | 30 | 30 | 3.9 | 8 | 2–4 | 5 | 15 | 12.8 | 1.17 | ~12 → 1 | 3 → **12** | — |
| Szczypiorek (`chives`) | tak | bylina | 18 | 9.9 | 2.2 | 7 | 3–6 → **2–3** | 3 | 13.5 → **7.5** | 7.3 | 1.84 | ~8 → 1 | 4 → **16** | — |
| Ogórek Gruntowy (`cucumber`) | tak | jednoroczna | 25 | 25 | 3.5 | 8 → **6** | 3–6 → **2–4** | 4 | 18 → **12** | 11.7 | 1.54 | ~8 → 1 | 5 → **20** | — |
| Bazylia Wołowa (`basil`) | tak | jednoroczna | 26 | 26 | 3.6 | 9 → **6** | 2–5 → **2–3** | 5 | 17.5 → **12.5** | 11.9 | 1.47 | ~8 → 1 | 7 → **28** | 2 |
| Sałata (`lettuce`) | tak | jednoroczna | 30 | 30 | 3.9 | 6 | 2–3 | 6 | 15 | 12.8 | 1.17 | ~8 → 1 | 8 → **32** | **3** |
| Aksamitka (`marigold`) | tak | jednoroczna | 36 | 36 | 4.2 | 6 | 2–4 | 4 | 12 | 14 | 0.86 | ~8 → 1 | 10 → **40** | **3** |
| Żonkil (`daffodil`) | tak | jednoroczna | 120 | 120 | 7.8 | 12 | 3–5 | 6 | 24 | 25.6 | 0.94 | ~12 → 3 | 13 → **52** | **3** |
| Rumianek (`chamomile`) | tak | jednoroczna | 30 | 30 | 3.9 | 5 | 3–5 | 3 | 12 | 12.8 | 0.94 | ~8 → 1 | 15 → **60** | **3** |
| Bratek (`pansy`) | tak | jednoroczna | 90 | 90 | 6.7 | 10 | 3–6 | 4 | 18 | 22.1 | 0.81 | ~8 → 2 | 20 → **80** | — |
| Mięta Pieprzowa (`mint`) | tak | bylina | 60 | 33 | 4.1 | 12 | 3–6 → **2–3** | 5 | 22.5 → **12.5** | 13.4 | 1.68 | ~8 → 1 | 20 → **80** | 3 |
| Koper Ogrodowy (`dill`) | — | jednoroczna | 65 | 65 | 5.7 | 14 → **9** | 3–5 → **2–4** | 6 | 24 → **18** | 18.8 | 1.28 | ~12 → 2 | 23 → **92** | 3 |
| Marchew (`carrot`) | tak | jednoroczna | 150 | 150 | 8.7 | 10 | 4–6 | 4 | 20 | 28.6 | 0.70 | ~8 → 3 | 28 → **112** | — |
| Dzika Róża (`wild_rose`) | — | bylina | 180 | 99 | 7 | 20 | 3–5 → **1–2** | 14 | 56 → **21** | 23.2 | 2.41 | ~12 → 2 | 35 → **140** | — |
| Cynia Wytworna (`zinnia`) | — | jednoroczna | 110 | 110 | 7.4 | 18 | 2–4 | 8 | 24 | 24.5 | 0.98 | ~12 → 3 | 36 → **144** | 4 |
| Truskawka (`strawberry`) | tak | jednoroczna | 180 | 180 | 9.5 | 16 | 4–7 | 5 | 27.5 | 31.3 | 0.88 | ~12 → 3 | 45 → **180** | — |
| Dalia Kaktusowa (`dahlia`) | — | jednoroczna | 180 | 180 | 9.5 | 26 → **15** | 2–5 → **2–3** | 12 | 42 → **30** | 31.3 | 1.34 | ~12 → 3 | 48 → **192** | 5 |
| Róża Angielska (`rose`) | tak | jednoroczna | 300 | 300 | 12.3 | 35 | 2–4 | 16 | 48 | 40.4 | 1.19 | ~12 → 4 | 50 → **200** | — |
| Dzwonek Karpacki (`bellflower`) | — | bylina | 130 | 71.5 | 6 | 22 | 3–6 → **2–3** | 9 | 40.5 → **22.5** | 19.7 | 2.05 | ~12 → 2 | 52 → **208** | 6 |
| Słonecznik (`sunflower`) | tak | jednoroczna | 240 | 240 | 11 | 18 | 1–2 | 22 | 33 | 36.1 | 0.91 | ~8 → 4 | 60 → **240** | — |
| Hortensja Bukietowa (`hydrangea`) | tak | jednoroczna | 360 | 360 | 13.4 | 40 → **22** | 2–3 | 18 | 45 | 44.3 | 1.02 | ~12 → 5 | 65 → **260** | — |
| Irys Syberyjski (`iris`) | — | jednoroczna | 260 | 260 | 11.4 | 30 → **18** | 3–5 | 9 | 36 | 37.6 | 0.96 | ~12 → 4 | 70 → **280** | — |
| Dynia Olbrzymia (`pumpkin`) | — | jednoroczna | 420 | 420 | 14.5 | 32 | 1–2 | 35 | 52.5 | 47.8 | 1.10 | ~12 → 5 | 75 → **300** | — |
| Goździk Ogrodowy (`carnation`) | — | jednoroczna | 200 | 200 | 10 | 28 → **17** | 3–5 → **2–3** | 14 | 56 → **35** | 33 | 1.70 | ~12 → 4 | 75 → **300** | 8 |
| Pomidor (`tomato`) | tak | jednoroczna | 360 | 360 | 13.4 | 24 | 4–8 | 7 | 42 | 44.3 | 0.95 | ~12 → 5 | 80 → **320** | — |
| Piwonia Chińska (`peony`) | — | bylina | 340 | 187 | 9.7 | 38 | 2–4 → **2–3** | 15 | 45 → **37.5** | 31.9 | 1.41 | ~12 → 3 | 85 → **340** | — |
| Szałwia Lekarska (`sage`) | — | bylina | 320 | 176 | 9.4 | 28 | 3–5 → **2–4** | 11 | 44 → **33** | 31 | 1.42 | ~12 → 3 | 100 → **400** | 10 |
| Lawenda (`lavender`) | tak | bylina | 480 | 264 | 11.5 | 30 | 3–5 → **2–4** | 12 | 48 → **36** | 37.9 | 1.27 | ~12 → 4 | 105 → **420** | — |
| Poziomka (`wildstrawberry`) | tak | jednoroczna | 600 | 600 | 17.3 | 28 | 5–9 | 8 | 56 | 57.2 | 0.98 | ~12 → 6 | 140 → **560** | — |

Czasy wzrostu: **bez zmian** (potwierdzone, plan). Stokrotka 15 min i rzodkiewka 12 min są wprost w arch §8 („nie skracamy katalogu do czasu samouczka”). Tempo hamują Mądrość, progi i rozbudowa, a nie dłuższe czekanie przy rabacie.

Ceny jednostki plonu: **bez zmian**. Zmieniam liczbę sztuk (plon) i nasiono — ta sama cena na straganie, w koszyku i w prośbach Haliny.

## 6. Poziomy 1–10 — co daje stopień i kiedy przychodzi

Progi punktów: plan (`madrosc-1-100.csv`, potwierdzone). Kolumny „kiedy” — symulacja (`SYMULACJA_TEMPO.md`), gracz rozsądny = 3 sesje dziennie, 90 min; aktywny = 4 sesje, 135 min. Liczby w minutach gry są wynikiem symulacji, nie założeniem.

| Stopień | Próg (plan) | Monety za awans (plan) | Co odblokowuje | Rozsądny 90 min/dzień | Aktywny 135 min/dzień | Przed T24 (rozsądny) |
|---:|---:|---:|---|---|---|---|
| 1 | 0 | — | start: 6 rabat, stokrotka, rzodkiewka; para 7–8 (40 monet) po pierwszej sprzedaży | D1 | D1 | D1 |
| 2 | 30 | 10 | prezent: bazylia (nasiono) | D1, 27 min | D1, 27 min | D1, 1 min |
| 3 | 75 | 15 | mięta, koper (ścieżka stopnia) | D1, 50 min | D1, 65 min | D1, 14 min |
| 4 | 135 | 20 | prezent: cynia; **para 9–10 (80 monet)** | D2, 116 min | D1, 121 min | D1, 27 min |
| 5 | 210 | 25 | dalia; dom L2 i szklarnia L1 w planie (400/420 monet) | **D3, 180 min** | D2, 179 min | D1, 27 min |
| 6 | 300 | 30 | prezent: dzwonek | D3, 243 min | D2, 256 min | D1, 30 min |
| 7 | 410 | 35 | (porzeczka — poza gruntem) | D4, 320 min | D3, 361 min | D1, 50 min |
| 8 | 540 | 40 | prezent: goździk; Łąka sąsiadki w planie (900 + materiały) | D6, 450 min | D4, 463 min | D1, 61 min |
| 9 | 690 | 45 | szklarnia L2 w planie (950) | D7, 553 min | D5, 585 min | D1, 89 min |
| 10 | 860 | 50 | prezent: szałwia; **para 11–12 (120 monet)** | po D7 | D6, 720 min | D2, 90 min |

Cel z planu (arch §8): poziom 5 w okolicy dnia 3 („nie obiecujemy w dniu 3”), tydzień 1 = 1–2 pary rabat, szklarnia i dom L2 „w zasięgu przy aktywnej grze”. Model koszyka daje rozsądnemu graczowi poziom 5 w D3 i 10 rabat po tygodniu. Aktywny ma 12 rabat — test dopuszcza dla niego dodatkową parę jako założenie. Nie jest to pełny odbiór zgodności z planem ani symulacja zakupu domu i szklarni.

## 7. Monety — luka, której liczby same nie zamkną

Po T24 rozsądny gracz (90 min/dzień) ma 1766 monet w D3 i 4742 w D7 zamiast 8912 i 27 772 przed zmianą. **Korekta po wznowieniu:** tych kwot nie można porównywać wprost z 288/576 z biblii r.3.4, która liczy 30 min/dzień i tylko sześć rabat rzodkiewki, bez jakości, stresu, rozbudowy i nagród. Nowy profil 30 min z tymi samymi godzinami sesji daje 702/3275 w modelu koszyka oraz 243/189 w wariancie klientek. Pozostałe założenia nadal się różnią; te ilorazy nie dowodzą przekroczenia zaakceptowanego celu balansu. Arch §8 opisuje wybór „para za 80 albo oszczędzanie na szklarnię za 420”, ale symulator nie realizuje zakupu szklarni.

Jednym z badanych źródeł szybkiego zarobku jest brak limitu sprzedaży: `SellInventory` sprzedaje cały koszyk od ręki po cenie katalogowej, a stragan Unity nie ma kolejki klientek. Źródłowy `stall.js` zaczyna od **2 miejsc, odstępu 22 min, cierpliwości 8 h i ceny ×1,5–1,8**. Następne poziomy tego JS zależą od sławy; planowane sloty domu oraz popyt z `market.js` są osobnymi mechanizmami, których symulacja nie implementuje. Nie ma dowodu, że same ceny albo sam brak kolejki wyjaśniają całą różnicę salda.

Nie obniżam cen na podstawie tego porównania, bo:

- ceny stokrotki i rzodkiewki są wprost w arch §8, a cena 2 monety nie ma już gdzie spaść;
- arch §8 każe w takiej sytuacji zapisać lukę do decyzji, a nie zmieniać ceny i progi.

Nowy wariant „co jeśli” działa tylko w symulatorze: przy 90 min/dzień daje 550 monet w D3 i 1401 w D7, ale 921/1969 monet pochodzi od Haliny. Po tygodniu ma 519 niesprzedanych sztuk i 12 rabat, ponad założony limit 10. Wariant zmienia również strategię zakupów nasion. Propozycja do decyzji: wspólnie zmierzyć kolejkę, odstęp między prośbami, przechowywanie i Mądrość; potem ponownie stroić liczby. Szczegóły i ograniczenia: `Docs/Tests/SYMULACJA_TEMPO.md`.

**Aktualizacja 16.10 wieczór (strojenie straganu, `Docs/Plan/MODEL_STRAGANU.md`):** luka monet z tego paragrafu zamknięta po stronie straganu, bez zmiany cen i progów T24. „Sprzedaj” sprzedaje tylko kupcom przy straganie (dom L1 = 2 miejsca, dworek L2 = 4, partia do 10 szt. i 60 monet, kupiec co 20 min). Rozsądny gracz, plan 1.0: sprzedaż w tygodniu 7777 → 2830 monet, szklarnia D3, dworek D5, strażnik tempa bez naruszeń (`Docs/Tests/SYMULACJA_STRAGAN.md`).

## 8. Rozbieżności plan ↔ kod ↔ model (do wglądu, nie rozstrzygam)

| Temat | Plan | Kod / model | Uwaga |
|---|---|---|---|
| Gatunki 1.0 | 20 gruntowych (biblia r.10) | 30 gruntowych w kodzie | prezenty stopni 4, 6, 8, 10 (cynia, dzwonek, goździk, szałwia) są **spoza** katalogu 1.0 (P13) |
| Start | odkryte stokrotka i rzodkiewka (arch §8) | 6 starych gatunków + rzodkiewka (P2) | model liczony dla obu; P2 też spełnia cele |
| Studnia | „bez studni na działce” (arch §8 Waluty) | studnia działa (+0 Mądrości po T24) | |
| Woda | zasób (biblia r.3.1) | podlewanie nic nie kosztuje (P5) | |
| Fabuła | rozdział 3 wymaga Urządź | profil koszyka 90 min zatrzymuje się w rozdziale 2, klientki w 3 | koszyk nie emituje zdarzenia `sell`; kolejka emituje je przy zapłacie; Urządź nie jest symulowane |
| Sprzedaż | panel straganu i klientki | koszyk (P4); klientki tylko jako „co jeśli” | jedno z badanych źródeł różnicy salda (§7), nie dowód wyłącznej przyczyny |
| PR #43 | `Docs/Tests/symulacja-3-dni.csv` | powstał przed poprawką symulatora K1 | wzorzec „przed T24” po K1: `symulacja-3-dni-przed-t24.csv` |

## 9. Jak zmieniać balans

Jedno miejsce: `GardenEconomyModel`. Kurs Mądrości (`WisdomPerD`) przesuwa wszystkie awanse, `UnlockHarvestFactor` — odkrycia, `PairLevels` — rozbudowę, tabela `Table` — pojedyncze gatunki. Po każdej zmianie: testy `CoreEconomyModelTests` (kurs, brak „wyjątkowej uprawy”, każda zmiana ma powód) i `CoreTempoTests` (tempo tygodnia; FAIL, gdy wraca stan sprzed T24). Raport symulacji zapisuje się do `OGRODEK_SIM_OUT`.

## 9a. Tempo odkryć gatunków (T24, 17.10.2026 — decyzje Kacpra 16.10 23:40 pkt 5–6)

Pogrubiony stopień 3 przy sałacie, aksamitce, żonkilu i rumianku w tabeli §5 to **druga droga odkrycia** (`GardenEconomyModel.DiscoveryLevels`): „albo próg zbiorów, albo stopień 3”. Progi zbiorów bez zmian. Do tego reguła prezentacji w `GardenProgressionRules.PaceDiscoveries`: najwyżej 2 nowe gatunki w jednej chwili, gatunki gotowe do odkrycia czekają w kolejce i wychodzą po jednym najwcześniej 10 min po poprzednim odkryciu; gatunek z prezentu awansu przychodzi z awansem, a awans otwiera kolejkę. Wynik i przegląd wariantów: `Docs/Tests/SYMULACJA_ODKRYCIA.md` (288 przebiegów, każdy gracz ≥ 8 chwil z nowością w pierwszych 3 h, ≤ 2 gatunki naraz). Strażnik tempa `CoreTempoTests.Violations` sprawdza teraz ≥ 8 chwil u każdego gracza (nie tylko rozsądnego) i ≤ 2 gatunki naraz przez cały tydzień.

## 10. Pytania do Kacpra (tak/nie)

1. Czy przyjmujemy model kursu wymiany (czas → D → monety i Mądrość) jako zasadę balansu T24?
2. Czy Mądrość ma rosnąć tylko za zbiór i prośby (0 za posadzenie, podlanie, odsączenie, studnię)? (S2, P6)
3. Czy kolejna para rabat ma wymagać stopnia Mądrości (1, 4, 10, …) przy cenach z planu?
4. Czy progi odkryć gatunków mają być 4× wyższe niż w `rosliny.csv` (kolejność bez zmian)?
5. Czy plon 12 gatunków przeszacowanych względem kursu (m.in. szczypiorek, ogórek, bazylia, mięta) ma spaść do kursu?
6. Czy przenieść kolejkę klientek straganu z `stall.js` (2 miejsca, co 22 min), żeby zamknąć lukę monet z §7?
7. Czy gracz grający 1 h dziennie w dwóch sesjach może dostawać ok. jednej nowości na sesję (luka tempa z `SYMULACJA_TEMPO.md`)?
