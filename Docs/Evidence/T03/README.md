# T03 — akcje bez zależności od postaci

14.10.2026, Grok Build (rola G), model Grok 4.7. Gałąź `grok/t03-akcje-bez-awatara`, baza `origin/main` `a263ebd` (T49-logika i STAN #6). Kredyty Unity AI: 0. Scena, prefaby, chronione rabaty/kwiaty/stół i `Assets/ImportedEmber/Inbox` nie były edytowane. Edytor żywego projektu nie był otwierany. Lokalny Unity batchmode nie był uruchamiany — wynikiem testów jest CI na tym PR.

## Co zmieniono

Jeden punkt zatwierdzenia podlewania i zbioru: `GardenActionCommit.Accept`. Zapis trzyma osobno `operationId` czynności i `sourceCycleId` cyklu plonu. Ta sama czynność albo zbiór tego samego cyklu nie daje drugiego wyniku. Anulowanie prezentacji zmienia tylko znacznik `presentation` (`pending` → `cancelled`) i nie cofa wilgotności ani plonu.

`NativeGarden` woła ten punkt od razu. `CozyPlayerWork` i `GardenCareEffects` dostają `ActionCommitted` i tylko odtwarzają konewkę. Brak postaci, brak ścieżki i `GardenMotion.Reduced` nie są warunkiem wyniku. Tekst „Idziesz podlać” zniknął z `NativeGarden.cs` i `CozyPlayerWork.cs`. Dawka zostaje w `GardenCultivationRules.WaterDose = 30`; konewka idzie przez `WaterPlot`, bez drugiej liczby 30.

Po wczytaniu zapisu albo podmianie stanu wiszące `pending` są anulowane (`CancelPending`). Wynik zostaje, a następne podlanie nie jest zablokowane. W pamięci trzymamy co najwyżej 48 zakończonych podlewań; rekordy zbioru zostają, bo trzymają blokadę cyklu.

## Co widać w grze

Tak, zmienił się czas i tekst. Koordynator może uznać to za odbiór właściciela.

- Zamiast „Idziesz podlać: {nazwa}.” w trakcie dojścia jest „Podlewasz: {nazwa}.”, a po prezentacji „Rabatka podlana. Wilgotność +30.”.
- Wilgotność, punkty opieki, koszyk i dźwięk `Watered` dzieją się w chwili zatwierdzenia, zanim konewka dojdzie albo skończy lać. Wcześniej wynik czekał na dojście rig-a, na klip konewki albo na sztuczne 0,8 s.
- Gdy nie ma drogi do rabatki, ziemia i tak jest podlana. Wcześniej status był „Nie można dojść do rabatki.” i wilgotność się nie zmieniała.
- Przerwanie konewki nie oddaje wody ani plonu.
- `GardenMotion.Reduced` pomija konewkę i lot plonu, a wynik i tak wchodzi. W tej wersji nic w scenie nie ustawia tej flagi; nie ma nowego przełącznika w ustawieniach.
- Sprajt ziemi może się zmienić zanim spadną krople.

Nie ma nowego kadru ani filmu: ten PR nie uruchamiał edytora. Odtworzenie obrazu zostaje przy Codex 1, jeśli koordynator o nie poprosi.

## Jak sprawdzić

CI (GameCI, EditMode i PlayMode) jest testem tej karty. EditMode `T03ActionCommitTests` w `Ogrodek.Editor.Tests`:

1. `WaterAndHarvestCommitWithoutAnAvatarObject` — podlewanie i zbiór bez obiektu awatara, dawka 30, brak tekstu „Idziesz podlać”.
2. `TenRepeatedCallbacksProduceOneResult` — 10 callbacków daje 1 wynik.
3. `CancelAfterCommitKeepsTheHarvest` — przerwanie po commit nie traci plonu.
4. `ReducedMotionStillCommits` — reduced motion też zatwierdza.
5. `ReloadedPendingWaterDoesNotLockTheNextPour` — wczytane `pending` nie blokuje następnego podlania.

Testy nie referencją `Assembly-CSharp` (tak jest zbudowane `Ogrodek.Editor.Tests`). Szukają typów po nazwie. Sprawdzone statycznie, bez kompilatora Unity: typy są w globalnej przestrzeni (`GardenActionCommit`, `GardenMotion`, `GardenCareCallback`, `GardenActionResult`, `NativeGarden`, `CozyPlayerWork`, `UnityGardenSave`, `GardenPlantState`, `PlantRule`, `GardenCultivationRules`). Publiczne metody i pola z testu istnieją: `Accept`, `CancelPresentation`, `CancelPending`, `ReceiveCareCallback(string,string,int,bool)`, `InventoryCount`, `WaterSelected`, `HarvestSelected`, `LastAction`, `LastStatus`, `IsWorking`, `CompletedActions`, `WaterDose`. `RollHarvest` ma 10 parametrów, tyle podaje test. Hash sceny w teście używa `BitConverter`, jak reszta repo (poziom API 6, .NET Standard 2.0, bez `Convert.ToHexString`). Test otwiera tylko scenę podglądu i porównuje hash pliku `Assets/Scenes/MojOgrodekSprite.unity` przed i po; pliku sceny ten PR nie zmienia.

Nie deklaruję PASS. Liczbę testów i werdykt poda XML z CI na tym commicie.

## Niezweryfikowane

- Zielone CI tego commita.
- Odtworzenie konewki w edytorze i na telefonie.
- Podpięcie `GardenMotion.Reduced` do przyszłego ustawienia dostępności.
- Usunięcie postaci ze sceny zostaje w T04. Twarze kropli zostają w T05.

## Cofnięcie

Revert tego PR na osobnej gałęzi. Zapis gracza dostaje nowe pola `acceptedActions` i `nextCareOperation` w istniejącym schemacie 5; stary plik bez tych pól nadal się wczytuje (`acceptedActions` puste, licznik czynności od 1). Scena nie wymaga rollbacku.
