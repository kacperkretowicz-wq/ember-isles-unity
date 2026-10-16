# Skala, zoom i rozplanowanie – v3 (wzorzec: Hay Day)

Główny wzorzec układu i skali to Hay Day (decyzje właściciela 14:50 i 14:57). Stylistyka i kolory pochodzą z naszych referencji: Wybrane_Gemini_15-10, OWN, R01–R07. Animacje mają być w duchu Cats & Soup.
Szkic bazowy: `szkic-wlasciciela-14-47.jpg`. Na środku ogrodzona działka-romb, mały dom z grządkami, a na zewnątrz długie, kręte ścieżki.

## 1. Research – wnioski z liczbami
| Gra | Co bierzemy | Liczby / źródło |
|---|---|---|
| **Hay Day** | Farma to prostokątna działka w kratkach izometrycznych. Budynki są przesadnie duże względem pól. | Główna część farmy 99 × 32 kratki, boczna 65 × 42 (r/HayDay, liczone przez graczy); ok. 3090 kratek do zabudowy. Piekarnia 3×3, mleczarnia 4×4, cukrownia 2×2 (Hay Day Wiki, *Production Buildings List*). Pole uprawne ok. 2×2 kratki, a dom farmera wyraźnie większy od kilku pól: **szacunek** z mapy wiki *Farm Map* (dom ≈ 1,1× szerokości grupy 3×3 pól lawendy). |
| Hay Day | Rozbudowa terenu | Działki kupuje się od poziomu 22 za akty, młotki i paliki; kolejne działki są coraz droższe; odblokowuje się sąsiadujące z już otwartymi (Wiki *Expansion/Farm*). Przeszkody usuwa się narzędziami: siekiera (krzew, małe drzewo), piła (duże drzewo), dynamit lub TNT (kamienie), łopata (bajorko), od poziomu 5 (Wiki *Supplies*). Zamknięta działka ma kamienną obwódkę i stoją na niej drzewa i głazy (*Plot Locked.png*). |
| Hay Day | Mapa wokół farmy | Z farmy wychodzą drogi do osobnych obszarów: „To the Fishing Lake”, „To the Town”, a także do Doliny (Wiki *Farm*). |
| Hay Day | Zoom i kamera | Oddalenie jest ograniczone; całej farmy nie widać na jednym ekranie, nawet w trybie edycji (r/HayDay 2023–2025). Zakres to **szacunek ok. 0,6–1,6×** wobec domyślnego. |
| Stardew Valley | Zakres zoomu | 75–200%, krok 5%, domyślnie 100% (Stardew Wiki, *Options*). |
| Township | Odblokowanie terenu | Działka z ceną w monetach, wymaganą populacją i narzędziami (łopaty, siekiery, piły). Mgła występuje tylko w ekspedycjach i znika za energię (Playrix Help Center). |
| Gardenscapes | Odsłanianie | Nowe obszary otwierają zadania i gwiazdki; chmury usuwa się w poziomach (Playrix Help Center). |
| Pozostałe tytuły (Family Island, Merge Mansion, Pocket Camp, Big Farm) | — | Nie badane szczegółowo z braku czasu; wzorcem jest Hay Day. |

Wniosek: tak jak w Hay Day, start to jedna działka z domem i kilkoma polami oraz dużą ilością wolnego miejsca w obrębie granicy. Teren za granicą zakrywają przeszkody (drzewa, krzewy, kamienie), a u nas dodatkowo mgła (r.5: „mgła 600 ms”). Ścieżki wychodzą do podpisanych miejsc.

## 2. Przyjęte proporcje
Kontrola krzyżowa według SKALA z `gemini-code` §2: dom 3,8u, drzewo 2,4u, postać 1,45u, stół i studnia 1,1u, rabata i płot 0,75u.

| Obiekt | Wcześniej | v3 |
|---|---|---|
| Rabata | 2×2 kratki, ok. 183 px szer. (zoom 1,0) | **bez zmian** (decyzja właściciela) |
| Dom | ok. 230 px szer. ≈ 1,3 rabaty | **ok. 400 px szer., podstawa 4×4 kratki ≈ 2,2 rabaty (1,74×)**; wysokość ≈ 2,6× postaci (SKALA 3,8/1,45) |
| Postać (Basia) | ok. 150 px wys. | bez zmian (≈ 0,38 domu) |
| Drzewo w lesie | — | 160–205 px (≈ 0,6 wysokości domu, SKALA 2,4/3,8) |
| Stragan | — | ok. 170 px (≈ 0,4 domu) |

Działka 1 (parcela „Przytulna działka”) ma 20 × 20 kratek, czyli 400 kratek. Zajmują ją:
- dom: 16 kratek;
- 24 rabaty: 96 kratek (4 bloki 3×2);
- szklarnia: 16 kratek;
- stragan i stół.

Wolnego pola zostaje ok. 60%. To miejsce na dekoracje z Urządź (T26), a także cel każdego zakupu.

