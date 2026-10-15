# Sąsiedzi i prośby — 2026-10-06

## Wdrożone

- Halina korzysta z dokładnego oryginału R01, z oryginalną ramką. JPEG nie został przerysowany ani przekodowany; źródło i SHA w `../halina-reference-2026-10-06/asset-manifest.json`.
- Siedem pozostałych portretów wygenerowano w stylu R01: Zdzisław, Basia, Marek, Krysia, Sołtys, Ania, Edward. Role i nazwy pochodzą z istniejącej gry. Portrety są widoczne w kartach mieszkańców i ich prośbach, zamiast ogólnej ikony zadania.
- Jeden niezmieniony atlas PNG, viewporty SVG z marginesem wykluczającym fragment sąsiedniego ramienia. Marginesy poziome po 20 px (Ania: lewy 60 px) i jawny clipPath zapobiegają wyświetlaniu sąsiedniej komórki w pustych bokach viewportu. Nie edytowano bitmapy. Halina pozostaje osobnym oryginałem.
- List pokazuje powitanie, najbliższe prawdziwe zadanie, postęp i listę z oznaczeniem wykonanych kroków. Pełny list/winieta pozostają rozwijane. Prośby mają rozwijany istniejący opis i zachowują przypinanie/odbiór.
- Dekoracyjna latarnia z nagłówka panelu ukryta, aby nazwa Kroniki mieściła się także w ciemnym motywie; latarnie w treści listów pozostają.

## Podglądy i build

`gallery.png` to plansza przeglądowa ośmiu portretów, nie screenshot rozgrywki. `after-*.png` to siedem kadrów działającej gry: karty sąsiadów, Basia/Marek, Krysia/Sołtys, Ania/Edward, prośby, duży tekst, ciemny list. `capture.mjs` zapisuje kadry i metadane bez asercji, bez wykonywania rozmowy/podarunku/odbioru. Tymczasowy fixture `?qa=store`, Chromium/SwiftShader, DPR1, południe, wstrzymana symulacja. Wyniki w `after-report.json`; build w `build.log`.

Nie dodawano ani nie uruchamiano testów. Kadry nie potwierdzają wszystkich akcji, dostępności czy FPS fizycznego telefonu. Nie zmieniono postaci 3D, logiki relacji, zadań ani zapisu. Cała oprawa gry nadal wymaga dalszych partii.

## Koszt i pochodzenie

Atlas 1774×887: 2 000 841 B; Halina 768×1376: 788 657 B. Każdy z dwóch adresów miał jeden wpis pobrania w tej sesji, także po zmianie zakładek. Szacowany surowy bufor RGBA atlasu około 6 MiB, Haliny około 4 MiB; to wyliczenie, nie pomiar pamięci przeglądarki. UI nie dodaje tekstur do Three.js. Źródło/manifest w `art-source/narrative/neighbors-2026-10-06/`.

Build ostrzega o zachowanym PNG bez WebP oraz rozmiarze istniejących bundli. Kompresja atlasu pozostaje do osobnej partii optymalizacji; nie deklarujemy redukcji kosztu względem wcześniejszych ikon SVG.

Następna partia: komunikaty nagród i postępu oraz dalsza spójność postaci świata; zachować kwiaty bez twarzy i budżety cache.

W końcowych siedmiu kadrach: brak błędów JS oraz poziomego przelewania dokumentu. Statystyki sceny bazowej: 156 wywołań, 224724 trójkąty, 173 geometrie, 21 tekstur; kadr dużego tekstu może obejmować dodatkowe dekoracyjne cząstki.
