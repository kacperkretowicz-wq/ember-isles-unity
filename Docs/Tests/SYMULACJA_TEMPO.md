# Symulacja tempa — pierwsze 3 dni i kontrola tygodnia (16.10.2026)

> **Uwaga (16.10, odblokowania mapy):** liczby poniżej to wynik PR #48. Odpoczynek Haliny (45 min po oddanej prośbie) i poprawka symulatora (gracz robi prośby Haliny) trochę je zmieniają — np. rozsądny gracz 90 min: D3 1766 → 1992 monet, poziom 5 w D3 (180 min) → D2 (166 min). Aktualne liczby i porównanie: [SYMULACJA_ODBLOKOWANIA.md §7](SYMULACJA_ODBLOKOWANIA.md). Strażnik tempa (`CoreTempoTests`) nadal przechodzi.

Dokończony wycinek T24 porównuje zasady sprzed modelu, obecny model ekonomii i **hipotetyczną kolejkę klientek**. Kolejka działa tylko w symulatorze; nie została wdrożona do gry. Liczby poniżej są nowym wynikiem .NET z kodu po wznowieniu pracy Claude. Parametry modelu pozostają propozycją do odbioru właściciela.

**Nowa walidacja: 51/51 testów offline PASS. Unity EditMode: próba zablokowana przez środowisko, bez XML i bez nowego PASS.** Historyczne 152/152 z `editmode-run2.xml` dotyczy stanu przed kolejką i nowymi testami.

## Metoda i odtwarzanie

- Jeden deterministyczny seed `31051987`, 15 wariantów, 7 dni. Godzinowe przekroje D1/D2/D3 to 24/48/72 h od startu D1 o 08:00; stan zapisujemy przed akcjami kolejnej sesji. Poziom 5 „D3, 180 min” oznacza początek trzeciego dnia, a nie stan na koniec doby.
- Osobne pełne przebiegi 3-dniowe wszystkich trzech profili klientek są porównywane bajt w bajt z pierwszymi 72 h przebiegów tygodniowych (`ThreeDayCustomerRunMatchesWeekPrefixAndReducesCash`).
- `bash Tools/Tempo/run-offline.sh` używa lokalnego .NET 8 z Unity i NUnit z `Library/PackageCache`, bez instalacji ani pobierania. Wyniki: `/tmp/ogrodek-tempo-offline/sim`; `OGRODEK_SIM_OUT` pozwala wskazać inny katalog. To 51 testów czystych reguł, bez klas kompilowanych wyłącznie w Unity, m.in. parity, sceny i zapisu JsonUtility.
- Raporty: [pierwsze 3 dni CSV](symulacja-tempo-3-dni.csv), [7 dni CSV](symulacja-tempo.csv), [szczegóły i nowości](SYMULACJA_TEMPO_TABELE.md). CSV ma również narastające źródła przychodów, wydatki i liczniki klientek. Bilans każdego przekroju oraz brak wypłat i obsługi klientek offline sprawdza test.
- Legacy odtwarza zasady `claude/testy-rdzenia @ 2138092` po poprawce K1. Test porównuje sześć wcześniejszych profili z `symulacja-3-dni-przed-t24.csv`; zachowano ten wzorzec bez zmian. Historyczny `symulacja-3-dni.csv` sprzed K1 nie jest nowym wynikiem.
- Obecne reguły są wywoływane przez refleksję. Zgodność ze sceną NativeGarden ma historyczny test parity; po tej zmianie nie udało się ponownie uruchomić go w Unity. **Nie stwierdzamy nowej zgodności .NET ↔ Unity.**

Profile: 90 min = 08:00/30, 13:00/20, 20:00/40; 135 min = 08:00/45, 12:00/20, 16:00/30, 20:00/40; 60 min = 08:00/30 i 16:30/30; **30 min = 09:00/10, 15:00/10, 21:00/10**, czyli godziny i czas z biblii r.3.4. Oszczędny, rozrzutny i klikacz używają profilu 135 min. P2 zaczyna tylko z odkrytą stokrotką. Bazowy stan profilu i stała pogoda pochodzą z istniejącego symulatora; to nie nowy odbiór startu gry po decyzjach właściciela.

## Wynik pierwszych 3 dni — potwierdzone uruchomieniem .NET