## 3. Zoom i kamera (propozycja do T21/P05A)
Wartości zoomu:
- **1,0 (start i praca):** okno 9:19,5 obejmuje 11,8 × 33 jednostki, czyli dom, 6 rabat, stragan, Basię i fragment płotu (r.5: 6–10 rabat w kadrze).
- **1,4 (maksymalne przybliżenie):** do precyzyjnej pielęgnacji.

Przybliżenie: dopóki zoom ≥ 0,45, kamera trzyma się działki 1 z marginesem 2 kratek. To spełnia życzenie właściciela, że przybliżenie obejmuje tylko ogrodzoną część.

Oddalenie (Całość):
- przy zoomie **0,25** cała mapa 48 × 136 jednostek mieści się na 1 ekranie;
- ten widok służy tylko orientacji (r.5);
- dotknięcie miejsca przesuwa kamerę w 350 ms (P05A);
- dotknięcie kłódki pokazuje warunek odblokowania, jak tabliczka działki w Hay Day.

W portrecie cała działka mieści się na szerokość już przy 0,30. Dlatego osobny poziom „Działka” nie jest potrzebny, a między 0,45 a 0,25 kamera płynnie przechodzi w Całość.

## 4. Układ mapy (każdy element ma źródło w planie)
**Środek: działka 1** (r.3.3, T21, szkic 14:47):
- dom (r.3.3, T22);
- 6 pustych rabat (T02/T52, ustalenia 11:12);
- stół z Basią (T02/T07, D04);
- stragan (T14);
- fundament szklarni L1: 420 / poziom 5 (r.3.3, T22);
- miejsca na pary 2–9 w cenie 40…360 (r.2.2, T21);
- 4 bramy.

**Ścieżki od bram:**
- **NE:** do **Okolicy** (mapa wsi z 7 punktami, r.5/T27). Po drodze **Łąka sąsiadki** (parcela 2: 900 / poziom 8), a na niej po premierze Pasieka (poziom 12) i Herbaciarnia (poziom 16).
- **NW:** do **Zagajnika za domem** (parcela 4: 5500 / poziom 19, 6 drzew; po premierze Oranżeria, poziom 45). Ścieżka prowadzi dalej do **Wzgórza Wiatrakowego** (poziom 35).
- **SE:** do **łowiska przy strumieniu** (poziom 5 + rozdz. 3, T45, 1.0), dalej do **Pola przy strumieniu** (parcela 3: 2600 / poziom 13) z **Przystanią nad Stawem** (poziom 24, parcela 3 według r.5). Ścieżka biegnie dalej w dół do **Starego Młyna Wodnego** (poziom 30).
- **SW:** przez Las do **Leśnej Polany** (poziom 20, „wejście przez Las”).

Wszystkie ceny, poziomy i materiały pochodzą z r.3.3 i r.5. Liczby z r.5 mają status zał. do T24.

**PROPOZYCJE spoza planu:**
- geometria i przebieg ścieżek;
- miejsca bloków B, C i D, straganu i szklarni w działce;
- krzewy i kamienie na zamkniętych parcelach (wzór Hay Day).

Studnię, latarnie, kamyki i krzaki bez celu usunięto z działki (uwaga właściciela 14:47). Psa nie ma (T31).

## 5. Styl i animacje
- **Rysunek i paleta:** nasze referencje i STYLE: kontur #5c3d2e, światło z lewej u góry, pastelowa zieleń. Nie przenosimy nasyconych kolorów Hay Day.
- **Animacje w duchu Cats & Soup:**
  - miękkie, zapętlone czynności postaci (oddech, mruganie, praca dłoni przy stole);
  - drobny ruch otoczenia (kołysanie liści, falowanie wody, para, motyle);
  - łagodne easing i brak gwałtownych skoków kamery;
  - mgła opada w ok. 600 ms (r.5);
  - pojawienie się obiektu w ok. 450 ms ze sprężystym „squash & stretch”;
  - nic nie migocze ani nie ponagla (D14).

## 6. Pliki i metoda
- `makieta-v3-mapa-oddalona.png` (1080×2340): widok Całość w stanie startowym, z mgłą, kłódkami i dokiem.
- `makieta-v3-start.png` (1080×2340): zoom 1,0 z HUD i dokiem z buildu T52.
- `architektura-mapy-v3.png`: plan z legendą, źródłami i kadrami zoomu.
- `src/layout_v3.py`, `src/v3mock.py`, `src/v3plan.py`: wspólna geometria i skrypty.
- `ref/`: kopia Wybrane_Gemini_15-10. `hayday/`: mapy z Hay Day Wiki do analizy.

Makiety to kolaże prawdziwych sprite'ów gry: dom z warstw `house-*`, rabaty, Basia ze stołem, stragan, drzewa, ule, pergola, kamienie, krzewy. Fundament szklarni i paliki są rysowane proceduralnie, a mgła i trawa są wzorowane na szkicu właściciela. Generowania obrazów nie ponawiano (limit 0).
