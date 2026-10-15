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
