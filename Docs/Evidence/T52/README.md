# T52 v2 — runda 2, 15.10.2026

**WYMAGA AKCEPTACJI WŁAŚCICIELA.** Codex 2 przejął rolę jedynego operatora Unity PID 37020. Start `9b51b5f`; zwykły merge `origin/main` `d831443` → `0e5a403`. Jedyny konflikt: STAN, zachowano main + wpis T52. Przygotowanie i przywrócenie scen przez AgentAutomation, bez fokusu/Play w żywym projekcie. Nie scalono PR #12. Koszt: 0 kredytów, 0 pakietów.

![Po zmianach obok 07](compare-07.png)

![Pusty podgląd obok 07](compare-07-empty.png)

## Wynik rundy 2

- Dok: **Sklep / Spiżarnia / Urządź / Okolica / Album**, pięć istniejących ikon `Assets/ImportedEmber/nav-{shop,pack,tools,neighbors,album}.png`. Sklep, Spiżarnia i Okolica otwierają istniejące okna. Urządź i Album mają jawne komunikaty o przyszłej zawartości T26/T28; ta karta nie implementuje katalogów tych kart. Górna Kronika nadal dostępna.
- Panel rośliny/Podlej/Zbierz domyślnie zamknięty. Otwiera go dotknięcie rabaty, zamyka dotknięcie tła lub wejście z docka. Ukryte kontrolki nie przechwytują dotyku.
- Królik i motyl zachowane w nieaktywnym `_Odlozone`, bez usuwania. Deszcz nie przywraca królika z archiwum ani nie ogłasza jego przyjścia. Walidator: 0 aktywnych zwierząt.
- Krzesło: wysokość **0,98u** zamiast 0,58u; siedzisko ok. **1,062u**, kolana Basi ok. **1,154u**, różnica **0,092u**. Oryginał drewniany; brak białego krzesła pozostaje jawny.
- Halina na kamiennej ścieżce przy ganku, przed niskim płotkiem, cała sylwetka widoczna. Zdzisław nadal przy lewej krawędzi rabat, z miękkim cieniem kontaktowym (alfa 0,28). Cienie mają podgląd w Edit Mode i prosty shader koloru wierzchołków; żadnych nowych bitmap.
- Safe Area rozciąga się do ekranu. Kamera zachowuje szerokość świata 6u w obu proporcjach; na ekranie z górnym wycięciem odsuwa świat od HUD. Globalny CustomAxis (0,1,0) zapisany przez Editor API.

## Samokontrola A — cztery etapy

Camera.Render → RenderTexture → ReadPixels → EncodeToPNG, bez Play/fokusu. Obrazy obejrzane samodzielnie obok otwartych wzorców. Etapy obejmują robocze próbki/zbliżenie diagnostyczne, poprawki i ponowny render w ramach danego etapu; lokalne `Library/SelfCheck/iter1…4*.png` poza commitem. Poniżej także wykryte błędy, nie tylko końcowe oceny.

