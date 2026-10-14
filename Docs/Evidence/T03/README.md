# T03 — akcje bez zależności od postaci

14.10.2026, Grok Build (rola G), model Grok 4.7. Gałąź `grok/t03-akcje-bez-awatara`, baza `origin/main` `a263ebd` (T49-logika i STAN #6). Kredyty Unity AI: 0. Scena, prefaby, chronione rabaty/kwiaty/stół i `Assets/ImportedEmber/Inbox` nie były edytowane. Edytor żywego projektu nie był otwierany. Lokalny Unity 6000.6.5f1 batchmode (`-nographics -runTests`) na tym worktree: EditMode 25/25 i PlayMode 1/1, bez błędów CS. Zdalne CI na tym commicie nadal jest werdyktem PR.

## Co zmieniono

Jeden punkt zatwierdzenia podlewania i zbioru: `GardenActionCommit.Accept`. Zapis trzyma osobno `operationId` czynności i `sourceCycleId` cyklu plonu. Ta sama czynność albo zbiór tego samego cyklu nie daje drugiego wyniku. Anulowanie prezentacji zmienia tylko znacznik `presentation` (`pending` → `cancelled`) i nie cofa wilgotności ani plonu.

`NativeGarden` woła ten punkt od razu. `CozyPlayerWork` i `GardenCareEffects` dostają `ActionCommitted` i tylko odtwarzają konewkę. Brak postaci, brak ścieżki i `GardenMotion.Reduced` nie są warunkiem wyniku. Tekst „Idziesz podlać” zniknął z `NativeGarden.cs` i `CozyPlayerWork.cs`. Dawka zostaje w `GardenCultivationRules.WaterDose = 30`; konewka idzie przez `WaterPlot`, bez drugiej liczby 30.

Po wczytaniu zapisu albo podmianie stanu wiszące `pending` są anulowane (`CancelPending`). Wynik zostaje, a następne podlanie nie jest zablokowane. W pamięci trzymamy co najwyżej 48 zakończonych podlewań; rekordy zbioru zostają, bo trzymają blokadę cyklu.

## Co widać w grze

Tak. Czas, tekst i kolor ziemi. Koordynator może uznać to za odbiór właściciela.

- Zamiast „Idziesz podlać: {nazwa}.” w trakcie dojścia jest „Podlewasz: {nazwa}.”, a po zwykłym podlaniu „Rabatka podlana. Wilgotność +30.”.
- Po podlaniu `GardenBedSoilTint` przyciemnia `SpriteRenderer` ziemi. Im wyższa wilgotność, tym ciemniejszy kolor. Gdy ziemia przesycha, kolor wraca do sprajtu bez przyciemnienia. Scena i prefaby nie dostają nowego komponentu: `NativeGarden.UpdateBed` woła `Paint`.
- Można przelać rabatkę. Próg to `GardenCultivationRules.OverwaterAbove` (100). Dawka zostaje 30, sufit wilgotności to `MoistureCeiling` (160), więc kolejne podlanie mokrej ziemi wchodzi powyżej 100. Wtedy ziemia jest bardzo ciemna, z niebieskim odcieniem kałuży. Roślina rośnie w tempie `FloodGrowth` (0,05) zamiast zwykłego tempa, aż wilgotność spadnie do 100 albo gracz odsączy. Status: „Przelana rabatka. Ziemia jest za mokra i roślina rośnie wolniej, aż przeschnie.” Przycisk na przelanej rabatce to „Odsącz”. Poniżej progu dalej jest „Podlej”, także gdy ziemia jest już powyżej komfortowego maksimum gatunku.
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

`T03SoilMoistureTests` w tym samym zestawie:

6. `SoilColorDarkensWithMoistureAndFloodTurnsBlue` — kolor i pasmo (`sucha` / `wilgotna` / `mokra` / `przelana`) według wilgotności; przelanie jest ciemniejsze i niebieskie; `GardenBedSoilTint` maluje podany `SpriteRenderer`.
7. `WateringCanCrossTheFloodLineAndTheNextPourWaits` — dawka 30, 70 zostaje 100 (jeszcze nie przelanie), 80 wchodzi na 110, gatunek o niskim maksimum też da się przelać, kolejne podlanie przelanej ziemi jest odrzucone.
8. `FloodSlowsGrowthUntilDryingLiftsItAndLightensTheSoil` — wzrost przelanej rabaty jest wolniejszy niż mokrej, a krok wilgotności rozjaśnia ziemię i zdejmuje przelanie.
9. `FloodedPourNamesTheBedAndSaysSoInPolish` — wynik niesie numer rabatki (`bed`), zwykłe podlanie zostawia „+30”, przelanie zostawia polski komunikat.

Testy nie referencją `Assembly-CSharp` (tak jest zbudowane `Ogrodek.Editor.Tests`). Szukają typów po nazwie. Typy są w globalnej przestrzeni (`GardenActionCommit`, `GardenMotion`, `GardenCareCallback`, `GardenActionResult`, `NativeGarden`, `CozyPlayerWork`, `UnityGardenSave`, `GardenPlantState`, `PlantRule`, `GardenCultivationRules`). Publiczne metody i pola z testu istnieją: `Accept`, `CancelPresentation`, `CancelPending`, `ReceiveCareCallback(string,string,int,bool)`, `InventoryCount`, `WaterSelected`, `HarvestSelected`, `LastAction`, `LastStatus`, `IsWorking`, `CompletedActions`, `WaterDose`. `RollHarvest` ma 10 parametrów, tyle podaje test. Hash sceny w teście używa `BitConverter`, jak reszta repo (poziom API 6, .NET Standard 2.0, bez `Convert.ToHexString`). Gdy aktywna scena nie ma ścieżki, test podmienia ją na pustą scenę. Gdy otwarty jest plik sceny, obiekty testu idą do sceny dokładanej. Hash pliku `Assets/Scenes/MojOgrodekSprite.unity` jest porównywany przed i po; pliku sceny ten PR nie zmienia.

Lokalnie EditMode 25/25 i PlayMode 1/1 przeszły na Unity 6000.6.5f1. Nie deklaruję zielonego CI. Werdykt zdalny poda XML z CI na tym commicie.

## Niezweryfikowane

- Zielone CI tego commita.
- Odtworzenie konewki w edytorze i na telefonie.
- Podpięcie `GardenMotion.Reduced` do przyszłego ustawienia dostępności.
- Usunięcie postaci ze sceny zostaje w T04. Twarze kropli zostają w T05.

## Cofnięcie

Revert tego PR na osobnej gałęzi. Zapis gracza dostaje nowe pola `acceptedActions` i `nextCareOperation` w istniejącym schemacie 5; stary plik bez tych pól nadal się wczytuje (`acceptedActions` puste, licznik czynności od 1). Scena nie wymaga rollbacku.
