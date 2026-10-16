# Polerka scen W1/W2 — narzędzia offline

Uruchomienie z katalogu repo:

```bash
python3 Tools/Polish/polish.py --scene W2 --render /ścieżka/telefon.png --out /ścieżka/nowy-wynik
```

Python 3.10+, NumPy i Pillow. Testy zbiera pytest. Narzędzie nie uruchamia Unity,
nie wykonuje skryptów sceny, nie korzysta z sieci ani API, nie zmienia scen,
importerów, planów ani mapy v3. Zapisuje wyłącznie nowy katalog `--out`.
Istniejący katalog powoduje błąd; aby porównać kolejne analizy, wskaż kolejną nazwę.

## Wejścia i kamera

- **W2:** domyślny root `/workspace/wt-w2-budowa`, dane
  `Tools/SceneLoop/W2/Composition/{w2.plan.json,w2.registry.json,build.json}` oraz
  zapisana `Assets/Scenes/W2/W2Farma.unity`. Odczytywane są rzeczywiste transformy
  hierarchii, aktywność, tint, skale rendererów, pozycje obiektów i cieni,
  footprinty oraz pivot/PPU z `.png.meta`. Bounds i dolny profil wynikają z alfy PNG.
  Dodatkowe obiekty zapisanej sceny są uwzględniane także wtedy, gdy ich ID usunięto
  z nowszego planu. Obiekty obecne wyłącznie w planie są nieaktywne w analizie sceny.
- **W1:** root `/workspace/wt-w1-r4`; `renderchek.json` obok PNG podaje dokładną
  rewizję planu/rejestru, kamery i zmierzone bounds. Uwzględniane są wszystkie
  zmierzone obiekty, również proceduralne. Profil sprite’a jest wyliczany z rejestru
  i przesuwany do zmierzonej kotwicy. Cienie mają przybliżenie elipsą z mierzonych
  bounds; taki pomiar ma niższą wiarygodność niż izolowana alfa.
- `--view start|calosc|dzialka`: wybór kadru, domyślnie z nazwy PNG. W1 korzysta
  z zapisanych kamer. W2 start korzysta z kamery sceny, Całość odtwarza algorytm
  `W2ReviewRunner`: bounds aktywnych obiektów + margines 1,2u. Rekonstrukcja wymaga
  sceny odpowiadającej renderowi. **Nie stosujemy dopasowania kamery do samych kolorów.**
- `--camera camera.json`: jawne `{"center":[0,-6.5],"ortho":24.916666}`.
  Układ świata: X w prawo, Y w górę, ortho = połowa wysokości. Piksele PNG: lewy
  górny róg, Y w dół. PPU renderu = wysokość PNG / (2 × ortho), zatem przeskalowane
  PNG zachowują poprawną geometrię, jeśli nie zmieniono proporcji ani kadrowania.
- `--root`, `--plan`, `--registry`, `--build`, `--scene-file`, `--measurements`
  pozwalają wskazać inne kopie tych samych formatów. `--asset-overlay DIR` preferuje
  pliki w `DIR/Assets/...`, uzupełniając brakujące z roota; służy do masek z kopii
  dowodowej. `--source-note` zapisuje informację o rewizji i znanych rozbieżnościach.

Odczyt YAML jest celowo ograniczony do serializowanych komponentów używanych przez
W2. Obsługuje hierarchię 2D, translację, skalę i rotację Z. Stripped prefab i rotacja
3D wymagają eksportu JSON. Nie rozwiązuje zależności prefabów, animacji, runtime,
mesh deformation ani niestandardowych shaderów. Sprite sheet bez eksportu jest
zgłaszany jako ograniczenie. Dla obsługiwanych sprite’ów wymagany jest tryb Single.

## Co mierzymy

1. **Kontakt (`ground.json`):** dla każdego aktywnego obiektu: pozycja, pivot,
   bounds, dolny profil alfy (próg 16/255), offset środka i zapisanej kotwicy cienia
   względem podstawy, udział próbek podpartych cieniem. Podstawę stanowi dolne 18%
   wysokości widocznej alfy; tolerancja domyślnie 0,06u. Udział <60% tworzy kandydata
   `shadow_detached`. Brak maski i bounds przy istniejącym transformie daje
   `shadow_unmeasurable`, nigdy pozytywny pomiar. Próbki sprawdzają alfę cienia w sąsiedztwie, więc dziury
   wewnątrz jego bounds nie są uznawane za podparcie. Osobne reguły: brak cienia,
   pivot ponad podstawą (>15% wysokości), wyjście footprintu poza teren, podstawa
   lub rezerwacja gruntu na ścieżce, overlap rezerwacji i bounds sprite’ów (>30%
   mniejszego pola). Drogi to odcinki o szerokości w siatce logicznej, także ukośne.
   Relacja parent–child jest wyłączona z kolizji. W1 ma siatkę 1×0,65, W2 1×0,5.
