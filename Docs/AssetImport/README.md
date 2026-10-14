# T06 — oryginały A–H do Inbox

Menu **Ogrodek AI > Import assetów** (alias: Import Ember 2D do Inbox) otwiera importer.
Wybierz lokalny klon repo webowego zawierający przypięte commity z raportu.
Przygotowanie korzysta z `Tools/prepare_ember_inbox.py`, Python + Pillow; domyślnie `python` z PATH.
Skrypt czyta konkretne bloby Git bez checkout, fetch, merge i zmiany oryginałów.
Cache trafia do `Library/T06Sources`, katalog pochodzenia do `t06-source-manifest.json`.

Uruchom dry-run, a następnie import/wznowienie. Narzędzie kopiuje bezstratne PNG po jednym pliku
na aktualizację Editora do `Assets/ImportedEmber/Inbox/<rodzina>/`. Weryfikuje hash oryginału
i kopii, ustawia Sprite Single, Bilinear, brak mipmap, brak kompresji stratnej i skalowania NPOT.
Rozmiar importu zachowuje wymiary źródła. Pivot pochodzi z metadanych, w pozostałych przypadkach
pozostaje centrum. Nie zmienia PPU/pivotów istniejących grafik ogrodu.

Przerwanie zapisuje pełną kolejkę, z pozycjami `pending`; ponowne uruchomienie przechodzi całą
listę i rozpoznaje istniejące kopie/aliasy po hashu, zachowując GUID i metadane. Alias zachowuje
pivot pierwszego importu; odmienny anchor pozostaje w danych źródłowych do odbioru przed użyciem.
Zmodyfikowany lub niewłaściwie skonfigurowany plik jest blokowany, bez nadpisania.

Raport wykonania: `t06-import-report.json` oraz `Inbox/manifest.json`. Odrzucone testy golden
oznaczone są jako Archive, maski/tint jako `deferred-T49`. Nieznana licencja oznacza kandydat
tylko do Inbox, nie zasób dopuszczony do wydania. Liczby z historycznego raportu są szacunkami;
nowy katalog liczy wiersze logiczne, pliki oraz aliasy oddzielnie.

Źródłowe PNG/WebP i metadane w cache pozostają niezmienione. WebP jest dekodowane przez Pillow
do RGBA PNG bez dalszej utraty jakości; nie odzyskuje informacji już utraconej w źródłowym WebP.
Kontrola pikseli porównuje zdekodowany oryginał z PNG. Pliki 3D/RTS, raw, zrzuty QA, plansze
z podpisami, awatar i garderoba gracza nie są dopuszczone do importu.

Narzędzie nie zapisuje scen, prefabów, katalogu gatunków ani przypisań UI. T02 pełna ochrona
transytywna i T04 usunięcie historycznego awatara pozostają osobnymi zadaniami. Blokada starego
SceneAutoFixer z T01 pozostaje aktywna.
