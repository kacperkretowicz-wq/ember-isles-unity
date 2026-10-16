# T52 — uporządkowany układ ogrodu

**WYMAGA AKCEPTACJI WLASCICIELA.** 14.10.2026, Codex 1, jedyny operator Unity 6000.6.5f1 / PID 17636. Gałąź `codex/t52-uklad-ogrodu` od `origin/main` a263ebd. 0 kredytów, 0 pakietów, bez merge/push main.

![Przed — Game view](before.png)
![Po — Game view](after.png)

## Co zmieniono

- Sześć oryginalnych rabat w równym układzie **3×2**. Środki ziemi: X −1.55 / −0.15 / 1.25, Y 1.20 / −0.05. Odstęp X 1.40, Y 1.25. W każdej rabacie pozostaje sześć zaakceptowanych kwiatów; te same sprite’y, GUID, pivot i PPU.
- Domek na górze po lewej, studnia przy nim; stół i krzesło w osobnej strefie wypoczynku po prawej. Basia przy stole; Halina i Zdzisław przy wejściu. Zachowano ich rigi, animacje i powiązania stołu z bukietami.
- Istniejąca dwuwarstwowa ścieżka prowadzi od furtki do domku; nowa odnoga przechodzi między rzędami rabat do strefy stołu. Płot znajduje się poniżej upraw i nie przecina tulipanów. Krzewy i drzewa przesunięto na obrzeża. Cienie kontaktowe i Y-sort dopasowano do nowych położeń.
- **20 propsów zachowano w nieaktywnym `_Odlozone`**: 12 nadmiarowych krzewów, 6 powielonych drzew, 2 zbędne przęsła. Zachowane obiekty, komponenty, sprite’y i ich pierwotne położenia w świecie. Niczego ze sceny nie usunięto. Pełna lista z ID i przyczyną: `changes.json` / `verification.json`.

## Skala i odstępstwa

| Kategoria | Jednolita localScale korzenia | PPU grafik |
|---|---:|---:|
| Rabaty | 0.51966685 | 100 |
| Kwiaty | 0.81568635 (36/36) | 100 |
| Meble: stół, krzesło | 1.6 | 100 |
| Budynki: domek, studnia | 0.49 | 100 |
| Dekoracje: aktywne drzewa, krzewy, latarnia, furtka, przęsła | 1.0 | 100 |

Wspólny parent świata zachowuje dotychczasową skalę; nie zmieniono jego pivotu, PPU ani parentów chronionych obiektów. Złożone warstwy domu/stołu i rigi zachowują wewnętrzne proporcje oryginału. Rozmiar bitmap różnych gatunków jest różny (np. słonecznik), więc jedna skala nie oznacza identycznej wysokości wszystkich roślin.

Odstępstwa przed: stół/krzesło 1.69645/1.44198; kwiaty 0.815686/0.814815; krzewy 1.627907, drzewa 1.655074, latarnia 0.922164, furtka 1.627907; domek/studnia 0.88/0.765306. Szczegółowe stare/nowe wartości: `dry-run.json`, `changes.json`, `frame-refinement.json`.

Jawne wyjątki poza kategoriami propsów: tło trawy `grass-a.png` i efekt `LanternGlow.png` pozostają przy 61.42857 PPU; NPC mają istniejące proporcje rigów. Nie dokonano masowej normalizacji importów ani przemalowania oryginałów. Baseline potwierdza brak zmian importerów chronionego katalogu.

## Dowody i ochrona T02

Scena `Assets/Scenes/MojOgrodekSprite.unity` została zapisana przez Editor API, odpowiednik Ctrl+S. Otwarty Editor pozostaje na tej scenie z nowym układem. Te same **43 chronione GlobalObjectId**, sześć rabat, 36 kwiatów i stół; importer metadata bez zmian. `scene-integrity.json` potwierdza zachowanie wszystkich **4798 wcześniejszych ID serializacji**, 0 usuniętych; 5 nowych ID to kontener `_Odlozone` i GameObject/Transform/LineRenderer nowej ścieżki.

Właściciel jawnie dopuścił zmianę transformów chronionego ogrodu. Dlatego zaktualizowano `Assets/AgentScripts/ProtectedGarden/protected-objects.json`; jego `ownerAcceptance` pozostaje PENDING T52. Poprzedni manifest: `t02-baseline-before.json`. Nie nadpisano historycznych obrazów T02. Legacy `SceneAutoFixer.Apply` nadal zablokowany.

Oba zrzuty to **rzeczywisty Game view, 1000×1000**, aspect=1, ortho=3.41216683, środek X=0.421687126 / Y=0.9533072 — ten sam kadr co authored-before T02. Pierwszy zrzut wykonano przed zmianami; końcową wersję przed odtworzono z dokładnej kopii zapisanej sceny, aby poprawić aspekt Game view aktywnej grupy Android. Tymczasową scenę i meta zabezpieczono przed usunięciem. Nie zmieniono platformy builda ani nie zapisano obiektów Play Mode do sceny.

## Pozostałości T04

Dziewczynka jest wciąż widoczna w odziedziczonej scenie, zgodnie z zakresem „tylko wypisz, pozostaw do T04”. To **nie jest akceptacja postaci w grze**. `Dziewczynka · referencja Garderoby`, `CozyPlayerWork`, jej Animator/SpriteSkin/warstwy, ToolSocket/konewka i cień pozostają do T04. Jej GameObject i transform są bajtowo niezmienione (`scene-integrity.json`); szczegółowe komponenty/assety w `verification.json`. T03/T04 są osobnymi PR-ami; T52 ich nie zastępuje.

## Walidacja i cofnięcie

Wyniki testów i kompilacji zapisujemy w `editmode-tests.json`, `playmode-tests.json` i `compilation.json`. Odbiór obrazu przez właściciela oraz urządzenie są osobnymi bramkami. CI nie pomija testów; zachowuje swap runnera po potwierdzonych Killed/137 w T49.

Kopia sceny/meta: `Library/T52/Backup`; oryginał także w `origin/main` a263ebd. Bezpieczne cofnięcie: osobna gałąź przywracająca scenę i manifest razem z tej samej wersji; `_Odlozone` zachowuje propsy w obecnym pliku. Nie cofać wyłącznie manifestu ani nie uruchamiać starego auto-fix. Pomocnicze `AgentScripts/T52*.cs` nie należą do PR.
Końcowe lokalne wyniki: **EditMode 19/19 PASS** (T01/T02/T06/T49-logika/T52), **PlayMode smoke 1/1 PASS** na izolowanym profilu, compilationFailed=false. Render w Editorze, bez odbioru fizycznego urządzenia. Pełny normalny profil gracza nie był przedmiotem odbioru.
