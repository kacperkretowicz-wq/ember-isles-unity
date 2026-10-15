# Stragan i szklarnie w świecie — 2026-10-06

Stragan korzysta ze współdzielonego matowego materiału i ograniczonego ciepłego konturu. Daszek ma kremowe/terakotowe pasy, siedem zaokrąglonych krawędzi tkaniny dopasowanych do rzeczywistego nachylenia dachu oraz nieco wyraźniejsze słupki. Uproszczono paletę domyślnych dekoracyjnych plonów. Położenie, obrót, rozmiar stoiska, skrzynki, światło i hitbox pozostają.

Trzy poziomy szklarni zachowują wymiary, liczbę miejsc i przezroczystość. Materiał szyb przechodzi z MeshPhysicalMaterial na matowy MeshStandardMaterial, z metalness 0, bez odbić środowiska i połysku. Kremowa folia, zielonkawe szkło, cieplejsze drewno/podmurówka, łagodniejsza zieleń oranżerii. Wejście L2/L3 ma ramę, przeszkloną górną część i drewnianą dolną część zamiast jednolitej ciemnej bryły. Szyby nadal nie przechwytują raycast; pod nimi można wskazać rośliny. Opaque body używa storybookMesh, z limitem 220 odcinków konturu. Materiały indywidualnych szyb/pałąków oraz hitboxu mają ownership, materiały wspólne pozostają wspólne.

Bez nowych bitmap, tekstur, shaderów specjalnych, formatów zapisu ani reguł gospodarki. Rośliny w szklarni i ich stany nie były zmieniane. Nie dodano nowej mechaniki ani ceny na wzór przykładowego obrazu.

## Kadry i koszt

Osiem par przed/po: domyślny ogród, Stragan w pionie/poziomie/nocy, trzy poziomy szklarni i L2 na telefonie. [Stragan](after-stragan.png), [L2](after-szklarnia-2.png), [oranżeria L3](after-szklarnia-3.png).

To transient ?qa=store z tymczasową kolejką czterech istniejących klientów oraz bez zakupu podmienianym poziomem szklarni. Brak operacji na zapisie użytkownika. capture.mjs zapisuje kadry i metadane bez asercji. Chromium/SwiftShader, DPR1, zatrzymana symulacja, południe lub 22:00.

Build PASS, 4.05 s; osiem kadrów po, zero błędów JS i poziomego przelewania dokumentu. Kadr Straganu: 48→49 wywołań, 107946→110034 trójkąty (+2088), 996→1136 linii, 190→191 geometrie, 23 tekstury przed/po. Kadr L3: 66→67 wywołań i 105494→105542 trójkąty. L1: liczba trójkątów bez wzrostu, +1 wywołanie konturu. Poszczególne raporty obejmują też tło i stopniowe LOD roślin, więc nie każda różnica jest kosztem bryły szklarni.

Domyślny kadr rabatek pozostaje 156 wywołań/224724 trójkąty/176 geometrii/21 tekstur przed i po; Stragan i szklarnia są poza tym kadrem. Nie przedstawiać tego jako zerowego kosztu nowych brył. Przy widocznym obiekcie dochodzi jego ograniczony kontur i krawędź daszku. Nie jest to pomiar FPS telefonu ani maksymalnej posiadłości.

Nie dodano ani nie uruchomiono testów. Podglądy nie potwierdzają wszystkich wejść dotykowych, zwalniania zasobów podczas długiej gry ani każdej uprawy pod szybą. source-before zachowuje poprzedni lokalny stan. Następny zakres: pozostałe elementy UI/ustawienia i eksport biblioteki do Figmy, potem zwierzęta i sezonowe detale.
