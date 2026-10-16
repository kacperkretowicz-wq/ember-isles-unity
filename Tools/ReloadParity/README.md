# ReloadPixelParity / DeterministicRenderGate (narzędzie nr 13)

Bramka „to, co zbudowaliśmy, wygląda piksel w piksel tak samo po zapisie sceny, po reloadzie i po
instancji prefabu”. Generyczna — nie zależy od W1/W2.

## Problem (W2 r4–r5)

Pierwszy `Camera.Render` zaraz po zbudowaniu sceny różnił się od renderu po save/reload i po instancji
prefabu o ~112 tys. pikseli (Δ > 8/255). Trzy przyczyny:

1. `camera.transparencySortMode`, `transparencySortAxis` i ręczny `aspect` są ustawiane **tylko w instancji** —
   Unity nie zapisuje ich w pliku sceny/prefabu, po reloadzie wracają do `Default` / `(0,0,1)` / aspectu ekranu.
2. Natywna lista `SortingGroup` nie jest zsynchronizowana przed pierwszym renderem w tym samym ticku
   Editora — trzeba `SortingGroup.UpdateAllSortingGroups()`.
3. Nowa kamera / nowy RenderTexture potrzebuje rozgrzewki (r7: zimna para różniła się o 1 px Δ1).

Codex naprawił to ad hoc w `Assets/Editor/W2Farm/W2ReviewRunner.cs` (gałąź PR #54), W1 ma podobny kod
w `W1LoopRunner.cs`. To narzędzie robi to samo raz, wspólnie, i dodatkowo **nazywa przyczynę** rozjazdu.

## Co jest w środku

| Plik | Rola |
|---|---|
| `Assets/Editor/Quality/ReloadPixelParity/DeterministicRender.cs` | `CaptureCameraState` / `ApplyCameraState` / `CompareCameraStates`, `PrepareForRender` (grupy + sort/aspect + rozgrzewka), `RenderToTexture` / `RenderToPng` przez ustalony RT (domyślnie 1080×2340, 1 próbka, bez HDR, izolacja sceny maską culling) |
| `.../PixelParity.cs` | porównanie dwóch obrazów: `changed_pixels`, `max_channel_delta`, `bbox`, `within_tolerance`, mapa różnic PNG, opis po polsku |
| `.../ReloadPixelParityGate.cs` | bramka: build → zapis → reload → prefab, JSON + `raport.txt`, menu, `-executeMethod` |
| `Tools/ReloadParity/compare_png.py` | ta sama reguła porównania offline (Pillow); regiony z `Tools/EvidenceCompare/imaging.regions` |
| `Tools/ReloadParity/nunit_results.py` | werdykt z NUnit XML z **jawnym Skipped** (wspólny parser z `Tools/UnityBatch`) |
| `Assets/Tests/EditMode/ReloadPixelParity/` | testy EditMode (porównanie, stan kamery, diagnoza, bramka na scenie testowej) |

### Reguła porównania (C# i Python identycznie)

- piksel „różny”, gdy `max(|ΔR|,|ΔG|,|ΔB|,|ΔA|) > countThreshold` (domyślnie 0 — każda różnica),
- `max_channel_delta` = największe |Δ| na całym obrazie,
- `within_tolerance` = `changed_pixels ≤ maxChangedPixels` **i** `max_channel_delta ≤ maxChannelDelta`,
- domyślnie **0/0** (piksel w piksel). Udokumentowany margines antyaliasingu/rasteryzacji:
  `ParityTolerance.AntiAliasing` / `--aa` = **≤ 16 px i Δ ≤ 2** (W2 r10c: reload 1 px Δ1 przy identycznym stanie kamery),
- `bbox` = `[x0, y0, x1, y1)` w pikselach PNG (lewy górny róg, x1/y1 wyłączne) — jak `PIL.Image.getbbox()`.

## Przebieg bramki

Każdy moment renderowany jest **trzy razy**, żeby dało się nazwać przyczynę:

| render | co robi |
|---|---|
| `*-surowy.png` | ustalony RT, bez `UpdateAllSortingGroups`, bez rozgrzewki, stan kamery taki, jaki jest |
| `*-grupy.png` | `UpdateAllSortingGroups` + rozgrzewka (2 klatki do kosza), bez przywracania stanu kamery |
| `*.png` | pełne `PrepareForRender`: jak wyżej + przywrócony sort (mode/axis) i aspect z buildu |

1. **build** — stan kamery `build`, `build-surowy.png` i `build.png`; para `firstRender` pokazuje, czy goły
   pierwszy render różni się od przygotowanego (przyczyny 2/3).
2. **saved** — zapis sceny (domyślnie **kopia** w `Assets/__ReloadPixelParityTemp/…unity`, usuwana na końcu;
   `-rppSave inplace` zapisuje na miejscu — tylko dla generatorów, które są właścicielem swojej sceny).
3. **reload** — `OpenScene` (Single domyślnie, `-rppReload Additive` z izolacją sceny maską culling).
   Kamera szukana po tej samej ścieżce w hierarchii. `cameraChanges` = które właściwości kamery się zmieniły.
4. **prefab** (opcjonalnie) — `InstantiatePrefab` do przeładowanej sceny, pozostałe korzenie wyłączone na czas
   renderu. Kamera: `-rppPrefabCamera`, potem ta sama nazwa co w scenie, potem jedyna kamera w prefabie,
   a jeśli prefab nie ma kamery — tymczasowa kamera ze stanem z buildu.

Przyczyna (`cause` / `cause_pl`) dla każdej fazy:

| `cause` | znaczenie |
|---|---|
| `none` | brak rozjazdu także bez przygotowania |
| `sorting-groups-warmup` | rozjazd znika po `UpdateAllSortingGroups` + rozgrzewce |
| `camera-state` | rozjazd znika dopiero po przywróceniu stanu kamery — lista zmienionych właściwości, np. `transparencySortMode: CustomAxis → Default` |
| `content` | rozjazd zostaje — różni się treść (siatki/materiały/tekstury/sprite'y tylko w pamięci, niezapisane jako assety) |

`pass` = saved, reload i (jeśli podany) prefab w tolerancji **po** `PrepareForRender`. Utrata stanu kamery
po reloadzie trafia do `warnings` (w grze potrzebny komponent ustawiający sort w `Awake/OnEnable`, jak
`W2FarmRoot`); `-rppStrictCamera` robi z niej FAIL (aspect pomijany — render i tak ustala go z RT).

### Wyniki (`-rppOut`)

`reload-parity.json`, `raport.txt` (po polsku), PNG wszystkich renderów, `roznice-<para>.png` dla par nierównych.

```json
{"saved":  {"checked": true, "equal": true, "changed_pixels": 0, "max_channel_delta": 0, "within_tolerance": true, "bbox": [], "cause": "none", ...},
 "reload": {"equal": false, "changed_pixels": 1, "max_channel_delta": 1, "within_tolerance": true, "bbox": [538,1002,539,1003],
            "raw": {...}, "groupsOnly": {...}, "cameraChanges": [{"property": "transparencySortMode", "before": "CustomAxis", "after": "Default"}],
            "fixedByPrepareForRender": true, "cause": "camera-state", "cause_pl": "rozjazd znika dopiero po przywróceniu stanu kamery z buildu: ..."},
 "prefab": {...}, "firstRender": {...}, "cameraStates": {"build": {...}, "saved": {...}, "reload": {...}, "prefab": {...}},
 "warnings": ["reload: stan kamery nie wraca z pliku (...)"], "pass": true, "verdict": "PASS",
 "summary_pl": "PASS — saved: identyczne (0 pikseli różnych); reload: 1 piksel różny, Δ1, ... – w tolerancji (≤16 px, Δ≤2); prefab: ..."}
```

## Uruchamianie

### Menu

`Tools/Ember/Quality/Reload Pixel Parity` — aktywna (zapisana) scena; jeśli w Project zaznaczony jest prefab,
sprawdza też prefab. Wyniki w `Logs/ReloadPixelParity/<czas>/`. Układ scen jest przywracany po teście.

### Batchmode przez wspólny runner (tryb execute)

(Ścieżki W2 z gałęzi PR #54 — przykład; tryb `copy` nie modyfikuje sceny wejściowej.)

```bash
cd /workspace/<twój-worktree>
Tools/UnityBatch/run-unity.sh execute \
  --method Ember.Quality.ReloadPixelParity.ReloadPixelParityGate.RunCli --max-wait-min 60 -- \
  -rppScene Assets/Scenes/W2/W2Farma.unity -rppCamera "W2 Phone Camera" \
  -rppPrefab Assets/Scenes/W2/W2Farma.prefab \
  -rppOut /workspace/koordynacja/review/<runda>/reload-parity -rppMaxPixels 16 -rppMaxDelta 2
echo "kod=$?"   # 0 PASS, 10 = Unity zwrócił ≠0 (1 = FAIL bramki, 2 = błąd) — szczegóły w raport.txt / ERROR.txt
```

Scena budowana w pamięci przez generator (bez zapisanej sceny na wejściu):

```bash
Tools/UnityBatch/run-unity.sh execute --method Ember.Quality.ReloadPixelParity.ReloadPixelParityGate.RunCli -- \
  -rppBuild Ember.W2Farm.W2FarmGenerator.Build -rppCamera "W2 Phone Camera" -rppOut /tmp/rpp
```

`-rppBuild` wywołuje statyczną bezargumentową metodę; jeśli zwraca `Scene` albo `GameObject`, bramka bierze jej
scenę, inaczej aktywną. Zwrócony `IDisposable` jest zamykany po bramce.

Wszystkie argumenty: `-rppScene`, `-rppCamera` (nazwa albo ścieżka `Root/Kamera`; puste = `MainCamera`, potem
pierwsza kamera), `-rppPrefab`, `-rppPrefabCamera`, `-rppOut`, `-rppMaxPixels`, `-rppMaxDelta`,
`-rppCountThreshold`, `-rppWidth` (1080), `-rppHeight` (2340), `-rppMsaa` (1), `-rppWarmup` (2),
`-rppReload Single|Additive`, `-rppSave copy|inplace`, `-rppBuild`, `-rppStrictCamera`, `-rppKeepTemp`, `-rppNoImages`.

### Offline (bez Unity)

```bash
D=/workspace/koordynacja/review/w2-budowa/odbior-r10c-merge
python3 Tools/ReloadParity/compare_png.py --base $D/telefon.png \
  --pair saved=$D/telefon-saved.png --pair reload=$D/telefon-reload.png --pair prefab=$D/telefon-prefab.png \
  --aa --expect $D/reload-pixels.json --out-json wynik.json --diff-dir roznice/
# saved: identyczne (0 pikseli różnych)
# reload: 1 piksel różny, Δ1, obszar x 538–538, y 1002–1002 – w tolerancji (≤16 px, Δ≤2)
# prefab: identyczne (0 pikseli różnych)
# zgodne z reload-pixels.json
```

### Wyniki testów NUnit z jawnym Skipped

```bash
python3 Tools/ReloadParity/nunit_results.py Logs/UnityBatch/<run>/results.xml            # 143/0/2 → PASS
python3 Tools/ReloadParity/nunit_results.py results.xml --strict-skipped --json werdykt.json  # 143/0/2 → FAIL
```

Runner `Tools/UnityBatch` liczy tak samo: pominięte (Skipped/Ignored) to osobna liczba i **domyślnie nie FAIL**
(`--strict-skipped` przywraca blokowanie). Failed, Inconclusive i przypadki bez wyniku dalej są FAIL.

## Jak W1/W2 mogą zastąpić swój kod

W2 (`W2ReviewRunner`):

```csharp
using Ember.Quality.ReloadPixelParity;
// zamiast CameraState(camera):
var state = DeterministicRender.CaptureCameraState(camera);           // serializowalny, JsonUtility
// zamiast Render(camera,1080,2340) (grupy + 2 klatki rozgrzewki + RT 1 próbka + izolacja sceny):
var tex = DeterministicRender.RenderToPng(camera, 1080, 2340, Path.Combine(output, "telefon.png"),
    RenderOptions.Prepared(1080, 2340, state));
Object.DestroyImmediate(tex);
// zamiast ręcznej pary telefon/telefon-reload/telefon-prefab + osobnego compare:
var report = ReloadPixelParityGate.RunOnScene(built.Root.gameObject.scene, camera, new ReloadParityOptions {
    prefabPath = W2FarmGenerator.PrefabPath, outDir = Path.Combine(output, "reload-parity"),
    tolerance = ParityTolerance.AntiAliasing });
if (!report.pass) throw new InvalidOperationException(report.summary_pl);
```

W1 (`W1LoopRunner`): zamiast lokalnych `SortingGroup.UpdateAllSortingGroups(); cam.aspect = w/h; cam.Render()` —
`DeterministicRender.PrepareForRender(cam, state, w, h)` i `DeterministicRender.RenderToPng(cam, w, h, path, options)`
(MSAA jawnie przez `options.msaa`). Skrypty odbioru: `nunit_results.py` zamiast własnego liczenia PASS/FAIL.

Uwaga dla wariantu `RunOnScene` z zapisem `copy`: kopia sceny jest zapisywana w `Assets/__ReloadPixelParityTemp/`
(w `.gitignore`) i usuwana; w trybie `Single` po bramce zostaje otwarta pusta scena.

## Ograniczenia

- Render przez `Camera.Render` (Built-in, jak W1/W2). Bez GPU (`-nographics`) testy renderu są pomijane
  (`Assert.Ignore` → Skipped), testy logiki działają.
- Zapisywane są tylko właściwości kamery z `CameraState` (transform, projekcja, sort, aspect, czyszczenie, tło,
  maska, depth, rect, MSAA/HDR); stan post-processingu / URP nie jest porównywany.
- Faza prefab zakłada, że prefab odpowiada całej scenie (inne korzenie są wyłączane na czas renderu).
- `content` mówi „treść się różni”, ale nie wskazuje obiektu — do tego bbox + mapa różnic.

## Testy

```bash
python3 -m unittest discover -s Tools/ReloadParity/tests -v
python3 -m unittest discover -s Tools/UnityBatch/tests -v
Tools/UnityBatch/run-unity.sh editmode --assembly-names Ember.Quality.ReloadPixelParity.EditModeTests --max-wait-min 60
```
