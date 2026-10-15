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


## Runda 2 — poprawki po b6e3675 (15.10.2026)

Ta sekcja zastępuje powyższe historyczne FAIL i wyniki v3 w zakresie poprawek tej rundy. Przejęto niezacommitowaną pracę po limicie konta 2 o 16:59, łącznie z dwoma zapisanymi kadrami; niczego nie budowano od zera. Zakończenie samooceny po **trzeciej z maksymalnie czterech iteracji**. `ab-v3r2-r1…r3.png/json` otwarto i oceniono, robocze kadry są w `Library/SelfCheck/v3r2-iter1…3.png` i nie trafiają do Git. Rendery Camera.Render, Edit Mode, 1080×2340, stały kadr, bez Play i bez zmiany fokusu. Zmiany A/B służą porównaniu układu, nie punktacji 1:1.

### Zmiany i kryteria względem makiety

| Kryterium | R1 (przejęta) | R2 (przejęta, oceniona po wznowieniu) | R3 (końcowa) |
|---|---|---|---|
| Dom 4×4, szerokość 2,2 rabaty, widoczny ganek | PASS | PASS | PASS; bez zmian oryginalnych warstw |
| 6 pustych grządek 2×3, wspólna skala | PASS | PASS | PASS; odchylenie siatki <0,003 u |
| Basia na ziemi obok stołu, poprawny Y-sort | PASS; stopy poza meblami | PASS | PASS; stopy y≈−1,466, stół y≈−1,225; Basia rysuje się przed stołem i ma osobny cień kontaktowy |
| Płot w kadrze 1,0 i poza rabatami | FAIL: przeszedł przez blok rabat | PASS: granica przesunięta do (−1,4; −0,9) | PASS; widoczny odcinek za domem w prawym górnym rogu, brama NE przy (2,40; 3,97) |
| Ciągłość płotu przy oddaleniu | PASS geometrii | PASS | PASS; dwie belki na każdym z 76 pełnych przęseł, rzeczywiste końce ≤0,02 u; 4 otwarcia bram |
| Przerywane granice szklarni i następnej pary | PASS: paliki i przerywane romby zamiast kafla | PASS | PASS; szklarnia u góry po lewej, para na dole po lewej |
| Polskie kapsuły z ikonami i cenami | FAIL: zbyt małe napisy | PASS: powiększone, skala świata 0,006 | PASS: „Szklarnia · Poziom 5 · 420” / kłódka oraz „Para · 40” / moneta, poza HUD/dokiem |
| Towar na straganie z Inbox | PASS: 3 bukiety + koszyk owoców | PASS | PASS; 4 oryginalne sprite’y, zero edycji PNG/importerów |
| Pętla ścieżki od ganku przy rabatach, odgałęzienia do Basi i bram | FAIL: dojście przecięło miejsce przyszłej pary | FAIL: zapisane punkty dojścia trzech grządek 0,497–0,617 u od ścieżki | PASS; dojścia na zewnętrznych krawędziach grządek, graf 10/10 ścieżek połączony, wszystkie 4 bramy przecięte ścieżkami |
| Bez przypadkowych obiektów, zwierząt, gracza i buziek roślin | PASS obrazu; błędna rola ukrytego narzędzia w metadanych | PASS obrazu | PASS; narzędzie zachowane i oznaczone Tool, stare podwójne cienie odłożone |
| HUD/dok i ochrona T02 | FAIL pomiaru kamery: liczono także ukryte narożniki | PASS kadru; FAIL dojść L8 | PASS w 1080×2340, 390×844, 540×960; ochrona 43 korzeni zachowana |

Zmiana granicy kamery: ograniczamy użyteczny obszar świata y=0,10…0,85, bo resztę zasłaniają stały HUD/dok. Margines pozostaje 2 kratki, działka 20×20. Dawny test pełnych narożników wykluczał pokazanie płotu wymagane makietą. Test rzeczywistego panoramowania sprawdza wszystkie cztery narożniki użytecznego obszaru przy różnych zoomach/proporcjach. Pełna mapa, las, mgła i nawigacja Całość pozostają T21; `plot-v3.png` to wyłącznie pomocniczy render granicy, bez HUD.

