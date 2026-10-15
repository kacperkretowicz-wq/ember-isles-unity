# Assety: najpierw użycie posiadanych oryginałów

Przejrzano wszystkie 10 obrazów w folderze właściciela. Pięć plików w `ikony-i-assety-do-uzycia` to **nieprzezroczyste plansze RGB z podpisami** (PNG color type 2), nie przezroczyste sprite sheety do automatycznego pocięcia. Ich funkcja: wskazać, co mamy i gdzie tego szukać. Produkcyjny sprite należy wziąć z oryginalnego pliku repo, zachowując jakość, alpha, maskę i anchor. Nie generować go ponownie i nie wprowadzać do gry miniatury z napisem.

## Wszystkie lokalne plansze

| ID | Dokładny plik w `../ikony-i-assety-do-uzycia/` (w repo; na PC: `Mój ogródek\ikony i assety do użycia`) | Rozmiar | Co przedstawia | Status i użycie |
|---|---|---:|---|---|
| A01 | `05abb3423dbc1900a510cad885ae8f8e124ce1cb4f55b84d04f78ad44059dad1.png` | 1570×1540 | Kafelki roślin, nasion, dekoracji, przetworów | `istnieje-gotowe` jako indeks; oryginały do kwalifikacji. Sklep, album, ekwipunek |
| A02 | `ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` | 1250×876 | UI kit, Kronika, rozetki, krople, plony i narzędzia | `istnieje-gotowe` jako indeks. Najwyższy priorytet importu używanych elementów |
| A03 | `59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` | 1330×1422 | Budynki, stacje, przetwory, mapa i ozdoby | `istnieje-gotowe` jako indeks; wersje golden nie zastępują zaakceptowanych kwiatów |
| A04 | `6eda4cd5de7003fd4f2436e69972ce2e68a07200d2eebb602e135fc324da56da.png` | 1330×1044 | Kura/owca w częściach, pozy Haliny, fazy roślin | `istnieje-gotowe` jako indeks; jakość roślin i licencje poszczególnych oryginałów wymagają kontroli |
| A05 | `16c7663f800617ccb9d99de609374e5966cbe68cf3ee47b9e4c3f6ec9f405970.png` | 1326×586 | Dachy, ściany, ganki i warianty domu L1–L4 | `istnieje-gotowe` jako indeks; oryginały warstw do T22 |

Gwiazdka na planszach oznacza według raportu źródło poza ówczesnym masterem. Sama plansza nie dowodzi, że branch nadal istnieje, plik jest scalony lub legalny do wydania. Własność źródła potwierdzić przez wskazany commit i plik.

## Wszystkie referencje i ich granice

| Plik w `ArtDirection/References/` (w repo; na PC: `Mój ogródek\referencje wizualne`) | Przejąć | Nie kopiować |
|---|---|---|
| `ui_kawaii_dialogue_1791276325973.jpg` | Halina, kartka Kroniki, krem, ramy, proporcje karty | Buźki kwiatów, angielskie nazwy, błędne teksty, stale zasłonięty dach |
| `Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` | Świat, dom, ogród, kształty sklepu i narzędzi | Dawny awatar, uśmiechnięte krople, sztywne ceny 150/300 |
| `Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` | Album, las, zwierzęta, ciepły warsztat | Dawny awatar i błędne napisy na polaroidach |
| `Gemini_Generated_Image_v82arqv82arqv82a.jfif` | Festyn, kuchnia, staw, warstwowość stroju jako materiał referencyjny | Wycofana garderoba gracza, odliczanie „znika na zawsze”, sztuczne teksty |
| `Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` | Mapa, sąsiedzi, Jan, kolekcje, układ kart zadań | Sterowana postać na mapie, buźki ikon, licznik 14/40 jako wartość kodu |

