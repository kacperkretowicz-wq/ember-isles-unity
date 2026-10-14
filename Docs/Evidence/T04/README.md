# T04 — usunięcie awatara z produkcji

Status: ZAIMPLEMENTOWANE; lokalna walidacja i CI poniżej. PR stacked do main: **scalać dopiero po #8 i #12**, bez scalania przez Codex.

## Baza i zakres

T52 `401cb85f503db970ba738d98c581f6cf75c50883` + T03 `305503aed7ce25a5b7d538e2f202ad311859faa1`, zwykły merge na `codex/t04-bez-awatara`. Oba historyczne wpisy STAN zachowane. Kolizja Inbox rozwiązana wyłącznie indeksem Git po sprawdzeniu 2239 plików; pliki Inbox nie były modyfikowane, usuwane ani importowane przez T04. `inbox-readonly-verification.json`: 0 różnic.

Jedyny operator: Codex 1, istniejący Editor Unity 6000.6.5f1, PID 17636, Unity CLI/Pipeline. Model sesji bez przełączania. 0 generacji, 0 kredytów, 0 pakietów.

## Wynik

Usunięto dziewczynkę i cały jej rig (30 GameObject), binding `NativeGarden.cozyPlayerWork`, trzy klasy runtime oraz pięć dedykowanych narzędzi Editor. Wycofano obrazy referencyjne, garderobę, 10 warstw i dedykowaną konewkę z Assets. Usuwanie wyłącznie przez Editor API (`Undo.DestroyObjectImmediate`, `AssetDatabase.DeleteAsset`), po dry-run i kopii. `GardenCareEffects` prezentuje dotykowe podlewanie bez priorytetu dawnego awatara. Wspólny builder NPC nie instaluje awatara. Audytor nie oferuje jego generowania ani planu garderoby gracza.

Nie znaleziono dedykowanego prefabu, kontrolera ani klipu dziewczynki: ruch był proceduralny/SpriteSkin. Zachowano wszystkie klipy, kontrolery, prefaby i wspólny kod rzeczywistych NPC, cienie, głębię, stacje oraz efekty. Basia/Halina/Zdzisław zachowują komponenty i cały zapisany układ. Zachowano TouchCare/TouchWatering (narzędzie dotykowe bez postaci), 6 rabat, 36 kwiatów i stół. Diff istniejących obiektów sceny: wyłącznie binding i lista potomków po usunięciu awatara oraz nowe pola serializacji T03; żaden zapisany transform pozostałych obiektów nie został zmieniony. Runtime Canvas przelicza własną skalę HUD; opisane w STAN, nie jest zmianą układu T52.

**Brak bazowy:** ani przed T04, ani po T04 w scenie T52 nie ma psa ani renderera ze sprite'em psa. `production-audit.json` potwierdza `dogs: []`. Nie deklarujemy działającego psa i nie dodajemy nowego NPC w karcie usuwania awatara. D28/T31 pozostają do realizacji; assety Inbox i ich biblioteka nietknięte.

## Dowody i cofnięcie

- `inventory-before.json`, `dry-run.json`, `removal.json`: obiekty, komponenty, każda ścieżka/hash.
- `retired-assets.json`: GUID wycofanych assetów; testy sprawdzają scenę/prefaby/zależności enabled build scenes i brak plików w bibliotece produkcyjnej.
- `transforms-after.json`, `production-audit.json`: baseline, NPC, dependencies.
- `after.png`: Game view 1000×1000, ten sam kadr kamery co T52; obraz po zakończeniu testów, bez obiektów Play Mode zapisanych do sceny.
- `editmode-tests.json`, `playmode-tests.json`, `compilation.json`: bieżące wyniki, nie wcześniejszy raport T52.

Kopia: `Library/T04/Backup` (scena/meta + każdy usunięty plik) i historia Git przed commitem T04. `GeneratedAssets` poza Assets zachowane jako historyczne źródła; Unity automatycznie przeniosło kopie do folderów `_deleted`, źródła odtworzono z Git. Pomocnicze `AgentScripts/T04*` nie są commitowane. Cofnięcie: na osobnej gałęzi odwrócić commit T04 wraz ze sceną i przywrócić usunięte pliki/meta z tej samej wersji Git. Bez resetu aktywnego projektu.

## Usunięte obiekty

