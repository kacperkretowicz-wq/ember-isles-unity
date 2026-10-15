# WZORCE_INDEX — mapa karta → referencje (od 15.10.2026)

Jedno źródło prawdy dla wyglądu. Pełne wymagania danej karty (co brać, czego nie brać, kryteria mierzalne) są w sekcji **„Wzorce (obowiązkowe)”** karty w [`PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`](PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md). Ten plik to mapa i legenda.

**Zasada dla każdego wykonawcy:** przed startem przeczytaj kartę, dokumenty z jej linii „Dokumenty” i sekcję „Wzorce”, a potem **otwórz każdy obraz** z listy. Przed pushem: samokontrola render ↔ wzorzec (Unity MCP `screenshot` lub Camera.Render), checklista PASS/FAIL, test `LayoutValidator` tam, gdzie karta go wymaga; do dowodów `compare-*.png`. Końcową ocenę Gemini (≥ 8/10) robi koordynator.

**Obowiązkowa kontrola sensu sceny:** [LOGIKA_SCENY.md](LOGIKA_SCENY.md) — lista wszystkich widocznych obiektów i L1–L9 w każdej iteracji; każde FAIL blokuje zaliczenie (decyzja właściciela 15.10, 16:47).

## Legenda referencji (ścieżki w repo)

| Skrót | Plik w repo | Co przedstawia | Nadrzędność |
|---|---|---|---|
| MAPA-v3 | `Docs/Plan/Architektura_mapy_v3/` (README, `architektura-mapy-v3.png`, `makieta-v3-start.png`, `makieta-v3-mapa-oddalona.png`, `skala-v3.md`, `szkic-wlasciciela-14-47.jpg`) | **Architektura mapy v3, ZATWIERDZONA 15.10 15:12**: ogrodzona działka 20×20, dom 4×4 (~1,74×), 6 grządek 2×2 w siatce 2×3, 4 bramy, kręte ścieżki do miejsc z planu, lasy i mgła; zoom 1,0 / 1,4 / 0,25, kamera przy działce od 0,45; Hay Day = układ i skala | **Najwyższa dla układu mapy, działki i kamery** (nad OWN w sprawach układu; OWN zostaje dla stylu) |
| OWN | `Docs/Plan/Referencje/T52/07-owner-ref.jpg` | Mockup ogrodu od właściciela (15.10): dom z gankiem, zwarty blok 6 rabat, płotek z drzewem, stół/ławka/krzesło, HUD i dok | **Najwyższa dla układu ogrodu** |
| R01 | `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (= `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`, = `R01-halina-dialogue.jpg` z repo JS) | Halina, Kronika ogrodu, zadania sąsiedzkie, HUD | Nadrzędny styl UI i portret Haliny |
| R02 | `Docs/Plan/Referencje/storybook-2026-10-06/R02-album-and-ui.png` | Album i UI (pełna plansza, dwukolumnowe karty) | Układ Albumu |
| R04 | `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (wycinek: `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg`) | 4 panele: urządzanie, dom z Haliną, podlewanie, stragan/sklep | Nadrzędny charakter świata |
| R05 | `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` | Album wspomnień, las, pies z budą, warsztat | Sceny pomocnicze |
| R06 | `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` | Festiwal, przepisy, staw/ryby, garderoba (wycofana) | Sceny pomocnicze |
| R07 | `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` | Zadania dnia, mapa wsi, sąsiedzi, kolekcje | Sceny pomocnicze |
| JS | `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png` | Zrzut oryginalnej gry JS 390×844 | Stan źródłowy i dane układu |
| CROP-pies, CROP-mapa | `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg`, `.../05-R07-mapa-moj-ogrod-dom-haliny.jpg` | Wycinki R05/R07 | jak R05/R07 |
| A01–A05 | `Docs/Plan/ikony-i-assety-do-uzycia/*.png` (opis w `05_ASSETY_I_IMPORT.md`) | Plansze-indeksy assetów: A01 ikony sprite25, A02 UI kit/pogoda/plony, A03 ozdoby/budynki/stragany, A04 zwierzęta/fazy roślin, A05 warstwy domu | Lista do użycia (oryginały z repo JS, nie wycinki) |
| LAYOUT | `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json` | Zmierzone prostokąty HUD/Kroniki/doku R01 (±6 px) | Mierzalny układ UI |
| STYLE | `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md` | Tokeny palety, kroje, kreska, bramki | Zasady rysunku i UI |
| DIR | `Docs/Plan/Referencje/js-docs/GARDEN_STORYBOOK_DIRECTION_2026-10-06.md` | Kierunek całej oprawy (decyzja 6.10) | Zasady stylu |
| JS:… | `Docs/Plan/Referencje/js-top1/<folder>/` | Zrzuty gry JS po restylingu 6.10 (pliki `after-*`) | Jak to wyglądało i działało w JS |
| SKALA | `Docs/Plan/gemini-code-1791970852681.md` §2 | Tabela skali w jednostkach (dom 3,8u … motyl 0,22u) | Kontrola krzyżowa skali (część o dziewczynce nieaktualna) |

