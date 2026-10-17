# Symulacja W2, D1–D7

Nowy deterministyczny wynik czystego C#. Profile 15 = 1×15 min; 45/90/135 = 3×15/30/45 min, w odstępach 6 h. Jedna czynność co 30 s. Zegar UTC, dzień = 24 h wieku ogrodu. Powrót nie dodaje aktywnego czasu. Portfel i przychód używają modelu z Tools/OnboardingSim; ceny W2 wyłącznie z catalog-r8.json. Stan W2 i samouczka jest odtwarzany między sesjami, po krokach i przy intencji zakupu. Model upraw/paragonów portfela pozostaje w pamięci. To nie jest test dysku ani prognoza ekonomii PR #48/gałęzi Claude.

Model minimalnego plonu 1, darmowej stokrotki, gotowej studni, bez stresu i pojemności magazynu. Wycena i odstęp sprzedaży są niezmienionymi wejściami samouczek-konfiguracja.json. Poziom pozostaje L1: nie wymyślamy przelicznika XP z aktywnych minut. Wariant zero zeruje monety, zwykłe nasiona i wodę, zachowując pierwszy prezent. Ceny produkcyjne nie są zmieniane.

| Min/dzień | Wariant | Utknął | Cele max | Systemy D1–D7 | Monety D7 | Zakupy | Oczyszczone | Offline monety |
|---:|---|---|---:|---:|---:|---|---:|---:|
| 15 | start | nie | 1 | 3 | 46 | para-08 | 0 | 0 |
| 45 | start | nie | 1 | 3 | 214 | para-08 | 0 | 0 |
| 90 | start | nie | 1 | 3 | 478 | para-08 | 0 | 0 |
| 135 | start | nie | 1 | 3 | 750 | para-08 | 0 | 0 |
| 15 | zero_zasobow | nie | 1 | 3 | 34 | para-08 | 0 | 0 |
| 45 | zero_zasobow | nie | 1 | 3 | 202 | para-08 | 0 | 0 |
| 90 | zero_zasobow | nie | 1 | 3 | 464 | para-08 | 0 | 0 |
| 135 | zero_zasobow | nie | 1 | 3 | 738 | para-08 | 0 | 0 |

Brak oczyszczania w tym raporcie jest wymaganym wynikiem r8: mechanika zaczyna się od D8. Testy osobno sprawdzają D8 i pełny cykl krzaka, kamienia i drzewa. Brak zakupu przy braku monet nie oznacza utknięcia: samouczek ma Później i darmową uprawę. Utknął = brak darmowej ścieżki w modelu lub nieukończone prowadzenie po siedmiu dniach. Progi czasu, poziomu i niedziałającego systemu są oczekiwaniem, nie softlockiem.

## 15 min/dzień, start

Salda na koniec D1…D7: 14, 26, 38, 10, 22, 34, 46. Przychód 74, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 2910; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 12
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 0 s: ukończono s03_podlej
- D1 +1 min 30 s: ukończono s04_zbierz
- D1 +2 min 0 s: ukończono s05_sprzedaj
- D1 +2 min 30 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +12 min 30 s: ukończono s07_zobacz_rozbudowe
- D1 +12 min 30 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +15 min 0 s: koniec D1: 14 monet; 6 grządek; 2 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: ukończono s08_zbierz_zwykla
- D2 +0 min 30 s: ukończono s09_sprzedaj_zwykla
- D2 +1 min 0 s: ukończono s10_spokojny_powrot
- D2 +7 min 30 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +7 min 30 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +7 min 30 s: ukończono s12_powtorz_podlewanie
- D2 +8 min 0 s: ukończono s13_drugi_zbior
- D2 +8 min 30 s: ukończono s14_dzien_drugi
- D2 +15 min 0 s: koniec D2: 26 monet; 6 grządek; 14 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +15 min 0 s: koniec D3: 38 monet; 6 grządek; 26 przychodu ze sprzedaży narastająco
- D4 +3 min 30 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 0; 8 grządek dostępnych
- D4 +15 min 0 s: koniec D4: 10 monet; 8 grządek; 38 przychodu ze sprzedaży narastająco
- D5 +15 min 0 s: koniec D5: 22 monet; 8 grządek; 50 przychodu ze sprzedaży narastająco
- D6 +15 min 0 s: koniec D6: 34 monet; 8 grządek; 62 przychodu ze sprzedaży narastająco
- D7 +15 min 0 s: koniec D7: 46 monet; 8 grządek; 74 przychodu ze sprzedaży narastająco

