# W1-r6 — nowy stragan W4 przy P09

Zlecenie właściciela 16.10.2026; **zaimplementowane w drzewie, odbiór Unity zablokowany**.
Dwa nowe oryginały W4 PNG/.meta są skopiowane z `codex/w4-assets`; pochodzenie,
próbki kolorów i hashe w `asset-provenance.json`.

G03 przeniesiono z (10; 3,4) do (10,08; 2,4) w pochodnej kompozycji W1.
Podstawa 2×1,2 i front +y, P09 oraz wszystkie inne obiekty są zachowane.
Przesunięto dojście P05 i zatokę klienta W1. Dom ma w obliczeniu projekcji
764,54 px (0,983 makiety), w obowiązującym przedziale 0,98–1,02; marginesy
pełnych PNG domu i straganu wynoszą 0,06u. Stary test dokładnie 778 px
zastąpiono obowiązującym przedziałem walidatora i dodatkowymi asercjami
obu marginesów. Skali żadnego obiektu nie zmieniono.

Nowy raster rysowany jest w całości, bez maski wycinającej historyczny stragan.
Osobny cień PNG jest rysowany jeden raz ze wspólnym pivotem. Dodany pomiar
pełnego Camera.Render względem izolowanego straganu wymaga zera zasłoniętych
pikseli kryjących. Przypadek negatywny przywraca starą pozycję pod dachem.
Te nowe testy **nie zostały uruchomione w Unity**.

Nowe wyniki z tej sesji:

| Sprawdzenie | Wynik |
|---|---|
| PlanLogicValidator | 2045 PASS / 0 FAIL |
| SceneLogicLint | 10/10 etapów, 0 FAIL; regresje rezerwacji 3/3 PASS |
| Python, raport W1 | 4/4 PASS |
| Kompilacja Runtime / Editor / testów C# | 3/3 PASS poza Unity, bez wykonania testów |
| Źródła chronione | 3308/3308 bez zmian w każdym worktree |
| Render i EditMode Unity | ZABLOKOWANE przed kompilacją/wykonaniem |
| Projekcja PIL domu + straganu | 0 wspólnych pikseli kryjących; tylko oszacowanie |

Unity uruchomiono wyłącznie przez `review-batch.sh`: wspólny flock,
HOME=/home/box i available >4 GB. Pierwsza próba czekała przy 3 GB,
następnie start przy 7 GB zakończył się brakiem połączenia z klientem
licencji i X display :3. Próba EditMode przy 6 GB zakończyła się tak samo.
Xvfb nie może tworzyć gniazd w sandboxie. Nie odczytywano plików logowania
ani nie obchodzono ograniczeń; nie instalowano pakietów.

Pełne logi, wyniki, checklista i obrazy:
`/workspace/koordynacja/review/w4-assets/STATUS.md`.
`podglad-zatoczka-projekcja.png` jest jawnie oznaczony jako projekcja PIL,
nie dowodzi odbioru renderu Unity ani całej sceny.

Do ukończenia odbioru w środowisku z działającym Unity:

```bash
Tools/SceneLoop/review-w4.sh /workspace/koordynacja/review/w4-assets/w1/odbior
```

Weryfikuje EditMode, render, zero FAIL JSON i pełną widoczność, zachowując
wspólną blokadę i próg RAM. Potem trzeba obejrzeć PNG obok wzorców.

Commit zablokowany: `.git/worktrees/wt-w1-r4/index.lock` — read-only filesystem.
Zmiany zostają na `w1-r4-local` (cel: W1 / `claude/w1-petla`, PR #40).
Bez push, merge i zmian historii. Scena produkcyjna i mapa v3 nietknięte.
