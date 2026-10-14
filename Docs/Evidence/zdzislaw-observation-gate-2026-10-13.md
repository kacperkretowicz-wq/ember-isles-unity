# Próba obserwacji motyla przez Zdzisława — 13.10.2026

`GardenZdzislawObservationEvidence` jest narzędziem tylko Edytora, objętym
`#if UNITY_EDITOR`. Nie trafia do buildu gracza. Wymaga osobnego profilu
`MojOgrodek.ValidationSavePath`, zgodnego z profilem rzeczywiście uruchomionego
`NativeGarden`. Nie pisze do zwykłego profilu AppData ani jego `.bak` / `.tmp`.

Próba używa zainstalowanego Animatora i rzeczywistego `GardenButterfly`.
Przygotowuje dwa miejsca odpoczynku motyla, ale pierwszy i powtórny start
obserwacji wynikają z normalnego `Update` i rzeczywistego 36-sekundowego cooldownu.
Sprawdza koniec w Idle, przerwanie przez Greet w środku, znak ButterflySide
zgodny z rzeczywistym położeniem, blokowanie startu po schowaniu rendererów oraz
rzeczywiste schronienie motyla wywołane flagą deszczu. Root i obie nogi są
porównywane w każdej klatce. Pełny JSON gry oraz bajty/istnienie obu rodzin
profilu są porównywane przed i po etapach. `NativeGarden.Update` pozostaje
zamrożony przez czas próby; QA nie dodaje nagród ani opieki.

Narzędzie zachowuje i przywraca oryginalne pola observera/motyla, ich stan
włączenia, lokalne pozy riggu, stan i parametr Animatora, flagę oraz cząstki
deszczu i stan włączenia ogrodu. Trzy oddzielne kadry 900×900 z natywnego Animatora
są zapisywane przy znormalizowanych momentach 0,15 / 0,50 / 0,82.

Wynik zapisuje `zdzislaw-observation.json` i udostępnia `Finished`, `Passed`,
`Failure`. Root wykonał rzeczywisty Play Mode: **49/49 PASS**, bez błędów,
2790 próbkowanych klatek. Pierwszy naturalny start nastąpił po 1,1408 s;
od wejścia w obserwację do ukończenia zmierzono 4,4998 s. Maksymalny dryf rootu
i obu nóg wyniósł dokładnie 0. Pełny JSON gry oraz bajty i istnienie zwykłego
profilu i odizolowanego profilu wraz z `.bak` / `.tmp` pozostały niezmienione.
Sanitized wynik zapisano w
[`zdzislaw-observation-2026-10-13.json`](zdzislaw-observation-2026-10-13.json).
Zawiera tylko metryki i asercje, bez zawartości save i ścieżek osobistych.

Przegląd trzech rzeczywistych kadrów `Zdzislaw_15.png`, `Zdzislaw_50.png`,
`Zdzislaw_82.png` nie pokazał dziur przy głowie/szyi ani dłoni. Nogi pozostają
naturalnie podparte. Styk prawej dłoni z rękawem jest kanciasty i root przygotowuje
końcową poprawkę. Motyl dominuje w tym zbliżeniu, a zmiana głowy/gestu między
kadrami jest subtelna. Prawidłowy znak `ButterflySide` jest sprawdzony mechanicznie;
same kadry nie są dowodem wyraźnego śledzenia wzrokiem. Wynik dotyczy wersji
przed końcową podmianą dłoni; root powtórzy gate mieszkańców po jej zastosowaniu.
