# Brakujące assety 2D (po przejściu na sprite25), których nie ma w Unity

Wersja 2 z 14.10.2026. Poprzednia wersja (ikony `icons/garden`, stara gra RTS) jest nieaktualna: to materiał sprzed przejścia na 2D.

## Metoda
- **Data przejścia na 2D:** 7.10.2026. Wtedy powstał `01_Design/Plan-Kadr-jak-R01.md` (commit 786607306). Pierwsze commity sprite25 są z 8.10: U4-02 31c627a97, A2-02 7560ece43, A2-01 d69d67d93. `Garden-Pivot.md` pochodzi z importu 1.10 i dotyczy projektu rozgrywki, nie grafiki.
- **Zakres:** `git log --all --since=2026-10-07 --diff-filter=A` na lokalnym klonie (`.gemini\antigravity\scratch\ember-isles`, po `git fetch`, 688 gałęzi zdalnych). Wynik: 16 631 dodań obrazów, 11 451 unikalnych ścieżek.
- **Wykluczone:** `docs/`, `.qa/`, zrzuty QA, `art-source/import`, surowe pliki `raw/` i `exports/`, maski `.mask`, pliki `.rgba` i `.anchor`, rendery 3D oraz cała stara grafika RTS.
- **Porównanie z Unity:** pliki z `assets-list.txt` po nazwie (z folderem nadrzędnym, bez `@2x`). Duplikaty `@1x`/`@2x` i webp/png liczone jako jeden asset.
- Gałęzie i PR-y sprawdzone przez connector GitHub (`list_branches`, `list_pull_requests` state=all).

## A. Ikony sprite25: 318 brakujących (najwięcej wartości)
Źródło: master, `public/assets/icons/sprite25/`. Główne commity:
- S9-ART 1cb1abc9a (10.10): ikony gatunków i odmian, 344 pliki
- W7-INT-9 78546e18f (9.10): ozdoby, plony, warianty domku
- W7-SE-1 08e439cdb i ba9f5f1ba (9.10): paczki nasion

