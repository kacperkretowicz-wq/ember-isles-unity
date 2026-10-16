# T13 — tutorial i pierwsze trzy minuty

Autor: Grok Build, 15.10.2026. Gałąź `grok/t13-tutorial` od `abc7aed` (PR #22). Stacked na #22, base PR: main. Bez merge.

## Co jest w tej karcie

- Cztery widoczne etapy: Posadź, Podlej, Zbierz, Sprzedaj. Kroki źródłowe welcome → plant → water → wait → harvest → sell → done. Pomiń zamyka samouczek i nie blokuje podlewania ani zbioru.
- Jednorazowa stokrotka-prezent używa `GardenCultivationRules.GiftGrowMinutes` (0,42 min, około 25 s). Zwykła stokrotka zostaje przy 15 minutach z katalogu. Po zbiorze flaga prezentu znika, więc kolejna sadzonka nie jest już prezentem.
- Po 20 s bez właściwej czynności pojawia się jedna strzałka pomocy. Dwa zamknięcia wyłączają ją do czasu przycisku Pomoc. Odświeżenie nie dokłada drugiej strzałki i nie zapisuje stanu co klatkę.
- Basia zza płotu: podgląd jednego plonu i ceny z reguły gatunku (stokrotka zwykła: 2 monety). Przycisk Sprzedaj odmawia i nie rusza monet ani koszyka. Transakcję kończy T14.
- Paczuszka od Pani Haliny: trzy nasiona stokrotki następnego lokalnego dnia po skończonym samouczku nowego profilu. Stary profil jej nie dostaje.
- Brak postaci gracza. Samouczek nie tworzy animatora ani dziewczynki.
- UI (powitanie, pasek, strzałka, stragan, paczuszka) powstaje w kodzie na HUD, tak jak panel audio z T12. Scena, prefaby, ProjectSettings, Packages i Inbox bez zmian.

## Zapis

Schemat zostaje 5. Nowy profil ma `tutorialProfile = 1`. Brak pola w starym JSON daje 0 i nie wznawia samouczka, nawet jeśli JsonUtility utworzy pusty obiekt tutorialu. Nie ma nowego repozytorium zapisów. Testy piszą wyłącznie do pliku tymczasowego albo ścieżki walidacyjnej SessionState.

## Odchylenie od źródła

Pusty ogród na start jest w `GardenTutorial.PrepareEmptyStart`. `ResetState` go nie wywołuje, bo prototyp i testy T11 trzymają sześć posadzonych rabat. Codex 1 może podłączyć pusty start później, jeśli właściciel tak zdecyduje.

Zegar uprawy idzie krokami po 5 s. Prezent o czasie 0,42 min (25,2 s) dojrzewa na kroku, który przekracza ten czas, czyli po 30 s symulacji, nie po 25 s ściętych w dół. Zwykła stokrotka po tych samych 30 s ma wzrost poniżej 0,1.

## Walidacja

Lokalne EditMode **56/56 PASS** (40,19 s), PlayMode **13/13 PASS** (123,82 s), failed=0, skipped=0. Unity 6000.6.5f1, batchmode `-nographics`, ten worktree. T13: 9 testów EditMode i 2 PlayMode. Reszta to regresje T01–T12.

Normalny profil SHA256 przed i po: `2FD0558DDA47A4A7EDE5811C0F3E36FC4A2E3C3964ACF6C767370BAA51968CA1`. Kopia `.bak` bez zmian (`7D97F55762CC6940C3CF815537294E18D7BB3C0F4F589AE4AB7191F3E06DA88C`). Pliku `.tmp` nie było. Scena bez diffu. Chronione 6 rabat, 36 kwiatów i stół bez zmian.

**WYMAGA AKCEPTACJI WŁAŚCICIELA (UX tutorialu). Pełny odbiór razem z T14.** Nie zatwierdzono układu na telefonie.

## Dla Codex 1

Podświetlenie rabatki prezentu w scenie, jeśli ma być widoczne poza tekstem. Ewentualne wywołanie `PrepareEmptyStart` tylko po decyzji właściciela o pustym pierwszym ogrodzie. Nie trzeba zapisywać sceny, żeby pasek samouczka się pokazał: widok dokłada się w `Awake`, gdy jest HUD.