## Decyzje właściciela 15.10 11:12 (obowiązują we wszystkich kartach)

- **Dok = 5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album** (jak R01, OWN, JS; biblia r.9.1 poprawiona). Etykiety po polsku.
- **Start = 6 pustych rabat** (T13/T52): kadr ma działać także z pustymi rabatami.
- **Zwierzęta, w tym pies, tylko w T31** — psa i budy z R05/OWN nie stawiamy w bieżących kartach.

## Zawsze NIE bierzemy

- Twarzy/buziek roślin, owoców, warzyw i kropli (D03) — obecne na R01, R04, R07 i OWN.
- Dziewczynki w ogrodniczkach i jej garderoby (D01, D02, D20) — obecna na R04, R05, R06, R07; `gemini-code-*.md` i rozdział C8 `ZRODLO_prompt_dla_Astry.md` są w tej części nieaktualne.
- Liczb, cen, nazw i tekstów z makiet (D11): 17/10000/2, ceny 150/300, angielskie podpisy (Shop/Inventory/Arrange/Neighbors/Album, „Fish”), literówki („Goil”, „Mied z ogrodu”).
- Presji czasu i „znika na zawsze” (D14).

## Zawsze mierzymy

Kontur nowych grafik `#5c3d2e` (tolerancja `#5b3a22`–`#6a4126`), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28, rzut 3/4 (35–45°), Y-sort `CustomAxis (0,1,0)` z pivotem na dole, tekst ≥ 16 px (roboczy 18), kontrast ≥ 4,5:1, cele dotyku ≥ 52 px, stałe UI ≤ 20% Safe Area, tokeny kolorów ze STYLE.

## Mapa kart

