# T14 — panel straganu na placu targowym: specyfikacja wykonawcza

Wersja 2 · 17.10.2026 · Claude (konto B), gałąź `claude/stragan-ekonomia`, draft PR #58.
Źródło prawdy: ten plik. Kopia dla koordynacji: `/workspace/koordynacja/specs/T14-panel-straganu.md` (zastępuje szkic z 16.10).
Status liczb: decyzje Kacpra są oznaczone **[K]**, wartości z kodu **[KOD]**, pomiary z wzorca **[POMIAR]**, propozycje **[P]** (do akceptacji).

## 0. Skąd to wynika

| Źródło | Co z niego bierzemy |
|---|---|
| **[K] 16.10 22:36 pkt 3** | Stragan sprzedaje **wszystkim klientom**, nie tylko kupcom. Klik w stragan otwiera widok jak R04: stoisko ze sprzedawcą u góry, nasiona do kupienia na dole. |
| **[K] 16.10 22:39** | Stragan = **plac targowy**, osobne duże miejsce na mapie, jedno z pierwszych odblokowań: tabliczka z kłódką od startu, odblokowanie w samouczku. |
| **[K] 16.10 23:40 pkt 1–8** | Kolejka 2 osoby (dom L1) / 4 (dworek), klient co 20 min, partia do 10 szt. i 60 monet, obsługa automatyczna (1). Rezerwa „nie sprzedawaj” w panelu T14 dla bukietów i dowolnego plonu (2). Plac 10 monet, stopień 1, tabliczka od startu, pierwszy cel (3). Plac nie liczy się do limitu 3 miejsc/tydzień (4). Odkrycia gatunków najwyżej 2 naraz, spójne z „max 2 gatunki naraz” (6). Krok samouczka „odblokuj plac za 10 monet” przed sprzedażą Basi (7). |
| **[K] 22:36 pkt 4–7** | Stałe do utrzymania: limit miejsc 48 h / 3 na tydzień, start 12 monet / 1+5 nasion / 24 wody, przeszkody 35/15/25, max 2 gatunki naraz. Panel ich **nie zmienia**. |
| Karta T14 (`PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`) | Transakcja wybranej partii, jawna cena i liczba, quest raz; bez cen 150/300; podstawowy stragan, nie cały bazar. Odbiór: posadź → podlej → zbierz → sprzedaj → reload co do monety; cancel i double-tap nie sprzedają drugi raz. |
| Wzorce T14 (`WZORCE_INDEX.md`) | R04 panel 4; JS `storybook-estate/after-stragan*.png`, `storybook-stall-house/after-stragan*.png` (+ pusty, 320, ciemny, duży tekst); A03 (`stall`, `w7-stall-l1…l3`, `stall-bunting`); koncepcja §12. Dodatkowo (zlecenie 17.10): `storybook-panels/after-nasiona.png` — siatka nasion. |
| Model w kodzie | `Docs/Plan/MODEL_STRAGANU.md` (kolejka, partie, plac, dworek, tempo miejsc, wywołania §9). |

**Nie bierzemy z wzorców:** cen 150/300 i liczb 17/10000/2 (D11), angielskich podpisów doku, twarzy roślin/owoców/kropli (D03), dziewczynki/awatara (D01/D02/D20), beczek przy straganie (Kacper 16.10 09:01 — dlatego nie `estate_stall.png` ani `w7-stall-l1` z beczkami), nowej twarzy Haliny (T13: portret jak R01).

## 1. Cel dla graczki

1. Widzi plac targowy na mapie od pierwszej minuty — zamknięty, z tabliczką „10 monet”. Samouczek prowadzi ją do otwarcia placu tuż przed pierwszą sprzedażą.
2. Po otwarciu klienci przychodzą sami (2, później 4 naraz). Każdy kupuje z jej koszyka jedną partię. Nie musi klikać każdej sprzedaży — ale widzi, kto czeka, co kupił i za ile.
3. Może zatrzymać plon dla siebie („Nie sprzedawaj”), np. kwiaty na bukiety. Plony na bieżącą prośbę Pani Haliny są odłożone automatycznie.
4. Na tym samym straganie kupuje nasiona od sprzedawczyni — siatka z ceną jak na R04, z jasnym stanem: stać / brakuje monet / zablokowane.

