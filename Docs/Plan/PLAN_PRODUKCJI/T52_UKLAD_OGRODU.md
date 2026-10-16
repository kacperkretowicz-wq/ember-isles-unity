# T52 — porządek układu ogrodu

Zlecenie właściciela 14.10.2026, wysoki priorytet; Codex 1, jedyny operator Unity. Gałąź `codex/t52-uklad-ogrodu` od `origin/main` a263ebd; osobny PR do main, bez merge. Budżet 0 kredytów i 0 pakietów.

Cel: uporządkowana zapisana scena MojOgrodekSprite widoczna w otwartym Editorze, spójne kategorie skali/PPU, czytelne rabaty i ścieżki, stół w strefie wypoczynku, dekoracje na obrzeżach.

Właściciel jawnie dopuszcza przestawienie i skalowanie chronionych 6 rabat, 36 kwiatów i stołu. Zachować ich tożsamość i zaakceptowane oryginały, nie usuwać; poprzedni baseline zabezpieczyć, nowy oznaczyć do odbioru. Ten wyjątek nie odblokowuje SceneAutoFixer.Apply ani normalizacji importerów. PPU/pivot/GUID pozostają niezmienione.

1. Zabezpieczyć scenę i wykonać Game view przed w kadrze authored-before T02.
2. Raportować odstępstwa i ujednolicić skale wewnątrz kategorii.
3. Uporządkować rabaty, ścieżki, meble i dekoracje wg koncepcji ogrodu.
4. Nadmiarowe propsy zachować w nieaktywnym `_Odlozone`; bez usuwania plików/obiektów. Dziewczynkę tylko zinwentaryzować, pozostaje T04.
5. Zaktualizować jawnie baseline ochrony, sprawdzić integralność sceny i importów.
6. Zapisać scenę, Game view po i raport `Docs/Evidence/T52/README.md`.
7. PR z obrazami A/B i oznaczeniem **WYMAGA AKCEPTACJI WLASCICIELA**, zielone CI przed scaleniem przez koordynatora. Nie mergować.

Odbiór: te same 43 chronione korzenie i ich grafiki/importery, 6×6 aktywnych kwiatów, równy układ, zachowane odłożone obiekty, zapis sceny, testy i dowody. Wizualne A/B odbiera właściciel. T04/T05 i odbiór telefonu pozostają osobne.