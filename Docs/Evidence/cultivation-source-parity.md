# Mój Ogródek — zgodność uprawy z oryginalną grą

Źródło nadrzędne: snapshot oryginalnego repozytorium, commit `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`, `src/core/garden/` i faktyczne wrappery `src/game/garden/actions.js`. Unity porównano z bieżącym `Assets/Scripts/NativeGarden.cs` podczas tej sesji. Root równolegle poprawiał darmowe podlewanie, odsączanie i punkty troski; poniżej oddzielono te poprawki od nadal brakujących systemów.

## Najważniejszy wniosek

Obecna uprawa Unity **nie jest pełnym portem istniejącej pętli uprawy**. Zachowuje ceny i podstawowe czasy wybranych gatunków, wilgotność, wzrost oraz odrost byliny, ale brakuje zegara offline, historii pogody, wylosowanej jakości/koloru, epizodów pomocy, kompletnego magazynu i powiązanej kolekcji/progresji. Poprawki oprawy nie zastępują tych systemów.

Przygotowano rzeczywisty, sprawdzony backend `Assets/Scripts/GardenCultivationRules.cs`. Nie podpięto go jeszcze do `NativeGarden`, publicznych modeli zapisu ani sceny.

## Porównanie reguł

| Obszar | Faktyczna reguła oryginału | Bieżący Unity / brak |
|---|---|---|
| Sadzenie | `plants.js:181 newPlant`, `215 plantSeed`: wilgotność początkowa **20**; unikalny `cycleId=state.nextId++`; `plantedAt`; prezent `gift`; rzeczywisty kolor losowany przy posadzeniu. Nasiona z woreczka pierwsze, potem monety albo `dewPrice`; kontrola odkrycia i wymogu szklarni. | Native sadzenie ustawia wilgotność **40**, nie ma `cycleId/plantedAt/gift/color`. Woreczek → monety działa; model nie zawiera rosy, wymogów szklarni i pełnych reguł gatunku. |
| Podlewanie | `plants.js:246 waterPlot` i `actions.js:227 g.water`: **darmowe**, brak pobierania energii/wody/licznika. Dawka 30; `copper_can` daje 36. Już mokra roślina wymaga potwierdzenia `force`; martwa nie może być podlewana. `watered` rośliny/statystyk +1; wrapper przyznaje 2 punkty troski. | Pierwotna bramka `state.water<1` i `water--` była wymyślona. Root usunął ją w tej sesji. Aktualnie +30 i +2 troski; na mokrej ziemi przycisk odsącza. Brak flag martwej rośliny, `watered`, akcesorium oraz pełnego API wymuszonego podlewania. |
| Podlej suche | `plants.js:264 waterDry`: tylko `moisture<lo`, omija martwe; dawka `max(0,min(30,hi-5-moisture))`. Bez opłat. | Brak komendy zbiorczej i bezpiecznej dawki. |
| Odsączanie | `plants.js:282 drainPlot`: bezpłatnie do **hi−5**; stres 0; aktywny epizod `wet` zamyka się jako `resolved`. Wrapper: 2 troski albo **8 przy uratowaniu**, licznik uratowań. | Root dodał target hi−5 i +2 troski. Brak epizodów/stresu/licznika, dlatego ratunku +8 jeszcze nie można prawdziwie wykazać. |
| Parowanie / deszcz | `plants.js:447 stepPlot`: dryRate × `evaporationFactor(temp)` × wiatr × chmury × noc × osłona × szklarnia × aktywna susza. Deszcz daje **18 × rzeczywiste mm/h**, zapisuje `rainMm`. Odsączanie −4/h stosuje się przed clamp 0–100 i może zejść minimalnie poniżej 85. | `NativeGarden.Simulate` odejmuje samo dryRate, deszcz to stałe 18/h z boolean; brak temperatury, intensywności, nocy, wiatru, osłon/szklarni, historii. Clamp przed odsączaniem i `Max(85,...)` mają inną kolejność niż źródło. |
| Wzrost | `plants.js:58 growthRate`: wilgotność × temperatura × światło × podłoże × kompost × sezon. Podlewanie nie dodaje wzrostu za sam klik. Prezent rośnie przez **0,42 min**, sezon go nie mnoży. Szklarnia: pogoda bez deszczu/wiatru, domyślna temp22, cloud≤40; sezonowe ×1,25. | Unity ma wilgotność i uproszczone sun/rain; brak pozostałych mnożników i prezentu. |
| Zbiór | `plants.js:313 harvestPlot`: RNG `hashString(seed + ':' + cycleId + ':harvest')` → Mulberry32; losowy inclusive yield. `weak || nibbled`: −1 sztuka, min1. Następny rzut daje jakość. | Native używa **yieldMin + cycles % zakres**, przewidywalnego lokalnego licznika. Nie jest to oryginalny RNG; brak jakości/uszkodzeń. |
| Jakość / cena | `plants.js:352 rollQuality`, `economy.js:15 itemUnitPrice`: słaby ×0,6, zwykły ×1, ładny ×1,3, okazały ×1,7; **zaokrąglenie ceny jednostki przed mnożeniem count**. Przy stresie<1: grand25%, fine45%, plain30%; potas +0,2 do progów. Stres>tolerance/2 daje plain; weak daje weak. Hartowanie podnosi jakość o stopień. | Globalny `GardenStock.inventory` jest liczbowym plain stockiem. Jakość, kolor, wiek i różne stosy nie istnieją. Np. źródłowa okazała róża kosztuje 27/szt., a Unity zawsze 16/szt. |
| Odrost bylin | Source zostawia growth=.45, daje **nowy cycleId**, resetuje stres/epizody/rainMm/watered/bloomedAt/gift, zmienia plantedAt i losuje nowy kolor. | Native growth=.45 zachowuje. Pozostałych resetów nie ma, bo pól nie przeniesiono. |
| Pomoc / uśpienie | `plants.js:389–443`, `care.js`: godziny stresu; jedno okno pomocy na cykl; zapisany wynik RNG, bez ponownego rzutu po reloadzie. Martwa roślina pozostaje w bezpiecznym uśpieniu. Darmowe `reviveSlow`: growth≤.2, weak=true, moisture45; rosa budzi natychmiast. | Brak kompletnego modelu i działania. Nie implementować nagłego usuwania roślin ani nowego kosztu zamiast źródłowego ratunku. |
| Offline | `simulate.js:29 advanceGarden`: zapisany `clock.lastSimAt`, **całe kroki5000ms**, midpoint pogody/godziny/sezonu; online/offline identyczne. Catchup maks72h; nadmiar `skippedMs`. Urlop przesuwa zegar bez produkcji/wzrostu/stresu. Cofnięcie do7dni czeka, >7dni naprawia zegar i przyszłe terminy domen. | Native symuluje z renderowego `Time.deltaTime`, jednym zmiennym krokiem nagromadzonych sekund; zapis nie ma clock. Po zamknięciu gry nic nie rośnie. To fundamentalny brak cozy/idle. |
| Troska / odkrycia | Wrappery: sadzenie2; woda2; zwykły drain2/rescue8; zbiór common4/rare8/exotic14/mythic25. `progression.addCarePoints` podnosi `wisdom.points`, wylicza poziom z tabeli100 poziomów i odkrywa gatunki. | Root dodał +2 wody/+2 drain/+5 studni. Sadzenie i zbiór jeszcze nie przyznają źródłowej troski. Sumowanie `wisdom+carePoints` nie zastępuje źródłowego poziomu mądrości i progów odkryć. |

