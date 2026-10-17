# Model odblokowań i ekspansji mapy (16.10.2026)

Ten dokument opisuje, **co na mapie jest zablokowane, kiedy to widać, ile kosztuje i co się dzieje po zakupie**. Kod: `Assets/Scripts/GardenMapUnlocks.cs` (katalog, reguły, zakup, zapis). Baza: model ekonomii T24 (`Docs/Plan/MODEL_EKONOMII.md`, PR #48). Wyniki symulacji: `Docs/Tests/SYMULACJA_ODBLOKOWANIA.md`. Format danych dla planu W2: `Docs/Plan/API_ODBLOKOWAN_W2.md` i `Docs/Plan/odblokowania-w2.json`.

Oznaczenia statusu liczb (jak w MODEL_EKONOMII):

- **plan** — liczba z `PLAN_PRODUKCJI` (biblia r.3.3, r.5, tabele `GENERATED:BUILDINGS`) albo arch §2/§8; dla domu, szklarni i parcel zgodna z kanonicznym JS (`house.js`, `greenhouse.js`, `land.js` @ `ef5bec0`);
- **T24** — próg z modelu ekonomii (#48), przyjętego 16.10 13:14 jako baza do strojenia;
- **W2 r7** — propozycja planu W2 r7 (`review/w2-plan/PLAN-r7.json`), oznaczona tam jako „propozycja do zatwierdzenia”;
- **założenie** — moja propozycja, do decyzji Kacpra (pytania na końcu).

## 1. Zasada

Hay Day pokazuje każdy nowy system **wcześniej** jako zablokowany albo zepsuty obiekt na mapie z podpisem „od poziomu X” (`HAYDAY_ZASADY.md` 32; stragan od 7, przystań od 17, chlewik widoczny na 7 z blokadą do 10). Przeszkody i niedostępne działki są przyszłymi celami (12). Limit pól rośnie z poziomem (35). Kacper 16.10 13:19: trawa ma być wypełniona ścieżkami i miejscami do odblokowania — działki, rozszerzenia, działki pod przyszłe budynki z tabliczką poziomu albo kłódką.

U nas oznacza to jedną regułę w kodzie: **każdy wpis katalogu ma stan, a stan wynika z zapisu gry, stopnia Mądrości i tego, co dana wersja gry umie**. Scena (W2, Codex) tylko rysuje stan i tabliczkę. Zakup zawsze przechodzi przez jedną funkcję z jedną kontrolą monet i jednym zapisem.

## 2. Stany

| Stan | Kiedy | Co widać (tabliczka) | Dotyk |
|---|---|---|---|
| `Hidden` — ukryte | poprzednik w łańcuchu nie jest kupiony albo stopień < `revealLevel` | nic (trawa / poprzedni obiekt) | — |
| `Locked` — zablokowane | widać, ale stopień (albo rozdział fabuły) jeszcze nie wystarcza | „Od stopnia 5” (pary: „2 grządki · od stopnia 4”) | opis warunku |
| `Soon` — zapowiedź | warunki spełnione, ale tej wersji brakuje systemu, materiałów albo wpis jest po premierze | „Wkrótce” | opis, **bez aktywnego zakupu** (biblia r.27: „aktywnego przycisku do niedokończonej funkcji” nie ma) |
| `Buyable` — do kupienia | stopień, poprzednik i system są gotowe | cena, np. „420 monet” (pary: „2 grządki · 40”) | zakup; brak monet = komunikat „Brakuje N monet” |
| `Unlocked` — odblokowane | kupione (pary: liczba rabat w zapisie) | obiekt docelowy, bez tabliczki | normalna funkcja |

`Buyable` nie zależy od monet. Cena jest widoczna od chwili, gdy zakup jest dozwolony; brak monet to osobna informacja (`affordable`, `missingCoins`). Tak działa dziś `GardenExpansion` (próg stopnia → cena w komunikacie).

Kolejność sprawdzania: kupione → ukryte → zablokowane → zapowiedź → do kupienia. Dzięki temu działka W2 z poziomem 7 pokazuje „Od stopnia 7” do stopnia 6, a od stopnia 7 „Wkrótce”, dopóki system tej działki nie istnieje. To jest wzorzec Hay Day bez fałszywego przycisku.

## 3. Reguła „system pojawia się wcześniej jako zablokowany”

| Rodzaj obiektu | Widać od | Dlaczego |
|---|---|---|
| Działka/miejsce stojące na mapie (miejsce szklarni G08, 20 działek W2, bramy parcel, zagrody W2) | startu (`revealLevel` = 1) | fizycznie leżą na mapie W2; plan W2 r7 stawia tabliczki od startu; Kacper 13:19 |
| Kolejna para rabat | po kupieniu poprzedniej pary; pierwsza para od startu | arch §2: „na starcie widoczny tylko G09”, „nie pokazujemy dziewięciu cen kolejnych par naraz” |
| Kolejny poziom budynku (dom L2–L4, szklarnia L2–L3) | po kupieniu poprzedniego poziomu **i** 2 stopnie przed progiem | §32: wcześniej, ale nie wszystko naraz; dom L2 od stopnia 3, szklarnia L2 od 7 (założenie) |
| Parcela 3 i 4, miejsca za nimi | po kupieniu poprzedniej parceli | `land.js`: parcele kupuje się po kolei |

Wymóg testu: każdy wpis z progiem stopnia > 1 musi być widoczny jako `Locked` co najmniej jeden stopień wcześniej, niż da się go kupić (żadne „nagłe” pojawienie się w stanie do kupienia). Test: `CoreMapUnlockTests.EverySystemIsShownLockedBeforeItCanBeBought`.

**Jeden cel Haliny naraz** (`GardenMapUnlocks.NextGoal`, w grze `NativeGarden.MapGoal()`): arch §8 mówi „jeden widoczny bieżący cel” i „jedno miejsce dostaje pełne odsłonięcie, inne czekają”. Cel to najpierw coś do kupienia — nowa para, potem wpis z najniższym stopniem, potem kolejność katalogu (dlatego na stopniu 5 najpierw szklarnia, potem dom L2, jak w arch §8 dzień 3). Gdy nic nie jest do kupienia, celem jest najbliższa tabliczka „od stopnia”, którą ta wersja gry sprzeda (Halina zapowiada miejsce przed odsłonięciem). „Wkrótce” nie jest celem. Cel trzyma się, dopóki gracz go nie kupi — wyprzedza go tylko nowa para albo wpis z niższym stopniem. Pozostałe tabliczki zostają na mapie i da się je kupić dotykiem.

**Plac targowy (Kacper 16.10 22:39):** stragan nie jest już dostępny od startu — to wpis `stragan` (stopień 1, 10 monet, tabliczka od startu, w każdej wersji gry, pierwszy cel Haliny przed parą 7–8). Bez niego nie ma klientów (`GardenStallDemand.Open`). Poza tempem miejsc (runda 2, `7c6e164`): nie liczy się do 3 miejsc w 7 dniach i nie zaczyna przerwy 48 h (`GardenMapUnlocks.Paced`). Szczegóły: `MODEL_STRAGANU.md` §0.

**Tempo miejsc (16.10 wieczór, `MODEL_STRAGANU.md` §6):** w wersjach z zegarem (`Status/Describe/NextGoal(save, build, nowMs)`, `NativeGarden`) kolejne miejsce poza parami rabat da się kupić najwcześniej `PlaceGapHours` = 48 h po poprzednim i najwyżej `PlacesPerWeek` = 3 w dowolnych 7 dniach — w tygodniu 1 najwyżej 3 miejsca (aktywny gracz w planie W2 kupował 8, gracz 6–8 h dziennie przy samej przerwie 48 h — 4). W tym czasie tabliczka pokazuje „Za N h”.

Nowość dla tempa (arch §8 „Tempo”): chwila, w której Halina proponuje cel do kupienia, na który stać gracza — tak jak oferta pary w symulatorze. Kolejny cel Halina proponuje najwcześniej `GoalPauseMinutes` = 10 min gry po poprzedniej nowości (gatunku, parze, miejscu; awans się nie liczy) — dolna granica rytmu „jedna nowość co 10–15 min”. Bez tej przerwy gracz 30 min/dzień w planie 1.0 kupował szklarnię i dom L2 w tej samej minucie co odkrycie gatunków (4 nowości naraz, strażnik #48 dopuszcza 3). Samo pojawienie się tabliczki nie jest nowością (to stały element mapy), żeby nie łamać zasady „nie otwieramy kilku nowości naraz”.

## 4. Katalog (wersja 1)

Pełna tabela jest generowana z kodu do `odblokowania-w2.json`. Tu skrót z uzasadnieniem.

### 4.1 Pary rabat — działka 1 (rodzaj `para`, system `rabaty`)

| id | Rabaty | Stopień | Monety | Widać | Status |
|---|---|---:|---:|---|---|
| `para-08` | 7–8 | 1 | 40 | start | cena: plan r.3.3; stopień: T24 |
| `para-10` | 9–10 | 4 | 80 | po `para-08` | jw. |
| `para-12` | 11–12 | 10 | 120 | po `para-10` | jw. |
| `para-14` … `para-24` | 13–24 | 13, 15, 17, 19, 21, 23 | 160 … 360 | po poprzedniej | cena: plan; stopnie 13–23: T24 (wstępne, poza 1–10) |

Pole `w2` par wskazuje rabaty planu W2 r7: `A1+A2`, `R9+R10`, `R11+L1`, `L2+M1`, `U7-1+U7-2`, `U7-3+U7-4`, `U7-5+U7-6`, `V7-1+V7-2`; para 23–24 nie ma miejsca w r7 (propozycja przypisania, `API_ODBLOKOWAN_W2.md` §3).

Pary są jedynym rodzajem, którego stanu nie zapisujemy osobno: liczba rabat w zapisie (`plants.Length`) już mówi, ile par kupiono. Zakup pary dalej robi `GardenExpansion.Expand` (tworzy obiekty rabat w scenie). Cena i próg pary mają teraz jedno źródło: `GardenMapUnlocks.PairPrice` i `GardenEconomyModel.PlotPairLevel` — `GardenExpansion` z nich korzysta.

### 4.2 Budynki na działce (rodzaj `budynek`)

| id | Co | Stopień | Monety | Wymaga | Widać od | Wydanie | Status |
|---|---|---:|---:|---|---|---|---|
| `szklarnia-1` | Tunel foliowy, 4 grządki pod dachem | 5 | 420 | — | start (miejsce G08 / W2 `GH`) | 1.0 | plan + `greenhouse.js` |
| `szklarnia-2` | Drewniana szklarnia, 6 grządek | 9 | 950 | `szklarnia-1` | stopnia 7 | po premierze | plan (D09: 4→6→8 po premierze) |
| `szklarnia-3` | Oranżeria wiktoriańska, 8 grządek | 15 | 2400 | `szklarnia-2` | stopnia 13 | po premierze | plan |
| `dom-2` | Bielony Dworek z Gankiem (stragan 4 miejsca) | 5 | 400 | — | stopnia 3 | 1.0 | plan + `house.js` |
| `dom-3` | Dworkowa Posiadłość (6 miejsc) | 12 | 1500 | `dom-2` | stopnia 10 | po premierze | plan |
| `dom-4` | Rezydencja Ogrodowa (10 miejsc) | 20 | 4000 | `dom-3` | stopnia 18 | po premierze | plan |

Stragan **nie jest** zablokowany: w naszej grze pierwsza sprzedaż Basi jest w samouczku (biblia r.6, arch §8 dzień 1). Plan W2 r7 ma stragan „od poziomu 7” (wzór Hay Day) — to rozbieżność, patrz §8.

### 4.3 Parcele za bramami (rodzaj `parcela`, system `parcele`)

| id | Co | Stopień | Monety | Materiały | Wymaga | Wydanie | Status |
|---|---|---:|---:|---|---|---|---|
| `parcela-2` | Łąka sąsiadki (brama NE) | 8 | 900 | 3 deski, 2 kamienie, 1 sznurek | — | 1.0 | plan + `land.js` |
| `parcela-3` | Pole przy strumieniu (brama SE) | 13 | 2600 | 5 desek, 4 kamienie, 2 sznurki | `parcela-2` | po premierze | plan |
| `parcela-4` | Zagajnik za domem (brama NW) | 19 | 5500 | 8 desek, 6 kamieni, 3 sznurki | `parcela-3` | po premierze | plan |

Materiały w kanonicznym JS pochodzą z tablicy dostaw (`deliveryBoard.js`, jedna nagroda materiałowa naraz). W Unity nie ma ani materiałów, ani tablicy dostaw (Marek). **Dlatego parcela 2 jest dziś zapowiedzią, nawet w profilu „plan 1.0”** — to luka do decyzji (pytanie 5), nie błąd modelu. D09: parcele w 1.0 nie dodają rabat ponad 24.

### 4.4 Miejsca z biblii r.5 (rodzaj `miejsce`) — liczby „(zał.)” planu

`lowisko` (stopień 5, rozdział 3, koszt w T45 — 1.0), `pasieka` (12/5/800 + 4 deski, 2 sznurki; po parceli 2), `herbaciarnia` (16/7/1600 + 6 desek; zioła poza modelem), `polana` (20/9/2200 + 4 deski, 4 kamienie), `przystan` (24/10/3000 + 8 desek, 3 sznurki; po parceli 3), `mlyn` (30/11/4500 + 10 desek, 8 kamieni), `wzgorze` (35/12/6000 + 12 desek, 10 kamieni), `oranzeria` (45/14/9000 + 16 desek, 12 kamieni; po parceli 4 i szklarni L3). Wszystkie poza łowiskiem są po premierze (biblia r.5, D24). W tej wersji wszystkie są zapowiedzią.

### 4.5 Działki planu W2 r7 (rodzaj `dzialka`) — propozycja, niepotwierdzone

20 działek `X7-01` … `X7-20` z `PLAN-r7.json` (id w katalogu: `w2-X7-01` …). Systemy: rozszerzenie (4), pola (5), sad (5), warsztat materiałów (2), warsztat bukietów (2), targ (1), działka pod stodołę (1). Stopnie 7–16 i ceny 800–2750 (razem 34 000 monet) są **propozycją W2 r7**. Plan 1.0 żadnego z tych systemów nie obejmuje (pola ponad 24 = po premierze, D09; sad = po premierze; stodoła tylko jako zablokowana działka — Kacper 13:19). W modelu: wydanie „do decyzji”, więc w grze dziś i w „plan 1.0” są zablokowane do swojego stopnia, potem „Wkrótce”.

Zagrody W2 r7 z podpisem „wkrótce”: `w2-K` (kurnik), `w2-KR` (króliki), `w2-OW` (owce) — system `zwierzeta` (T31), stopień nieustalony → od startu „Wkrótce”.

## 5. Co daje zakup (efekt) i zapis

Zakup zmienia tylko dwie rzeczy, atomowo: `coins -= cena` i dopisanie wpisu do `save.map.bought` (`id`, czas, zapłacona kwota). Nic innego się nie zmienia, gdy zakup jest odrzucony. Efekty czytają inne systemy przez zapytania:

| Zapytanie | Wynik | Kto użyje |
|---|---|---|
| `HouseLevel(save)` | 1 + kupione `dom-k` | stragan: miejsca 2/4/6/10 (`StallSlots`), prestiż |
| `GreenhouseLevel(save)` | 0 + kupione `szklarnia-k` | szklarnia (T22): grządki 0/4/6/8 (`GreenhouseBeds`) |
| `LandLevel(save)` | 1 + kupione parcele | kamera, płot, miejsca za bramą |
| `IsUnlocked(save, id)` | tak/nie | scena W2: obiekt docelowy zamiast tabliczki |

**Zapis:** nowa domena `UnityGardenSave.map` (`GardenMapState`: `initialized`, `bought[]`) i nowe pole prośby Haliny `neighborOrders.restUntilMs` (§6). Schema **5 → 6**. Migracja: stary zapis dostaje pustą domenę (pary dalej wynikają z liczby rabat, nic nie znika). Starsza wersja gry odmówi wczytania zapisu 6 (jak dziś każdego nowszego zapisu) i go nie nadpisze — dzięki temu nie zgubi kupionych miejsc. Walidacja: unikalne, niepuste `id`, poprawny czas, kwota ≥ 0. Nieznane `id` (nowszy katalog) zostają w zapisie, jak nieznane plony.

**Co umie dana wersja gry** (`GardenMapBuild`):

| Profil | Gotowe systemy | Do czego |
|---|---|---|
| `Today` — gra dziś | rabaty | domyślny w `NativeGarden`; jedyny działający zakup to para (jak dotąd) |
| `Plan10` — plan 1.0 | rabaty, dom, szklarnia, parcele (bez materiałów), tylko wydanie 1.0 | symulacja zakupów, które plan zakłada w tygodniu 1 (arch §8: „dom L2 / szklarnia L1 w zasięgu przy aktywnej grze”) |
| `Plan10NoMaterials` — plan 1.0, parcela za monety | jak `Plan10`, parcela 2 za same monety | „co jeśli” do pytania 5 |
| `PlanW2` — plan 1.0 + działki W2 | jak `Plan10` + 20 działek W2 r7 | „co jeśli” planu W2 |
| `Full` — wszystko | wszystkie systemy, materiały i wydania | testy ścieżki zakupu i „co jeśli” pełnej mapy W2 |

Włączenie domu L2 albo szklarni L1 w prawdziwej grze to jedna zmiana profilu — ale dopiero, gdy ich systemy (sloty straganu, grządki szklarni) będą działać (pytanie 4).

## 6. Halina — prośby a monety (strojenie)

Źródło (`orders.js`) i dzisiejszy kod: jedna bezterminowa prośba, nagroda `round(cena × liczba × 1,6) + 2`, **nowa prośba natychmiast po oddaniu**. Przy sprzedaży całego koszyka Halina daje mało (235 z 3105 monet przychodu do D3 przy 90 min). Gdy sprzedaż jest ograniczona (kolejka klientek z #48), Halina staje się nieograniczonym ujściem po 1,6× ceny: 921 monet do D3, 54% przychodu. Sama zmiana sprzedaży więc nie zamyka luki monet.

Zmiana w tym PR: **po oddaniu prośby Halina odpoczywa `RestMinutes` = 45 minut** (zegar ścienny, czas offline się liczy — prośba czeka na gracza po powrocie). Nagroda za pojedynczą prośbę bez zmian (zgodność z JS, ceny planu). Wymiana prośby dalej jest darmowa, ale w czasie odpoczynku nie ma czego wymieniać. Uzasadnienie w planie: Halina „zleca proste cele dnia”, w dniach 1–3 „1 proste zadanie” (arch §8 „Kto daje zadania”), a Hay Day odnawia karty zamówień z czasem (`HAYDAY_ZASADY.md` 6). Status: **założenie sprawdzone symulacją** (`SYMULACJA_ODBLOKOWANIA.md` §4):

- W grze dziś (sprzedaż koszyka) Halina daje 2–7% przychodu przy każdej wartości 0–90 min — **nie jest źródłem nadmiaru monet**; źródłem jest sprzedaż całego koszyka po cenie katalogu.
- Przy ograniczonej sprzedaży (kolejka klientek) bez odpoczynku Halina daje 37–62% monet (do 158 próśb w tygodniu); z 45 min — 13–15% dla 90/135 min dziennie i 8% w 3-godzinnej sesji.
- 45 min = najdłuższa typowa sesja (rano, profil 135 min), więc w sesji ≤ 45 min po prośbie czekającej na start przychodzi najwyżej jedna nowa. Wartości 60–90 min różnią się tylko w sesjach dłuższych niż 45 min; krótsze dają drugą prośbę w tej samej sesji.
- Nagroda 1,6× ceny + 2 to tyle co klientka straganu (`stall.js`: 1,5–1,8×) — Halina płaci jak jedna klientka więcej, nie jak premia. Dlatego nagrody nie ruszamy.

Poprawka symulatora przy okazji: gracz robi prośbę Haliny (sadzi brakujący kwiat). Wcześniej zachłanny gracz utykał na prośbie, która mu się nie opłacała, i od D4 Halina stała do końca tygodnia — pomiar odpoczynku byłby fałszywy.

## 7. Związek z ekonomią T24

- Pary: ceny z planu i progi T24 bez zmian; model tylko je zbiera w jednym katalogu.
- Ceny budynków i parcel: z planu, **nie strojone**. W jednostkach modelu (3,3 monety = 1 D, a 1 D ≈ wartość 2 minut uprawy): dom L2 ≈ 121 D, szklarnia L1 ≈ 127 D, parcela 2 ≈ 273 D. Rozsądny gracz (90 min/dzień) zostaje w modelu T24 z ok. 550 monetami dziennie po kosztach nasion (1766 − 120 w 3 dni), więc dom L2 i szklarnia L1 (820) to razem ok. 1,5 dnia gry.
- Monety „bez celu”: symulacja liczy saldo ponad koszt wszystkich zakupów, które gracz może teraz kupić albo widzi na tabliczce w zasięgu 2 stopni. To miara „tonięcia w monetach”. Wynik (rozsądny gracz, D7): gra dziś 4954, plan 1.0 4134, plan 1.0 z parcelą za monety 3234, plan 1.0 + działki W2 0 (`SYMULACJA_ODBLOKOWANIA.md` §3). Plan 1.0 ma za mało celów na tydzień 1, a działki W2 r7 wchłaniają nadmiar — aktywny gracz kupuje 6 z 20 działek w tygodniu.
- Strażnik tempa z #48 (`CoreTempoTests`) zostaje bez zmian i przechodzi; ten sam strażnik sprawdza też przebiegi z zakupami we wszystkich profilach wersji (`CoreMapUnlockSimulationTests.TempoGuardHoldsWithPurchases`).

## 8. Rozbieżności plan ↔ W2 r7 ↔ kod (do wglądu)

| Temat | Plan | W2 r7 | Kod / model | Uwaga |
|---|---|---|---|---|
| Stragan | od startu; sprzedaż Basi w samouczku | „S” zablokowany „od poziomu 7” | od startu | wzór Hay Day (stragan lvl 7) nie pasuje do naszego samouczka; „targ” `X7-11` (stopień 7) może przejąć rolę zapowiedzi targu |
| Rabaty na mapie | 6 na start, 9 par do 24 | 22 rabaty jako obiekty startowe | 6 + pary | W2 powinien rysować rabaty 7–22 jako zablokowane miejsca par; w W2 r7 brakuje miejsca na parę 23–24 |
| Działki X7 | brak w planie 1.0 | 20 działek, stopnie 7–16, 34 000 monet | wpisy „do decyzji”, „Wkrótce” od stopnia | zakres i ceny do decyzji Kacpra |
| Parcele | 900/2600/5500 + materiały | brak (bramy) | jak plan; materiały bez źródła | tablica dostaw/Marek nie istnieje w Unity |
| Stodoła | Kacper: tylko zablokowana działka | `X7-12` stopień 8, 2350 | wpis „do decyzji”, nigdy budynek w tym PR | zgodne z decyzją 13:19 |
| Szklarnia | stopień 5, 420 | `GH` „wg zatwierdzonej karty” | `szklarnia-1`, stopień 5, 420 | W2 może brać stopień i cenę z katalogu |
| Zwierzęta | T31 (F3) | K/KR/OW „wkrótce” | „Wkrótce” bez stopnia | |
| Halina | prośby bez kary (orders.js), „cele dnia” | — | odpoczynek 45 min po oddaniu | zmiana względem JS — założenie sprawdzone symulacją (§6) |
| Mapa w dniu 1 | arch §8 dzień 1: „nie otwieramy mapy wszystkich przyszłych systemów”, widać „dwa bliskie miejsca rozwoju” | tabliczki od startu | 22 tabliczki „od stopnia” + 3 „Wkrótce” od startu | Kacper 13:19 (trawa pełna miejsc do odblokowania) jest nowszy i ma pierwszeństwo; Halina pokazuje jeden cel naraz, więc prowadzenie zostaje proste |
| Rabaty 7–24 w W2 | pary po 2 | grupy R9–R11 i L1/L2/M1 po 3 rabaty, 22 rabaty | para 11–12 = R11 + L1 (dwie grupy) | propozycja do r8: układ w parach + miejsce na parę 23–24 |
| Działki W2 w tygodniu 1 | tydzień 1: „1–2 pary, dom L2 / szklarnia L1 w zasięgu” | 8 działek do stopnia 11 | aktywny gracz kupuje 6 działek w tygodniu (jeśli są do kupienia) | jeśli działki dostaną systemy, za dużo nowości w tygodniu 1 |
| Fabuła i stragan | rozdział 2 liczy sprzedaż (`sell`) | — | **dopięte 16.10 wieczór:** `NativeGarden.ConfirmStallOffer` (potwierdzenie partii, `GardenStallDemand.ConfirmLot`) zapisuje `sell` jak „Sprzedaj” (`Docs/Plan/MODEL_STRAGANU.md` §7) | test Unity `CoreStallStoryTests` |

## 9. Pytania do Kacpra (tak/nie)

1. Czy przyjmujemy stany zablokowane → wkrótce → do kupienia → odblokowane i regułę „tabliczka co najmniej stopień wcześniej”?
2. Czy Halina pokazuje jeden cel rozwoju naraz (nowa para ma pierwszeństwo, potem najstarszy cel), a kolejny najwcześniej 10 min po poprzedniej nowości?
3. Czy Halina odpoczywa 45 min po każdej oddanej prośbie (czas offline się liczy), z nagrodą bez zmian?
4. Czy dom L2 i szklarnia L1 mają być do kupienia w grze dopiero wtedy, gdy ich systemy (miejsca straganu, grządki szklarni) działają? (dziś: „Wkrótce”)
5. Czy parcela 2 może w 1.0 kosztować same monety (900), dopóki nie ma tablicy dostaw? (symulacja: rozsądny gracz kupuje ją w D5, aktywny w D4)
6. Czy 20 działek W2 r7 zostaje w 1.0 zapowiedzią „Wkrótce” (bez zakupu)? Jeśli mają być do kupienia — czy podnieść ich stopnie, bo aktywny gracz kupuje 6 z nich w tygodniu 1?
7. Czy nadmiar monet w grze dziś stroimy po stronie straganu (miejsca, klientki, dom L2 = 4 miejsca), a nie przez Halinę?
8. Czy stragan zostaje od startu (samouczek), a zapowiedzią „od stopnia 7” jest targ `X7-11`?
9. Czy w W2 r8 układamy rabaty 7–24 w pary i dodajemy miejsce na parę 23–24?
