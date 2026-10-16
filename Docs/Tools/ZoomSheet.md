# ZoomSheet — arkusz kontroli zoomu i kadru iPhone

`ZoomSheet` tworzy jeden PNG z widokami 100%, 50%, 25% oraz kadrami iPhone'ów. Kadry pokazują safe area, notch lub Dynamic Island i górny oraz dolny pas HUD. Opcjonalna analiza ważnych regionów ostrzega, gdy detal traci krawędzie lub kontrast, jest zbyt mały albo wpada pod zasłonę interfejsu.

Narzędzie tylko czyta PNG i zapisuje wyniki. Nie zmienia scen, importerów ani plików źródłowych.

## Uruchomienie

Unity wolno uruchamiać wyłącznie przygotowanym skryptem:

```bash
/workspace/koordynacja/asystent-narzedzi/zoom-sheet/unity-run.sh tests
```

Jeden zrzut:

```bash
/workspace/koordynacja/asystent-narzedzi/zoom-sheet/unity-run.sh exec \
  -executeMethod Ember.Quality.ZoomSheet.ZoomSheetCli.Run \
  -zsImage /ścieżka/zrzut.png \
  -zsOut /ścieżka/wyniki \
  -zsRegions /ścieżka/regiony.json \
  -zsFocus 540,1170 \
  -zsDevices "iPhone SE,Pro Max"
```

Wszystkie PNG bezpośrednio w katalogu:

```bash
/workspace/koordynacja/asystent-narzedzi/zoom-sheet/unity-run.sh exec \
  -executeMethod Ember.Quality.ZoomSheet.ZoomSheetCli.Run \
  -zsDir /ścieżka/do/zrzutów \
  -zsOut /ścieżka/wyniki
```

`-zsDir` nie skanuje podkatalogów i pomija istniejące pliki `*.zoomsheet.png`. `-zsImage` i `-zsDir` są wzajemnie wykluczające. `-zsOut` jest wymagany.

Bez `-zsFocus` kadr urządzenia jest wyśrodkowany. Punkt `x,y` jest podawany w pikselach źródłowego zrzutu, od lewego górnego rogu. Kadr jest przesuwany do granicy obrazu, jeśli punkt leży blisko brzegu.

Dostępne profile:

- `iPhone SE` — 375×667 pt, bez notcha;
- `Standard notch` — 390×844 pt, safe top 47, bottom 34, notch 30;
- `Pro Max` — 430×932 pt, safe top 47, bottom 34, notch 30;
- `Dynamic Island` — 393×852 pt, safe top 59, bottom 34, cutout 37.

Bez `-zsDevices` powstają wszystkie cztery kadry. Każdy profil ma pas HUD o wysokości 12% u góry i u dołu.

W Editorze wybierz `Tools/Ember/Quality/Zoom Sheet`, wskaż PNG i katalog wynikowy. Tryb menu działa bez pliku regionów.

## Format `regiony.json`

Współrzędne liczą się od lewego górnego rogu zrzutu. Szerokość i wysokość muszą być dodatnie, a cały prostokąt musi mieścić się w obrazie.

Zalecany format:

```json
{
  "regions": [
    { "id": "szyld_straganu", "x": 72, "y": 548, "w": 118, "h": 42 },
    { "id": "male_warzywa", "x": 91, "y": 593, "w": 54, "h": 38 }
  ]
}
```

Akceptowana jest też sama tablica:

```json
[
  { "id": "szyld_straganu", "x": 72, "y": 548, "w": 118, "h": 42 }
]
```

Identyfikatory muszą być niepuste i unikalne. Jeden plik regionów podany przy `-zsDir` jest stosowany do każdego zrzutu.

## Metryki i progi

Dla 50% i 25% narzędzie:

1. pomniejsza region filtrem pola;
2. powiększa go z powrotem filtrem biliniowym;
3. porównuje średnią energię krawędzi i odchylenie luminancji z oryginałem.

Domyślne progi:

| Kontrola | WARN | FAIL |
|---|---:|---:|
| Zachowana energia krawędzi | poniżej 50% | poniżej 30% |
| Zachowany kontrast | poniżej 50% | poniżej 30% |
| Mniejszy bok regionu na urządzeniu | poniżej 16 pt | poniżej 12 pt |
| Przecięcie HUD, cutoutu, obszaru poza safe area lub ekranem | — | zawsze |

Progi można zmienić:

```text
-zsWarnDetail 0.50
-zsFailDetail 0.30
-zsWarnContrast 0.50
-zsFailContrast 0.30
-zsWarnPoints 16
-zsFailPoints 12
-zsPanelWidth 430
```

Najgorszy wynik metryki, skali lub urządzenia staje się wynikiem regionu. Najgorszy region wyznacza wynik zrzutu. Brak pliku regionów nie blokuje arkusza: wynik opisuje wtedy tylko poprawne utworzenie paneli.

## Wyniki

Katalog `-zsOut` zawiera:

- `<nazwa>.zoomsheet.png` — arkusz bez tekstu na obrazie;
- `<nazwa>.zoomsheet.json` — wymiary arkusza, prostokąty paneli, cropy, skale, metryki i kolizje;
- `raport.md` — zbiorczy raport po polsku.

Ramki paneli są zielone dla PASS, pomarańczowe dla WARN i czerwone dla FAIL. Panel 100% ma zieloną ramkę, ponieważ jest punktem odniesienia. W kadrach obszar poza safe area jest przyciemniony, granica safe area zielona, pasy HUD pomarańczowe, a notch lub Dynamic Island czarny.

Kody procesu:

- `0` — żaden zrzut nie ma FAIL; WARN nie zmienia kodu;
- `1` — co najmniej jeden region ma FAIL;
- `2` — błąd argumentów, brak pliku, zły JSON lub nieczytelny PNG;
- `3` — zewnętrzny `unity-run.sh` zakończył oczekiwanie na RAM lub wolne Unity.

## Dołączanie do oceny sceny

Do każdej oceny sceny dołącz:

1. oryginalny zrzut;
2. odpowiadający mu `<nazwa>.zoomsheet.png`;
3. `<nazwa>.zoomsheet.json`;
4. `raport.md`;
5. użyty `regiony.json`, jeśli ocena obejmuje ważne detale.

Nie uznawaj PASS za ocenę artystyczną. Wynik potwierdza tylko zachowanie wskazanych metryk, rozmiar i brak kolizji z profilami urządzeń.
