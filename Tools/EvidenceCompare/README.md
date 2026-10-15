# EvidenceCompare

Generator `wzorzec | kandydat | diff` dla `Docs/Evidence`, bez Unity, sieci i usług AI.
Python 3.12 + Pillow; na PC właściciela: `C:\Python312\python.exe`.
Jeżeli Pillow brakuje: `C:\Python312\python.exe -m pip install --user pillow`.
Nie potrzeba innych pakietów. Narzędzie nie uruchamia ani nie przejmuje Editora.

## Jeden kadr

Z katalogu głównego repo (PowerShell; każdy wynik ma nową nazwę rundy):

```powershell
C:\Python312\python.exe Tools/EvidenceCompare/ab_compare.py `
  --ref Docs/Plan/Referencje/T52/07-owner-ref.jpg `
  --cand Docs/Evidence/T52/after.png `
  --prev Docs/Evidence/T52/after-v1.png --prev-fit contain `
  --out Docs/Evidence/T52/ab-r3.png `
  --json Docs/Evidence/T52/ab-r3.json `
  --card T52 --round 3 --grid
```

Bez `--prev` panel trzeci pokazuje **cyjanowe krawędzie wzorca na kandydacie**,
z widocznym podpisem „NIE ocena 1:1”. Wzorzec jest inspiracją dla proporcji,
sąsiedztwa i układu, nie celem identyczności pikseli. Krawędzie są wygładzone,
skalowane metodą contain, centrowane na obszarze kandydata bez rozciągania.
Przy różnych proporcjach kadrów część powierzchni nie ma nakładki.
Żaden tryb nie przyznaje punktów jakości ani automatycznego PASS/FAIL.

Z `--prev` trzeci panel zawiera mapę zmian (żółty → czerwony) i żółte ramki
obszarów. Metryki liczone są **przed skalowaniem i siatką**, w oryginalnym
rozmiarze kandydata po orientacji EXIF. Poprzednia runda musi mieć te same
wymiary po orientacji; narzędzie odmawia cichego przeskalowania.
Wyjątek jawny: `--prev-fit contain` dopasowuje prev z zachowaniem proporcji
i centruje na kandydacie. Metryki dotyczą wyłącznie wspólnego prostokąta;
ciemne marginesy nie są analizowane. Podpis ostrzega o CONTAIN, a JSON zapisuje
transformację i `compared_pixels` (mianownik procentu). To podgląd dla historycznych
kadrów o różnych proporcjach, nie miarodajny diff identycznych warunków.
Interpretacja wymaga tego samego kadru, czasu, seeda, oświetlenia i fazy animacji.
Ruch NPC, pogoda i antyaliasing także mogą tworzyć zmiany. Nie ma automatycznego
wyrównania ani maskowania animacji.

## Opcje i JSON

| Opcja | Znaczenie / domyślnie |
|---|---|
| `--ref`, `--cand`, `--out` | Wzorzec, kandydat, nowy plik PNG; wymagane w trybie pojedynczym |
| `--prev` | Poprzednia runda; brak = pomocnicza struktura wzorca |
| `--prev-fit strict\|contain` | Domyślnie `strict`: te same wymiary; `contain`: jawne dopasowanie, metryki tylko wspólnej części |
| `--json` | Opcjonalny raport w trybie pojedynczym |
| `--labels "Wzorzec" "Runda 3" "Zmiany"` | Dokładnie trzy własne podpisy; tryb diagnostyki i ostrzeżenie pozostają widoczne |
| `--card T52 --round 3` | Metadane w każdym panelu i JSON; domyślnie `—` |
| `--date "2026-10-15T13:00:00+02:00"` | Własna data; domyślnie lokalna data generowania z offsetem, nie data wykonania zrzutu |
| `--height 900` | Wspólna wysokość obrazów 64–4096 px, bez nagłówków; proporcje pozostają zachowane |
| `--grid [thirds\|columns\|both]` | Cienka siatka; samo `--grid` = tercje; domyślnie brak |
| `--columns 6` | Liczba kolumn 2–64 (dla `columns` / `both`) |
| `--threshold 16` | Piksel zmieniony, gdy największa różnica kanału RGB jest **większa** od progu (0–254) |
| `--min-area 16` | Minimalna liczba zmienionych pikseli komponentu, aby pokazać jego ramkę / wpis w `regions` |

