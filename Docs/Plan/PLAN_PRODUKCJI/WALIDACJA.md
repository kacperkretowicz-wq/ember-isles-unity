# Walidacja pakietu planowania

Wynik: **PASS**. Odczyt: 2026-10-14T13:48:42+02:00.

36/36 kontroli technicznych dokumentacji zakończonych poprawnie.

Zakres: dokumenty i tabele w tym folderze. Nie uruchomiono gry, testów Unity ani buildów. Wynik nie potwierdza gotowości gry, jakości animacji na telefonie, licencji wszystkich zasobów ani działania usług.

| Kontrola | Wynik | Szczegóły |
|---|---|---|
| Wszystkie wymagane dokumenty | PASS | 8 dokumentów tematycznych, STATE, indeks i instrukcje folderu |
| Rozdziały 1–30 bez luk | PASS | 30 |
| Spis treści zgodny z rozdziałami | PASS | Zgodne |
| Zakończenie dokumentu | PASS | Zgodne |
| Brak niewypełnionych pól generacji | PASS | Zgodne |
| 26 wymaganych propozycji w odpowiednich rozdziałach | PASS | Zgodne |
| 28 decyzji, 10 otwartych rozstrzygnięć i Aktualizacja 14.10 | PASS | Zgodne |
| 52 karty T00–T51 bez luk i duplikatów | PASS | Zgodne |
| Każda karta ma autora, moc, pliki, kroki, odbiór i zależności | PASS | Zgodne |
| Wszystkie zależności wskazują istniejące karty | PASS | Zgodne |
| Zależności nie tworzą cykli | PASS | Zgodne |
| MVP nie jest blokowane kartami po premierze | PASS | Zgodne |
| Pasieka wymaga playtestu T40 | PASS | Zgodne |
| Pełny eksport 66 gatunków | PASS | Zgodne |
| Gatunki obecne w obu tabelach biblii | PASS | Zgodne |
| 100 kolejnych poziomów z rosnącymi progami | PASS | Zgodne |
| Wszystkie poziomy i tytuły obecne w biblii | PASS | Zgodne |
| 4 parcele, 4 poziomy domu i 3 szklarni | PASS | Zgodne |
| 6 minigier i 10 kanonicznych placementów | PASS | Zgodne |
| Odczytane ID i pięć pól JS / Unity bez różnic | PASS | Porównanie danych, nie test wykonania reguł C# |
| Liczba wierszy siedmiu rejestrów CSV | PASS | {"rosliny.csv": 66, "madrosc-1-100.csv": 100, "unity-png.csv": 524, "kandydaci-do-importu.csv": 1316, "materialy-wejsciowe.csv": 15, "symulacja-uproszczona.csv": 18, "pokrycie-wymagan.csv": 90} |
| Bilans uproszczonej symulacji | PASS | Zgodne |
| Równe zasoby dla kosmetyku przy tym samym czasie | PASS | Zgodne |
| Macierz wymagań wskazuje istniejące dokumenty i karty | PASS | 90 przypisań; pokrycie semantyczne oceniono przy redakcji, nie automatycznie z samego CSV |
| Pełny budżet 1000 = 3 zużyte + 997 pozostałe | PASS | Zgodne |
| Usunięta produkcja wycofanej postaci | PASS | Zgodne |
| Cały Inbox i pominięte rodziny opisane | PASS | Zgodne |
| T45 przeniesione do F2 | PASS | Zgodne |
| Wersja 1.0, produkty, role i Canvas mają instrukcje | PASS | Zgodne |
| 15 oryginalnych wejść zachowało SHA256 | PASS | Zgodne |
| 8 kontrolowanych plików Unity zachowało SHA256 | PASS | Scena, instrukcje, NativeGarden, SaveRepository, manifest i ustawienia; nie jest to pełny audyt wszystkich plików Unity |
| Źródła wyeksportowanych danych zachowały SHA256 | PASS | 8 modułów JS |
| Wszystkie 10 obrazów ma wpis w instrukcji assetów | PASS | Zgodne |
| Wewnętrzne odnośniki prowadzą do plików | PASS | 32 odnośników;  |
| Liczba kolumn tabel Markdown jest spójna | PASS | Zgodne |
| Pliki UTF-8 bez utraconych znaków U+FFFD/NUL | PASS | Zgodne |

