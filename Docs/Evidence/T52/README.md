# T52 — przebudowa według architektury mapy v3, 15.10.2026

Nowy wynik z Linux / Unity 6000.6.5f1. Start `df090fe`, gałąź `codex/t52-uklad-ogrodu`, PR #12. Jeden operator, lokalny MCP do istniejącego Editora, bez Play/fokusu, nowych pakietów i generowania bitmap; **0 kredytów**. Starsze wyniki 29/29, 49/49 itd. są historyczne: `README-v2-history.md`, `*-r3.*`, `after*-before-v3.png`.

Zapisano układ domu, sześciu pustych grządek (2 kolumny × 3 rzędy ukośne), straganu i stanowiska Basi. Dom ma obrys ilustracji 2,2 szerokości rabaty, logiczną podstawę 4×4; rabata 2×2. Działka 20×20 ma 80 odcinków, w tym 4 bramy NE/NW/SE/SW i osobne wyjścia ścieżek. Nadmiarowe obiekty przeniesione do nieaktywnego `_Odlozone`. Oryginalne sprite'y, importery, PPU i pivoty zachowane. Ścieżki są geometrią sceny, bez nowych obrazów. Wariant straganu L2 pochodzi z Inbox; nie jest kolażowym straganem z kwiatami.

`ResetState` zaczyna pustym ogrodem; istniejący zapis nadal jest wczytywany. Wyłączono początkowy biały znacznik zaznaczenia. Po przeglądzie przywrócono funkcjonalne, niewidoczne w idle narzędzie podlewania z archiwum i dodano asercję jego aktywności. Nie jest przypadkowym propsem. Granica kamery ogranicza jej pozycję **i rozmiar** do rombu działki z marginesem 2 kratek. Przy małym zoomie liniowy rozmiar kadru jest ograniczony; pełny zakres 0,25–1,4, widok Całość i nawigacja pozostają T21. Dotychczasowy gest zachowuje zakres 0,85–1,8. W 9:16 zachowana minimalna wysokość kadru startowego, aby nie obcinać domu/rabat.

## Dowody i checklista czterech iteracji

Wszystkie rendery: Camera.Render w Edit Mode, 1080×2340, bez uruchamiania gry. Paski `ab-v3-r1…r4.png/json` otwarto i oceniono. Robocze klatki pozostają w `Library/SelfCheck/iter1…4.png` poza Gitem. Limit czterech iteracji wykorzystany.

| Kryterium | R1 | R2 | R3 | R4 — końcowa |
|---|---|---|---|---|
| Duży dom górny środek/lewo, widoczny ganek | FAIL: sortowanie ukryło dom | PASS: 2,2 rabaty, ganek | PASS po reloadzie; przesunięcie w dół o 0,2u | PASS |
| 6 pustych grządek, ukośna siatka 2×3 | PASS: oryginalna skala; odstęp 3,5% kroku | PASS | PASS: blok +0,25u w górę | PASS |
| Basia, stół, krzesło i ławka po prawej | PASS sąsiedztwa | FAIL: krzesło zasłaniało dolną sylwetkę Basi | PASS: porządek warstw skorygowany | PASS |
| Stragan po lewej od domu | FAIL: ikona z ramką | PASS: oryginalny światowy L2 z Inbox | PASS | PASS; inny wariant niż makieta |
| Ścieżki i cztery bramy | FAIL: nadmiar kafli | PASS wyglądu ścieżek | FAIL pomiaru: ścieżka SW mijała bramę >0,65u | PASS: punkt ścieżki przechodzi przez każdą bramę |
| Brak losowych propsów, zwierząt, awatara | PASS | PASS | PASS | PASS |
| Dom/rabaty/stół/stragan poza HUD/dokiem | PASS; biały punkt na dojściu FAIL | Biały punkt FAIL | PASS: zaznaczenie wyłączone do wyboru rabaty | PASS |
| Tożsamość 6/36/stół, bez edycji grafik | PASS | PASS | PASS | PASS: 4916/4916 starych ID sceny, 43/43 korzeni ochrony |
| Płot w kadrze jak v3 | FAIL: głównie narożniki ekranu | FAIL | FAIL | **FAIL: brakuje linii płotu za domem** |
| Ciągłość płotu z daleka | Nieoceniona | Nieoceniona | Bounds PASS | **FAIL wizualny w `plot-v3.png`: przezroczyste końce oryginalnych sprite'ów pozostawiają przerwy mimo styku AABB** |
| Fundament szklarni jak makieta | Nieoceniony | Nieoceniony | Nieoceniony | **FAIL wizualny: istniejący duży kafel oznacza powierzchnię, brakuje palików i etykiety jak we wzorcu** |

Otwarte FAIL pozostają do poprawy/odbioru, nie są zatwierdzeniem wizualnym. W szczególności test ciągłości mierzy bounds rendererów (28/28 poniżej), a nie przezroczyste brzegi grafiki; nie utożsamiamy go z ciągłym rysunkiem płotu. Nie wykonano piątej iteracji, Gemini ani Antigravity.