| Wariant | Min. gry D3 | Monety D1 / D2 / D3 | Poziomy D1 / D2 / D3 | Rabaty D1 / D2 / D3 | Gatunki D3 | Koszyk D3 |
|---|---:|---|---|---|---:|---:|
| przed T24: rozsądny 90 min | 270 | 4 / 4456 / 8912 | 9 / 13 / 16 | 22 / 24 / 24 | 30 | 0 |
| przed T24: 1 h dziennie | 180 | 59 / 914 / 4320 | 7 / 10 / 12 | 14 / 24 / 24 | 30 | 0 |
| przed T24: aktywny 135 min | 405 | 1569 / 8335 / 14858 | 11 / 16 / 19 | 24 / 24 / 24 | 30 | 0 |
| przed T24: 30 min dziennie | 90 | 25 / 59 / 4487 | 5 / 9 / 12 | 12 / 22 / 24 | 29 | 2 |
| rozsądny 90 min | 270 | 500 / 873 / 1766 | 3 / 4 / 6 | 8 / 10 / 10 | 21 | 0 |
| 1 h dziennie | 180 | 204 / 509 / 671 | 2 / 3 / 4 | 8 / 8 / 10 | 17 | 0 |
| aktywny 135 min | 405 | 816 / 2004 / 2968 | 4 / 6 / 7 | 10 / 10 / 10 | 23 | 0 |
| oszczędny 135 min | 405 | 769 / 1621 / 2573 | 3 / 5 / 6 | 8 / 10 / 10 | 28 | 0 |
| rozrzutny 135 min | 405 | 154 / 640 / 966 | 2 / 3 / 4 | 8 / 8 / 10 | 16 | 0 |
| start wg planu (P2) 90 min | 270 | 600 / 1306 / 2255 | 3 / 5 / 6 | 8 / 10 / 10 | 20 | 0 |
| klikacz 135 min | 405 | 292 / 549 / 761 | 2 / 3 / 3 | 8 / 8 / 8 | 16 | 0 |
| 30 min dziennie | 90 | 102 / 388 / 702 | 2 / 3 / 4 | 8 / 8 / 10 | 15 | 0 |
| co jeśli klientki: rozsądny 90 min | 270 | 25 / 413 / 550 | 3 / 5 / 6 | 8 / 10 / 10 | 19 | 128 |
| co jeśli klientki: aktywny 135 min | 405 | 209 / 589 / 1627 | 4 / 6 / 8 | 10 / 10 / 10 | 23 | 235 |
| co jeśli klientki: 30 min | 90 | 0 / 41 / 243 | 2 / 3 / 5 | 8 / 8 / 10 | 16 | 52 |

We wszystkich wariantach modelu i klientek: 0 wykrytych problemów stanu, 0 minut softlocka, ukończona sprzedaż samouczka. Zerowe saldo klientek przy 30 min w D1 nie blokuje gry: pozostają uprawy i darmowa stokrotka. Detektor softlocka nie mierzy subiektywnej atrakcyjności ani dostępności każdej planowanej funkcji.

## Rozliczenie monet po 3 dniach

| Wariant | Sprzedaż* | Halina | Fabuła | Awanse | Nasiona | Pary | Saldo D3 | Klientki obsłużone / odprawione / odeszły |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| przed T24: rozsądny 90 min | 10447 | 36 | 60 | 675 | −626 | −1800 | 8912 | 0 / 0 / 0 |
| rozsądny 90 min | 2710 | 235 | 60 | 100 | −1339 | −120 | 1766 | 0 / 0 / 0 |
| co jeśli klientki: rozsądny 90 min | 527 | 921 | 150 | 100 | −1148 | −120 | 550 | 26 / 6 / 0 |
| 30 min dziennie | 1169 | 264 | 60 | 45 | −836 | −120 | 702 | 0 / 0 / 0 |
| co jeśli klientki: 30 min | 226 | 580 | 150 | 70 | −783 | −120 | 243 | 8 / 2 / 0 |
| aktywny 135 min | 4383 | 285 | 60 | 135 | −1895 | −120 | 2968 | 0 / 0 / 0 |
| co jeśli klientki: aktywny 135 min | 770 | 1656 | 150 | 175 | −1124 | −120 | 1627 | 39 / 7 / 0 |

\* Sprzedaż obejmuje też jednorazową wypłatę Basi z samouczka, także w profilu klientek. Każdy wiersz spełnia: **120 + sprzedaż + Halina + fabuła + awanse − nasiona − pary = saldo** (królik = 0 w tych profilach). W CSV jest również kolumna królika dla klikacza.

Dla 90 min/dzień kolejka obniża saldo D3 z **1766 do 550** (−68,9%), sprzedaż z 2710 do 527, ale wpływy od Haliny rosną z **235 do 921**. To 54,2% wszystkich przychodów wariantu klientek w D3. Koszyk ma już 128 niesprzedanych sztuk. Po tygodniu: Halina 1969 monet wobec 1673 ze sprzedaży i 519 sztuk w koszyku.

