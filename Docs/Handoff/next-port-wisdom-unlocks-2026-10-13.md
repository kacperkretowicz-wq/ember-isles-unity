# Następny port: Mądrość, odkrycia i rzeczywisty Zielnik

**Status: analiza i plan, bez implementacji.** Nie zmieniono C#, sceny, assetów ani
profilu gry. Wyniki PASS obecnego wycinka nie oznaczają zakończenia rozwoju.
Źródło: snapshot `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`.
Towarzyszący `progression-source-inventory-2026-10-13.json` eksportuje rzeczywiste
100 progów, 66 gatunków z kosztami/warunkami i 14 rozdziałów. Pole `visual` oznacza
obecność wpisu w aktualnym katalogu Unity, nie automatyczną możliwość uprawy.

## Dokładne reguły źródła

`src/core/garden/progression.js:126–174`: poziom jest największym progiem
`reqPoints <= points`. Pasek to clamp `(points-current)/(next-current)`; na
poziomie 100 ma wartość 1. Progi są tabelą, nie formułą.

| Poziom | Łączne punkty | Poziom | Łączne punkty | Poziom | Łączne punkty |
|---:|---:|---:|---:|---:|---:|
| 1 | 0 | 10 | 860 | 19 | 3570 |
| 2 | 30 | 11 | 1050 | 20 | 4020 |
| 3 | 75 | 12 | 1260 | 21 | 4500 |
| 4 | 135 | 13 | 1500 | 22 | 5010 |
| 5 | 210 | 14 | 1770 | 23 | 5550 |
| 6 | 300 | 15 | 2070 | 24 | 6120 |
| 7 | 410 | 16 | 2400 | 25 | 6720 |
| 8 | 540 | 17 | 2760 | 30 | 10170 |
| 9 | 690 | 18 | 3150 | 100 | 137220 |

`refreshUnlocks` (`progression.js:177–207`) odkrywa gatunek, jeżeli
`harvests >= unlock OR (reqLevel > 1 AND wisdomLevel >= reqLevel)`.
`storyOnly` i `unlock >= 900` są pomijane. `reqLevel:1` nie odblokowuje wszystkiego
na starcie. Odkrycie nie kosztuje i nie daje automatycznie nasion.
Liczba zbiorów liczy udane cykle zbioru, nie liczbę sztuk plonu.

Sadzenie (`plants.js:216–247`) najpierw wymaga właściwej rabatki i odkrytego
gatunku, potem zużywa jedną posiadaną sadzonkę. Bez sadzonki pobiera **Rosę, gdy
dewPrice>0, albo monety**, nigdy obie waluty. Wymóg szklarni działa także przy
posiadanej sadzonce. Unity obecnie nie ma tych bramek Rosy/szklarni.

| Udana czynność | Bezpośrednie punkty JS | Aktualne Unity |
|---|---:|---:|
| Posadzenie | 2 | 0 |
| Podlanie | 2 | 2 |
| Odsączenie | 2; ratunek wet-episode: 8 | 2; episode nieportowane |
| Zbiór common / rare / exotic / mythic | 4 / 8 / 14 / 25 | 0 |
| Studnia | 7 łącznie: core5 + wrapper2 | 5 |
| Główne zamówienie sąsiadki | 15 | 0 |
| Ułożenie / sprzedaż bukietu | 0 | 0 |
| Prezent bukietu mieszkańcowi | ulubiony12, inny6 | relacje mieszkańców nieportowane |

Źródła: `game/garden/actions.js:222,243,271,307,842`,
`core/garden/water.js:42`, `game/garden/finishActions.js:451`,
`core/garden/residents.js:374,380`. Są to bazowe nagrody; osobna ukończona
opowieść lub cel dnia może dodać kolejną. Nie przyznawać ratunku +8 bez realnego
epizodu i nie przeliczać historycznych punktów z niepełnych statystyk.

### Jednorazowy awans i prezenty

Aktywny właściciel to `game/garden/finishActions.js:106–135` `checkLevelUp`:
każdy nieodebrany poziom L daje **5×L monet**, następnie prezent sadzonki i
oprawę. `wisdom.celebrated` chroni odbiór; brak/nieprawidłowa wartość zostaje
ustawiona na bieżący poziom **bez historycznej wypłaty**. Przy skoku 1→4 wypłata
wynosi 10+15+20=45 monet, prezenty basil1 i zinnia1. Nasiona są dodane automatycznie
przed komunikatem, nie dopiero po kliknięciu. Sam `grantWisdomSeedGift` nie ma
własnej ochrony przed ponownym odbiorem.

