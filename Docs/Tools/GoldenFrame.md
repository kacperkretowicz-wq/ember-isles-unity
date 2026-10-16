# GoldenFrame — wzorcowy kadr

**Problem:** oceny „na oko”, bez celu do porównania.

**Rozwiązanie:** zatwierdzony PNG wzorca + automatyczne porównanie (średnia Δ, siatka komórek, mapa różnic, raport po polsku).

## Przepływ (decyzja Kacpra 16.10 09:01)

1. Screen z gry.
2. Codex/model obrazowy dorysowuje wersję idealną (te same obiekty).
3. Kacper zatwierdza.
4. Plik w `Docs/Evidence/wzorce/{id}.png`, status `zatwierdzony` w `rejestr.json`.
5. RenderCheck / kolejne rundy porównują z tym wzorcem przez `GoldenFrame`.

## Python (bez Unity)

Zobacz `Tools/GoldenFrame/README.md`.

## Unity

- Menu: `Tools/Ember/Quality/Golden Frame Compare`
- Batchmode: `-executeMethod Ember.Quality.GoldenFrame.GoldenFrameCli.Run -gfCandidate … -gfGolden … -gfOut … -gfId …`

## Testy

- Python: `python3 -m unittest discover -s Tools/GoldenFrame/tests -v`
- EditMode: `Ember.Quality.GoldenFrame.EditModeTests` (10 testów)
