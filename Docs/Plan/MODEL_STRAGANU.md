# Model straganu — kolejka klientów, partie, plac targowy, dworek L2 i tempo miejsc (16.10.2026)

Ten dokument opisuje, **ile i komu gracz sprzedaje na straganie** po strojeniu oraz **jak szybko dochodzą nowe miejsca na mapie**. Kod: `Assets/Scripts/GardenStallDemand.cs` (kolejka klientów, partie, liczby strojenia), `GardenMapUnlocks` (plac targowy `stragan`, tempo miejsc `PlaceGapHours`/`PlacesPerWeek`). Wyniki: `Docs/Tests/SYMULACJA_STRAGAN.md`. Baza: model tempa T24 z #48 (przyjęty 16.10 13:14) i odblokowania z #53.

Oznaczenia: **plan** (PLAN_PRODUKCJI, arch §8, `house.js`, `stall.js`), **#53/#48** (wynik wcześniejszej symulacji), **założenie** (moja propozycja na danych, do decyzji Kacpra).

## 0. Zmiana po decyzji Kacpra 16.10 22:36 i 22:39

| Decyzja | Jak jest w modelu | Gdzie |
|---|---|---|
| 22:36: stragan sprzedaje **wszystkim klientom**, nie tylko kupcom; balans zachować | kolejka klientów (2 przy domu L1, 4 przy dworku L2, klient co 20 min); **każdy klient w kolejce kupuje z koszyka** jedną partię (do 10 szt. i 60 monet); kolejkę gra obsługuje **sama** (co 2 s, poza samouczkiem), plony na bieżącą prośbę Haliny zostają; „Sprzedaj” robi to od ręki; licznik „W kolejce: N” | `GardenStallDemand.ServeQueue`, `QueueText`, `NativeGarden.ServeStallQueue` |
| 22:39: stragan = **plac targowy**, jedno z pierwszych odblokowań: kłódka od startu, odblokowanie w pierwszej sesji samouczka | wpis mapy `stragan` („Plac targowy”): stopień 1, **10 monet** (mieści się w starcie #55 = 12 monet), tabliczka od startu w każdej wersji gry, pierwszy cel Haliny; bez placu kolejka jest pusta („Stragan jest jeszcze zamknięty…”); po odblokowaniu kolejka od razu pełna | `GardenMapUnlocks.StallId/StallCoins`, `GardenStallDemand.Open` |
| 4–7: limit działek 48 h / 3 na tydzień — utrzymać | bez zmian; plac targowy jest poza limitem (otwiera go samouczek, `GardenMapUnlocks.Paced`, runda 2 `7c6e164`, Kacper 23:40 pkt 4): tydzień 1 = plac + najwyżej 3 miejsca | `PlaceGapHours`, `PlacesPerWeek` |
| start 12 monet / 1+5 nasion / 24 wody (#55) — utrzymać | nie zmieniam startu w kodzie (należy do #55); symulacja liczy go jako wariant „start #55” | `Docs/Tests/SYMULACJA_STRAGAN.md` §5 |

Balans po zmianie (rozsądny gracz, plan 1.0): 170 / 467 / 603 / 1700 monet w D1/D3/D5/D7 (poprzedni model 180 / 477 / 613 / 1710 — różnica = 10 monet za plac), sprzedaż w tygodniu 2830 (koszyk bez limitu: 7777), plac D1, szklarnia D3, dworek D5. Nazwy w dalszych sekcjach: „kupiec” = klient w kolejce, „miejsca przy straganie” = miejsca w kolejce.

## 1. Skąd problem

| Co | Liczby | Źródło |
|---|---|---|
| Przycisk „Sprzedaj” skupował **cały koszyk** po cenie z cennika | rozsądny gracz (90 min dziennie) sprzedawał plony za **7777 monet w tygodniu**; 1992 monet w D3, 5074 w D7; „bez celu” w D7: 4954 (gra dziś) | #53 |
| Kolejka klientek z `stall.js` (2 miejsca, klientka co 22 min, 1–3 sztuki) | 10–92 monet przez cały tydzień, brak szklarni i domu L2, **ok. 670 plonów zalega** w koszyku | #48 + odpoczynek Haliny z #53 |
| Działki W2 r7 do kupienia | aktywny gracz kupił **8 miejsc** w tygodniu 1 (szklarnia, dom L2, 6 działek) | #53 |

Halina nie była źródłem nadmiaru (2–7% przychodu). Zostaje 45 min odpoczynku i nagroda bez zmian.

## 2. Zasada: kolejka klientów przy straganie

Stragan nie skupuje już całego koszyka. **W kolejce czeka tylu klientów, ile stragan ma miejsc. Każdy klient w kolejce kupuje z koszyka jedną partię.**

| Reguła | Wartość | Status |
|---|---|---|
| Miejsca w kolejce (klienci naraz) | dom L1: **2**, Bielony Dworek (L2): **4**, L3: 6, L4: 10 | plan (`house.js stallSlots`, arch §8.2, biblia GENERATED:BUILDINGS) |
| Jedna partia = jeden gatunek i jedna jakość | do **10 sztuk** i do **60 monet** (cena z cennika × sztuki); jedną sztukę droższą od 60 klient i tak weźmie | założenie (wybrane na danych, §4) |
| Kolejny klient | co **20 minut**, gdy w kolejce jest wolne miejsce | założenie; `stall.js` ma 22 min przy 2 miejscach — 20 i 22 min dają w symulacji ten sam wynik |
| Offline | klienci dochodzą także offline, ale **tylko do pełnej kolejki**; płacą dopiero w sesji (automatyczna obsługa) | plan: „nie ma dochodu offline” (arch §8, biblia r.3.4) |
| Cena | z cennika × jakość — bez premii klienta, napiwków i targu | plan T14 („cena z cennika”); premia i targ później |
| Obsługa kolejki | **automatyczna** (gra co 2 s, poza samouczkiem) i przyciskiem „Sprzedaj”: każdy klient w kolejce kupuje najcenniejszą partię (przy równej kwocie — tę z większą liczbą sztuk); plony na bieżącą prośbę Haliny zostają; reszta czeka w koszyku | Kacper 22:36 + założenie |
| Plac targowy | bez odblokowania (10 monet, tabliczka od startu) kolejka jest pusta | Kacper 22:39 + założenie (koszt) |
| Panel partii (T14) | partia ≤ limitu i tylko gdy w kolejce czeka klient (`GardenStallDemand.OpenLot/ConfirmLot`); Basia z samouczka jest swoją własną klientką (bez kolejki i bez placu) | założenie |
| Zegar cofnięty | nie dokłada klientów | jak odpoczynek Haliny |

Przykłady jednej partii: 10 stokrotek = 20 monet, 10 tulipanów = 50, 10 sałat = 60, 3 róże = 48, 2 słoneczniki = 44, 5 dalii = 60.

Komunikat po sprzedaży (pasek stanu, bez zmian UI): „Klienci kupili 20 sztuk za 100 monet. W koszyku zostało: 35 szt. Następny klient za ok. 20 min.” Zakładka koszyka pokazuje: „W kolejce: 2 (każdy klient kupi jedną partię: do 10 szt. i 60 monet)”, a przed odblokowaniem placu: „Stragan jest jeszcze zamknięty. Odblokuj plac targowy na mapie (10 monet).”

Niesprzedane plony zostają w koszyku: czekają na kolejnych klientów, prośby Haliny i bukiety. Nic nie znika. Przy automatycznej obsłudze kolejki bukiety nie mają rezerwy (tylko prośba Haliny) — do decyzji przy panelu T14.

## 3. Dlaczego partia ma limit sztuk **i** monet

| Wariant (przegląd w symulacji) | Co się dzieje |
|---|---|
| sam limit sztuk (10 szt., co 15 min) | tnie sprzedaż tylko o 25–45%; gracz 30 min dziennie sadzi długie uprawy (dalie, słoneczniki) i sprzedaje prawie tyle co wcześniej (4657 zamiast 5167 monet w tygodniu) — kilka drogich sztuk mieści się w partii |
| sam limit monet (do 25–50 monet) | tnie sprzedaż o 65–75%, ale najlepszą uprawą staje się darmowa stokrotka (20 sztuk = 40 monet); gracze sadzą prawie same stokrotki, rozsądny gracz ma 7 chwil z nowością do 180 min (cel 8–14) |
| **limit 10 szt. i 60 monet, co 20 min** | tnie sprzedaż o 53–77% u graczy zachłannych i oszczędnych (rozsądny 64–75%, gracz 30 min z długimi uprawami 65–68%); uprawy za 4–6 monet są lepsze niż stokrotka (partia 40–60 zamiast 20); rozsądny gracz zachowuje rytm planu |

Limit sztuk sprawia, że tanie uprawy nie zalewają straganu. Limit monet sprawia, że drogie uprawy nie dają nadmiaru u graczy wracających rzadko. Razem jeden kupiec płaci zwykle 20–60 monet, więc przychód zależy od liczby wizyt kupców, a nie od tego, ile gracz zdąży zebrać.

## 4. Wybór liczb na danych

Kryteria (gracz rozsądny 90 min, plan 1.0, 7 dni, seed `31051987`):

1. szklarnia L1 i dom L2 w tygodniu 1 (arch §8: „w zasięgu przy aktywnej grze”), szklarnia nie w dniu 1;
2. strażnik tempa #48 bez naruszeń (8–14 chwil z nowością do 180 min, poziom 5 w dniach 2–4, 8–10 rabat);
3. sprzedaż w tygodniu najwyżej połowa dawnego koszyka u wszystkich graczy zachłannych i oszczędnych;
4. bez głodu: 0 minut z mniej niż 10 monetami u rozsądnego i aktywnego gracza, zalegające plony co najwyżej połowa kolejki #48;
5. Halina ≤ 1/3 przychodu.

| Kandydat | Sprzedaż rozsądnego (tydz.) | Monety D7 | Szklarnia / dom | Tempo rozsądnego | Uwagi |
|---|---:|---:|---|---|---|
| koszyk (przed, #53) | 7777 | 4254 | D2 / D3 | OK | tonie w monetach |
| klientki #48 (przed) | 1772 | 73 | — / — | OK | głód, 666 plonów zalega |
| D: 10 szt., co 15 min | 4409 | 2544 | D3 / D5 | OK | długie uprawy bez limitu |
| H40: 10 szt. i 40 monet, co 15 min | 2282 | 1625 | D3 / D5 | 7 chwil (FAIL) | |
| H50: 10 szt. i 50 monet, co 20 min | 2020 | 1344 | D3 / D5 | 7 chwil (FAIL) | |
| **H60: 10 szt. i 60 monet, co 20 min** | **2830** | **1710** | **D3 / D5** | **OK** | wybrany |
| H60, co 22 min (`stall.js`) | 2830 | 1710 | D3 / D5 | OK | ten sam wynik |
| H70: 10 szt. i 70 monet, co 20 min | 3206 | 1784 | D3 / D5 | 7 chwil (FAIL) | |
| H60 z 1/2 miejscami | 1393 | 905 | D3 / D5 | OK | odbiega od `house.js` (2/4) |

Uwaga uczciwa: rytm „8–14 chwil” rozsądnego gracza leży na krawędzi (7–9 chwil). Przy 50 i 70 monetach dwa odkrycia wypadają w tej samej minucie co awans i liczba chwil spada do 7 — liczba nowości jest ta sama, zmienia się tylko ich zbieg. To cecha progów T24 (odkrycia z liczby zbiorów), nie straganu. Zapisane w raporcie jako ryzyko.

## 5. Dworek L2 = 4 miejsca

Po kupnie Bielonego Dworku przy straganie czeka 4 kupców zamiast 2, więc po powrocie do gry sprzedaje się dwa razy więcej partii. W symulacji rozsądny gracz w planie 1.0 (dworek w D5) sprzedaje w tygodniu 2830 monet, a ten sam gracz w grze dziś (dworku nie da się kupić) — 1971. Dom L2 daje więc realną korzyść, o którą prosiło `HAYDAY_POMIARY.md` (reguła 24) i pytanie 7 z #53.

**Uwaga do wdrożenia:** w grze dziś (`GardenMapBuild.Today`) dom L2 jest „Wkrótce”, więc gracz ma stale 2 miejsca. Liczba miejsc czyta `GardenMapUnlocks.HouseLevel` — po włączeniu domu w profilu wersji (pytanie 4 z #53) dworek od razu doda kupców, bez zmian w straganie.

## 6. Tempo miejsc: najwyżej 3 nowe miejsca w tygodniu (także w tygodniu 1)

| Reguła | Wartość | Status |
|---|---|---|
| Jeden cel Haliny naraz (`NextGoal`) i nowa oferta najwcześniej 10 min po poprzedniej nowości (`GoalPauseMinutes`) | bez zmian z #53 | pilnowane testem |
| Kolejne miejsce poza parami rabat (budynek, parcela, działka W2) | najwcześniej **48 h** zegara po poprzednim zakupie miejsca (`PlaceGapHours`) | założenie (Kacper: „2–3 nowe rzeczy w tygodniu 1”) |
| Najwięcej nowych miejsc w dowolnych 7 dniach zegara | **3** (`PlacesPerWeek`, `WeekHours` = 168): czwarte dopiero tydzień po pierwszym z trzech ostatnich | założenie, dopisane 16.10 22:30 (konto B) |

Sama przerwa 48 h nie wystarcza: gracz grający 6–8 h dziennie ma stopień 5 już w dniu 1 i kupował 4 miejsca w tygodniu 1 (dzień 1, 3, 5, 7 — przebieg kontrolny na kodzie `53118f9`). Druga reguła daje twardą granicę: w każdych 7 dniach najwyżej 3 miejsca (maraton 6 h i 8 h przez 14 dni: szklarnia D1, dworek D3, targ D5, potem D8, D10, D12). U graczy z tabel (30–135 min dziennie) obie reguły dają ten sam wynik co sama przerwa 48 h — mają najwyżej 3 miejsca w tygodniu (np. szklarnia D3, dworek D5, targ X7-11 D7). W czasie przerwy tabliczka pokazuje „Za N h”, a Halina mówi: „Ogród urządza jeszcze poprzednie miejsce. Kolejne miejsce za ok. N h.”, a gdy czeka się na koniec tygodnia: „W ostatnich 7 dniach ogród dostał już 3 nowe miejsca. Kolejne miejsce za ok. N h.” Pary rabat nie podlegają tej przerwie (mają swoje progi stopni T24).

Gdzie działa: wersje z zegarem — `GardenMapUnlocks.Status/Describe/NextGoal(save, build, nowMs)` i `NativeGarden.BuyMapUnlock`, `MapUnlocks()`, `MapGoal()`. Wersje bez zegara (eksport W2, stare testy) pokazują sam katalog — tak jak w #53.

## 7. T14: sprzedaż w panelu liczy się do fabuły

`NativeGarden.ConfirmStallOffer` (potwierdzenie partii w panelu straganu) zapisuje teraz zdarzenie `sell` z zapłaconą kwotą — tak samo jak „Sprzedaj”. Rozdział 2 („Bukiet na sprzedaż”: 4 zbiory, sprzedaż za 60 monet, 8 rabat) nie stoi, gdy panel partii dostanie przycisk. Bez zmian layoutu UI i prefabów.

## 8. Zapis

`GardenStallSave` dostaje dwa pola: `buyers` (ilu kupców czeka; −1 = stary zapis albo nowy profil → stragan pełny) i `buyersAtMs` (od kiedy liczy się dojście kolejnego). Numer schematu zostaje 6: stary zapis wczytuje się z pełnym straganem i niczego nie traci. Test `CoreSaveTests.FixtureSetsEverySavedField` ma oba pola.

## 9. Wywołania dla UI (bez zmian layoutu w tym PR)

| Wywołanie | Wynik | Do czego |
|---|---|---|
| `GardenStallDemand.Open(save)` | czy plac targowy jest odblokowany | kłódka / tabliczka „10 monet” (wpis mapy `stragan`) |
| `GardenStallDemand.QueueText(save, nowMs)` | „W kolejce: N” albo „Stragan zamknięty” | licznik w panelu straganu (T14) i w HUD |
| `GardenStallDemand.Buyers(save, nowMs)` | ilu klientów czeka teraz w kolejce | postacie klientów przy ladzie |
| `GardenStallDemand.NextBuyerMinutes(save, nowMs)` | za ile minut kolejny (0 = kolejka pełna albo plac zamknięty) | „Następny klient za ok. N min” |
| `GardenStallDemand.Places(save)` | 2 / 4 / 6 / 10 wg domu (0 = plac zamknięty) | miejsca w kolejce |
| `GardenStallDemand.ServeQueue(...)` | `GardenStallSale`: monety, sztuki, partie, ilu klientów zostało, reszta w koszyku, komunikat; zostawia plony na prośbę Haliny | automatyczna obsługa (`NativeGarden.ServeStallQueue`, co 2 s) i „Sprzedaj” (`NativeGarden.SellInventory`) |
| `GardenStallDemand.SellBasket(...)` | to samo bez automatycznej rezerwy (rezerwę podaje wołający) | symulator, testy |
| `GardenStallDemand.OpenLot(...)` / `ConfirmLot(...)` | `GardenStallResult` jak w T14 | panel partii (`NativeGarden.ConfirmStallOffer`) |
| `GardenStallTuning.Default` | liczby strojenia | jedno miejsce zmiany balansu |

## 10. Rozbieżności i czego model nie obejmuje

| Temat | Stan |
|---|---|
| `stall.js`: klientki chcą konkretnego plonu, płacą × 1,5–1,9, sława podnosi poziom straganu | nie przenosimy — bez UI kupca gracz nie wie, czego chce klientka; premia i sława później (T14+) |
| `market.js`: nasycenie popytu (cena malejąca przy zalewie) | **nie symulowane** w tym zadaniu. Nie wybrane, bo: każda kolejna sztuka dalej płaci (przy niskiej podłodze ceny duży producent dalej zarabia), a podłoga bliska zera daje „50 stokrotek za 0 monet”; bez UI gracz nie widzi, dlaczego cena spada. Obniżki ceny za sztukę wyklucza arch §8 („nie zmieniamy ceny stokrotki”) |
| Start z PR #55 (12 monet, prośby sąsiadów dopiero po D7, rozbudowa od D2) | w symulacji liczę tylko 12 monet; Halina i pary jak w #53 (różnice opisane w SYMULACJA_STRAGAN §5) |
| Hay Day (`HAYDAY_POMIARY.md`) | sklep przydrożny po uruchomieniu ma 5 pustych skrzynek; kilka kanałów zbytu i ograniczenia miejsca. Pomiary nie dają współczynnika dla naszego straganu (reguła 24: stroić miejsca, partię, odstęp i realny odpływ towaru — tak zrobiono). Liczby miejsc bierzemy z `house.js` (2/4), nie z Hay Day |
| Plan 1.0 nie ma ujścia monet po dworku | po szklarni i dworku następny cel to para 11–12 na stopniu 10; „Urządź” (dekoracje) z arch §8 nie istnieje w Unity — dlatego „bez celu” w planie 1.0 zostaje ok. 1600 monet w D7 |
| Rozrzutny gracz | ma 4 odkrycia gatunków w jednej chwili (progi T24, §6 symulacji) i kończy tydzień z większą liczbą monet niż przed — kupuje mniej drogich nasion, bo stragan nie weźmie wszystkiego |
