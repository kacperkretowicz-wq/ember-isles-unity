# Oryginalna grafika Mój Ogródek — audyt wykorzystania w Unity

13.10.2026. Źródło: czysty snapshot GitHub master `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`, katalog `work/ember-unity/source-snapshot/ember-isles`. Oryginałów nie zmieniano. Nie używano poleceń edytora Unity.

## Co faktycznie policzono i obejrzano

- `public/assets`: **3470 plików graficznych**, 3304 unikalne SHA256. Liczba obejmuje SVG, bitmapy, rozdzielczości 1x/2x, maski i warstwy techniczne; nie oznacza 3470 różnych gotowych obiektów.
- Dokładne duplikaty bajtowe: **100 grup, 166 nadmiarowych plików**. Nie jest to pomiar podobieństwa obrazu ani duplikatów po zmianie formatu/rozdzielczości.
- Warianty: 1487 plików 1x, 1491 plików 2x, 492 bez oznaczenia. W tej puli 972 pliki są maskami, tintami lub jawnie nazwanymi warstwami maskującymi.
- Dodatkowy folder `art-source` zawiera **7821 grafik**: 5786 PNG, 1452 WebP, 520 SVG, 63 JPG. To także źródła i pochodne eksportów; nie liczono dla tej dodatkowej puli duplikatów i nie deklarujemy ich indywidualnego przeglądu.
- W `public/art/models` pozostaje **85 GLB** starej wersji 3D. Nie oceniano ich renderów indywidualnie; nie są automatycznymi kandydatami do obecnego świata ilustracyjnego.
- Przejrzano struktury 28 plików katalogów/rejestrów/manifestów (lista w JSON), `SourceData.json`, `ImportManifest.json` i pochodzenie dodatkowych importów w CSV. `SourceData.catalog` ma 66 wpisów; osobno zawiera gatunki, rośliny, domek, rabaty, scenerię, kamerę i miejsca sadzenia.
- Rejestr `art-source/REGISTRY.json` ma 12103 wpisy i 12102 zadeklarowane pliki istniejące na dysku. Jeden wpis ma `file: null`. Deklaracje licencji: 11240 CC0, 785 own/AI-generated, 52 reference-only, 26 unknown. To deklaracje rejestru, **nie przeprowadzona tu weryfikacja prawna pochodzenia**.
- **Obejrzano 17 arkuszy kontaktowych z 334 kandydatami**. To przegląd pomniejszeń, nie pełny odbiór każdego pliku w rozdzielczości źródłowej ani akceptacja kompozycji/animacji w grze. Głównych faz kwiatów na rabatach nie zmieniano i nie prowadzono ich nowego odbioru.

## Import nie oznacza użycia w grze

`ImportManifest` zawiera 467 wpisów. Po dołączeniu pochodzenia dodatkowych ikon z CSV **477 różnych źródłowych plików z public/assets ma powiązanie z plikiem Unity**. W zapisanej scenie znaleziono **55 różnych bezpośrednich GUID w polach `m_Sprite`**. **54 źródłowe pliki z public/assets mają co najmniej jeden taki slot**. Te liczniki mają różne jednostki: jeden oryginał może mapować się na kilka plików Unity, a osobny oryginalny portret Haliny pochodzi z referencji w docs, poza public/assets. Nie wyliczamy liczby nowych grafik przez odejmowanie tych dwóch wartości.

To fotografia serializacji sceny zapisanej około 12:45 czasu polskiego, nie inspekcja runtime. Nie dowodzi widoczności każdego pola: obiekt może być nieaktywny, zasłonięty lub znajdować się w zamkniętym panelu. Nie obejmuje też dynamicznych zmian sprite'ów, tekstur materiałów ani pośrednich referencji ScriptableObject. Katalog 52 gatunków zachowuje dużo grafik, lecz nie wyświetla ich wszystkich w ogrodzie.

| Kategoria źródłowa | Pliki, razem z wariantami | Pliki powiązane z Unity | Pliki w bezpośrednich polach sprite sceny | Kandydaci obejrzani na arkuszach |
|---|---:|---:|---:|---:|
| Postacie / części NPC | 60 | 27 | 9 | 27 |
| Ikony UI | 1105 | 17 | 13 | 74 |
| Panele / R01 UI | 83 | 14 | 9 | 51 |
| Zwierzęta / zagrody | 60 | 7 | 2 | 24 |
| Tła | 6 | 0 | 0 | 3 |
| Bukiety świata | 16 | 4 | 0 | 4 |
| Produkty / kiermasz | 48 | 24 | 0 | 24 |
| Dekoracje / sad | 236 | 77 | 3 | 48 |
| Dawne inne elementy | 30 | 0 | 0 | 11 |
| Pozostałe grafiki | 3 | 0 | 0 | 0 |
| Rośliny zachowane | 1364 | 280 | 6 | 0 |
| Portrety / narracja | 24 | 0 | 0 | 10 |
| Pogoda / VFX | 16 | 0 | 0 | 10 |
| Świat / dom / podłoże | 419 | 27 | 12 | 48 |

