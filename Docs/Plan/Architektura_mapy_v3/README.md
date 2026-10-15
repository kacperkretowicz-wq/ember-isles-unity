# Architektura mapy v3 — ZATWIERDZONE 15.10.2026 15:12

**Status: ZATWIERDZONE przez właściciela 15.10.2026 o 15:12 (Europe/Warsaw):** „w końcu układ jest git, brawo”.

Od tej chwili ten folder jest **nadrzędnym wzorcem układu mapy i działki** dla T52 (przebudowa #12), T21 (parcele i kamera) oraz kart pokrewnych (T10 kadr, T22 dom i szklarnia, T26 Urządź, T27 Okolica). Jeśli starsze kryteria z OWN (`Referencje/T52/07-owner-ref.jpg`) są sprzeczne z v3, np. co do położenia i wielkości domu albo układu rabat, **obowiązuje v3**. OWN i R01/R04 zostają wzorcem stylu i charakteru.

## Pliki

| Plik | Co przedstawia |
|---|---|
| `makieta-v3-start.png` (1080×2340) | Widok startowy przy zoomie 1,0 z HUD i dokiem: większy dom, 6 pustych grządek w siatce 2×3, Basia ze stołem, stragan, fragment płotu działki |
| `makieta-v3-mapa-oddalona.png` (1080×2340) | Widok „Całość” przy zoomie 0,25 w stanie startowym: ogrodzona działka w środku, 4 bramy, kręte ścieżki, miejsca do odblokowania z kłódkami, las i mgła na obrzeżach |
| `architektura-mapy-v3.png` | Plan z legendą: strefy, co jest stałe, co przestawia się w Urządź, co i na jakim poziomie się odblokowuje (ceny i poziomy ze źródłem w planie), kadry zoomu |
| `skala-v3.md` | Analiza skali (Hay Day, Stardew, Township, Gardenscapes), przyjęte proporcje, zoom i kamera, układ mapy ze źródłami, styl i animacje |
| `szkic-wlasciciela-14-47.jpg` | **Szkic koncepcji właściciela (14:47)**: baza całej v3 |
| `grzadki-ok-dom-za-maly.png` | Uwaga właściciela do makiety v1: wielkość i rozłożenie grządek OK, dom za mały, przypadkowe obiekty do usunięcia |
| `wzor-wlasciciela-13-07.jpg` | Wcześniejszy wzór właściciela (13:07): więcej przestrzeni, dłuższe ścieżki, lasy na obrzeżach |

## Kluczowe liczby

- **Dom:** podstawa 4×4 kratki, ok. 400 px szerokości przy zoomie 1,0, czyli **~1,74×** względem wcześniejszego (≈ 2,2 szerokości rabaty). Wysokość ≈ 2,6× postaci.
- **Grządki:** 6 grządek po 2×2 kratki w siatce **2×3, jak na makiecie v1** (wielkość i rozstaw bez zmian). Start = 6 PUSTYCH grządek (decyzja 15.10 11:12). W 1.0 maksymalnie 24 grządki (4 bloki 3×2), +16 po premierze.
- **Działka 1 („Przytulna działka”):** **20×20 kratek** (400). Dom zajmuje 16 kratek, 24 rabaty 96, szklarnia 16, do tego stragan i stół. Ok. 60% zostaje wolne pod Urządź (T26).
- **Zoom:** **1,0** = start i praca (6–10 rabat w kadrze, r.5). **1,4** = maksymalne przybliżenie. **0,25** = Całość (cała mapa 48×136 j. na jednym ekranie, widok orientacyjny). Dotknięcie miejsca przesuwa kamerę w 350 ms.
- **Kamera:** przy zoomie **≥ 0,45** trzyma się działki 1 (margines 2 kratek). Przybliżenie obejmuje więc tylko ogrodzoną działkę, a poniżej 0,45 kamera płynnie przechodzi w Całość.
- **4 bramy i miejsca z planu** (ceny i poziomy z r.3.3 i r.5 biblii):
  - **NE:** Okolica (T27) przez Łąkę sąsiadki (parcela 2: 900 / poziom 8).
  - **NW:** Zagajnik za domem (parcela 4: 5500 / poziom 19), dalej Wzgórze Wiatrakowe.
  - **SE:** łowisko przy strumieniu (T45), Pole przy strumieniu (parcela 3: 2600 / poziom 13), Przystań, Stary Młyn.
  - **SW:** przez Las do Leśnej Polany.
  - **W działce:** szklarnia L1 (420 / poziom 5) oraz pary grządek 2–9 w cenie 40…360.

## Zasady

- **Hay Day = wzór układu i skali** (działka z domem i polami, dużo wolnego miejsca, przeszkody na zamkniętych działkach, drogi do podpisanych miejsc).
- **Styl i kolory = nasze referencje** (OWN, R01–R07, STYLE_BIBLE_v1, kontur `#5c3d2e`). Nasyconych kolorów Hay Day nie przenosimy.
- **Animacje w duchu Cats & Soup:** miękkie, zapętlone czynności, drobny ruch otoczenia, łagodne easing, mgła ok. 600 ms, nic nie ponagla (D14).
- **Bez przypadkowych obiektów:** każdy obiekt ma funkcję albo źródło w planie. Studnię, latarnie, luźne kamyki i krzaki bez celu usunięto z działki. Bez psa i zwierząt (T31). Bez postaci gracza. Bez buziek na roślinach.
- **Propozycje spoza planu są oznaczone** (w `skala-v3.md` §4 i na planie): geometria ścieżek, położenie bloków B/C/D, straganu i szklarni w działce, przeszkody na zamkniętych parcelach. Ceny, poziomy i liczby pochodzą z planu.

## Odrzucone wersje (kontekst, poza repo)

- **v1** (13:00): prostokątny plan i makiety. Odrzucona: „tragedia, jakby nie rozumiał”; mała mapa, mały dom, przypadkowe obiekty.
- **v2** (13:20): wielka mapa według wzoru 13:07, ale z własnym rozkładem stref. Odrzucona: „nie zgadzam się na ten plan”. Właściciel narysował własny szkic (14:47).

## Pliki pomocnicze (poza repo)

Skrypty geometrii (`src/layout_v3.py`, `v3mock.py`, `v3plan.py`), kopie inspiracji (`ref/`, wybrane 1, 6 i 8) oraz materiały Hay Day Wiki (`hayday/`) leżą na boxie koordynatora w `/workspace/review/architektura/v3/`. Nie są commitowane.
