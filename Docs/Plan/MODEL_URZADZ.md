# Model „Urządź” — dekoracje jako cel na monety po dworku (17.10.2026)

Gałąź `claude/urzadz-t24` (stos na #58). Zlecenie: decyzja Kacpra 16.10 23:40 pkt 8 („cel na monety po dworku — „Urządź” z dekoracjami — TAK, osobne zadanie”), karta **T26** (urządzenie i dekoracje), luka z #58: w planie 1.0 rozsądny gracz ma w D7 ok. **1600 monet bez celu** (MODEL_STRAGANU.md, wniosek 4). Wynik symulacji: [SYMULACJA_URZADZ.md](../Tests/SYMULACJA_URZADZ.md).

Status: **logika, zapis, widok w świecie, API dla szuflady i testy są w kodzie. Szuflady (UI w doku) nie ma** — to praca Codexa wg §7. Bez zmian w scenie, prefabach, grafikach i mapie v3.

## 1. Zasady

| Zasada | Skąd | Jak w kodzie |
|---|---|---|
| „Urządź” to ujście monet po dworku, nie przeszkoda w rozwoju | Kacper 16.10 23:40 pkt 8 | przed stopniem 6 (zwykle dworek) w szufladzie jest 500 monet ozdób, po nim 2900 |
| Otwiera się w dniu 1, po pierwszej pętli, z kilkoma prostymi ozdobami | arch §8 („Dzień 1: … oferta pierwszej pary → następnie Urządź z samymi dozwolonymi dekoracjami”) | stopień 2: ścieżka, płotek, kamień, donica (90 monet razem) |
| Nowość widać wcześniej jako zablokowaną (kłódka z progiem), ale nie wszystko naraz | HAYDAY_ZASADY, Kacper 16.10 13:19 | karta z kłódką „Od stopnia N” najwyżej 2 stopnie przed progiem; dalsze karty niewidoczne |
| Obiekty nie lewitują: pivot u podstawy, cień kontaktowy dokładnie pod podstawą, sortowanie wg Y | Kacper 16.10 22:38 | lint pivotów (PNG) + widok: pivot w środku pola, `GardenContactShadow`, `CozyWorldDepth` |
| Nic na ścieżce ani na innym obiekcie | Kacper 16.10 22:38 | walidacja: ścieżka sceny, rabaty (obecne i przyszłe), domek z gankiem, stół Basi, drzewa, krzewy, studnia, płot, inne ozdoby |
| Chronione rabaty i stół Basi nie są ruchomymi dekoracjami | T26, AGENTS.md | rabaty i stół są przeszkodami, nie ozdobami |
| Mapa v3: STAŁE (dom, rabaty, stół, płot, bramy, ścieżki główne) vs PRZESTAWIALNE (dekoracje) | `Architektura_mapy_v3/architektura-mapy-v3.png` (legenda) | stawiane są tylko ozdoby z katalogu; v3 bez zmian |
| Ceny i progi z naszej symulacji, nie z makiet ani z JS | D11, karta T26 „Nie bierzemy” | ceny JS (ławka 15, płotek 6) dotyczyły innej ekonomii; nasze strojenie: §9 |
| Wyjście bez zatwierdzenia nie pobiera monet; jeden krok cofnięcia | T26, biblia r.9 | podgląd nic nie zapisuje; `Undo` cofa ostatni krok; zamknięcie szuflady utrwala |
| Istniejące assety, bez generowania | PROMPT nocy, AGENTS.md | 24 sprite'y z `Assets/ImportedEmber/Inbox/Props`, 0 kredytów |

## 2. Gdzie co jest

| Plik | Rola |
|---|---|
| `Assets/Scripts/GardenDecor.cs` | czysta logika: katalog, karty z kłódką, podgląd, zakup, przestawianie, schowek, cofnięcie, prezenty, kontrakt zapisu |
| `Assets/Scripts/GardenDecorLayout.cs` | siatka i walidacja stawiania (port `placement.js` @ef5bec0), rzut kamery Unity, przeszkody sceny |
| `Assets/Scripts/GardenDecorView.cs` | widok w świecie: sprite'y ozdób, cień, sortowanie, podgląd (ghost), układ sceny dla walidacji |
| `Assets/Scripts/GardenDecorSprites.cs` + `Assets/Resources/GardenDecorSprites.asset` | sprite'y katalogu ładowane z Resources (działa w buildzie bez podpinania w scenie) |
| `NativeGarden` (sekcja „Urządź”) | API dla szuflady (§7) |
| `GardenNeighborOrderRules.GiftFor`, `GardenNeighborOrders` | prezent Haliny co 3. prośbę trafia do schowka |
| `GardenStory.TaskProgress` | zadanie stanu `decor` liczy ozdoby stojące w ogrodzie |

## 3. Katalog 1.0

23 ozdoby do kupienia + konewka (prezent Haliny). Wymiary i wysokości z `content.js` (DECORATIONS @ef5bec0); pozycje bez odpowiednika w JS mają wymiary z obrysu sprite'a (96 px = 1 pole). Kategorie szuflady: Donice, Płotki i ścieżki, Latarnie, Ławki i stoły, Kwiaty i krzewy, Ozdoby.

| Stopień | Ozdoba (`id`) | Pola | Wys. | Cena | Sprite (Inbox/Props) |
|---|---|---|---|---|---|
| 2 | Ścieżka (`path`) | 1×1 | 0,06 | 10 | `w7-or-1-path-default` |
| 2 | Zielony płotek (`fence`) | 1×1 | 0,8 | 15 | `w7-or-1-fence-sage` |
| 2 | Kamień (`stone`) | 1×1 | 0,6 | 25 | `w7-or-2-stone-default` |
| 2 | Donica z pelargonią (`planter`) | 1×1 | 0,9 | 40 | `w7-or-1-planter-default` |
| 3 | Drewniany płotek (`fence_wood`) | 1×1 | 0,8 | 20 | `a2-04-fence` |
| 3 | Kępka koniczyny (`clover`) | 1×1 | 0,4 | 30 | `bd-clover` |
| 3 | Zielona donica z białą pelargonią (`planter_sage`) | 1×1 | 0,9 | 50 | `w7-or-1-planter-sage` |
| 4 | Krzesło ogrodowe (`chair`) | 1×1 | 1,0 | 60 | `a2-04-chair` |
| 4 | Donica z zawilcami (`flower_pot`) | 1×1 | 1,0 | 70 | `w7-or-1-specimen-default` |
| 5 | Łączka chabrowa (`meadow_cool`) | 1×1 | 0,6 | 90 | `bd-meadow-cool` |
| 5 | Mały stolik (`small_table`) | 1×1 | 0,9 | 90 | `a2-04-table` |
| 6 | Zielona donica z białymi zawilcami (`flower_pot_sage`) | 1×1 | 1,0 | 80 | `w7-or-1-specimen-sage` |
| 6 | Łączka słoneczna (`meadow_warm`) | 1×1 | 0,6 | 90 | `bd-meadow-warm` |
| 6 | Krzew kulisty (`round_bush`) | 1×1 | 1,0 | 110 | `a2-04-round` |
| 6 | Latarenka (`lantern`) | 1×1 | 1,45 | 120 | `w7-or-2-lantern-default` |
| 6 | Zielona ławka (`bench`) | 2×1 | 0,95 | 150 | `w7-or-1-bench-sage` |
| 7 | Kwitnący krzew (`flowering_bush`) | 1×1 | 0,8 | 130 | `a2-04-flowering` |
| 7 | Zielona latarenka (`lantern_sage`) | 1×1 | 1,45 | 140 | `w7-or-2-lantern-sage` |
| 7 | Żywopłot (`hedge`) | 2×1 | 0,6 | 160 | `a2-04-long` |
| 7 | Karmnik (`feeder`) | 1×1 | 1,4 | 180 | `w7-or-2-feeder-default` |
| 8 | Stolik (`table`) | 2×2 | 0,95 | 240 | `w7-or-2-table-default` |
| 8 | Oczko wodne (`pond`) | 2×2 | 0,2 | 600 | `w7-or-2-pond-default` |
| 9 | Pergola z różami (`pergola`) | 2×2 | 2,3 | 900 | `w7-or-2-pergola-default` |
| prezent | Ozdobna konewka (`can`) | 1×1 | 0,55 | — | `w7-or-1-can-default` |

Razem do kupienia: 3400 monet (stopnie 2–5: 500, stopnie 6–9: 2900). Wszystkie sprite'y bez twarzy, z konturem i pivotem w podstawie (lint w `CoreDecorTests.EverySpriteStandsOnItsPivot`). Nie użyto: fontanny (brak sprite'a; R04 „nie bierzemy”), krasnala z R04, furtki (obiekt stały mapy v3), pamiątek fabularnych z JS (zegar słoneczny, łuk z dziką różą itd. — do kart fabuły).