**Aktualizacja 15.10 (audyt):** w repo JS istnieje szósty oryginał **R02** (`R02-album-and-ui.png`, Album i UI); dodany do repo jako `Docs/Plan/Referencje/storybook-2026-10-06/R02-album-and-ui.png` razem z manifestem SHA-256. Mapa pliku Gemini → R04–R07 i zasady użycia każdej karty: `Docs/Plan/WZORCE_INDEX.md`. Nazwy R01/R04 są historycznymi rolami referencji. Nie dopisujemy brakującego R03 i nie udajemy, że lokalnie znajduje się komplet siedmiu różnych plików. Jest pięć obrazów; inne repozytoryjne referencje wymagają manifestu, nie zgadywania po numerze.

Aktualizacja 14.10: import **wszystkich około 700 logicznych assetów 2D** z raportu A–H jest zatwierdzony, również zamknięty PR #714, `w7-pl-f-owoce-pnacza`, `w7-ha-1` i `w7-or-1`. Nie potrzebujemy ponownej zgody na sam import. Liczba jest szacunkiem raportu; manifest podaje faktyczną liczbę po deduplikacji, nie liczbę miniaturek lub plików @1x/@2x. Wycofana postać i garderoba gracza nie należą do produkcji.

## Skąd bierzemy oryginały

Pierwszy bank potwierdzony na dysku: `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity/source-snapshot/ember-isles`. Drugi bank: `C:/Users/kretowicz_k/.gemini/antigravity/scratch/ember-isles/ember-isles` dla plików aplikacji; root Git jest o katalog wyżej. Aktywny Unity: `Assets/ImportedEmber`, `Assets/Art`, `Assets/Audio`. Źródła z GitHub pobierać selektywnie, bez scalania całego PR do portu.

| Paczka | Oryginały względem banku web | Dane dodatkowe | Zadanie |
|---|---|---|---|
| UI | `public/assets/ui/kit/`, `public/assets/sprites/ui-u4-01/` | `.slices.json`, `.anchor.json`, alpha | T06/T10 |
| Ikony nasion/roślin | `public/assets/icons/sprite25/` | ID odpowiada `content.js`, wariant 1x/2x | T06/T18 |
| Plony/narzędzia | `art-source/icons/a5-02/`, `u4-02/`, `w7-se-1/` oraz odpowiadające eksporty public | manifest/oryginał; nie raw bez kwalifikacji | T12/T25 |
| Pogoda | `public/assets/sprites/weather/` | `weather-rain@1x/@2x.webp` i anchor; to VFX, nie komplet ikon prognozy | T05/T20 |
| Dekoracje | `public/assets/sprites/w7-or-1/`, `w7-or-2/`, `w7-or-3/` | wariant default/sage i części stacji | T26 |
| Budynki | `public/assets/sprites/w7-buildings/` | frame/glazing/canopy/shadow | T22 |
| Dom | `public/assets/sprites/house/`, `art-source/house/`, `art-source/sprites/house-l2-default/` i powiązane warstwy | dach/ściany/ganek, `.tint`, wspólny pivot; warianty wszystkich L1–L4 do Inbox | T06/T22/T49 |
| Meble i krzewy | `art-source/sprites/a2-04-*/` i odpowiadające public eksporty, ID/commit z raportu | 8 obiektów: krzesło, stół, płot, drzewa/krzewy; istniejące warianty | T06/T26 |
| Przetwory świata | `art-source/sprites/a5-02ar2/`, `art-source/sprites/w7-cr-*/` i odpowiadające eksporty | 23 przetwory/kosze, syropy, herbaty, konfitury, cydr | T06/T25 |
| Kompozycja i skala | `art-source/sprites/art-composition/`, `art-source/fences/art-scale/` i public eksporty | 9 kęp/fragmentów trawy, koniczyny, kamyków i płotu R01; nie masowy auto-fix | T06/T26 |
| Maski i tint | `.rgba`, `.mask`, `.tint` budynków i roślin, metadata wymiarów | Kolejka około 762 masek, konwersja do PNG i shader Built-in; nie nowe generacje kolorów | T06/T49 |
| Mapa | `public/assets/sprites/w1-map/` | trail-hill/meadow/mountain/orchard/stream/fog | T27 |
| Kura/owca | `public/assets/sprites/w7-an-1/` | części i anchor; bez rasteryzowania całego zwierzęcia od nowa | T31 |
| Narracja | `public/assets/narrative/` | nazwa i powiązanie z chapterId | T23/T28 |
| Audio | `public/assets/audio/`, ewentualne `audio/touch/` po sprawdzeniu ścieżki | licencja każdego klipu, głośność i cooldown ze sfx.js | T12 |
| Styl | `art-source/style/palette.json`, `projection.json`, `PROMPT_PREFIX.txt` | Wzorzec, nie polecenie zmiany wszystkich zaakceptowanych kolorów | Wszystkie paczki |

