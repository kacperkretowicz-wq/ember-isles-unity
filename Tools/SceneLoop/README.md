# W1-r9 — polerka po r8e (17.10.2026)

Domyślne wejścia `W1StartComposition` wskazują `Composition/w1-r9.*.json`.
`prepare-w1-r9.py` tworzy pochodną zachowanego r8: jednolite płoty na granicy pól,
niewidoczne znaczniki rezerwacji przy zachowanej logice, ciepłą wariację trawy
i pięć detali z istniejących grafik. Źródłowe v3, ścieżki, chroniony rdzeń,
oryginały i importery bez zmian. Nie uruchamiać Unity w tej rundzie.

```bash
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/prepare-w1-r9.py
Tools/SceneLoop/review-w1-r9.sh --offline /tmp/w1-r9-review
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/preview-w1-r8.py --out /tmp/w1-r9-review --plan Tools/SceneLoop/Composition/w1-r9.plan.json --registry Tools/SceneLoop/Composition/w1-r9.registry.json --reference /workspace/koordynacja/review/w1-r7/odbior/r8e/final --label r9 --meadow /tmp/w1-r9-review/compile/meadow.ppm
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/export-polish-r9.py --out /tmp/w1-r9-review
PYTHONDONTWRITEBYTECODE=1 python3 /workspace/wt-narzedzia/Tools/Polish/polish.py --scene W1 --root /workspace/wt-w1-r4 --render /tmp/w1-r9-review/po/w1-start.png --data /tmp/w1-r9-review/polish-scene.json --reference Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg --out /tmp/w1-r9-polish
```

Wskaż nowe katalogi wynikowe. `--offline` kończy wrapper przed wywołaniami Unity;
wariant bez tej flagi służy późniejszemu odbiorowi przez koordynatora. Zawiera
te same bramki co r8 oraz nowe kontrole planu, podparcia i kompilacji. Eksport
Polish `--data` dotyczy projekcji sprite'ów/cieni, nie mierzonych rendererów ani
proceduralnego płotu. Kandydaci Polish wymagają oceny okiem, nie są FAIL walidatora.
Wyniki, porównania i samoocena 2–3×: `/workspace/koordynacja/review/w1-r7/r9-audyt/`;
aktualny status: `/workspace/koordynacja/review/w1-r7/STATUS-r9.md`.

# W1-r8 — historyczny odbiór offline (16.10.2026)

Historyczne wejścia rundy r8 to `Composition/w1-r8.plan.json` i rejestr r8.
Generator `prepare-w1-r8.py` odtwarza je z zachowanej r7; źródła, importery, v3 i chroniony rdzeń pozostają nietknięte. G03 jest zamkniętym placem 4,2×1,7, przy zachodniej drodze, z tabliczką W4. Stan `Locked` i etap wczesnego samouczka są kontraktem podglądu; uruchomienie odblokowania należy do T13/T14.

Kontakt ma jeden profil z dolnych pikseli oryginalnej alfy, złączony z krótkim rzutem, alfa 0,265. `CozyWorldDepth.footOffset` sortuje po zmierzonej podstawie bez zmiany importowanych pivotów. Grounding sprawdza także pivot/teren i brak cienia; różnorodność uwzględnia sąsiedztwo na siatce i po projekcji. Python bada również nakładanie alfy kwietnych dekoracji. `LayoutValidator_R8` zawiera pomiar prawdziwego SpriteRenderer i negatywne przesunięcie cienia; jego uruchomienie w Unity nadal jest wymagane do odbioru silnika.

W tej rundzie właściciel zabronił uruchamiania Unity. Poniższe polecenia pracują **wyłącznie offline** (istniejące DLL/Mono służą kompilacji, bez procesu Editor):

```bash
python3 Tools/SceneLoop/prepare-w1-r8.py
Tools/SceneLint/build.sh Tools/SceneLoop/Composition/w1-r8.plan.json Tools/SceneLoop/Composition/w1-r8.registry.json
python3 Tools/SceneLoop/lint-w1-r4.py /tmp/w1-r8-lint --plan Tools/SceneLoop/Composition/w1-r8.plan.json --registry Tools/SceneLoop/Composition/w1-r8.registry.json --roadside
python3 Tools/SceneLoop/grounding-r8.py --out /tmp/w1-r8-audyt
python3 Tools/SceneLoop/verify-r8-managed.py --out /tmp/w1-r8-audyt/compile
python3 Tools/SceneLoop/preview-w1-r8.py --out /workspace/koordynacja/review/w1-r7/r8-audyt
```

