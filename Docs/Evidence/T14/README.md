# T14 — pierwsza sprzedaż i stragan (wersja 1.0)

Autor: Grok Build, 15.10.2026. Gałąź `grok/t14-sprzedaz` od `abd2d63` (PR #23). Stacked na #23, base PR: main. Bez merge.

## Co jest w tej karcie

- Transakcja wybranej partii. `GardenStall` zdejmuje z koszyka wskazaną jakość i kolor, dopisuje monety i zamyka krok Sprzedaj samouczka T13.
- Klientka to Basia zza płotu. Przed potwierdzeniem widać nazwę, jakość, ilość i kwotę. Tekst prosi, żeby potwierdzić, gdy cena i liczba się zgadzają.
- Cena bierze się z cennika gatunku (`GardenCultivationRules.ItemUnitPrice`). Zwykła stokrotka kosztuje 2 monety. Liczby 150 i 300 z planszy zostają kształtem, nie ceną.
- Anulowanie zostawia plon i monety. Drugie potwierdzenie tej samej operacji nie dopisuje monet. Nagroda samouczka (`saleClaimed`) wypłaca się raz i po restarcie nie wraca.
- Brak postaci gracza. Stragan nie tworzy animatora ani dziewczynki.
- Panel (Stragan, Sprzedaj, Anuluj, Zamknij) powstaje w kodzie na HUD, tak jak pasek z T13. Scena, prefaby, ProjectSettings, Packages i Inbox bez zmian.
- Przycisk sprzedaży całego koszyka (`SellInventory`) zostaje jak był. Nowa ścieżka dotyczy jednej partii.

## Zapis

Schemat zostaje 5. Na zapisie doszły `stall` oraz `saleClaimed` i `customerColor` w samouczku. Brak tych pól w starym JSON nie resetuje monet, rabat ani koszyka. JsonUtility potrafi utworzyć pusty obiekt straganu; nie ma wtedy otwartej sprzedaży ani paragonu. Nie ma nowego repozytorium zapisów. Testy piszą wyłącznie do pliku tymczasowego albo ścieżki walidacyjnej SessionState.

## Odchylenie od źródła

W `stall.js` klientka poziomu 1 mnoży cenę przez 1,5. Ta karta płaci sam cennik, zgodnie z podglądem T13 (zwykła stokrotka: 2 monety). Premia klientki, nasycenie rynku, napiwki, punkty opieki, wygląd straganu, newsy, zamówienia i bazar zostają na później.

## Walidacja

Lokalne EditMode **61/61 PASS** (53,54 s), PlayMode **14/14 PASS** (127,28 s), failed=0, skipped=0. Unity 6000.6.5f1, batchmode `-nographics`, ten worktree. T14: 5 testów EditMode i 1 PlayMode. Reszta to regresje T01–T13.

Ścieżka EditMode: posadź → podlej → zbierz (zwykła jakość, bo pielęgnacja nie była śledzona) → sprzedaj Basi jedną sztukę za 2 monety → zapis i odczyt. Monety zgadzają się co do sztuki. Anulowanie i powtórzone potwierdzenie nie sprzedają drugi raz. Po restarcie nagroda się nie powtarza. Sześć rabat zostaje.

Normalny profil SHA256 przed i po: `2FD0558DDA47A4A7EDE5811C0F3E36FC4A2E3C3964ACF6C767370BAA51968CA1`. Kopia `.bak` bez zmian (`7D97F55762CC6940C3CF815537294E18D7BB3C0F4F589AE4AB7191F3E06DA88C`). Pliku `.tmp` nie było. Scena bez diffu. Chronione 6 rabat, 36 kwiatów i stół bez zmian.

**WYMAGA AKCEPTACJI WŁAŚCICIELA (UX straganu). Pełny odbiór tutorialu razem z T13.** Nie zatwierdzono układu na telefonie.

## Dla Codex 1

Panel straganu dokłada się w runtime, gdy jest HUD. Nie trzeba zapisywać sceny, żeby się pokazał. Lot monet w locie można podłączyć później, bez drugiego wywołania `Reward` (monety dopisuje już `GardenStall`). Podświetlenie rabatki prezentu zostaje opcjonalne, jak w T13. `PrepareEmptyStart` nadal nie jest domyślne: sześć posadzonych rabat zostaje. Ceny zostają z cennika. Pełny bazar, zamówienia, wygląd straganu i newsy nie wchodzą w tę kartę.
