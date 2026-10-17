# Samouczek D1–D3 — testy i symulator offline

Uruchom z dowolnego katalogu:

```bash
bash Tools/OnboardingSim/run-offline.sh
```

Skrypt szuka istniejącego .NET 8 w PATH albo lokalnej instalacji Unity na boxie. Uruchamia tylko proces `dotnet`. Nie uruchamia Unity, nie instaluje SDK, pakietów ani adaptera testowego. Potrzebny jest lokalny `nunit.framework.dll` (wykorzystano NUnit dostarczany z Unity 6000.6.5f1). Źródła NuGet w lokalnym `NuGet.Config` są puste. Pierwszy restore tworzy wyłącznie pliki `obj/` z lokalnych SDK/targeting packs; nie wymaga wcześniejszego restore z sieci.

Jawne ścieżki na innej maszynie:

```bash
ONBOARDING_DOTNET=/sciezka/do/dotnet \
ONBOARDING_NUNIT_FRAMEWORK=/sciezka/do/nunit.framework.dll \
bash Tools/OnboardingSim/run-offline.sh
```

Albo standardowe polecenia, jeśli `dotnet` jest już w PATH:

```bash
dotnet test Tools/OnboardingSim/OnboardingSim.csproj \
  -p:NUnitFrameworkPath=/sciezka/do/nunit.framework.dll
dotnet run --no-build --project Tools/OnboardingSim/OnboardingSim.csproj \
  -- --simulate Tools/OnboardingSim/Results
```

Na Windows można podać `-p:UnityEditorData="C:/Program Files/Unity/Hub/Editor/6000.6.5f1/Editor/Data"` zamiast ścieżki do NUnit. Do kompilacji core potrzebny jest targeting pack `NETStandard.Library.Ref/2.1.0`, a do runnera `Microsoft.NETCore.App.Ref/8.*`; są częścią użytego lokalnego SDK.

`Core/Onboarding.Core.csproj` kompiluje **te same** pliki `Assets/Scripts/Onboarding/*.cs` jako bibliotekę .NET Standard 2.1, C# 9. Projekt testowy referencjonuje tę bibliotekę i linkuje **te same** pliki NUnit z `Assets/Tests/EditMode/Onboarding/`. Dodatkowe `SimulationTests.cs` sprawdzają wyłącznie model offline. Czysty core nie zależy od testów, symulatora ani UnityEngine. W NUnit EditMode źródła danych znajdują się względem katalogu projektu; poza nim można ustawić `ONBOARDING_DATA_DIR`.

`dotnet test` ma jawny cel MSBuild `VSTest`, który uruchamia prawdziwy `NUnitTestAssemblyRunner` z lokalnej biblioteki NUnit. Używa pełnej ścieżki wykonania NUnit, w tym `SetUp`, `TestCase` i wyników asercji. Nie jest to adapter Visual Studio Test Platform. Przełączniki VSTest `--filter`, `--logger`, `--list-tests` nie są obsługiwane. Wynik zerowej liczby testów, FAIL, SKIP lub INCONCLUSIVE kończy komendę błędem. Raport NUnit XML i log są zapisywane w `Results/`.

Wyniki:

- `dotnet-test.log`, `nunit-results.xml` — nowy wynik testów, rozdzielone zestawy wspólny/offline.
- `simulator.log`, `symulacja-3-dni.md`, `symulacja-3-dni.json`, `symulacja-zdarzenia.csv` — trzy profile 15/45/90 min i ich warianty zerowych zasobów. JSON zawiera hashe danych wejściowych.
- `WYNIK.md` — samowystarczalny raport dla koordynatora.

Zmienne `ONBOARDING_RESULTS_DIR` lub drugi argument `--simulate` pozwalają zachować osobny katalog nowego uruchomienia. Domyślny `Results/` jest katalogiem odtwarzalnych dowodów tego zadania; ponowne uruchomienie aktualizuje tylko jego raporty.

Model testuje prowadzenie: jeden cel, odstęp aktywnego czasu, powrót, zapowiedź przed odblokowaniem i drogę bez zakupów. Nie modeluje realnej kolejki straganu, wilgotności/stresu, pojemności magazynu ani wszystkich progów Mądrości. Basia jest dostępnym klientem tutorialowym; późniejsze modelowe sprzedaże używają parametru odstępu. Wszystkie kwoty są wejściami `samouczek-konfiguracja.json`, a nie zmianą istniejących cen. Przy integracji rzeczywista wycena i zakup muszą pozostać u istniejącego właściciela ekonomii.

Specyfikacja i kontrakt zapisu: [09_START_I_SAMOUCZEK_3_DNI.md](../../Docs/Plan/PLAN_PRODUKCJI/09_START_I_SAMOUCZEK_3_DNI.md).