**Korekta wcześniejszego wniosku o luce monet:** 1766/4742 przy 90 min/dzień nie można uznać za 3–5× przekroczenie celu 288/576 z modelu planistycznego 30 min/dzień. Biblia r.3.4 sama zastrzega, że jej saldo nie prognozuje typowego gracza: liczy tylko sześć rabat rzodkiewki, bez stresu, jakości, rozbudowy i nagród. Przy tej samej długości i godzinach sesji nowy model daje **702/3275** w D3/D7 (2,44×/5,69× modelu planistycznego), a klientki **243/189** (0,84×/0,33×). Pozostałe założenia nadal się różnią. Luka i ryzyko niedoboru monet wymagają pomiaru; wyniki nie dowodzą, że same ceny albo sama kolejka wystarczą.

## Co dokładnie oznacza „co jeśli” — założenia, nie port do gry

Reguły kolejki porównano z lokalnym źródłem `src/core/garden/stall.js` (bank web tylko do odczytu):

- Otwarcie po 2 zbiorach; na starcie 2 miejsca, odstęp 22 min i mnożnik 1,50–1,80. Sława 30/100 daje 3/4 miejsca, odstępy 15/10 min i bazowe mnożniki 1,70/1,90 (+ losowe 0–0,30). **Sława jest uproszczeniem z tego JS; nie zastępuje planowanego powiązania miejsc z poziomem domu.**
- Życzenia z koszyka z prawdopodobieństwem 75%, inaczej dostępne uprawy. Najtańsze partie są zużywane najpierw; zapłata jest jednorazowa i zaokrąglana jak dodatnie `Math.round` JS. Przepełnienie monet pozostawia towar i klientkę.
- Cierpliwość 8 h usuwa tylko klientkę, której życzenia nie można spełnić. Przy braku towaru gracz odprawia ją, jeżeli gatunek nie rośnie; przyspiesza to następne przyjście do maks. 4 min. Po obsłudze odstęp skraca się do 60% bazowego.
- Źródłowy algorytm po długiej przerwie dodaje **jedną** zaległą klientkę podczas rozliczenia, z czasem przyjścia najwyżej godzinę wstecz. Nie zakładamy, że pusty stragan automatycznie wypełnia się do limitu offline. Czekanie nie sprzedaje plonów ani nie wypłaca monet.
- Zachowano sprzedaż samouczka Basi i prośby Haliny. Halina ma priorytet przed klientkami i jest sprawdzana także po sprzedaży; nowe prośby powstają natychmiast. Koszykowy profil sprzedaje bez limitu klientek, rezerwując potrzebne sztuki dla aktualnej prośby.
- **Zmienia się też decyzja gracza:** przy co najmniej 8 sztukach gatunku w koszyku nie dokupuje jego płatnych nasion. Nie jest to limit spiżarni; darmowe i już posiadane nasiona nadal wolno sadzić. Dlatego porównanie mierzy kolejkę wraz z adaptacją strategii, nie sam izolowany limit sprzedaży.
- Pominięto produkty przetworzone/zwierzęce, napiwki Rosy i źródłowe +6 Mądrości za obsługę. Nie wdrożono popytu, sezonów, rozbudowy domu ani odstępu między prośbami. To jawny wariant badawczy ekonomii monet, nie pełna zgodność z JS.

## Tydzień i tempo nowości

| Wariant | Monety D7 | Poziom D7 | Rabaty D7 | Koszyk D7 |
|---|---:|---:|---:|---:|
| przed T24: rozsądny 90 min | 27772 | 24 | 24 | 0 |
| rozsądny 90 min | 4742 | 9 | 10 | 0 |
| co jeśli klientki: rozsądny 90 min | 1401 | 10 | 12 | 519 |
| 30 min dziennie | 3275 | 8 | 10 | 0 |
| co jeśli klientki: 30 min | 189 | 7 | 10 | 357 |
| aktywny 135 min | 8330 | 11 | 12 | 0 |
| co jeśli klientki: aktywny 135 min | 4539 | 12 | 12 | 558 |

Dla obecnego modelu 90 min: poziom 5 w D3 (180. minuta gry), 7 zdarzeń w **3 chwilach** pierwszej godziny po samouczku, 8 chwil z nowością do 180. minuty; mediana odstępu 17 min. Legacy: 24 zdarzenia w **6 chwilach**, mediana 9 min i maks. 6 nowych rzeczy naraz bez awansu. Wcześniejszy raport mieszał „zdarzenie” z „chwilą”. Nowe tabele pokazują obie liczby.

