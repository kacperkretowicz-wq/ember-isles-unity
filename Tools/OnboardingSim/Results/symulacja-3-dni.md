# Symulacja samouczka D1–D3 — nowy wynik, 16.10.2026

Deterministyczny model prowadzenia; bez Unity. Stan początkowy z samouczek-konfiguracja.json. Profile: 15 = 1×15 min o 09:00; 45 = 3×15 min o 09/15/21; 90 = 3×30 min o 09/15/21. Dzień to kolejne 24 h wieku ogrodu. Jedna akcja co 30 s; jedna sztuka plonu na zbiór. Wzrost trwa offline, zbiór i sprzedaż wyłącznie w sesji. Restart DTO przy każdym zakończeniu kroku i między sesjami.

To nie jest prognoza balansu ani walidacja kolejki klientek z PR#48. Model przyjmuje gotową darmową studnię, brak stresu, brak limitu magazynu i klienta co 120 s. Cen produkcyjnych nie odczytuje ani nie zapisuje. Wariant zerowych zasobów zeruje monety, zwykłe nasiona i wodę po przydziale; zachowuje jedyny kupon prezentu. Powrót bez zasobów sprawdza darmową stokrotkę, studnię i Później.

| Profil | Wariant | Koniec prowadzenia | Utknął | Maks. celów | Nowe systemy/wywołanie | Systemy łącznie | Monety* | Grządki | Rozbudowa odłożona |
|---:|---|---|---|---:|---:|---:|---:|---:|---|
| 15 | start | D3 09:00:30 | nie | 1 | 1 | 3 | 38 | 6 | tak |
| 45 | start | D3 09:00:30 | nie | 1 | 1 | 3 | 110 | 6 | tak |
| 90 | start | D3 09:00:30 | nie | 1 | 1 | 3 | 182 | 8 | nie |
| 15 | zero_zasobow | D3 09:00:30 | nie | 1 | 1 | 3 | 26 | 6 | tak |
| 45 | zero_zasobow | D3 09:00:30 | nie | 1 | 1 | 3 | 98 | 6 | tak |
| 90 | zero_zasobow | D3 09:00:30 | nie | 1 | 1 | 3 | 168 | 8 | nie |

*Monety są wyłącznie wynikiem modelowych cen wejściowych; nie prognozą istniejącej ekonomii.

Utknął = brak ścieżki do obowiązkowego celu po uwzględnieniu timera, darmowej uprawy/studni i Później, albo nieukończenie prowadzenia w dostępnych sesjach trzech dni. Oczekiwanie na D2/D3, wzrost i odstęp aktywny jest raportowane osobno. W tej próbie brak nieskończonej blokady nie dowodzi braku wszystkich softlocków w grze.

## 15 min/dzień — start

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:00: ukończono s03_podlej
- D1 09:01:30: ukończono s04_zbierz
- D1 09:02:00: ukończono s05_sprzedaj
- D1 09:02:30: ukończono s06_zasiej_zwykla
- D1 09:12:30: ukończono s07_zobacz_rozbudowe
- D1 09:12:30: zapowiedź zablokowanego obiektu plot_expansion
- D2 09:00:00: ukończono s08_zbierz_zwykla
- D2 09:00:30: ukończono s09_sprzedaj_zwykla
- D2 09:01:00: ukończono s10_spokojny_powrot
- D2 09:07:30: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:07:30: rozbudowa_odlozona: brak monet; darmowa pętla pozostaje dostępna
- D2 09:07:30: pominięto opcjonalny zakup s11_para_lub_pozniej
- D2 09:07:30: ukończono s12_powtorz_podlewanie
- D2 09:08:00: ukończono s13_drugi_zbior
- D2 09:08:30: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=120, IntroductionGap=360, Day=360.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.

## 45 min/dzień — start

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:00: ukończono s03_podlej
- D1 09:01:30: ukończono s04_zbierz
- D1 09:02:00: ukończono s05_sprzedaj
- D1 09:02:30: ukończono s06_zasiej_zwykla
- D1 09:12:30: ukończono s07_zobacz_rozbudowe
- D1 09:12:30: zapowiedź zablokowanego obiektu plot_expansion
- D1 15:00:00: ukończono s08_zbierz_zwykla
- D1 15:00:30: ukończono s09_sprzedaj_zwykla
- D1 15:01:00: ukończono s10_spokojny_powrot
- D2 09:00:00: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:00:00: rozbudowa_odlozona: brak monet; darmowa pętla pozostaje dostępna
- D2 09:00:00: pominięto opcjonalny zakup s11_para_lub_pozniej
- D2 09:00:00: ukończono s12_powtorz_podlewanie
- D2 09:00:30: ukończono s13_drugi_zbior
- D2 09:01:00: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=120, Day=4320.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.

