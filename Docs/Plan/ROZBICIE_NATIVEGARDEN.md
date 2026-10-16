# Plan rozbicia NativeGarden (16.10.2026) — tylko plan, bez zmian w kodzie

Stan: `Assets/Scripts/NativeGarden.cs` na `grok/t15-zapis` @ 2d413f7 — 591 linii, jedna klasa `MonoBehaviour` plus 5 klas danych zapisu. Odwołuje się do niej **60 plików** (skrypty, Editor, testy). Inne komponenty sięgają po `garden.state` 348 razy i wołają `garden.RefreshState()` 46 razy: wspólny, mutowalny stan to główne źródło sprzężeń.

**Zasada z planu:** biblia r.2.1 — „`NativeGarden` pozostaje istniejącym punktem integracji; wydzielamy małe reguły, gdy wymaga tego test, bez drugiego obiektu GameManager”. Dlatego celem nie jest nowy menedżer, tylko **chudsza fasada**: to samo publiczne API, logika w małych czystych klasach, które da się testować bez sceny.

**Dlaczego nie teraz:** stos PR #18–#26 zmienia NativeGarden w prawie każdym regionie (tabela w r.3). Rozbicie przed scaleniem stosu dałoby konflikty w niemal każdym kroku. Teraz robimy tylko to, co nie dotyka pliku: testy i plan.

## 1. Odpowiedzialności dziś

| # | Odpowiedzialność | Linie (2d413f7) | Czysta logika? |
|---|---|---|---|
| A | Klasy danych zapisu: `PlantRule`, `RuleCollection`, `GardenPlantState`, `UnityGardenSave`, `GardenBed` | 9–13 | dane |
| B | Wiązania sceny (pola serializowane: rabaty, Halina, gość, studnia, kamera, HUD, etykiety, przyciski, deszcz) | 17–55 | nie |
| C | Cykl życia profilu: wczytanie, nowy profil, migracja samouczka, `Save`, blokada nowszego zapisu, pauza/fokus/wyjście | 94–123, 536–590 | częściowo |
| D | Zegar uprawy: `SettleCultivation`, tik 5 s, pogoda obserwowana, `Simulate` (narzędzie dewelopera) | 148–151, 165–195 | tak (już w `GardenCultivationClock`) |
| E | Pielęgnacja: podlewanie, odsączanie, sadzenie, zbiór, grupa, przyjęcie wyniku i prezentacji | 198–216, 241–302, 310–326 | tak, po wydzieleniu |
| F | Ekonomia: nasiona, sprzedaż wszystkiego, wartość koszyka, nagrody, zapasy, stragan T14 | 305–309, 351–362, 427–448, 517–534 | tak, po wydzieleniu |
| G | Postęp: punkty, awanse, odkrycia, podpowiedzi gatunków | 56–71, 488–502 | tak (reguły już w `GardenProgressionRules`) |
| H | Rabaty jako obiekty sceny: tworzenie pary, uzgadnianie liczby, usuwanie, sprite'y pogody | 458–487, 503–515 | nie |
| I | Prezentacja: lot plonów i monet, kropla, woda ze studni, ruch Haliny, chód gościa, HUD, statusy, teksty zakładek, safe area | 228–240, 303–304, 327–350, 363–390, 400–407, 411–425, 516 | nie |
| J | Dotyk świata: rozpoznanie celu dotknięcia (gość, studnia, warsztat, rabata, Halina, sąsiedzi) | 152–163 | nie |
| K | Pogoda i gość: deszcz, królik za 12 monet co 2 h | 138–147, 408–411 | częściowo |
| L | Studnia: +7 pkt co 60 s | 391–399 | tak |

## 2. Docelowy podział (bez nowych komponentów na scenie)

Nowe klasy są **zwykłymi klasami C#**, tworzonymi przez NativeGarden. Pola serializowane (B) zostają w NativeGarden — przeniesienie ich do nowych komponentów wymagałoby edycji sceny, a ta jest dziś zabroniona. Korutyny nadal uruchamia NativeGarden (przekazuje siebie jako „gospodarza”).