| Kryterium | 1 | 2 | 3 | 4, wynik końcowy |
|---|---|---|---|---|
| Dom/ganek w lewym górnym rogu | PASS 53,7% szerokości | PASS | PASS | PASS, cały w kadrze |
| 6 stykających się rabat, równy blok | PASS, 84,4% × ok.36,5% | PASS | PASS | PASS, błąd siatki 0,00201u |
| Stół/ławka/krzesło po prawej | PASS: krzesło 0,98u | PASS | PASS | PASS, siedzisko-kolana 0,092u |
| Halina cała na ścieżce | FAIL: dół styka się z różami | PASS po podniesieniu root z 0,86 do 1,35u | PASS | PASS, bez płotka na sylwetce |
| Zdzisław przy rabatach + cień | FAIL: cień w podglądzie niewidoczny | FAIL: odtwarzanie i sortowanie siatki | FAIL: za słaby/zasłonięty; diagnostyka kontaktu | PASS: miękki cień pod stopami, alfa 0,28 |
| Ciągłe płoty i kamienna ścieżka | PASS zamiennika jasnego płotu | PASS | PASS | PASS, przerwy bounds ≤0,02u |
| 2 ławki przy ramach, oszczędne łaty/kamienie | PASS | PASS | PASS | PASS |
| 5 podpisanych wejść docka | PASS w 540×960 | FAIL w 390: dock wisi 78px nad dołem | FAIL w próbkach: długa Spiżarnia zawija | PASS: stretch + jeden wiersz, oba formaty |
| HUD/dok poza domem i rabatami | PASS 540, panel zamknięty | FAIL układu Safe Area 390 | PASS po stretch; dopasowano wysokość docka | PASS 540×960 i 390×844, także matematyczna macierz top44/bottom34 |
| Zwierzęta/awatar | PASS: 0 aktywnych zwierząt, dziewczynka archived | PASS | PASS | PASS |
| Pusty start, ten sam kadr | — | PASS pustego podglądu; wykryto błąd odświeżenia po przywróceniu rendererów | FAIL próbki po powrocie: kwiaty za ziemią; reload naprawia | PASS: PNG pusty, potem reload z dysku, 36 kwiatów enabled |
| Oryginały bez twarzy i importerów bez zmian | PASS | PASS | PASS | PASS, 43 tożsamości + importy zgodne |
| Literalne proporcje pełnych płócien NPC/dom | EXCEPTION z rundy 1 | EXCEPTION | EXCEPTION | EXCEPTION, zakresy nadal niespełnione; patrz historyczne uzasadnienie poniżej |

W zakresie nowych punktów rundy 2 końcowa samokontrola PASS. **Nie oznacza to spełnienia literalnych proporcji pełnych kwadratowych płócien NPC/dom**: zachowano jawny wyjątek z rundy 1 (0,888 oraz 1,597 zamiast 1,2–1,4 i 2,5–3). Biały prosty płot i białe krzesło nie zostały odnalezione; istnieją kremowe furtki i drewniane krzesło. Kształty/originalne płótna nie były przerabiane.

## Walidacja B i dowody

`layout-validator-r2.json`: **42/42 PASS** na zapisanej scenie. Oprócz wcześniejszych kontroli: pięć etykiet, zamknięty panel kontekstowy, zero zwierząt, proporcja siedziska do kolan, aktywny cień Zdzisława oraz cztery warianty kamery/HUD: 540×960 i 390×844, pełny Safe Area i wycięcia top44/bottom34 px. Prostokąty UI pochodzą z zapisanych RectTransform, projekcja uwzględnia runtime width-fit i przesunięcie kamery pod Safe Area. To matematyczna kontrola bounds, nie test na fizycznym telefonie. Kontakty rabat/płotów zaostrzono do ≤0,02u; sąsiedztwo stołu do <0,3u. Literalny wyjątek skali jest raportowany oddzielnie, nigdy jako liczbowy PASS.

- `after.png`, `after-empty.png`: ten sam kadr kamery, 540×960, bez otwartego panelu pielęgnacji.
- `after-390.png`, `after-empty-390.png`: dodatkowe sprawdzenie 390×844.
- `compare-07.png`, `compare-07-empty.png`: render gry po lewej, oryginalny wzorzec 07 po prawej, bez retuszu gry.
- Pusty start to **wyłącznie tymczasowy podgląd**: wyłączono renderery 36 kwiatów na czas Camera.Render, bez zapisu stanu/assetów/profilu; po zrzucie ponownie otwarto produkcyjną scenę z dysku. Zapisaną scenę nadal chronią 6 rabat/36 kwiatów/stół. Nie przedstawiamy tego jako implementacji T13.
- Kopia przed rundą: `Library/T52/r2-backup`. Wszystkie wcześniejsze ID sceny muszą pozostać; raport serializacji dołączony po końcowej kontroli.

## Otwarte wzorce i przeczytane dokumenty

