# Unity AI: istniejące konto, projekt i dostęp do kredytów

Aktualizacja 13.10.2026, 17:44 CEST. Pierwsze rozpoznanie 17:20–17:29 było tylko do odczytu. Następnie operator, po QA, odczytał LegacyId, powiązał istniejący projekt i uruchomił oba przygotowane odczyty asynchroniczne. Nie utworzono projektu/organizacji i nie wywołano generatora, grantu, akceptacji warunków, triala ani zakupu. Dane konta wybrano przez listę dozwolonych pól; tokeny, prywatny email i sekrety nie zostały zapisane ani wypisane.

## Aktualny potwierdzony wynik — po powiązaniu

Odczyt raw SDK zakończył się `status: completed`, `success: true` 13.10.2026 o 15:40:54 UTC (17:40:54 CEST), z obecnymi obiema odpowiedziami. **Dostępne punkty wynoszą 0 — to już faktyczny wynik, nie unknown.**

| Pole | Rzeczywista wartość |
| --- | --- |
| LegacyId / Name organizacji | `kacperkretowicz` / `kacperkretowicz` |
| Powiązany projectId | `56034907-f55e-4e5f-8e9a-aa427ef2da7b` |
| Project name / organizationId / organizationKey po refresh | `Mój ogrodek` / `kacperkretowicz` / `7972631262179` |
| AI Assistant / AI Generators enabled | `true` / `true` |
| TermsOfServiceAccepted | `false` |
| CanSpendPoints / HasAiSubscription | `false` / `false` |
| EligibleForFreeGrant / SeatExempt | `false` / `false` |
| PointsAllocated / PointsAvailable | `0` / `0` |
| FreeCreditsGranted | `false` |
| OptedInBillingOrgId | `null`, brak override w odczytanej odpowiedzi |
| Raw settings/points OrgId | `7972631262179` w obu odpowiedziach |

Istniejące konto i projekt zostały potwierdzone, a powiązanie wykonane. Bieżące konto nie ma punktów ani uprawnienia ich wydawania, abonamentu AI ani kwalifikacji do darmowego grantu; warunki AI nie są zaakceptowane. Unity AI Generators nie były użyte. Dostępne pozostają potwierdzone bezpłatne CLI/MCP/oficjalny plugin i natywne narzędzia silnika.

Dowody skopiowane do `Docs/Evidence`: `unity-cloud-legacy-live-2026-10-13.json`, `unity-ai-raw-live-2026-10-13.json`, `unity-cloud-bind-live-sanitized-2026-10-13.json`. Odczytane pliki pracy: `work/visual-audit/cloud-legacy-live.json`, `cloud-ai-raw-live.json`, `cloud-bind-live.json`. Dwa pierwsze zawierają wyłącznie allowlisted dane; binding skopiowano jako osobny, ograniczony projection, bez kodu wykonania/credential payloadów.

Pierwsza odpowiedź native binding miała już `bound=true` i poprawny projectId, lecz puste name/orgKey przed asynchronicznym refresh. Późniejsza weryfikacja operatora potwierdziła wszystkie trzy wartości. Niezależny odczyt zapisanych `ProjectSettings.asset` potwierdził projectId, nazwę i LegacyId organizacji; legacy pole `cloudEnabled` nadal wynosi 0. Samo to pole nie zastępuje bezpośredniego `projectBound` i guardu raw AI dla dokładnego bound projectId.

## Wcześniejsze rozpoznanie tylko do odczytu (stan historyczny)

Dowód: `unity-cloud-readonly-2026-10-13.json`.