## 45 min/dzień, start

Salda na koniec D1…D7: 38, 74, 70, 106, 142, 178, 214. Przychód 242, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 5460; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 12
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 0 s: ukończono s03_podlej
- D1 +1 min 30 s: ukończono s04_zbierz
- D1 +2 min 0 s: ukończono s05_sprzedaj
- D1 +2 min 30 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +12 min 30 s: ukończono s07_zobacz_rozbudowe
- D1 +12 min 30 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +360 min 0 s: ukończono s08_zbierz_zwykla
- D1 +360 min 30 s: ukończono s09_sprzedaj_zwykla
- D1 +361 min 0 s: ukończono s10_spokojny_powrot
- D1 +735 min 0 s: koniec D1: 38 monet; 6 grządek; 26 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +735 min 0 s: koniec D2: 74 monet; 6 grządek; 62 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 34; 8 grządek dostępnych
- D3 +735 min 0 s: koniec D3: 70 monet; 8 grządek; 98 przychodu ze sprzedaży narastająco
- D4 +735 min 0 s: koniec D4: 106 monet; 8 grządek; 134 przychodu ze sprzedaży narastająco
- D5 +735 min 0 s: koniec D5: 142 monet; 8 grządek; 170 przychodu ze sprzedaży narastająco
- D6 +735 min 0 s: koniec D6: 178 monet; 8 grządek; 206 przychodu ze sprzedaży narastająco
- D7 +735 min 0 s: koniec D7: 214 monet; 8 grządek; 242 przychodu ze sprzedaży narastająco

## 90 min/dzień, start

Salda na koniec D1…D7: 74, 142, 174, 250, 326, 402, 478. Przychód 506, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 10860; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 12
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 0 s: ukończono s03_podlej
- D1 +1 min 30 s: ukończono s04_zbierz
- D1 +2 min 0 s: ukończono s05_sprzedaj
- D1 +2 min 30 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +12 min 30 s: ukończono s07_zobacz_rozbudowe
- D1 +12 min 30 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +17 min 30 s: ukończono s08_zbierz_zwykla
- D1 +18 min 0 s: ukończono s09_sprzedaj_zwykla
- D1 +18 min 30 s: ukończono s10_spokojny_powrot
- D1 +750 min 0 s: koniec D1: 74 monet; 6 grządek; 62 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +750 min 0 s: koniec D2: 142 monet; 6 grządek; 130 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 102; 8 grządek dostępnych
- D3 +750 min 0 s: koniec D3: 174 monet; 8 grządek; 202 przychodu ze sprzedaży narastająco
- D4 +750 min 0 s: koniec D4: 250 monet; 8 grządek; 278 przychodu ze sprzedaży narastająco
- D5 +750 min 0 s: koniec D5: 326 monet; 8 grządek; 354 przychodu ze sprzedaży narastająco
- D6 +750 min 0 s: koniec D6: 402 monet; 8 grządek; 430 przychodu ze sprzedaży narastająco
- D7 +750 min 0 s: koniec D7: 478 monet; 8 grządek; 506 przychodu ze sprzedaży narastająco

## 135 min/dzień, start

Salda na koniec D1…D7: 100, 196, 272, 390, 510, 630, 750. Przychód 778, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 16260; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 12
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 0 s: ukończono s03_podlej
- D1 +1 min 30 s: ukończono s04_zbierz
- D1 +2 min 0 s: ukończono s05_sprzedaj
- D1 +2 min 30 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +12 min 30 s: ukończono s07_zobacz_rozbudowe
- D1 +12 min 30 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +17 min 30 s: ukończono s08_zbierz_zwykla
- D1 +18 min 0 s: ukończono s09_sprzedaj_zwykla
- D1 +18 min 30 s: ukończono s10_spokojny_powrot
- D1 +765 min 0 s: koniec D1: 100 monet; 6 grządek; 88 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +765 min 0 s: koniec D2: 196 monet; 6 grządek; 184 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 156; 8 grządek dostępnych
- D3 +765 min 0 s: koniec D3: 272 monet; 8 grządek; 300 przychodu ze sprzedaży narastająco
- D4 +765 min 0 s: koniec D4: 390 monet; 8 grządek; 418 przychodu ze sprzedaży narastająco
- D5 +765 min 0 s: koniec D5: 510 monet; 8 grządek; 538 przychodu ze sprzedaży narastająco
- D6 +765 min 0 s: koniec D6: 630 monet; 8 grządek; 658 przychodu ze sprzedaży narastająco
- D7 +765 min 0 s: koniec D7: 750 monet; 8 grządek; 778 przychodu ze sprzedaży narastająco

