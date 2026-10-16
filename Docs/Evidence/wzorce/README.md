# Wzorce kadrów (GoldenFrame)

Tu trafiają **zatwierdzone przez Kacpra** PNG wzorcowe.

1. Zrób zrzut z gry (ten sam kadr, np. 1080×2340).
2. `python3 -m Tools.GoldenFrame register ...`
3. `python3 -m Tools.GoldenFrame prompt ...` → Codex dorysowuje idealny PNG.
4. Po OK Kacpra: `approve` — plik `{id}.png` + wpis `zatwierdzony` w `rejestr.json`.
5. Kolejne rundy: `compare` albo Unity `GoldenFrameCli` / menu Quality.

Mapa v3 i scena produkcyjna są nietykalne — to tylko obrazy referencyjne.
