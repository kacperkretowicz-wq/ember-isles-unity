# T52 v2 — przebudowa według referencji właściciela

**WYMAGA AKCEPTACJI WLASCICIELA. Gemini: NIE OCENIONO — blokada automatycznej kontroli udostępnienia obrazów.**
15.10.2026, Codex 1; Unity 6000.6.5f1, PID 37020. Baza 9cddfb9 (main + T03 scalone przed wznowieniem). 0 kredytów, 0 pakietów. Wersja v1 odrzucona; jej dowody zachowane jako before-v1.png/after-v1.png, pełna lokalna kopia Library/T52/v2-backup.

![Porównanie z 07](compare-07.png)

## Zmiana
Te same 6 rabat i 36 kwiatów tworzą jeden ukośny blok 3×2. Nie ma ścieżki pomiędzy nimi. Powiększony dom z oryginalnymi siedmioma warstwami jest po lewej; stół Basi i drewniane krzesło przy prawym boku, ławka nad stołem. Drzewo i niski brązowy płotek za rabatami. Tylny płot przeniesiony w ciąg na prawo, z istniejącego assetu szałwiowego. Kamienna ścieżka po lewej do ganku, dwie małe dekoracje kamienne i krzewy na obrzeżach. Dziewczynka i przecinające ogród ścieżki/przęsła zachowane nieaktywne w `_Odlozone`. Nic nie usunięto; Inbox i importery bez zmian.

## Porównanie punkt po punkcie
| Kryterium 07 | Wynik v2 |
|---|---|
| Duży dom lewy górny róg, ganek | Dom 60.5% szerokości kadru; ganek i warstwy zachowane |
| Zwarty ukośny blok 3×2 | Rama bloku 84.4% szerokości i 36.5% wysokości kadru; stykanie krawędzi sprawdza test |
| Drzewo i brązowy płotek za rabatami | Istniejące assety, bez nowych grafik |
| Ciągły biały płot tył-prawo | Ciągły szałwiowy zamiennik; białego assetu nie znaleziono |
| Stół, ławka, białe krzesło po prawej | Stół Basi zachowany, dodana istniejąca ławka; krzesło drewniane — brak białego |
| Kamienie i łaty ziemi oszczędnie | Dwie drobne dekoracje z kamieniem; osobnego dobrego assetu łaty ziemi nie znaleziono |
| HUD nie zasłania domu/rabat | Dowody końcowe z Game view w Edit Mode bez HUD. Pełnej akceptacji HUD na urządzeniu nie wykonano; T10 pozostaje osobną kartą |
| NPC 1.2–1.4 szerokości rabaty; dom 2.5–3 wysokości NPC | **Odstępstwo**: NPC ok. 0.67–0.68 szerokości rabaty; dom ok. 2.34–2.40 wysokości NPC. Obecne proporcje nie spełniają liczbowego celu NPC; wymaga poprawki/odbioru, nie oznaczamy pełnej zgodności |

## Skale zmierzone w Editorze
Wymiary to bounds sprite’ów, z przezroczystym marginesem; nie są pomiarem sylwetki pikselowej. Parent świata nie zmieniony. Kwiaty zachowały własną localScale, ich światowa skala zmieniła się razem z autoryzowaną zmianą rabaty. Bez zmian PPU/pivot/GUID.

| Obiekt | localScale korzenia | Bounds świata szer. × wys. |
|---|---:|---:|
| bed | 1.08 | 2.026 × 1.653 |
| house | 0.75 | 3.627 × 3.239 |
| table | 1.65 | 1.128 × 1.070 |
| chair | 1.4 | 0.611 × 0.825 |
| Halina | 0.9 | 1.382 × 1.382 |
| Basia | 1.43 | 1.349 × 1.349 |
| Zdzislaw | 1.43 | 1.349 × 1.349 |

## Ochrona i testy
- 43 chronione GlobalObjectId zachowane. Chronione sprite’y, importer hash/GUID/PPU/pivot zgodne z baseline sprzed T52; PASS. `protected-objects.json`: ownerAcceptance PENDING T52 v2.
- Wszystkie 4803 wcześniejszych ID serializacji zachowane; dodano dekoracje. `serialization-v2.json`.
- EditMode **28/28 PASS**, `editmode-v2.json`; dodatkowy celowany T52 **3/3 PASS**, `editmode-t52-v2.json`.
- PlayMode **1/1 PASS**, `playmode-v2.json`: wczytanie sceny na izolowanym profilu, brak brakujących skryptów, 6 rabat/36 kwiatów. To smoke sceny, nie pełny test dotyku/animacji.
- Pierwszy run testów użył starej kompilacji v1 (2 FAIL); po Refresh/rekompilacji aktualne testy i pełny zestaw PASS. Async run bez wyniku anulowano; pełny sync wymagał dłuższego timeoutu CLI (56.22 s). Nie restartowano Editora ani CI.
- Po testach przywrócono dokładne wersje niepowiązanych wyników T02 i automatycznych GDK resources; kopie skutków ubocznych Library/T52/test-side-effects.
- before.png: zabezpieczona scena v1 otwarta tymczasowo, identyczna kamera (0,1,-10.1), ortho 5.333333, 540×960. after.png: zapisana scena v2, ten sam Game view. compare-07.png: oba obrazy w tej samej wysokości, bez retuszu sceny.

## Braki i bramki
Brak potwierdzonego białego krzesła, białego płotu i osobnej łaty ziemi. Użyte najbliższe istniejące zamienniki. Nie generowano ani nie przemalowano plików źródłowych. Gemini CLI dostępne, ale próba oceny została odrzucona przez automatyczną kontrolę uprawnień: obrazy projektu miałyby trafić do zewnętrznej usługi. Nie wysłano obrazów. Ocena ≥8/10 NIE jest uzyskana; kandydat v2 nie jest zaakceptowany do merge. Odbiór właściciela pozostaje PENDING.

## `_Odlozone` (26 bezpośrednich obiektów)
Pełne ID i aktywność w verification-v2.json. Obiekty zachowane; rodzic nieaktywny.
- bush-mid-left
- bush-front-right
- bush-south-1
- bush-south-2
- bush-south-3
- bush-south-4
- bush-east-2
- bush-west-1
- bush-fore-1
- bush-fore-2
- bush-fore-3
- bush-fore-4
- tree-back
- tree-far-right
- tree-south-east
- tree-south-west
- tree-north-east
- tree-fore
- Przęsło 4
- Przęsło 5
- Płot · malowane przęsła
- Ścieżka od furtki do domku
- Furtka · wejście ścieżki
- Latarnia przy ganku
- Dziewczynka · referencja Garderoby
- Ścieżka między rabatami

## Cofnięcie
Odtworzyć scenę i manifest z jednego wcześniejszego commita gałęzi lub parę plików z Library/T52/v2-backup przez świadomy reload w Edit Mode. Nie uruchamiać SceneAutoFixer.Apply. AgentScripts nie są częścią commita.

Końcowa kontrola po incydencie kodowania: odtworzono manifest z kanonicznego snapshotu Editor API; zmienione były wyłącznie teksty ścieżek. Importy/ID/transformy zgodne, status PENDING zachowany, T52 ponownie 3/3 PASS. Automatyczna kontrola odrzuciła bezpośrednią konwersję kodowania; użyto bezpieczniejszego snapshotu z weryfikacją.