Skan wybranych istniejących katalogów snapshotu zapisał **1316 plików-kandydatów**, w tym warianty rozdzielczości/formatu, do `dane/kandydaci-do-importu.csv`. To nie lista 1316 braków. Dodatkowy rejestr `dane/unity-png.csv` obejmuje 524 obecne PNG. Hash zgodny z istniejącym PNG jest dowodem duplikatu bajtowego; brak zgodnego hasha nie dowodzi braku grafiki po konwersji WebP→PNG.

Przed pierwszą paczką T06 koordynator wykonuje także odczyt pełnego `art-source/REGISTRY.json`: liczy faktyczne wpisy i statusy, sprawdza istnienie ścieżek, łączy duplikaty hashy oraz wskazuje brakujące dowody licencji. Historyczne „około 10,1 tys.” nie jest aktualnym wynikiem tego pakietu. Pełny rejestr służy wyszukiwaniu; import obejmuje wyłącznie elementy potrzebne w bieżącej karcie. T39 zamyka prawa do wszystkich zasobów rzeczywiście użytych w wydaniu, również spoza pierwszego indeksu.

## Materiał spoza mastera — kolejka weryfikacji, nie zgoda na hurtowy merge

| Źródło wskazane w raporcie | Co odzyskać | Warunek |
|---|---|---|
| `feat/spizarnia-ikony`, PR714, `fbc245b46` | Miód i rumianek | Porównać z istniejącą alternatywą; pochodzenie Ludo.ai, licencja do sprawdzenia |
| `w7-or-1`, `4d9e6a7a8` | Poprawione konewki | Tylko gdy lepsze od posiadanej wersji i bez zmiany stylu |
| `w7-ha-1`, `d00799821`, `2ddd97c0c` | Prośba/podziękowanie Haliny | Mały rozmiar/niepełny eksport: `istnieje-do-poprawy`; zachować tożsamość R01 |
| `w7-pl-f-owoce-pnacza`, commity wymienione w brakujace-assety.md | Borówka, cytryna, passiflora, malina, wanilia | Wszystkie potrzebne fazy, właściwe ID, obecność w bieżącym źródle potwierdzona |
| `w7-pl-b-kielichy`, `393bbbba6`, `899bc2aea` | Mak, poprawki tulipana/piwonii | Nie zastępować chronionych 36 kwiatów; nowy mak wymaga także reguł, nie samego obrazka |
| `w7-pl-c-klosy`, `5d9f04f39` | Lawenda | Porównanie obrysu i faz z aktualnym katalogiem |
| PR713/695/717/729/724 i pozostałe z raportu | Mapy zdarzeń, licencje, scenariusze QA, kopia tekstów | Statusy PR są historyczne. Wybrać konkretną zmianę i udowodnić jej użyteczność |

## Procedura jednej paczki importu

Pierwsza paczka jest **masowa**, obejmuje cały zatwierdzony katalog, a wykonuje ją Codex 1 przez rozbudowane `EmberLibraryWindow`/importer w menu **„Ogrodek AI/Import Ember 2D do Inbox”**. Docelowo `Assets/ImportedEmber/Inbox/{Icons,UI,Props,Buildings,Plants,Animals,NPC,House,Masks}` i jeden manifest. Wymagane: dry-run → import partiami → możliwość wznowienia → ponowne uruchomienie bez duplikatów. Grok Bot/G przygotowuje źródła i manifest; żaden inny operator nie zapisuje Editor.

