# Kontrola styku cienia

`ShadowContactCheck` sprawdza parę PNG: sprite obiektu i jego osobny cień. Wykrywa brak cienia pod podstawą, zbyt duży wyciek, słabą widoczność oraz niespójne wymiary lub pivot. Nie zmienia plików wejściowych ani alfy cienia.

Współrzędne są liczone w pikselach od lewego górnego rogu. Oś Y biegnie w dół.

## Uruchomienie

Katalog może zawierać wiele par `<nazwa>.png` i `<nazwa>_shadow.png`:

```bash
/workspace/koordynacja/asystent-narzedzi/shadow-contact/unity-run.sh exec \
  -executeMethod Ember.Quality.ShadowContact.ShadowContactCli.Run \
  -scDir /workspace/koordynacja/assety/stragan \
  -scPivot 259,329 \
  -scOut /workspace/koordynacja/asystent-narzedzi/shadow-contact/kalibracja
```

Jedna para:

```bash
/workspace/koordynacja/asystent-narzedzi/shadow-contact/unity-run.sh exec \
  -executeMethod Ember.Quality.ShadowContact.ShadowContactCli.Run \
  -scSprite /ścieżka/obiekt.png \
  -scShadow /ścieżka/obiekt_shadow.png \
  -scGround '#ACD276' \
  -scOut /ścieżka/wynik
```

Skrypt `unity-run.sh` sam czeka na wolną pamięć i brak innego Unity, a następnie używa wspólnej blokady `flock`. Nie uruchamiaj drugiego Unity bez tego skryptu.

Kod procesu:

- `0`: żadna para nie ma `FAIL`;
- `1`: co najmniej jedna para ma `FAIL` albo wystąpił błąd wejścia.

Wyniki dla każdej pary:

- `<nazwa>.shadowcheck.json`: werdykt, problemy i metryki;
- `<nazwa>.shadowcheck.png`: podgląd na trawie; zielony oznacza pokryty styk, czerwony brak styku, magenta wyciek;
- `raport.md`: zbiorcza tabela i opisy po polsku.

W Editorze można zaznaczyć jedną lub kilka tekstur i wybrać `Tools/Ember/Quality/Shadow Contact Check`. Para jest wyszukiwana po końcówce `_shadow`.

## Werdykty

- `PASS`: brak problemu przekraczającego próg.
- `WARN`: wyciek przekracza próg ostrzegawczy, ale nie próg błędu.
- `FAIL`: brak wymaganego styku, niepokryty jawny punkt, zbyt duży wyciek, niewidoczny cień, pivot poza cieniem albo różne wymiary.

Najwyższa wykryta surowość ustala werdykt całej pary.

## Domyślne progi

| Parametr | Wartość | Znaczenie |
|---|---:|---|
| Alfa sylwetki | 128/255 | Piksel należy do obiektu |
| Alfa cienia | 23/255 | Około połowa docelowej alfy 46/255 |
| Pas styku | 6 px | Szukanie cienia od spodu kolumny w dół |
| Maksymalna luka | 4 px | Dłuższy ciąg braku styku daje `FAIL` |
| Maksymalny skok spodu | 10 px | Rozdziela różne powierzchnie styku w sąsiednich kolumnach |
| Dopuszczalny wyciek | 24 px | Odległość od najbliższego kryjącego piksela sprite'a |
| Wyciek `WARN` | >8% | Procent pikseli cienia poza dopuszczalną odległością |
| Wyciek `FAIL` | >20% | Jak wyżej |
| Widoczność | ΔL* ≥8 | Mniejsza różnica jasności daje `FAIL` |
| Kolor podłoża | `#ACD276` | Średnia trawy z `makieta-v3-start.png`, ROI `(12,800)–(124,950)` |

Wszystkie progi są polami `ShadowContactOptions`. Ta klasa przyjmuje też jawne punkty styku, przedziały X do pominięcia i opcjonalny pivot.

Widoczność używa CIE L* oraz liniowego mieszania światła. Raportowana wymagana alfa jest tylko wartością diagnostyczną. Narzędzie nie nadpisuje ustalonej alfy; zmianę zatwierdza Kacper.

## Kalibracja straganu

Kalibrację wykonano 16.10.2026 na plikach v2/v3/v4, z pivotem `(259,329)` z `pivot.json`. Artefakty są w `/workspace/koordynacja/asystent-narzedzi/shadow-contact/kalibracja/`.

| Wariant | Werdykt | Pokrycie styku | Wyciek | ΔL* | Wynik |
|---|---:|---:|---:|---:|---|
| v2 | FAIL | 75,7% | 17,4% WARN | 5,5 FAIL | Lewa beczka bez cienia: `x=35–93`, spód `y≈288–313`; wykryto też brak pod prawą skrzynką `x=415–454` |
| v3 | FAIL | 97,8% | 0,0% | 5,5 FAIL | Styk prawie pełny, ale cień przy alfie 0,180 jest niewidoczny |
| v4 | FAIL | 96,7% | 9,6% WARN | 5,5 FAIL | Kształt styku poprawny; cień nadal niewidoczny i ma ostrzegawczy wyciek |

Typowa alfa wszystkich wariantów wyniosła `46/255 = 0,180`. Dla koloru cienia `#4A4026`, trawy `#ACD276` i progu ΔL* 8 narzędzie wyliczyło alfę około `0,254`. To wynik do decyzji, nie automatyczna poprawka.

## Ograniczenia

- Analiza nie zna semantyki sprite'a. Okapy i inne celowe występy trzeba wyłączyć przez `ignoredXRanges`.
- Odległość wycieku jest mierzona w 2D do sylwetki. Narzędzie nie ocenia kierunku światła ani perspektywy artystycznej.
- Widoczność używa jednego koloru podłoża. Dla innego biomu podaj `-scGround`.
- Narzędzie nie ma osobnej metryki „grubości” rzutu. Zbyt cienki cień wykrywa tylko wtedy, gdy psuje styk lub widoczność.