- Oficjalny `unity auth status --format json`: `loggedIn=true`, sesja `fresh`, tryb `oauth`, źródło `keyring`.
- Istniejąca organizacja: **kacperkretowicz**, rola **owner**, UUID `e280fc1f-f013-4638-0000-074045dab3e3`, Genesis ID `7972631262179`. Brak ustawionej domyślnej organizacji CLI.
- Istniejący projekt: **Mój ogrodek**, ID `56034907-f55e-4e5f-8e9a-aa427ef2da7b`, utworzony 12.10.2026 o 11:05 UTC. Drugi projekt to `Setup Guide In-Editor Tutorial`. Odczyt kompletny: `total=2`, `fetched=2`, `partial=false`.
- Dokładnie bieżący lokalny projekt ma nadal puste `cloudProjectId`, `organizationId` i `projectName`, `cloudEnabled=0` w `ProjectSettings/ProjectSettings.asset`. Dostępny projekt Cloud jest konkretnym kandydatem do powiązania; sam zgodny tytuł nie wiąże automatycznie bieżącego checkoutu ani repo GitHub.
- Wcześniejszy odczyt żywego Editor operatora o 16:42: SignedIn, sieć dostępna, Cloud NotConnected, brak rekordów AI settings i points. `legalAgreement=true` jest także wartością domyślną klasy cache — nie potwierdza zaakceptowania konkretnych warunków AI.
- CLI oraz Hub/Editor przechowują logowanie oddzielnie. Zgodność kont należy potwierdzić przy wyborze dostępnej organizacji w Services; nie wyprowadzać jej tylko z dwóch wartości SignedIn.
- `unity license status` nie dostarczył planu: kod `LICENSING_CLIENT_UNAVAILABLE`, exit 6. To brak odczytu klienta licencyjnego, nie dowód braku licencji lub brakującego abonamentu.
- Bieżące saldo AI, darmowe kredyty, abonament i billing org: **unknown**. `unity cloud --help` udostępnia status, org i project; brak udokumentowanego polecenia salda AI. Browser CUA nie miał dostępnych przeglądarek, a próba otwarcia Dashboard w `iab` zwróciła `Browser is not available`. Nie wykonano logowania zastępczego ani ekstrakcji credentials.

## Oficjalna ścieżka, zrealizowana przez operatora po QA

