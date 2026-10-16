# AutoFixLoop (narzędzie nr 2) – projekt, bez kodu

Cel: do Kacpra trafia tylko scena z 0 FAIL automatu. Maks. 3 obroty.

## Obrót
1. **Lint danych (sekundy):** `SceneLogicLint` na plan + rejestr. BŁĘDY → od razu do modelu, bez Unity.
2. **Budowa + zrzut (Unity batch):** `flock /workspace/koordynacja/unity-batch.lock`, `HOME=/home/box`, tylko gdy `free -g` > 4; PlanSceneBuilder (#38) buduje scenę testową (nie v3), zrzut kadru startu i całości.
3. **Kontrole obrazu:** RenderCheck (#38), ShadowContact (#39), DepthRule (#44), ZoomSheet (#42) → jeden `bledy.json`.
4. **Lista po polsku:** `review/autofix/rN.md` – max 15 pozycji: reguła, obiekt, kafelek i piksel („cień pod stragan: brak, x=412 y=630, kafelek (7,12)”).
5. **Poprawka:** jeden model (Codex – scena/plan; nigdy Grok do grafiki) dostaje listę + dozwolone pliki (plan JSON, rejestr; nie v3, nie chronione assety) i zwraca diff.
6. **Stop:** 0 FAIL → zrzuty do oceny ostrej (moja + agy4) i Kacpra; po 3 obrotach z FAIL → raport „utknęło” z listą, bez dalszych prób.

## Zabezpieczenia
- Hash mapy v3 przed/po każdym obrocie; zmiana = przerwanie.
- Regres: liczba FAIL w obrocie N+1 > N → cofnięcie diffu.
- Jeden Unity naraz (flock), jeden model w Editorze.
- Wynik i zrzuty w `Docs/Evidence/AutoFix/<data>/`.

## Koszt
~4 h: skrypt orkiestrujący (bash/Python), format `bledy.json`, prompt poprawek. Wykonawca: Claude (kalibracja progów) lub Cursor cursor2.
