# Kontrakt logiki gry — niezmienniki rdzenia (16.10.2026)

Stan kodu: gałąź `claude/testy-rdzenia` od `grok/t15-zapis` @ `2d413f7` (stos T08–T15 bez T07).
Plan główny: `/workspace/moj-ogrodek/PLAN_PRODUKCJI/` (dalej „biblia” = `02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md`, „decyzje” = `01_DECYZJE_I_AKTUALIZACJE.md`).
Kopia w repo `Docs/Plan/PLAN_PRODUKCJI/` jest w części nowsza (decyzje 14.10 19:30 i 15.10 11:12, dok 5 wejść, T52/T53). Architektura: `koordynacja/architektura/ARCHITEKTURA_GRY.md` §8 (dalej „arch §8”).

Ten dokument opisuje, co kod **robi dziś** i co **musi pozostać prawdą** po każdej zmianie (w tym przy rozbiciu `NativeGarden`). Każdy niezmiennik ma odnośnik do kodu i do planu. Testy, które go pilnują, są w `Assets/Tests/EditMode/Core/` (kolumna „Test”). Balansu ani decyzji tu nie zmieniam — sprzeczności są na końcu jako pytania.

Oznaczenia: **[K]** stan kodu, **[P]** wymóg planu, **[=]** kod zgodny z planem, **[≠]** rozbieżność (pytanie w sekcji 3).

## 0. Dane źródłowe — jedno źródło liczb

| Niezmiennik | Kod | Plan | Test |
|---|---|---|---|
| Katalog 66 gatunków: ceny nasion, czas wzrostu, plon, cena plonu, zakres wilgotności, `dryRate`, `tolerance`, rodzina, warunki odblokowania są identyczne w `rosliny.csv` (plan), `Assets/Data/GardenRulesSource.json` i `GardenProgressionSourceData.Species`. Sprawdzone 16.10: 0 różnic. | `Assets/Data/GardenRulesSource.json`; `GardenProgressionSourceData.cs:109-176` | biblia r.3.2; `dane/rosliny.csv` | `CoreDataContractTests` |
| Katalog sceny (`GardenSpeciesCatalog.asset`, 52 wpisy z grafiką) ma te same reguły co JSON (0 różnic). To on jest używany w grze (`NativeGarden.RuleForSpecies`). | `NativeGarden.cs:426`; `GardenSpeciesCatalog.cs:16` | biblia r.3.2 („port musi przenieść pola z JSON”) | `CoreDataContractTests` |
| 100 progów Mądrości identycznych z `dane/madrosc-1-100.csv` (0 różnic), rosnących ściśle. | `GardenProgressionSourceData.cs:7-108` | biblia r.3.3; D08 | `CoreDataContractTests`, `CoreProgressionTests` |
| 30 gatunków gruntowych (`supportedGround`), wszystkie mają grafikę w katalogu sceny. | `GardenProgressionSourceData.cs:110-139`; `NativeGarden.cs:489` | D07 (1.0 = 22 gatunki — patrz pytanie P13) | `CoreDataContractTests` |

## 1. Niezmienniki

