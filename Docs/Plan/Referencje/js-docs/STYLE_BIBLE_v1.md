# Biblia stylu R01 — v1

Data: 2026-10-08 · status: pierwsza wersja robocza dla K1 · wzorzec nadrzędny: `docs/references/garden-storybook-2026-10-06/originals/R01-halina-dialogue.jpg`.

Ta biblia opisuje zasady tworzenia nowych zasobów. Nie zmienia istniejącego zapisu gry ani logiki rozgrywki. Wymiary K1 bierzemy z `layout-384x688.json`; podgląd referencyjny robimy w 384×688 CSS przy DPR 2.

## Kierunek

- Ciepła, ręcznie malowana ilustracja książkowa z wyraźnym, ciemnobrązowym konturem i miękkim światłem z lewej-góry.
- Sylwetki czytelne w małej skali telefonu; najważniejszy kształt przed detalem.
- Kwiaty bez twarzy i buziek. Postać Pani Haliny pozostaje zgodna z R01; nie projektujemy jej nowego wyglądu.
- W obrazach nie umieszczamy tekstu, cyfr, przycisków ani etykiet. Wszystkie napisy są prawdziwym, edytowalnym tekstem gry po polsku.
- Kamera świata jest stała. Sprite'y mają perspektywę zgodną z kamerą 2.5D, podstawę w punkcie gruntu i przezroczyste tło.

## Paleta interfejsu

Tokeny działają z `src/ui/garden/r01/tokens.css`; zmiany najpierw zapisujemy tutaj, potem w tokenach.

| Rola | Kolor |
|---|---|
| Główny tekst i tusz | `#55321b` |
| Miękki tekst | `#7b5a3c` |
| Kreska ilustracji | `#5c3a22` |
| Krem jasny | `#fffaf0` |
| Papier | `#fcf0d8` |
| Papier cień | `#f2e2c0` |
| Rant piaskowy | `#dcc296` |
| Zieleń | `#68aa45` |
| Złoto/pomarańcz | `#eca63e` |
| Błękit | `#4c98d2` |
| Czerwień | `#e4513a` |
| Fiolet | `#cbb0e2` |
| Brzoskwinia | `#fbd2ac` |

## Liternictwo i układ

- Nagłówki: Baloo 2, 700–800; dłuższy tekst: Atkinson Hyperlegible Next.
- Opcja „Czytelny krój” przełącza tekst na Atkinson Hyperlegible Next bez zmiany treści ani układu interakcji.
- Tekst podstawowy minimum 16 px CSS; kontrast tekstu minimum 4,5:1; cele dotykowe minimum 52 px.
- Kremowa pigułka podpisu jest mała i wtórna wobec ilustracji. Nie zmniejsza celu dotykowego.
- Wierność układu K1 mierzymy tolerancją ±6 px według `layout-384x688.json`.

## Kreska, światło i materiały

- UI: ciepła zewnętrzna kreska około 3 px CSS; jasny wewnętrzny rant około 1,5 px. Kreska może delikatnie zmieniać grubość przy zaokrągleniach.
- Świat: kreska około 1–1,5 px CSS, z zachowaniem czytelnego obrysu przy skali telefonu.
- Światło z lewej-góry; umiarkowany gradient 8–12%, pojedynczy miękki blik, ciepły cień pod obiektem.
- Naklejki: biała obwódka około 3 px CSS, miękki cień, nieregularna krawędź i czytelny środek.
- Cienie świata są miękkimi plamami sprite'ów lub ilustracji, nie twardymi mapami cieni dla przeniesionych obiektów.
- Tryb ciemny ma własną paletę papieru, tuszu i sprite'ów. Nie osiągamy go samym przyciemnieniem całej sceny.

## Sprite'y i animacja

- Źródłowy sprite: PNG/WebP z alfą, minimum 2× rozmiaru na ekranie; nazwa opisuje obiekt i wariant.
- Punkt zaczepienia zapisujemy w metadanych; obiekt sortuje się według współrzędnych gruntu, a pole dotyku nadal pochodzi z istniejącej encji gry.
- Każdy obraz ma wpis w `asset-registry.json`: źródło, narzędzie/autor, data, licencja lub warunki użycia, rozmiar, przeznaczenie i status akceptacji.
- Ruch ma wspierać stan obiektu. Kołysanie i wyskok są krótkie, wyłączalne przez „Mniej ruchu”; żadnego ciągłego dekoracyjnego migotania.
- Przejście na sprite odbywa się całymi kadrami. Nie uznajemy mieszanego prototypu za gotową oprawę.

## Bramki akceptacji

Każdy obszar K1 dostaje ocenę dyrektora artystycznego za wierność, rzemiosło i spójność — każda minimum 8/10. Czytelność jest bramką bez punktów: tekst ≥16 px, kontrast ≥4,5:1, cele dotykowe ≥52 px oraz działające warianty ciemny, duży tekst i poziomy. Wątpliwość oznacza FAIL.