- `Dziewczynka · referencja Garderoby` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1721533151-0`
- `Visuals` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-655552067-0`
- `Body` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1690886061-0`
- `Outfit` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-598192924-0`
- `Hair` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1311899593-0`
- `Hat` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1056943299-0`
- `ToolSocket` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-552401045-0`
- `Skeleton` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1601290166-0`
- `Hips` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1472236912-0`
- `Spine` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1820518815-0`
- `Head` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1904323397-0`
- `UpperArmL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1900343193-0`
- `ForearmL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1748658287-0`
- `UpperArmR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1099666104-0`
- `ForearmR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1920882555-0`
- `ToolSocket` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1091247500-0`
- `Konewka` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1833470476-0`
- `LegL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1139676433-0`
- `LegR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-28219446-0`
- `Layer_Face` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1372115784-0`
- `Layer_Hair` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1383064909-0`
- `Layer_Body` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-87637847-0`
- `Layer_Outfit` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1975476502-0`
- `Layer_UpperArmL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-325195984-0`
- `Layer_ForearmL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-543095798-0`
- `Layer_UpperArmR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-1430566464-0`
- `Layer_ForearmR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-112988394-0`
- `Layer_LegL` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-2097791173-0`
- `Layer_LegR` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-861930690-0`
- `BlobShadow` — `GlobalObjectId_V1-2-2f0eaffb69d529f46abc4f1c3163db42-533612221-0`

## Usunięte pliki (łącznie z metadanymi)

- `Assets/Art/Cozy/PlayerLayers/Body.png`
- `Assets/Art/Cozy/PlayerLayers/Body.png.meta`
- `Assets/Art/Cozy/PlayerLayers/Face.png`
- `Assets/Art/Cozy/PlayerLayers/Face.png.meta`
- `Assets/Art/Cozy/PlayerLayers/ForearmL.png`
- `Assets/Art/Cozy/PlayerLayers/ForearmL.png.meta`
- `Assets/Art/Cozy/PlayerLayers/ForearmR.png`
- `Assets/Art/Cozy/PlayerLayers/ForearmR.png.meta`
- `Assets/Art/Cozy/PlayerLayers/Hair.png`
- `Assets/Art/Cozy/PlayerLayers/Hair.png.meta`
- `Assets/Art/Cozy/PlayerLayers/LegL.png`
- `Assets/Art/Cozy/PlayerLayers/LegL.png.meta`
- `Assets/Art/Cozy/PlayerLayers/LegR.png`
- `Assets/Art/Cozy/PlayerLayers/LegR.png.meta`
- `Assets/Art/Cozy/PlayerLayers/Outfit.png`
- `Assets/Art/Cozy/PlayerLayers/Outfit.png.meta`
- `Assets/Art/Cozy/PlayerLayers/UpperArmL.png`
- `Assets/Art/Cozy/PlayerLayers/UpperArmL.png.meta`
- `Assets/Art/Cozy/PlayerLayers/UpperArmR.png`
- `Assets/Art/Cozy/PlayerLayers/UpperArmR.png.meta`
- `Assets/Art/Cozy/PlayerLayers.meta`
- `Assets/Art/Cozy/Player-Exact-Reference.png`
- `Assets/Art/Cozy/Player-Exact-Reference.png.meta`
- `Assets/Art/Cozy/Player-Reference-Body.png`
- `Assets/Art/Cozy/Player-Reference-Body.png.meta`
- `Assets/Art/CozyReferences/Player-wardrobe-reference.png`
- `Assets/Art/CozyReferences/Player-wardrobe-reference.png.meta`
- `Assets/Art/Cozy/Reference-Watering-Can.png`
- `Assets/Art/Cozy/Reference-Watering-Can.png.meta`
- `Assets/Scripts/CozyPlayerRoutine.cs`
- `Assets/Scripts/CozyPlayerRoutine.cs.meta`
- `Assets/Scripts/CozyLayeredCharacter.cs`
- `Assets/Scripts/CozyLayeredCharacter.cs.meta`
- `Assets/Scripts/CozyPlayerWork.cs`
- `Assets/Scripts/CozyPlayerWork.cs.meta`
- `Assets/Editor/CozyReferencePlayerInstaller.cs`
- `Assets/Editor/CozyReferencePlayerInstaller.cs.meta`
- `Assets/Editor/CozyReferenceLayerCutter.cs`
- `Assets/Editor/CozyReferenceLayerCutter.cs.meta`
- `Assets/Editor/CozyLayeredRigBuilder.cs`
- `Assets/Editor/CozyLayeredRigBuilder.cs.meta`
- `Assets/Editor/CozyWorkInstaller.cs`
- `Assets/Editor/CozyWorkInstaller.cs.meta`
- `Assets/Editor/CozyAiAssetPipeline.cs`
- `Assets/Editor/CozyAiAssetPipeline.cs.meta`

## Wyniki lokalne

14.10.2026: **EditMode 30/30 PASS**, **PlayMode 2/2 PASS** (smoke 6/36 + rzeczywiste water/harvest bez awatara). PlayMode: normalny plik profilu niezmieniony; osobny profil testowy. Kompilacja completed, failed=false. Scena dirty=false, Play Mode wyłączony. Testy nie zastępują urządzenia ani odbioru wizualnego właściciela. Android build nie został uruchomiony; sprawdzone zależności enabled build scenes, nie gotowy binarny APK.

PR: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/14 — stacked po #8 i #12, bez merge. CI aktualnego HEAD do potwierdzenia przed T05.