Kompilacja offline wymaga zachowanych plików `Library/Bee/artifacts/*.dag/*.rsp`
i `.rsp2` z odbioru Unity (opcjonalne `--bee-dir`). Skrypt używa dokładnych
referencji, symboli i analizatorów tych assemblies; sprawdza listy źródeł oraz
referencje z aktualnymi asmdef. Brakujące lub niezgodne dane przerywają kontrolę.
Nie dodaje Newtonsoft do assembly testów. Wyniki DLL i kopie parametrów trafiają
do `--out`; testy danych uruchamia Mono z nowo skompilowanej assembly testów.

Projekcja wymaga aktualnego `compile/preflight.json` i historycznych kadrów w sąsiednim `odbior/po-merge-2000/final`. Jest jawnie oznaczona **NIE RENDER UNITY**; nie potwierdza filtrowania, oświetlenia, UI ani wydajności silnika. Wyniki i granice: `/workspace/koordynacja/review/w1-r7/STATUS-r8.md`. Poniższa dokumentacja opisuje wcześniejsze rundy i nie znosi zakazu Unity z rundy r8.

# Pętla sceny W1 (plan → render → lista błędów)

Jeden obrót bez ręcznego ustawiania obiektów:

1. `Tools/SceneLint/build.sh` — walidator logiki planu (L1–L13 na danych, ~1 s, bez Unity).
   FAIL zatrzymuje pętlę: najpierw poprawia się plan (`ogrod.plan.json`) albo rejestr (`assety.json`).
2. `Tools/SceneLoop/unity-batch.sh` — Unity batchmode przez `flock /workspace/koordynacja/unity-batch.lock`,
   tylko gdy nie działa inny batchmode i `free -g` > 4G, `DISPLAY=:3 -force-glcore`.
   `Ember.SceneBuild.W1LoopRunner.Run` buduje scenę podglądu (niezapisaną) przez `PlanSceneBuilder`
   ze skalą z rejestru, renderuje 1080×2340: `w1-start.png` (kadr startu, skala makiety albo mniejsza,
   jeśli wymagane obiekty nie mieszczą się w pasie bez HUD) i `w1-calosc.png` (cała działka).
3. Kontrole pikseli (`renderchek.json`, współrzędne od lewego górnego rogu): kadr i safe area, skala
   wobec makiety (dom 778 px), widoczność cienia na ziemi (kadr diagnostyczny bez obiektów), pokrycie
   70% spodu cieniem, kontakt spodu rysunku z podstawą (nic nie wisi), ciągłość ścieżek w kolorze,
   ciągłość belek płotu, bramy na linii płotu, etykiety poza dachem, udział pustej trawy.
   L2 porównuje pełny render z tym samym kadrem uporządkowanym według kotwic stóp;
   nie myli prześwitujących krawędzi ze złym sortowaniem. L4 bada grunt bez słupków
   (także `Gate post`) i belek, próbkuje co pół piksela z tolerancją rasteryzacji 1 px.
   Ciągłość grafu i końce drogi nadal sprawdza niezależny walidator danych.
   Cienie słupków i palików powstają z tego samego standardu rejestru.
4. `Tools/SceneLoop/raport.py` — `bledy.txt` (po polsku, numer + miejsce na obrazie),
   `w1-start-bledy.png` (zaznaczenia), `w1-start-etykiety.png` (kapsuły UI miejsc),
   `w1-vs-makieta.png` (gra po lewej, makieta po prawej) i `poprawki.json`.
5. Automatyczna poprawka tylko w granicach zasad: alfa cienia +0,04 (maks. 0,28) i margines kadru.
   Wszystko inne (pozycje, pivot, asset) poprawia model w planie/rejestrze i uruchamia pętlę ponownie.

Uruchomienie: `Tools/SceneLoop/petla.sh /workspace/koordynacja/noc/claude-w1/petla [maks_obrotów=3]`.
Wznowienie po ręcznej poprawce narzędzia: `Tools/SceneLoop/petla.sh <ten-sam-katalog> 3 3`
uruchamia tylko obrót 3. Zakres numerów to zawsze 1–3; istniejący katalog obrotu nie jest nadpisywany.
Domyślny wzorzec pochodzi z repo (`Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png`).

