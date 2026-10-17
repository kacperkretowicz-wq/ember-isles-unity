# W0 — narzędzia planu

`ogrod.plan.json` to dokładny blok JSON z sekcji 17 ARCHITEKTURA_GRY.md
(koordynacja, 15.10.2026). Zachowuje `apply_allowed: false`: przykład projektu,
nie zatwierdzenie rozmieszczenia ani skalibrowany transform Unity.

Menu `Tools/Ember/Plan Scene/Preview` parsuje przykład i raportuje graf.
`Build` wymaga wybranego assetu `PlanGridSettings` (Create → Ember → Plan Scene → Grid),
kalibracji i zatwierdzonego planu. API `Build(plan, settings)` obsługuje inne plany.
Jednostki: world X=(x-y)*width/2, world Y=-(x+y)*height/2.
Obiekty mają korzeń w stopach, sprite/prefab kompensuje własny pivot bez zmiany importu.
Cienie są oddzielnymi rodzeństwami: order -3990, ścieżki -4000, obiekty przez
istniejący CozyWorldDepth. Built-in, bez pakietów. Proceduralne drogi/płot są
geometrią kontrolną W1, nie zaakceptowaną grafiką finalną. Brak assetu = magenta i błąd.
Build zastępuje tylko oznaczone korzenie w aktywnej scenie; Undo zachowuje poprzedni
wynik. Nie dotyka istniejących rabat, kwiatów, stołu ani assetów źródłowych.

Rdzeń `PlanCore.cs` to C# bez Unity: parser schema 2, obiekty startu, zakupione sloty,
przecięcia/T grafu, ślepe końce i obwód z otworami bram. Nie interpretuje dalszych
lokacji, wody ani nasadzeń — ten builder dotyczy `layout_ogrodu`.

`RenderCheck.Write(shot, plan, mapping, options, mockup, outputStem)` zapisuje JSON
oraz PNG różnic poza repo (zalecane `/tmp`). Tekstury muszą być czytelne, o tych samych
wymiarach. Mapowanie ma początek w lewym dolnym rogu i dwa wektory kratka→piksel.
Raport: podparcie, mediana liniowego spadku luminancji cienia, każda próbka ścieżki,
safe area i średnia bezwzględna różnica RGB w każdej komórce. Brak makiety = FAIL.

Profile SE/standard/Pro Max/Dynamic Island to jawne przybliżenia testowe, nie pomiar
fizycznych urządzeń. Zastąp `hud`, `cutouts`, `safeArea` rzeczywistymi prostokątami
znormalizowanymi. Uruchom osobno dla kadru każdego urządzenia i jego mapowania.
Przekaż zmierzone obwiednie ważnych obiektów w `options.bounds`; fallback obejmuje
jedynie podstawę. Cień z jednego PNG jest heurystyką i może mylić ciemny detal z cieniem:
do odbioru użyj diagnostycznego kadru bez Visuals i skalibruj progi na podłożach.
To narzędzie nie zastępuje kontroli artystycznej ani renderu produkcyjnego W4.

## W1 — rejestr assetów (`assety.json`, 16.10)

Jedyne źródło skali, kotwicy stóp (pivot), cienia kontaktowego i warstwy. `w,h` planu
to rezerwacja gruntu, nie skala sprite'a. Skala jest względem domu (`szerokosc` albo
`wysokosc`; stragan 0,41 szerokości, Basia 0,38 wysokości domu, grządka 2×2 = 2,0
kafelka = dom/2,2). Siatka H/T=0,65 zmierzona na ramie grządki. `PlanSceneBuilder.Build`
najpierw rozwiązuje wszystkie obiekty przez `AssetRegistry.Resolve`: brak wpisu,
ikona/UI (`wzorce_ikon`, L10), status `odrzucony` albo typ niezgodny z planem =
budowa odmówiona bez zmian w scenie. `warunkowy` przechodzi tylko z
`AssetGate.GeometryW1` (odbiór geometrii W1/W2) i trafia do ostrzeżeń.

`Tools/SceneLint/build.sh` kompiluje ten sam kod C# Mono z instalacji Unity i działa
bez Unity (sekundy).

## W1 — walidator logiki planu (`PlanLogicValidator`, bez Unity)

`Tools/SceneLint/build.sh [plan] [rejestr] [--wszystko] [--json=plik]` — raport po polsku
w ~1 s, kod wyjścia 1 przy FAIL. Sprawdza stan startu i stan po wszystkich zakupach:
L4 jeden graf, końce przy celach (≤0,18 u), przerwy, ścieżka pod obiektem; L8 dojście do
każdej grządki/budynku/bramy (≤0,30 u od brzegu drogi); L1 stopy na ziemi, Basia przy
blacie (0,1–0,6 kratki); L2 stopy w pasie głębokości mebla; L3 nachodzące podstawy;
L5 obwód płotu i bramy na linii; L6 równa siatka grządek; L10 asset z rejestru, bez ikon;
L12 skrzydło bramy wzdłuż płotu; L13 siedzisko do blatu (kierunek z rejestru) i odstęp;
stragan przy domu (≤3 kratki, klient przed ladą na ścieżce, przy drodze głównej);
trasy NPC tylko po istniejących ścieżkach; L9 proporcje rejestru (0,41 / 0,38 / 2,2).
Geometria: narysowana podstawa z rejestru wokół kotwicy, 1 u = szerokość kafelka.
`Tools/SceneLint/test.sh` uruchamia testy uszkodzonych planów bez Unity.
Poprawki planu z 16.10 są opisane w `zmiany_W1` w `ogrod.plan.json`.
