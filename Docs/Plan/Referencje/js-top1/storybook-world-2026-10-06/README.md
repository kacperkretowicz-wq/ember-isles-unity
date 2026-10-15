# Pierwsza partia świata i ikon — 2026-10-06

Kierunek: oryginały R01/R04 właściciela z `../../references/garden-storybook-2026-10-06/`. To wdrożenie części oprawy, nie makieta generatora i nie ukończona zgodność całej gry.

## Zmiany

- Dom, ganek/rozbudowy i drewniane ramy rabatek: wspólny matowy materiał z kolorami wierzchołków, bez proceduralnego ziarna materiału Buildera; brązowe linie dłuższych krawędzi. Kontury powstają przy budowie modelu i są zwalniane razem z jego geometrią/materiałem. Nie przechwytują raycastów.
- Większe dachówki: główny dach z 7×11 na 4×7 na każdej połaci; ganek z pięciu rzędów na trzy i szersze kolumny. Skrzydła zachowują liczbę dachówek, z miększym zaokrągleniem. Warianty stylu dachu/domu i rozbudowy zostają.
- Cieplejsze drewno/terakota i spokojniejsza ziemia: mniejszy kontrast tekstury i relief; stan wilgotności dalej czytelny. Zmiana współdzielonej PALETTE dotyczy również dekoracji używających tych kolorów.
- Ilustracyjne SVG: sklep, plecak, urządzanie, okolica, Album, konewka, moneta, kropla, gwiazda, nożyce, zegar, nasiona. Podpięte przez `storybookIcon` w głównym UI, panelach i Kronice. Pozostałe nazwy/dynamiczny kolor korzystają z dotychczasowej funkcji. Systemowe przyciski oraz rzeczywiste obrazy gatunków/odmian zachowują dotychczasowy interfejs.
- Ikony mają własny kontur; wyłączono dodatkową poświatę. Nawigacyjne SVG mają 34×34 px. Mechaniki, waluty, zadania, ceny, zapis i budżet cache bez zmian.

Nowsza decyzja właściciela o pełnym ilustracyjnym charakterze pozwala na tę rodzinę ikon i zastępuje starszą zasadę skilla `ember-art-direction` o renderach wszystkich przedmiotów. Nie rysowano roślin z buziami. Nie generowano portretów; aktualny avatar Haliny nadal tymczasowy, dokładny R01 pozostaje do przeniesienia.

## Podglądy

| Kadr | Przed | Po |
|---|---|---|
| Ogród | [PNG](before-ogrod.png) | [PNG](after-ogrod.png) |
| Album | [PNG](before-album.png) | [PNG](after-album.png) |
| Orientacja pozioma | [PNG](before-poziom.png) | [PNG](after-poziom.png) |

Źródło: `capture.mjs`, istniejący Vite na porcie 5178, Chromium/SwiftShader, DPR1, izolowany `?qa=store` z ośmioma uprawami, godzina 12:00, zatrzymana symulacja. Użytkowe zapisy nie są używane. `source-before/` zawiera kopie trzech modyfikowanych plików przed tą partią, z wcześniejszą pracą sesji. JSON/logi obok. Porównanie ogród/Album/poziom obejrzane po finalnej zmianie dachówek.

## Koszt renderowania

| Kadr | Trójkąty | Wywołania renderowania | Geometrie | Tekstury |
|---|---|---|---|---|
| ogrod 390×844 | 246 744 → 231 300 | 137 → 147 | 154 → 164 | 21 → 21 |
| album 390×844 | 246 744 → 231 300 | 137 → 147 | 154 → 164 | 21 → 21 |
| poziom 844×390 | 288 582 → 273 138 | 182 → 192 | 173 → 183 | 23 → 23 |

Kontury: 1624 segmenty w tych kadrach; +10 wywołań i +10 geometrii (osiem rabatek + dwie bryły domu). Nowych tekstur brak. Ogród ma 15 444 trójkąty mniej (około 6,3%). Obie orientacje pozostają poniżej 300 tys. trójkątów w tej scenie. Osobna geometria linii ma ograniczenie liczby segmentów i pomija krótkie krawędzie; to nie jest kontur każdej rośliny ani pełny efekt ekranowy.

Build PASS (`build.log`, dotychczasowe ostrzeżenie o rozmiarze bundle). Zero błędów JS w zapisanych podglądach, szerokość dokumentu zgodna z viewportem. Nie dodawano ani nie uruchamiano testów/botów. To kadrowanie i statystyki sceny; nie odbiór wszystkich akcji ani dowód wzrostu FPS. Fizyczny telefon, ciemny motyw, pozostałe poziomy domu/rozbudowy i pełna macierz scen nie zostały tutaj ocenione.

## Dalej

Dekoracje, ogrodzenia i tło powinny dostać podobną hierarchię detalu i materiałów. Uzupełnić pozostałe ikony/panele, a następnie przenieść dokładną Halinę z oryginału R01 i przygotować pozostałych sąsiadów. Kwiaty mają zachować gatunki, warianty i brak twarzy. Typografia nadal Paytone One/Atkinson, bez nowej czcionki w tej partii. Cała oprawa nie jest jeszcze zgodna z referencją.