### 1.1 Start nowego profilu

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| S1 | Nowy profil: 120 monet, 24 wody, Mądrość 0 pkt (poziom 1), schema 5. [=] | `NativeGarden.cs:12` (inicjalizatory), scena `MojOgrodekSprite.unity` (`state.coins: 120`) | biblia r.3.1; arch §8 „Start profilu” |
| S2 | Start = **6 pustych rabat + prezentowa stokrotka** (~25 s). [≠] Kod: brak pliku zapisu → stan z sceny (6 **obsadzonych** rabat: róża, stokrotka, słonecznik gotowe, lawenda, bratek, tulipan 68%) + `BeginNewProfile`. `GardenTutorial.PrepareEmptyStart` istnieje, ale nie jest wołane w grze (tylko test T13). | `NativeGarden.cs:99-101,124-129`; `GardenTutorial.cs:156-177` | decyzje 15.10 11:12; karta T13; Kacper 15.10 23:14 p.5 → **P1** |
| S3 | Na starcie odkryte gatunki: kod daje róża, stokrotka, słonecznik, lawenda, bratek, tulipan (+ rzodkiewka przy pierwszym `Advance`, bo próg 0). [≠] Plan: od razu tylko stokrotka i rzodkiewka, tulipan po 3 zbiorach, bratek 20, róża 50, słonecznik 60, lawenda 105. | `NativeGarden.cs:429`; `GardenProgressionRules.cs:66,77` | arch §8 „Rośliny na start”; `rosliny.csv` → **P2** |
| S4 | Prezentowa stokrotka rośnie `GiftGrowMinutes = 0,42 min` (25,2 s); zwykła stokrotka 15 min. Prezent można odebrać tylko raz (`giftUsed`), tylko na rabacie prezentowej i tylko w kroku `welcome/plant`. [=] | `GardenCultivationRules.cs:25,113`; `GardenTutorial.cs:250-260` | biblia r.6; T13 |

### 1.2 Monety, nasiona, sklep

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| M1 | Monety nigdy < 0 i nigdy > `int.MaxValue`. Każde źródło sprawdza przepełnienie (`Reward`, `SellInventory`, stragan, bukiet, awans), każdy wydatek sprawdza saldo (`BuySeedsForSpecies`, sadzenie bez nasiona, rozbudowa). | `NativeGarden.cs:309,317,357,360`; `GardenStall.cs:129,169`; `GardenBouquets.cs:201`; `GardenProgressionRules.cs:81`; `GardenExpansion.cs:37` | biblia r.2.1 („animacja nie jest właścicielem pieniędzy”), r.3.1 |
| M2 | Zakup nasiona: pobiera dokładnie `seedPrice`, dodaje 1 nasiono; odmawia, gdy gatunek nieodkryty, brak grafiki, brak monet albo licznik nasion pełny. | `NativeGarden.cs:309`; `GardenSeedShop.cs:19-20` | biblia r.2.2 „Sadzenie” |
| M3 | Sadzenie na pustej rabacie: najpierw zużywa nasiono z koszyka; gdy go nie ma — pobiera `seedPrice` (stokrotka 0). Nowy `cycleId`, wilgotność 20, wzrost 0. +2 pkt Mądrości. | `NativeGarden.cs:314-322`; `GardenCropInventory.cs:232-239` | biblia r.2.2 „Sadzenie” |
| M4 | Nasion nie da się sprzedać (sprzedaż obejmuje tylko partie plonów). Brak obiegu „kup nasiono → sprzedaj” bez uprawy. | `NativeGarden.cs:357`; `GardenStall.cs:131,172` | biblia r.3.1 |
| M5 | Cena jednostki plonu = `max(1, floor(cena × jakość + 0,5))`, jakość weak/plain/fine/grand = 0,6/1/1,3/1,7. Ta sama funkcja liczy cenę w koszyku, na straganie i w samouczku. [=] | `GardenCultivationRules.cs:229-235`; `GardenCropInventory.cs:123`; `GardenStall.cs:69-73`; `GardenTutorial.cs:341` | biblia r.2.2 „Jakość”; r.3.1 („jeden kalkulator”) |
| M6 | „Sprzedaj” w koszyku (`SellInventory`) sprzedaje **wszystkie** partie znanych gatunków naraz, bez panelu. [≠] Panel partii (`GardenStall.OpenLot`) jest gotowy w T14, ale w grze używa go tylko sprzedaż z samouczka. | `NativeGarden.cs:357`; `GardenStall.cs:121-143` (brak wywołań w `Assets/Scripts`) | biblia r.2.2 „Stragan”, r.6; arch §8 „Stragan” → **P4** |
| M7 | Stragan (T14): jedna otwarta oferta naraz; potwierdzenie płaci raz (`receipts`), anulowanie nie płaci i nie zabiera plonu; podwójne potwierdzenie = duplikat bez wypłaty; nagroda samouczka tylko raz (`saleClaimed`). | `GardenStall.cs:95-207` | biblia r.2.2; karta T14 |