### Spis obiektów każdej iteracji

Warstwy jednego obiektu są zgrupowane; powtarzalne elementy mają liczebność. Te same kategorie występują we wszystkich trzech kadrach (pełne ilości ogrodzenia/ścieżek podajemy także dla renderu oddalonego). Każdy wiersz jest oceną obecności, źródła oraz sensu fizycznego i rozgrywki w R1/R2/R3.

| Obiekt i liczba | Źródło / dlaczego tutaj | R1 | R2 | R3 |
|---|---|---|---|---|
| Podłoże: 1 malowana trawa | MAPA-v3, ziemia pod obiektami | PASS | PASS | PASS |
| Dom: 1 budynek / 7 oryginalnych warstw z gankiem | T22, makieta, dom 4×4 za grządkami | PASS | PASS | PASS |
| Rabaty 1–6: 6 pustych ram z ziemią | T02/T52, zatwierdzona siatka 2×3 | PASS | PASS geometrii, dojścia trzech FAIL | PASS geometrii i dostępności |
| Basia: 1 NPC | T07, obok stołu na trawie | PASS | PASS | PASS |
| Stół: 1, ławka: 1, krzesło: 1 | T02/T07, stanowisko Basi na prawo od rabat | PASS | PASS | PASS; stopy NPC poza ich bounds |
| Stragan: 1, trzy bukiety i koszyk owoców: 4 szt. | T14, makieta; istniejący wariant straganu L2 i oryginały Inbox | PASS | PASS | PASS; towar podparty w obrysie lady |
| Ogrodzenie: 76 pełnych przęseł × 2 belki, 80 słupków, 4 bramy | MAPA-v3, granica 20×20, wyjścia NW/SW/SE/NE | FAIL: lokalizacja przecina rabaty | PASS granicy, NE poza kadrem startowym | PASS; NE w kadrze, pozostałe w renderze oddalonym |
| Ścieżki: 10 połączonych linii (pętla, ganek, stragan, szklarnia, para, Basia i 4 wyjścia) | Makieta i szkic właściciela, dojścia do funkcji | FAIL: wejście przez przyszłą parę | FAIL L8 przy trzech rabatach | PASS |
| Miejsca odblokowań: 2 przerywane romby + paliki, 2 kapsuły | r.3.3: szklarnia 420/poziom 5; r.2.2: para 40 | FAIL czytelności napisów | PASS | PASS |
| Cienie: 6 nowych kontaktowych + 2 stare (R1/R2); 6 nowych (R3) | Podstawa domu, NPC, stołu, ławki, krzesła, straganu | FAIL: zdublowane stare cienie | FAIL: stare cienie bez przypisanej funkcji | PASS; stare zachowane nieaktywne w `_Odlozone` |
| HUD: 4 górne kapsuły, Kronika, pogoda; dok: 5 wejść | D11, ustalenia 11:12, layout R01 | PASS wyglądu, FAIL pomiaru kamery | PASS | PASS |

36 chronionych kwiatów, stare ogrodzenia/ścieżki/fundament i pozostałe nadmiarowe obiekty są zachowane, ale niewidoczne. Narzędzie pielęgnacji nadal aktywne funkcjonalnie, niewidoczne w idle. Nie ma dodatkowych zwierząt, awatara, studni, latarni ani losowych propsów.

### L1–L9 w każdej iteracji

