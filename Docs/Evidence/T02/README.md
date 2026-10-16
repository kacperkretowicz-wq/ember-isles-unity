# T02 — ochrona ogrodu, 14.10.2026

Operator: Codex 1, jedyny operator Unity 6000.6.5f1 (PID 17636), aktywny root ember-unity. Gałąź `codex/t02-ochrona-ogrodu`, baza `origin/main` f27de85 (scalony T01). Bez kredytów, pakietów, merge, push main ani zmian web-archive. Wyniki T06 pozostają lokalne i nie są częścią tego PR.

## Baseline proponowany do podpisu właściciela

Przyjęto **obecną zapisaną scenę w Edit Mode**, nie stan zapisu gracza: `Assets/Scenes/MojOgrodekSprite.unity`, SHA256 `a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`. Pełny manifest: `Assets/AgentScripts/ProtectedGarden/protected-objects.json`. 6 rabat, 36 kwiatów i stół, identyfikatory GlobalObjectId (GUID sceny + local ID), hierarchia, sprite GUID/path/file ID, local/world transforms, parent, PPU/pivot, renderery potomne i parenty, hashe meta współdzielonych tekstur oraz faz katalogu.

**Kadr do akceptacji: [authored-before.png](authored-before.png)**, 1000×1000. [authored-after.png](authored-after.png) pokazuje stan po Apply i ponownym Apply. Oba PNG mają SHA256 `4ecc0f32850c80278582d8f50905996285af5993da4b6674aa4bc6b0546e6530`, zatem również piksele są identyczne. Zrzuty są renderem zapisanej sceny z tymczasowej kamery przez Editor API, bez Play Mode i bez zapisania kamery do sceny. Reprodukcja: `AgentScripts/T02Capture.cs` przez Unity CLI run_script.

Historyczny `../t01-scene-before.png` obejrzano: rabaty i stół są obecne, ale kadr z Play Mode ma fazy wzrostu z zapisu i ruch postaci. Nie wybrano go jako automatycznego źródła transformów. `../flower-identity-2026-10-13.json` jest historycznym dowodem zachowania 6/36, nie nowym podpisem właściciela ani wynikiem testów T02. Nie cofnięto sceny do starszego obrazu.

Podpis właściciela: **OCZEKUJE**. Widoczna historyczna dziewczynka pozostaje zadaniem T03/T04; jej obecność na kadrze nie jest akceptacją obsady. T02 nie usuwa postaci ani twarzy kropli (T05).

## Nowe wyniki

- `editmode-tests-final.json`: 7/7 PASS (T01 1 + T02 6), 38.91 s, lokalny otwarty Editor. Dry-run, Apply, ponowne Apply: 0 różnic wszystkich pól manifestu i bajtów sceny. Parent/child guards, odrzucenie driftu bez rollbacku, reimport tekstury stołu i raport pominięć. Dodatkowo wszystkie 215 współdzielonych importerów/faz oraz uszkodzony manifest; obca tekstura pozostaje poza ochroną przy poprawnym manifeście.
- `dry-run.json` / `apply.json`: 394 pozycje sceny i 2149 pozycji importerów/kompensacji, każda ze ścieżką, polem, propozycją i powodem pominięcia. 0 zapisów sceny. Początkowy wynik 6/6 pozostaje lokalnym wcześniejszym dowodem; PR zawiera końcowy 7/7.
- Kompilacja po wdrożeniu: completed, failed=false. Błędy usług Token Exchange / Unity AI zastano przed kompilacją; nie są dowodem regresji C# ani wydania kredytów.
- Scena pozostaje Edit Mode / dirty=false i ma ten sam SHA256. Normalnego profilu gracza nie uruchamiano.

Menu: `Ogrodek AI/Ochrona ogrodu/dry-run` i `Apply`. Apply instaluje politykę przez obecność kodu oraz weryfikuje manifest i zapisuje raport; nie normalizuje sceny. Stary `SceneAutoFixer.Apply` nadal rzuca wyjątek przed pierwszą mutacją do odbioru T02. Bez pliku manifestu / z uszkodzonym manifestem importer blokuje normalizację zamiast zgadywać. Bezpieczna ścieżka normalizacji odrzuca protected transforms, parenty i współdzielone tekstury przed pierwszym zapisem; żaden opaque rig installer nie jest wywoływany przez ochronę.

Pierwsze techniczne próby screenshot API (`scene-before`, `garden-before`, `baseline-*`, `protected-*`) utrzymano lokalnie bez usuwania. Pokazywały niewłaściwy widok/kamerę i **nie są baseline'em ani dowodem odbioru**; do PR trafiają tylko sprawdzone `authored-*`.

Otwarte: podpis właściciela baseline'u, review i zielone CI na końcowym commicie. Testy nie zastępują odbioru telefonu. Cofnięcie kodu: revert PR na osobnej gałęzi przez koordynatora; scena nie wymaga rollbacku, bo nie była zapisywana.

## T52 — jawna zmiana baseline’u na zlecenie właściciela
14.10.2026 właściciel dopuścił przestawienie i skalowanie 6 rabat, 36 kwiatów oraz stołu. Nowy manifest ochrony dotyczy zapisanego układu T52; poprzedni zachowano w `../T52/t02-baseline-before.json` oraz historii main a263ebd. Historyczne authored-before/after T02 pozostają dowodami poprzedniego układu, bez nadpisywania.

Nowe Game view i raport: [T52](../T52/README.md). Te same 43 GlobalObjectId oraz oryginalne sprite’y/GUID/PPU/pivot i importery; zmiany transformów/sortowania jawnie w raporcie. Akceptacja nowego baseline’u **OCZEKUJE — WYMAGA AKCEPTACJI WLASCICIELA**. Stary masowy SceneAutoFixer.Apply nadal zablokowany.