| Moduł | Zawartość (z r.1) | Typ | Co zyskujemy |
|---|---|---|---|
| `GardenSaveModel.cs` | A — te same klasy, ten sam namespace (globalny), bez zmian pól | dane | Plik zapisu zmieniany bez dotykania NativeGarden; serializacja się nie zmienia (Unity zapisuje po nazwach pól) |
| `GardenEconomy` | F — jeden punkt zmiany monet z kontrolą przepełnienia i rejestrem (`operationId`, `reason`, `coinsDelta` — biblia r.3.1) | statyczna, czysta | Każdy przepływ monet testowalny; sprzedaż przez panel T14 zamiast „wszystko” (P4) w jednym miejscu |
| `GardenCare` | E + L — sadzenie (z kosztem i samouczkiem), podlewanie, odsączanie, zbiór, grupa, studnia; zwraca wynik dla prezentacji | statyczna, czysta | Symulator i testy wołają kod produkcyjny zamiast go odwzorowywać |
| `GardenProgress` | G — `AddCarePoints` i `CheckProgression` bez tekstów; zwraca zmianę | statyczna, czysta | Limit punktów za pielęgnację (S2, P6) zmieniany w jednym miejscu |
| `GardenProfileSession` | C + D — wczytanie, nowy profil (`PrepareEmptyStart`, P1), migracje, zapis, pauza/fokus | zwykła klasa | Cały cykl zapisu w EditMode bez sceny |
| `GardenPlotsView` | H | zwykła klasa ze scenowymi referencjami z NativeGarden | Tworzenie rabat oddzielone od reguł rozbudowy |
| `GardenRewardFlights` | lot monet, plonów, wody (część I) | zwykła klasa, korutyny przez NativeGarden | Prezentacja nie dotyka monet (biblia r.2.1) — da się to sprawdzić testem |
| `GardenHudPresenter` | `UpdateHud`, `Status`, teksty zakładek, safe area (część I) | zwykła klasa | Teksty HUD w jednym miejscu (T10, T51 lokalizacja) |
| `GardenWorldTaps` | J | zwykła klasa | Dotyk niezależny od logiki (T11) |
| `GardenWeatherVisitor` | K | zwykła klasa | Łatwe wyłączenie, jeśli P9 = nie |
| **NativeGarden** | B + fasada: to samo publiczne API (`BuySeedsForSpecies`, `HarvestSelected`, `InventoryCount`, `RefreshState`…) delegujące do modułów | `MonoBehaviour` | Ten sam plik, ta sama klasa i GUID skryptu — scena i 60 plików bez zmian |

Szacunek: NativeGarden spada do ok. 200–250 linii (pola + fasada + metody Unity).

## 3. Konflikty ze stosem #18–#26

Stos zmienia NativeGarden w tych miejscach (hunki z `git show`, numery po zmianie):

| PR / commit | Regiony NativeGarden |
|---|---|
| #21 — zawiera też commity T03 z #8 (`a0e1b9d`, `e70359b`) | klasy danych (9), `CheckProgression`, `Awake`, pogoda/grupa, ruch Haliny → przyjęcie wyniku, `HarvestSelected`, lot plonów, woda ze studni, sprite'y pogody |
| #21 T11 `9c998aa` | `Update` (dotyk), `ApplyGroup`, `BuySeeds`, woda ze studni |
| #23 T13 `2a1abac` | klasy danych, `Awake` (2×), `ResetState`, `Update`, `ReceiveCareCallback`, `HarvestSelected`, koniec pliku |
| #24 T14 `ca67b0d` | klasy danych, stragan (koniec pliku) |
| #26 T15 `fc2ed26` | klasy danych, pola obok `CheckProgression`, cały cykl zapisu na końcu pliku |
| #18–#20, #22 | NativeGarden bez zmian (zmieniają inne pliki) |

Linia 12 (`UnityGardenSave` w jednej linii) zmienia się w T03, T13, T14 i T15 — każda zmiana klas danych przed scaleniem stosu konfliktuje z czterema PR-ami.

## 4. Kolejność kroków

Każdy krok to osobny mały PR, bez zmiany zachowania. Po każdym: pełny EditMode (dziś 136 testów) + PlayMode T13/T14 + porównanie CSV symulacji (musi być identyczny bajt w bajt).