Nagłówki zawierają nazwy plików, kartę, datę i rundę. Długie nazwy zawijają się.
Wąskie obrazy dostają margines nagłówka, bez zmiany proporcji samego obrazu.
Alfa jest składana na stałym tle RGB `(245, 241, 231)`, EXIF obracany przed analizą.
Profile ICC nie są normalizowane: do ilościowego diffu używaj zrzutów z tego samego pipeline.

JSON (`schema_version: 1`) zawiera:

- `images`: ścieżki, nazwy, rozmiary surowe i po EXIF oraz SHA256 wejściowych plików;
- `analysis.changed_pixels` / `changed_percent`: wszystkie piksele powyżej progu vs prev,
  także te poniżej `min-area`; procent względem `compared_pixels` (cały kadr dla strict,
  wspólna część dla contain); w trybie struktury wartości są `null`;
- `analysis.bbox`: łączna ramka wszystkich zmian, `null` przy braku zmian;
- `analysis.regions`: komponenty 8-spójne (także po przekątnej), bbox i liczba pikseli,
  filtrowane wyłącznie przez `min-area`; sortowanie od największego;
- bbox w układzie kandydata po EXIF: `[left, top, right, bottom)`, prawa/dolna granica wyłączna;
- `analysis.reference_fit`: rozmiar i przesunięcie wzorca w trybie struktury;
- `render`: rozmiar paska, położenie i rozmiary obrazów w pasku, parametry siatki;
- `quality_score: null`: brak algorytmicznej oceny estetyki.

Istniejące PNG, JSON i wejścia **nie są nadpisywane**. Użyj nowego numeru rundy.
Batch sprawdza wszystkie wejścia, rozmiary i kolizje wyjść przed pierwszym zapisem.
Awaria dysku w czasie zapisu może pozostawić niepełną serię; napraw przyczynę
i uruchom pod nowymi nazwami. Kod wyjścia 0 = wykonano serię, 2 = błąd.
stdout zawiera jeden krótki rekord JSON na wynik; diagnostyka idzie na stderr (UTF-8).

## Batch: manifest

Wszystkie ścieżki z manifestu są względem jego katalogu. Przy zapisie przykładu
poniżej jako `Docs/Evidence/T52/ab-manifest-r4.json` wystarczy:

```powershell
C:\Python312\python.exe Tools/EvidenceCompare/ab_compare.py `
  --batch Docs/Evidence/T52/ab-manifest-r4.json
```

```json
{
  "defaults": {
    "ref": "../../Plan/Referencje/T52/07-owner-ref.jpg",
    "card": "T52",
    "round": "4",
    "grid": "thirds"
  },
  "jobs": [
    {"cand": "after.png", "prev": "after-v1.png", "out": "ab-after-r4.png"},
    {"cand": "after-empty.png", "out": "ab-empty-r4.png"}
  ]
}
```

Każdy job automatycznie dostaje osobny JSON obok PNG, jeżeli nie podano jego
ścieżki jako `json`. Dozwolone klucze jobów i `defaults` odpowiadają opcjom CLI
(`min_area` i `prev_fit` z podkreśleniem, `labels` jako tablica trzech stringów).
`prev: null` w jobie wyłącza prev odziedziczone z `defaults`.
Metadane i ustawienia CLI zastępują manifest; ścieżki CLI są względem cwd.
`--out KATALOG` jest zapasowym katalogiem dla jobów bez `out` (nazwa `ab-<cand.stem>.png`).
Opcję `--json` pomiń w batch. Pusta seria, błędne pola i kolizje nazw są błędem.

## Batch: katalog

```powershell
C:\Python312\python.exe Tools/EvidenceCompare/ab_compare.py `
  --batch C:/temp/T52-candidates `
  --ref Docs/Plan/Referencje/T52/07-owner-ref.jpg `
  --out Docs/Evidence/T52/r5 --card T52 --round 5 --grid both
```

