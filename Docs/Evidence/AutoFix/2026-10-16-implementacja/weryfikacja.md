# AutoFixLoop — weryfikacja implementacji, 16.10.2026

Zakres: nowy orkiestrator i adapter testowej sceny, baza `6eab26b` (PR #45).
To wynik testów narzędzia, nie nowy render ani odbiór wizualny mapy v3.

| Kontrola | Wynik |
|---|---|
| Testy AutoFixLoop bez Unity i bez wywołania modelu | PASS, 78/78 |
| Istniejące testy SceneLogicLint | PASS, 14/14 |
| Kompilacja C# adaptera i wszystkich źródeł SceneBuild | PASS, kod 0, brak diagnostyki |
| CLI `--help` | PASS, kod 0 |
| CLI z bazą bez rejestru | Poprawna odmowa, kod 2; bez Unity i modelu |
| Hash v3/sceny przed i po pracy | PASS, 9/9 zgodnych; brak nowych plików v3 |
| Nowy Unity batch / render / komplet raportów obrazowych | NIE WYKONANO |
| Zmiany sceny produkcyjnej i referencji v3 | BRAK |

Polecenia testów:

```bash
python3 -m unittest discover -s Tools/AutoFixLoop/tests -v
python3 -m unittest discover -s Tools/SceneLogicLint/tests -v
python3 -m Tools.AutoFixLoop --help
```

Testy obejmują: limit 3 ocen i 2 poprawek, pomijanie Unity przy FAIL danych,
rollback regresji i niezweryfikowanej poprawki, odrzucony diff i kopie, brak postępu,
strażnik hash wokół etapów, ochronę przed dowiązaniami i równoległym zapisem,
ograniczenie plików modelu, timeout/błędy, redakcję i brak surowych logów,
blokadę drugiej pętli, `flock` przed startem Unity, próg RAM, brak nakładania
procesów Unity, wymagane artefakty i kontrole, współrzędne oraz polską listę do 15 błędów.

Kompilacja statyczna: `MonoBleedingEdge/bin/mono` + `4.5/csc.exe` z zainstalowanego
Unity 6000.6.5f1; wejścia `Assets/Editor/SceneBuild/*.cs` i `GeneratedPlanRoot.cs`.
Referencje: zainstalowane moduły `Managed/UnityEngine/*.dll`, `netstandard.dll`
i istniejący `Newtonsoft.Json.dll`. Wynik `/tmp/autofix-compile.dll`, diagnostyka
`/tmp/autofix-compile.log`. Nie uruchamiano procesu Unity i nie pobierano pakietów.

Blokada integracji: rejestr `Docs/Plan/PlanSceny/assety.json` i narzędzia
#39/#44/#42 nie należą do bazy #45. Nie scalano tych PR. Nie ma podstaw do
deklarowania 0 FAIL obrazu, skalibrowanych kamer ani działania grafiki batch
w tym worktree. Adapter sprawdza obecność zależności przed uruchomieniem Unity.
W przyszłym pełnym przebiegu wymagana jest wspólna blokada, wolny silnik,
`free -g` available >4 GiB, `HOME=/home/box` oraz skalibrowana konfiguracja.

Manifesty `hash-przed.json` i `hash-po.json` są nowym pomiarem z tego zlecenia.
Pełne wyniki lokalne: `/tmp/autofix-tests.log`, `/tmp/autofix-lint-tests.log`.
Status, commit i draft PR: `/workspace/koordynacja/review/autofix/STATUS.md`.
