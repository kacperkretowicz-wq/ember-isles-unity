# W1 — dowody podglądu ogrodu, 16.10.2026

**Narzędzia i automatyczna geometria: PASS. Odbiór wizualny: NIE.** Końcowy podgląd ma 175 PASS / 0 FAIL danych i 212 PASS / 0 FAIL renderu. To nie jest odbiór T52, całej warstwy W1 mapy ani zgoda na Apply. `apply_allowed` pozostaje `false`.

Claude Opus wykonał etapy 1–2 i początek etapu 3; session limit ok. 00:53 Europe/Warsaw. Codex zachował i dokończył dirty z `f6ca711`. Końcowy render źródeł `00ce7e4`: Unity 6000.6.5f1, batchmode, OpenGLCore/Mesa llvmpipe, 1080×2340, 01:09:39 Europe/Warsaw. Koszt: 0 kredytów, 0 nowych pakietów.

## Obrazy i wynik

- [Start — surowy Camera.Render](w1-start.png).
- [Cała działka](w1-calosc.png) — działka 20×20, nie cała mapa 48×136.
- [Gra po lewej / makieta v3 po prawej](compare-w1-v3.png). Podpis szklarni po lewej dodaje `raport.py` w Pillow; HUD/dok i działający interfejs nie są wdrożone.
- [Kontrole i pozycje pikseli](renderchek.json), [lista błędów](bledy.txt), [walidator planu](walidator.json), [hashe źródeł i artefaktów](manifest.json).
- [EditMode XML](editmode-codex.xml): **50/50 PASS**, zero skipped. [Raport Python](testy-raportu.txt): **2/2 PASS**. [Walidator bez Unity](testy-walidatora-codex.txt): **19/19 PASS**; te 19 przypadków jest także w 50 testach EditMode, nie sumować jako 69 niezależnych testów.

## Trzy obroty — bez czwartego

| Obrót | Dane | Render | Wniosek |
|---|---|---|---|
| 1, Claude | 0 FAIL | 88 PASS / 42 FAIL | Nieaktualne sortowanie Camera.Render, próbki trafiające w obiekty/końce dróg, trawa tuż nad progiem. |
| 2, Codex | 0 FAIL | 129 PASS / 13 FAIL | Sortowanie na obrazie poprawione; fałszywe wskazania L2 na przezroczystych krawędziach, Gate post i rasteryzacja. |
| 3, Codex | 175 PASS / 0 FAIL | 212 PASS / 0 FAIL | 211 kontroli Unity + 1 kontrola układu etykiety w raporcie. Inne próbkowanie niż w 1–2: liczb nie traktować jako tego samego stałego zestawu. |

Kontrola L2 porównuje ten sam pełny obraz z referencyjną kolejnością kotwic stóp. L4 bada grunt bez sprite'ów stojących, cieni, słupków (także Gate post) i belek. Nie pomija 3% końców jak niedokończona wersja Claude'a: próbuje całą długość co pół piksela. Walidator grafu niezależnie sprawdza końce i przecięcia. Testy celowych uszkodzeń potwierdzają wykrywanie złej kolejności i 8 px luki. Próg pustej trawy 45% i skali kadru 0,8 makiety są robocze; nie są akceptacją właściciela.

## Samoocena L1–L13