| Karta | Nazwa | Referencje | LayoutValidator |
|---|---|---|---|
| T00 | prywatne repo GitHub, LFS i CI dla Unity | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T01 | zabezpieczenie pracy i aktualne reguły | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T02 | ochrona 6 rabat, 36 kwiatów i stołu | OWN, JS | tak |
| T03 | akcje bez zależności od postaci | R04, A02, JS:sb-stall-house, JS:pastel-ui, JS:sb-panels | — |
| T04 | usunięcie pozostałości awatara z produkcji | OWN, R04, R05, R06, R07 | tak |
| T05 | krople i rośliny bez twarzy | A02, R04, STYLE | — |
| T06 | masowy import wszystkich zatwierdzonych assetów 2D do Inbox | A01, A02, A03, A04, A05, brakujace-assety | — |
| T49 | konwersja masek i shader przebarwiania | A05, JS:sb-stall-house, JS:sb-estate | — |
| T52 | układ ogrodu według referencji właściciela (przebudowa 15.10) | **MAPA-v3**, OWN, R01, R04 (wycinek), JS, CROP-pies (tylko płot, bez psa), SKALA(gemini-code), LAYOUT | tak |
| T53 | integracja zaimportowanych assetów z Inbox w całej grze | A01, A02, A03, A04, A05, R04, DIR, STYLE | tak |
| T07 | Basia, pełna czynność i powrót dłoni | JS:sb-people, R04 (wycinek), OWN | tak |
| T08 | Zdzisław i drugie pełne zachowanie | JS:sb-people, R07, R04 (wycinek) | tak |
| T09 | autonomiczne życie NPC i obsada stacji | OWN, R04, JS:sb-people | tak |
| T10 | kompaktowy HUD i kadr | OWN, R01, LAYOUT, JS, JS:2026-09-28, JS:pastel-ui, A02 | tak |
| T11 | wygodny dotyk i działania grupowe | JS:pastel-ui, JS:sb-panels, R04, JS | tak |
| T12 | dźwięki i reakcje oparte na zdarzeniach | A02, R04, przydatne-z-repo | — |
| T13 | tutorial i pierwsze trzy minuty | R01, LAYOUT, JS:halina-reference, JS:sb-rewards, R07 | tak |
| T14 | pierwsza sprzedaż i stragan | R04, JS:sb-estate, JS:sb-stall-house, A03, koncepcja | tak |
| T15 | bezpieczeństwo zapisu i przerwania | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T50 | przeniesienie banku testów JS do Unity Test Framework | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T16 | pełny odbiór wycinka w Editorze | cały indeks | tak |
| T17 | pierwszy aktualny Android i telefon | JS:2026-09-28, LAYOUT | — |
| T18 | pełny katalog i brakujące pola | A04, A01 | — |
| T19 | szybki i deterministyczny czas offline | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T20 | pogoda zastępcza, cache i bezpieczniki | JS:sb-help-weather, A02 | — |
| T21 | parcele i kamera większego ogrodu | **MAPA-v3**, OWN, R07, CROP-mapa | tak |
| T22 | dom, szklarnia i realne koszty | A05, A03, JS:sb-stall-house, JS:sb-estate, R04 (wycinek) | tak |
| T23 | fabuła, sąsiedzi i cele | R01, R07, JS:neighbor-avatars, JS:halina-reference | — |
| T24 | pełna symulacja i strojenie ekonomii | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T25 | kuchnia, piwniczka, warsztat | R06, R05, JS:sb-pantry, A03 | — |
| T26 | urządzenie i dekoracje | R04, A03, JS:sb-decor, JS:2026-09-28 | tak |
| T27 | mapa, wyprawy i las bez awatara | R07, CROP-mapa, R05, A03 | — |
| T28 | album, kolekcje i dostępność treści | R02, R07, R05, JS:sb-tabs, JS:pastel-ui | — |
| T51 | polska lokalizacja i odmiana plural.js | STYLE, JS:sb-settings, DIR | — |
| T45 | łowienie przy strumieniu przed premierą | R06, A03 | — |
| T29 | pasieka i łąka zapylaczy | A03, A02 | — |
| T30 | tygodniowy rytm i wystawy | R06, JS:sb-pantry, A03 | — |
| T31 | zwierzęta i spokojne minigry | R05, CROP-pies, JS:sb-animals, A04 | tak |
| T32 | ogród po długiej przerwie | JS:sb-rewards, R01 | — |
| T33 | mistrzostwo i ujścia monet D90+ | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T34 | optymalizacja Built-in i atlasów | dowody T52/T10/T53 (Docs/Evidence) | — |
| T35 | backend i warunki prawdziwej pogody | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T36 | wspólne IAP i weryfikacja | R04, JS:sb-tabs, JS:2026-09-28 | — |
| T37 | dobrowolne reklamy, zgody i Koło | R07, A02 | — |
| T38 | opcjonalna chmura i odzyskiwanie | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T39 | prywatność, licencje i usuwanie danych | JS:sb-settings | — |
| T40 | playtest docelowych odbiorczyń | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T41 | iOS, podpisy i urządzenie | JS:2026-09-28 | — |
| T42 | release candidate i komplet materiałów | OWN, R01, R04 | — |
| T43 | obsługa awarii i pierwszej aktualizacji | — (karta bez warstwy wizualnej; tylko „Dokumenty”) | — |
| T44 | herbaciarnia i współpraca z sąsiadami | A03, R06 | — |
| T46 | leśna polana i Kajtek | R05, A03, A01 | — |
| T47 | młyn i wzgórze pogody | A03, A02 | — |
| T48 | oranżeria, motylarnia i sezonowe paczki | A03, JS:sb-estate | — |

## Źródła poza repo (nie commitowane w całości)

- `Desktop\gra\ember-isles\docs\top1` na PC (1421 plików, ok. 356 MB): do repo trafił wybór plików `after-*` z 17 folderów restylingu 6.10 oraz `2026-09-28`. Pominięto `t3`–`t9`, `review` (73 MB), `style-variants` (odrzucone kierunki), pary `before-*`, logi i skrypty. Lista w audycie.
- `docs/art/BIBLIA_STYLU.md` i `art-source/style/palette.json` (36 kolorów) z repo JS: cytowane w planie, ale nie ma ich w lokalnej kopii ani pod przypiętym commitem `ef5bec06`. Do odnalezienia; do tego czasu obowiązują tokeny ze STYLE.
