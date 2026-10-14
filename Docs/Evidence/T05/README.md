# T05 — krople i rośliny bez twarzy

**WYMAGA AKCEPTACJI WLASCICIELA** — zmiana wizualna. Osobny PR stacked na T04 (#14); scalać dopiero po T04, #8 i #12. Bez merge przez Codex.

Start dopiero po zielonym CI T04 `127f659`: run 38635218779, attempt 3, EditMode/PlayMode/ci SUCCESS. Dwie wcześniejsze awarie EditMode Killed/137 przed testami zostały ponowione. Baza T05: `codex/t04-bez-awatara`, bez zmiany gałęzi T03/T52/T04.

## Co zmieniono

- `VFX_Watering.prefab` oraz `VFX_Watering.mat`: HappyDrop → istniejący oryginalny `Assets/ImportedEmber/drop.png`, bez twarzy. Prefab był produkcyjnym zasobem, lecz nie był podłączony do aktywnej sceny.
- `Rain.mat`: jawna tekstura tego samego oryginału (wcześniej pusta), używana przez strumień i deszcz. Referencje Sprite w tych systemach były już poprawne.
- Factory zawsze wybiera oryginał bez twarzy; cutter nie wycina HappyDrop z historycznej planszy.
- Uśmiechnięty HappyDrop i jego meta zabezpieczono w `retired/` oraz `Library/T05/Backup`, potem usunięto z Assets przez Editor API. Wszystkie zmiany prefabów/materialów wykonano Editor API, bez tekstowej edycji YAML.

Scena T04/T52 nie zmieniona. Chronione 6/36/stół, ich pozycje, skale, PPU/pivoty, sprite'y i oryginalne pliki pozostają. Serduszka pozostały opcjonalną prezentacją; bez nowej waluty i bez zmian logiki nagród. 0 generacji, 0 kredytów, 0 pakietów. Inbox bez zmian.

## Emisje przed i po

Każda para: pełny PNG 1000×1000, do oglądania w 100%, identyczna kamera ortho=.35. To laboratoryjne klatki realnych klonów źródeł w izolowanych PreviewScene, powiększone do oceny rysunku, **nie zrzuty gry w naturalnej skali ani dowód telefonu**. Emitowane cząstki utrwalono przez ParticleSystemRenderer.BakeMesh; pozycje/prędkość/lifetime służą zatrzymaniu klatki. Nie zmieniono rozmiarów emisji w produkcji. Odpryski z realnego RenderSplash(.35). Kadr deszczu przed odtworzono z ustawień audytu/kopii (pusta tekstura Rain.mat), ponieważ pierwotnie szybkie cząstki opuściły kadr przed renderem. Białe prostokąty w klatkach przed dokumentują render materiału bez tekstury w tym podglądzie; nie dowodzą same w sobie błędu na urządzeniu. Dane/hashy w before/frames.json i after/frames.json.

| Źródło | Przed | Po | Status źródła |
|---|---|---|---|
| Dotykowy strumień podlewania | [PNG](before/01-touch-stream.png) | [PNG](after/01-touch-stream.png) | Aktywna scena |
| Deszcz | [PNG](before/02-rain.png) | [PNG](after/02-rain.png) | Aktywna scena, pogoda |
| Odpryski WaterImpact | [PNG](before/03-impact.png) | [PNG](after/03-impact.png) | Aktywny pool z prefabu |
| NativeGarden.WaterDroplet | [PNG](before/04-legacy-droplet.png) | [PNG](after/04-legacy-droplet.png) | Legacy: brak wywołań w aktualnej pętli |
| VFX_Watering | [PNG](before/05-watering-prefab.png) | [PNG](after/05-watering-prefab.png) | Prefab biblioteki, niepodłączony do sceny |
| TouchCare prefab | [PNG](before/06-touchcare-prefab.png) | [PNG](after/06-touchcare-prefab.png) | Prefab źródłowy aktywnego narzędzia |

## Raport twarzy

`face-report.json`, `audit-before.json`, `audit-after.json`: znaleziono jedną uśmiechniętą kroplę, po zmianie 0 referencji produkcyjnych do HappyDrop. Przejrzano wizualnie **276 oryginalnych grafik faz roślin** (4 arkusze w plant-review/) — **0 wykrytych twarzy**; plików nie zmieniono. Zakres to rośliny istniejącej produkcyjnej biblioteki ImportedEmber, bez twierdzenia o pełnym przeglądzie 1063 niepodłączonych plików Inbox. Ludzie i zwierzęta mogą mieć twarze. QA contact sheets nie są atlasami do gry.

## Weryfikacja i cofnięcie

Lokalnie **EditMode 32/32 PASS**, **PlayMode 2/2 PASS**, compilationFailed=false. W zakresie: prefab/tekstury/materialy, brak zależności HappyDrop w produkcyjnym Assets, blokada odtworzenia przez factory/cutter, dotychczasowe testy 6/36/stół i układu T52, podlewanie/zbiór bez awatara na izolowanym profilu, normalny profil niezmieniony. Wyniki JSON obok. CI końcowego HEAD do potwierdzenia; odbiór wizualny właściciela i telefon pozostają oddzielne.

Kopia zmienionych prefabów/materialów/wycofanej kropli z meta: `Library/T05/Backup`; dodatkowo poprzedni commit T04 w Git. Cofnięcie na osobnej gałęzi: odwrócić commit T05, przywracając te same meta i referencje; nie cofać T04/T52 ani zapisu gracza. Pomocnicze AgentScripts/T05* nie są commitowane.

PR: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/15 — WYMAGA AKCEPTACJI WLASCICIELA, stacked na #14. CI właściwego HEAD sprawdzić w tym PR; nie scalono.