### 1.3 Uprawa, woda, zegar

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| U1 | Wzrost liczony z zapisanego zegara UTC krokami 5000 ms; nadrabianie max 72 h (reszta to `skippedMs`); cofnięty zegar = 0 kroków i nic się nie cofa; zegar > 7 dni w przyszłości = naprawa bez nagrody. | `GardenCultivationRules.cs:27-28,237-251`; `GardenCultivationClock.cs:68-134` | biblia r.2.2 „Wzrost”, r.17.2; D15 |
| U2 | Tempo wzrostu = `wet × temp × słońce`, gdzie wilgotność poza zakresem daje 0,5, daleko poza (±10) 0,15, przelanie (>100) 0,05. Dojrzała roślina (`growth = 1`) nie rośnie dalej i nie usycha. | `GardenCultivationRules.cs:92-116` | biblia r.2.2 „Wzrost” |
| U3 | Podlanie: +30 wilgotności, sufit 160; >100 = przelane, kolejne podlanie odrzucone do odsączenia/przeschnięcia. Pusta rabata nie przyjmuje wody. Podlewanie **nie zużywa** zasobu wody (`state.water` się nie zmienia). [≠ częściowo] | `GardenCultivationRules.cs:16-20,143-153`; `GardenActionCommit.cs:150-160` | biblia r.2.2 „Woda” (sufit 100 — przed decyzją 14.10 o przelewaniu); r.3.1 „woda jest zasobem” → **P5** |
| U4 | Odsączenie: tylko gdy wilgotność > `moistureMax`; ustawia `max − 5`, zeruje stres, +2 pkt Mądrości. | `NativeGarden.cs:199` | biblia r.2.2 „Woda” (darmowe odsączenie) |
| U5 | Zbiór tylko przy `growth ≥ 1` i aktywnym `cycleId`; jakość i ilość z deterministycznego RNG (`seed`, `cycleId`) — ten sam wynik po reloadzie. Roślina jednoroczna: rabata pusta; wieloletnia: zostaje z `growth = 0,45` i nowym cyklem. | `GardenActionCommit.cs:162-186`; `GardenCultivationRules.cs:186-195` | biblia r.2.2 „Zbiór” |
| U6 | Brak dochodu offline: zegar tylko zmienia wilgotność i wzrost; nigdy nie zbiera, nie sprzedaje i nie dodaje monet. | `GardenCultivationClock.cs:104-129` | D15; biblia r.2.2 „Offline/urlop” |

### 1.4 Idempotencja akcji (T03)

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| I1 | Ponowne `Accept` z tym samym `operationId` zwraca duplikat i nie zmienia stanu. | `GardenActionCommit.cs:106-107` | biblia r.2.1 |
| I2 | Drugi zbiór tego samego `cycleId` (inny `operationId`) = duplikat, bez drugiego plonu. | `GardenActionCommit.cs:110-114,256-263` | biblia r.2.1, r.2.2 „Zbiór” |
| I3 | Podlewanie bez `operationId` w trakcie trwającej prezentacji tej samej rabaty i cyklu = duplikat. Anulowanie prezentacji nie cofa wyniku. | `GardenActionCommit.cs:108-109,129-148` | biblia r.2.1; P02B |
| I4 | Rejestr pamięta max 48 zakończonych podlań; **zbiory nie są przycinane** (rejestr rośnie o 1 wpis na zbiór). | `GardenActionCommit.cs:97,203-215` | biblia r.3.1 (rejestr przepływów) → **P12** |