| Reguła | Wynik samooceny | Konkretny dowód / ograniczenie |
|---|---|---|
| L1 stopy na ziemi | PASS | Basia G07: kotwica (15,95; 9,55), poza podstawą mebli; spód sprite'a −0,012 u względem gruntu. |
| L2 kolejność | PASS | 12 kontroli pikseli; Basia przed ławką i stołem według stóp. Test celowo odwróconej kolejności daje FAIL, poprawny półprzezroczysty brzeg daje PASS. |
| L3 podparcie i cień | PASS w podglądzie | 12/12 sprite'ów: spadek jasności 12%, alfa 0,18, środkowe 70% podstawy pokryte; słupki/paliki mają cienie, obejrzane. Spód domu −0,106 u; to pomiar skrajnego piksela ganku, nie kalibracja finalnego fundamentu. |
| L4 drogi | PASS | Jeden graf do celów; 71 kontroli ciągłości w dwóch kadrach, próbkowanie co 0,5 px, tolerancja 1 px. Osobny test ośmiopikselowej przerwy daje FAIL; końce sprawdzane w danych. |
| L5 płot | PASS | Jeden obwód 20×20, 4 otwory bram, 912/912 próbek belek w oddaleniu. |
| L6 siatki | PASS | Sześć grządek 2×2: x=14/16, y=11/13/15; równa siatka, ciągłe przęsła. |
| L7 cel i źródło | PASS w zakresie podglądu | Lista obiektów poniżej; bez luźnej beczki, psa, awatara i buziek roślin. Beczki w G03 są częścią warunkowego sprite'a i nadal wymagają odbioru. |
| L8 dostępność i UI | NIEZWERYFIKOWANE w działającej grze | 53 kontrole danych dostępności PASS; 12 kluczowych sprite'ów w roboczym bezpiecznym pasie standardowego iPhone'a. HUD, dotyk i pan nie są wdrożone w tej scenie. LABEL_PAIR poza kadrem startu; podpis szklarni na compare dodany w Pillow. Nie zaliczam telefonu ani produkcyjnego UI. |
| L9 skala | PASS obiektów | Stragan/dom szerokość 0,41; Basia/dom wysokość 0,38; dom/grządka szerokość 2,2. Sam kadr ma osobny FAIL zgodności ze wzorcem (niżej). |
| L10 bez ikon | PASS | Dom i stragan to pełne sprite'y świata; obiekty z Inbox/Icons i UI są odrzucane. Warunkowy status straganu nie oznacza finalnego zatwierdzenia grafiki. |
| L11 podpory | PASS oględzin | Szyld jest integralny z konstrukcją straganu, towar na ladzie; bez wiszących doklejonych ikon. |
| L12 izometria | PASS oględzin | Oryginalne sprite'y świata, wspólna projekcja kafelka 1×0,65; brak frontalnej ikony w świecie. |
| L13 meble | PASS danych i oględzin | Krzesło z lewej strony i ławka za stołem, siedziska do blatu; Basia stoi obok, nie na meblu. Bez testu animacji siadania (poza zakresem). |

## Każdy obiekt ma cel

| Widoczny obiekt / grupa | Źródło miejsca i cel | Sens fizyczny |
|---|---|---|
| Trawa działki i otoczenia | G10, v3: 20×20; wolna przestrzeń rozbudowy | Płaska geometria gruntu, Built-in. |
| Dom G01 i ganek G02 | v3 i plan: podstawa (8,5), 4×4; rozwój domu/Kronika | Jeden pełny sprite, ganek częścią domu; wygląd L2, ekonomia niezmieniona L1. |
| Stragan G03 | Plan (6,11), przy domu; miejsce sprzedaży | Jeden `estate_stall.png`, skala 0,41 domu, cień systemowy; asset warunkowy. |
| Stół Basi G04 | Plan, prawa strona domu i nad grządkami; bukiety | Oryginał `table.png`, własna podstawa i cień. |
| Ławka G05 i krzesło G06 | Plan, funkcjonalnie przy stole | Siedziska do blatu, nogi na ziemi, cień. |
| Basia G07 | Jedyny NPC tego podglądu; stanowisko bukietów | Stopy na ziemi obok stołu, nie na blacie; brak animacji W5. |
| A01–A06 i ziemia | v3: sześć startowych rabat 2×2 w dwóch kolumnach i trzech rzędach | Oryginalne rama/ziemia, puste, styk w siatce; chronione kwiaty w produkcji nietknięte. |
| Fundament/obrys szklarni G08 | v3: rezerwa 4×4, poziom 5/420 | Znacznik gruntu i paliki, nie gotowy budynek. |
| Obrys pierwszej pary G09 | Plan rozbudowy, dwa pola za 40 | Widoczny w Całość; LABEL_PAIR wypada poza startem. |
| Drogi P i krótkie zatoki | Graf planu: dojścia do domu, szklarni, mebli, rabat i czterech bram | Wypełnione wstęgi ziemi z ciągłymi skrzyżowaniami; geometrię W1 trzeba jeszcze oprawić graficznie. |
| Płot G10, słupki i belki | Obwód v3, oddzielenie działki | Belki podparte słupkami; przerwy tylko przy bramach. |
| Bramy G11–G14 | Cztery kierunki mapy v3 | Otwarte przejścia na poziomie gruntu, słupki z cieniem; nie obiekty wiszące. |