### Ważne szczegóły — kod ma pierwszeństwo przed opisowym komentarzem

- `getSeasonalGrowthMultiplier`: szklarnia1,25; ulubiony sezon1,3; zima poza ulubionym sezonem0,5; **poza ulubionym sezonem wiosną/latem/jesienią jest1,0**, nie wymyślone0,85. Opis interfejsu wspomina spowolnienie, ale funkcja nie stosuje takiego mnożnika.
- `growthRate` nie ogranicza wyniku do1,5, mimo komentarza. Np. słońce ×kompost ×ulubiony sezon może przekroczyć1,5.
- `evaporationFactor(20)` wynosi **0,95**, mimo komentarza „około1”; używać dokładnej formuły `.35+(temp-5)/25`, clamp .25–2.2.
- `waterPlot` pozwala podlewać ziemię mieszczącą się w bezpiecznym zakresie. Narzędzie opieki na suchych (`care.canUseCareTool`) oraz komenda ogólna `g.water` mają różne, świadome warunki; nie utożsamiać ich.
- `water.js` studnia zapisuje cooldown/totalDrawn i przyznaje5 troski. Nie dodaje „100 energii” do konewki. `barrelStored` jest osobnym magazynem deszczówki, `useRainwater(amount=30)` osobną czynnością; nie jest automatycznym kosztem `waterPlot`.
- Magazyn stosów zachowuje wiek **najstarszego** połączonego zbioru. Nowy plon go nie odmładza; dla starego nieznanego wieku nie dopisywać nowej daty.