Otworzono wszystkie obrazy karty: `Docs/Plan/Referencje/T52/07-owner-ref.jpg`, `01-R01-halina-kronika-ogrodu.jpg`, `02-R04-panel2-halina-dom-rabaty.jpg`, `04-JS-threejs-ogrod-6-rabat.png`; także dokładny plik `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` i `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg` (tylko płot). Przeczytano T52 w 03_PLAN_WYKONAWCZY, decyzje D01–D28 + 15.10, instrukcje 04, biblię r.5/8/9.1/12.1, QA V01/V05/V07, historyczne `gemini-code-1791970852681.md`, `WZORCE_INDEX.md`, `layout-384x688.json` i `STYLE_BIBLE_v1.md`. Materiały z repo, bez kopii z pulpitu.

## Testy i publikacja

Nowe wyniki: **EditMode 29/29 PASS** (51,69 s), **PlayMode 3/3 PASS** (dokładny czas w playmode-r2.json); XML + JSON `editmode-r2.*`, `playmode-r2.*`. Uruchomiono przez `run-unity-batch.ps1`, wyłącznie `Library/T52/R2Validation` (detached `0e5a403` + jawna lista aktualnych źródeł). `test-source-r2.json`: hashe testowanych źródeł zgodne z kandydatem. Nowy test PlayMode sprawdza pięć rzeczywistych przycisków, panel domyślnie zamknięty → zaznaczenie → panel otwarty → dock → panel zamknięty oraz brak zwierząt po deszczu. Wcześniejszy test fade Kroniki i smoke 6/36 także PASS.

Library skopiowana robocopy z poprzedniej kopii T07. Pierwszy batch zakończył się przed testami: filtr `*lock*` błędnie pominął ColorBlock i UnlockReloadAssembliesTask; pełna kopia cache przywróciła pliki i dopiero kolejny run wykonał testy. Brak instalacji/edycji pakietów. Jednorazowy walidator planowania 34/36 wskazał historyczne hashe sprzed implementacji; jego uboczne raporty zabezpieczono w Library i odtworzono z HEAD, bez zmian Docs/Plan.

Normalny profil przed/po PlayMode: ten sam SHA256 `2fd0558dda47a4a7ede5811c0f3e36fc4a2e3c3964acf6c767370baa51968ca1`. Izolowane profile testów. Brak testów/Play/fokusu w żywym Editorze i brak dialog-alert.txt. Nie automatyzowano okien. Końcowo scena z dysku, Play=false, dirty=false, 6/36/43; 4902 poprzednie ID zachowane, +14 ID przycisku. Jedna końcowa ocena Gemini należy do koordynatora; Codex jej nie uruchamiał. Publikacja: jeden zwykły push, bez force/rebase/merge PR/etykiety playmode/restartu CI. Bieżący CI po pushu do odczytu.

---

## Historia: runda 1, przed nowymi decyzjami 11:12

Poniższy raport jest historyczny; stare wyniki i stary konflikt main nie opisują rundy 2.

# T52 v2 — runda poprawek 1

Kandydat do jednej końcowej oceny Gemini przez koordynatora i odbioru właściciela. Nie scalono. Codex 1, jedyny operator Unity 6000.6.5f1 PID 37020. Start a3e1f8a, gałąź codex/t52-uklad-ogrodu. 0 kredytów i pakietów.

![Wynik i główna referencja](compare-07.png)

## Wynik

Poprawiono istniejące v2 przez Editor API/Undo. Dom w całości w lewym górnym rogu (53,7% szerokości kadru), stykający się blok 3×2 zachowany (84,4% szerokości, ok.36,5% wysokości). Mniejsze meble przy prawej krawędzi, ławka za stołem, krzesło z prawej. Pięć niskich przęseł obejmuje całą tylną łamaną krawędź; drzewo za rabatami. Basia widoczna przy stole, Halina przy ganku/ciągłej kamiennej ścieżce, Zdzisław przy lewej krawędzi rabat. Dwie małe ławki stykają się z ramami. Na dolnym trawniku 2 łaty i 3 grupy kamieni, czwarta z tyłu. Kwiaty bez twarzy; dziewczynka nieaktywna.