| Punkt | R1 | R2 | R3 — końcowa |
|---|---|---|---|
| L1: stopy NPC na ziemi | PASS: poza meblami | PASS | PASS: obrys stóp i kotwica ≤0,08 u, w podłożu i poza bounds stołu/krzeseł/domu/rabat |
| L2: Y-sort od kontaktu z ziemią | PASS | PASS | PASS: poprawne CozyWorldDepth i SortingGroup względem Y wszystkich obiektów |
| L3: podparcie / cień | FAIL: stary podwójny cień oraz narzędzie błędnie opisane jako towar | FAIL: stare podwójne cienie | PASS: 6 cieni; baza ≤0,12 u od dołu alfy, cień ≤0,02 u od kotwicy, alfa ≤0,28; towary na ladzie |
| L4: spójny graf ścieżek do celów | FAIL: ścieżka przez miejsce przyszłej pary | FAIL: trzy zapisane dojścia oddalone 0,497–0,617 u | PASS: 10/10 ścieżek, wszystkie cele ≤0,45 u, 4 bramy ≤0,02 u |
| L5: ciągły płot, przerwy w bramach | PASS końców belek, lokalizacja FAIL w kryterium ogrodzenia | PASS | PASS w zbliżeniu i oddaleniu; końce belek, nie AABB sprite’ów |
| L6: siatki i odstępy | PASS | PASS | PASS: wspólna siatka rabat, 20 równych odcinków na krawędź płotu |
| L7: cel i źródło każdego obiektu | FAIL: rola narzędzia i stare cienie | FAIL: dwa cienie bez przypisanego celu | PASS: brak nieopisanych rendererów, źródła w metadanych SceneLayoutSubject i spisie powyżej |
| L8: dostępność / HUD | FAIL: stara klamra kamery i małe kapsuły | FAIL: trzy dojścia | PASS: kadr startowy i kapsuły y=0,10…0,85, trzy proporcje ekranów, dojścia przy krawędziach rabat |
| L9: skala kategorii | PASS | PASS | PASS: dom ok. 2,85 wysokości Basi, stół ok. 0,63; dom 2,20 szerokości rabaty |

**Otwarte FAIL po R3: brak w zakresie zleconych poprawek i L1–L9.** To samoocena autora, nie odbiór właściciela. Stragan pozostaje istniejącym wariantem L2 z dodanym towarem, a ścieżki i ogrodzenie są geometrią; nie zmieniano oryginalnych grafik, PPU ani pivotów. Końcową kontrolę Gemini wykonuje koordynator po pushu.

### Walidator i dowody rundy 2

`SceneLayoutValidator` jest ogólny: mierzy alfy w obrębie rzeczywistego rect sprite’a, stopy/kontakt/podparcie/sortowanie, odległości i spójność grafu odcinków ścieżek (także lokalne linie i zamknięte pętle), równą siatkę dwóch osi, końce narysowanych belek, pokrycie rendererów źródłami, dozwolone liczby kategorii według jawnego spisu planu oraz safe area celów. `SceneLayoutSubject` przechowuje funkcję i źródło, kotwicę gruntu, punkt podejścia oraz cień/podparcie. `T52LayoutValidator` dodaje liczby i układ tej karty. Cel przy rabacie musi leżeć ≤0,12 u od jej rzeczywistego bounds, aby sam punkt na odległej ścieżce nie dawał fałszywego PASS. Wizualne buźki i sens źródła nadal wymagają oględzin.

- `after.png`, `after-empty.png`: końcowy kadr R3, identyczny pusty start.
- `compare-v3.png`: **lewo gra, prawo makieta-v3-start.png**.
- `ab-v3r2-r1.png`, `ab-v3r2-r2.png`, `ab-v3r2-r3.png` (+ JSON): wszystkie otwarte i ocenione; zmiany R2/R3 7,392% / 0,703%, bez punktacji jakości.
- `plot-v3.png`: końcowa pełna granica 20×20, cztery wyloty i ciągły płot.
- `layout-validator-v3r2.json` i nadpisany `layout-validator-v3.json`: końcowy raport tej rundy; poprzedni raport zachowany poza repo w kopii wejścia.
- Wzorce: ponownie otwarto **wszystkie 12 plików** z listy „Otwarte wzorce” powyżej oraz wejściowy `compare-v3.png`. Wymagane dokumenty karty i LOGIKA_SCENY przeczytane. Kopia wejścia: `/workspace/koordynacja/backup/t52-v3r2-before`; dodatkowa kopia handoff: `t52-v3r2-handoff`; dowody sprzed nadpisania: `t52-v3r2-evidence-before` w tym samym katalogu backup.