### 1.5 Mądrość, poziomy, odblokowania

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| W1 | Punkty = `wisdom + carePoints`; poziom z tabeli progów, nigdy nie spada (punkty tylko rosną). | `GardenProgressionRules.cs:46-52`; `NativeGarden.cs:64` | biblia r.3.3; D08 |
| W2 | Punkty za czynności: sadzenie +2, podlanie +2, odsączenie +2, studnia +7 (co 60 s), zbiór +4/8/14/25 (common/rare/exotic/mythic), zamówienie Haliny +15, fabuła wg rozdziału. | `NativeGarden.cs:199,252,258,322,396`; `GardenProgressionRules.cs:55`; `GardenNeighborOrders.cs:141`; `GardenStory.cs:119` | biblia r.2.2 „Mądrość” (bez liczb) → **P6** |
| W3 | Awans płaci jednorazowo `poziom × 5` monet za każdy nowy poziom i sadzonkę-prezent na poziomach 2,4,…,20. `celebrated` pilnuje, by nie płacić drugi raz (także po reloadzie i migracji starego zapisu). | `GardenProgressionRules.cs:56,73-91`; `:60-64` | biblia r.2.2 „Mądrość” („brak wypłaty historycznych poziomów drugi raz”) |
| W4 | Odblokowanie gatunku: `zbiory ≥ próg` **albo** (`reqLevel > 1` i `poziom ≥ reqLevel`) — nie AND. Tylko gatunki gruntowe. Odblokowania się nie cofają. | `GardenProgressionRules.cs:54,77-78` | biblia r.3.2 („nie zamieniać w AND”); arch §8.6 |
| W5 | Każdy odblokowany gatunek da się faktycznie posadzić: ma regułę, grafikę i jest gruntowy (`CanGrowSpecies`). | `NativeGarden.cs:489` | arch §8 dzień 2 p.7 |
| W6 | Prezent awansu na poziomach 2–10 (bazylia, cynia, dzwonek, goździk, szałwia) to gatunek gruntowy odkryty tym samym awansem — da się go posadzić od razu. Prezenty 12–20 (bambus, figa, szafir, szarotnik, drzewo życia) to gatunki szklarniowe/mityczne: nasiona trafiają do koszyka, ale w 1.0 nie da się ich posadzić. | `GardenProgressionRules.cs:56,77,82-89` | biblia r.3.2 |

### 1.6 Zamówienia, bukiety, rozbudowa, fabuła

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| Z1 | Zamówienie Haliny: 2–3 sztuki jednego z sześciu kwiatów, które gracz może uprawiać; nagroda `round(max(1,cena) × liczba × 1,6) + 2`; bez terminu, wymiana bez kosztu; realizacja zużywa najtańsze partie i płaci raz; co 3. zamówienie prezent. | `GardenNeighborOrders.cs:67-158` | biblia r.2.2 „Sąsiedzi” |
| B1 | Bukiet: 2–3 łodygi, zużyte dopiero po pełnej walidacji; wartość `round(Σ cena×jakość × 1,3 × (słoik 1,15) × (okrągły 1,1))`, min 1; sprzedaż płaci raz i usuwa bukiet; koszyk bukietów max 24; stół max 2. | `GardenBouquets.cs:50-51,152-209,271-281` | biblia r.2.2; → **P10** |
| R1 | Rozbudowa: para rabat za `40 + (n − 6) × 20` (40, 80, …, 360), max 24; nieudane utworzenie rabat nie pobiera monet. [=] | `GardenExpansion.cs:21-25,50-73`; `NativeGarden.cs:477-487` | biblia r.3.3; D09; arch §8.1 |
| F1 | Fabuła: rozdział 1 „Pierwsza wiosna” (posadź 3, podlej 4, zbierz 2 → +60 monet, +20 Mądrości), rozdział 2 (zbierz 4, sprzedaj za 60, 8 rabat → +90, +25). Rozdział 3 wymaga zadania `decor` (stan), którego gra nie liczy → **nie da się go ukończyć**. | `GardenStory.cs:58-126`; `Assets/Data/GardenStorySource.json` | biblia r.6 → **P7** |
| F2 | Paczuszka dnia 1: dzień po ukończonym samouczku 3 nasiona stokrotki, raz. | `GardenFirstDay.cs:20-96` | arch §8 |

