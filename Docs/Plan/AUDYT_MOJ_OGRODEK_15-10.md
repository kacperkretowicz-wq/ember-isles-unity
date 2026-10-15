# Audyt folderu „Mój ogródek” i porównanie z planem — 15.10.2026

Wykonał: Grok Bot (koordynator), 15.10.2026 ok. 10:50–12:00 (Europe/Warsaw). Zakres: cały folder `Desktop\Mój ogródek` na PC BOK-016 (jedyna kopia; `Z_GEMINI` nie istnieje), źródła wskazane w planie (`Desktop\gra\ember-isles\docs\references`, `docs\top1`, repo `ember-isles-unity`), dokumenty planu w repo `Docs/Plan`, `Docs/STAN_PROJEKTU.md`, decyzje właściciela i stan PR. Obejrzano wszystkie obrazy z folderów referencji i plansz (5 plansz A01–A05, R01, R04–R07, 07-owner-ref, zrzut JS) oraz przeczytano wszystkie dokumenty tekstowe folderu.

## (a) Inwentarz — co jest i gdzie

### Folder `Desktop\Mój ogródek` (47 plików, 32,8 MB)

| Element | Rozmiar | W repo przed audytem | Po audycie (ścieżka w repo) |
|---|---:|---|---|
| `00_ZACZNIJ_TUTAJ.md`, `AGENTS.md`, `brakujace-assety.md`, `koncepcja-gry.md`, `przydatne-z-repo.md` | 46 KB | tak, `Docs/Plan/` (różnice tylko w końcach linii) | bez zmian treści; 00/AGENTS uzupełnione o wzorce |
| `PLAN_PRODUKCJI/01…08`, `STATE.md`, `WALIDACJA.md`, `dane/*` (15), `narzedzia/*` (4) | ~0,9 MB | tak, `Docs/Plan/PLAN_PRODUKCJI/`; **repo jest nowsze** (01: decyzje 14.10 19:30; 03: przebudowana karta T52) | repo = źródło prawdy; folder na PC jest starszą kopią |
| `ZRODLO_prompt_dla_Astry.md` (41 KB) | | **brak** | `Docs/Plan/ZRODLO_prompt_dla_Astry.md` (bez zmian) |
| `gemini-code-1791970852681.md` (9 KB) | | **brak** | `Docs/Plan/gemini-code-1791970852681.md` (historyczny) |
| `ikony i assety do użycia/` — 5 plansz A01–A05 (4,0 MB) | | **brak** (05 linkował do nieistniejącej ścieżki) | `Docs/Plan/ikony-i-assety-do-uzycia/` (LFS), linki w 05 poprawione |
| `referencje wizualne/` — 4× Gemini JFIF + `ui_kawaii_dialogue` (11,8 MB) | | tak, `ArtDirection/References/` (identyczne bajty) | mapowane bez duplikatu; `ArtDirection/References/README.md` z mapą R01/R04–R07 |
| `_kopia_przed_poprawkami_14-10.zip` (16 MB) | | brak | **nie commitowane** (kopia bezpieczeństwa sprzed poprawek 14.10; duplikat treści) |

### Źródła spoza folderu, wskazane w planie

