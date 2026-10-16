# SceneLogicLint

Walidator logiki sceny na samych danych (plan JSON + rejestr assetów). Bez Unity, czysty Python 3, < 0,1 s.

```
python3 Tools/SceneLogicLint/scene_logic_lint.py                 # domyślnie Docs/Plan/PlanSceny/ogrod.plan.json + assety.json, wszystkie etapy zakupów
python3 Tools/SceneLogicLint/scene_logic_lint.py --etap 0 --json wynik.json
python3 -m unittest discover -s Tools/SceneLogicLint/tests
```
Kod wyjścia: 0 = OK, 1 = są BŁĘDY (scena na NIE), 2 = złe wejście.

Reguły (każda z współrzędnymi w kafelkach):
- `slepy_koniec` – koniec ścieżki bez wejścia/podejścia/bramy/zatoki,
- `wyspa_sciezek`, `brama_bez_sciezki` – sieć ścieżek spójna i podpięta do bram,
- `nieosiagalne`, `brak_podejscia` – każda grządka/stacja/mebel/budynek ma dojście z bramy,
- `stopy` – stopy postaci nie na obiekcie, na działce, przy podłożu chodnym,
- `kolizja`, `sciezka_przez_obiekt`, `poza_dzialka`,
- `plot` – płot zamknięty, bramy na linii płotu i wpisane jako przerwy,
- `stragan` – przy domu (≤ 3 kafelki), skala 0,41 szerokości domu, obrys w planie = podstawa z rejestru,
- `stragan_beczki` – stragan BEZ beczek (decyzja Kacpra 16.10).

Sprawdza osobno każdy etap zakupów (`zakup` / `od_zakupu`). Mapy v3 nie zmienia — tylko czyta.

## Reguły zgodności z C# PlanLogicValidator (L1–L13) — `zgodnosc_cs.py`

Włączają się automatycznie dla planów `schema_version: 2` (format, który czyta C#); `--bez-zgodnosci` wyłącza,
`lint(..., zgodnosc=True/False)` wymusza. Port geometrii z `PlanLogicValidator.cs`/`PlanCore.cs`/`AssetRegistry.cs`
(`claude/w1-petla` fdd24a8) z tymi samymi progami: JoinU 0,08 u, EndU 0,18 u, ReachU 0,30 u, marginesy 0,02/0,05/0,12
kratki; u = odległość ekranowa po rzucie z `siatka` rejestru. Podstawy obiektów — z rejestru (`podstawa` wokół
`kotwica`), nie z obrysu planu; ścieżki — jako wstęgi o szerokości `szerokosc_kafelki`. Każdy wpis ma `cs: [Rule, Id]`.

| C# | Reguła lintu | Co łapie |
|---|---|---|
| L4 kolizja | `sciezka_pod_obiektem` | wstęga ścieżki wchodzi pod podstawę obiektu choćby na 0,03 kratki (wpadka B: P02 pod Domem 0,26) |
| L1 zatoka | `zatoka_w_obiekcie` | `zatoki_npc[].stopy` w podstawie obiektu (margines 0,12) (wpadka B: W1 w G01) |
| L4 trasa | `trasa_bez_sciezki` | `ruch_npc.trasy` odwołuje się do nieistniejącej ścieżki `P..` (wpadka B: P13) |
| L4 | `sciezka_skos`, `graf_rozlaczny`, `koniec_bez_celu`, `przerwa`, `brama_bez_drogi` | odcinek po skosie, >1 część grafu, koniec > 0,18 u od celu, koniec 0,08–0,45 u od innej ścieżki, brak końca ścieżki przy progu bramy |
| L8 | `dojscie`, `stopy_daleko` | punkt podejścia/wejścia/klienta > 0,30 u od brzegu ścieżki, > 0,55 u od obiektu albo w innym obiekcie; stopy NPC > 0,30 u od ścieżki |
| L1 / L2 | `stopy_w_obiekcie`, `basia_stol`, `kolejnosc_rysowania` | stopy przy/na podstawie (margines 0,12) lub poza działką; Basia 0,1–0,6 kratki od blatu; stopy w pasie głębokości mebla |
| L3 | `kolizja_podstaw` | podstawy z rejestru (także NPC) nachodzą na siebie |
| L5 / L12 | `plot_otwory`, `brama_poza_plotem`, `brama_orientacja` | otwory w płocie ≠ liczba bram; próg poza linią płotu; skrzydło bramy w poprzek płotu |
| L6 | `grzadki_siatka` | grządki różnej wielkości, nierówna siatka bloku; dziura w bloku = błąd na starcie i po wszystkich zakupach, ostrzeżenie w etapach pośrednich |
| L7 | `start_zakazane` | `rysowanie_startu.zwierzeta/album/ikona_pogody`, zwierzę/gracz/pies na starcie (`beczka_osobno` — stara `stragan_beczki`) |
| L9 | `podstawa_wieksza`, `rejestr_skala` | podstawa z rejestru większa niż rezerwacja planu; proporcje rejestru: stragan 0,41 ± 0,012, Basia 0,38 ± 0,012, dom/grządka 2,2 ± 0,08 |
| L10 | `asset_rejestr` | asset ikoną/UI, brak wpisu, odrzucony, zły typ (warunkowy = ostrzeżenie); tylko przy pełnym rejestrze (`siatka`) |
| L13 | `siedzisko` | siedzisko odwrócone, odsunięte, wbite w stół, obok blatu, kierunek ≠ plan |
| Stragan | `stragan_odstep`, `stragan_klient`, `stragan_przy_drodze` | 0,5–3 kratki od domu (podstawy z rejestru), klient przed ladą (+y) ≤ 0,30 u od ścieżki, stragan przy P01 |
| parse | `dane` | powtórzone id, ścieżka bez szerokości / zerowy odcinek, granica bez x/y/w/h (C# odmówi albo policzy źle) |

Świadome różnice (zostają, opisane w PR #10): lint sprawdza każdy etap zakupów (C# tylko start i koniec);
stare reguły `stragan` (obrys ≠ podstawa) i `stragan_beczki` (beczki w rejestrze) nie mają odpowiednika w C#;
stara `slepy_koniec` nie uznaje etykiet (`nakladki`) za cel, C# uznaje; lint dolicza `odnogi_zatok` jako ścieżki, C# nie;
C# bez ścieżki `P01` przyjmuje główną drogę y = 10,5 (przeniesione 1:1 w `stragan_przy_drodze`).