## 2. Stany placu i wejścia

| Stan placu **[KOD]** | Warunek | Dotyk placu na mapie | Dok „Sklep” | Szybki „Sprzedaj” w HUD |
|---|---|---|---|---|
| Zamknięty | `!GardenStallDemand.Open(save)` | Karta odblokowania: tabliczka z kłódką, „Plac targowy · 10 monet”, przycisk **„Otwórz plac”** (`NativeGarden.BuyMapUnlock("stragan")`); brak monet → „Brakuje N monet” | Panel w sekcji **Kup**; przełącznik „Sprzedaż” z kłódką i ceną placu | Komunikat `GardenStallDemand.ClosedText` („Stragan jest jeszcze zamknięty. Odblokuj plac targowy na mapie (10 monet).”) |
| Samouczek, krok `market` | `GardenTutorial.WaitsForMarket(save)` | Jak wyżej + podświetlenie tabliczki (strzałka pomocy T13) | Jak wyżej | Jak wyżej |
| Otwarty | `Open(save)` | Panel w sekcji **Sprzedaż** (gdy ktoś czeka albo koszyk niepusty), inaczej **Kup** | Panel w sekcji **Kup**, zakładka **Nasiona** | Obsługuje kolejkę od ręki (`NativeGarden.SellInventory`) |

Zamknięcie panelu: czerwone kółko „×” (cel ≥ 72 j. = 52 pt), dotyk przyciemnionego tła nad nagłówkiem, przeciągnięcie arkusza w dół ≥ 80 j., Android „wstecz”. Zamknięcie nigdy niczego nie kupuje ani nie sprzedaje; otwarta partia jest anulowana (`GardenStall.CancelPending`, plony zostają).

## 3. Układ (pomiar R04, kwadrant prawy dolny)

Jednostki: **j.** = jednostka Canvasu HUD (`CanvasScaler` 540×960, dopasowanie do szerokości — scena `MojOgrodekSprite`). Na telefonie 390 pt szerokości 1 pt = 1,385 j.; cel dotyku 52 pt = **72 j.**, tekst 16 pt = 22 j., tekst roboczy 18 pt = 25 j.

Pomiar R04 (768×1403 px, kwadrant 4) **[POMIAR]**: kapsuły HUD do y≈135 px (9,6% wys.); stoisko 155–585 px (30,6%); arkusz od 585 px; kafel 195×215 px (25% szerokości), odstęp ≈ 20 px; pasek ceny ≈ 26% wysokości kafla; „×” Ø≈70 px w prawym górnym rogu arkusza; dok od 1258 px (10,3%), arkusz przewija się pod dokiem.

