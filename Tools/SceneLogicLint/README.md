# SceneLogicLint

Walidator logiki sceny na samych danych (plan JSON + rejestr assetów). Bez Unity, czysty Python 3, < 0,1 s.

```
python3 Tools/SceneLogicLint/scene_logic_lint.py                 # domyślnie Docs/Plan/PlanSceny/ogrod.plan.json + assety.json, wszystkie etapy zakupów
python3 Tools/SceneLogicLint/scene_logic_lint.py --etap 0 --json wynik.json
python3 -m unittest discover -s Tools/SceneLogicLint/tests
```
Kod wyjścia: 0 = OK, 1 = są BŁĘDY (scena na NIE), 2 = złe wejście.

Reguły (każda z współrzędnymi w kafelkach):
- `slepy_koniec` – koniec ścieżki bez wejścia/podejścia/bramy/zatoki,
- `wyspa_sciezek`, `brama_bez_sciezki` – sieć ścieżek spójna i podpięta do bram,
- `nieosiagalne`, `brak_podejscia` – każda grządka/stacja/mebel/budynek ma dojście z bramy,
- `stopy` – stopy postaci nie na obiekcie, na działce, przy podłożu chodnym,
- `kolizja`, `sciezka_przez_obiekt`, `poza_dzialka`,
- `plot` – płot zamknięty, bramy na linii płotu i wpisane jako przerwy,
- `stragan` – przy domu (≤ 3 kafelki), skala 0,41 szerokości domu, obrys w planie = podstawa z rejestru,
- `stragan_beczki` – stragan BEZ beczek (decyzja Kacpra 16.10).

Sprawdza osobno każdy etap zakupów (`zakup` / `od_zakupu`). Mapy v3 nie zmienia — tylko czyta.
