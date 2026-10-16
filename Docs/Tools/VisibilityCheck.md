# VisibilityCheck — widoczność kluczowych obiektów

## Po co
W1-r5: dach domu zasłaniał markizę straganu. W1-r4: drzewo zasłaniało rabatę. W2: `obscuredPixels=189` na straganie. Do tej pory wykrywane na oko albo jednorazowym testem `W1StallVisibility` w #40. To narzędzie uogólnia pomiar: **ile % sylwetki kluczowego obiektu jest naprawdę widać na kadrze**.

## Jak działa
1. **Pełny vs izolowany** (zalecane, jak w W1): dwa render/PNG tej samej kamery — scena kompletna oraz scena z samym obiektem. Piksel rdzenia (alfa ≥ próg) jest zasłonięty, gdy kolor w pełnym kadrze różni się o więcej niż `colorDeltaThreshold` (domyślnie suma |ΔRGB| > 6).
2. **Maska + oczekiwany kolor**: gdy masz tylko maskę sylwetki i znasz kolor referencyjny.
3. **Symulacja głębi**: maski alfa + `sortingOrder` — wyższy order na wierzchu; bez kamery Unity (szybki test logiki zasłaniania).

Próg PASS: domyślnie ≥ 95% widocznego rdzenia i ≥ 100 px rdzenia. WARN: 95–98%.

## Katalog kluczowych obiektów (umowa)
Stragan, rabaty startowe, studnia, szklarnia, drzwi domu, tabliczki zablokowanych działek — każdy z własnym `minVisibleFraction` (stragan/rabaty zwykle 0,95–1,0).

## Uruchomienie
### Menu Unity
`Tools/Ember/Quality/Visibility Check/Porównaj dwa PNG (pełny vs izolowany)`.

### CLI batchmode
```bash
flock /workspace/koordynacja/unity-batch.lock \
  env HOME=/home/box \
  /home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -nographics \
  -projectPath /workspace/wt-tools-visibility \
  -executeMethod Ember.Quality.VisibilityCheck.VisibilityEditor.Run \
  -vcFull /sciezka/pelny.png \
  -vcIsolated /sciezka/izolowany.png \
  -vcOut /tmp/visibility-out \
  -vcId stragan \
  -quit
```
Kody: `0` PASS, `1` FAIL/WARN, `2` błąd wejścia.

### Python (bez Unity)
`Tools/VisibilityCheck/compare_png.py pelny.png izolowany.png [--min-visible 0.95] [--out katalog]`

### Testy EditMode
Filtr: `VisibilityAnalyzerTests` (10 testów, syntetyczne bufory — bez sceny produkcyjnej).

## Wynik
- `visibility.json` — liczby, werdykt, próbki (x,y)
- `raport.md` — po polsku: kto zasłania (próbki), ile pikseli, % widoczności

## Ograniczenia
- Nie zgaduje *kim* jest zasłaniający obiekt w trybie PNG (tylko piksele); do nazw potrzeba masek ID albo symulacji warstw.
- Antialiasing / półprzezroczyste krawędzie: używaj wysokiego `subjectAlphaThreshold` (domyślnie 250), jak w W1StallVisibility.
- Narzędzie Editor-only; nie zmienia produkcji, scen ani mapy v3.
- Integracja z pętlą W1/W2 (`review-batch.sh`) — po akceptacji Kacpra; dziś W1 ma własny `W1StallVisibility` w #40.