## Odbiór redakcyjny i granice dowodu

- Porównano końcowe dopiski z pierwotnymi wymaganiami. Plan usuwa sterowanie awatarem, zachowuje istniejące dobre zasoby i kieruje pracę na animacje, logikę oraz dotyk.
- Aktualizacja 14.10 obejmuje osiem punktów właściciela i nową koncepcję. Zachowano rozdziały 1–30 i stare ID zadań, dopisano T49–T51, T45 przeniesiono do F2. Macierz 90 wymagań wskazuje dokument, rozdział i przyszłe zadanie.
- Spis wejściowy D urywa się przy rozdziale 4; rekonstrukcja 5–30 i kontroli E7 jest jawna. Liczby 66 gatunków, 100 poziomów i 524 PNG pochodzą z aktualnego odczytu, nie ze starszego opisu.
- Model ekonomii jest uproszczony i odtwarzalny. Pełny balans, nowe testy JS/C#, prawdziwy telefon, animacje A/B, IAP, chmura i licencje pozostają zadaniami implementacji.
- Hash wejść dowodzi zachowania 15 dostarczonych plików, w tym dopisanej koncepcji. Stare 14 hashy zachowano. Hash ośmiu plików Unity jest nowym punktem odniesienia na czas tej edycji; nie jest kontrolą normalnego profilu ani całego dysku.

## Odtworzenie

```powershell
node PLAN_PRODUKCJI/narzedzia/eksport_danych.mjs
python PLAN_PRODUKCJI/narzedzia/uzupelnij_tabele.py
python PLAN_PRODUKCJI/narzedzia/waliduj_plan.py
```

Skrypty zapisują tylko pliki planu. Nie uruchamiaj ponownie inwentaryzacji jako sposobu ukrycia różnic źródłowych: `stan-odczytu.json` i hashe wejść są punktem odniesienia z tej sesji.

## Pliki dokumentacji

| Plik | Bajty | SHA256 |
|---|---:|---|
| 00_ZACZNIJ_TUTAJ.md | 3622 | `fe84366ba4e35429aa513f421875e31e36719babc5e03f4ce474d01f47237b0f` |
| AGENTS.md | 2114 | `cb0f29af1100bdb4da72135baf123470df3ee11cf24a90d60b6942a7d5890bb2` |
| PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md | 16019 | `377eb8f81da949adf09f1105a76f541742d169ce74cef240428dbea641dde787` |
| PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md | 120369 | `863f720fa215c7912a8dceae35c4aa4f497c46269e7e2edcad5bf04b82cda7ff` |
| PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md | 41928 | `0e6308070b56ade8ff3e7e2223bc09ed207d91d5139775f777653f32cef606ff` |
| PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md | 11158 | `92717b3cf8e498fd17573b76be3ddf70dfd95a33c0175f20629bd5062397c357` |
| PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md | 12837 | `f6dd585163e6636715af2379205e8930cb2c6fd20949fdd60b358e763638c06d` |
| PLAN_PRODUKCJI/06_QA_I_ODBIOR.md | 11885 | `46b799eecc9c2619b824c94467073742c57291f4f8748bfcc13102cc1b3e2a8b` |
| PLAN_PRODUKCJI/07_KONTEKST_UNITY.md | 6164 | `bf44df45d0daddb29529ab34c9b5de9841e9cea6e3bfb3a5adce45f991ade3ed` |
| PLAN_PRODUKCJI/08_ZRODLA_I_WERYFIKACJA.md | 7393 | `8bd360da1de4440d72cb9a759139517e0532dfd71231cd58d6a5076e4f4aa074` |
| PLAN_PRODUKCJI/STATE.md | 2227 | `6d3c9e73b6bee7a95fecae3116153a97c94dd9e77a6930cc9b93e37254470d4f` |