Podczas pętli wykryto kolizję komunikatu z dachem: punktowa korekta istniejącego GardenHudFocus umieszcza status w górnym miejscu chipu Kroniki, który ustępuje na czas komunikatu. Dolny przycisk Kroniki pozostaje dostępny. Bez instalacji T10 od nowa i bez nowego UI.

## Samokontrola A — 4 iteracje

Camera.Render → RenderTexture 540×960 → ReadPixels → EncodeToPNG. Każdy PNG obejrzany względem 07/R04/JS. Iteracje lokalnie Library/SelfCheck/iter1…4.png, bez commita. after.png to dokładna kopia iter4.png, HUD i aktywny komunikat widoczne, bez retuszu.

| Punkt | Iteracja 1 | Iteracja 2 | Iteracja 3 | Iteracja 4, końcowa |
|---|---|---|---|---|
| 1. Kadr i dom | FAIL: HUD zakrywa dach, dół pod UI | PASS stałego kadru: dom cały, 53,7%; toast jeszcze do poprawy | PASS: komunikat w pasie HUD | PASS: dom i rabaty poza HUD |
| 2. Meble i sąsiedztwo | PASS: stół 44,3% wysokości rigu, mniejsza ławka/krzesło | PASS: zestaw przy prawym boku | PASS | PASS |
| 3. Jasny ciągły płot | FAIL: małe złote przęsła z przerwami | PASS zamiennika: kremowe zamknięte furtki w ciągu | FAIL techniczny: górny bounds pierwszego panelu w pasie HUD | PASS: ciąg obniżony o 0,16, 0 przerw bounds >0,03 |
| 4. Tył rabat i drzewo | PASS: 5 przęseł na obu tylnych bokach, drzewo pomiędzy | PASS: płotek podniesiony z rabatami o 0,55 | PASS | PASS |
| 5. Małe ławki | FAIL: dolna pod HUD | PASS: 2 ławki dotykają ram | PASS | PASS |
| 6. NPC / brak gracza | FAIL: głowa Haliny za gankiem; Basia i Zdzisław widoczni | FAIL: Halina nadal zasłonięta | FAIL: zapis sortowania nie odsunął sylwetki od ganku | PASS: Halina obniżona o 0,60 przy ścieżce, twarz widoczna; Basia przy stole, Zdzisław przy krawędzi; dziewczynka inactive |
| 7. Kamienna ścieżka | PASS: 6 stykających się kamiennych rombów | PASS: szerokość i położenie dopasowane do ganku | PASS | PASS |
| 8. Ziemia i kamienie | FAIL: dekoracje pod UI, ziemia przypominała mini-rabaty | PASS: 2 nieregularne łaty żwiru/maski krzewu, 3 dolne grupki kamieni + 1 tylna | PASS | PASS |
| 9. NPC / rig | PASS dokumentacji wyjątku dopuszczonego punktem 9; nadal poza literalnym zakresem | PASS wyjątku | PASS wyjątku | PASS wyjątku, nie liczbowego celu; wyjaśnienie niżej |
| HUD, także toast | FAIL: komunikat zasłania dach | FAIL: widoczny przez 3,8 s komunikat zakrywa dach | PASS: status zastępuje górną Kronikę, dolna dostępna | PASS: after pokazuje stan z komunikatem |

## Walidator B i lokalne testy

T52LayoutValidator: **32/32 PASS** na zapisanej scenie (layout-validator-r1.json). Sprawdza stykanie/równość siatki, proporcje kompozycji i mebli, sąsiedztwo stacji/NPC, ciągłość obu płotów i ścieżki, kontakt ławek, separację NPC, niezamierzone nachodzenie mebli, wszystkie aktywne authored bounds w kadrze i poza HUD. Zamierzony Y-sort kwiatów/rabat/rąk NPC nie jest kolizją brył; gleba ma ukośny obrys, prostokąty bounds są większe. Test EditMode wywołuje ten sam walidator.

