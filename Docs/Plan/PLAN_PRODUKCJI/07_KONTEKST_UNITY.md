# Aktualny kontekst projektu Unity

Odczyt poprzedniej sesji planowania 14.10.2026; Aktualizacja 14.10 zmienia wymagania i przydziały, bez wchodzenia w Play Mode, budowania i zmieniania zasobów. Dokument spełnia rolę `UnityProjectContext.md` w pakiecie planistycznym; nie tworzy konkurencyjnej kopii dokumentacji w aktywnej grze.

## Potwierdzone środowisko

| Obszar | Wynik i dowód |
|---|---|
| Projekt | `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity` |
| Git | `https://github.com/kacperkretowicz-wq/ember-isles.git`, branch `unity/port-2026-10-13`, HEAD `ef6423f30a4da3eac452cb7135572af9141052c2`; 390 wpisów dirty podczas odczytu, w tym pliki nieśledzone |
| Silnik | `ProjectSettings/ProjectVersion.txt`: 6000.6.5f1, rewizja 3ff58d469c8a |
| Renderowanie | Built-in; `GraphicsSettings.asset` i wszystkie wpisy QualitySettings mają pipeline fileID 0; manifest bez URP |
| Wejście | Legacy Input (`activeInputHandler: 0`), uGUI 2.6.0; brak zainstalowanego pakietu Input System w manifest |
| Scena builda | Jedyna włączona: `Assets/Scenes/MojOgrodekSprite.unity` |
| Animacja i narzędzia | 2D Animation 16.0.1, Timeline 6.6.0, AI Assistant 2.20.0-pre.2, Pipeline 0.8.0-exp.1 |
| IAP i testy | purchasing 5.4.4, test-framework 1.8.0. Instalacja pakietu nie dowodzi gotowej integracji sklepów ani działających testów |
| Struktura assemblies | Brak własnych `.asmdef` pod Assets w odczycie; konwencjonalne assemblies Unity, Editor wydzielony katalogiem |
| Stan zasobów | 83 C#, 524 PNG w ImportedEmber/Art, 27 animacji, 11 controllerów, 4 MP3; szczegóły `dane/stan-odczytu.json` |
| Proces | Otwarty Editor na wskazanej ścieżce; odczyt procesu nie dowodzi aktualnej zawartości niezapisanej sceny |

## Architektura i pliki

`NativeGarden` koordynuje stan, UI i akcje sceny. Czystsze reguły wydzielono do `GardenCultivationRules`, `GardenCultivationClock`, `GardenProgressionRules` i `GardenCropInventory`. `GardenSpeciesCatalog` jest ScriptableObject. `GardenSaveRepository` odpowiada za osobny zapis Unity i QA. Klasy są zwykle bez namespace, z polami serializowanymi Unity i zdarzeniami; coroutine obsługują animacje. Nie należy mechanicznie przepisywać całej architektury.

| Ścieżka względem Unity | Rola |
|---|---|
| `Assets/Scripts/` | Runtime, reguły, prezentacja i obecne klasy `*Evidence` |
| `Assets/Editor/` | Importery, rig, audyt, atlasowanie, narzędzia sceny |
| `AgentScripts/` | Wywoływane przez narzędzia instalatory i odczyty; nie alternatywny runtime |
| `Assets/Data/GardenRulesSource.json` | 66 reguł upraw, commit źródłowy i SHA256 |
| `Assets/ImportedEmber/` | Przeniesione grafiki i dane |
| `Assets/Art/Cozy*` | Nowsze wycinki referencji, warstwy i kandydaci |
| `Docs/Evidence/`, `Docs/Handoff/` | Historyczne wyniki, nie bieżący PASS |
| `ArtDirection/References/` | Te same 5 ilustracji co w folderze właściciela |
| `source-snapshot/ember-isles/` | Zamrożony bank reguł, grafik i testów webowych |

## Konkretne rozbieżności wymagające pracy

- `NativeGarden.cs:214` czeka na `CozyPlayerWork.Water`, a brak ścieżki przerywa podlewanie. To koliduje z najnowszą decyzją o braku awatara. Stan wody i plonu ma być zatwierdzany bez zależności od animacji postaci.
- `SceneAutoFixer.cs` ma pętlę skalującą wszystkie rabaty oraz korekty stołu. Deklarowana ochrona w prompcie nie jest wystarczającą ochroną w kodzie. Wymaga zabezpieczenia przed kolejnym uruchomieniem.
- `AGENTS.md` i `UNITY_RULES.md` są identyczne i nadal żądają buziek, awatara, czterech faz i generacji. Najnowsze instrukcje właściciela mają pierwszeństwo; T01 porządkuje te pliki, zachowując historię.
- `GardenCultivationClock.SaveSchema` wynosi 5. `GardenSaveRepository` już ma `.tmp`, `File.Replace`/`Move`, kopię `.bak` i odrzucanie przyszłej wersji. Plan rozszerza walidację, nie buduje drugiego repozytorium zapisów.
- `NativeGarden.OnApplicationPause` już zapisuje; nie znaleziono w odczytanym pliku `OnApplicationFocus`. Obecny settle przed zapisem trzeba profilować, żeby nie wydłużał pauzy.
- Checkpoint opisuje dawną integrację awatara i krople z twarzami. T04 usuwa pozostałości wycofanej postaci z produkcji/builda, T05 usuwa twarze; stan zapisany w checkpointcie nie jest nową decyzją obsady.
- Eksport starego `progression-source-inventory` zawiera znaki zastępcze w końcowych polskich tytułach. Tabele planu wyciągnięto z poprawnego `progression.js`, nie skopiowano uszkodzonych tekstów.

## Testowanie i narzędzia

W projekcie istnieją własne klasy Evidence i raporty Play Mode. Handoff podaje 1476 porównań reguł i 1293 sprawdzenia pracowni 390×844, lecz nie przeprowadzono ich ponownie w tym zadaniu. Pełny końcowy 540×960, fizyczny dotyk i telefoniczne audio pozostają do sprawdzenia. Obecne `.asmdef` nie potwierdzają rozdzielonych zestawów UTF; plan wymaga ustalenia rzeczywistego runnera przed poleceniem CI.

Unity CLI znajduje się w PATH, manifest zawiera Pipeline. W bieżącej sesji nie było bezpośrednich narzędzi Unity MCP; połączenia CLI nie uruchamiano do kontroli sceny. Status bridge, tryb Play i uprawnienia wykonania skryptów: do sprawdzenia przez wykonawcę. Nie instalować innego MCP tylko dlatego, że nie pojawił się na liście tej sesji.

## Granice pewności

Projekt jest aktywny i ma niezatwierdzone zmiany. Stan na dysku to punkt odczytu, nie zamrożony build. Normalnego profilu nie odczytywano i nie zmieniano. Obowiązujące saldo planu od właściciela: 997 kredytów; konta nie odpytano. Nie potwierdzono fizycznego urządzenia, licencji wszystkich zasobów, uprawnień chmury ani aktualnych statusów PR. Materiały innych agentów mogą zawierać nowsze zmiany; T01 zawsze porównuje je ponownie.

Aktualizacja 14.10 — kierunek wykonawczy: T06 masowo importuje cały zatwierdzony katalog do Inbox narzędziem „Ogrodek AI”, T49 maski/shader, T50 UTF, T51 PL. Codex 1 jest jedynym operatorem Editor, Grok Build (zapas: Cursor) portuje logikę, Gemini ocenia film, Grok Bot kolejkuje i scala nowe PR-y. Numerów i katalogów istniejących klas nie zmieniono.