| Poziom | Prezent: jedna sadzonka | Dostępność w bieżącym Unity |
|---:|---|---|
| 2 | basil | grafika, grunt, monety |
| 4 | zinnia | grafika, grunt, monety |
| 6 | bellflower | grafika, grunt, monety |
| 8 | carnation | grafika, grunt, monety |
| 10 | sage | grafika, grunt, monety |
| 12 | lucky_bamboo | grafika; wymaga nieportowanej szklarni |
| 14 | fig | brak wpisu graficznego; szklarnia |
| 16 | sapphire_iris | grafika; normalne sadzenie kosztuje Rosę |
| 18 | silver_edelweiss | grafika; normalne sadzenie kosztuje Rosę |
| 20 | tree_of_life | brak wpisu graficznego; normalny koszt Rosy |

`unlockPace.js:6–22`, `save.js:278`. Zachować także nieuprawialny prezent w magazynie
nasion; UI musi uczciwie podać brakującą możliwość. `simulate.js:173–177` należy
do bota `simulateAdEconomy`, który pomija prezenty: nie używać go jako reguły
rzeczywistego odbioru awansu. Runtime sprawdza awanse na starcie, wznowieniu,
ticku i po czynności (`game/garden/game.js:212,240,559`, `actions.js:100`).

## Grafika i pierwszy rozsądny zakres

Istnieje **52 wpisów** katalogu na **66 gatunków** źródła. Pierwszy zakres może
udostępnić 30 obecnych upraw w gruncie bez kosztu Rosy, wraz z dokładnymi progami
odkryć i dynamicznymi kartami. W tej grupie zachować sześć już odblokowanych
gatunków Unity, mimo że nowy JS zaczyna od daisy/radish. Nie cofać użytkownikowi
zaakceptowanych odkryć. Pozostałe 22 graficzne wpisy: 9 wymaga szklarni, 12
gruntowych wymaga Rosy, 1 sun_rose jest fabularny. `grandma_orchid` jest w grupie
szklarniowej i również kosztuje Rosę.

Brakujące 14 wpisów:
`blueberry`, `raspberry`, `redcurrant`, `gooseberry`, `vanilla`, `lemon`,
`passionfruit`, `bonsai_ficus`, `coffee`, `avocado`, `eucalyptus`, `fig`,
`golden_apple`, `tree_of_life`. Odkryte ID i posiadane nasiona/plony muszą pozostać
w save; nie zastępować ich innym gatunkiem ani zerować. Pełne koszty/progi
każdego wpisu znajdują się w towarzyszącym JSON.

Przykłady pierwszych nowych możliwości: chives po4 zbiorach (7 monet), cucumber5
(8), basil7 **lub** poziom2 (9), lettuce8 (6), marigold10 (6), daffodil13 (12),
chamomile15 (5), mint20 **lub** poziom3 (12), dill23 **lub** poziom3 (14),
carrot28 (10), wild_rose35 (20), zinnia36 **lub** poziom4 (18), dahlia48 **lub**
poziom5 (26), bellflower52 **lub** poziom6 (22), carnation75 **lub** poziom8 (28).
Nie trzeba zmieniać zaakceptowanych kwiatów, aby te progi zaczęły dawać sensowny
rozwój; pełne podłoże/sezony/kolory nadal pozostaną osobnymi portami.

## Powiązanie z Kroniką

`story.js:19,31,173–180,215–231`: wymaganie `species` liczy **gatunki rzeczywiście
zebrane w collections**, nie odblokowania ani posiadane nasiona. `harvestPlot`
(`plants.js:334–337`) zapisuje firstAt, liczbę zbiorów, najlepszą jakość i kolory.
Nowy port powinien rejestrować ID przy rzeczywistym zbiorze; nie tworzyć fikcyjnych
kolorów, których Unity nie ma. Dla starego save nie da się odzyskać pełnej historii:
można zachować tylko jawny dowód istniejącego plonu, bez wymyślania firstAt/liczby
zbiorów, albo zacząć rejestr od nowych zbiorów. Wymaga to jawnej decyzji migracji.

Wymaganie `wisdom` liczy **poziom**, nie punkty. Unity `GardenStory.TaskProgress`
obsługuje obecnie stanowe plots/dew, dla species/wisdom i innych nieportowanych
stanów zwraca0. Nagrody Kroniki już dopisują punkty `state.wisdom`, ale nie
przeliczają poziomu ani nowych odkryć.

| Rozdział | Istotne wymaganie | Nagroda monet / punktów / Rosy |
|---|---|---|
| first_spring | plant3, water4, harvest2 | 60 / 20 / 0 |
| first_coins | harvest4, sell60, plots8 | 90 / 25 / 0 |
| garden_friends | decor2, observe2, species6 | 120 / 30 / 1 |
| kitchen_smells | wisdom6 =300 punktów; cook/cellar | 260 / 55 / 0 |
| under_glass | wisdom9 =690, species20, greenhouse1 | 450 / 90 / 2 |
| seasons_round | wisdom30 =10170, species64, dew30, market25 | 3000 / 600 / 10 |