## 4. Stawianie

- **Siatka 1×1** w ziemi ogrodu (te same współrzędne co `GardenLayoutData` i `GardenNavigation.Ground`). Ozdoba o nieparzystej szerokości siada na środku pola, o parzystej na krawędzi pól (`Snap` = `snapPosition` z JS). Obrót o 90° zamienia szerokość z głębokością.
- **Walidacja** (pierwszy błąd wygrywa, tekst idzie do panelu): „Za blisko płotu.”, „Tu stoi domek.” (z gankiem i schodami), „Tu stoi stragan.”, „Tu stanie szklarnia.” (miejsce L1 zarezerwowane od startu), „Tu jest rabatka.” / „Tu będzie rabatka.” (wszystkie 24 miejsca rabat 1.0), „Tu biegnie ścieżka.”, przeszkody sceny („Tu rośnie drzewo.”, „Tu rośnie krzew.”, „Tu stoi studnia.”, „Tu stoi stół Basi.”, „Tu stoi płotek.”, „Tu jest furtka.”, „Tu stoi latarnia.”), „Tu stoi: <ozdoba>.”, zasłanianie: wysokie ozdoby (≥ 1 j.) nie mogą zasłonić domku, a bardzo wysokie (≥ 1,6 j.) także rabat i straganu („Zasłoniłoby domek. Przesuń w bok albo dalej.”). Rzut liczony dla kamery Unity (azymut 0,76, elewacja 0,72).
- **Podgląd** (`Preview`) nic nie zapisuje. **Kup i postaw** (`BuyAndPlace`) jest atomowe: monety, ozdoba i krok cofnięcia albo nic.
- **Przestaw / postaw ze schowka** (`MoveTo`) i **schowaj** (`Store`) są bezpłatne. Schowana ozdoba zwalnia miejsce.
- **Jeden krok cofnięcia** (`Undo`): zakup (zwrot monet), przestawienie, schowanie, postawienie ze schowka. Zamknięcie szuflady i nowe uruchomienie gry utrwalają zmiany (`EndSession`).
- **Prezenty Haliny** (co 3. prośba: konewka, donica, latarenka, karmnik — jak `orders.js`) trafiają do schowka za 0 monet. Zapis sprzed schema 7 dostaje prezenty z `neighborOrders.giftIds` raz, przy utworzeniu domeny.
- **Rozbudowa** (np. szklarnia L2) odsyła ozdoby z nowego obrysu do schowka bez kosztu (`StoreOverlapping`).