Wynik z 0 FAIL idzie do jednej oceny; FAIL logiki = NIE niezależnie od punktów.
JSON zawiera również ocenę ułożonych kapsuł etykiet. `raport.py` można ponowić bez dublowania
kontroli; numer błędu i nazwa kadru zgadzają się z `bledy.txt` i obrazami `*-bledy.png`.

Testy raportu bez Unity: `python3 -m unittest discover -s Tools/SceneLoop -p "test_*.py" -v`.
Testy renderu są w `W1RenderOrderTests` (EditMode, rzeczywisty Camera.Render), w tym celowo
odwrócona kolejność i przywrócenie stanu RenderTexture. Wrapper zamyka deskryptor blokady
w procesie Unity i jawnie zwalnia go przy wyjściu, aby procesy pomocnicze nie blokowały następnego obrotu.

To podgląd geometrii działki: nie zapisuje sceny produkcyjnej, nie implementuje HUD,
rozgrywki, całej mapy ani odbioru T52. Jedna proporcja obrazu nie potwierdza trzech urządzeń
iPhone; osobno pozostają odbiór assetu straganu i końcowa recenzja wizualna.
# W1-r2 — jedna kompozycja, 16.10.2026

Dom w domyślnym podglądzie ma 778 px szerokości (1,000× makiety). `W1StartComposition` wylicza kadr z bounds, bez renderowanego szukania. Stragan ma jawną kotwicę podglądu `(−0,95; −7,05)` u i cień kontaktowy 0,27; źródłowa mapa, ścieżki, importery i scena produkcyjna pozostają bez zmian. Historyczny tryb runnera: `-w1Legacy true`.

Do odtworzenia czterech narzędzi użyj dokładnych źródeł ich PR-ów przez `git show` (bez merge):

```bash
python3 Tools/SceneLoop/prepare-review-quality.py /tmp/w1-r2-review
Tools/SceneLoop/review-batch.sh /tmp/w1-r2-review/editmode.log -runTests -testPlatform EditMode -assemblyNames Ember.SceneBuild.Tests -testResults /tmp/w1-r2-review/editmode.xml
Tools/SceneLoop/review-batch.sh /tmp/w1-r2-review/render.log -job-worker-count 2 -executeMethod W1ReviewQuality.Run -r2Out /tmp/w1-r2-review -r2Stage render
python3 /tmp/w1-r2-review/before/raport-before.py /tmp/w1-r2-review/before
python3 Tools/SceneLoop/raport.py /tmp/w1-r2-review/after --makieta Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png
Tools/SceneLoop/review-batch.sh /tmp/w1-r2-review/quality.log -job-worker-count 2 -executeMethod W1ReviewQuality.Run -r2Out /tmp/w1-r2-review -r2Stage reports
```

Runner sprawdza >4 GB `available` i brak Unity wewnątrz wspólnego `flock`, z `HOME=/home/box`, `DISPLAY=:3` i `-force-glcore`. Kod wyjścia Unity nie zastępuje werdyktów JSON: etap raportów zachowuje także FAIL narzędzi. `prepare-review-quality.py` tworzy tymczasowe `Assets/Editor/Quality/` i `Assets/Editor/W1ReviewQA/`; po zakończeniu zachowaj je poza repo jako kopię dowodową. Hashe i pochodzenie są w `tool-sources.json`.

Nowy wynik W1-r2: [dowody i ograniczenia](../../Docs/Evidence/W1-r2/README.md). **51/51 EditMode, 3/3 Python; ShadowContact PASS.** ZoomSheet ma trzy FAIL, ogólny RenderCheck zachowuje wskazania pełnego planu, a DepthRule siedem wcześniejszych wpisów (delta r2 = 0). To podgląd W1, bez odbioru produkcyjnego UI i urządzeń. Poniższa pętla trzech obrotów opisuje historyczną sesję W1, nie proces korekty r2.

Ogólny `RenderCheck` w QA analizuje zapisany obraz oraz zmierzone kotwice, w tym przesunięty G03; etap `reports` nie tworzy następnej kompozycji. DepthRule porównuje zarówno oryginalny baseline narzędzia, jak i snapshot źródeł `f9164e9`; drugi wynik jest deltą r2, a nie podmienionym baseline.

# W1-r4 — kamienne ścieżki i zagospodarowanie działki

