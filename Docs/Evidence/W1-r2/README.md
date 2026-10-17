# W1-r2 — poprawki draft PR #40, 16.10.2026

**Kadr startowy 1080×2340 i cień poprawione. Pełny odbiór wizualny/UI: NIE; jawne ograniczenia poniżej.** Jedna implementacja i jedna ukończona seria renderów poprawkowych. [Plan przed implementacją](PLAN.md), [checklista](CHECKLISTA.md), [manifest i hashe](manifest.json).

| Pomiar | Przed — historyczny W1 | Po — nowy wynik r2 |
|---|---:|---:|
| Dom / makieta | 643 px / 778 px = 0,827× | **778 px = 1,000×** |
| Pusta trawa w pasie roboczym | 44,6% | **30,1295%** |
| Stragan / dom, szerokość alfy | 0,410 | **0,410** |
| Opacity cienia straganu | 0,18 | **0,27** (PNG 69/255) |
| ShadowContact | FAIL, styk 82,08%, wyciek 22,39%, ΔL*=5,53 | **PASS, styk 100%, wyciek 0%, ΔL*=8,568** |
| Kapsuła pary | pomijana przez filtr kotwicy X<0 | **(40,1360,317,64) px, bez kolizji** |

Kamera: środek `(0,920576; −6,781307)` u, ortho `6,616966`. Wielkość domu w świecie nadal 4,4 u. W1-r2 przesuwa wyłącznie kotwicę rysunku straganu w podglądzie na `(−0,95; −7,05)` u; podstawa i graf źródłowej mapy pozostają niezmienione. To świadomy override pokazany w JSON, bez integracji nawigacji produkcyjnej. Strzałka przy kapsule pary wskazuje prawdziwy cel poza lewą krawędzią; miejsce zakupu nie zostało przeniesione.

## Obrazy

- [Przed / po](compare-before-after.png), [po / makieta v3](compare-w1-r2-v3.png).
- [Przed — surowy render](before/w1-start.png), [po — surowy Camera.Render](after/w1-start.png), [po — etykiety screen-space w dowodzie](after/w1-start-etykiety.png).
- [Cała działka po](after/w1-calosc.png), nie cała mapa 48×136.
- ZoomSheet: [przed](before/ZoomSheet/w1-start-etykiety.zoomsheet.png), [po](after/ZoomSheet/w1-start-etykiety.zoomsheet.png), [regiony](after/regions.json).
- ShadowContact: [przed](before/ShadowContact/stragan.shadowcheck.png), [po](after/ShadowContact/stragan.shadowcheck.png), [faktyczna para sprite/cień](after/stragan_shadow.png), [transform i alfa](after/shadow-transform.json).

Obraz `before/` pochodzi z wcześniejszej sesji W1 (`f9164e9`), nie z nowego uruchomienia. Nowy pomiar jego cienia pochodzi z budowy oryginalnego podglądu bez override r2. Para do ShadowContact jest próbkowana z rzeczywistego SpriteRenderera cienia w tej samej siatce co oryginalny sprite; 24 px paddingu zapobiega obcięciu. Oryginały, pivoty, importery i PPU nie były edytowane.

## Testy i cztery narzędzia