## Krytyczne skutki ekonomiczne

1. **Jakość i RNG zostały zastąpione.** Zmienia to zarobki, nagrody, kolekcje i wystawy; sam zgodny `productPrice` nie dowodzi zgodności ekonomii. Bukiety aktualnie używają realnego plain stocku Unity, ale po pełnej migracji muszą pobierać konkretne stosy jakości/koloru, jak `composeBouquet(indices)` w źródle.
2. **Brak offline zmienia sens gry idle.** Nie można uznać migracji pętli za zakończoną po pojedynczym live `Simulate(seconds)` albo nagraniu z przyspieszoną symulacją.
3. **Metadata magazynu nie mieści się w liczniku species→inventory.** Przed dodaniem jakości przeprowadzić zgodną migrację zapisu, zamiast wypłaszczyć pełne źródłowe `inventory` do tych liczników. W przeciwnym razie giną wiek wystaw, kolory albumu, popyt, produkty kuchni/piwniczki i jakość.
4. **Odkrycia i koszty różnych walut/środowisk nie zostały przeniesione.** `PlantRule` nie zawiera `dewPrice`, `needsGreenhouse`, `soilReq`, rarity/difficulty/tolerance/window/unlock/reqLevel/colors. Nie udostępniać wszystkich66 gatunków przez monety bez tych reguł.
5. **Początek prototypu jest demo, nie oryginalnym onboardingiem.** Source ma6 pustych rabat,0monet i odkryte daisy/radish; Native ResetState ma120monet,6 zasadzonych gatunków,3 gotowe do zbioru. To przydatny stan do oceny grafiki, ale pełna migracja potrzebuje oryginalnego startu lub jawnego importu istniejącego postępu. Zachować wygląd i pozycje obecnych kwiatów jako zaakceptowane referencje; nie podmieniać użytkownikowi profilu na świeże demo.

## Brakujące modele źródłowe

`GardenPlantState` obecnie: species/planted/growth/moisture/inventory/cycles/seeds.

Do zachowania z source `newPlant`:

- `cycleId`, `plantedAt`, `gift`, `color`, `bloomedAt`, `rulesVersion`;
- `stress`, `stressKind`, `stressTotal`, `weak`, `dead`, `deadReason`, `hibernating`, `diedAt`;
- `episode {id,kind,startedAt,deadlineAt,severity,result,closed,closedAt,rulesVersion}`, `episodes`;
- `rainMm`, `watered`, a także rozszerzenia `hardened`, `nibbled`, `frostH`, `stormH`, `floodH`, `wildlifeH`.

Source plot: stabilne `id/slot`, plant nullable, `cover`, `greenhouse`, `soilType`, `fertilizerActive`, `parasite`, obrona/support/netting/drainage/sprinkledAt. Source inventory: `kind/id/quality/color/count/harvestedAt`, opcjonalne metadata wieku/hartowania/kwitnienia. Source clock/weather/settings/collections/stats/wisdom pozostają zapisanym stanem, nie stanem animacji.

## Zasoby i pełny zakres katalogu

Faktyczny `PLANTS` ma **66 gatunków**, niezależnie od starego komentarza „64”. `SourceData.json` ma te66 reguł, lecz tylko52 zmapowane zestawy sprite’ów. Brak zmapowanych grafik dla:

`blueberry`, `raspberry`, `redcurrant`, `gooseberry`, `vanilla`, `lemon`, `passionfruit`, `bonsai_ficus`, `coffee`, `avocado`, `eucalyptus`, `fig`, `golden_apple`, `tree_of_life`.

To lista braków w mapowaniu sprite’ów, nie dowód braku całej logiki lub innych źródłowych assetów w Three.js. Przy pełnej migracji odzyskać je z właściwej oryginalnej warstwy albo stworzyć zgodne odpowiedniki. Nie wykasować reguł dlatego, że aktualny renderer nie ma ich sprite’a.

## Kolejność implementacji bez naruszania zaakceptowanych kwiatów

### P0 — model i deterministyczny czas

