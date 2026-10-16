# AutoFixLoop

Orkiestracja projektu [`AUTOFIXLOOP_PROJEKT.md`](../../Docs/Plan/PlanSceny/AUTOFIXLOOP_PROJEKT.md).
Python 3.10+ i standardowa biblioteka. Linux: `flock`, `free`, Unity z działającą grafiką
i zalogowany Codex CLI. Bez nowych pakietów i bez sterowania otwartym Editorem.

```bash
python3 -m unittest discover -s Tools/AutoFixLoop/tests -v
python3 -m Tools.AutoFixLoop --help
python3 -m Tools.AutoFixLoop \
  --repo /workspace/wt-autofix \
  --plan Docs/Plan/PlanSceny/ogrod.plan.json \
  --rejestr Docs/Plan/PlanSceny/assety.json \
  --unity /home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity \
  --batch-config /tmp/autofix-settings.json
```

`settings.example.json` jest niekalibrowanym szablonem. Przygotuj osobną kopię:
ustaw siatkę, dwa kadry `start` i `overview`, kamery oraz wzorce PNG o dokładnie tych
samych wymiarach co odpowiedni render. Dopiero po kalibracji ustaw `calibrated`
w obu miejscach i `testBuildApproved=true`. To zgoda na niezapisywaną scenę testową;
nie zatwierdza sceny produkcyjnej ani nie zmienia `apply_allowed` w pliku planu.
Przykładowe wymiary i kamery nie są wynikiem kalibracji.

Potrzebne zależności w **osobnym worktree**:

- #38: `PlanSceneBuilder`, `RenderCheck` — obecne w bazie #45;
- #39: `Assets/Editor/Quality/ShadowContact/`;
- #44: `Assets/Editor/Quality/DepthRule/`, łącznie z zatwierdzonym baseline;
- #42: `Assets/Editor/Quality/ZoomSheet/`;
- aktualny plan i rejestr JSON (rejestr nie jest częścią bazy #45).

Ten PR nie scala zależności. Ich brak przerywa przebieg i nigdy nie daje PASS.
Adapter C# odwołuje się do publicznych API przez refleksję, więc kompiluje się
również przed dołączeniem tych trzech narzędzi. Obsługuje API buildera z #38;
nie podmienia go na późniejszy builder W1 ani nie migruje planu/rejestru.
Rejestr uczestniczy w SceneLogicLint; budowa wykorzystuje assety i importery przez API #38.

Każda runda najpierw sprawdza wszystkie etapy zakupów przez SceneLogicLint.
FAIL danych trafia od razu do Codexa, bez Unity. Przy braku FAIL danych następuje
budowa pustej sceny przez `PlanSceneBuilder`, render `Camera.Render` obu kadrów,
RenderCheck, eksport osobno obiektów i ich rzeczywistych cieni dla ShadowContact,
audyt nowych wpisów DepthRule oraz ZoomSheet z regionami obwiedni obiektów.
Scena testowa nie jest zapisywana. Żadna scena/prefab/importer nie jest poprawiany przez pętlę.

Python uruchamia `flock /workspace/koordynacja/unity-batch.lock`, który czeka na
Codexa-1. Dopiero pod blokadą `launch.py` sprawdza `free -g` (`available > 4 GiB`,
włącznie z odzyskiwalnym cache) oraz brak innego Unity. Gdy warunek nie zachodzi,
zwraca kod 75 bez uruchamiania silnika. `HOME=/home/box`, domyślny `DISPLAY=:3`
(zmiana przez `DISPLAY_UNITY`), `-batchmode -force-glcore`. Nie zabija cudzych procesów.
Blokada pozostaje w procesie nadrzędnym do końca Unity; pomocnicze procesy silnika
jej nie dziedziczą. Żywy `/workspace/ember-unity` jest odrzucany.

Poprawki wykonuje wyłącznie `codex exec -s workspace-write` na kopiach maksymalnie
dwóch jawnie dozwolonych JSON. Model otrzymuje pełne błędy i kopie obrazów.
Nie dostaje checkoutu ani `.git`; nie ładuje konfiguracji użytkownika; sandbox nie
dodaje całego `/tmp` do zapisywalnych katalogów. Adapter odrzuca zmiany innych
plików, dowiązania, nieprawidłowy JSON, zmiany zatwierdzenia i rozpoznane sekrety.
Weryfikuje też, czy oryginalne JSON nie zmieniły się równolegle. Importuje wyłącznie
zweryfikowane bajty i zapisuje diff oraz kopie. Workspace modelu pozostaje w `/tmp`
do inspekcji; jego ścieżka jest w dowodach. Wyjście procesu modelu i surowe logi
Unity są odrzucane. Brak jakiejkolwiek regułowej autokorekty sceny.

Maksimum to **3 oceny, najwyżej 2 poprawki**. Ostatnia ocena nie uruchamia kolejnej
nieprzetestowanej poprawki. Wzrost liczby FAIL cofa ostatni diff i kończy przebieg
raportem „utknęło”. Błąd narzędzia cofa oczekującą na weryfikację poprawkę i daje
„przerwano”. Hash v3 (cały katalog referencji, scena produkcyjna i obecne skrypty
`T52V3*.cs`) jest kontrolowany przed/po każdej rundzie i każdym etapie. Zmiana v3
natychmiast przerywa przebieg; strażnik nie nadpisuje mapy w celu jej przywrócenia.
Osobna blokada zapobiega dwóm pętlom w tym samym worktree.

Dowody: domyślnie `Docs/Evidence/AutoFix/<data-czas-UTC>/`, opcja `--output`.
Istniejący katalog nie jest nadpisywany. Zawiera `wynik.json/md`, hashe oraz rundy
`rN/`: pełne `bledy.json`, `raport.md`, surowy lint, kadry, raporty kontroli,
diff i kopie przed poprawką / odrzucone po regresji. Raport PL ma maks. 15 pozycji;
pełna lista pozostaje w JSON. Kafelki są współrzędnymi planu, piksele liczymy od
lewego górnego rogu. Gdy znamy tylko kotwicę/środek regionu, opis mówi to jawnie;
lint przed renderem i audyt kodu mają `piksel=null`, bez wymyślonych współrzędnych.
`--review` domyślnie wskazuje `/workspace/koordynacja/review/autofix`: bieżący
`STATUS.md` jest uzupełniany, a `rN.md` ma kopię poprzedniej wersji w dowodach.

Kody CLI: **0** = komplet kontroli z 0 FAIL, **1** = „utknęło”/„przerwano”,
**2** = błędne wejście lub niemożność rozpoczęcia przebiegu. Wynik 0 FAIL nadal
wymaga oceny artystycznej recenzentów i właściciela; nie jest odbiorem produkcji.
Kontrole #38/#39 są heurystykami obrazu; ZoomSheet ocenia wskazane regiony,
a DepthRule skanuje źródła względem baseline. Nie zastępują końcowego review obrazu.

Weryfikacja implementacji: zobacz
[`weryfikacja.md`](../../Docs/Evidence/AutoFix/2026-10-16-implementacja/weryfikacja.md).