### 1.7 Zapis

| # | Niezmiennik | Kod | Plan |
|---|---|---|---|
| Z-1 | Zapis schema 5: każde pole przeżywa zapis i odczyt bez zmian (pełny roundtrip). | `NativeGarden.cs:12`; `GardenSaveRepository.cs:75-111,140-161` | biblia r.17.1 |
| Z-2 | Migracje jednokierunkowe 1–4 → 5 nie gubią monet, plonów, nasion, rabat; brak `schema` = wersja 1. | `GardenSaveRepository.cs:149-158`; `GardenCropInventory.cs:60-80`; `GardenProgressionRules.cs:57-67` | biblia r.17.1; T15 |
| Z-3 | Pusty, ucięty lub uszkodzony plik nie zastępuje dobrej kopii; `.tmp`/`.bak` są próbowane po kolei; zapis przyszłej wersji blokuje grę bez kasowania. | `GardenSaveRepository.cs:53-69,140-161` | biblia r.17.1; T15 |
| Z-4 | Rabaty > 24 trafiają do `preservedPlots`, nie są kasowane. | `GardenSaveRepository.cs:163-178` | D09 |

## 2. Ekonomia pierwszych dni — liczby z kodu

| Gatunek | Nasiono | Wzrost | Plon | Cena 1 szt. | Zysk/rabatę/h przy ciągłej grze (śr., jakość plain) |
|---|---:|---:|---|---:|---:|
| Stokrotka | 0 | 15 min | 1–2 | 2 | ~12 |
| Rzodkiewka | 4 | 12 min | 3–5 | 2 | ~20 |
| Tulipan | 8 | 30 min | 2–4 | 5 | ~14 |
| Bratek | 10 | 90 min | 3–6 | 4 | ~5 |
| Róża | 35 | 300 min | 2–4 | 16 | ~3 |
| Słonecznik | 18 | 240 min | 1–2 | 22 | ~4 |

Wzrost zakłada wilgotność w zakresie. Bez podlewania rośliny spadają do tempa 0,5 lub 0,15 (U2) — dlatego symulator podlewa. Pełny przebieg godzina po godzinie: `Docs/Tests/SYMULACJA_3_DNI.md`.

## 3. Sprzeczności kod ↔ plan — pytania do Kacpra

Nie zmieniam balansu ani decyzji. Każde pytanie ma odpowiedź tak/nie.