Końcowy walidator: **49 PASS / 0 FAIL** na zapisanej, ponownie otwartej scenie. Samoocena R3 miała 47 punktów; późniejszy przegląd dodał dwa pomiary bez zmiany obrazu: dozwoloną liczebność kategorii i zgodność słupków z końcami przęseł. Widoczny odcinek belek poza domem/HUD: ≥3,16 u (próg 0,5 u), NE (2,40; 3,97) w kadrze dla wszystkich trzech proporcji. Siatka rabat i słupki odchylone <0,003 u. Wszystkie 16 punktów dojścia leży na ścieżkach; graf połączony 10/10. 3338/3338 plików grafik i metadanych bez zmian, wszystkie 5880 wcześniejszych ID sceny zachowane; 43 chronione korzenie (6/36/stół) przechodzą manifest T02. Duży diff sceny wynika z geometrii i zachowania poprzednich wersji w nieaktywnym archiwum; nic nie usunięto.

EditMode batchmode na końcowym kodzie: **41 PASS / 0 FAIL / 0 skip**, 42,76 s, w tym 10 prób celowo psujących L1–L9 (L6: grządka oraz słupek). Wcześniejsze 38/38 i 40/40 są próbami przed uzupełnieniem listy dozwolonych obiektów/słupków; zachowane w logs jako `before-allowlist` i `before-post-check`. Końcowe XML: `/workspace/koordynacja/logs/t52-v3r2-editmode.xml`; PlayMode: **3 PASS / 0 FAIL / 0 skip**, 6,46 s; `/workspace/koordynacja/logs/t52-v3r2-playmode.xml`. Po obu zestawach **3797/3797 plików źródłowych zgodnych** z żywym projektem i nakładką testową (pełne SHA256: `test-source-v3r2.json`). XML skopiowane do dowodów jako `editmode-v3r2.xml` i `playmode-v3r2.xml`; czasy i zakres: `test-results-v3r2.json`. Scena SHA256: `84a23d6602e56c2293699e2b17bca73fd98d10cf9c882242f182ca490098ba02`. Wszystko w `/workspace/koordynacja/wt-t52`, bez Play/testów w żywym Editorze. Kod i scena były zsynchronizowaną nakładką na detached worktree 7770e91; manifest SHA256 3797 plików dokumentuje rzeczywistą wersję testowaną, nie sam historyczny HEAD.

Bez Gemini, Antigravity, instalacji i wydatków; 0 kredytów.


Końcowy stan żywego Editora: Play=false, dirty=false, QA override pusty, zero aktywnych komponentów Evidence. Normalnego profilu i kopii `.bak/.tmp` brak przed/po; `editor-final-v3r2.json`. Nie automatyzowano okien ani fokusu. Po przeładowaniach domeny lokalny MCP chwilowo rozłączał się; po kompilacji wznowiono połączenie z tym samym Editorem, bez drugiego procesu w żywym katalogu. Scena i jej SHA256 pozostały zgodne. Przegląd diff plików autorskich bez błędów whitespace; serializator Unity sam zapisuje puste pola YAML ze spacjami — pliku sceny nie poprawiano tekstowo.

Publikacja tej rundy z kopii `/workspace/koordynacja/t52-delivery` (Git żywego katalogu read-only), uprzednio `fetch` i `pull --ff-only` do b6e3675. Przewidziany **jeden zwykły push** na `codex/t52-uklad-ogrodu`; bez merge, zmiany opisu PR, Gemini/Antigravity i przepisywania historii. Potwierdzenie z SHA pushu jest przekazywane w końcowym raporcie i poza repo w `/workspace/koordynacja/logs/t52-v3r2-publish.json`. Odbiór obrazu i ocena Gemini należą do koordynatora/właściciela; nie zastępuje ich zielony walidator. Rollback: zwykły commit przywracający wybrane pliki z b6e3675, z AgentAutomation przed zmianą sceny żywego projektu, bez resetu lub usuwania pracy.