Historyczna kompozycja r4 korzysta z `Composition/w1-r4.*.json`. Poprzednie r3 i kanoniczne PlanSceny/v3 pozostają źródłami tylko do odczytu. `prepare-w1-r4.py` odtwarza pochodne JSON z zachowanych r3 i metadanych oryginalnych obrazów. Obrysy przejść i rezerwacji są wspólne dla rysunku i walidatora. Bieżący domyślny podgląd to r5 (niżej); do odtwarzania obrazu r4 trzeba jawnie podać `-w1Plan` i `-w1Registry` oraz historyczny runner r4. Nowa reguła usytuowania celowo odrzuca dawną pozycję straganu.

```bash
python3 Tools/SceneLoop/prepare-w1-r4.py
Tools/SceneLint/build.sh Tools/SceneLoop/Composition/w1-r4.plan.json Tools/SceneLoop/Composition/w1-r4.registry.json --json=/tmp/w1-r4-qa/PlanLogicValidator.json
python3 Tools/SceneLoop/lint-w1-r4.py /tmp/w1-r4-qa
Tools/SceneLoop/review-batch.sh /tmp/w1-r4-qa/editmode.log -job-worker-count 1 -runTests -testPlatform EditMode -assemblyNames Ember.SceneBuild.Tests -testResults /tmp/w1-r4-qa/editmode.xml
Tools/SceneLoop/review-batch.sh /tmp/w1-r4-qa/render.log -job-worker-count 1 -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Out /tmp/w1-r4-qa/render
python3 Tools/SceneLoop/raport.py /tmp/w1-r4-qa/render --makieta Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png
```

Utwórz katalog wyjściowy przed CLI C#. Wrapper wymusza HOME=/home/box, DISPLAY=:3, -force-glcore, wspólny flock i available >4 GB. Przy buforze UPM tylko do odczytu wskaż `UPM_CACHE_ROOT` na zapisywalną kopię istniejącego bufora; bez zmian manifestu/instalowania pakietów.

`w1-dzialka.png` pokazuje całą działkę w 1800×1200, dodatkowo są pionowe kadry startu i całości oraz diagnostyka cieni. Wszystko przez Camera.Render w osobnym worktree; bez Play Mode i zapisu sceny. `do_zakupu` usuwa ozdobę w etapie zakupu jej slotu. `w_rezerwacji` dopuszcza ozdobę we własnym zamkniętym miejscu tylko przy pełnym zawarciu; drogi, NPC i inne obiekty nadal z nim kolidują. Testy obejmują wyjście poza miejsce i kolizję z inną ozdobą.

Adapter lint pobiera dwa pliki PR #49 z przypiętego commita, zachowuje oryginał i diff reguły rezerwacji, eksportuje stany 0–9; nie wyłącza progów kontroli. Dane historycznego kanonicznego planu mogą celowo FAILować nowe kontrole footprint i metadanych; nową kompozycję waliduje się z jej własnym, jawnym rejestrem.

# W1-r5 — stragan przy drodze klientów

Decyzja Kacpra 16.10 13:14 zastępuje wymóg ustawienia straganu przed domem. `prepare-w1-r5.py` bierze zachowane r4 i przenosi G03 do zatoczki przy P09 od bramy NE (Okolica). P05 prowadzi klienta do lady; W1 i trasy sprzedaży korzystają z tego samego miejsca. Jedyny przesunięty dodatkowy obiekt to krzew W431 kolidujący z nowym footprintem. Pozostałe obiekty i ścieżki r4 pozostają identyczne. Kadr przesuwa się o 0,55u w prawo przy tej samej skali domu 778 px.

Rezerwacja W4: 2×1,2 kratki, front +y, wejście i klient poza bryłą, skala obecnego wariantu 0,41 szerokości domu. To kontrakt dla przyszłego assetu, którego jeszcze nie ma. W1 pozostaje bez odbioru właściciela do wymiany straganu w W4. Nowy walidator bada skraj działki (0–4 kratki), brak frontu/osi domu, pętlę do 1,4 szerokości domu, krótkie dojście od wskazanej drogi i bramę klientów; wszystkie kontrole kolizji/rozbudowy nadal działają. `roadside-lint.py` portuje tę regułę do przypiętego lint PR #49. Oryginał, pełny diff, adapter i hashe są zachowane w dowodach.

