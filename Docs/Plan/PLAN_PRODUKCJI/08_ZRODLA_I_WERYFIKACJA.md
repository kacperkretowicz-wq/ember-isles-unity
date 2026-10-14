# Źródła, zakres odczytu i ograniczenia

Data opracowania: 14.10.2026, Europe/Warsaw. Dokumentacja nie zawiera fikcyjnych przypisów `[cite: 1]` itp. z wejściowych promptów: te znaczniki nie miały dostarczonej bibliografii, więc nie potraktowano ich jako dowodu.

## Materiały właściciela

- `../ZRODLO_prompt_dla_Astry.md` (dawniej `Prompt dla codexa.md`; nieaktualne źródło planowania): przeczytany w całości; najnowsze dopiski w wierszach 276–286 mają pierwszeństwo. Spis D urywa się na początku rozdziału 4; nie ma sekcji E7; `koncepcja-gry.md` dostarczono później i uwzględniono w Aktualizacji 14.10.
- `../koncepcja-gry.md`: nowy pełny materiał, przeczytany przy Aktualizacji 14.10: tęcza 20–40 min, nawóz i paczki 5/15/40, Karnet, Klub, style, powiadomienia maks. 2/dzień.
- `../gemini-code-1791970852681.md`: uzupełniający prompt techniczno-artystyczny; część o awatarze została uchylona dopiskiem.
- `../brakujace-assety.md`: lista kandydatów do importu i branchy; nie jest bieżącym testem dostępności ani licencji.
- `../przydatne-z-repo.md`: mapa logiki, audio, QA i źródeł; część informacji o brakach Unity jest starsza niż odczytany kod.
- Wszystkie 5 referencji i 5 plansz assetów: obejrzane. PNG plansz mają color type 2 / RGB i nie zawierają przezroczystości.

Hashe i rozmiary 15 oryginalnych plików (dodano wyłącznie nową koncepcję do poprzedniego rejestru) są w `dane/materialy-wejsciowe.csv`. Pakiet planu nie modyfikuje tych wejść.

## Potwierdzone pliki projektu

Root: `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity`.

| Źródło | Co ustalono |
|---|---|
| Git root/branch/HEAD/status/remote | Właściwy checkout Unity, 390 wpisów zmian, ef6423f30a4da3eac452cb7135572af9141052c2 |
| ProjectVersion/manifest/GraphicsSettings/QualitySettings/ProjectSettings | Unity 6000.6.5f1, Built-in, legacy Input, rzeczywiście zainstalowane pakiety |
| EditorBuildSettings | Jedna włączona scena MojOgrodekSprite |
| NativeGarden/CozyPlayerWork | Podlewanie zależne od ruchu postaci, commit ekonomii w NativeGarden |
| GardenSaveRepository/GardenCultivationClock | schema 5, tmp/backup, walidacja QA, OnApplicationPause istnieje |
| GardenSpeciesCatalog/GardenProgressionRules/Expansion | Istniejąca architektura danych, progresja, cena par rabat |
| SceneAutoFixer | Brak wystarczającej ochrony: pętla masowego skalowania rabat |
| AGENTS/UNITY_RULES | Identyczne stare instrukcje z awatarem i buźkami; konflikt z aktualizacją |
| Handoff continuation/cozy-goal-stage-1/Cozy-CHECKPOINT | Historia prac, rig, stare wyniki Editor, historyczna dokumentacja produkcji; obowiązujące saldo planu od właściciela: 997 kredytów |
| Assets/ImportedEmber i Art | 524 PNG; 83 C# pod Assets; 27 animacji / 11 controllerów |

Wyniki raportów wcześniejszych sesji wyraźnie opisano jako historyczne. Nie uruchomiono ponownie gry, testów Unity, buildów, połączenia CLI ani nowych generacji. Otwarty proces Editor potwierdza projekt, nie stan niezapisanych obiektów w pamięci.

Bank `source-snapshot/ember-isles/src/core/garden`: wyeksportowano rzeczywiste stałe PLANTS/WISDOM_LEVELS/EPOCHS/SEASONS/LAND_LEVELS/HOUSE_LEVELS/GREENHOUSE/GREENHOUSE_LEVELS/MINIGAMES/AD_CONFIG i parametry czasu. Skrypt ocenia ograniczone wyrażenia danych, nie uruchamia gry ani całych modułów. Hashe każdego czytanego źródła są w `katalog-zrodlowy.json`. `porownanie-katalogow.json` podaje zakres sprawdzenia C#↔JS; nie przypisuje mu wyniku pełnych testów portu.