## Runda 3 — poprawki po recenzji Antigravity 5/10 (15.10.2026)

Wejście: HEAD `0f8bb6f`, recenzja `/workspace/koordynacja/review/agy2-r2.txt`. Walidator na **niezmienionej** scenie r2 sam dostał FAIL i ten wynik zostaje: `/workspace/koordynacja/logs/t52-r3-validator-before.json` (54 kontrole, 5 FAIL). Nowe reguły są w `Assets/Editor/SceneLayoutValidator.cs`, `Docs/Plan/LOGIKA_SCENY.md` i `PROMPT_LOGIC_CHECK.txt`. Samoocena skończona w **czwartej** iteracji pętli wizualnej (limit pętli 4; zlecenie prosiło o 3 — czwarta była potrzebna, bo bukiet w skrzynce rysował się pod nieprzezroczystą siatką skrzynki). Robocze kadry: `Library/SelfCheck/v3r3-iter1…4.png`, poza Gitem. Rendery Camera.Render, Edit Mode, 1080×2340, bez Play i bez fokusu.

### Co walidator łapie nowego i czy r2 FAIL

| Reguła | Co mierzy | Wynik na scenie r2 (before) |
|---|---|---|
| L3 cień obejmuje podstawę | Elipsa alfa 0,12–0,28, wysokość ≥0,12 u, bounds cienia zawierają środkowe 70% dolnej krawędzi | FAIL: stół, krzesło, dom, Basia, ławka, stragan — cienie ~0,09 u wysokości, węższe od podstawy |
| L4 osie ścieżek | Styk osi ≤0,08 u (szerokość kreski nie skleja luki); wolny koniec ≤0,18 u od celu albo poza działką | FAIL: kikut „Miejsce kolejnej pary” (0,27 u) i „Szklarnia” (0,31 u) |
| L8 stopy i znaczniki | Stopy i bounds znacznika ≤0,30 u od krawędzi ścieżki; grządki zostają na progu 0,45 u | FAIL: Basia 0,52, ławka 0,37, znacznik szklarni 1,84, znacznik pary 0,39 |
| L8 etykiety | Odstęp ≥0,07 u od alfy domu, dachu i straganu | FAIL: kapsuła szklarni nachodziła na dom |
| L5 jeden obwód | Jeden komponent świata; skupisko 1–2 przęseł w całości wewnątrz kadru = osierocony fragment. Bieg, którego belka wychodzi z kadru, to ten sam płot przycięty ramką | FAIL: drugi widoczny kawałek przy prawej krawędzi (urywek za bramą NE) |

Stare reguły L1, L2, L6, L7, L9 oraz stary graf ścieżek „po szerokości” na r2 dalej PASS. Before JSON nie był nadpisywany.

### Iteracje