Przyjęty strażnik testowy dopuszcza ≤7 chwil i ≤14 zdarzeń w pierwszej godzinie, ≤3 nowości naraz bez awansu, 8–14 chwil do 180. minuty dla profili rozsądnych, poziom 5 nie w D1 i 8–10 rabat w tygodniu (dla 135 min dopuszczono 12). To **założenia testu i tolerancje**, nie potwierdzony odbiór rytmu co 10–15 min. Cztery planowane funkcje bez kodu odjęto od docelowej liczby 12–18; dopisanie ich do planu nie oznacza implementacji. Dla profili innych niż rozsądny nie badamy dolnego limitu liczby nowości. Strażnik wykrywa stare tempo także po samym limicie indywidualnych zdarzeń, nie tylko po liczbie chwil.

Obecny model spełnia te tolerancje we wszystkich ośmiu profilach, a wszystkie cztery Legacy mają naruszenia. **Wariant klientek 90 min narusza cel rabat: 12 zamiast maks. 10 w D7.** Niższe saldo nie oznacza wolniejszego postępu: życzenia i prośby zmieniają zasiewy, Mądrość oraz nagrody. Nie rozluźniono progów, aby ukryć to naruszenie. `ModelTempoMeetsThePlan` sprawdza obecny model; hipotetyczne naruszenia są wypisane osobno w raporcie.

## Walidacja i ograniczenia

- **.NET: 51 PASS, 0 FAIL, 0 pominiętych w skompilowanym podzbiorze** — [log](../Evidence/TEMPO/offline-final.log). Trzy nowe testy pokrywają kolejkę, sprzedaż i zgodność 3 dni z tygodniem; istniejący test kontroli stanu rozszerzono o bilans i brak wypłat offline. Lokalne narzędzie jest w `Tools/Tempo/`.
- **Unity: NIEZWERYFIKOWANE dla nowych zmian.** Próba pełnego EditMode przez `flock -n /workspace/koordynacja/unity-batch.lock`, `HOME=/home/box`, `DISPLAY=:3`, `-force-glcore -batchmode`; RAM available 10 GB (>4). Lock został uzyskany, Unity 6000.6.5f1 wystartowało, ale zakończyło się kodem 1: błąd połączenia z klientem licencji i brak dostępu do X display `:3`, dodatkowo „unable to open database file”. XML nie powstał. [Log próby](../Evidence/TEMPO/unity-final-editmode-final.log), polecenie i pamięć są w tym samym katalogu. Nie zmieniano wymaganych flag, nie uruchamiano innego Editora.
- Wynik 152/152 w [historycznym XML](../Evidence/TEMPO/editmode-run2.xml) pozostaje dowodem poprzedniej wersji. Nie rozszerzamy go na nowe testy.
- To jeden seed, 3/7 dni i bieżący katalog 30 upraw gruntu. Nie wykonano pełnego odbioru T24: 100 seedów × 3 profile × 90 dni, katalog 22 gatunków 1.0, szklarnia, nawozy i percentyle D14–D90. Nie mierzono retencji ani odbioru wizualnego.
- W profilu 90 min koszyk zatrzymuje fabułę w rozdziale 2 „Bukiet na sprzedaż” (brak zdarzenia `sell` w odwzorowanej sprzedaży koszyka), a klientki w rozdziale 3 „Ogród pełen gości” (m.in. wymagane dekorowanie). Wynik 60/150 monet fabuły odzwierciedla tę różnicę; nie dowodzi ukończenia całej fabuły.

## Wnioski do decyzji

1. Model mocno ogranicza stare tempo: 90 min/dzień daje poziom 5 w D3 i 10 rabat w D7, zamiast poziomu 5 w D1 i 24 rabat w D3.
2. Kolejka zmniejsza gotówkę, lecz przekierowuje zarobek i Mądrość do Haliny; trzeba razem zmierzyć częstotliwość próśb i nagrody.
3. Nie ma jednego poprawnego mnożnika „luki monet”: porównywać te same sesje oraz osobno wpływ jakości, rozbudowy, nasion i nagród. Przy 30 min kolejka ma tylko 189 monet w D7.
4. Kolejka 90 min gromadzi 519 niesprzedanych sztuk i pozwala na 12 rabat po tygodniu. Limit przechowywania i próg rozbudowy wymagają osobnego strojenia; nie wdrożono ich w ramach dokończenia symulatora.
5. Testy czystych reguł są zielone, lecz brak nowego Unity XML i pełnej wieloseedowej symulacji oznacza, że to materiał do draft PR i decyzji, nie pełny odbiór T24.