## Oficjalne źródła zewnętrzne sprawdzone podczas planowania

| Źródło | Wniosek użyty w planie | Co nadal sprawdzić przed wydaniem |
|---|---|---|
| [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/) | Mechanizm przywracania odtwarzalnych zakupów; własność cyfrowych produktów i wymogi prywatności. Wyłączenie płatnej losowości jest także własną decyzją projektu | Aktualne reguły dla wybranego rynku, typów produktów i konkretnego SDK |
| [Apple account deletion](https://developer.apple.com/support/offering-account-deletion-in-your-app/) | Aplikacja tworząca konta musi umożliwić rozpoczęcie ich usuwania | Zakres danych, dostawcy i poprawność procesu dla wybranej tożsamości |
| [Google account deletion](https://support.google.com/googleplay/android-developer/answer/13327111) | Dla aplikacji objętej wymogiem potrzebna jest również dostępna ścieżka internetowa; dane usunąć zgodnie z zakresem i uzasadnioną retencją | Data Safety i zgodność faktycznego backendu |
| [Google UMP dla Unity](https://developers.google.com/admob/unity/privacy) | Update statusu, wymagane formularze, CanRequestAds oraz możliwość zmiany wyborów | Aktualna wersja SDK i zachowanie regionów/zgód na urządzeniu |
| [Apple privacy/tracking](https://developer.apple.com/app-store/user-privacy-and-data-use/) | ATT odnosi się do trackingu; nie stanowi automatycznego ekranu dla każdej gry | Czy wybrane SDK faktycznie trackuje i jakie dane zbiera |
| [Open-Meteo pricing](https://open-meteo.com/en/pricing) | Publiczne darmowe API jest opisane jako niekomercyjne; komercyjny dostęp wymaga odpowiednich warunków. Cache nie usuwa tego warunku | Licencja/plan przed monetyzowanym użyciem; koszt i aktualne limity |
| [Unity targetFrameRate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-targetFrameRate.html) | Docelowy FPS i rzeczywiste odświeżanie to różne rzeczy | Profilowanie właściwej wersji 6000.6 i telefonu |

Źródła zewnętrzne podpierają tylko wymienione wnioski. Nie znaleziono podstawy, by nazwać `Pre-generated AI Asset Provenance Manifest` uniwersalnym konkretnym obowiązkiem obu sklepów; w tym planie jest wewnętrznym wymogiem jakości i pochodzenia. Nie określano „zgodności z RODO” na podstawie samego istnienia przycisku — finalne dokumenty muszą odpowiadać faktycznemu przetwarzaniu.

## Niepotwierdzone i świadomie niewykonane

- Saldo 997 jest wskazaniem właściciela, bez nowego odpytywania konta; konta/limity chmury i dostępność nazw modeli we wszystkich posiadanych usługach.
- Bieżące statusy GitHub PR/gałęzi wymienionych w raportach; żadnego fetch/merge/push w ramach planowania.
- Pełny stan sceny w pamięci Editor i nowe testy PlayMode; nie zmieniano normalnego profilu.
- Prawa do wszystkich obrazów i dźwięków, kompletność wszystkich faz 66 gatunków, pełna integracja zakupu szklarni w Unity.
- Wyniki ekonomii kompletnej gry. Wykonano tylko jawnie uproszczony model opisany w r.3 i skrypcie tabel.
- Fizyczny telefon, audio, podpis iOS, TestFlight, Google Play oraz publikacja.

Każdy z tych punktów ma zadanie wykonawcze albo otwartą decyzję. Nie jest powodem do ponownego budowania gotowych systemów lub generowania całej grafiki.

Aktualizacja 14.10 nie wykonuje jeszcze importu, shaderów ani testów gry. Przeczytano 5 dokumentów wejściowych i zmieniono punktowo plan. Sprawdzono na dysku przykładowe ścieżki pominiętych grup (a2-04, a5-02ar2, w7-cr-*, art-composition, art-scale, house-l2-default) oraz src/core/garden/plural.js i src/world/garden/tintMaskMaterial.js. Zachowano pierwotny stan-odczytu.json; dodatkowy punkt hashy stan-odczytu-aktualizacja-14-10.json służy tylko sprawdzeniu braku zmian gry podczas tej edycji.