## 5. Widok w świecie (bez lewitacji)

- Sprite = oryginał z Inbox w skali **96 px = szerokość rzutu jednego pola** (płytka ścieżki ma 96 px), czyli skala lokalna ≈ 1,47 — ta sama gęstość co rekwizyty sceny (płot 1,41, krzesło 1,44, krzewy 1,63).
- **Pivot** sprite'a (środek podstawy dla brył izometrycznych, dół dla okrągłych — lint: pivot nie pod obiektem i w dolnych 35% bryły) stoi w środku pola ozdoby.
- **Cień kontaktowy**: `GardenContactShadow` przypięty do podstawy, elipsa 80% szerokości rzutu podstawy, alfa 0,17 (≤ 0,28, biblia r.8), materiał i warstwa jak cienie sceny. Płaska płytka ścieżki — bez cienia.
- **Sortowanie wg Y**: `SortingGroup` + `CozyWorldDepth` (5000 − y / sin 0,72 × 100 — ten sam wzór co rabaty i rekwizyty).
- **Podgląd (ghost)**: półprzezroczysty sprite w docelowym polu i obrys pola — zielony (można), czerwony (nie można).
- Obrót o 90° = lustro rysunku (jeden rysunek izometryczny; azymut ≈ 45°).
- Widok tworzy `NativeGarden` w czasie gry (`EnsureDecorView`); przy pustym ogrodzie nie dokłada do sceny żadnego obiektu.

## 6. Układ sceny i mapa v3

`GardenDecorLayout.Default` = bank JS ef5bec0 (posiadłość 34×29, domek, stragan, szklarnia L1, 24 miejsca rabat, droga) — używa go symulator i testy rdzenia. W grze `GardenDecorView.SceneLayout()` dokłada to, co faktycznie stoi w scenie:

- **ścieżka sceny**: łamana z `LineRenderer` w obiekcie, którego nazwa zaczyna się od „Ścieżka” (dziś „Ścieżka od furtki do domku”) — zastępuje drogę z JS;
- **stałe obiekty**: każdy `SpriteRenderer` w „Świat 2.5D” (bezpośrednio albo o jeden poziom niżej, np. przęsła płotu), poza rabatami, postaciami (Animator), trawą i domkiem — obrys podstawy z szerokości rysunku (pivot = przedni narożnik podstawy).

**Kontrakt dla W1/W2 (mapa v3, bez zmian w v3):** scena v3 daje ścieżki jako `LineRenderer` pod obiektem „Ścieżka…” (albo wywołuje `SetRoad` z własną łamaną), rekwizyty jako sprite'y z pivotem na dole, a strefy STAŁE z legendy v3 (dom, rabaty, stół Basi, płot, bramy, ścieżki główne, strumień) jako przeszkody. Jeśli działka 1 v3 ma inne położenie domu lub szklarni niż bank JS, W2 podaje je przez `AddObstacle` (metoda jest publiczna); katalog, ceny, zapis i widok się nie zmieniają.

## 7. API dla szuflady (dla Codexa, UI T26)

Wzorce: R04 panel 1 (szuflada nad dokiem, ogród widoczny ≥ 60% ekranu), JS `storybook-decor/after-urzadzanie.png` (karty z ceną i „Kup”), `2026-09-28/light-375-przymiarka.png` (panel przymiarki: tytuł, komunikat walidacji, „Obróć”, „Anuluj”, „Kup i postaw za N monet”). Nie bierzemy: fontanny i postaci z R04, liczb i tekstów z makiet.

| Krok gracza | Wywołanie | Co pokazać |
|---|---|---|
| Wejście „Urządź” w doku | `garden.DecorOpen` | przed stopniem 2: kłódka „Od stopnia 2” |
| Karty szuflady | `garden.DecorCards()` → `GardenDecorCard` (`type`, `state`, `sign`, `affordable`, `owned`, `placed`) | `Buyable`: cena („150 monet”), wyszarzona, gdy `!affordable`; `Locked`: kłódka + „Od stopnia N”; licznik „w ogrodzie: N” |
| Schowek | `garden.DecorStored()` | ozdoby schowane i prezenty Haliny |
| Przymierz / przeciągnij | `garden.decorView.GroundAt(worldPoint)` → `garden.PreviewDecor(type, x, z, rot)` | ghost w świecie; `result.message` w panelu; przycisk „Kup i postaw za N monet” aktywny tylko przy `result.ok` |
| Obróć | `PreviewDecor(..., (rot + 1) % 4)` | — |
| Kup i postaw | `garden.BuyDecor(type, x, z, rot)` | monety spadają od razu; status „Kupiono: …” |
| Anuluj | `garden.CloseDecor()` (albo kolejne `PreviewDecor`) | ghost znika, monety bez zmian |
| Dotyk ozdoby w trybie „Urządź” | `garden.decorView.ItemAt(worldPoint)` → id | panel: „Przestaw”, „Schowaj” |
| Przestaw / postaw ze schowka | `PreviewDecor(type, x, z, rot, id)` → `garden.MoveDecor(id, x, z, rot)` | — |
| Schowaj | `garden.StoreDecor(id)` | — |
| Cofnij | `garden.UndoDecor()` | jeden krok; po zakupie zwrot monet |
| Zamknij szufladę | `garden.CloseDecor()` | krok cofnięcia znika |

Zdarzenie `garden.DecorChanged` po każdej udanej zmianie. Dotyk: cel ≥ 52 px, tekst ≥ 16 px, kolory z `STYLE_BIBLE_v1`.

## 8. Zapis (schema 7)

`UnityGardenSave.decor` = `GardenDecorState { initialized, nextId, items[], undo }`; `GardenDecorItem { id, type, x, z, rot, stored, coins, boughtAtMs }`; `GardenDecorUndo { kind (buy/move/store/place), id, x, z, rot, stored, coins, atMs }`.

- Migracja 6 → 7: pusta domena + prezenty Haliny z `neighborOrders.giftIds` do schowka. Starsza gra nie wczyta zapisu 7 (`BlockedByNewerSave`), zamiast zgubić ozdoby.
- Walidacja przy odczycie (`GardenDecor.Invalid`): unikalne id < `nextId`, typ niepusty, obrót 0–3, skończone położenie, monety ≥ 0, poprawny czas i krok cofnięcia; błąd → kopia `.bak`. Nieznany typ (nowszy katalog) zostaje w zapisie, widok go pomija.
- Testy: `CoreSaveTests` (każde pole przeżywa zapis i odczyt, w tym ozdoby), `CoreDecorTests.InvalidRejectsABrokenDecorDomain`.