2. **Powtórzenia (`repetition.json`):** SHA256 sprite’a + tint zaokrąglony do 0,01
   + skala do 0,001 w promieniu `--radius` (domyślnie 3u). Dla skupisk porównujemy
   translacyjne sygnatury do 8 sąsiadów, co najmniej 3 obiektów, kwant 0,15u;
   kopie muszą być rozdzielone o ponad 2R. Na PNG porównujemy całe widoczne wycinki
   obiektów oraz regularne okna niezależne od danych sceny. Deskryptor 12×12 RGB,
   podobieństwo = 1 − średni bezwzględny błąd kanałów / 255; domyślny próg
   `--similarity .96`. Porównujemy zbliżone proporcje; pomijamy jednolite pola,
   niepełne wycinki i wycinki zachodzące na siebie. To prosty detektor podobieństwa,
   bez modelu ML, bez odporności na obrót i zmianę oświetlenia.
3. **Paleta (`palette.json`):** histogram RGB 16³, do 6 deterministycznych klastrów
   ważonych powierzchnią. Odległość CIE76: euklidesowa w CIELAB, sRGB/D65;
   symetryczna ważona odległość do najbliższych klastrów. Dodatkowo odległość
   histogramów (total variation). Raport zachowuje porównanie z **każdą** referencją,
   a dla każdej kategorii wskazuje najbliższą. Tint to propozycja mnożnika sRGB
   ograniczonego do ±20%, wyliczona z centroidów; podajemy ΔE centroidu przed/po.
   Nie jest stosowany do sceny ani renderu.
4. **Powiększenia:** cały PNG dzielimy bez luk na kadry `--tile 256`. Każdy ma
   numer i prostokąt źródłowy w `frames.json`, rzeczywiste powiększenie nearest
   2× i 3× z nakładkami. Strony po 12 kadrów chronią pamięć. Ostatnie kadry mogą
   być mniejsze; nie rozciągamy ich. `contact-sheet.png` jest indeksem wszystkich
   numerów i nie służy do pomiaru ostrości.

**Wyniki to kandydaci do oceny okiem, status `REVIEW_REQUIRED`.** Pivot w środku
izometrycznego rombu, regularne rabaty/płot, stykanie koron drzew i brak cienia
obiektu płaskiego bywają celowe. Offset środka cienia może wynikać z kierunku rzutu;
sam offset nie oznacza lewitacji. Bounds nie stanowią dowodu kolizji alfy ani błędu
sortowania. Nie przyznajemy artystycznego PASS/FAIL i nie zastępujemy LayoutValidatora.

## Kategorie palety i referencje

Na renderze maska obiektów pochodzi z rzutowanej alfy, dla geometrii proceduralnej
z bounds. W2 drogi pochodzą z zapisanej alfy wygenerowanego rastra; W1 z korytarzy
planu. Pozostałe widoczne piksele należą roboczo do trawy, więc niezarejestrowane
UI, woda lub mgła mogą ją zanieczyścić. Każdą maskę zapisujemy do wglądu.

`--masks DIR` zastępuje ten podział trzema maskami w rozmiarze PNG:
`grass.png`, `roads.png`, `objects.png` (L >127 = wybrane). Maski muszą być rozłączne;
mogą pozostawić piksele niewybrane. Przezroczyste piksele renderu są pomijane.

Domyślne referencje: obrazy w
`/workspace/koordynacja/t52-delivery/ArtDirection/References/` i repo
`Docs/Plan/Referencje/js-top1/**/after-*.png`. `--reference FILE_OR_DIR` można podać
wielokrotnie, aby zawęzić zestaw do właściwego stylu lub sceny. Referencje są
dzielone **heurystyką koloru** (zieleń / jasne ciepłe powierzchnie / reszta),
bez modelu segmentacji: drewno może trafić do dróg, liście do trawy, UI do obiektów.
Paski palet pokazują najlepiej pasującą referencję dla każdej kategorii; to wskazówka
kolorystyczna, nie automatyczny wybór wzorca artystycznego. Pliki nieczytelne,
w tym wskaźniki LFS, są jawnie wymieniane w `skipped_references`.

