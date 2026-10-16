# W4 — stragan L1 i tabliczka z kłódką

Zlecenie właściciela 16.10.2026; nowe autorskie rastry narysowane proceduralnie
w Python/Pillow, bez generatorów, API, kredytów i nowych pakietów.

```bash
python3 Tools/W4Assets/draw_assets.py --review /workspace/koordynacja/review/w4-assets
```

Skrypt odtwarza cztery PNG RGBA 512×512, ich `.meta`, manifest pochodzenia
i trzy podglądy. Powtórne wywołanie zastępuje wyłącznie te własne wyniki.
Oryginały kurnika i domu służą do odczytu palety, bez zmiany ich pikseli,
importerów ani licencji. Manifest zapisuje hashe, współrzędne próbek kolorów,
unikalne stabilne GUID, pivoty oraz granice alfy. Zieleń warzyw pochodzi z domu.
Nowy kontur: `#5c3d2e`; światło z lewej góry, cień w prawo i dół.

Stragan ma prostą drewnianą konstrukcję L1, kremowo-terakotową markizę
i trzy skrzynki: pomidory, marchew, sałata. Warzywa bez twarzy.
Tabliczka ma kłódkę po lewej i pusty obszar na liczbę po prawej;
jego poligon jest w `manifest.json`. Liczby i ceny dodaje później UI.

Obiekt i odpowiadający mu `_shadow` mają identyczne płótno, pivot i PPU=100;
nakłada się je bez przesuwania. Cienie mają maksymalną alfę 69/255 i 70/255
(≤0,28). Importer bazuje na sąsiednim `w7-stall-l2_2x-567b5be232a1.png.meta`:
Sprite Single, Full Rect, bilinear, clamp, bez mipmap i kompresji.
Zmiany wymiarów i pivotów dotyczą wyłącznie nowych plików.

Rzut gruntu assetów: dokładnie **2:1** (125:62,5). Pochodna siatka W1
zachowuje dotychczasowe H/T=0,65, dopasowane do oryginalnych grządek.
Niniejsze zadanie nie zmienia tej kalibracji ani mapy v3.

Dowody i bieżące wyniki integracji W1:
`/workspace/koordynacja/review/w4-assets/STATUS.md`.