- **EditMode SceneBuild: 51/51 PASS**, zero skipped: [XML](editmode.xml). Nowy `LayoutValidator_W1R2` sprawdza prawdziwe bounds i niezmienione poligony ścieżek. Python **3/3 PASS**: [wynik](python-tests.txt), w tym ujemne X kotwicy i kolizje kapsuł.
- **Kontrole W1: 195 PASS / 0 FAIL** (193 z Unity i 2 kapsuły raportu); dane oryginalnego planu **175 PASS / 0 FAIL**: [JSON](after/renderchek.json). Liczba próbek renderu zależy od kadru; nie porównywać sumy z historycznymi 212 jak stałego zestawu.
- **RenderCheck #38: FAIL, 74 PASS / 123 FAIL**: [pełny JSON](after/RenderCheck/rendercheck.json). Cztery bramy poza kadrem startowym dają 4 ground, 16 safe-area i 4 shadow FAIL; dalsze wskazania to próbka cienia krzesła, 37 tras pełnego planu na częściowym/zasłoniętym kadrze oraz 61 komórek różniących się pikselowo od kolażu v3. Wyniku narzędzia nie zastąpiono wynikiem W1. Adapter używa zmierzonych kotwic rysunku, także G03.
- **ShadowContact #39: PASS na niezmienionych progach**: [JSON](after/ShadowContact/stragan.shadowcheck.json), [raport](after/ShadowContact/raport.md). Pivot oraz jawne punkty pod lewą beczką i prawą skrzynką/beczką przechodzą.
- **ZoomSheet #42: FAIL — 11 regionów PASS, 3 FAIL**: [JSON](after/ZoomSheet/w1-start-etykiety.zoomsheet.json), [raport](after/ZoomSheet/raport.md). Przy cropie iPhone SE A06 i LABEL_GH wpadają pod HUD; G03 przy 25% zachowuje **29,8659%** detalu, poniżej progu 30%. Kapsuła pary przechodzi wszystkie cztery profile. Na standard/notch, Pro Max i Dynamic Island wszystkie 14 regionów mieści się poza HUD; to nie znosi FAIL straganu przy 25%.
- **DepthRule #44: 0 nowych wpisów przez r2**: [delta](DepthRule-delta/raport.md). Pełny audyt nadal ma **7 wpisów poza oryginalnym baseline narzędzia**, tyle samo przed i po; **42 w kodzie i 319 YAML**: [raport po](after/DepthRule/raport.md). Baseline nie był odświeżany.

ShadowContact, ZoomSheet i DepthRule pobrano przez `git show` z ich gałęzi, bez merge i bez włączenia ich źródeł do tej gałęzi: [dokładne commity i hashe](tool-sources.json). Reprodukcja: [Tools/SceneLoop](../../../Tools/SceneLoop/README.md).

## Co pozostaje otwarte

1. **Ścieżki nadal są geometrią W1**, z szerokimi wstęgami i starą odnogą do logicznego miejsca straganu. Dane i poligony są identyczne; docelowa oprawa oraz integracja podejść pozostają do następnej karty.
2. Jawne FAIL ZoomSheet, ogólnego RenderCheck oraz siedem historycznych wpisów DepthRule. Kadr wymaga osobnego dostosowania UI/kamery dla SE. Nie stroiliśmy sceny następnymi próbami.
3. To podgląd W1. Scena produkcyjna, mapa v3, chronione oryginały i profil gry pozostały nietknięte; Apply=false. HUD/dok, dotyk, animacje, telefon i końcowy odbiór assetu straganu nie są tym wynikiem potwierdzone.

Unity 6000.6.5f1, batchmode/OpenGLCore, `DISPLAY=:3`, `HOME=/home/box`, jeden proces pod wspólnym flock; w kontroli startu 6 GB available. Jeden start otrzymał SIGKILL/137 przed renderem; ponowienie tej samej kompozycji zakończyło się rc=0. Raporty narzędzi uruchamiano osobno na zapisanych PNG, bez nowych kadrów sceny. Środowiskowe błędy audio/cache/licencjonowania i dodatkowej kopii XML do niezapisywalnego katalogu użytkownika są w logach; wskazany XML jest poprawny. Pełne logi i diagnostyka: `/workspace/koordynacja/review/w1-r2/`. Bez nowych pakietów, subagentów, merge i wydatków (0 kredytów).

Kod i pakiet dowodów: **`bb8c6d19a37e8593df9338f661f193019c6347bf`**, wypchnięte na `claude/w1-petla`, draft [PR #40](https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/40). Późniejszy commit dokumentacji zapisuje ten status, bez kolejnej zmiany sceny.
