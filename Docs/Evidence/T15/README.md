# T15 — bezpieczeństwo zapisu i przerwania (wersja 1.0)

Autor: Grok Build, 15.10.2026. Gałąź `grok/t15-zapis` od `225cacd` (PR #24). Stacked na #24, base PR: main. Bez merge. HOLD.

## Co jest w tej karcie

Istniejące `GardenSaveRepository` zostało utwardzone. Nie ma drugiego repozytorium zapisów.

Kolejność zapisu: blokada ponownego wejścia, niezmienny JSON, plik częściowy, flush, odczyt kontrolny, SHA256 i walidacja, potem atomowa podmiana. Hash wykrywa uszkodzenie pliku. Nie służy do oceny uczciwości gracza.

Dobra kopia `.bak` powstaje tylko z pliku, który da się odczytać. Uszkodzony plik główny jej nie nadpisuje. Ucięty plik częściowy oraz sprawdzony, ale jeszcze niepodmieniony `.tmp` nie zastępują poprawnego pliku głównego. Gdy pliku głównego nie ma, sprawdzony `.tmp` da się odczytać.

Przyszły schemat (`schema` wyższy niż 5) kończy odczyt wyjątkiem i nie wraca do starszej kopii. `NativeGarden` nie tworzy wtedy nowego ogrodu i nie zapisuje. Komunikat: „Ten zapis pochodzi z nowszej wersji gry. Ogród nie został skasowany.”

Stare schematy 1–4 i JSON bez pola `schema` nadal migrują zapas i postęp. Liczba monet zostaje. Rabaty powyżej 24, o parzystej liczbie jak w źródle, trafiają do `preservedPlots` i nie są kasowane. Katalog nie odrzuca tej strefy tylko dlatego, że jej nie rysuje.

Pauza i utrata fokusu to jedna krawędź. Drugi sygnał tej samej rewizji nie zapisuje drugi raz. W tle nie ma długiego nadrabiania czasu: zostaje `lastSim`, a rośnie tylko znacznik ostatniego widzenia. W edytorze zostaje sama pauza, żeby mruganie fokusu w batchmode nie wstrzymywało testów. W logu uszkodzonego pliku jest rola pliku i typ wyjątku, bez treści zapisu, paragonu i identyfikatora transakcji.

## Walidacja

Testy są w `Assets/Tests/EditMode/T15SaveSafetyTests.cs`. Obejmują przerwanie przed plikiem, w trakcie pliku częściowego i po sprawdzonym `.tmp`, brak miejsca, zły hash, uszkodzony plik główny, niespójną partię, schematy 1–4, brak pola `schema`, 26 rabat, nieparzystą liczbę, przyszły schemat, przetrwanie cycleId / operationId / `saleClaimed`, deduplikację pauzy i fokusu oraz blokadę nowszego zapisu.

Każdy test porównuje SHA256 normalnego profilu, `.bak` i `.tmp` przed i po. Na maszynie tego agenta nie ma edytora Unity 6000.6.5f1, więc lokalny wynik UTF nie powstał. Liczbę uruchomień poda CI EditMode tego PR. Bez etykiety playmode.

Scena, prefaby, ProjectSettings, Packages i Inbox bez zmian.