```bash
mkdir -p /workspace/koordynacja/review/w1-r5
python3 Tools/SceneLoop/prepare-w1-r5.py
Tools/SceneLint/build.sh Tools/SceneLoop/Composition/w1-r5.plan.json Tools/SceneLoop/Composition/w1-r5.registry.json --json=/workspace/koordynacja/review/w1-r5/PlanLogicValidator.json
python3 Tools/SceneLoop/lint-w1-r4.py /workspace/koordynacja/review/w1-r5 --plan Tools/SceneLoop/Composition/w1-r5.plan.json --registry Tools/SceneLoop/Composition/w1-r5.registry.json --roadside
UPM_CACHE_ROOT=/tmp/w1-r4-upm LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 Tools/SceneLoop/review-batch.sh /workspace/koordynacja/review/w1-r5/editmode.log -job-worker-count 1 -runTests -testPlatform EditMode -assemblyNames Ember.SceneBuild.Tests -testResults /workspace/koordynacja/review/w1-r5/editmode.xml
UPM_CACHE_ROOT=/tmp/w1-r4-upm LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 Tools/SceneLoop/review-batch.sh /workspace/koordynacja/review/w1-r5/render.log -job-worker-count 1 -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Out /workspace/koordynacja/review/w1-r5/final
python3 Tools/SceneLoop/raport.py /workspace/koordynacja/review/w1-r5/final --makieta Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png
```

`UPM_CACHE_ROOT` wskazuje istniejącą zapisywalną kopię bufora. Bez instalacji pakietów, generowania obrazów ani używania odrzuconego `po.png`. Porównania do r4 są regresją własnej gry; v3 pozostaje nienaruszonym wzorcem geometrii, a jej dawne ustawienie straganu zastępuje decyzja 13:14. Obrazy z generatora nie są źródłem układu r5.

# W1-r6 — nowy stragan W4 przy P09

Właściciel zlecił 16.10 nowy stragan L1 i jego pełną widoczność obok domu.
`prepare-w1-r6.py` bierze zachowane r5 oraz skopiowane oryginały W4 i tworzy
nową pochodną kompozycję, bez zapisu v3, PlanSceny i sceny produkcyjnej.
G03 stoi w (10,08; 2,40), w tej samej rezerwacji 2×1,2, przy zachowanej P09;
przesunięte są tylko G03, krótkie dojście P05 i zatoka klienta W1.
Kadr obejmuje całe PNG domu/straganu z marginesem 0,06u, w dotychczasowej
bramce skali domu 0,98–1,02 makiety. Inne obiekty i P09 nie są przesuwane.

Nowy stragan nie korzysta z historycznej maski `estate_stall.png`.
`cien_asset` wskazuje osobny PNG o wspólnym płótnie/pivocie, rysowany jeden raz.
`W1StallVisibility` porównuje pełny Camera.Render z izolowanym straganem,
na nieprzezroczystym wnętrzu sprite'a. PASS wymaga zera zasłoniętych pikseli
oraz pełnego zmieszczenia w kadrze. EditMode przywraca dawną pozycję jako
przypadek negatywny: musi wykryć rzeczywiste zasłonięcie przez dom.

```bash
python3 Tools/SceneLoop/prepare-w1-r6.py
Tools/SceneLint/build.sh Tools/SceneLoop/Composition/w1-r6.plan.json Tools/SceneLoop/Composition/w1-r6.registry.json --json=/workspace/koordynacja/review/w4-assets/w1/PlanLogicValidator.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/lint-w1-r4.py /workspace/koordynacja/review/w4-assets/w1 --plan Tools/SceneLoop/Composition/w1-r6.plan.json --registry Tools/SceneLoop/Composition/w1-r6.registry.json --roadside
UPM_CACHE_ROOT=/tmp/w1-r4-upm LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box Tools/SceneLoop/review-batch.sh /workspace/koordynacja/review/w4-assets/w1/render.log -job-worker-count 1 -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Out /workspace/koordynacja/review/w4-assets/w1/final
UPM_CACHE_ROOT=/tmp/w1-r4-upm LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box Tools/SceneLoop/review-batch.sh /workspace/koordynacja/review/w4-assets/w1/editmode.log -job-worker-count 1 -runTests -testPlatform EditMode -testResults /workspace/koordynacja/review/w4-assets/w1/editmode.xml
```

Bieżące wyniki, render, porównania i status commitów:
`/workspace/koordynacja/review/w4-assets/STATUS.md`.
Status assetu pozostaje warunkowy do odbioru właściciela.
