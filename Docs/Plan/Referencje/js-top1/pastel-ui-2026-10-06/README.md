# Pastelowy interfejs — pierwsza partia, 2026-10-06

## Wdrożone

- Krem, ciepły brąz, szałwia, lawendowe wstążki i brzoskwiniowy dymek; tytuły bez zielonego konturu. Czcionki pozostają lokalne Paytone One / Atkinson, z polskimi znakami.
- Album: dwukolumnowe karty, spokojniejsze ramki, pastelowe zakładki; obecne modele ikon i dane odkryć zachowane.
- Kronika: ramka portretu, krótkie powitanie i pierwsze niewykonane zadanie z rzeczywistego stanu. Pełna treść listu dostępna po rozwinięciu „Przeczytaj cały list”. Baner Zadania sąsiedzkie i dotychczasowe liczniki/nagrody.
- Karta rośliny → Szybkie czynności: native dialog z istniejącymi akcjami wokół ikony. Wyświetla najwyżej cztery dostępne czynności; ich zestaw wynika z aktualnej karty. Podlewanie nie jest dopisywane roślinie, której karta nie oferuje podlewania. Ziemia i nawóz otwiera wybór, nie dokonuje zakupu ani użycia. Usuwanie nie jest skrótem, pozostaje z potwierdzeniem.
- Zachowane pozostałe przyciski karty, dotychczasowe reguły uprawy, zapis, modele świata oraz usprawnienia wydajności/cache.

## Wybór właściciela dotyczący portretów

Halina ma być identyczna z pierwszym przesłanym obrazem. Nowo wygenerowany alternatywny portret nie został użyty. Obecny prosty avatar SVG jest nadal tymczasowy — ta partia nie realizuje docelowego portretu. Avatary pozostałych sąsiadów również do późniejszej partii; zgodnie z korektą właściciela priorytetem jest interfejs i wygoda gry. Nie twierdzimy, że obraz referencyjny został już odwzorowany w całości.

## Podglądy i granice sprawdzenia

Build PASS (3,77 s), istniejące ostrzeżenie o chunkach >500 kB. Zapisano sześć kadrów; raport bez błędów JavaScript i bez poziomego przelewania dokumentu w tych widokach. Obejrzano Kronikę, Album, menu, duży tekst 320 px i ciemny poziom. Przy dużym tekście istniejący Album przechodzi na jedną kolumnę; krótki ekran pozwala przewinąć menu. To obserwacje podglądów, nie pełny odbiór funkcjonalny.

`capture.mjs` zapisuje rzeczywisty interfejs z izolowanej, przejściowej sceny store, bez zapisu gracza. Kadry: Kronika, Album, menu i ogród 390×844; Album 320×568 z dużym tekstem; menu 844×390 w ciemnym motywie. Podglądy używają Chromium/SwiftShader, DPR 1. Raport DOM w `capture-report.json`, log kadrowania oraz `build.log`.

W tej partii nie dodawano ani nie uruchamiano testów automatycznych/botów. Screenshoty pokazują wygląd i otwarcie menu, nie potwierdzają zbioru/podlewania/osłony/zapisu, pełnej regresji dostępności ani działania na fizycznym iPhonie. Menu korzysta z istniejących handlerów, synchronizuje źródłowe przyciski przy odświeżaniu karty, zachowuje fokus przy zmianie zawartości oraz obsługuje Escape przez native dialog. Koszty i warunki rozstrzygają dotychczasowe akcje gry.

Odtworzenie z katalogu aplikacji, z Vite na 5178:

```sh
node docs/top1/pastel-ui-2026-10-06/capture.mjs
npm run build
```

Następny krok: dalsze dopracowanie ergonomii i oprawy sąsiadów, portret zgodny z referencją, pełny odbiór naturalnych działań na urządzeniu.
