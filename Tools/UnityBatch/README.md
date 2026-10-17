# UnityBatchRunner (narzędzie nr 11)

Jeden wspólny sposób uruchamiania Unity w batchmode dla wszystkich modeli (Grok, Codex, Claude, Cursor)
zamiast osobnych `run-*.sh`. Tylko Python 3 (stdlib) + cienka nakładka bash.

```
Tools/UnityBatch/run-unity.sh  <editmode|playmode|execute> [opcje] [-- argumenty Unity]
# to samo: python3 Tools/UnityBatch/unity_batch.py ...
```

## Co rozwiązuje

| Problem z review/ | Co robi runner |
|---|---|
| W1-r4: 9 prób renderu (compile-retry, memory-retry, waited, final-retry) | jedna procedura: czekanie z limitem, **jedno** ponowienie tylko po 137, diagnoza błędów kompilacji zamiast ślepego ponawiania |
| W4 start odmówiony przy available=3G i czeka bez terminu | `--max-wait-min` (domyślnie 90), log co `--log-every-s`, osobny kod wyjścia **4** |
| SIGKILL 137 przy pierwszym renderze | jedno ponowienie po ponownym odczekaniu na RAM; drugi 137 → kod **8** |
| QA przerwane przez brak `reference-1080x2340.png` | `--require PATH` sprawdzane **zanim** runner zajmie kolejkę → kod **3** |
| kod 1 w sandboksie Codexa (licencja / brak X) | wykrycie zmiennych `CODEX_SANDBOX*`, braku zapisu, linii licencji/X w logu → kod **7** z opisem po polsku |

## Kolejność działania

1. Sprawdza `--require` (wszystkie naraz) i czy `--project` to projekt Unity. Przy `--dry-run` wypisuje dokładną komendę i kończy.
2. Sprawdza binarium Unity (`UNITY_BIN` albo `/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity`),
   prawo zapisu do katalogu wyników, `Library/`, `Temp/`; ostrzega przy zmiennych sandboksa Codexa i braku gniazda `/tmp/.X11-unix/X<n>`.
3. W pętli (co `--poll-s`, domyślnie 20 s, maks. `--max-wait-min`): bierze **wspólny flock**
   `/workspace/koordynacja/unity-batch.lock` (ten sam plik co `flock` w starych skryptach), sprawdza
   `MemAvailable > --min-ram-gb` (domyślnie 4 GB, to kolumna `available` z `free`) i brak procesu o nazwie `Unity`.
   Jeśli warunek nie jest spełniony — zwalnia blokadę, loguje powód i czeka.
4. Trzyma blokadę przez cały bieg Unity. Środowisko: `HOME=/home/box`, `DISPLAY=:3` (`--display`),
   `UNITY_BATCH_RUNNER=1`, `UNITY_BATCH_RUNNER_OUT=<katalog wyników>`; flagi `-batchmode -force-glcore -projectPath -logFile`.
5. Kod 137 (albo sygnał SIGKILL) → zwalnia blokadę, czeka ponownie na RAM i ponawia **dokładnie raz** (`--no-retry` wyłącza).
6. Analizuje log (licencja, X/OpenGL, tylko-odczyt, projekt otwarty przez inny Unity, błędy CS, brak metody, OOM)
   i XML NUnit. Wypisuje streszczenie po polsku, zapisuje `summary.json`.

Wyniki domyślnie w `<projekt>/Logs/UnityBatch/<data-czas>-<tryb>/` (katalog `Logs/` jest w .gitignore):
`unity.log`, `unity-stdout.log`, `results.xml` (testy), `summary.json`. Zmiana: `--out-dir`.

## Kody wyjścia

| Kod | Znaczenie |
|---|---|
| 0 | OK — wszystkie testy PASS (i jest ich > 0) albo `-executeMethod` zwrócił 0 |
| 2 | zły argument wywołania (np. `execute` bez `--method`, katalog nie jest projektem Unity) |
| 3 | brak pliku z `--require` — kolejka nie była zajęta |
| 4 | przekroczony `--max-wait-min` (blokada zajęta / RAM ≤ próg / działa inny Unity) — Unity nie wystartował |
| 5 | testy: co najmniej jeden FAIL (albo pominięte/niejednoznaczne) |
| 6 | testy: brak lub nieczytelny XML wyników, albo 0 testów (zły filtr) |
| 7 | środowisko: licencja, sandboks Codexa, brak X/OpenGL, system plików tylko do odczytu |
| 8 | 137 (SIGKILL/OOM) także po jednym ponowieniu |
| 9 | brak binarium Unity |
| 10 | inny błąd Unity (np. błędy kompilacji, brak metody, przekroczony `--run-timeout-min`) |
| 11 | blokadę kolejki trzyma **przodek** tego procesu (runner pod zewnętrznym `flock`) — zakleszczenie, Unity nie startuje |
| 130 | przerwane (Ctrl+C / SIGTERM — runner zatrzymuje też Unity) |

