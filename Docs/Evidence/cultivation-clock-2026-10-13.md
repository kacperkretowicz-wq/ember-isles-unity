# Zapisany zegar uprawy Unity — 13.10.2026

## Wdrożone zachowanie

`GardenCultivationClock` rozlicza wilgotność i wzrost z zapisanego zegara UTC. Żądania
rozliczenia podczas gry, po wczytaniu, po wznowieniu aplikacji i przed czynnościami
uprawy korzystają z tej samej funkcji. Zapis przechowuje `lastSimAtMs`, `lastSeenAtMs`
i `skippedMs`; klatki renderowania nie wyznaczają wzrostu.

- Całe kroki 5000 ms, pogoda i lokalna godzina pobierane ze środka kroku.
- Maksymalnie 72 h rozliczenia; nadmiar nieobecności trafia do `skippedMs`.
- Cofnięcie zegara do 7 dni włącznie czeka. Większe cofnięcie kotwiczy zegar na teraz
  i przesuwa przyszły termin studni dokładnie jak `resilience.js`.
- Urlop istnieje w modelu zegara: pomija czas bez wzrostu/wilgotności, bez nowego
  przycisku ani deklaracji pełnego portu ustawień.
- Dotychczasowy zapis bez zegara zachowuje rabaty, rośliny, monety, plony, nasiona,
  Kronikę, zamówienia i bukiety. Zegar zaczyna się przy pierwszym odczycie nowej
  wersji; nie przyznaje wymyślonego wzrostu za wcześniejszą nieobecność.
- Schema 3 dodaje zegar i historię. Nie zmieniono typów istniejących pól ani pliku
  profilu. `GardenSaveRepository` nadal odrzuca przyszłe schematy i odzyskuje
  poprawny `.bak` po uszkodzeniu zegara lub nakładających się przedziałach pogody.

Pogoda w tym wycinku pozostaje lokalną demonstracją przełącznika deszczu. Przedziały
`observed-demo` dokumentują faktycznie obserwowane okresy działania aplikacji.
Zmiana przełącznika nie nadpisuje minionych przedziałów. Nieobserwowany okres offline
korzysta z oryginalnej łagodnej pogody zastępczej: 18°C, brak deszczu, wiatr 8,
zachmurzenie 45. To nie jest pobranie prawdziwej prognozy ani zmiana pogody z mocą
wsteczną. Rozliczone przedziały starsze niż okno 72 h można usunąć po zakończeniu
rozliczenia; ich wpływ jest już zawarty w zapisanych roślinach.

Uprawa nadal nie rozlicza jakości, kolorów, epizodów pomocy, kompostu, pór roku,
podłoża, szklarni, kryzysów, zapylaczy, automatycznych zbiorów ani pełnego zegara
pozostałych domen oryginalnej gry. Dojrzałość offline nie daje automatycznie plonów,
monet czy postępu Kroniki. Zaakceptowane grafiki i transformacje kwiatów pozostały.

## Źródła i dotychczasowe sprawdzenia

Źródło: lokalny snapshot `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`, funkcje
`src/core/garden/simulate.js:advanceGarden`, `weather.js:intervalAt/weatherAt/localHour`,
`plants.js:stepPlot/growthRate` i `resilience.js:repairFutureClock`.

Wykonano osobny harness .NET 8 z rzeczywistymi plikami C# zegara, reguł i RNG:
22 asercje deterministyczne przeszły. Siedem porównań wykonało prawdziwe
`advanceGarden` JavaScript: część kroku, cały krok, reszta, limit 72 h, urlop,
cofnięcie 7 dni i naprawa większego cofnięcia. Sześć gatunków × 360 kroków porównano
z rzeczywistym `stepPlot`; przedział dopasowanego podłoża i brak modyfikatorów sezonu
izolują wdrożony zakres zegara/uprawy. Stan JS kwantowano po kroku do zachowanych
floatów Unity; to nie jest migracja źródłowego schematu double.

Snapshot nie zawiera `node_modules`: loader odizolował wyłącznie odczyt platformy
Capacitor używany przez analitykę. Reguły zegara, wilgotności, wzrostu i pogodowe
wykonały się z rzeczywistych, niezmodyfikowanych plików źródłowych.

`GardenClockEvidence.Run()` zawiera 19 odizolowanych asercji zegara/zapisu, plus
4 asercje ścieżki testowej w Unity Editor. W harnessie 19 przeszło z zastępczą
serializacją System.Text.Json i rzeczywistymi plikami w katalogu tymczasowym.
To sprawdza logikę, nie zastępuje serializacji `UnityEngine.JsonUtility`, kompilacji
Edytora ani rzeczywistego Play Mode. Root koordynuje te dodatkowe dowody.

## Izolacja walidacji w Edytorze

Przed Play Mode ustaw `UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath",
pełnaŚcieżkaDoOsobnegoPliku)`. Katalog nadrzędny musi istnieć. `NativeGarden.Awake`
odczytuje tę ścieżkę przez `GardenSaveRepository.ResolvePath`; stan SessionState
przeżywa przeładowanie domeny. Ścieżka musi być absolutna i inna niż normalny profil.
`NativeGarden.SaveProfilePath` pozwala odczytać faktycznie wybraną ścieżkę.

Po walidacji i wyjściu z Play wywołaj `GardenSaveRepository.ClearValidationPath()`.
Bez ustawienia domyślna ścieżka nie zmienia się. W buildzie kod SessionState jest
wyłączony przez `#if UNITY_EDITOR`; nie dodano opcji do produktu. Testy zegara nie
czytają i nie nadpisują profilu użytkownika w AppData.