Pierwsze dwa rozdziały mają już rzeczywiste czynności i rozbudowę. Trzeci nadal
blokuje brak systemu ustawiania dekoracji; obserwacja prezentacyjnego Zdzisława
nie może syntetycznie zaliczać `observe`. Odblokowania+Mądrość same nie kończą
Kroniki. Finał z64 zebranymi gatunkami jest niewykonalny przy52 grafikach.
Następny krok po progresji: rzeczywiste ustawienie2 dekoracji i odkryty Zielnik,
a dopiero potem zwierzęta/stragan/kuchnia/szklarnia według zależności rozdziałów.

## Mapowanie do Unity i kolejność implementacji

1. Dane: nowy `GardenProgressionSource`/catalog z tabelą100 progów oraz66 metadanych
   odkryć i warunków; istniejące sprite references i porządek katalogu bez zmiany.
   Obecny `PlantRule` nie przechowuje unlock/reqLevel/needsGreenhouse/dewPrice/storyOnly.
2. Stan: addytywny blok postępu i odbioru awansów, zbiorów gatunków. Zachować
   `TotalWisdomPoints = state.wisdom + carePoints` jako jeden ledger lub migrować
   sumę raz, bez podwójnego naliczenia. Brak celebrated w schema4 ustawić na
   rzeczywiście wyliczony poziom, bez zaległych monet/nasion. Nie dopisywać
   historycznych punktów za nieznane sadzenia/rarity zbiorów. Zachować stock,
   quality lots, nasiona, cursor/claimed Kroniki i odblokowania.
3. `gardenerWisdom`/`addCarePoints`/`refreshUnlocks`/`checkLevelUp` → osobny
   `GardenProgression`, wywoływany przez `NativeGarden` przy starcie/wznowieniu
   i po udanej czynności oraz `GardenStory.Claim`. `Reward` animuje już zapisany
   ledger; awans nie może rekurencyjnie tworzyć kolejnego awansu albo drugiej wypłaty.
4. Uzupełnić rzeczywiste punkty w Native plant/harvest/well i NeighborOrders.Fulfill.
   Zbiory zapisać po potwierdzonym dodaniu lotu. Nie zmieniać źródłowego RNG.
5. Rozdzielić odkrycie ID od możliwości uprawy. Wszystkie wejścia plant/change/buy
   sprawdzają grafiki i obsługiwane warunki; samo membership nie wystarczy.
   Dynamiczne listy sklepu, wyboru rabatki, magazynu i komponowania muszą zastąpić
   obecne tablice6 pozycji. Bukiety przyjmują tylko źródłową grupęflower.
6. Aktualizować konsumentów atomowo: `GardenSeedShop`, `GardenWorkshopView`,
   `GardenNeighborOrders.KnownFlowers`, `GardenStory.TaskProgress`, `GardenJournalView`
   i HUD. Źródłowe newOrder zna wszystkie odblokowane uprawy i może pytać także
   o warzywa (flowers weight3, inne1); bieżący Unity port wybiera tylko kwiaty.
   Przy częściowym porcie nie losować nieuprawialnych zamówień i nie deklarować
   pełnej zgodności tego filtrowania z JS. Zachować istniejące oczekujące zamówienie
   i bezpłatną możliwość wymiany, nie losować nowego na każdym odczycie UI.
7. Oprawa: mały czytelny poziom+pasek i jedna zapowiedź odkrycia, źródłowy portret
   Haliny oraz krótki komunikat awansu; żadnego automatycznego rozsadzania świata.
   `refreshUnlocks` w JS obejmuje również zwierzęta i LOOP milestones/claimLoopPlots;
   **nie kopiować całego wrappera** do istniejącej płatnej ekspansji Unity, bo
   dodałoby to drugiego właściciela rabatek i zmieniło ekonomię obecnego portu.

## Plan dowodów dla następnej sesji

Porównać ze źródłem każdy próg points−1/points/points+1, OR obu dróg odkrycia,
storyOnly, 1→wiele poziomów i repeated resume/reload. Sprawdzić brak historycznej
wypłaty schema4 oraz jeden odbiór monet/nasion. Native Play na osobnym profilu:
rzeczywiste plant/care/harvest → awans2 → basil → zakup lub prezent → uprawa →
zapis/zamknięcie/ponowny odczyt; raycasty dynamicznych kart; zero utraty starych
quality lots i pierwotnych6 unlocks. Kronika: zdobyty gatunek liczy się dopiero
po realnym zbiorze, wisdom liczy poziom, nieportowane zadania nadal nie dostają
postępu. Powtórzyć istniejące dowody quality/clock/persistence i niezmienności
zaakceptowanych flower transforms. To zaplanowane gate'y, nie wykonane testy.
