# Mądrość i odkrycia upraw — 13.10.2026

## Implementacja przekazana do integracji

Schema5 dodaje `progression.initialized`, ostatni odebrany stopień `celebrated`
i unikalny rejestr gatunków rzeczywiście zebranych. Zachowano istniejące ledgery
`wisdom` i `carePoints`; ich suma jest jednym wynikiem punktowym. Legacy schema1–4
przypisuje obecny stopień jako już odebrany, bez historycznych monet/sadzonek.
Nie rekonstruujemy brakujących punktów z dawnych częściowych statystyk. Brak/pusta
tablica dawnych odkryć zachowuje sześć zaakceptowanych gatunków.

`GardenProgressionSourceData` zawiera wyeksportowane rzeczywiste100 progów
i66 metadanych odkryć ze snapshotu `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`.
Reguła odkrycia jest OR: liczba zbiorów albo reqLevel>1. Wdrożono odkrycia dla30
istniejących upraw gruntowych za monety. Sześć zaakceptowanych odkryć pozostaje;
rzodkiewka, której źródłowy próg wynosi0, również staje się dostępna. Zdarzenia
nie dodają rabatek i nie wywołują źródłowego `claimLoopPlots`, dzięki czemu
dotychczasowa płatna ekspansja zachowuje swojego jednego właściciela.

Sadzenie daje2 punkty, podlanie2, zwykłe odsączenie2, zbiór4/8/14/25 według
rarity, studnia7 łącznie (source core5 + game-wrapper2), udane główne zamówienie15.
Nie przyznajemy ratunku wet-episode8 bez nieportowanego rzeczywistego epizodu.
Kronika zachowuje swoje nagrody; jej punkty mogą także przekroczyć próg awansu.
Wymagania wisdom używają stopnia, species tylko zarejestrowanych prawdziwych
zbiorów, nie liczby odblokowań lub obecnych nasion. Nie portowano pełnych kart
kolorów/albumu, dekoracji i dalszych zależności Kroniki.

Każdy nowy stopień L daje5×L monet oraz źródłowe prezenty `unlockPace.js`.
Zapisany `celebrated` zapobiega duplikacji po refresh/wznowieniu/odczycie.
Monety są dopisane do autorytatywnego ledgeru tylko raz; istniejące loty monet
animują już przyznany wynik. Skok1→4 daje45 monet i po jednej sadzonce basil/zinnia.
Prezenty na późniejszych poziomach pozostają nasionami także bez dostępnych
grafik/szklarni/Rosy. Nie odblokowują fikcyjnej uprawy. Actual `plants.addSeeds`
inkrementuje bez999cap; obecne999 daje1000. Przy granicy int.MaxValue cały awans
pozostaje do odbioru, aż powstanie miejsce, bez nadpisania/utraty prezentu.

## Integracja z UI

`NativeGarden.SupportedGroundSpecies()` zwraca30 wpisów, `CanGrowSpecies`
oddziela odkrycie od realnej możliwości uprawy, `StockSpeciesIds()` zachowuje52
katalogowe ID i wszystkie dodatkowo posiadane ID. `SpeciesName`/`SpeciesUnlockHint`
opisują także brakujące14. Wszystkie wejścia plant/change/buy sprawdzają bramkę,
zamówienia nie losują nieuprawialnych gatunków. Kompozycja korzysta z source grupyflower.
Posiadane legacy plony nie są usuwane przez brak przyszłej grafiki.

Gwiazda HUD pokazuje `WisdomLevel`. Pełna polska nazwa, punkty do następnego progu
i pasek są dostępne przez `WisdomTitle`, `TotalWisdomPoints`, `NextWisdomPoints`,
`WisdomProgress` i niezależną sekcję aktualizowanego UI. `ProgressionChanged`
publikuje autorytatywny wynik dla oprawy/audio. Toast dodaje najwyżej2 krótkie
linie, zachowując wynik przez kolejny Status czynności/odbioru Kroniki.
Przełączenie profilu/Reset nie zostawia zapowiedzi z poprzedniego stanu.

Root powinien po kompilacji uruchomić `GardenCatalogCareMigration.Apply()`:
odświeża nowe metadane istniejących52 wpisów bez zmiany sprite references.
Agent UI przygotowuje dynamiczne listy niezależnie od plików logiki.

## Dowody oraz bieżące granice

W harnessie z rzeczywistym JS `gardenerWisdom` / `refreshUnlocks` i połączonym
kodem C# wykonano **300 granicznych wektorów poziomów +270 stanów odkryć PASS**.
Potwierdzono także wypłatę za skok poziomów, brak historycznej wypłaty, zachowanie
nieuprawialnych prezentów i pending/retry przy przepełnieniu. Dotychczasowe22
wektory zegara,19 scenariuszy clock/save i1476 rzeczywistych harvest/pricing JS
wektorów nadalPASS. Serializacja harnessu to System.Text.Json; wynik nie zastępuje
realnego Unity `JsonUtility`, sceny ani dotyku.

Editor-only `GardenProgressionEvidence.Run(catalog)` ma22 asercje, obejmujące570
powyższych źródłowych wektorów, actual JsonUtility, migrację, pliki/backup i
future-reject. `GardenProgressionRuntimeEvidence` używa prawdziwych akcji oraz
Kroniki na osobnym SessionState profilu: planting2 → awans2/10monet/basilgift →
sadzenie prezentu przy0monet → care → commonharvest4 → well7 → order15 →
chapter20/awans3 → save/reload. Guard wyklucza oba helpery z buildu gracza;
zwykła rodzina AppData jest tylko porównywana, nigdy zapisywana przez test.

**Nie ma jeszcze wyniku Editor/Play tej integracji.** Root uruchomi22 nowych
sprawdzeń oraz dotychczasowe23clock/24quality/22persistence i rzeczywiste UI.
Historyczne helpery jakości/pracowni używają teraz mapowania po ID zamiast
indeksów6 kart oraz odrębnych przycisków jakości, zachowując dotychczasowe
asercje właściciela plonów/monet/bukietów/oprawy.