## 90 min/dzień — start

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:00: ukończono s03_podlej
- D1 09:01:30: ukończono s04_zbierz
- D1 09:02:00: ukończono s05_sprzedaj
- D1 09:02:30: ukończono s06_zasiej_zwykla
- D1 09:12:30: ukończono s07_zobacz_rozbudowe
- D1 09:12:30: zapowiedź zablokowanego obiektu plot_expansion
- D1 09:17:30: ukończono s08_zbierz_zwykla
- D1 09:18:00: ukończono s09_sprzedaj_zwykla
- D1 09:18:30: ukończono s10_spokojny_powrot
- D2 09:00:00: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:00:00: zakupiono_i_udostepniono_parę_grządek
- D2 09:00:00: ukończono s11_para_lub_pozniej
- D2 09:00:30: ukończono s12_powtorz_podlewanie
- D2 09:01:00: ukończono s13_drugi_zbior
- D2 09:01:30: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=270, Day=9540.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.

## 15 min/dzień — zero_zasobow

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:30: ukończono s03_podlej
- D1 09:02:00: ukończono s04_zbierz
- D1 09:02:30: ukończono s05_sprzedaj
- D1 09:03:00: ukończono s06_zasiej_zwykla
- D1 09:13:00: ukończono s07_zobacz_rozbudowe
- D1 09:13:00: zapowiedź zablokowanego obiektu plot_expansion
- D2 09:00:00: ukończono s08_zbierz_zwykla
- D2 09:00:30: ukończono s09_sprzedaj_zwykla
- D2 09:01:00: ukończono s10_spokojny_powrot
- D2 09:08:00: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:08:00: rozbudowa_odlozona: brak monet; darmowa pętla pozostaje dostępna
- D2 09:08:00: pominięto opcjonalny zakup s11_para_lub_pozniej
- D2 09:08:00: ukończono s12_powtorz_podlewanie
- D2 09:08:30: ukończono s13_drugi_zbior
- D2 09:09:00: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=90, IntroductionGap=390, Day=330.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.

## 45 min/dzień — zero_zasobow

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:30: ukończono s03_podlej
- D1 09:02:00: ukończono s04_zbierz
- D1 09:02:30: ukończono s05_sprzedaj
- D1 09:03:00: ukończono s06_zasiej_zwykla
- D1 09:13:00: ukończono s07_zobacz_rozbudowe
- D1 09:13:00: zapowiedź zablokowanego obiektu plot_expansion
- D1 15:00:00: ukończono s08_zbierz_zwykla
- D1 15:00:30: ukończono s09_sprzedaj_zwykla
- D1 15:01:00: ukończono s10_spokojny_powrot
- D2 09:00:00: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:00:00: rozbudowa_odlozona: brak monet; darmowa pętla pozostaje dostępna
- D2 09:00:00: pominięto opcjonalny zakup s11_para_lub_pozniej
- D2 09:00:00: ukończono s12_powtorz_podlewanie
- D2 09:00:30: ukończono s13_drugi_zbior
- D2 09:01:00: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=90, Day=4320.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.

## 90 min/dzień — zero_zasobow

- D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek
- D1 09:00:00: ukończono s01_witaj
- D1 09:00:30: ukończono s02_posadz
- D1 09:01:30: ukończono s03_podlej
- D1 09:02:00: ukończono s04_zbierz
- D1 09:02:30: ukończono s05_sprzedaj
- D1 09:03:00: ukończono s06_zasiej_zwykla
- D1 09:13:00: ukończono s07_zobacz_rozbudowe
- D1 09:13:00: zapowiedź zablokowanego obiektu plot_expansion
- D1 09:18:00: ukończono s08_zbierz_zwykla
- D1 09:18:30: ukończono s09_sprzedaj_zwykla
- D1 09:19:00: ukończono s10_spokojny_powrot
- D2 09:00:00: dostępna funkcja plot_expansion (nie oznacza zakupu)
- D2 09:00:00: zakupiono_i_udostepniono_parę_grządek
- D2 09:00:00: ukończono s11_para_lub_pozniej
- D2 09:00:30: ukończono s12_powtorz_podlewanie
- D2 09:01:00: ukończono s13_drugi_zbior
- D2 09:01:30: ukończono s14_dzien_drugi
- D3 09:00:00: ukończono s15_sprzedaz_dzien_trzeci
- D3 09:00:30: ukończono s16_twoj_rytm

Oczekiwanie w aktywnych sesjach [s]: ActiveTime=570, warunek_lub_wzrost=270, Day=9510.
Dochód offline: 0; oczekujące intencje nagród: 0; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: 1.