Istniejący projekt jest dostępny przez `Edit > Project Settings > Services > Use an existing cloud project`, organizację `kacperkretowicz` oraz projekt `Mój ogrodek`. Operator wykonał równoważny binding przez zweryfikowaną metodę Editor z odczytanym LegacyId. [Dokumentacja Unity Cloud](https://docs.unity.com/en-us/cloud/projects/configure-project-for-unity-cloud).

Następnie odczytać rzeczywiste ustawienia i saldo AI. Dashboard: **Products > Tools > Unity AI Assistant > Manage credits**; użytkownik owner spełnia wymaganie roli do tego odczytu. [Dokumentacja salda](https://docs.unity.com/en-us/ai/credits/credits-usage). Dostępny w pakiecie link ogólny: `https://cloud.unity.com/home/ai/points`; docelowy billing org może różnić się od organizacji projektu.

CLI/MCP/oficjalny plugin są bezpłatne, a użycie zewnętrznego agenta przez AI gateway nie wydaje Unity Credits. Unity's own Assistant/generowanie wymagają osobnego uprawnienia kredytowego. Personal trial może przejść w płatny abonament; istniejące konto i projekt nie potwierdzają jego aktywacji ani darmowego salda. [Oficjalne Unity AI FAQ](https://unity.com/features/ai), [Unity Credits](https://docs.unity.com/en-us/ai/credits/credits-about).

## Dokładna metoda bindingu — odczyt metadanych, bez wywołania

Operator zezwolił na jeden odczyt metadanych w Edit Mode. `ReadCloudBindingMetadata.Read` wykonał się przez Pipeline w 10 ms, z `editorIsPlaying=False`, bez tworzenia singletonów, odczytu auth ani mutacji. Dowód: `unity-cloud-binding-metadata-2026-10-13.json`.

Typ `UnityEditor.Connect.UnityConnect` ma publiczną metodę instancji:

```text
void BindProject(string projectGUID, string projectName, string organizationId)
```

`UnityEditor.CloudProjectSettings.projectId/projectName/organizationId/organizationName/organizationKey/projectBound` są właściwościami tylko do odczytu.

**Trzeci argument wymaga rozróżnienia identyfikatorów.** Oficjalny `ProjectBindManager` przekazuje `ProjectRequestResponse.OrganizationLegacyId`. `OrganizationRequestResponse` rozróżnia LegacyId, Id i GenesisId. Odczyt `GetOrganizationsAsync` nie dostarcza LegacyId; `LegacyGetOrganizationIdAsync(string genesisOrganizationId, CancellationToken=default)` pobiera go osobnym GET i zwraca LegacyId oraz Name. Nie podstawiać automatycznie Genesis `7972631262179` lub UUID organizacji jako tego argumentu. [Źródło bindingu Unity](https://raw.githubusercontent.com/Unity-Technologies/UnityCsReference/master/Modules/UnityConnectEditor/Common/ProjectBindManager.cs), [źródło mapowania organizacji](https://raw.githubusercontent.com/Unity-Technologies/UnityCsReference/master/Editor/Mono/UnityConnect/Network/UnityConnectRequests.cs).

Bezpieczna sekwencja dla operatora po QA:

1. Odczytać `LegacyGetOrganizationIdAsync("7972631262179", CancellationToken.None)`; poczekać asynchronicznie, nie blokować głównego wątku Unity przez `GetResult()` na niedokończonym Task.
2. Potwierdzić Name `kacperkretowicz` i otrzymany LegacyId; wybrać istniejący projekt ID `56034907-f55e-4e5f-8e9a-aa427ef2da7b`.
3. Wywołać binding z nazwą `Mój ogrodek` i otrzymanym LegacyId, następnie `RefreshProject`, jak w źródłowej ścieżce Unity.
4. Odczytać `projectBound`, dokładne projectId/projectName i organizationKey oraz zapisać dowód. Nie zapisywać ręcznie YAML ustawień.
5. Odczytać raw AI settings i points, sprawdzić billing org, warunki oraz źródło salda przed generowaniem.

Operator wykonał już tę sekwencję: właściwy LegacyId okazał się tekstem `kacperkretowicz`. Publiczne źródło `master` wyjaśnia semantykę identyfikatorów; obecność samej sygnatury została dodatkowo potwierdzona w zainstalowanym Editor `6000.6.5f1`.

## API do odróżnienia uprawnień, darmowego grantu i salda

Zainstalowany pakiet to `com.unity.ai.assistant 2.20.0-pre.2`; namespace SDK `AiEditorToolsSdk.Components.Organization.Responses`. Jedyny odczyt metadanych potwierdził poniższe rzeczywiste właściwości raw odpowiedzi:

| Raw odpowiedź | Pole | Znaczenie możliwe do stwierdzenia |
| --- | --- | --- |
| `SettingsResult` | `EligibleForFreeGrant: bool` | Flaga kwalifikacji do darmowego grantu; nie jest faktycznym saldem lub zgodą na uruchomienie triala |
| `SettingsResult` | `SeatExempt: bool` | Flaga wyjątku dotyczącego seat; w zakończonym odczycie `false` |
| `SettingsResult` | `CanSpendPoints: bool?` | Uprawnienie do wydawania; null/nieodczytane to unknown |
| `SettingsResult` | `HasAiSubscription: bool?` | Stan pokrycia AI abonamentem; null to unknown, nie false |
| `SettingsResult` | `IsAiGeneratorsEnabled`, `IsAiAssistantEnabled`, `IsTermsOfServiceAccepted` | Włączenie funkcji i rzeczywista akceptacja warunków |
| `SettingsResult` | `OptedInBillingOrgId` | Opcjonalna organizacja rozliczająca zamiast organizacji roboczej |
| `PointsBalanceResult` | `FreeCreditsGranted: bool` | Flaga darmowego przyznania; nie rozdziela bieżącego salda na darmowe i kupione |
| `PointsBalanceResult` | `PointsAllocated`, `PointsAvailable: long` | Łączny przydział i dostępne punkty |

Wewnętrzne metody `Unity.AI.Toolkit.Accounts.Services.Core.AccountApi.GetSettings()` i `GetPointsBalance()` zwracają `Task<SettingsResult>` oraz `Task<PointsBalanceResult>`. To odczyty używane przez sam pakiet. Po powiązaniu operator może odczytać wyłącznie powyższe pola raw odpowiedzi. Nie wywoływać `SetTermsOfServiceAcceptance`, grantów, zakupów ani generatorów w ramach tego odczytu.

Ważne: lokalne `SettingsRecord` **pomija EligibleForFreeGrant i SeatExempt**, a `PointsBalanceRecord` **pomija FreeCreditsGranted**. Sam `ReadUnityAiState` oglądający cache nie wystarczy do potwierdzenia darmowego przyznania. Cache nie ma też koszyków free/paid/trial ani daty końca triala. Pole dodatniego łącznego salda lub historyczna flaga darmowego grantu nie dowodzi, że całość pozostałego salda jest darmowa; pochodzenie i warunki trzeba potwierdzić w Dashboard/rekordach abonamentu.

Kod `SettingsState` i `SessionStatusBanner` wymaga uprawnienia `CanSpendPoints` dla dostępności wydawania; brak seat, `HasAiSubscription=false` i stan abonamentu unknown mają osobne blokady. `PointsBalanceState.CanAfford(cost)` wymaga istniejącego rekordu oraz dostępnego salda co najmniej równego kosztowi. UI generatora pokazuje koszt/zakres i sprawdza `effectiveCost`. **CanSpendPoints=true oznacza możliwość wydawania, nie darmowość.** Dla zakresu użytkownika dopuszczającego wyłącznie darmowe użycie należy potwierdzić darmowy charakter dostępnej puli i koszt przed generowaniem.

Źródła lokalne: `Modules/Unity.AI.Toolkit.Accounts/Services/Results/Data.cs`, `Services/States/SettingsState.cs`, `PointsBalanceState.cs`, `Services/Core/AccountApi.cs`, `Components/SessionStatusBanner/SessionStatusBanner.cs`, `Modules/Unity.AI.Generators.UI/Manipulators/GenerateButtonInsufficientPointsManipulator.cs` w `Library/PackageCache/com.unity.ai.assistant@1b11b9bfd84a`.

Po jedynym odczycie metadanych agent wykonuje wyłącznie odczyty źródeł i zapis dokumentacji. Nie wydaje kolejnych poleceń do Editor podczas QA operatora.

## Odczyty asynchroniczne wykonane przez operatora

Operator otrzymał `C:/Users/kretowicz_k/Documents/Codex/2026-10-13/1/work/visual-audit/ReadUnityCloudAiAsync.cs`, poza `Assets`, z osobnymi entry `BeginLegacy(string resultPath)` oraz `BeginRawAi(string resultPath)`. Oba natychmiast oddają sterowanie i zapisują wyłącznie allowlisted JSON do nowego pliku w `work/visual-audit`. Pierwszy ma 45 s limit/cancellation, drugi 90 s limit końca raportu; współdzielone odczyty SDK nie udostępniają cancellation po stronie caller.

Guard wymaga dokładnego lokalnego projektu i Edit Mode; raw AI dodatkowo dokładnie powiązanego ID `56034907-f55e-4e5f-8e9a-aa427ef2da7b`. Ścieżki do profilu gracza i istniejące pliki wyników są odrzucane. Nie ma bindingu, RefreshProject, generatora, grantów, warunków, triala, zakupu ani odczytu auth values. Serialization jest jawna, bez problematycznych dynamicznych DTO JsonUtility. Błędy zawierają tylko kod/typ, nigdy dowolne payloady lub tekst wyjątku.

Statyczna kompilacja z referencjami zainstalowanego Unity zakończona kodem 0. Oba odczyty wykonał następnie operator, z ukończonymi JSON i `success: true`; wartości opisano na początku tego raportu. Dokładne komendy i polling: `C:/Users/kretowicz_k/Documents/Codex/2026-10-13/1/work/visual-audit/README-async-cloud-reads.md`. Autor nie wydał dalszych poleceń do Editor i nie zmieniał plików C# projektu podczas QA/build.