Katalog jest skanowany bez rekursji: PNG/JPEG/WebP/BMP/TIFF/JFIF, z pominięciem
wzorca oraz nazw zaczynających się od `ab-` i `compare-`.
Wyniki: `ab-<nazwa>.png` i `.json`. Opcjonalne `--prev KATALOG_POPRZEDNIEJ_RUNDY`
wymaga poprzedniego obrazu o tej samej nazwie dla każdego kandydata.
Do wyboru kilku stanów, różnych prev albo różnych wzorców używaj manifestu.

## Pętla samokontroli kart wizualnych

1. Przeczytaj kartę, jej dokumenty i wzorce z `Docs/Plan/WZORCE_INDEX.md`;
   otwórz każdy obraz. Wzorce bierz wyłącznie z repo.
2. Uprawniony operator zapisuje offscreen render kamery do PNG, bez Play i fokusu;
   nadaje rundzie nową nazwę. EvidenceCompare przyjmuje już istniejący plik.
3. Wygeneruj pasek i JSON, otwórz pasek. W pierwszej rundzie użyj struktury,
   w następnych także `--prev` do kontroli faktycznych zmian.
4. W README dowodów zapisz PASS/FAIL **dla każdego kryterium karty** z konkretem.
   Jeśli karta wymaga `LayoutValidator`, operator uruchamia go osobno w batchmode
   w kopii/worktree. PNG i JSON tego narzędzia nie zastępują walidatora.
5. Popraw FAIL, powtórz maksymalnie 4 razy zgodnie z regułami projektu.
   Do dowodów zachowaj wymagane przez kartę `compare-*.png` (jej kolejność paneli)
   oraz dodatkowe `ab-*.png` i JSON. To narzędzie tworzy kolejność wzorzec | kandydat | diff.
   Po wymaganych kontrolach jeden push i raport; końcową ocenę Gemini robi koordynator.

## Testy i demo

```powershell
C:\Python312\python.exe -m unittest discover -s Tools/EvidenceCompare/tests -v
```

Można też przejść do `Tools/EvidenceCompare/tests` i wykonać `python -m unittest`.
Wszystkie obrazy testowe powstają syntetycznie w `TemporaryDirectory`.
Testy obejmują dokładne metryki i ramki, niezależny flood-fill komponentów,
progi, EXIF/alfę, Unicode, oba tryby CLI i batch oraz ochronę wejść i wyjść.
Nie ma fixture'ów binarnych w repo ani zależności od plików właściciela.

Demo T52 jest poza repo: `%USERPROFILE%\ember-agent-logs\ab-compare-demo\`.
Źródła `after.png`, `after-v1.png`, `after-empty.png`, `07-owner-ref.jpg` są kopiowane
tylko do tmp; raporty zawierają ich hashe. Demo pokazuje narzędzie na historycznych
kadrach, nie stanowi nowego odbioru T52. Generator nie uruchamia testów Unity.
Para `after.png` 540×960 / `after-v1.png` 1000×1000 wymaga jawnego
`--prev-fit contain`; demo zapisuje to ograniczenie w PNG i JSON.

## Zlecenie i zgoda 2026-10-15 12:25

Źródło: zlecenie przekazane Codex 2 przez właściciela w tej sesji i zachowane
przez koordynatora w `%USERPROFILE%\ember-agent-logs\ab-compare-prompt.txt`
(Grok Bot, 15.10.2026 ok. 12:50):

> Zadanie zatwierdzone przez wlasciciela 12:25: automatyczny generator porownan side-by-side zrzutow ukladu ekranu w Docs/Evidence (wzorzec | kandydat | diff).

To zapis zgody **według otrzymanego zlecenia**, nie niezależny zapis rozmowy o 12:25.
Oryginalnego URL tej rozmowy nie przekazano. Ta sekcja jest odnośnikiem do śladu
autoryzacji dla PR. Zakres: narzędzie Python/Pillow w osobnym worktree,
demo poza repo, jeden commit, zwykły push gałęzi i PR do main.