EditMode **29/29 PASS**, 46,23 s (editmode-r1.json). PlayMode **2/2 PASS**, 6,47 s (playmode-r1.json): 6/36 i brak missing scripts, nowy test komunikatu oraz powrotu Kroniki po fade. Izolowane profile, poprzedni profil przywrócony. Sync PlayMode nie uruchamia testów przez HTTP; wykonano poprawnie async i odczytano test_status. Nie jest to odbiór telefonu/pełnej rozgrywki.

## Jawny wyjątek proporcji NPC

Punkt 9 zlecenia dopuszcza udokumentowanie ograniczenia rigu. Wysokość oryginalnych kwadratowych płócien rigów = 1,80 świata, szerokość gleby = 2,026; stosunek **0,888** zamiast 1,2–1,4 (wcześniej ok.0,67–0,68). Dom / pełne płótno NPC = **1,597**. Pełne przezroczyste płótno nie jest wysokością sylwetki. Nie zmieniano kości, proporcji części, pivotów ani PPU. Walidator jawnie raportuje **EXCEPTION** dla literalnych zakresów, nie liczbowy PASS.

Zakresy karty nie są jednocześnie wykonalne przy oryginalnym domu: pięć połówek rabaty w bloku >=80% kadru oznacza szerokość rabaty >=0,32 kadru. NPC >=1,2 rabaty oraz dom >=2,5 NPC wymagałyby domu >=0,96 szerokości kadru wysokości. Dom o szerokości <=0,60 kadru i oryginalnym stosunku szer./wys. ok.1,12 ma wysokość <=0,536 kadru. Zachowano oryginały i kompozycję 07; literalny cel pozostaje niespełniony do jawnej oceny.

## Assety i braki

Przeszukano Inbox (1063 PNG poza Masks) i Assets/Art (26 PNG) pod fence/picket/plot/white/sztachet; lista i hashe: asset-search-r1.json. Brak białego prostego przęsła i białego krzesła. Najjaśniejszy istniejący sztachetowy asset to zamknięta kremowa furtka: 4 powtórzenia, ukośne usztywnienie pozostaje. Krzesło drewniane. Łaty: natywne SpriteMask z istniejącym obrysem krzewu i teksturą gravel; ścieżka: istniejąca tekstura stone. Zero generacji i przemalowania PNG, zero zmian importerów.

## Ochrona, dowody i cofnięcie

43 chronione korzenie, grafiki i importery zachowane; manifest PENDING odbioru. Wszystkie **4845 ID sceny v2** zachowane, dodano 57 (serialization-r1.json). Niczego nie usunięto. Luźne stare kamienie i historyczna ścieżka zachowane nieaktywne w _Odlozone.

before.png pozostaje bajtowo bez zmian: SHA256 9818f818d1945eac908f2ac856010ab141db42c4e1137e95cd9b68503d32b1dc. Kamera (0,1,-10.1), ortho 5.333333, 9:16. Historyczny before nie ma HUD; końcowy after ma HUD zgodnie z nową kontrolą. compare-07: after i 07 w tej samej wysokości, bez retuszu gry.

Kopie: Library/T52/r1-backup. Cofnięcie: spójna para scena+manifest z a3e1f8a przez świadomy reload w Edit Mode, bez SceneAutoFixer.Apply. Iteracje i AgentScripts nie commitowane. Końcowa ocena Gemini zgodnie ze zleceniem należy do koordynatora.

Stan publikacji przed pushem: PR #12 ma konflikt z main (nie wykonano zabronionego merge/rebase). Stary run 38706264177 na a3e1f8a kończy się Killed i błędami infrastruktury/licencji runnera, nie jest nowym PASS. Nowy CI zostanie odczytany po jednym pushu; nie dodano playmode ani nie ponawiano CI. Skutki uboczne lokalnych testów T02/GDK zachowano w kopii i odtworzono dokładnie z HEAD.
