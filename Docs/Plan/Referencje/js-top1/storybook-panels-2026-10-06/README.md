# Ikony, panele i typografia — 2026-10-06

Kontynuacja oprawy R01/R04, po `../storybook-world-2026-10-06/` i `../storybook-decor-2026-10-06/`. Oryginały referencji zachowane; to rzeczywiste kadry obecnej gry.

## Zmiany

- Baloo 2 zastępuje Paytone One w nagłówkach, liczbach i przyciskach ogrodu. Dwie rzeczywiste grubości 700/800, lokalne podzbiory latin/latin-ext z polskimi znakami. Atkinson pozostaje tekstem informacji, Caveat podpisami. Nie jest to deklaracja identyczności czcionki z referencją.
- Szesnaście nowych ilustracji SVG: słońce, chmura, deszcz, wiatr, śnieg, upał, chłód, cele (notatnik), dziennik, pędzelek, osłona, odsączanie, nawóz, region, serce i miska. Stragan używa rodzinnej ilustracji sklepu, Kronika dziennika. Istniejące narzędzia pielęgnacji i skrót czynności korzystają z tego samego wyboru ikon. Karta nawozu pokazuje pojemnik, złota rosa nadal kroplę. Pozostałe nazwy/dynamiczne kolory zachowują dotychczasowy fallback; obrazy gatunków/odmian nie zostały przerysowane.
- Przycisk: lżejszy obrys i cień 3 px zamiast 5 px; ciemny czytelny napis na zieleni/błękicie/złocie bez starego grubego obrysu. Czerwone działania zachowują ostrzegawcze znaczenie. Rozmiary przycisków pozostają, zakładki mają minimum 52 px.
- Nagłówki sekcji, oddech w tekście kart/zadań, wykończenie notatek, papierowy środek wskaźnika celów. Karta bieżącej pogody ma oddzielne wykończenie; informacja o wpływie regionu spokojny zielony papier. Warianty ciemne zachowane.
- Opisy, liczby, cele, nagrody, ceny, dostępność czynności i reguły pogody nadal pochodzą z obecnej gry. Nie dodano fikcyjnego podlewania do menu mokrej rośliny. Bez zmian mechanik, zapisu lub budżetów cache. Nie dodano buzi kwiatów ani nowej Haliny.

Nowsza decyzja właściciela o ilustracyjnym wyglądzie i fontach ma pierwszeństwo przed historycznymi regułami Paytone/renderów przedmiotów w skillu ember-art-direction.

## Podglądy przed/po

| Scena | Przed | Po | Szerokość dokumentu / viewport |
|---|---|---|---|
| ogrod | [PNG](before-ogrod.png) | [PNG](after-ogrod.png) | 390 → 390 / 390 |
| cele | [PNG](before-cele.png) | [PNG](after-cele.png) | 390 → 390 / 390 |
| pogoda | [PNG](before-pogoda.png) | [PNG](after-pogoda.png) | 390 → 390 / 390 |
| nasiona | [PNG](before-nasiona.png) | [PNG](after-nasiona.png) | 390 → 390 / 390 |
| czynnosci | [PNG](before-czynnosci.png) | [PNG](after-czynnosci.png) | 390 → 390 / 390 |
| album | [PNG](before-album.png) | [PNG](after-album.png) | 390 → 390 / 390 |
| cele-ciemne | [PNG](before-cele-ciemne.png) | [PNG](after-cele-ciemne.png) | 390 → 390 / 390 |
| pogoda-duzy-tekst | [PNG](before-pogoda-duzy-tekst.png) | [PNG](after-pogoda-duzy-tekst.png) | 390 → 390 / 390 |
| cele-poziom | [PNG](before-cele-poziom.png) | [PNG](after-cele-poziom.png) | 844 → 844 / 844 |

`capture.mjs`: istniejący Vite 5178, Chromium/SwiftShader, DPR1, ?qa=store, 8 rabatek, 12:00, zatrzymana symulacja. Sceny współdzielą stronę; panel/menu i ustawienie tekstu/motywu zmieniane między kadrami. Nie korzystają z zapisów użytkownika. Obejrzano finalne kadry celów, pogody, nasion, Albumu, menu oraz warianty ciemny/duży/poziomy. Source-before zachowuje cztery pliki sprzed tej partii, wraz z wcześniejszą pracą.

## Wynik i koszt

Build PASS (`build.log`, historyczne ostrzeżenie o rozmiarze bundle). Dziewięć podglądów przed i dziewięć po, zero błędów JS, szerokość dokumentu równa viewportowi. Ogród przed/po: 156 wywołań, 224724 trójkąty, 173 geometrie i 21 tekstur — oprawa interfejsu nie dodaje kosztu świata. Późniejsze liczby różnią się z widocznością/wyborem/markerami podczas kadrowania; nie traktować ich jako pełnego profilowania cache.

Nowe wybrane pliki Baloo WOFF2 łącznie 69172 B (latin/latin-ext, 700/800); build zawiera również WOFF jako fallback. Importy Paytone ogrodu usunięte; fonty służą lokalnie/offline. SVG nie tworzą kontekstów WebGL ani tekstur 3D. Nie dodawano/uruchamiano testów ani botów; kadry nie są pełnym odbiorem akcji ani pomiarem FPS/RAM fizycznego telefonu.

## Otwarte

Nie cała gra jest jeszcze zgodna z referencją. Nadal do dopasowania pozostałe ikony/przedmioty, komunikaty nagród, sezonowe zakątki i postacie. Następna partia: dokładny portret Haliny z R01, jego ramka i komunikaty sąsiedzkie; pozostałe avatary jako osobna rodzina po najważniejszych elementach. Nie generować alternatywnej Haliny.
