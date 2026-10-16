# Halina z oryginału R01 — 2026-10-06

Portret Haliny w Kronice, karcie sąsiadki, prośbach pobocznych i istniejących kartach nagród korzysta z jednego helpera `getHalinaAvatar`. Tymczasowy narysowany avatar zastąpiono oryginalną twarzą R01.

Plik JPG skopiowano bajt w bajt do `public/assets/narrative/halina-reference-r01.jpg` i zachowano w dist. SHA-256 źródła, kopii public i kopii dist są identyczne: `40def1d073c5ff94d87b096216e550961b99b531815b2d9789e0ac4d6ce0e335`. Nie przerysowano/nie wygenerowano nowej Haliny ani nie zmieniono kolorów zdjęcia. SVG viewBox `82 325 212 216` pokazuje portret wraz z oryginalną ramką/narożnikami. Pozostała część obrazu jest poza viewportem. Fallback to inicjały PH pod obrazem, bez alternatywnej twarzy.

Winieta rozdziału jest teraz wewnątrz rozwijanego pełnego listu. Na głównej karcie szybciej widać Halinę, oryginalne powitanie i rzeczywiste najbliższe zadanie z postępem. Zadania mają nieinteraktywne oznaczenia stanu, ikonę czynności, liczbę i pasek postępu pod tekstem. Pierwsze niewykonane zadanie jest wyróżnione; wykonane nadal mają tekst Wykonane. Lista ma semantykę list/listitem. Reguły zadania/nagrody, odbiór i pełny tekst bez zmian.

Prośby poboczne pokazują dokładny portret przy residentId=halina i rozwijany istniejący opis prośby. Przyciski zawijają się na małym ekranie. Dopasowano nagłówek do ciemnego motywu i ustawienie portretu na górze karty. Pozostali sąsiedzi w tej partii mają jeszcze dotychczasowe ikony; ich rodzina avatarów jest kolejnym zakresem. Postaci 3D Haliny nie przebudowano.

## Podglądy

| Scena | Przed | Po |
|---|---|---|
| list | [PNG](before-list.png) | [PNG](after-list.png) |
| sasiedzi | [PNG](before-sasiedzi.png) | [PNG](after-sasiedzi.png) |
| list-ciemny | [PNG](before-list-ciemny.png) | [PNG](after-list-ciemny.png) |
| list-duzy-tekst | [PNG](before-list-duzy-tekst.png) | [PNG](after-list-duzy-tekst.png) |
| list-poziom | [PNG](before-list-poziom.png) | [PNG](after-list-poziom.png) |
| pelny-list | [PNG](before-pelny-list.png) | [PNG](after-pelny-list.png) |

[Prośba Haliny](after-misja-haliny.png) · [Duży tekst prośby](after-misja-haliny-duzy-tekst.png).

Capture.mjs: Chromium/SwiftShader, DPR1, Vite5178, izolowane ?qa=store, 12:00, zatrzymana symulacja. Quest-capture rozwija pozostałe prośby i rzeczywisty opis Haliny w letniej scenie, bez przypinania/odbioru nagród. Build PASS. Raporty kadrów bez błędów JS i bez poziomego przelewania dokumentu; finalne kadry obejrzane. Bez nowych testów/botów. Odbiór wszystkich akcji, wszystkich rozdziałów i fizycznego telefonu pozostaje otwarty.

## Koszt

Oryginalny JPG: 788657 B. Podglądy raportują jeden transfer tego samego URL przy wielokrotnym użyciu portretu; kadrowanie nie tworzy osobnych bitmap, tekstur świata ani kontekstów WebGL. Pełny obraz może wymagać ok.4 MiB zdekodowanych pikseli (768×1376×4, szacunek, nie pomiar RAM). Obecne użycie oryginału zapewnia identyczną twarz; późniejsza optymalizacja powinna zachować te same piksele portretu. Budżety cache ikon pozostają. Nie oznaczać tego jako pomiaru wydajności telefonu.

Finalna poprawka nagłówka Kroniki (ukrycie dekoracyjnej latarni w nagłówku) i portrety pozostałych mieszkańców: `../neighbor-avatars-2026-10-06/`. Jej kadr `after-list-ciemny.png` zastępuje wcześniejszy podgląd nagłówka z tej partii.