## Otwarte i werdykt

1. **FAIL dopasowania kadru do makiety:** dom 643 px zamiast 778 px (0,827×), trawa 44.6% zamiast ok. 36–39%, oznaczenie pierwszej pary poza startem. Kadr dopasowuje wszystkie kluczowe sprite'y do bezpiecznego pasa; nie przenoszono v3, żeby sztucznie uzyskać większy dom.
2. **Asset straganu warunkowy:** finalny odbiór wyglądu, cienia przy beczkach i samych beczek w rysunku pozostaje otwarty. Rejestr w trybie Final odmówi tego assetu.
3. **L8 w grze, urządzenia i pełna mapa niezweryfikowane:** to niezapisany podgląd, bez produkcyjnego HUD, pan/tap, scenariuszy PlayMode, telefonów, lasu, wody i tras całego świata. Nie zastępuje T52/LayoutValidator na scenie produkcyjnej.
4. **Brak oceny Antigravity:** próba plan oraz techniczne ponowienie auto nie dały żadnej recenzji. Narzędzie bezobsługowe odmówiło `read_file`; tryb auto jest niedostępny na tym koncie. Nie wyłączano mechanizmu uprawnień, nie przyznaję punktów ani progu 8/10.

Werdykt Codexa: **TAK dla przetestowanych narzędzi i geometrii podglądu; NIE dla końcowego odbioru wizualnego.** L8 pozostaje niezweryfikowane; każdy wykryty FAIL L1–L13 w dalszym odbiorze oznacza NIE niezależnie od punktów. Kolejny krok: decyzja o kadrze i odbiór straganu, następnie osobne zlecenie integracji/UI i jedna rzeczywista recenzja. Nie wykonywać czwartej iteracji w tej pętli.

## Odtworzenie i ograniczenia środowiska

```bash
Tools/SceneLint/test.sh
python3 -m unittest discover -s Tools/SceneLoop -p 'test_*.py' -v
Tools/SceneLoop/unity-batch.sh /tmp/w1-editmode.log -runTests -testPlatform EditMode -assemblyNames Ember.SceneBuild.Tests -testResults /tmp/w1-editmode.xml
Tools/SceneLoop/petla.sh /tmp/w1-nowa-petla 3
# Wznowienie z zachowanymi obrotami 1–2 (osobna nowa pętla):
# Tools/SceneLoop/petla.sh <katalog> 3 3
```

Unity wyłącznie przez `flock /workspace/koordynacja/unity-batch.lock`, available >4G, DISPLAY=:3, -force-glcore. Jedna próba testów dostała SIGKILL/137 przed testami; retry przeszedł 50/50. Log testów ma środowiskowy błąd dodatkowej kopii wyników pakietu Performance Testing do niezapisywalnego `~/.config/unity3d/.../TestResults.xml`; właściwy XML wskazany przez CLI zapisano i odczytano. Były komunikaty ALSA/FMOD o braku karty dźwiękowej oraz ograniczenia zapisu konfiguracji edytora. Nie uznaję tego za test dźwięku ani za bezbłędny Console. Końcowy log renderu nie ma błędu kompilacji ani ostrzeżeń o zwalnianiu aktywnego RenderTexture.

Pełne logi i diagnostyczne PNG: `/workspace/koordynacja/noc/claude-w1/petla-1/obrot-3/`. Końcowy raport: `/workspace/koordynacja/review/CLAUDE_NOC.md`. Gałąź zawiera bazę W0 z otwartego PR #38; nie scalać ani przepisywać historii.

Metadane pierwotnego worktree są tylko do odczytu. Commit/push tej samej gałęzi obsługuje `/workspace/koordynacja/noc/claude-w1/git-writable` z `--work-tree=/workspace/wt-claude-w1`; pierwotny `.git` nadal wskazuje `f6ca711`, więc zwykły `git status` pokazuje różnicę także dla zmian już zacommitowanych w zapisywalnym Git. Nie robić hurtowego restore ani resetu. Źródła, mapa v3, importery i scena produkcyjna pozostają zachowane.

Publikacja: [draft PR #40](https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/40), gałąź `claude/w1-petla`, baza main. Kod renderu `00ce7e4`, pakiet dowodów `0a2d37d`; bez merge.