## Najważniejsze opcje

| Opcja | Domyślnie | Opis |
|---|---|---|
| `--project DIR` | korzeń repo ze skryptem | projekt Unity (worktree) |
| `--require PATH` | — | plik/katalog wymagany przed startem, wielokrotnie |
| `--test-filter X` | — | `-testFilter` (nazwy/regex, rozdzielone `;`) |
| `--assembly-names X` | — | `-assemblyNames` (asemblery testów, `;`) |
| `--test-category X` | — | `-testCategory` |
| `--method K.M` | — | tryb `execute`: `-executeMethod`, dodaje `-quit` (`--no-quit` wyłącza) |
| `--min-ram-gb N` | 4 | start, gdy available > N GB (ostra nierówność) |
| `--max-wait-min N` | 90 | limit czekania na kolejkę/RAM |
| `--poll-s N` / `--log-every-s N` | 20 / 240 | co ile sprawdzać / co ile logować czekanie |
| `--run-timeout-min N` | brak | limit samego biegu Unity (SIGTERM, potem SIGKILL) |
| `--graphics glcore\|nographics` | glcore | `-force-glcore` (render) albo `-nographics` (czyste testy) |
| `--display :N` | `:3` | DISPLAY dla Unity |
| `--lock PATH` | `/workspace/koordynacja/unity-batch.lock` | wspólna blokada |
| `--dry-run` | — | wypisz komendę i nic nie uruchamiaj |
| `-- ...` | — | dowolne dalsze argumenty dla Unity |

## Przykłady dla modeli

Uruchamiaj z katalogu swojego worktree (wtedy `--project` jest domyślny). Runner sam czeka na kolejkę i RAM —
**nie** dokładaj własnych pętli `while free -g ...` ani `flock`.

**Codex** (poza sandboksem — w sandboksie Unity kończy się kodem 1/licencją; runner zwróci 7 i to wyjaśni):
```bash
cd /workspace/wt-w4-assets
Tools/UnityBatch/run-unity.sh execute --method Ember.Editor.W1Review.Render \
  --require /workspace/koordynacja/review/w1-r4/reference-1080x2340.png \
  --max-wait-min 60 -- -outDir /workspace/koordynacja/review/w1-r5
```

**Claude** (testy EditMode wybranego asemblera):
```bash
cd /workspace/wt-claude-rdzen
Tools/UnityBatch/run-unity.sh editmode --assembly-names Ogrodek.Editor.Tests \
  --graphics nographics --out-dir /workspace/koordynacja/noc/claude-tempo/em
echo "kod=$?"   # 0 = wszystko PASS; streszczenie w .../em/summary.json
```

**Cursor / Grok** (PlayMode z filtrem, potem odczyt JSON):
```bash
Tools/UnityBatch/run-unity.sh playmode --test-filter "T01SceneIntegrityTests" --max-wait-min 30
python3 -c 'import json,sys; s=json.load(open(sys.argv[1])); print(s["testy"]["pass"], "/", s["testy"]["razem"])' \
  Logs/UnityBatch/*-playmode/summary.json
```

Podgląd komendy bez uruchamiania:
```bash
Tools/UnityBatch/run-unity.sh editmode --assembly-names Ember.UnityBatchRunner.EditModeTests --dry-run
```

Dym runnera (test `Assets/Tests/EditMode/UnityBatchRunner/`):
```bash
Tools/UnityBatch/run-unity.sh editmode --assembly-names Ember.UnityBatchRunner.EditModeTests --max-wait-min 60
```

## LockDoctor — kto trzyma blokadę i ochrona przed zagnieżdżeniem (narzędzie nr 16)

Wpadka 17.10 07:49–08:04: `rano-0636.sh` owinął `review-w2.sh` zewnętrznym `flock unity-batch.lock`,
a `review-batch.sh` w środku brał ten sam lock (`flock -E 74 -w 20`) → pętla exit 74 / `sleep 240`;
osierocony `sleep` (odziedziczony deskryptor) trzymał blokadę dalej. Kolejka Unity stała ~15 min,
Claude B czekał ~30 min, wykryte ręcznie.

`lock_doctor.py` (stdlib, używany przez runner):

* **kto trzyma** — wpisy `/proc/locks` + procesy z deskryptorem pliku blokady, które naprawdę trzymają flock
  (wiersz `lock:` w `/proc/PID/fdinfo/FD`; proces czekający tylko z otwartym plikiem NIE jest liczony):
  PID, komenda, od kiedy, rodzic, „PRZODEK tego procesu”, „OSIEROCONY” (rodzic 1 albo właściciel flocka nie żyje);
