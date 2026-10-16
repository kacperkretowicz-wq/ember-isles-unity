# W2Unlocks — logika i uruchomienie offline

`Assets/Scripts/W2Unlocks` to biblioteka BCL, .NET Standard 2.1 / C# 9. Własny asmdef ma `noEngineReferences: true` i jedyną zależność `Ember.Onboarding`. Nie zawiera scen, prefabów, adaptera Unity ani repozytorium profili.

## Uruchomienie

```bash
ONBOARDING_DOTNET=/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data/DotNetSdk/dotnet \
UNITY_EDITOR_DATA=/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data \
bash Tools/W2UnlocksSim/run-offline.sh
python3 Tools/W2UnlocksSim/extract-r8.py --check
```

Skrypt kompiluje core i uruchamia prawdziwy NUnit przez lokalny `nunit.framework.dll`. Cel `dotnet test` wywołuje NUnit, zapisuje XML i zwraca błąd także przy zerze testów lub pominiętych testach. `NuGet.Config` ma pustą listę źródeł; nie ma PackageReference ani pobierania. `-m:1`, wyłączone ponowne użycie węzłów i kompilacja współdzielona pozwalają działać w sandboxie bez gniazd IPC MSBuild. Komenda nie uruchamia Unity. Wyniki można skierować przez `W2_RESULTS_DIR`.

Zestaw obejmuje 72 wcześniejsze testy samouczka, testy W2 wspólne z EditMode oraz osiem przebiegów tygodnia. Symulator używa istniejącego `SimulationWorld` z #55; nowa metoda dodaje faktycznie kupione grządki. Zakup w nowych przebiegach przechodzi przez W2, z pominięciem starego modelowego kosztu pary. Ceny produkcyjnego straganu pozostają poza tym narzędziem.

## Dane i dostępność

Katalog: `Docs/Plan/PLAN_PRODUKCJI/dane/w2/catalog-r8.json`, 49 zakupów i 50 przeszkód. `source-hashes.json` ma SHA256 pięciu oryginałów r8 i eksportu. Ekstraktor ma jawną listę pól; sprawdza brak geometrii. `--check` nie zapisuje. Próba nadpisania inną treścią wymaga nowego ID i jawnej migracji.

Koszt i nagroda są strukturą `Resources`: monety, XP, lista materiałów. Każda cena monet pochodzi z katalogu. XP nie jest walutą zakupu. Klucze materiałów pozostają takie jak w r8: `deski`, `kamienie`, `sznurki`; przyszły adapter musi jawnie uzgodnić je z produkcyjnymi ID. Dziewięć par kosztuje łącznie 1800 monet, 20 rezerw X7 łącznie 34000. Nie oznacza to zatwierdzenia tych propozycji ekonomicznych.

Dom, szklarnie, parcele, miejsca i rezerwy przyszłych budynków domyślnie pozostają „Wkrótce” po spełnieniu progu. Dopiero `IW2SystemReadiness.IsReady(systemId)` potwierdza działający efekt zakupu; to punkt podłączenia przyszłej implementacji, nie flaga ustawiana przez UI. Pozycje z nieuzgodnionym poziomem 0 pozostają zamknięte także przy takim potwierdzeniu. Stodoła jest zakupem rezerwy, bez tworzenia budynku.

`GetSign` zwraca stan, przyczynę blokady, koszt i osobno `canAfford`. `Buyable` pokazuje cenę; przycisk zakupu wolno uaktywnić dopiero dla `block == None && canAfford`. Wcześniejszy `Preview(id)` zapisuje fakt pokazania zablokowanego obiektu. Nie tworzy zadania ani nie pobiera monet. Nowy zakup bez tutorialowej zapowiedzi wymaga 600 aktywnych sekund od tego faktu. Gdy funkcja jest już znana, kolejne oczyszczania nie są nowymi systemami, ale nadal zajmują jeden wspólny cel.

## Jeden właściciel celu i zegara

`W2Machine.Onboarding` jest tą samą maszyną prowadzenia z #55, rozszerzoną w `OnboardingGoals.cs`. Używa jej aktywnego czasu, `lastIntroductionAt`, budżetu i aktywnego kroku. Samouczek ma pierwszeństwo także między swoimi krokami. Wyjątek to wspólny opcjonalny krok rozbudowy: zakup `para-08` i krok `s11` zajmują jeden cel. Oczyszczanie trzyma rezerwację od opłacenia do ręcznego odbioru. Nie ma drugiego selektora `NextGoal` ani drugiego zegara aktywności.

Najpierw wykonaj `Onboarding.Advance(utc, foregroundSeconds, facts)`, następnie `W2.Observe(utc, 0, level, chapter)`, albo odwrotnie z zerem czasu w drugim wywołaniu. Nie naliczaj tego samego przedziału dwa razy. Na powrocie przekazuj 0 aktywnych sekund. UTC jest liczbą sekund Unix; dzień to kolejne 24 h od utworzenia ogrodu. Cofnięcie zegara zachowuje najwyższe zaobserwowane UTC. Z cofniętym czasem przyjmowane jest 0 aktywnych sekund; dodatnia delta niepasująca do przyrostu UTC jest odrzucana przed mutacją.