Manifest każdego logicznego assetu: `assetId, family, sourceRepo, sourcePath, commit, sha256, variants, size, alpha, anchor, tintMask, unityPath, guid, workingStatus, licenseStatus, releaseScope, importResult`. Osobne wyniki: zaimportowany / duplikat z aliasem / niedostępne źródło / błąd konwersji / archiwalny. Nie ucinać kolejki po pierwszych 50 dobrych ikonach. 1316 w starszym indeksie oznacza pliki wybranych katalogów snapshotu, nie całą nową listę około 700 logicznych assetów z gałęzi.

Poza masterem odzyskuj konkretny plik ze wskazanego commita, w tym zamknięty PR #714; nie ma wymagania scalenia PR. `golden-v1/v2` wskazane jako odrzucone 2D można skatalogować archiwalnie w Inbox, ale nie zastępować nimi sprite25 w grze. 3D/RTS, referencje z podpisami i wycofana postać nie stają się assetami produkcyjnymi. Maski z raportu `przydatne-z-repo.md` mają własną kolejkę T49; konwersja bazuje na wymiarach i kontrakcie kanałów, nie zgadywaniu. Licencje nieznane są zapisane; przed wydaniem używany asset musi mieć dowód pochodzenia.


1. Na start w T06 wybierz **cały zatwierdzony katalog A–H**; w kolejnych podpięciach wybieraj elementy potrzebne w danym ekranie. Nadaj stabilne assetId i docelowe zastosowanie.
2. Znajdź oryginał po nazwie z planszy w snapshot/public, potem art-source, pełniejszym klonie i konkretnym commicie. Zapisz wszystkie miejsca sprawdzone. Brak pliku w Unity oznacza „do importu”, nie „do generowania”.
3. Wybierz jedno źródło wysokiej jakości. Dołącz commit, hash, format, wymiary, alpha, license/source proof, status artystyczny. Zachowaj oryginał bez zmian.
4. Dopasuj importer kopii: bilinear dla malowanego artu, rozdzielczość wynikająca z rozmiaru w grze, PPU/pivot z anchor. UI 9-slice korzysta z slices. Nie stosuj Bottom do portretu/ikony panelu automatycznie.
5. Konwersja WebP/RGBA/masek ma zachować kolor i alpha. Maski `.rgba` wymagają wymiarów/metadanych; nie zgaduj kanałów. Nie wprowadzaj nowego tint, jeśli sprite już jest poprawnym wariantem.
6. Zintegruj z jednym istniejącym ekranem/stacją, sprawdź na 390×844 i 540×960, w normalnym/dużym tekście, na dwóch tłach alpha.
7. Odbiór obrazu i licencji osobno; dopiero oba dają `istnieje-gotowe` dla wydania. Nie zmieniaj stanu masowo po samym skopiowaniu plików.

## Generacja wyjątków

Status `brak` musi mieć opis poszukiwań i funkcję w konkretnej karcie. Najpierw korekta istniejącej warstwy lub odzyskanie oryginału, potem generator z właściwą referencją. Dla postaci generować co najwyżej ukryte brakujące części, nie inną Basię. Animować natywnie w Unity, bez Kling. Pierwszy masowy import, konwersja masek i animacje natywne: 0 kredytów. Nowa generacja korzysta z konkretnego limitu Axx w budżecie 1000 = 3 + 997, dopiero po wykazaniu braku; żadnej produkcji dla wycofanej postaci.

Przykładowy przyszły prompt **wyłącznie dla potwierdzonego braku**:

> Użyj dołączonego oryginału konkretnej postaci jako jedynej referencji tożsamości. Uzupełnij wyłącznie niewidoczny fragment ramienia wymagany do istniejącego rigu. Zachowaj kolory, brązowy kontur, proporcje i geometrię połączenia. Przezroczyste tło. Nie zmieniaj twarzy, stroju ani pozostałej sylwetki. Zwróć pojedynczą część; ocena w ruchu nastąpi przed importem produkcyjnym.

Manifest AI jest rejestrem produkcji, nie potwierdzeniem praw przez sam model. Nie wpisywać do niego nieznanego autora jako „AI/CC0”.