| Krok | Co | Kiedy | Konflikt ze stosem | Co pilnuje |
|---|---|---|---|---|
| K0 | Testy rdzenia, kontrakt, symulator 3 dni (ten PR) | teraz | nie (nie dotyka NativeGarden) | — |
| K1 | Więcej testów charakteryzujących fasadę na „rigu” (NativeGarden na nieaktywnym obiekcie, jak T15): `SellInventory`, sadzenie z kosztem, `AddCarePoints`, `ReceiveCareCallback`, `TryDrawWell`, `ChangeSelectedSpecies` | teraz | nie (tylko testy) | sam jest siatką dla K3–K6 |
| K2 | Klasy danych → `GardenSaveModel.cs` | po scaleniu stosu | **tak** (T03, T13, T14, T15) | `CoreSaveTests` (każde pole schema 5, migracje 1–4), `T15SaveSafetyTests`, PlayMode `T01SceneIntegrityTests` |
| K3 | `GardenEconomy` + rejestr przepływów; NativeGarden deleguje | po scaleniu | **tak** (T11 `BuySeeds`, T13 sadzenie, T14 stragan) | `CoreEconomyTests`, `CoreGardenRigTests.BuyingSeeds…`, kontrola rejestru w symulatorze, `T14StallTests` |
| K4 | `GardenCare` (sadzenie, woda, odsączanie, zbiór, grupa, studnia) | po scaleniu | **tak** (T03, T11, T13) | `T03ActionCommitTests`, `T03SoilMoistureTests`, `T11TouchGroupTests`, `CoreEconomyTests` (burza 3000 dotknięć), symulacja |
| K5 | Symulator przepięty z odwzorowania na `GardenCare`/`GardenEconomy` | zaraz po K4 | nie | CSV symulacji przed = po (dowód, że odwzorowanie było wierne) |
| K6 | `GardenProgress` (punkty, awanse bez tekstów) | po scaleniu | **tak** (T03, T15 — sąsiednie linie) | `CoreProgressionTests`, symulacja |
| K7 | `GardenProfileSession` (wczytanie, nowy profil, zapis, pauza) | po scaleniu | **tak** (T13, T15 — najwięcej) | `T15SaveSafetyTests`, `CoreSaveTests`, `CoreGardenRigTests.EmptyOrder…`, `T13TutorialTests` |
| K8 | Prezentacja: `GardenRewardFlights`, `GardenHudPresenter`, `GardenWorldTaps`, `GardenWeatherVisitor`, `GardenPlotsView` | po scaleniu i po decyzjach P4/P9 | **tak** (T11 `Update`, T13 `Update`, T03 loty) | PlayMode T10–T14, render kadru; testy EditMode tego nie obejmują |
| K9 | Usunięcie ścieżek dewelopera z builda (`Simulate`, użycia `ResetState` przez skrypty dowodowe) razem z długiem 15 plików `*Evidence*.cs` | po K8 | nie | PlayMode, build |

Kolejność K3 → K4 → K5 jest celowa: dziś symulator **odwzorowuje** klej NativeGarden (opisane linie w `CoreGardenSimulator.cs`), bo tego kleju nie da się wywołać bez sceny. Po K3–K4 symulator woła kod produkcyjny, a jego wynik ma być identyczny jak przed zmianą — to najmocniejszy dowód, że rozbicie niczego nie zmieniło.

## 5. Ryzyka i jak je ograniczyć

| Ryzyko | Ograniczenie |
|---|---|
| Scena wiąże skrypt po GUID i pola po nazwach | NativeGarden zostaje w tym samym pliku i pod tą samą nazwą; pola serializowane się nie przesuwają (ew. `FormerlySerializedAs`) |
| Testy T13–T15 i moje wołają członków po nazwie przez refleksję (`Save`, `saveRepository`, `RestoreLoadedProfile`, `interruptionSaves`, `OnApplicationPause`) | Zmiana nazwy tylko razem z testami w tym samym commicie; lista nazw w opisie PR kroku |
| Skrypty dowodowe (`*Evidence*.cs`) wołają `ResetState`, `state`, prywatne ścieżki | K9 przenosi je do Editor/Tests; do tego czasu fasada zachowuje te metody |
| Prezentacja (loty, HUD) nie ma testów EditMode | K8 dopiero z PlayMode i renderem; najpierw K1 (rig) dla części logicznej |
| Zmiana zachowania „przy okazji” (np. P1 start, P4 panel) | Każda decyzja Kacpra to osobny PR po rozbiciu albo przed nim — nigdy w kroku czysto strukturalnym |

## 6. Kryterium końca

- NativeGarden ≤ ok. 250 linii: pola sceny, fasada, metody Unity.
- Cała logika z r.1 C–G i L ma testy EditMode bez sceny.
- Symulator 3 dni woła kod produkcyjny; CSV przed i po rozbiciu identyczny.
- Wszystkie testy EditMode i PlayMode zielone na tym samym commicie; scena i mapa v3 bez zmian.