`tutorial-stragan` r8 zapisuje się po prawdziwej sprzedaży i co najmniej 600 aktywnych sekundach. Sam handel jest dostępny od początku. Pierwsza para ma dodatkowo D3; samouczek #55 nadal może zaproponować funkcję w D2 i pozwolić na „Później”. Ta rozbieżność jest opisana w wyniku, bez zmieniania starszej specyfikacji. Oczyszczanie wprowadza się przez `IntroduceClearing()` dopiero w D8, po pierwszej parze i wcześniejszej zapowiedzi. Następne pary respektują dni 10…31 i zależności katalogu oraz harmonogramu.

## Transakcje i zapis

1. Zatwierdzony dotyk wywołuje `PreparePurchase`, `PrepareClearing` albo `PrepareClaim`, z niepowtarzalnym `requestId`.
2. Przy `None` zapisz `W2.ExportState()` z portfelem/faktami w jednej istniejącej kopercie profilu. Intencja musi być trwała przed zastosowaniem portfela.
3. `ApplyPending(IW2Wallet)` przekazuje identyczną transakcję z trwałym `operationId`. Portfel atomowo stosuje koszt/nagrodę i zapisuje paragon ID+payload. Powtórzenie zwraca `AlreadyApplied`; ten sam ID z innymi danymi jest błędem. Nie dodawaj XP ani materiałów ponownie w prezentacji.
4. Zapisz całą rewizję przed efektem wizualnym. Zapis dyskowy, `.tmp/.bak` i rollback rewizji należą do dotychczasowego repozytorium gry, którego ten moduł nie zmienia.

Wyjątek portfela pozostawia tę samą intencję do bezpiecznego ponowienia. Jednoznaczne `Rejected` oznacza **brak jakichkolwiek skutków**: usuwa nieopłaconą intencję i zwalnia rezerwację, dzięki czemu brak materiałów nie blokuje celu potrzebnego do ich zdobycia. Przy odrzuconej nagrodzie przeszkoda pozostaje gotowa i nadal zajmuje cel do jawnej kolejnej próby odbioru. Nie zwracaj `Rejected`, jeżeli wynik operacji jest nieznany — wtedy zgłoś wyjątek i zachowaj paragon/intencję.

Operacje mają deterministyczne ID `w2:<catalogId>:<action>:<targetId>` oraz osobny klucz żądania gracza. Opłacenie przeszkody zaczyna trwały timer. Restart zakończonego zatwierdzania portfela nie resetuje zapisanego timera. Jeżeli portfel zdążył zatwierdzić opłatę, a stan W2 został przerwany przed potwierdzeniem, ponowienie bez drugiej opłaty zaczyna timer w chwili odzyskania; to konserwatywne opóźnienie, bez przedwczesnej nagrody. Host zapisujący całą rewizję atomowo unika takiego rozdzielenia.

`W2StateDto` ma wersję 1 i zawiera cały stan samouczka oraz osobno wersjonowany wspólny rejestr celu. Po `Restore` używaj `restored.Onboarding`, nie starej instancji. Sam `Onboarding.ExportState()` jest niewystarczający dla rozpoczętego W2. Nowa instalacja W2 wymaga `Create`; istniejący stan W2 wymaga `Restore`, nigdy awaryjnego `Create` po błędzie. Stary stan samouczka #55 można przekazać do `Create` bez zmiany jego wersji 1. Nie ma migracji istniejącego ogrodu/portfela do W2 w tym zadaniu.

Brak pól, niespójny zegar, kwoty, paragony, zależności lub obcy katalog powodują kontrolowany wyjątek walidacji; nowsza wersja powoduje `NotSupportedException`. Oryginał wejściowy jest kopiowany i nie jest nadpisywany. Odbiorca zachowuje plik, próbuje poprawnej kopii albo informuje o wymaganej wersji. Nie wolno odtwarzać pustego ogrodu w odpowiedzi na te błędy.

Stan `Ready` wynika z zegara i nigdy nie dodaje zasobów. `PrepareClaim` jest jedyną drogą do nagrody; brak podwójnego claimu utrwala paragon i stan `claimed`. API działa w jednym wątku logiki; adapter musi serializować dotyk, zapis i zastosowanie portfela.

## Dowody

`Results/WYNIK.md`, `nunit-results.xml`, `dotnet-test.log`, `symulacja-7-dni.json/.md`, `zdarzenia.csv`, `protected-files-audit.json` i `run-metadata.json`. To walidacja czystego C#, bez procesu Unity i bez testu iOS. Nie deklaruje wdrożenia UI, fizycznego zapisu ani zatwierdzenia balansu.