## 15 min/dzień, zero_zasobow

Salda na koniec D1…D7: 2, 14, 26, 38, 10, 22, 34. Przychód 74, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 3810; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 0
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 30 s: ukończono s03_podlej
- D1 +2 min 0 s: ukończono s04_zbierz
- D1 +2 min 30 s: ukończono s05_sprzedaj
- D1 +3 min 0 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +13 min 0 s: ukończono s07_zobacz_rozbudowe
- D1 +13 min 0 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +15 min 0 s: koniec D1: 2 monet; 6 grządek; 2 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: ukończono s08_zbierz_zwykla
- D2 +0 min 30 s: ukończono s09_sprzedaj_zwykla
- D2 +1 min 0 s: ukończono s10_spokojny_powrot
- D2 +8 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +8 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +8 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +8 min 30 s: ukończono s13_drugi_zbior
- D2 +9 min 0 s: ukończono s14_dzien_drugi
- D2 +15 min 0 s: koniec D2: 14 monet; 6 grządek; 14 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +15 min 0 s: koniec D3: 26 monet; 6 grządek; 26 przychodu ze sprzedaży narastająco
- D4 +15 min 0 s: koniec D4: 38 monet; 6 grządek; 38 przychodu ze sprzedaży narastająco
- D5 +3 min 30 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 0; 8 grządek dostępnych
- D5 +15 min 0 s: koniec D5: 10 monet; 8 grządek; 50 przychodu ze sprzedaży narastająco
- D6 +15 min 0 s: koniec D6: 22 monet; 8 grządek; 62 przychodu ze sprzedaży narastająco
- D7 +15 min 0 s: koniec D7: 34 monet; 8 grządek; 74 przychodu ze sprzedaży narastająco

## 45 min/dzień, zero_zasobow

Salda na koniec D1…D7: 26, 62, 58, 94, 130, 166, 202. Przychód 242, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 5460; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 0
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 30 s: ukończono s03_podlej
- D1 +2 min 0 s: ukończono s04_zbierz
- D1 +2 min 30 s: ukończono s05_sprzedaj
- D1 +3 min 0 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +13 min 0 s: ukończono s07_zobacz_rozbudowe
- D1 +13 min 0 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +360 min 0 s: ukończono s08_zbierz_zwykla
- D1 +360 min 30 s: ukończono s09_sprzedaj_zwykla
- D1 +361 min 0 s: ukończono s10_spokojny_powrot
- D1 +735 min 0 s: koniec D1: 26 monet; 6 grządek; 26 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +735 min 0 s: koniec D2: 62 monet; 6 grządek; 62 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 22; 8 grządek dostępnych
- D3 +735 min 0 s: koniec D3: 58 monet; 8 grządek; 98 przychodu ze sprzedaży narastająco
- D4 +735 min 0 s: koniec D4: 94 monet; 8 grządek; 134 przychodu ze sprzedaży narastająco
- D5 +735 min 0 s: koniec D5: 130 monet; 8 grządek; 170 przychodu ze sprzedaży narastająco
- D6 +735 min 0 s: koniec D6: 166 monet; 8 grządek; 206 przychodu ze sprzedaży narastająco
- D7 +735 min 0 s: koniec D7: 202 monet; 8 grządek; 242 przychodu ze sprzedaży narastająco

## 90 min/dzień, zero_zasobow