* **zagnieżdżenie** — właściciel ustawia potomkom `UNITY_BATCH_LOCK_HELD=<pid>:<ścieżka>`; zagnieżdżony runner /
  `lock-exec.sh` widzi żywego przodka-właściciela i **nie bierze blokady drugi raz**;
* **zakleszczenie** — gdy blokadę trzyma przodek bez tej zmiennej (zwykły `flock` na zewnątrz), runner kończy się
  od razu kodem **11** z listą właścicieli i instrukcją, zamiast czekać w kółko;
* **czekanie** — log czekania runnera mówi, *kto* trzyma blokadę, a przy osieroconym procesie podaje `kill <PID>`
  (nic nie zabija sam).

```
python3 Tools/UnityBatch/lock_doctor.py status [--json]        # kto trzyma unity-batch.lock; kod 11 = jestem pod przodkiem
Tools/UnityBatch/lock-exec.sh -w 20 -E 74 -- bash -c '...'     # zamiennik `flock -E 74 -w 20 LOCK bash -c '...'`
```

`lock-exec.sh` zachowuje kody `flock` (`-E` przy przekroczeniu `-w`), ustawia `UNITY_BATCH_LOCK_HELD`
i nie przekazuje deskryptora blokady potomkom (osierocony `sleep` nie zatrzyma kolejki).
Po akceptacji: w `review-batch.sh` (#40) zamienić `flock -E 74 -w 20 /workspace/koordynacja/unity-batch.lock`
na `Tools/UnityBatch/lock-exec.sh -w 20 -E 74 --` — wtedy owinięcie z zewnątrz przestaje szkodzić.
Zasada koordynacji z 08:04 („review-w2.sh / review-batch.sh nigdy pod zewnętrznym flockiem”) zostaje;
narzędzie ją egzekwuje (kod 11) i robi bezpieczną drogę (`lock-exec.sh`).

Zmiana zachowania: proces, który sam trzyma blokadę i uruchamia runner jako potomka bez `UNITY_BATCH_LOCK_HELD`,
dostaje teraz kod 11 zamiast czekać (to zawsze było zakleszczenie albo przypadek testowy).
Ograniczenie: właścicieli w innej przestrzeni PID (sandboks Codexa) nie widać — komunikat to mówi, a flock nadal chroni.

## summary.json

Od nr 16 zawiera też `blokada`: `{"tryb": "wlasna" | "odziedziczona" | "zagniezdzona", "pid": ...}`.

```json
{"tryb": "editmode", "kod_wyjscia": 0, "opis_kodu": "OK", "komunikat": "Testy editmode: 3/3 PASS ...",
 "proby": [{"proba": 1, "kod_unity": 0, "czas_s": 312.4, "waited_s": 0.0, "ram_gb_at_start": 5.8}],
 "testy": {"razem": 3, "pass": 3, "fail": 0, "pominiete": 0, "niejednoznaczne": 0, "czas_s": 0.41,
           "faile": [{"nazwa": "...", "komunikat": "...", "stos": "...", "czas_s": 0.1}]},
 "diagnoza": [{"kategoria": "licencja", "wyjasnienie": "...", "linie": ["..."]}]}
```

## Testy runnera

```bash
python3 -m unittest discover -s Tools/UnityBatch/tests -v
```
Testy używają fałszywego Unity (`tests/fake_unity.py`, podstawiane przez `UNITY_BIN`), podstawionego
`/proc/meminfo` (`UNITY_BATCH_MEMINFO`), katalogu procesów (`UNITY_BATCH_PROC_ROOT`), katalogu gniazd X
(`UNITY_BATCH_X11_DIR`) i własnego pliku blokady — nie dotykają prawdziwej kolejki ani Unity.
`tests/test_lock_doctor.py` (17 testów) używa prawdziwego `flock(1)` na pliku tymczasowym: właściciel + odziedziczony fd,
czekający bez blokady, osierocony `sleep` (scenariusz 08:04), zagnieżdżony `flock` → kod 11 w < 10 s,
`lock-exec.sh` w `lock-exec.sh` bez ponownego brania blokady, runner pod zewnętrznym `flock` → 11 bez startu Unity.

## Ograniczenia

- Wykrycie „innego Unity” widzi tylko procesy z tej samej przestrzeni PID (sandboks Codexa ma własną) —
  dlatego najważniejsza jest wspólna blokada flock; stare skrypty bez flock nie są przez nią chronione.
- Próg RAM porównuje `MemAvailable` jako liczbę zmiennoprzecinkową (4,9 GB > 4), a `free -g` zaokrągla w dół.
- Diagnoza licencji/X opiera się na typowych liniach logu; nowe komunikaty Unity trzeba dopisać do `LOG_PATTERNS`.
- Świeży worktree bez `Library/` importuje cały projekt (długo, dużo RAM) — warto skopiować `Library/` z worktree na tym samym commicie.
