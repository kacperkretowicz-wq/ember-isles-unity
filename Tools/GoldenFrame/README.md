# GoldenFrame — wzorcowy kadr

Zrzut z gry → Codex dorysowuje wersję idealną → Kacper zatwierdza → PNG w `Docs/Evidence/wzorce/` → kolejne rundy porównujesz tym narzędziem (mapa różnic + raport po polsku).

Bez Unity (Python + Pillow). W Unity: menu `Tools/Ember/Quality/Golden Frame Compare` oraz batchmode `GoldenFrameCli.Run`.

## CLI

```bash
python3 -m Tools.GoldenFrame register --id w1-start \
  --zrodlo /ścieżka/w1-start.png --rejestr Docs/Evidence/wzorce/rejestr.json

python3 -m Tools.GoldenFrame prompt --id w1-start \
  --rejestr Docs/Evidence/wzorce/rejestr.json --out /tmp/prompt-golden.md

# po akceptacji Kacpra:
python3 -m Tools.GoldenFrame approve --id w1-start \
  --idealny /ścieżka/idealny.png --katalog Docs/Evidence/wzorce \
  --rejestr Docs/Evidence/wzorce/rejestr.json

python3 -m Tools.GoldenFrame compare --id w1-start \
  --kandydat /ścieżka/nowy-zrzut.png --out /tmp/gf-out \
  --rejestr Docs/Evidence/wzorce/rejestr.json
```

Kod wyjścia: 0 = PASS, 1 = FAIL, 2 = złe wejście.

## Testy

```bash
python3 -m unittest discover -s Tools/GoldenFrame/tests -v
```

EditMode (Unity, flock, available >4G): assembly `Ember.Quality.GoldenFrame.EditModeTests`.
