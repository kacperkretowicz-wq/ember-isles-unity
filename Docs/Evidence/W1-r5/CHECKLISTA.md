# W1-r5 — checklista PASS/FAIL (nowy wynik 16.10.2026)

| Kryterium | Wynik / dowód |
|---|---|
| Stragan poza frontem i osią domu | PASS — G03 (10; 3,4), przesunięcie rzutowanej osi o 2,55u; poprzednie miejsce FAILuje nową regułę |
| Miejsce sprzedaży od drogi i klientów | PASS — zatoka przy P09 od NE/Okolicy, P05 do lady; 3,4 kratki od granicy działki |
| W4: footprint i dostęp | PASS jako rezerwacja — 2×1,2 kratki, front +y, wejście (11; 4,6), klient (11; 5,2); docelowego assetu jeszcze nie ma |
| Bez beczek / bez stodoły | PASS — zachowany wariant centralnej lady r4, bez nowego budynku |
| Kamienne drogi i połączenie ganku | PASS — P02 i materiał r4 bez zmiany; zmieniono wyłącznie P05 |
| 6 rabat, stół i inne obiekty r4 | PASS — JSON identyczny poza G03 i krzewem W431; 6 rabat w całości w kadrze, LayoutValidator |
| Skala i pivoty | PASS — 0,41 domu dla straganu, dom 778 px (1,000×); rejestr różni się wyłącznie opisem statusu straganu |
| Cienie i Y-sort | PASS — istniejący profil r4, kontrola renderu; nie deklarujemy ponownego pomiaru mediany 38,33% z r4 |
| Etykiety właściwych miejsc | PASS — Szklarnia przy G08 u góry, Para przy G09 u dołu; nowy test blokowanych pozycji |
| PlanLogicValidator / 10 etapów | PASS — 2045 PASS, 0 FAIL; PlanLogicValidator.json |
| SceneLogicLint / 10 etapów | PASS — 0 FAIL; jawne ostrzeżenie o niepełnym kupowanym bloku C w etapie 5 |
| Regresje straganu w C# i Pythonie | PASS — 4/4: stary ganek, zła rezerwacja W4, brak drogi, klient za ladą |
| Regresje rezerwacji dekoracji | PASS — 3/3: wyjście poza miejsce, błędna rezerwacja, nachodzące ozdoby |
| Render + etykiety | PASS — 291 PASS / 0 FAIL, final/renderchek.json |
| EditMode / LayoutValidator | PASS — 62/62, editmode.xml; testuje zgodność renderowanej kotwicy i footprintu oraz zachowanie transformów r4 |
| Python raportu | PASS — 4/4; python-tests.log |
| V3, PlanSceny, ImportedEmber, ProjectSettings, scena produkcyjna | PASS — 3308 plików, 0 zmian; final/source-integrity.json |
| T52: układ historyczny OWN i generowane ilustracje | Nie stosuje się do układu r5 — nadrzędne v3 oraz decyzje 13:14/13:21; historyczne obrazy otwarto z karty, nie są wzorcem układu |
| T52: produkcyjne UI, dotyk, telefon, animacje, profil gry | Niezweryfikowane w W1-r5 — niezapisany podgląd Camera.Render, bez Play Mode |
| Docelowy stragan i pełny odbiór W1 | NIE — W4 i odbiór właściciela oczekują; dom częściowo przesłania lewy bok tymczasowej markizy, trzeba uwzględnić to w nowym assetcie |

Ocena własna poprawki lokalizacji W1-r5: **TAK**. Pełny odbiór W1: **NIE** zgodnie z decyzją Kacpra 13:14. Brak zewnętrznej oceny Gemini/Antigravity i akceptacji właściciela; wyniki automatów ich nie zastępują.