- `after.png`, `after-empty.png`: identyczny rzeczywisty stan startowy, 6 pustych rabat, zoom 1,0.
- `before.png`: nowy render wejściowej sceny, przed zmianami, w portrecie 1080×2340. Jej kamera 9:16 przy tym bardziej pionowym formacie ma węższy kadr — nie służy do pixel-diff 1:1. Starsze `before.png` zachowane jako `before-legacy.png`.
- `compare-v3.png`: **lewo gra, prawo makieta-v3-start**.
- `ab-v3-r*.png/json`: dodatkowe porównania według podanego generatora; nie są punktacją jakości.
- `plot-v3.png`: pomocniczy offscreen render całej granicy, bez HUD, po którym przywrócono kamerę 1,0. Nie jest implementacją widoku Całość z T21.
- `integrity-v3.json`: 4916 starych ID zachowane, 5880 po zmianie, 0 brakujących, grafiki i metadane importów identyczne.
- `layout-validator-v3.json`: nowy wynik **28 PASS / 0 FAIL** na zapisanej scenie po reloadzie. Obejmuje wymiary, siatkę, 80 odcinków/4 bramy, styki AABB, wyjścia, HUD/kadr 1080×2340/390×844/540×960 oraz 54 próbki zoom/aspect/pan w granicy parceli +2 kratki.

## Liczby i ograniczenia wzorca

Szerokość ilustracji domu wynosi około **401 px przy 540×1170, 802 px przy 1080×2340**; to skala odpowiadająca zatwierdzonej makiecie (jej dom też zajmuje około 3/4 szerokości obrazu). Liczby „400 px” i „183 px” z opisu skali odpowiadają mniejszemu viewportowi, nie 1080 px szerokości. Względem rzeczywistego wejścia 2,75u dom urósł do około 4,456u (**1,62×**); 1,74× z dokumentu odnosi się do wcześniejszej makiety, nie aktualnego wejścia tej sesji. Te rozbieżności podajemy jawnie.

Po czterech rundach wykonano techniczną kontrolę przywróconego narzędzia: układ bez zmian, różnica 0,884% pikseli dotyczy rasteryzacji tekstu i cienia po przeładowaniu domeny (`care-frame-check-v3.json`). `after*.png` i `compare-v3.png` są z tego świeżego renderu; nie była to kolejna iteracja układu.

## Testy batchmode

Końcowy kod/scena: **7770e91**. Batchmode w osobnym detached worktree `/workspace/koordynacja/wt-t52`, Library skopiowana `cp -a` z żywego projektu. **EditMode 31 PASS / 0 FAIL / 0 skip; PlayMode 3 PASS / 0 FAIL / 0 skip**. Sam `T52LayoutValidator` w EditMode: **28 PASS / 0 FAIL**. Po obu zestawach 3791/3791 plików Assets/Packages/ProjectSettings zgodnych z żywym projektem (`test-source-v3.json`), scena SHA256 `8b288f76154ed875b9723949c91fd131a775c91670fe187248140dc92c6243c2`.

XML w repo: `editmode-v3-final.xml`, `playmode-v3-final.xml`; oryginały i logi: `/workspace/koordynacja/logs/t52-v3-editmode-final.xml/.log`, `/workspace/koordynacja/logs/t52-v3-playmode-final.xml/.log`. `test-results-v3.json` podaje czasy i liczby. Wcześniejsze 31/31 na 05a4e4d to próba przed korektą narzędzia, zachowana jako `t52-v3-editmode-pre-care.xml` w logs. Pierwszy start zatrzymał się przed testami (read-only domowy UPM cache); ponowienie użyło kopii istniejącego cache i konfiguracji przez UPM_CACHE_ROOT/XDG_CONFIG_HOME/XDG_CACHE_HOME. Bez nowych pakietów. Testy T02 zmieniły wyłącznie swoje raporty apply/dry-run w kopii; nie przeniesiono ich do żywego projektu.

Sandbox montuje `.git` żywego projektu tylko do odczytu (`git add/commit`: read-only filesystem). Commit i jedyny push wykonuje kopia `/workspace/koordynacja/t52-delivery`; jej worktree testowy leży w zapisywalnym korzeniu, zamiast niedozwolonego `/workspace/wt-t52`. Żywy HEAD pozostaje `df090fe`, pliki zawierają nowy wynik; koordynator może później uzgodnić metadane Git z zachowaniem AgentAutomation. Końcowy commit dokumentuje tylko dowody/testy, nie zmienia testowanego kodu/sceny.

Końcowy Editor: Play=false, dirty=[], normalnego profilu brak przed i po batchmode; odczyt `editor-final-v3.json`. Tymczasowy dirty od renderu poglądowego został zapisany, ponowny hash identyczny z testowaną sceną, 28/28 ponownie PASS. Żadnych testów/Play/fokusu w żywym Editorze.

## Otwarte wzorce

Przeczytano kartę T52, WZORCE_INDEX, README i skala-v3, decyzje D01–D28/aktualizacje, wskazane rozdziały biblii 5/8/9.1/12.1, QA V01/V05/V07, historyczną tabelę SKALA, STYLE i layout R01. Otworzono każdy obraz:

- `Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png`
- `Docs/Plan/Architektura_mapy_v3/makieta-v3-mapa-oddalona.png`
- `Docs/Plan/Architektura_mapy_v3/architektura-mapy-v3.png`
- `Docs/Plan/Architektura_mapy_v3/szkic-wlasciciela-14-47.jpg`
- `Docs/Plan/Architektura_mapy_v3/grzadki-ok-dom-za-maly.png`
- `Docs/Plan/Architektura_mapy_v3/wzor-wlasciciela-13-07.jpg`
- `Docs/Plan/Referencje/T52/07-owner-ref.jpg`
- `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`
- `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg`
- `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg`
- `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png`
- `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg` (wyłącznie płot).

Scena wejściowa, manifest i stary walidator dodatkowo w `Library/T52/v3-before`; trwały rollback przez zwykły commit przywracający wybrane pliki z `df090fe` (z procedurą AgentAutomation przed zmianą otwartej sceny), bez resetu i usuwania cudzej pracy. PR #12 i jego opis pozostają bez zmian; odbiór właściciela i CI nie wynikają z lokalnego PASS.