## 9. Balans (symulacja 7 dni — szczegóły w SYMULACJA_URZADZ.md)

Gracz w symulatorze odkłada na bieżący cel Haliny i na najbliższe sprzedawane miejsce z tabliczką (do 2 stopni wcześniej) + 40 monet na nasiona, a ozdoby kupuje z reszty — od najtańszej, której jeszcze nie ma. Oszczędny: dwa razy większa rezerwa. Rozrzutny: kupuje, gdy go stać.

| Plan 1.0, seed 31051987 | Monety D7: nie urządza → urządza | „Bez celu” D7: przed (bez szuflady) → z szufladą | Ozdoby do D7 | Szklarnia / dworek |
|---|---|---|---|---|
| rozsądny 90 min | 1529 → 169 | **1529 → 0** | 18 szt. / 1360 monet | D3 / D5 bez zmian |
| 30 min dziennie | 381 → 61 | 381 → 0 | 10 szt. / 450 | D5 → D4 / D7 |
| aktywny 135 min | 2974 → 774 | 2854 → 0 | 20 szt. / 2200 | D3 / D5 bez zmian |
| oszczędny 135 min | 3050 → 890 | 2930 → 0 | 19 szt. / 2160 | D3 / D5 bez zmian |
| rozrzutny 135 min | 2955 → 1 | 2835 → 0 | 20 szt. / 2200 | D3 / **D5 → D6** |

- Na 6 seedach rozsądny gracz kupuje plac, szklarnię i dworek w tych samych dniach co bez ozdób; co najmniej połowa wydatków na ozdoby przypada po dworku (seed główny: 1040 z 1360). Gracz 30 min na 2 z 6 seedów ma szklarnię i dworek dzień później (ozdoby w D1–D2 = mniej monet na nasiona = wolniejsza Mądrość). Strażnik tempa #48 bez naruszeń we wszystkich przebiegach.
- Po tygodniu w szufladzie zostaje cel: rozsądny ma w zasięgu stolik, oczko wodne i pergolę (1740 monet) — ujście na tydzień 2.

## 10. Testy i dowody

- .NET offline (`Tools/Tempo/run-offline.sh`): `CoreDecorTests` 21, `CoreDecorSimulationTests` 7 — PASS.
- Unity EditMode: `CoreDecorUnityTests` (sprite'y = katalog, siatka = `GardenLayoutData`, `NativeGarden` + zadanie „decor”, widok, układ sceny) + `CoreSaveTests` (schema 7).
- Unity PlayMode: `T26DecorIntegrationTests` (scena: zakup przez API, cienie przy podstawie, kolejność wg Y, anulowanie bez kosztu, cofnięcie, ponowne wczytanie = ten sam wygląd; kadry `Docs/Evidence/T26/*.png`).
- Wyniki przebiegów Unity: `Docs/Evidence/T26/` i raport `/workspace/koordynacja/review/CLAUDE_A_NOC.md`.

## 11. Pytania do Kacpra (tak/nie)

1. „Urządź” od stopnia 2 (dzień 1, po pierwszej pętli) z 4 prostymi ozdobami za 90 monet, a duże ozdoby od stopnia 6 (po dworku) — tak?
2. Ceny 10–900 monet, katalog 23 ozdób za 3400 monet (stopnie 2–9) — przyjmujemy jako bazę do strojenia?
3. Kłódka z progiem najwyżej 2 stopnie przed odblokowaniem (dalsze ozdoby niewidoczne) — tak?
4. Cofnięty zakup oddaje całą cenę, ale tylko do zamknięcia szuflady — tak?
5. Prezenty Haliny (konewka, donica, latarenka, karmnik) trafiają do schowka „Urządź” jako ozdoby za 0 monet — tak?
6. Zadanie fabuły „Postaw 2 ozdoby w ogrodzie” liczy ozdoby stojące teraz w ogrodzie (schowane się nie liczą) — tak?

## 12. Co zostało

- **Szuflada „Urządź” w doku (UI)** — Codex 1 wg §7 i wzorców T26 (render, checklista, `LayoutValidator`, `compare-*.png`, ocena Gemini).
- Integracja z W1/W2 (mapa v3) — przez kontrakt §6, po przyjęciu scen.
- Z JS (`placement.js`, `decorCollections.js`) poza 1.0: zapisane układy (do 4 aranżacji), kępy kwiatów z gatunków, okazy z Albumu, kolekcje ozdób.