Spoza mastera: 4 ikony z gałęzi `feat/spizarnia-ikony` (PR #714, zamknięty bez scalenia, fbc245b46, 12.10): miód i rumianek (Ludo.ai). Do tego `w7-or-1` R2 (4d9e6a7a8, 11.10, gałąź `w7-or-1`).

Zawartość:
- ikony roślin i odmian kolorystycznych `plant-*--kolor` w ramce-kafelku
- ok. 66 paczek nasion `seed-*`
- przetwory: syropy, konfitury, herbaty, cydr, saszetka, mieszanka ziół
- ozdoby `w7-or-*` i `deco-*`, drzewa sadu `tree-*`
- złote warianty `gold-*`, meble i krzewy `a2-04-*`
- nawóz, łopatka, album, piwniczka, pierwszy zbiór

Rośliny nie mają twarzy. Spójny styl kafelków z brązowym konturem.
**Ocena: nadaje się.** Wypełni sklep nasion, sklep ozdób, katalog i album gatunków, ekwipunek i spiżarnię oraz nagrody zamówień. Arkusz: `brakujace-2d-1-ikony-sprite25.png`.

## B. UI kit i HUD: 23 brakujące
- **`public/assets/ui/kit/` (13):** btn-gold i btn-green z wersjami pressed i disabled, panel-wood, panel-parchment, panel-gold, tab-on, tab-off, toast, dot. Źródło: W7-GF-UIKIT 59cc58682 (10.10, master). **Nadaje się**: 9-slice dla okien sklepu, ekwipunku i ustawień, toast do powiadomień, dot jako znacznik „nowe”.
- **`sprites/ui-u4-01/` (10):** ui-card, ui-close, ui-kronika-banner, ui-notepad, ui-rosette (niebieska, złota, zielona, fioletowa), ui-speech, ui-task-ribbon. Źródło: U4-01 85e43fa9a i 4391dd80a (8.10, master). **Nadaje się**: pasek Kroniki, dymki dialogów, karty zadań, nagrody i odznaki (rozetki), przycisk zamknij.

## C. Ikony plonów i narzędzi (art-source/icons): 24 brakujące
- **`a5-02` (12):** kosze z antonówką, wiśniami, gruszkami, śliwkami, pigwą, dziką różą, jajkami i grzybami, do tego wełna, miód, liść dębu i konfitura wiśniowa. Źródło: A5-02A d55b1b510 i 24d4a89ca (9.10) oraz W7-INT-9.
- **`u4-02` (4):** album, first-harvest (rozetka), strawberry-jam. Źródło: U4-02 31c627a97 (8.10).
- **`w7-se-1/tools` (6):** watering-can, shovel, seed-packet, fertilizer. Źródło: W7-SE-1 (9.10).
- **Spoza mastera:** `ludo-spizarnia` (2: miód, rumianek), PR #714.

**Ocena: nadaje się.** Pasują do spiżarni, ekwipunku, przycisków akcji i płatnego nawozu. Arkusz: `brakujace-2d-2-ui-hud.png`.

## D. Pogoda: 6 brakujących
`sprites/weather/weather-{sun,rain,snow,frost,fog}` i atlas. Źródło: W7-WE-1 744b58c0d i bc0d49c0f (9.10, master). Są to cząsteczki i efekty (kropla, płatek, promień), a nie ikony.
**Ocena: nadaje się** jako VFX prawdziwej pogody. Na przycisk „Deszcz” potrzebne są osobne ikony.

## E. Ozdoby, budynki, przetwory, mapa: ok. 125 brakujących
- **`w7-or-1/2/3` (38):** ławka, płot, furtka, ścieżka, donica, karmnik, stojak zielnika, latarnia, pergola, oczko, kamień i stół w wersjach default i sage, a także ul, skrzynka wymiany, girlanda, rose-mailbox, seed-chest, zegar słoneczny, snopek i łuk z róż. Źródło: W7-INT-9 78546e18f (9.10), S9-ART 0dd0fc429 (10.10), S8-WORLD 9c4d8892b (10.10). Wersja R2 konewki `w7-or-1-can-*` jest na gałęzi `w7-or-1` (11.10, niescalona). **Nadaje się.**
- **`w7-buildings` (24 warstwy):** szklarnia L1–L3 i stragan L1–L3 (frame, glazing, canopy, shadow). Źródło: W7-BL-1-R1 ebd2f8a1e (12.10). **Nadaje się** do rozbudowy szklarni i targu.
- **`a5-02ar2`, `w7-cr-1/2/3` (23):** przetwory (syropy, herbaty, konfitury, cydr) i kosze plonów w świecie. Źródło: W7-INT-9 (9.10). **Nadaje się.**
- **`a2-04` (8):** krzesło, stół, płot, iglak, drzewo liściaste, krzewy. Źródło: A2-04 2a593a87b (8.10). **Nadaje się.**
- **`w1-map` (7):** malowane znaki dróżek (sad, łąka, las, góra, strumień, mgła). Źródło: W1-MAP a0ab20d49 (11.10). **Nadaje się** do mapy okolicy i wypraw.
- **`art-composition`, `art-scale` (9):** kępy łąki, koniczyna, kamyki i płot R01. Źródło: 640f8fdb5 i c4c6acf4b (10.10). **Nadaje się.**
- **`golden-v1/v2` (15):** wczesne testy roślin P0-07 (8.10). **Odrzucić**, bo zastąpione przez sprite25.
- **`materials` i `ground` (7):** paski drewna, żwir, kamień. Źródło: W7-HS-1 (9.10). **Do poprawki**: tekstury pomocnicze, nie gotowe obiekty.

Arkusz: `brakujace-2d-3-propsy-budynki.png`.

## F. Postacie i animacje: 25 brakujących
- **Części zwierząt `w7-an-1` (13):** kura (body, head, legs, tail, wing) i owca (body, head, 4 nogi, tail). Źródło: W7-AN-1 98717446d (9.10, master). Królik już jest w Unity. **Nadaje się**: części z przegubami pod animację cut-out.
- **Pozy Haliny `w7-ha-1-r1` (12):** „prośba” i „dziękuję” (head, locked-head, torso, whole). Gałąź `w7-ha-1`, niescalona. Commity d00799821 i 2ddd97c0c (10.10). **Do poprawki**: postać jest mała, a eksporty niekompletne. Mogą jednak posłużyć jako dodatkowe pozy Haliny w dialogu.
- Basia, Halina i Zdzisław z `a5-*` są już w Unity.

## G. Rośliny: brakujące fazy i gatunki, ok. 75
- **Gatunki spoza mastera.** Gałąź `w7-pl-f-owoce-pnacza` (10.10): borówka, cytryna, passiflora, malina i wanilia, każda w fazach bud, ready i weak. Commity a72bca33f, d453fa84d, 816d99e4a, 469b3de7f, ab68eb0f0, a544c7e3b, 026b42f27. Do tego gałąź `w7-pl-b-kielichy`: mak (393bbbba6) i korekty tulipana i piwonii (899bc2aea). Lawenda pochodzi z `w7-pl-c-klosy` (5d9f04f39). Gałąź `w7-int-8` (40fe60094): borówka PASS.
  **Ocena: nadaje się.** Te gatunki nie trafiły do mastera ani do Unity, a są narysowane w stylu sprite25, bez twarzy.
- **Warianty kolorystyczne z mastera (27 faz):** goździk, hortensja, bratki, dynia, róże, nagietek, dalia. Źródło: W7-INT-8-R5 c6f4334a6 i W7-CL-SN1-R3 c344a1e55 (9.10). **Do poprawki**: sprawdzić, czy Unity robi warianty przez tint maski. Jeśli tak, te pliki są zbędne.

Arkusz: `brakujace-2d-4-postacie-rosliny.png`. Etykiety pokazują tylko fazę, kolejność jest alfabetyczna według gatunku.

## H. Warstwy domku: 120 brakujących
`sprites/house/l1..l4/{roof,walls,porch}-*` (+ .tint) i `house-l2-default`. Źródło: S1-RENDER c87d2c536 (10.10) i A2-03 5b7fdfd01 (8.10).
**Ocena: nadaje się** do personalizacji domu (dachy: miedź, dachówka, łupek, gont; ściany: cegła, ochra, prowansalska, bielona, drewno; ganki: 4 typy) na 4 poziomach. Wymaga warstwowego składania w Unity. Arkusz: `brakujace-2d-5-dom-warstwy.png`.

## Odrzucone / pominięte
- **Gałęzie `s-38`, `s-41`, `s-67`, `s-71`, `s-78`, `s-89`, `s-99`, `s-111-webp-pilot-*`** (9.10): tylko bezstratne maski WebP, bez nowej grafiki.
- **Gałąź `unity/port-2026-10-13`** (76f8b8bf0, 13.10): zapis stanu samego projektu Unity, nie źródło assetów.
- **`golden-v1`, `golden-v2`, `atlas-k1`** (atlasy generowane automatycznie).
- **Paczki nasion `w7-se-1/seeds`** (105 nazw): ich odpowiedniki `seed-*` w sprite25 są w grupie A.

## Proponowana kolejność importu
1. Grupy B i C: UI kit, Kronika, rozetki, narzędzia i plony (HUD, dolny pasek, okna).
2. Grupa A: ikony sprite25 do sklepu, katalogu i spiżarni.
3. Grupa E: ozdoby, szklarnia, stragan i mapa.
4. Grupy G i F: nowe gatunki z niescalonych gałęzi oraz kura i owca.
5. Grupa H: warstwy domku.