## Pliki wyjściowe

| Plik | Zawartość |
|---|---|
| `manifest.json` | Hashe renderu, planu, rejestru, sceny, assetów i kodu; kamera, parametry, ograniczenia i liczności |
| `scene-data.json` | Znormalizowane dane użyte w analizie; możliwe ponowne wejście `--data` |
| `ground.json`, `ground-mask.png`, `legend.png` | Pomiary obiektów, kandydaci i przezroczysta maska oznaczeń |
| `repetition.json`, `repetition-heatmap.png` | Pary danych, kopie skupisk, pary wycinków i mapa powtórzeń |
| `palette.json`, `palette-strips.png`, `palette-heatmap.png` | ΔE76, histogramy, klastry, propozycje tintu; heatmapa 0–30 ΔE |
| `mask-grass.png`, `mask-roads.png`, `mask-objects.png` | Użyte podziały renderu, biały = wybrane |
| `annotated.png`, `contact-sheet.png`, `zoom-2x/`, `zoom-3x/`, `frames.json` | Przegląd wszystkich kadrów z numerami i nakładkami 1–3 |
| `RAPORT.txt` | Krótkie polskie podsumowanie i ograniczenia |

Heatmapy są RGBA: zero jest przezroczyste, mocniejszy sygnał zwiększa czerwony kolor
i krycie do 75/255. Na `annotated.png` nałożone są obie mapy ciepła i maska kontaktu.
Zachowujemy oryginalne PNG wejściowe bez zmian. Etykiety ID na nakładce dotyczą
oderwania cienia, wyjścia poza teren i podstawy na drodze; pozostałe oznaczenia
są kolorowe, aby gęste lasy pozostały czytelne. Każdy obiekt ma pełne ID w JSON.
Zmiana hasha wejścia podczas analizy przerywa publikację całego zestawu.

## Własny eksport JSON

`--data scene.json` pomija adaptery W1/W2. Przykład minimalny:

```json
{
  "camera": {"center": [0, 0], "ortho": 10},
  "terrain": [-20, -20, 20, 20],
  "grid": {"tile_width": 1, "tile_height": 0.5},
  "paths": [{"id": "P1", "punkty": [[0,0],[4,0]], "szerokosc_kafelki": 0.6}],
  "objects": [{
    "id": "tree-1", "active": true,
    "sprite": "/absolutna/sciezka/tree.png",
    "position": [0, 0], "pivot": [0.5, 0.1],
    "bounds": [-1, 0, 1, 3], "profile": [[-0.2,0],[0,0],[0.2,0]],
    "footprint": [-0.2,-0.2,0.2,0.2], "scale": [1,1], "tint": [1,1,1,1],
    "shadow": {"center": [0,0], "bounds": [-0.5,-0.1,0.5,0.1], "active": true}
  }]
}
```

`position`, `bounds=[left,bottom,right,top]`, `profile`, cień i opcjonalne `contact`
są w świecie Y-up. Footprint, terrain i punkty dróg są w siatce logicznej.
Opcjonalne `matrix` obiektu/cienia to macierz afiniczna 3×3: piksele PNG Y-down →
świat Y-up. Cień z `asset` i `matrix` mierzymy alfą; z samym bounds — elipsą.
Nieznany sprite proceduralny nie jest traktowany jako wspólny identyczny wariant.
ID muszą być unikalne, współrzędne skończone. Przy zmianie kadru podaj `--camera`.

## Testy i odbiór

```bash
python3 -m pytest Tools/Polish/tests -q
# Ten sam zestaw można uruchomić bez instalacji pytest:
python3 -m unittest discover -s Tools/Polish/tests -v
```

Testy obejmują błędne i poprawne kontakty alfy, pivot, teren, ścieżki ukośne,
overlap/parent, promień/warianty/hash sprite’a, translacyjne kopie skupisk,
powtórzenia renderu, znane wartości CIELAB, maski, tint, transformy Unity,
obiekty sceny spoza planu, pomiary W1, pełne pokrycie arkuszy oraz CLI end-to-end,
Unicode, parametry i ochronę przed nadpisaniem. Nie wymagają Unity ani zasobów repo.

Wyniki rzeczywistych uruchomień i dokładne komendy znajdują się w
`/workspace/koordynacja/review/polerka/`. Brak PNG w `odbior-r12*` musi być jawnie
opisany przy analizie starszego renderu; taki wynik nie jest odbiorem r12.