| Element | Położenie i wymiar (540 j. szerokości) | Uwagi |
|---|---|---|
| Kapsuły HUD (istniejące) | bez zmian (T10) | monety odświeżają się na żywo przy zakupie/sprzedaży |
| Przyciemnienie świata | cały ekran pod panelem, czarny α 0,40 | dotyk = zamknij |
| **Nagłówek-stoisko** | od dołu kapsuł (≈ 96 j. od góry Safe Area), wys. **300 j.** (≈ 31% przy 960 j.) | tło: niebo/zieleń jak R04 (gradient #bfe3ee → #cfe8b8), stoisko na środku, sprzedawczyni za ladą |
| Stoisko | szer. ≤ 440 j., wyśrodkowane; lada przy dolnej krawędzi nagłówka | sprite **`w7-stall-l2`** (A03: pasiasta markiza krem/terakota, drewniana lada, **bez beczek**); docelowo W4 front, gdy będzie (PR #50 ma widok izometryczny `w4-stall-l1`) |
| Sprzedawczyni | za ladą, widoczna od pasa w górę, wys. ≈ 150 j. | **Pani Halina** z istniejącego sprite'a (`character_resident-halina.png`, portret R01) — **[P]**, alternatywa: Basia; bez nowej twarzy |
| Rekwizyty na ladzie | 2–3: koszyk z paczkami nasion, skrzynka | z A03 (`seed-chest`, kosze plonów), bez napisów i liczb na grafice |
| **Arkusz** | od 384 j. (zachodzi 12 j. na ladę) do dołu ekranu; margines boczny 12 j. | krem `#fffaf0`, rant piaskowy `#dcc296` 3 j., promień 24 j., cień miękki |
| „×” zamknij | Ø 72 j., środek na prawym górnym rogu arkusza (−8 j. do środka) | koralowa czerwień `#e4513a`, biały „×” |
| Przełącznik sekcji | pod górną krawędzią arkusza, wys. 72 j., dwie pigułki „Kup” · „Sprzedaż” | aktywna: zieleń `#68aa45` papier; „Sprzedaż” przy zamkniętym placu: kłódka + „10 monet” |
| Zakładki (sekcja Kup) | wys. 72 j., 3 pola: **Nasiona** · **Narzędzia** · **Dekoracje** | zablokowane: kłódka + podpis (§4.1) |
| Siatka (sekcja Kup) | 3 kolumny, kafel **150×168 j.**, odstęp 14 j., przewijanie pionowe (ScrollRect) | ScrollRect ma pierwszeństwo przed kamerą (biblia r.9.1) |
| Kafel | ikona (paczka nasion z rośliną, ≈ 62% wys.), pasek ceny (≈ 26% wys., papier cień `#f2e2c0`) | moneta + liczba (Baloo 2, ≥ 25 j.) albo „Za darmo” |
| Lista sprzedaży (sekcja Sprzedaż) | wiersze ≥ 96 j.: ikona plonu, nazwa + jakość, liczba, cena/szt., przełącznik **„Nie sprzedawaj”** | §5 |
| Dok (istniejący) | bez zmian, nad arkuszem | arkusz kończy się pod dokiem, ostatni rząd przewijalny ponad dok |

Kryteria układu: nic nie nachodzi na kapsuły HUD; „×” i przełącznik nie nachodzą na siebie; każdy cel ≥ 72 j.; arkusz nie zasłania lady w więcej niż 12 j.; przy 320 pt szerokości (540 j. nadal, mniejsza fizycznie) tekst nie jest ucinany — duży tekst (+25%) przechodzi na **2 kolumny** kafli (jak JS `after-stragan-duzy-tekst.png`).

## 4. Sekcja „Kup” (sprzedawczyni sprzedaje graczce)

### 4.1 Zakładki

| Zakładka | Stan | Treść |
|---|---|---|
| **Nasiona** | domyślna, otwarta | gatunki gruntowe z katalogu (`NativeGarden.SupportedGroundSpecies()`), kolejność katalogu |
| **Narzędzia** | zablokowana: **kłódka + „Wkrótce”** | brak systemu narzędzi w 1.0 — nie wymyślamy stopnia (D11). Dotyk: „Narzędzia pojawią się na straganie w dalszej części gry.” |
| **Dekoracje** | zablokowana: **kłódka + „Wkrótce”** | dekoracje to „Urządź” (T26). Gdy T26 dostanie stopień w katalogu odblokowań, podpis zmienia się na „Od stopnia N” z tego katalogu |

Zasada Hay Day (HAYDAY_ZASADY): system widoczny wcześniej jako zablokowany. Zakładka zablokowana jest klikalna (wyjaśnia warunek), nie jest ukryta.

### 4.2 Stany kafla nasion

| Stan | Warunek **[KOD]** | Wygląd | Dotyk |
|---|---|---|---|
| Do kupienia | gatunek odkryty (`unlockedSpecies`), da się go sadzić w gruncie, `coins ≥ seedPrice` | pełne kolory, cena z monetą; `seedPrice = 0` → „Za darmo” | mini-karta zakupu |
| Brak monet | odkryty, `coins < seedPrice` | kafel wygaszony 70%, cena czerwona `#e4513a` | „Brakuje N monet.” (N = cena − monety); bez oferty płatnej (biblia r.9.2) |
| Zablokowany | nieodkryty | kłódka + warunek: „Od stopnia N” albo „Jeszcze N zbiorów” (z `GardenProgressionRules.EffectiveSpecies`) | pełny tekst `NativeGarden.SpeciesUnlockHint` |
| W kolejce odkryć | warunek spełniony, ale gatunek jeszcze nieodkryty (`GardenProgressionRules.Eligible` ∧ ¬odkryty) — pojawia się dopiero z tempem odkryć T24 | klepsydra + „Wkrótce” | „Ten gatunek już czeka w kolejce odkryć · pojawi się za kilka minut.” |
| Szklarnia / Rosa / fabuła | `greenhouse`, `dewPrice > 0`, `storyOnly` | kłódka + „Szklarnia” / „Rosa” / „W opowieści” | tekst z `SpeciesUnlockHint` |
| **Nowość** (znaczek) | odkryty po starcie, jeszcze nigdy niezebrany; **najwyżej 2 kafle naraz** — dwa ostatnio odkryte (§4.4) | zielona wstążka „Nowość” w rogu | jak „Do kupienia” |

Liczba na pasku ceny to cena nasion z katalogu gry (`PlantRule.seedPrice` po `GardenEconomyModel.Apply`). Nigdy 150/300.

### 4.3 Mini-karta zakupu

Nazwa, grupa (Kwiat/Warzywo/Zioło), czas wzrostu „około 15 min” / „około 1,5 h”, plon „1–2 szt.”, „Klient płaci: N monet/szt.” (cena zwykłego plonu), w koszyku „Masz: N nasion”. Ilość **− / +** (domyślnie 1, najwięcej tyle, na ile stać, maks. 99). Przycisk **„Kup za N monet”** (albo „Weź za darmo”). Zakup = `NativeGarden.BuySeedsForSpecies` × ilość, sprawdzone z góry na całą kwotę (albo wszystko, albo nic). Po zakupie: monety lecą z kapsuły, kafel pokazuje „Masz: N”.

### 4.4 „Max 2 gatunki naraz”

Znaczenie ustalone 23:40 pkt 6: **w jednej chwili gra odkrywa najwyżej 2 nowe gatunki**; kolejne czekają w kolejce odkryć (reguła T24, `GardenProgressionRules.MaxSpeciesAtOnce = 2`, jeden z kolejki co 10 min — gałąź `claude/urzadz-t24`, osobne zadanie). Panel to pokazuje:
- znaczek „Nowość” ma **najwyżej 2 kafle** jednocześnie (dwa ostatnio odkryte, jeszcze niezebrane);
- gatunki czekające w kolejce mają stan „W kolejce odkryć” (bez ceny, bez zakupu);
- komunikat odkrycia w HUD wymienia najwyżej 2 nazwy.

Odrzucone odczytanie ze szkicu 16.10 („przy próbie kupna trzeciego gatunku komunikat i podświetlenie aktywnych”): blokowałoby obsadzenie 6 rabat różnymi gatunkami, czego nie ma w grze ani w planie, i nie zgadza się z wyjaśnieniem 23:40 pkt 6. Jeśli Kacper chce jednak limitu zakupu — pytanie 3 w §12.

## 5. Sekcja „Sprzedaż” (klienci kupują od graczki)

### 5.1 Kolejka klientów **[K] 23:40 pkt 1**

- Nagłówek: **„W kolejce: N”** (`GardenStallDemand.QueueText`), obok N sylwetek klientów (istniejące portrety sąsiadów/neutralna ilustracja z JS `after-stragan.png`, bez imion w 1.0) i M pustych miejsc (M = `Places − Buyers`).
- Pod spodem: „Miejsca przy straganie: 2” (dom L1) / „4” (Bielony Dworek) i, gdy kolejka niepełna, **„Następny klient za ok. N min”** (`NextBuyerMinutes`).
- Opis zasady jednym zdaniem: „Każdy klient kupi jedną partię z koszyka: do 10 sztuk i 60 monet.” (liczby z `GardenStallTuning.Default`).

### 5.2 Sprzedaż każdemu klientowi

| Kto sprzedaje | Kiedy | Wywołanie **[KOD]** |
|---|---|---|
| Gra sama | co 2 s, poza samouczkiem i poza otwartą partią w panelu | `NativeGarden.ServeStallQueue` → `GardenStallDemand.ServeQueue` |
| Graczka: **„Obsłuż kolejkę”** | od ręki (ten sam efekt co szybki „Sprzedaj”) | `NativeGarden.SellInventory` |
| Graczka: **„Sprzedaj partię”** przy wierszu | gdy ktoś czeka; wybór liczby 1…min(10, tyle ile klient weźmie za 60 monet) | `GardenStallDemand.OpenLot` → podgląd „Ilość: N · Kwota: M monet” → **„Sprzedaj”** `ConfirmLot` / **„Anuluj”** `GardenStall.CancelPending` |

Każdy klient kupuje **najcenniejszą** dostępną partię (jeden gatunek i jakość, do 10 szt. i 60 monet; jedną sztukę droższą od budżetu i tak weźmie). Cena = cennik × jakość, bez premii i targowania (premia i życzenia klientów `stall.js` — po 1.0). Offline klienci dochodzą tylko do pełnej kolejki; po powrocie kolejka czeka, dochodu offline nie ma. Każda sprzedaż zapisuje „sell” do fabuły (rozdział 2) raz.

Podwójny dotyk „Sprzedaj” przy partii nie sprzedaje drugi raz (paragon `operationId`, `GardenStall.ConfirmPending` → „Ta sprzedaż jest już policzona.”). Anulowanie zostawia plony i monety bez zmian.

### 5.3 Rezerwa „Nie sprzedawaj” **[K] 23:40 pkt 2**

- Przełącznik przy każdym gatunku w koszyku (kwiaty, warzywa, zioła — dowolny plon). Włączony: **żaden klient go nie kupi** — ani automatyczna obsługa, ani „Obsłuż kolejkę”, ani „Sprzedaj partię” (ta ostatnia prosi o zdjęcie rezerwy: „Ten plon jest odłożony. Wyłącz „Nie sprzedawaj”, aby go sprzedać.”).
- Zapis: `GardenStallSave.keep` — lista identyfikatorów gatunków (schema 6 bez zmian; brak pola = pusta lista). Przetrwa restart i reload.
- Zastosowanie: kwiaty na bukiety (Pracownia, `GardenBouquets`), plon na zadanie, plon „do kolekcji”. Bukiety same nie trafiają do kolejki klientów (sprzedaje je Pracownia).
- **Odłożone dla Pani Haliny** (automatyczne, bez przełącznika): najtańsze sztuki gatunku z bieżącej prośby Haliny w liczbie z prośby. Wiersz pokazuje „Dla Pani Haliny: 3”.
- Rezerwa nie dotyka nasion — nasion klienci i tak nie kupują.

### 5.4 Wiersz koszyka

„Róża · zwykła · 7 szt. · 16 monet/szt.” + przełącznik „Nie sprzedawaj” + przycisk „Sprzedaj partię” (gdy ktoś czeka i plon nie jest odłożony). Partie różnej jakości tego samego gatunku: osobne wiersze (jakość ma inną cenę), przełącznik działa na cały gatunek.

### 5.5 Ostatnie sprzedaże

Do 3 ostatnich sprzedaży z tej sesji: „Klient kupił 10 tulipanów za 50 monet”. (Sesyjne, bez nowego pola zapisu; paragony partii z panelu są w `GardenStallSave.receipts`.)

### 5.6 Puste stany

| Sytuacja | Tekst |
|---|---|
| Koszyk pusty | „Koszyk jest pusty. Zbierz dojrzałe plony — klienci kupią je sami.” |
| Wszystko odłożone | „Wszystko w koszyku jest odłożone. Klienci poczekają.” |
| Nikt nie czeka | „W kolejce nie ma teraz klienta. Następny przyjdzie za ok. N min.” |
| Plac zamknięty | karta z kłódką: „Plac targowy · 10 monet” + „Otwórz plac” |

## 6. Samouczek (T13 + T14) **[K] 23:40 pkt 7**

Kolejność: posadź → podlej → zbierz → **otwórz plac targowy (10 monet)** → sprzedaj Basi. Kod: `GardenTutorial` krok `market` w etapie „Sprzedaj” (licznik dalej „Krok 4 z 4”).
- Po zbiorze prezentu: gdy plac zamknięty i graczkę stać → krok `market` („Sąsiadka chce kupić Twój pierwszy plon. Otwórz plac targowy za 10 monet — dotknij tabliczki z kłódką.”); po zakupie (`NativeGarden.BuyMapUnlock`) → `NotifyMarketOpened` → krok `sell`, Basia czeka z ofertą.
- Plac już otwarty → od razu `sell`.
- **Graczki nie stać** (wydała monety na nasiona) → `SettleMarket` przechodzi do `sell` (Basia kupuje przy furtce), plac zostaje pierwszym celem Haliny po samouczku. Samouczek nigdy nie utyka.
- Start #55 (12 monet): po placu zostają 2 monety, sprzedaż Basi daje 2 → 4. Stokrotka kosztuje 0, więc nie ma softlocka.
- Plac kupiony w samouczku **nie** zaczyna przerwy 48 h i nie liczy się do 3 miejsc w tygodniu (`GardenMapUnlocks.Paced`).
- Sprzedaż Basi to jej własna oferta (`GardenStall.PrepareTutorialOffer`), nie klient z kolejki; automatyczna obsługa kolejki rusza po samouczku.

## 7. Teksty (dokładne, PL)

| Klucz | Tekst |
|---|---|
| tytuł panelu | „Plac targowy” |
| sekcje | „Kup” · „Sprzedaż” |
| zakładki | „Nasiona” · „Narzędzia” · „Dekoracje” |
| kłódka zakładki | „Wkrótce” |
| kafel: darmowy | „Za darmo” |
| kafel: brak monet | „Brakuje N monet.” (odmiana: 1 monety, 2–4 monet… jak `GardenMapUnlocks.Status`) |
| kafel: zablokowany | „Od stopnia N” / „Jeszcze N zbiorów” |
| kafel: kolejka odkryć | „Wkrótce” |
| znaczek | „Nowość” |
| zakup | „Kup za N monet” / „Weź za darmo” |
| kolejka | „W kolejce: N” · „Następny klient za ok. N min” · „Miejsca przy straganie: N” |
| zasada | „Każdy klient kupi jedną partię z koszyka: do 10 sztuk i 60 monet.” |
| rezerwa | „Nie sprzedawaj” · „Dla Pani Haliny: N” |
| przyciski | „Obsłuż kolejkę” · „Sprzedaj partię” · „Sprzedaj” · „Anuluj” · „Otwórz plac” |
| plac zamknięty | „Plac targowy · 10 monet” · `GardenStallDemand.ClosedText` |

Liczby i odmiany liczebników generuje kod (`GardenTutorial.CoinPhrase`, `GardenStall.PieceAccusative`), nie grafika.

## 8. Dane i wywołania

| Wywołanie / pole | Do czego |
|---|---|
| `GardenStallPanelModel.Build(save, rules, nowMs, …)` | migawka panelu: sekcje, zakładki, kafle ze stanami, kolejka, wiersze koszyka, rezerwy — czysta logika, testy offline |
| `GardenStallDemand.Open/Buyers/Places/NextBuyerMinutes/QueueText` | kolejka i stan placu |
| `GardenStallDemand.ServeQueue` / `NativeGarden.SellInventory` / `ServeStallQueue` | sprzedaż każdemu klientowi |
| `GardenStallDemand.OpenLot/ConfirmLot`, `GardenStall.CancelPending` | partia z panelu |
| `GardenStallDemand.IsKept/SetKept`, pole `GardenStallSave.keep` | rezerwa „Nie sprzedawaj” |
| `NativeGarden.BuySeedsForSpecies`, `SupportedGroundSpecies`, `SpeciesUnlockHint` | zakup nasion i stany kafli |
| `NativeGarden.BuyMapUnlock("stragan")`, `GardenTutorial.WaitsForMarket/NotifyMarketOpened/SettleMarket` | otwarcie placu, samouczek |
| `GardenMapUnlocks.Paced(id)` | plac poza tempem miejsc |

Zapis: jedno nowe pole `stall.keep` (lista), schema 6 bez zmian, starszy zapis = brak rezerw.

## 9. Ruch i dźwięk

Arkusz wjeżdża od dołu 220 ms (ease-out), zamknięcie 160 ms; „Mniej ruchu” = bez przesuwu, samo pojawienie. Sprzedawczyni: oddech/kiwnięcie co 3–4 s (Animator istniejącej postaci, jeśli jest; inaczej statyczna). Monety przy sprzedaży lecą do kapsuły (istniejący `CoinFlight`). Dźwięki z T12: otwarcie/zamknięcie (`open.mp3`, `close.mp3`), monety przy sprzedaży. Żadnego migotania „kup teraz”.

## 10. Dostępność

Tekst ≥ 22 j. (16 pt), roboczy 25 j.; kontrast ≥ 4,5:1 (tusz `#55321b` na kremie); cele ≥ 72 j.; duży tekst +25%: siatka 2 kolumny, wiersze koszyka zawijają tekst; kolory nie są jedynym nośnikiem stanu (kłódka, klepsydra, słowo „Brakuje”); etykiety dostępności po polsku (np. „Róża, nasiona, 35 monet, brakuje 5 monet”).

## 11. Kryteria odbioru

**Logika (testy EditMode, w tym PR):**
1. Stany kafla: do kupienia / brak monet / zablokowany / w kolejce odkryć / szklarnia; „Nowość” najwyżej na 2 kaflach.
2. Zakładki Narzędzia i Dekoracje zablokowane z kłódką i podpisem; Nasiona domyślne.
3. Otwarcie i zamknięcie panelu; zamknięcie anuluje otwartą partię bez zmiany monet i koszyka.
4. Sprzedaż każdemu klientowi: 2 klientów = 2 partie; dworek = 4; „Obsłuż kolejkę” = `SellInventory`.
5. Rezerwa: odłożony gatunek nie znika w automatycznej obsłudze ani w „Obsłuż kolejkę”; „Sprzedaj partię” go odrzuca; rezerwa przetrwa zapis; prośba Haliny odłożona automatycznie.
6. Plac zamknięty: sekcja Sprzedaż z kłódką i ceną; „Otwórz plac” kupuje plac za 10 monet; samouczek przechodzi z `market` do `sell`.
7. Zakup nasion z mini-karty: wszystko albo nic; brak monet nic nie zmienia.
8. Cancel i double-tap partii nie sprzedają drugi raz; reload co do monety.

**Obraz (Codex, karta wizualna; LayoutValidator obowiązkowy dla T14):** render kadru 1080×2340 i tablet obok R04 (`compare-t14-*.png`): nagłówek ≈ 31% wys. (±3 pp), 3 kolumny kafli, „×” w rogu arkusza, brak nachodzenia na HUD i dok, cienie kafli, paleta krem/drewno/terakota, kontur nowych grafik `#5c3d2e`, bez beczek, bez cen 150/300, bez angielskich napisów. Ocena Gemini ≥ 8/10 (koordynator). Wizualne PR scala Kacper.

## 12. Pytania do Kacpra (tak/nie)

1. Za ladą stoi **Pani Halina** (istniejący sprite i portret R01) — tak? (alternatywa: Basia albo sprzedawczyni bez twarzy na zbliżeniu)
2. Zakładki „Narzędzia” i „Dekoracje” pokazujemy od startu jako zablokowane „Wkrótce” (bez stopnia, dopóki systemy nie mają liczb) — tak?
3. „Max 2 gatunki naraz” = najwyżej 2 nowe gatunki w jednej chwili (tempo odkryć) i najwyżej 2 znaczki „Nowość” w panelu — tak? (nie limit zakupu trzeciego gatunku)
4. „Nie sprzedawaj” działa na cały gatunek (wszystkie jakości) — tak? (alternatywa: „zostaw N sztuk”)

## 13. Podział pracy

| Kto | Co |
|---|---|
| Claude (#58, ta gałąź) | logika: kolejka, rezerwa, plac w samouczku, model panelu; panel v1 w uGUI budowany kodem (jak `GardenTutorialView`), bez zmian sceny i prefabów; testy EditMode |
| Codex 1 (Editor) | grafika nagłówka (front straganu bez beczek, W4), podpięcie sprite'ów do panelu, dotyk placu na mapie W2, render i `compare-*.png`, LayoutValidator |
| Koordynator | ocena Gemini, decyzje z §12, kolejka PR |
