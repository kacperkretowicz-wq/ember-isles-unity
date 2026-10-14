# Co jeszcze z repo ember-isles przyda się w porcie Unity

Stan na 14.10.2026, analiza tylko do odczytu. Źródła:
- master `ef5bec062` (12.10, lokalny klon na BOK-016 po `git fetch`) i drzewo GitHub;
- 688 gałęzi zdalnych, z czego 411 ma zmiany w `src/`, `audio`, `docs/world` lub `01_Design`, których nie ma w masterze;
- PR-y #631–#730 (connector GitHub).

Porównanie z Unity zrobiłem na podstawie `/workspace/plan/inv` (assets-list, Docs/Evidence, Docs/Handoff, `GardenRulesSource.json`, `GardenStorySource.json`, `progression-source-inventory`). Pominąłem modele 3D (`art-source/import`, `public/art/models`), grafikę RTS (`src/core/army|combat|expedition`, `src/game/enemies|hero`) i grafikę sprzed przejścia na 2D.

Ocena wartości dla Unity: **W** = wysoka, **Ś** = średnia, **N** = niska.

---

## 1. Audio
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| 13 efektów UI: build, chime, close, coin, collect, error, harvest, open, page, plant, tap, ui, unlock (`public/assets/audio/sfx/*.mp3`) | master (import 1.10, używane po przejściu na 2D) | **W** | Unity ma tylko 4 pliki: harvest, plant, unlock, water. Zaimportować brakujące 10–11 i podpiąć do `GardenAudioFeedback`. |
| 6 efektów dotyku: grow, harvest, land, sparkle, tap, water (`audio/touch/`) | master | **W** | Podpiąć jako feedback dotyku (krótkie, ok. 1–11 KB). |
| `src/audio/sfx.js` (20 KB): mapa zdarzenie → dźwięk, głośności, cooldowny | master | **Ś** | Przepisać tabelę mapowania do ScriptableObject. |
| `src/audio/music.js` i `ambient.js`: proceduralna muzyka i ambient (Web Audio) | master | **Ś** | Wziąć logikę warstw dnia i nocy. Plików muzycznych nie ma, trzeba je dorobić. |
| `src/audio/touchFeedback.js`: haptyka i dźwięk dotyku | master | **Ś** | Przenieść na Handheld.Vibrate / iOS haptics. |
| `feat/audio-gaps`: podłączenie istniejących sygnałów regeneracji, odkrycia i szelestu wiatru | PR #713 (zamknięty, niescalony), 12.10 | **Ś** | Wykorzystać listę zdarzeń z tego PR. |
| `docs/AUDIO-AUDIT` (licencje, luki) | PR #695 (niescalony), 11.10 | **Ś** | Sprawdzić licencje przed wydaniem. |