Kategorie są regułami ścieżek, a nie liczbą działających mechanik. Ikony z obrazkami roślin są w grupie UI; duże arkusze/maski domu nie są gotowym domem.

## Najbardziej wartościowe zasoby do ponownego użycia

| Konkretne źródła / ID | Ocena po arkuszu | Co można zrobić w Unity |
|---|---|---|
| `public/assets/sprites/w7-an-1/rabbit/`, `chicken/`, `sheep/` | Spójne ciepłe ilustracje. Są osobne uszy, głowy, łapy, skrzydło, ogon, tułów i anchor JSON. Części nie są jeszcze powiązane z Unity. | Zbudować rzeczywiste cutout prefaby, Animator z fazami ruchu, kontaktem łap z ziemią i niezależnym ruchem uszu. Obecny ruch całej sylwetki nie wykorzystuje gotowego materiału. |
| `a5-halina-*`, `a5-basia-*`, `a5-zdzislaw-*` | Części i całe sylwetki istnieją, wspólny styl. Wersje `art-characters-r01/resident-*` różnią się proporcjami/pozą i są alternatywą. | Zachować tożsamość wybranego NPC; przygotować mrugnięcie, spojrzenie, gest i reakcję oraz czynności autonomiczne. Nie dodawać sterowania Haliną. Nie mieszać wariantów tej samej postaci bez porównania z R01. |
| `decorations:bench:default`, `decorations:fence:default`, `decorations:gate:default/sage`, `decorations:birdfeeder:default/sage`, `decorations:herbarium_stand:default`, `decorations:lantern:default/sage` | Czytelne, ciepły brąz, właściwy rzut. Już w bibliotece, zwykle bez slotów sceny. | Odtworzyć funkcjonalne strefy ogrodu, spójne grupy dekoracji i rozmieszczenie według oryginalnej logiki. Wieczorne światło latarni, drobny ruch karmnika, bez rozsypywania przedmiotów po ekranie. |
| `decorations:exchange_box:default`, `decorations:rose_mailbox:default`, `decorations:seed_chest:default`, `decorations:beehive:default` | Bogate, wciąż zgodne ilustracje; detale wymagają sprawdzenia w docelowej skali. | Widoczne punkty społeczności/wymiany/nasion/pasieki tylko razem z odpowiednią przeniesioną mechaniką. |
| `estate:a5-03p2-apple-*`, `estate:w7-tr-1-pear-*`, `estate:w7-tr-1-plum-*`, `estate:w7-tr-2-quince_bush-*` | Przygotowane sezonowe warianty, mocne sylwetki. | Sad ze zmianą wiosna/lato/jesień/zima; delikatny ruch korony i reakcja owoców bez zmiany zaakceptowanych kwiatów. |
| `estate:customer-0..9`, `estate:stall` | Gotowi zróżnicowani klienci i rozbudowany stragan; 10 sylwetek nie zastępuje animacji. Już zaimportowane, obecnie bez bezpośrednich sprite slotów sceny. | Odtworzyć pierwotny kiermasz, ścieżki klientów i reaktywne transakcje dopiero z regułami źródłowymi. |
| `products:antonovka_apple:default`, `products:cherry:default`, `products:eggs:default`, `products:honey:default`, `products:cherry_jam:default`, `products:oak_leaf:default` | Przyjemne ilustracje produktów; w bibliotece pozostaje zawartość przyszłych systemów. | Rzeczywiste plony, kuchnia i nagrody wymagają odpowiednich reguł C#; gotowe obrazki można stosować w kartach i efektach odbioru. |
| `bouquets:ribbon-wild:default`, `bouquets:ribbon-round:default`, `bouquets:jar-wild:default`, `bouquets:jar-round:default` | Dobre spójne bukiety bez ramek świata. Odpowiedniki UI mają już kremowy kafelek. | W świecie i lotach używać wersji z `sprites/w7-cr-4`; w kartach wersji `icons/sprite25`, bez drugiej ciężkiej ramki. |
| `public/assets/sprites/weather/weather-{rain,snow,fog,frost,sun}@2x.webp` | Ręczna ciepła kreska; spójne z ogrodem, poza importem Unity. | ParticleSystem z odpowiednią częstotliwością, skalą, kontaktem z podłożem i łagodnym mieszaniem nastroju. Same ikonki nie implementują źródłowej logiki pogody. |
| `public/assets/sprites/w1-map/trail-stream@2x.webp`, `trail-birch`, `trail-meadow`, `trail-hill` | Czytelne ilustracyjne kawałki okolicy, poza importem. | Wrócić do mapy/okolicy i wypraw wynikających z oryginalnej koncepcji. Grafika nie jest zleceniem nowych mechanik z mockupów. |
| `public/assets/ui/r01/hub-*.svg`, `goal.svg`, `journal.svg`, `tasks.svg`, `land.svg`, `scissors.svg`, `brush.svg`, `can.svg` | Najspójniejszy komplet nawigacji. Własne wektory projektu; część już w Unity, większość jeszcze nie. | Wybrać jeden komplet i konsekwentną grubość kreski/rozmiar optyczny, polskie etykiety, stan przycisku i dotykowe trafienie. SVG pozwalają zachować ostrość zamiast wymyślać emoji. |