1. `GardenCultivation` jako właściciel cykli i poleceń uprawy, przy obecnym `NativeGarden`; renderer pozostaje obserwatorem. Nie dodawać nowego równoległego authoritative inventory.
2. Rozszerzyć zapis wersją i migracją: source plant cycle/plot/clock/weather oraz typowany inventory. Stary stock liczbować jako znane plain plony, bez przyznawania nieudowodnionej jakości, wieku czy odznak. Oryginalny zapis Three.js pozostaje nietknięty, importer działa na kopii i zachowuje pełny payload do audytu.
3. `GardenSimulationClock` planuje całe5000ms przez `PlanAdvance`, zachowuje resztę, limit72h, vacation i repair future timestampów. Jedno źródło czasu wall clock; `Time.deltaTime` steruje animacjami, nie ekonomią. Przy catchup rozliczać kroki w ograniczonych partiach i dopiero po sukcesie przesuwać zapisany `lastSimAt`.
4. `GardenWeatherHistory` portuje `weatherAt/mergeIntervals/ensureTestWeather`, utrzymuje rozliczone przedziały niezmienne. Źródłowy fallback `{temp18,rain0,wind8,cloud45,fallback:true}`; dostawca regionalny/testowy zostaje adapterem. Nie stosować dzisiejszego boolean deszczu w całej historycznej nieobecności.

### P0/P1 — pełne uprawy i inventory

5. `GardenCultivation.Step` portuje kolejność **całego `stepPlot`**: plotWeather → moisture/crises → growth/pollinator → stress/episode. Dostarczone helpery są gotowe do użycia, ale nie zawierają wszystkich mutacji ochrony i zapisów zdarzeń.
6. `Plant/Water/WaterDry/Drain/Cover/Prune/Revive/Harvest` stosują źródłowe walidacje i zapisują wszystkie właściwe pola. Po powodzeniu emitują zdarzenie prezentacji; istniejące efekty wody, kwiaty i reward flights pozostają. Halina nie staje się sterowanym graczem.
7. Harvest musi użyć unikalnego source `cycleId`, nie per-bed `cycles`; wynik count/quality/color/age trafia do właściwego stosu inventory. Odrost bylinnowy ma nowy cycleID i pełny reset źródłowych pól.
8. Podłączyć source collections/album, troskę→poziomy100, odkrycia, statystyki i źródłowe wrappery task/story; nagrody dopiero po sukcesie prawdziwej czynności. Przenieść first-gift onboarding i ochronę pierwszych3zbiorów.

### P1 — istniejące źródłowe rozszerzenia

9. Gleby, kompost/potas, darmowe osłony, szklarnię, kryzysy/ochronę i zapylacze. Punkty i premie tylko z faktycznie posiadanych systemów; dodatkowe minuty zapylaczy mają source ograniczenia/cooldown, nie wymyśloną stałą premię.
10. Studnia/deszczówka, akcesoria copper_can/sprinkler/Kajtek, pełna kolekcja gatunków i assety. `marketEnabled`/piwniczka/wystawy muszą zachować metadata inventory i osobną cenę zależną od kontekstu.

## Co naprawdę wykonano i sprawdzono w tej partii

- **Nowy `GardenCultivationRules.cs`**: dokładne helpers parowania, temperatury, plotWeather, sezonu/podłoża/nawozu/światła, kroku wilgotności, wzrostu, stresu, darmowej dawki/podlewania suchych/odsączania, RNG plonu/koloru, wyjątku koloru hortensji, jakości/hartowania/potasu, ceny jednostkowej, wyniku epizodu i planu zegara.
- **12 187 fixtures ze rzeczywistych funkcji JS → rzeczywisty kod C# — PASS**, plus10 edge checks. Nie porównano dwóch kopii tych samych wymyślonych reguł.
- Kategorie: temperature11, growth3080, moisture1920, water96, safe_water96, harvest4200, color120, new_color48, episode1536, price1056, clock24.
- Harness: `work/cultivation-parity-fixtures.mjs`, `work/test-cultivation-port.ps1`; wynik `work/cultivation-port-validation.json`.
- C# skompilowano przez `Add-Type` wraz z rzeczywistym `EmberGardenRng.cs`, bez stubowania reguł uprawy. JS clock fixture używa prawdziwego `advanceGarden` z pustą listą rabat i stubami niepowiązanych domen, porównując tylko clock/catchup/vacation/repair.
- **Nie wykonano integracji w NativeGarden/Save, sceny ani testu runtime Unity.** Helper nie zastępuje pełnego `stepPlot`, historii pogody, inventory, eventów, prefabów czy modelu zapisu. Nie oznaczać całej uprawy jako zmigrowanej na podstawie samych tych testów.

Wymagana następna bramka: te same zapisane przykładowe profile i przedziały pogody rozliczone w JS oraz działającym Unity, potem porównanie stanu po1h/24h/72h, chunked versus offline, zbiorze i reloadzie, z dowodem visual care UI. Oryginalne sześć zaakceptowanych rabat/kwiatów i stół mają pozostać wizualnie niezmienione.
