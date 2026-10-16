# TintCoverage — kontrola pokrycia przebarwieniem

`TintCoverage` wykrywa kryjące piksele sprite'a, których maska tintu nie pokrywa albo których ekstremalny tint prawie nie zmienia. Narzędzie nie zmienia sprite'ów, masek, importerów ani sceny.

Analiza używa istniejącego `TintBlend.ApplyTintMask(...)`. Domyślnie ustawia interesujące kanały na magentę `#FF00FF`, bez `woodRamp`, i porównuje wynik z oryginałem oraz oczekiwanym pełnym tintem.

## Uruchomienie

Testy EditMode wolno uruchamiać tylko przez przygotowany skrypt:

```bash
/workspace/koordynacja/asystent-narzedzi/tint-coverage/unity-run.sh tests
```

Jedna para:

```bash
/workspace/koordynacja/asystent-narzedzi/tint-coverage/unity-run.sh exec \
  -executeMethod Ember.Quality.TintCoverage.TintCoverageCli.Run \
  -tcSprite /ścieżka/dom.png \
  -tcMask /ścieżka/dom_mask.png \
  -tcOut /ścieżka/wynik \
  -tcTint '#FF00FF' \
  -tcLayer walls
```

Cały katalog, także podkatalogi:

```bash
/workspace/koordynacja/asystent-narzedzi/tint-coverage/unity-run.sh exec \
  -executeMethod Ember.Quality.TintCoverage.TintCoverageCli.Run \
  -tcDir /ścieżka/do/par \
  -tcOut /ścieżka/wynik
```

Skrypt czeka na ponad 4 GB dostępnego RAM, brak innego Unity batchmode i wspólną blokadę `flock`. Nie uruchamiaj Unity inną drogą.

Kod procesu:

- `0`: żadna para nie ma `FAIL`; `WARN` nie zmienia kodu na 1;
- `1`: co najmniej jedna para ma `FAIL` albo wystąpił błąd wejścia;
- `3`: skrypt przerwał oczekiwanie na RAM lub wolne Unity.

W Editorze zaznacz folder, sprite albo maskę i wybierz `Tools/Ember/Quality/Tint Coverage Check`.

## Konwencje par

Skan katalogu rozpoznaje:

- `<id>.png` + `<id>_mask.png`;
- `<id>.png` + `<id>_tint.png`, `<id>.tint.png` lub `<id>-tint.png`;
- `<id>@2x.png` + `<id>_tint@2x.png` albo `<id>.tint@2x.png`.

Maska musi leżeć obok sprite'a. Oba PNG muszą być RGBA8, 8 bitów na kanał, bez przeplotu. Sprite jest sRGB. Bajty maski są wagami liniowymi i nie przechodzą gradingu sRGB.

Skan jest rekurencyjny. Folder `Assets/ImportedEmber/Inbox/Masks` można podać przez `-tcDir`, jeśli zawiera pary zgodne z powyższą konwencją.

## Wyniki

Katalog `-tcOut` zawiera:

- `<id>.tintcoverage.json` — wynik jednej pary;
- `<id>.tintcoverage.png` — ekstremalny tint, czerwone dziury i magentowe ramki skupisk;
- `wyniki.tintcoverage.json` — zbiorczy JSON;
- `raport.md` — lista od najgorszych wyników, opisy po polsku i bbox skupisk.

Współrzędne bbox są liczone od lewego górnego rogu. Oś Y biegnie w dół.

## Domyślne progi

| Parametr | Wartość | Znaczenie |
|---|---:|---|
| `minSpriteAlpha` | 16/255 | Piksel należy do kryjącego obszaru |
| `minMaskWeight` | 0,05 | Niższa suma interesujących kanałów oznacza brak wagi |
| `maxUnchangedDelta` | 12/255 | Maksymalne `max(abs(ΔR), abs(ΔG), abs(ΔB))`, przy którym tint nadal jest bliski oryginałowi |
| `minExpectedTintDelta` | 24/255 | Pomija piksele, których pełny tint nie mógłby widocznie zmienić |
| `WARN` | >0,5% | Udział dziur w kryjących pikselach |
| `FAIL` | >2% | Udział dziur w kryjących pikselach |
| Margines bbox | 0 px | Wewnętrzny margines kryjącego obszaru sprite'a |

Opcje CLI:

- `-tcLayer all|walls|trim|roof|door|shutters|porch`;
- `-tcTint '#RRGGBB'`;
- `-tcMinSpriteAlpha 16`;
- `-tcMinMaskWeight 0.05`;
- `-tcUnchangedDelta 12`;
- `-tcExpectedDelta 24`;
- `-tcWarnPercent 0.5`;
- `-tcFailPercent 2`;
- `-tcMargin 1`.

Tryb `all` sumuje R, G, B i A. Nazwana warstwa izoluje kanał zgodnie z `TintBlend.WeightChannel`. Przezroczyste piksele sprite'a są pomijane.

Obszarem oczekiwanej maski jest bbox kryjących pikseli sprite'a, opcjonalnie pomniejszony przez `-tcMargin`. Dlatego sprite z celowo nietintowanym konturem może wymagać marginesu, osobnego cropu albo analizy konkretnej warstwy. Narzędzie nie zna semantyki grafiki.

## Związek z PR #10

PR #10 dostarcza importer Editor i maski, ale `TintCoverage` go nie scala ani nie wymaga. Narzędzie czyta zwykłe pary PNG z dowolnej ścieżki, także spoza `Assets`, przez `File.ReadAllBytes` i `TintPng`.

Wynik `PASS` potwierdza tylko pokrycie według podanych progów. Nie potwierdza poprawności artystycznej, mapowania kanałów, licencji ani gotowości PR #10 do scalenia.