## Co zachować jako archiwum lub wstrzymać

- `public/assets/icons/garden/**`: obejrzane przykłady mają błyszczące bryły 3D, czarne kontury i inną paletę. Nie mieszać ich z R01/sprite25 tylko dlatego, że odpowiadają właściwej funkcji. Konkretnie: `guest-hedgehog.webp`, `frost.webp`, `shield.webp`, `orchard.webp`, `deco-feeder.webp`.
- `public/assets/vfx/vfx_hit_spark.*`, `vfx_magic_aura_blue.*`: wybuchy i neonowe magiczne koła pasują do dawnej gry, nie do pielęgnacji ogrodu. Nie importować jako zwykłej nagrody.
- `public/assets/backgrounds/bg_expedition_canyons.png`, `bg_expedition_havens.png`, `bg_expedition_mist.webp`, portrety dawnych bohaterów (`villager_borys`, `villager_lena`, `villager_mira`, `villager_tomasz`) oraz `unit_goblin`, `unit_knight`: kierunek fantasy/renderowany. Pozostają zachowane w Three.js; pominięcie ich w aktywnym Unity jest uzasadnione zmianą tematu/stylu.
- `decorations:stone_bed:default` (`sprites/w7-or-3/stone-bed@2x.webp`) pokazuje buzie w kwiatach. Wstrzymać ten wariant w obecnym ogrodzie ze względu na twardą regułę bez buzi. Nie zmieniać zaakceptowanych kwiatów na rabatach.
- Maski/tinty domu, atlas bazowy roślin i cienie nie są słabymi assetami dlatego, że wyglądają na puste lub czarne w podglądzie. To techniczne warstwy; wymagają właściwego złożenia/materialu. Nie stawiać ich jako gotowych ozdób.
- Cropy R01 `coin.webp`, `drop.webp`, `star.webp`, `nav-*.webp` są zgodne z referencją, lecz źródłowe README podaje około 70 px materiału przed powiększeniem. Na mocnym powiększeniu będą miękkie. Nie deklarować ich nowego odbioru jakości 3x po samym imporcie PNG.

## Ważny błąd znaczenia ikon HUD

Źródłowy `src/ui/garden/ui.js:136–137` ustawia `dewBtn` ikoną `dew`, a profil Mądrości ikoną `star`. `ui.js:683` przypisuje również nagrodzie wisdom ikonę star. R01 kropla oznacza **Krople Rosy**, nie zużywalny zasób do zwykłego podlewania. Gwiazda `public/assets/ui/r01/star.webp` jest już w `Assets/ImportedEmber/star.png`; pochodzenie cropu zapisano w README R01. `leaf.svg` nie jest oryginalnym znakiem Mądrości. `oak_leaf` oznacza osobne dzienne liście na remont. Ikona ma pokazywać realny zasób/progres, nie uzasadniać wymyślonej bramki energii.

Dokładny odczyt `ui.js:386–392`: kropla pokazuje `s.dew`; gwiazdka pokazuje **stopień** `gardenerWisdom(s).level`, tytuł i pasek `w.progress`. Nie jest to surowy licznik carePoints. Dopóki Unity zachowuje jedynie punkty opieki, trzeba je tak podpisać; pełny stopień/progres wymaga źródłowego systemu Mądrości. Mapowanie plików jest w `src/ui/garden/r01/icons.js`.

## Wniosek dla dalszej pracy

Gra ma znacznie więcej **spójnych, gotowych oryginalnych grafik**, niż pokazuje obecna scena. Największy problem nie polega na braku całego materiału: bibliotekę importowano szerzej niż scenę i mechaniki. Najpierw warto podłączyć źródłowe strefy, UI, mieszkańców, zwierzęce cutouty i kiermasz do ich prawdziwej logiki. Generowanie nowej grafiki powinno uzupełniać konkretne braki po takim przeglądzie, nie odrzucać istniejącej pracy.

Pliki dowodowe: `work/art-inventory-review/source-graphic-inventory.csv` (wszystkie 3470 rekordów), `reviewed-candidates.csv` (334 obejrzane kandydaty), `inventory-summary.json` (metoda, liczniki, katalogi, ścieżki arkuszy) i 17 JPG. CSV zawiera source path, SHA256, zadeklarowane źródła/licencje, mapowanie Unity, liczbę sprite slotów sceny, duplikaty i zakres oceny. Pozostałe rekordy jawnie oznaczono `not individually reviewed`.
