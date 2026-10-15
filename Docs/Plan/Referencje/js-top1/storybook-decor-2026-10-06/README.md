# Dekoracje i tło — 2026-10-06

Kontynuacja oprawy R01/R04 i poprzedniej partii `../storybook-world-2026-10-06/`. Oryginały właściciela w `../../references/garden-storybook-2026-10-06/` zachowane bez zmian. To kadry działającej gry, nie generowane makiety.

## Wdrożenie

- Dekoracje proceduralne mają matowy materiał i ciepły kontur. Importowane ozdoby zachowują współdzielone geometrie/tekstury; prywatne materiały ustawiają roughness=1, metalness=0 i envMapIntensity=0. Kopie oraz linie są zwalniane wraz z obiektem przez istniejący disposeObject. Nie zmieniamy globalnych materiałów GLB.
- Ogrodzenie działki, kamienna/ceglana ścieżka, meble na ganku i stoisko wystawowe mają tę samą rodzinę kreski. Krawędzie krótsze niż próg są pomijane; limit segmentów rozłożony równomiernie po całej bryle. Ścieżka żwirowa nie dostaje sztucznych linii na drobnych kamykach. Część szczegółów/wariantów pozostaje do obejrzenia osobno.
- Konstrukcja latarni ma brąz drewna; poświaty, nocne światło i dotychczasowy wybór najbliższych lamp pozostają.
- Mniej kontrastowe pasy/faktura trawnika. Kępki trawy działka/łąka: 1700/700 → 650/420 bez śniegu, zimą nadal 60/40. Rozmieszczenie jest deterministyczne, maska pod obiektami pozostaje, trawa nie zmienia reguł zajmowania pól. Nie usuwano upraw, plonów ani działań.
- Ilustracyjne ikony ławki, donicy, latarni, płotka i furtki w panelu kupowania ozdób, schowku i karcie wybranej ozdoby. Pozostałe ozdoby korzystają z istniejących renderów; kępy kwiatów zachowują render właściwego gatunku. Te pięć SVG nie uruchamia dodatkowego kontekstu renderera ikon.
- Korony drzew i żywopłot nadal mają miękkie powierzchnie i wiatr, bez konturów, które zostałyby w miejscu podczas ruchu. Sezonowe zakątki, postacie i zwierzęta nie są jeszcze przebudowane.

Nowszy kierunek właściciela dopuszcza ilustracyjne ikony przedmiotów; starsza zasada skilla o samych renderach nie ogranicza tej partii. Bez twarzy kwiatów, zmian zapisu, ekonomii, gatunków, cen lub budżetów cache. Portret Haliny nadal wymaga przeniesienia oryginału R01; nie generowano alternatyw.

## Kadry

| Scena | Przed | Po |
|---|---|---|
| Ogród 390×844 | [PNG](before-ogrod.png) | [PNG](after-ogrod.png) |
| Ławka i donica, zbliżenie | [PNG](before-dekoracje.png) | [PNG](after-dekoracje.png) |
| Poziom 844×390 | [PNG](before-poziom.png) | [PNG](after-poziom.png) |
| Urządź → Kup | — | [PNG](after-urzadzanie.png) |

`capture.mjs` i `shop-capture.mjs`: istniejący Vite 5178, Chromium/SwiftShader, DPR1, izolowane ?qa=store (8 rabatek, godzina 12:00), zatrzymana symulacja. Zbliżenie kamera -1.2/1.5, size4.2. Użytkowe zapisy nie są używane. Podglądy obejrzane. source-before zawiera stan czterech plików przed tą kontynuacją; wcześniejsze zmiany sesji w nich zachowane.

## Koszt sceny

| Kadr | Trójkąty | Wywołania renderowania | Geometrie | Tekstury |
|---|---|---|---|---|
| ogrod | 231300 → 224724 | 147 → 156 | 164 → 173 | 21 → 21 |
| dekoracje | 164808 → 158230 | 76 → 78 | 164 → 173 | 21 → 21 |
| poziom | 273138 → 266562 | 192 → 201 | 183 → 192 | 23 → 23 |

Ogród: 6576 trójkątów mniej, +9 wywołań/+9 geometrii, tekstury bez wzrostu. Zbliżenie ma inną widoczność i +2 wywołania; jego różnica liczby trójkątów wynosi 6578. Liczba linii ogrodu 1624→2692. Kontury kosztują dodatkowy przebieg linii, nie drugi model roślin ani efekt ekranowy. Nie traktować liczb jako FPS telefonu.

Build PASS (`build.log`), dotychczasowe ostrzeżenie o wielkości bundle. Podglądy bez błędów JS i poziomego przelewania dokumentu. Nie dodawano ani nie uruchamiano testów/botów. Brak pełnego odbioru mechanik, pomiaru telefonu, ciemnego motywu, wszystkich pór roku, wariantów płotu i wszystkich ozdób.

Następny zakres: rodzina ikon/paneli pogody, zadań, nasion i narzędzi oraz typografia/hierarchia informacji; potem oryginalna Halina i pozostali sąsiedzi. Cała oprawa pozostaje częściowa.