| Kryterium | Iter 1 Apply | Iter 2 Correct | Iter 3 Settle | Iter 4 końcowa |
|---|---|---|---|---|
| Ścieżka lewa: stragan → Para i dół, plus lewa kolumna grządek | dopisana, ale graf 9/10 (NW odcięty asymetrycznym stykiem) | PASS: wspólny wierzchołek (−3,10; 2,50) | PASS | PASS: kikuty puste, luki puste |
| Cienie pod Basią, stołem, ławkami, straganem, domem, skrzynką, beczką | za słabe / za małe | dopasowane, alfa 0,18 | alfa 0,26 | PASS: pomiar L3; pod butami Basi trawa ciemnieje z ~(166,204,112) do ~(129,140,78) |
| Płot: bez urywka przy prawej krawędzi | brama NE wyjechała poza kadr (4 kroki na zewnątrz) | brama NE lokalnie j=11, (2,91; 3,58), kadr portretu czysty | portret PASS; szeroki 16:9 łapał przycięte narożniki | PASS: portret bez urywka; narożniki ucięte ramką nie są drugim płotem |
| Znacznik szklarni wyżej i w lewo, bez dachu i bez HUD | +0,222 u w lewo i +0,333 u w górę (40 px / 60 px), wyszedł z kadru | nadal xMin −0,022, szeroki yMax 0,868 | +0,17 u w prawo i −0,25 u w dół | PASS kadru na 3 proporcjach; odstęp od dachu ~0,13 u (~23 px). Względem r2 netto ok. 9 px w lewo i 14 px w górę — pełne 40/60 px nie mieści kapsuły 3,72×0,46 u w safe area |
| Stragan: szyld, beczka z kwiatami, skrzynka z kwiatami, czerwone plony | szyld-kapsuła, beczka-owal, kwiaty obok | szyld na markizie, beczka 0,50×0,64 | deska drewna, kwiaty nadal zasłonięte | PASS: deska nad markizą, kwiaty w skrzynce po lewej, kwiaty na beczce po prawej, koszyk wiśni na ladzie |
| Basia przy ścieżce, obok stołu; ławki dostępne | Basia przesunięta | środek przy krawędzi stołu +0,05 u, dojście dopięte | PASS L1/L8 | PASS: stoi na ścieżce, stopy poza stołem |

### Spis obiektów kadru końcowego

| Obiekt | Po co tu stoi | Sens |
|---|---|---|
| Trawa | podłoże działki | kontakt stóp i cieni |
| Dom 4×4, ganek | makieta, środek-góra | bez zmian skali i warstw |
| 6 pustych grządek 2×3 | zatwierdzona siatka | puste, równe odstępy, dojścia ≤0,45 u |
| Basia | NPC przy stole, na ścieżce | stopy na ścieżce, nie na meblu |
| Stół, krzesło, ławka | stanowisko Basi | cienie kontaktowe, ławka ≤0,30 u od ścieżki |
| Stragan L2 | lewo od domu, jak makieta | oryginalny sprite, bez edycji PNG |
| Szyld „T52 Szyld straganu” | drewniana deska nad markizą | RoundedGardenPanel, kolor drewna, bez nowej bitmapy |
| Skrzynka kwiatów + bukiet a2-04 | lewy przód straganu | skrzynka z siatki, bukiet oryginalny na wierzchu |
| Beczka kwiatów + bukiet | prawy bok straganu | elipsa z obręczami (brak PNG beczki), kwiaty w otworze |
| Koszyk wiśni | czerwone plony na ladzie | oryginał cherry_2x |
| Płot 80 odcinków, 4 bramy | obwód działki | jeden komponent; brama NE w kadrze; dalsze przęsło ucina ramka |
| 10 ścieżek | ganek, bramy, stragan, Basia, Para, szklarnia, lewa kolumna grządek | osie stykają się ≤0,08 u, końce przy celach |
| Kapsuła szklarni i kapsuła Para | odblokowania 420 / 40 | poza dachem i poza HUD |
| Przerywane romby | miejsca odblokowań, nie cele ścieżki | bez zmian |
| HUD i dok | układ R01 | bez zmian |
| Cienie kontaktowe | pod postacią, meblami, straganem, domem, skrzynką, beczką | alfa 0,26 |

Brak psa, innych zwierząt, postaci gracza i buziek na roślinach. Stare towary straganu są nieaktywne w `_Odlozone`.

### L1–L9 kadru końcowego