Salda na koniec D1…D7: 60, 128, 160, 236, 312, 388, 464. Przychód 504, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 10860; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 0
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 30 s: ukończono s03_podlej
- D1 +2 min 0 s: ukończono s04_zbierz
- D1 +2 min 30 s: ukończono s05_sprzedaj
- D1 +3 min 0 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +13 min 0 s: ukończono s07_zobacz_rozbudowe
- D1 +13 min 0 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +18 min 0 s: ukończono s08_zbierz_zwykla
- D1 +18 min 30 s: ukończono s09_sprzedaj_zwykla
- D1 +19 min 0 s: ukończono s10_spokojny_powrot
- D1 +750 min 0 s: koniec D1: 60 monet; 6 grządek; 60 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +750 min 0 s: koniec D2: 128 monet; 6 grządek; 128 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 88; 8 grządek dostępnych
- D3 +750 min 0 s: koniec D3: 160 monet; 8 grządek; 200 przychodu ze sprzedaży narastająco
- D4 +750 min 0 s: koniec D4: 236 monet; 8 grządek; 276 przychodu ze sprzedaży narastająco
- D5 +750 min 0 s: koniec D5: 312 monet; 8 grządek; 352 przychodu ze sprzedaży narastająco
- D6 +750 min 0 s: koniec D6: 388 monet; 8 grządek; 428 przychodu ze sprzedaży narastająco
- D7 +750 min 0 s: koniec D7: 464 monet; 8 grządek; 504 przychodu ze sprzedaży narastająco

## 135 min/dzień, zero_zasobow

Salda na koniec D1…D7: 88, 184, 260, 378, 498, 618, 738. Przychód 778, zakup W2 40.
Trzy wprowadzenia r8 [aktywne sekundy]: 0, 600, 16260; minimalny odstęp 600 s; maks. nowości w przesuwanym oknie 600 s: 1. Osobno zapowiedź/udostępnienie funkcji #55: maks. 1 w takim oknie.

- D1 +0 min 0 s: 6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo 0
- D1 +0 min 0 s: ukończono s01_witaj
- D1 +0 min 30 s: ukończono s02_posadz
- D1 +1 min 30 s: ukończono s03_podlej
- D1 +2 min 0 s: ukończono s04_zbierz
- D1 +2 min 30 s: ukończono s05_sprzedaj
- D1 +3 min 0 s: ukończono s06_zasiej_zwykla
- D1 +10 min 0 s: wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu
- D1 +13 min 0 s: ukończono s07_zobacz_rozbudowe
- D1 +13 min 0 s: zapowiedź zablokowanej rozbudowy plot_expansion
- D1 +18 min 0 s: ukończono s08_zbierz_zwykla
- D1 +18 min 30 s: ukończono s09_sprzedaj_zwykla
- D1 +19 min 0 s: ukończono s10_spokojny_powrot
- D1 +765 min 0 s: koniec D1: 88 monet; 6 grządek; 88 przychodu ze sprzedaży narastająco
- D2 +0 min 0 s: samouczek udostępnia funkcję plot_expansion; zakup sprawdza dodatkowo r8/D3
- D2 +0 min 0 s: opcjonalny zakup odłożony: Day; darmowa uprawa pozostaje dostępna
- D2 +0 min 0 s: ukończono s12_powtorz_podlewanie
- D2 +0 min 30 s: ukończono s13_drugi_zbior
- D2 +1 min 0 s: ukończono s14_dzien_drugi
- D2 +765 min 0 s: koniec D2: 184 monet; 6 grządek; 184 przychodu ze sprzedaży narastająco
- D3 +0 min 0 s: ukończono s15_sprzedaz_dzien_trzeci
- D3 +0 min 30 s: ukończono s16_twoj_rytm
- D3 +1 min 0 s: KUPIONO para-08 [A1+A2], koszt 40, saldo 144; 8 grządek dostępnych
- D3 +765 min 0 s: koniec D3: 260 monet; 8 grządek; 300 przychodu ze sprzedaży narastająco
- D4 +765 min 0 s: koniec D4: 378 monet; 8 grządek; 418 przychodu ze sprzedaży narastająco
- D5 +765 min 0 s: koniec D5: 498 monet; 8 grządek; 538 przychodu ze sprzedaży narastająco
- D6 +765 min 0 s: koniec D6: 618 monet; 8 grządek; 658 przychodu ze sprzedaży narastająco
- D7 +765 min 0 s: koniec D7: 738 monet; 8 grządek; 778 przychodu ze sprzedaży narastająco