| Źródło (PC) | Zawartość | Decyzja |
|---|---|---|
| `gra\ember-isles\docs\references\garden-storybook-2026-10-06\` | README, manifest SHA-256, oryginały R01, **R02**, R04–R07 (14,9 MB) | R02 + README + manifesty → `Docs/Plan/Referencje/storybook-2026-10-06/`; R01/R04–R07 już w repo (te same bajty) |
| `gra\ember-isles\docs\top1\` (1421 plików, 356 MB) | zrzuty gry JS: restyling 6.10 (17 folderów), 25/28.09, `t3`–`t9`, `review` | **wybór** 163 obrazów `after-*` + README + `r01-spec` (layout JSON, ART_DIRECTOR_BRIEF, asset-registry; STYLE_BIBLE_v1 w `js-docs/`) → `Docs/Plan/Referencje/js-top1/` (~37 MB). Pominięto: `t3`–`t9` (~190 MB), `review` (73 MB), `style-variants` (odrzucone kierunki, 7,5 MB), `before-*`, duplikat `storybook-animal-assets`, logi/skrypty |
| `gra\ember-isles\docs\GARDEN_STORYBOOK_DIRECTION_2026-10-06.md` | kierunek całej oprawy (decyzja 6.10) | → `Docs/Plan/Referencje/js-docs/` |
| `/workspace/review/layout-ref/` (box) | wycinki R04/R05/R07 + 07-owner-ref | 05-R07 i 06-R05 → `Docs/Plan/Referencje/wycinki/`; reszta już w `Docs/Plan/Referencje/T52/` |
| `docs/art/BIBLIA_STYLU.md`, `art-source/style/palette.json` (repo JS) | biblia stylu v1 i paleta 36 kolorów cytowane w planie | **nie znaleziono** w lokalnej kopii ani pod `ef5bec06` (404) — do odnalezienia (zadanie dla Grok Build); do tego czasu tokeny z `STYLE_BIBLE_v1.md` |

### Stan gry w repo (main 81a12e7) istotny dla wyglądu

- Fonty: tylko `Assets/Fonts/Baloo2-Bold.ttf` — **brak Atkinson Hyperlegible Next** (wymagany przez biblię r.9/r.22, T51).
- Audio: 4 pliki MP3 (`harvest`, `plant`, `unlock`, `water`) wobec 19 źródłowych (przydatne-z-repo §1); T12 (#22) jeszcze nie scalony.
- Pies: brak sprite'a psa w repo Unity; zwierzęta JS to kura/królik/owca. Decyzja właściciela 14.10 „pies zostaje w 1.0” nie ma źródła grafiki.
- Inbox: 1112 PNG w `Assets/ImportedEmber/Inbox` (T06); integracja = T53.
- `LayoutValidator` jeszcze nie istnieje na main (powstaje w przebudowie T52).
- `.gitattributes`: `*.jfif` nie jest w LFS — 4 referencje JFIF (11 MB) leżą w zwykłej historii git. Zmiana `.gitattributes` uruchomiłaby Unity CI, więc odłożona do najbliższego PR kodowego.

## (b) Założenia/wymagania nieobecne lub sprzeczne w kartach

| # | Wymaganie (źródło) | Stan w planie przed audytem | Zmiana |
|---|---|---|---|
| B1 | Wzorce wizualne przypięte do kart (05, R01–R07, plansze) | karty bez referencji (poza T52 od 09:38) | sekcja „Wzorce (obowiązkowe)” w 43 kartach, „Dokumenty” w 54 |
| B2 | Mierzalny układ HUD/Kroniki R01 (`r01-spec/layout-384x688.json`, ±6 px) | nieużyty | T10, T13, T17, T52 |
| B3 | Tokeny palety i kroje: nagłówki **Baloo 2**, tekst Atkinson; cele ≥ 52 px; tekst ≥ 16 px; kontrast 4,5:1 (STYLE_BIBLE_v1) | biblia: tylko Atkinson, 48 px, 18 px | ostrzejsze wartości w T10/T11/T51; rozstrzygnięcie w 01 |
| B4 | Tabela skali w jednostkach (dom 3,8u, drzewo 2,4u, postać 1,45u, stół 1,1u, rabata 0,75u, pies 0,45u, motyl 0,22u), rzut 3/4 35–45°, Y-sort CustomAxis (0,1,0), pivot dół (gemini-code §2) | nieobecna w kartach | T52, T07–T09, T31 |
| B5 | Jakość animacji na poziomie Cats & Soup (dopisek właściciela w ZRODLO) | ogólnie w 00 | kryterium w T07 |
| B6 | „Wykorzystać folder ikon i assetów zamiast tworzyć nowe; można je zanimować” (dopisek właściciela) | T06 import, brak karty integracji w 03 | **T53 dopisana do 03** po T52 (kolejność ze STAN) |
| B7 | Koncepcja §2 p.5: po pierwszej sprzedaży pierwsza rozbudowa | brak w T13/T14 | kryterium w T14 |
| B8 | Ziemia mokra/przelana widoczna (decyzja 14.10) | T03 bez kryterium obrazu | T03: 3 zrzuty, L* −15% |
| B9 | Ponowny przegląd twarzy na 1063 grafikach Inbox (ocena #15) | brak | T53 |
| B10 | R02 istnieje (6 oryginałów), 05 mówi „pięć obrazów” | nieaktualne | 05 uzupełniony, R02 w repo, T28 |
| B11 | Linki 05 do `../ikony i assety do użycia/` i `../referencje wizualne/` nie działały w repo | martwe | poprawione |
| B12 | Walidator planu oczekiwał 52 kart; po T52/T53 jest 54 | FAIL | `waliduj_plan.py` → 54 (T00–T53) |

## (c) Assety/referencje niewykorzystane w kartach (przed audytem)

- Plansze A01–A05 (linkowane tylko w 05, nie w kartach) → przypięte do T03, T05, T06, T10–T12, T14, T18, T20, T22, T25–T31, T36, T37, T44–T48, T49, T53.
- R02 (Album) → T28. R05 (pies, warsztat, las, album wspomnień) → T25, T27, T28, T31, T46. R06 (festiwal, przepisy, staw) → T25, T30, T44, T45. R07 (zadania, mapa, sąsiedzi, kolekcje) → T08, T13, T21, T23, T27, T28, T37.
- Zrzuty gry JS po restylingu 6.10 (`js-top1/*`: stragan, dom, szklarnia, ustawienia, pogoda, album, kuchnia, sąsiedzi, zwierzęta) → T03, T07–T11, T13, T14, T17, T20, T22, T23, T25, T26, T28, T30–T32, T36, T39, T41, T48, T49, T51.
- `GARDEN_STORYBOOK_DIRECTION` i `STYLE_BIBLE_v1` → T05, T10, T42, T51, T53.
- `ART_DIRECTOR_BRIEF.md`, `asset-registry.json` (r01-spec) — dodane do repo jako materiał; bez osobnej karty.
- Audio (13 UI + 6 dotyku w repo JS) → T12 (przez przydatne-z-repo §1).

## (d) Sprzeczności z decyzjami właściciela

| # | Sprzeczność | Rozstrzygnięcie |
|---|---|---|
| D-a | `gemini-code-*.md` i ZRODLO C8: sterowana „Dziewczynka w ogrodniczkach” z pełnym ruchem | Nieaktualne (D01/D02, dopisek właściciela „nie ma być w ogóle postaci”). Pliki dodane jako historyczne, w WZORCE_INDEX oznaczone |
| D-b | Biblia r.9.1: dok 4 wejścia, „nie kopiować 5-przyciskowego paska” — a R01, 07-owner-ref i gra JS mają 5 | **Rozstrzygnięte 15.10 11:12:** dok 5 wejść (Sklep, Spiżarnia, Urządź, Okolica, Album); biblia r.9.1 i T10 poprawione |
| D-c | Koncepcja [REPO]: 6 rabat na start (`PLOT_START`) — a pytanie F7 „start z pustym ogrodem” | **Rozstrzygnięte 15.10 11:12:** start = 6 pustych rabat, sadzenie w samouczku (T13, T52) |
| D-d | Decyzja 14.10 „pies zostaje w 1.0” + R05 — brak grafiki psa | **Rozstrzygnięte 15.10 11:12:** zwierzęta, w tym pies, dopiero w T31 (miejsce w planie bez zmian); źródło grafiki psa przy starcie T31 |
| D-e | STYLE_BIBLE_v1 kontur `#5c3a22` vs D27 `#5c3d2e` | D27 obowiązuje (w tolerancji) |
| D-f | 48 vs 52 px, 18 vs 16 px | ostrzejsze (52 / 18 roboczy, 16 minimalny) — decyzja techniczna koordynatora |
| D-g | Pierwsza wersja T52 zrobiona bez wzorca | karta przebudowana 09:38; teraz wszystkie karty mają wzorce |

## (e) Zmiany w kartach (wykonane w PR docs)

1. 43 karty z warstwą wizualną dostały „Wzorce (obowiązkowe)”: pliki (ścieżki w repo) + co brać, czego nie brać, kryteria mierzalne, samokontrola przed pushem; `LayoutValidator` obowiązkowy w T02, T04, T07–T11, T13, T14, T16, T21, T22, T26, T31, T52, T53.
2. Wszystkie 54 karty mają linię „Dokumenty” z linkami w repo.
3. T53 wpisana do 03 (po T52, przed F1), zgodnie z kolejnością w STAN.
4. Nowe wymagania w istniejących kartach (B2–B9): T03, T05, T07, T10, T13, T14, T31, T51, T52, T53.
5. `WZORCE_INDEX.md` (mapa + legenda + zakazy + stałe pomiary), 05 (linki, R02), 01 (decyzje 15.10 i pytania), 00 i AGENTS (zasada „przed kartą przeczytaj kartę, dokumenty i Wzorce, otwórz obrazy”), `waliduj_plan.py` (54 karty).

## Karty zrobione lub w toku, które naruszają swoje wzorce (kandydaci do poprawki)

| Karta / PR | Naruszenie | Poprawka |
|---|---|---|
| T52 #12 | układ niezgodny z 07/R01/R04 (odrzucony 09:32) | przebudowa trwa (Codex 1) wg nowej karty |
| T03 #8 | brak zrzutów ziemi suchej/mokrej/przelanej (decyzja 14.10, R04 panel 3); przycisk „Odsącz” — w `crises.js` jest darmowe odsączanie przy zalaniu, więc ma podstawę, ale do potwierdzenia jako UI | 3 zrzuty + pomiar L*, przy przebazowaniu |
| T04 #14 | zgodny (brak dziewczynki); brak psa nie jest błędem (decyzja 15.10 11:12: zwierzęta w T31) | — |
| T05 #15 | krople bez twarzy OK, ale dowód tylko w skali laboratoryjnej; Inbox nieprzejrzany | zrzut w skali gry 390×844; przegląd Inbox w T53 |
| T49 #10 | Gemini 5/10; para szklarni nie pokazuje zmiany wariantu (A05/estate) | nowe A/B z ΔE ≥ 10 |
| T07 #17, T08 #18, T09 #19 | nagrania na starym ogrodzie z dziewczynką (OWN, D02); T07: dwie kopie klipu | ponowne nagrania po F1 na układzie T52 |
| T10 #20 | kadr liczony na starym układzie; dok niezgodny z LAYOUT/R01 albo biblią (D-b) | od nowa na T52, dok 5 wejść (D-b rozstrzygnięte) |
| T11 #21 | brak zrzutów; modyfikuje pliki usuwane w T04 | zrzuty menu czynności/przycisku grupowego vs pastel-ui/JS |
| T12 #22 | 1 PNG (panel głośności), brak zrzutów efektów | klatki kropli/lotu plonu vs A02/R04 |
| T13 #23 | brak zrzutów Kroniki; musi odpowiadać R01 + LAYOUT; pytanie F7 | zrzuty Kroniki ±6 px; start z 6 pustymi rabatami (D-c rozstrzygnięte) |
| T14 #24 | brak porównania ze straganem R04 panel 4 / JS | compare z `storybook-estate`/`stall-house` |
| T15 (#26) | karta niewizualna — brak konfliktu | — |
| T06 | zgodny (import); brak raportu pokrycia plansz A01–A05 pozycja po pozycji | raport w T53 |

## Aktualizacja 15.10 11:12 — decyzje właściciela

D-b, D-c i D-d rozstrzygnięte (dok 5 wejść; start 6 pustych rabat; zwierzęta, w tym pies, tylko w T31). Zmienione: `01_DECYZJE_I_AKTUALIZACJE.md`, biblia r.9.1, karty T04, T10, T13, T31, T52, `WZORCE_INDEX.md`, `koncepcja-gry.md` (adnotacja `PLOT_START`), `Docs/STAN_PROJEKTU.md`. Otwarte na liście 19:30 zostają propozycje [P].