## 2. Dane gry
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `src/core/garden/content.js` (77 KB): gatunki, ceny, czasy, rosa, kolory, wymogi szklarni | master | **W** | Unity ma 52 gatunki w `GardenSpeciesCatalog`, ale bez pełnych pól (`dewPrice`, szklarnia, kolory losowane przy posadzeniu; zob. cultivation-source-parity). Zrobić eksporter JS → JSON → SO. |
| `progression.js` + `levelUnlocks.js` + `unlockPace.js`: 30 poziomów z tytułami i progami, odblokowania | master; INT-631 (#663, scalony 11.10) | **W** | Dane są już wypisane w `progression-source-inventory`, ale niezaimplementowane. Zaimplementować. |
| `kitchen.js`, `cellar.js`, `bouquets.js`: przepisy, przetwory, bukiety | master | **W** | Unity ma bukiety. Kuchnia i piwniczka to brakujący łańcuch przetwórstwa. Przenieść. |
| `orders.js`, `deliveryBoard.js`, `requestBoard.js`, `neighbourAsk.js`, `neighborChains.js`: zamówienia, prośby i łańcuchy sąsiadów | master; INT-620/627 (#649/#655) | **W** | Unity ma `GardenNeighborOrders` w wersji podstawowej. Brakuje łańcuchów i tablicy dostaw. |
| `quests.js` (22 KB), `goals.js`, `nextList.js`: zadania, cele dnia, „Co dalej” | master; INT-633 (#662) | **W** | Przenieść dane i logikę. Lista „Co dalej” dobrze nadaje się na HUD. |
| `story.js`, `residents.js`, `neighbours.js`: dialogi Haliny, Basi i Zdzisława oraz mieszkańców | master | **Ś** | Część jest w `GardenStorySource.json`. Porównać i uzupełnić brakujące linie. |
| `onboarding.js`, `firstDay.js` + testy E2E `onboarding.mjs`, `first-hour.mjs`: kroki tutorialu | master; INT-616 (#648) | **W** | Unity nie ma tutorialu. Przenieść kroki 1:1 (testy dają gotowy scenariusz). |
| Teksty PL: wszystkie stringi są w modułach (brak osobnego i18n); `plural.js` (polska odmiana liczebników) | master | **Ś** | Wyciągnąć do Unity Localization (tabela PL). Wersji EN nie ma. `plural.js` przenieść od razu. |
| `economy.js`, `market.js`, `stall.js`, `bazaar.js`, `purchases.js`: ceny skupu, rynek, stragan | master | **W** | Unity ma tylko sklep nasion. Przenieść stragan i rynek. |
| `docs/plan-25d/ekonomia.md`, `ekonomia-7dni.md`; `E5.2-ECON` (#641), `ECON-SCEN` (#694, niescalony) | master / PR | **Ś** | Wejście do strojenia balansu. |

## 3. Animacje i VFX
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `docs/plan-25d/animacje-dotyku.md` (16 KB): specyfikacja animacji dotyku (czasy, easing, squash) | master | **W** | Gotowa specyfikacja tweenów. Przełożyć na DOTween / własny animator (`CozyProceduralAnimator`). |
| `src/ui/garden/uiMotion.js`, `harvestFlight.js`, `render/garden/celebration.js`, `waterVisuals.js` | master | **W** | Gotowe parametry: lot plonu do HUD, celebracja, pył i krople. Przenieść wartości. |
| `src/world/garden/flowerMotion.js`, `wind.js`, `flowerGrowth.js`: kołysanie i wiatr roślin | master | **Ś** | Wziąć parametry do `PaintedPlant.shader` (vertex sway). |
| `anchor.json` sprite'ów (994 pliki w public/assets): pivoty i przeguby | master | **W** | Unity używa ich już dla królika. Dla kury i owcy (`w7-an-1`) oraz nowych roślin też je importować. |
| Testy `sprite25-juice`, `sprite25-tap-feedback`, `sprite25-animal-reactions`, `ui-motion`, `action-dust` | master | **Ś** | Wartości oczekiwane (czasy, amplitudy) jako kryteria akceptacji w Unity. |
| Miękki pył akcji R01 (`fix/e34-particles` #669, niescalony; `cursor/e34-r01-akcje` #645, scalony 11.10) | PR | **Ś** | Wzór dla `GardenActionMotes.shader`. |
| Sprite'y pogody `sprites/weather` | master | **W** | Już ujęte w `brakujace-assety.md`. |

## 4. Shadery i efekty
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `tintMaskMaterial.js` + maski `.mask`/`.rgba` (762 pliki): przebarwianie wariantów | master | **W** | Jeden shader tint-mask w Unity zamiast setek wariantów PNG. Pliki `.rgba` przekonwertować na PNG. |
| `nightGlow.js`, `ambience.js`: noc, poświata okien, cykl dnia | master | **Ś** | Wzór na 2D Lights / color grading. |
| `render25-ink` (test): kontur i „tusz” | master | **N** | Tylko jako odniesienie do stylu. |

## 5. Dokumenty projektowe: mechaniki niezaimplementowane w Unity
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `01_Design/Garden-Pivot.md`: Atlas Roślin, pielęgnacja „Pou”, szklarnia, gleby, krzyżowanie | master (1.10) | **W** | Kanon mechanik. W JS jest to już zrobione (`soils`, `hybridization`, `greenhouse`, `care`), w Unity brak. |
| `01_Design/Plan-Kadr-jak-R01.md`, `Jakosc-Top1-Przewodnik.md` | master (7.10) | **W** | Kryteria wyglądu kadru. Do promptu planera. |
| `docs/plan-25d/wydarzenia.md` + `src/core/garden/events.js`, `festyn.js`, `seasons.js`, `crises.js`, `threats.js` | master | **W** | Wydarzenia tygodniowe, festyn, pory roku, kryzysy (susza, przymrozek). Brak w Unity. |
| `weather.js` + `weatherEngine.js` + `forecast.js` + `weatherClient.js`: prawdziwa pogoda | master | **W** | Logika oparta na mm/h, temperaturze i wietrze. Unity ma tylko przycisk „Deszcz”. Przenieść i zastąpić klienta HTTP. |
| `ads.js`, `adProvider.js`, `interstitialPolicy.js`, `entitlements.js`, `storekit.js`, `docs/world/W4-ADS`, PR #689 (mapa placementów), #727 (presja reklam, otwarty) | master/PR | **Ś** | Gotowe zasady monetyzacji. Czekają na decyzję o reklamach pełnoekranowych i Kole Fortuny. |
| Retencja: `dailyLeaves`, `dailySurprise`, `reminders`, `returnInvitation` (`feat/prog-return-3` #716, niescalony), `post-tut-hints` (#701, niescalony) | master/PR | **Ś** | Pętla powrotu. Przenieść po rdzeniu. |
| `docs/world/*` (B1-ORDERS, B6-GAZETKA, B8-HELPER, B9-FESTYN, H1-UNLOCKPACE, W2-LOOT, W3-EPOCHS, W5-DAILY, W8-APIARY…) | master (scalone przez INT-6xx, 11.10) | **Ś** | Każdy README to gotowa specyfikacja funkcji. |
| `01_Design/Economy.md`, `Prestige-and-Monetization.md`, `Events-and-Raids.md` | master (1.10) | **N** | Częściowo dotyczą starej gry RTS. Pominąć. |

## 6. Logika JS jeszcze nieprzeniesiona (src/core/garden: 98 modułów, Unity: ok. 60 skryptów Garden*)
W Unity są już: uprawa (podstawowa), sklep nasion, bukiety, zamówienia sąsiadów, rozbudowa, zapis, kronika, dziennik i postacie.
Brakuje w Unity, a działa i jest przetestowane w JS:
- **W:** pełny `plants.js` (zegar offline, epizody, jakość i kolor, „podlej suche”, odsączanie z ratunkiem), `water.js`, `soils.js`, `care.js`, `bulkCare.js`, `progression.js`, `quests.js`/`goals.js`, `kitchen.js`/`cellar.js`, `stall.js`/`market.js`, `weatherEngine.js`, `seasons.js`, `onboarding.js`, `album.js`/`journal.js` (kolekcje), `greenhouse.js`, `house.js` + `renovation.js` (personalizacja domu, pasuje do warstw z `brakujace-assety.md`).
- **Ś:** `animals.js`, `apiary.js`, `orchard.js`, `pollinators.js`, `visitors.js`, `decorCollections.js`, `rareFinds.js`, `exhibitions.js`, `hybridization.js`, `compost.js`, `rainBarrel.js` (+ `w7-gf-rainbarrel` #677), `helper.js` (Marek), `tripTicket.js`/`tripAlbum.js`/`villageMap.js`/`walk.js` (wyprawy i mapa), `riddles.js`/`minigames.js`, `festyn.js`, `stallNews.js`.
- **N:** `cases.js`, `cryptoUtils.js`, `analytics.js`, `webview.js` (specyficzne dla web/PWA).
- **Gałęzie niescalone z ciekawą logiką:** `feat/halina-pamieta` (#699, obietnica Haliny wraca po wczytaniu gry, Ś), `feat/moj-ogrod-pilot` (#696, personalizacja, Ś), `feat/prog-gil-5` (#726 otwarty, wyjaśnienia przy pierwszym użyciu, Ś), `feat/prog-hud-1` (#707, jeden poboczny projekt w HUD, Ś), `w7-driver-1` (83 commity, 69 plików, stan nieznany, N/do weryfikacji).

Działanie: port moduł po module jako czyste klasy C# z testami EditMode. Testy JS z `tests/garden-*.test.js` (ok. 120 plików) są gotową specyfikacją przypadków.

## 7. Testy i checklisty QA
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `tests/garden-*.test.js`, `sprite25-*.test.js` (ok. 200 plików) | master | **W** | Przepisać kluczowe przypadki na Unity Test Framework (zachowanie 1:1). |
| `tests/e2e/first-hour.mjs`, `onboarding.mjs`, `save-matrix.mjs` + `fixtures/save-matrix/*.json` | master; #717 (niescalony) | **W** | Scenariusze PlayMode. Fixtury zapisu do testów migracji. |
| `docs/qa/*`, `docs/qa-overhaul-2026-09-21`, `E4.4-PLAYTEST` (#674), `A11Y-AUDIT` (#729 otwarty), `COPY-PL-AUDIT` (#724 otwarty), `IPHONE-CHECK` (#705) | master/PR | **Ś** | Checklisty do bramki PR w Unity: dostępność, polskie teksty, test na iPhonie. |
| `tests/visual/baselines/golden-garden-v1-384x688@2x.png` + fixture | master | **Ś** | Wzorzec kadru do porównań zrzutów. |

## 8. Obrazy referencyjne
| Co | Źródło | Wartość | Działanie |
|---|---|---|---|
| `docs/references/garden-storybook-2026-10-06/originals/R01–R07` | master (6.10) | **W** | Część jest już w `inv/ArtDirection/References`. Sprawdzić, czy są wszystkie 7 (np. R05 memories/walk/animals/workshop). |
| `docs/review-5kadr` (#700), `FRAME-PILOT/-2` (#697/#718, niescalone): pary kadrów master/pilot vs R01/R04 | PR | **Ś** | Materiał porównawczy do przeglądu wyglądu. |
| `public/assets/narrative/*` (herbarium, old-rose, seed-box, neighbors) | master | **Ś** | Ilustracje do dziennika i listów. |

---

## Top 10
1. **Pełna logika uprawy z `plants.js`/`water.js`/`soils.js`/`care.js`** (master). Backend `GardenCultivationRules.cs` jest gotowy, ale niepodpięty. Dokończyć.
2. **Dane z `content.js`** (gatunki, ceny, czasy, rosa, kolory, szklarnia): eksporter JSON → ScriptableObject.
3. **Progresja: 30 poziomów + odblokowania** (`progression.js`, `levelUnlocks.js`, INT-631 #663).
4. **Tutorial i pierwszy dzień** (`onboarding.js`, `firstDay.js` + scenariusz E2E `first-hour.mjs`).
5. **Audio: brakujące 15 z 19 plików** (13 sfx + 6 dotyku) + mapowanie z `sfx.js` + lista z PR #713.
6. **Prawdziwa pogoda** (`weatherEngine.js`, `forecast.js`, `seasons.js`, `crises.js`) + sprite'y pogody.
7. **Specyfikacja animacji dotyku i ruchu** (`animacje-dotyku.md`, `uiMotion.js`, `harvestFlight.js`, `celebration.js`, `wind.js`).
8. **Shader tint-mask + 762 maski** w miejsce setek wariantów kolorystycznych.
9. **Przetwórstwo i handel** (`kitchen.js`, `cellar.js`, `stall.js`, `market.js`) oraz zadania, cele i „Co dalej” (`quests.js`, `goals.js`, `nextList.js`).
10. **Testy JS + E2E + fixtury zapisu** jako specyfikacja testów Unity (UTF EditMode/PlayMode).

## Liczby
- **Moduły logiki:** 98 w `src/core/garden` + 24 w `src/game/garden`. Do przeniesienia ok. 30 o wartości W i ok. 25 o wartości Ś.
- **Audio:** 19 plików w repo, 4 w Unity, czyli 15 brakuje.
- **Testy:** ok. 200 plików testów jednostkowych + 13 scenariuszy E2E + 2 fixtury zapisu.
- **Dokumenty:** 13 w `01_Design`/`02_Architecture`, 8 w `docs/plan-25d`, 19 README w `docs/world`.
- **Gałęzie:** 411 z niescalonymi zmianami. Większość to gałęzie `slice/*` i `w7-*` zastąpione przez INT-6xx. Realnie wartościowe niescalone PR-y: #696, #699, #701, #707, #713, #714, #716, #717, #726, #727, #729.
- **W dokumencie:** 50 pozycji w 8 kategoriach.

Uwaga: nie czytałem treści każdego modułu i każdej gałęzi. Oceny opierają się na nazwach, rozmiarach, opisach PR i dokumentach porównawczych z `inv/Docs` (cultivation-source-parity, progression-source-inventory). `w7-driver-1` i gałęzie `slice/*` wymagają osobnego przeglądu, jeśli będą potrzebne.