| ID | Pytanie | Dlaczego pytam |
|---|---|---|
| **P1** | Czy nowy profil ma startować przez `PrepareEmptyStart` (6 pustych rabat + stokrotka na rabacie prezentowej)? | Decyzja 15.10 11:12 i karta T13 tego wymagają, a kod startuje z 6 obsadzonymi rabatami ze sceny (3 gotowe do zbioru). Poprawka należy do T13 (PR #23), niżej w stosie — nie robię jej tutaj. |
| **P2** | Czy na start odkryte mają być tylko stokrotka i rzodkiewka (progi ze źródła)? | Kod od razu odkrywa też różę, słonecznik, lawendę, bratka i tulipana (stara lista 6 rabat). To skraca drogę odblokowań z planu i wpuszcza drogie nasiona na start. |
| **P3** | Czy Halina ma prosić o kwiaty od pierwszej minuty? | Kod tworzy zamówienie Haliny od razu. Arch §8 przewiduje pierwszą prośbę (Basi, 3 stokrotki) w dniu 2. Przy P2 = nie Halina może na starcie poprosić o różę (300 min). |
| **P4** | Czy przycisk „Sprzedaj” w koszyku zastąpić panelem straganu (wybór partii, ilość, kwota, potwierdzenie)? | Plan zakazuje „sprzedaj wszystko” bez podglądu kwoty. Logika panelu (`GardenStall.OpenLot`) jest gotowa w T14, ale niepodłączona. |
| **P5** | Czy podlewanie ma zużywać wodę (start 24, studnia/deszcz uzupełnia)? | Plan r.3.1 nazywa wodę zasobem. W kodzie woda się nie zmienia, a etykieta „woda” w HUD pokazuje poziom Mądrości (`NativeGarden.cs:424`). |
| **P6** | Czy ograniczyć punkty Mądrości za podlewanie/odsączanie (np. tylko gdy roślina potrzebuje wody)? | Pętla „podlej → przelej → odsącz → podlej” daje +2 pkt za każde dotknięcie bez sadzenia. Awanse płacą monety (poziom × 5) i nasiona. Symulator mierzy tę pętlę (wariant „klikacz”). |
| **P7** | Czy rozdział 3 fabuły („decor”) ma czekać na Urządź, a do tego czasu fabuła ma się zatrzymać po rozdziale 2? | Zadanie stanu `decor` zawsze ma postęp 0, więc rozdziału 3 nie da się ukończyć — fabuła stoi. To martwe odblokowanie, jeśli rozdział jest widoczny. |
| **P8** | Czy sprzedaż Basi z samouczka ma liczyć się do zadania „sprzedaj za 60” w rozdziale 2? | `GardenStall.ConfirmPending` nie zapisuje `story.Record("sell")`; liczy się tylko „Sprzedaj wszystko” i bukiety. |
| **P9** | Czy przycisk pogody (deszcz) z królikiem za 12 monet co 2 h zostaje w 1.0? | To darmowe monety bez uprawy (do 144 dziennie przy przełączaniu pogody), niezależne od ogrodu. |
| **P10** | Czy słoik i okrągły kształt bukietu mają coś kosztować? | Dziś są darmowe, a podnoszą cenę bukietu o 26,5% (×1,15×1,1); bukiet sam w sobie daje +30% względem sprzedaży łodyg. |
| **P11** | Czy każdy awans ma płacić monety (poziom × 5)? | Decyzja 19:48 p.9: „nie każdy poziom musi dawać coś widocznego”. Kod płaci za każdy poziom. |
| **P12** | Czy rejestr akcji i paragonów straganu ma mieć limit? | Zbiory i zatwierdzone sprzedaże zapisują się na zawsze (I4, M7). Po 90 dniach to tysiące wpisów w pliku zapisu. Nie jest to błąd dziś, ale spowolni zapis. |
| **P13** | Czy 30 gatunków gruntowych w kodzie zawęzić do 22 z wersji 1.0 (D07, r.10)? | Kod dopuszcza 30; plan mówi o 22 aktywnych w 1.0 (20 gruntowych + 2 szklarniowe). |

## 4. Rozbieżności plan główny ↔ kopia w repo (do wglądu, nie rozstrzygam)

| Temat | Plan główny (`moj-ogrodek`) | Kopia w repo (`Docs/Plan/PLAN_PRODUKCJI`) |
|---|---|---|
| Decyzje 14.10 19:30 i 15.10 (start 6 pustych, dok 5 wejść, pies w T31, limit 24) | brak | są (`01_DECYZJE…` od linii 96) |
| Dok HUD | 4 wejścia (r.9.1) | 5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album (r.9.1 poprawiona) |
| Decyzje 15.10 19:48 (1–22: bez albumu, bez pakietu startowego, najpierw 3 dni…) | brak | brak (tylko w `koordynacja/backup/live-docs-1957/`) |
| Karty | T00–T51 | T00–T53 (T52 układ, T53 integracja assetów) |
| Biblia r.2.2 „Woda: sufit 100” | sufit 100 | sufit 100 — oba nieaktualne wobec decyzji 14.10 „można przelać” (kod: 160) |
| Dane `dane/*.csv/json` | identyczne co do treści (różnią się tylko końcami linii/BOM) | — |