| Punkt | Wynik |
|---|---|
| L1 | PASS. Basia na ścieżce obok stołu; kotwica stóp w trawie, poza bounds stołu, ławki, krzesła, domu i grządek. |
| L2 | PASS. SortingGroup idzie za Y kontaktu; Basia jest niżej na ekranie niż stół i rysuje się przed nim. |
| L3 | PASS. Cień każdej stojącej rzeczy obejmuje środkowe 70% dolnej krawędzi; alfa 0,26; wysokość ≥0,12 u. Towary mają punkt gruntu wewnątrz podpory. |
| L4 | PASS. Zero kikutów, zero luk osi, graf połączony. Lewa ścieżka dochodzi do strefy Para i do dolnej granicy oraz styka się z lewą kolumną grządek. |
| L5 | PASS. `worldComponents` 1, zero osieroconych skupisk w 1080×2340, 390×844 i 540×960. Prawy urywek r2 zniknął z portretu (brama NE j=11). |
| L6 | PASS. Siatka 2×3 i 20 odcinków na krawędź bez zmiany reguły. |
| L7 | PASS. Spis: postać 1, budynek 1, meble 5 (stół, krzesło, ławka, skrzynka, beczka), grządki 6, stragan 1, towary 3, odblokowania 4. Brak psa, gracza i buziek. |
| L8 | PASS. Stopy, ławka, stragan, oba znaczniki ≤0,30 u od ścieżki. Kapsuła szklarni nie wchodzi w dom. Wszystkie cele kadru w y 0,10–0,85 na trzech proporcjach. |
| L9 | PASS. Dom / Basia = 2,85; stół / Basia = 0,63. |

**Otwarte FAIL L1–L9: brak.** Ograniczenie wizualne, nie FAIL walidatora: pełne przesunięcie kapsuły o 60 px w górę i 40 px w lewo wychodziło z kadru (portret xMin −0,022, szeroki yMax 0,868). Zostało tyle, ile mieści safe area, z odstępem od dachu około 23 px. Szyld jest deską w kolorze drewna, nie ilustracją łuku z makiety — bez nowej bitmapy. Beczka jest siatką (w Inbox nie ma PNG beczki).

### Walidator i dowody rundy 3

Końcowy raport na zapisanej scenie: **54 PASS / 0 FAIL**. Pliki: `layout-validator-v3.json` (nadpisany) i `layout-validator-v3r3.json`. Before: `/workspace/koordynacja/logs/t52-r3-validator-before.json`.

- `after.png` i `after-empty.png`: kadr iteracji 4, 1080×2340.
- `compare-v3.png`: **lewo gra, prawo makieta-v3-start.png**.
- `ab-v3r3-r1.png` + `ab-v3r3-r1.json`: wzorzec | kandydat | diff wobec kadru r2. Zmiana 16,287% pikseli. To nie jest ocena 1:1. Pasek otwarty: układ domu, sześciu grządek, HUD i dok bez zmian; różnice siedzą przy straganie, ścieżce lewej, Basi, kapsule i płocie.
- Kopie przeglądu: `/workspace/koordynacja/review/after-r3.png` i `compare-r3.png`.
- Wzorce otwarte w tej rundzie: `Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png`, `makieta-v3-mapa-oddalona.png`, `architektura-mapy-v3.png`, `szkic-wlasciciela-14-47.jpg`, `grzadki-ok-dom-za-maly.png`, `skala-v3.md`, `Docs/Plan/Referencje/T52/07-owner-ref.jpg`, `01-R01-halina-kronika-ogrodu.jpg`, `02-R04-panel2-halina-dom-rabaty.jpg`, `04-JS-threejs-ogrod-6-rabat.png`, `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg` (tylko płot; pies, dziewczynka i ptaki nie są stawiane).

Testy batchmode wyłącznie w `/workspace/koordynacja/wt-t52`, bez Play i bez Test Runnera w żywym Editorze. EditMode **41 PASS / 0 FAIL / 0 skip**, 38,79 s (`/workspace/koordynacja/logs/t52-v3r3-editmode.xml`, kopia `editmode-v3r3.xml`). PlayMode **3 PASS / 0 FAIL / 0 skip**, 6,13 s (`/workspace/koordynacja/logs/t52-v3r3-playmode.xml`, kopia `playmode-v3r3.xml`). Walidator układu jest w tym zestawie EditMode. Bez Gemini i Antigravity. Jeden push na PR #12, bez merge i bez zmiany opisu PR.

