# UI i kontakt ogrodu z podłożem — 13.10.2026

Stan raportu: 17:44 CEST. Projekt: `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity`, scena `Assets/Scenes/MojOgrodekSprite.unity`, Unity `6000.6.5f1`. Raport obejmuje prezentację HUD i cienie kontaktowe. Basia, reakcje czynności, zegar uprawy i jakość plonów mają osobne zakresy oraz raporty; ich samo istnienie nie jest tutaj zaliczeniem QA.

## Co jest zapisane, a co jeszcze czeka

| Zakres | Dowód | Stan |
| --- | --- | --- |
| Kompaktowy HUD, Kronika dotykowa, komunikaty 3,8 s, ukrywanie kontrolek pod szufladami | `GardenHudFocus.cs`, `InstallGardenVisualFocus.cs`; instalator wykonany przez operatora żywego Editor; jedna referencja GUID komponentu HUD w zapisanej scenie | Wdrożone; rzeczywiste trafienia i zachowanie PASS 540×960 oraz 390×844 |
| Ciepłe cienie Haliny, Basi, Zdzisława, studni, stołu i latarni | `GardenContactShadow.cs`; sześć referencji GUID w zapisanej scenie; wspólny `Assets/Materials/GardenContactShadow.mat` | Wdrożone; mesh, grounding i renderowane próbki PASS w obu rozmiarach |
| Widok telefonu 540×960 | `C:/Users/kretowicz_k/Documents/Codex/2026-10-13/1/work/phone-after-first.png`, zapis 16:17:42 | Obejrzany rzeczywisty kadr Game View; sześć grządek; nie jest wynikiem pełnego helpera |
| 540×960 z ośmioma grządkami | `Docs/Evidence/visual-focus-540-pass-2026-10-13.json`, źródło `work/validation/ui540-fixed/visual-focus-validation.json` | PASS 195/195, `errors: []`, normalny profil i kopie niezmienione |
| 390×844 z ośmioma grządkami | `Docs/Evidence/visual-focus-390-pass-2026-10-13.json`, źródło `work/validation/ui390/visual-focus-validation.json` | PASS 195/195, `errors: []`, normalny profil i kopie niezmienione |
| Zachowanie zaakceptowanych kwiatów w zapisanej scenie | `flower-identity-2026-10-13.json`, niezależny od Editor odczyt YAML bieżącej sceny i `git show HEAD` | PASS: sześć grządek, 36 tych samych instancji, bez różnic |
| Kompilacja po rozszerzeniu helpera | Roslyn z instalacji Unity; 48 aktualnych plików runtime oraz instalator, 49 wejść; kod powrotu 0 o 17:03 | PASS kompilacji statycznej; żywy recompile i runtime pozostają osobnym dowodem |

Pierwszy zakończony `work/validation/ui540/visual-focus-validation.json` miał `passed: false`, 81 zapisanych sprawdzeń. Powtórzenie po naprawie 540×960 oraz osobny Play 390×844 mają każde `passed: true`, 195 sprawdzeń i `errors: []`. Nie ma dowodu fizycznego telefonu, finalnego buildu mobilnego ani pełnego odbioru całej gry. Wyniki dotyczą opisanego zakresu UI i kontaktu, nie automatycznie pozostałych mechanik.

**195/195 nie obejmuje małych kontrolek wewnątrz pracowni/sklepu**: jakości84×26, opcji40px, akcji własnego bukietu42px, powrotów44–52px ani rozbudowy54px w jednostkach referencyjnych. Przy390 wiele z nich ma mniej niż44 rzeczywiste piksele, a nowy selector jakości zachodzi na prostokąt podpisu łodygi. Następny port i konkretny plan bez zmian artu/ekonomii opisuje `Docs/Handoff/workshop-touch-port-2026-10-13.md`; jest rozpoznany, niewdrożony.

### Pierwszy Play 540×960 i wykryta blokada

Rzeczywisty wynik potwierdził osiem centrów grządek w bezpiecznej strefie, zgodne trafienia Physics2D i brak UI na tych punktach. Potwierdził również wysokość/trafienia głównych kontrolek przed szufladą, wygaśnięcie zwykłego komunikatu przy aktywnym Text, utrzymanie ostrzeżenia i otwarcie Kroniki rzeczywistym pointerem w rozszerzonej strefie.

Następne sprawdzenie nie przeszło: przy otwartej Kronice przycisk Ogród o faktycznym prostokącie `(16, 4, 122.5, 64)` został zasłonięty przez `Kronika · osłona świata`. Probe operatora punktu `(77.25, 36)` znalazł najpierw osłonę bez Button, dopiero potem Ogród. To błąd kolejności UI, nie fałszywa asercja. Kadr: `work/validation/ui540/Kronika-blocked.png`.

Kod naprawy zapisano w `GardenHudFocus.KeepPersistentUiAboveDrawers()` i instalatorze: trwała nawigacja oraz waluty/koszyk są ustawiane nad istniejącą szufladą i osłoną. Osłona nadal blokuje świat, a pielęgnacja, pogoda i mała Kronika pozostają wyłączone dla raycastów pod szufladą. Helper rozszerzono o trafienia wszystkich czterech wejść nawigacji i koszyka przy otwartej Kronice. Statyczna kompilacja, trwałe zastosowanie instalatora przez operatora i powtórzony Play 540×960 PASS: naprawa jest potwierdzona w tym rozmiarze.

Pierwszy Play potwierdził niezmienione SHA256 normalnego profilu, `.bak` i `.tmp`. Zakończył się przed końcową próbą kontaktowych cieni, przywracania szuflad oraz porównaniem 36 kwiatów podczas całej sekwencji. Drugi, zakończony Play 540×960 potwierdził również te części, w tym wszystkie 36 instancji/rodziców/pozycji/skal, oraz ponownie identyczne hashe normalnego profilu i kopii.

Pełny pierwszy wynik zachowano również w `Docs/Evidence/visual-focus-540-first-failure-2026-10-13.json`, aby ponowna próba nie nadpisała dowodu początkowej blokady.

### Niezależny przegląd obrazów z PASS 540×960

Obejrzano bezpośrednio `work/validation/ui540-fixed/Ogrod.png`, `Kronika.png` i `Kontakt_on.png`, wszystkie w rzeczywistym rozmiarze 540×960. Tekst HUD i Kroniki jest czytelny; nie ma widocznego ucięcia polskich etykiet ani istotnego rozmycia. Cztery dolne wejścia mają równy odstęp i pełne podpisy. Szuflada nie przykrywa ich ani górnego koszyka; pielęgnacja i pogoda są schowane. List Kroniki kończy się widocznym zdaniem, karta nagrody mieści się w papierze.

W Ogrodzie dwie nowe puste grządki i sześć oryginalnych są widoczne, a cienie nie tworzą ciemnych plam ani ostrych pierścieni. Prawa nowa grządka jest blisko krawędzi ekranu, lecz jej badany collider mieści się w rzeczywistym kadrze; to powód, by zachować kontrolę 390×844, nie dowód błędu 540. Ocena położenia Basi należy do osobnego zakresu resident. W tym przeglądzie nie ma potrzeby wzmacniania cieni, zmiany odstępów zakładek ani ruszania zaakceptowanych kwiatów.

### Zakończony Play i przegląd 390×844

Niezależnie odczytano JSON z `work/validation/ui390`: PASS 195/195, `errors: []`, dokładny `Screen` 390×844, osiem grządek, wszystkie osiem centrów w safeArea bez UI i ze swoim colliderem Physics2D. Normalny profil, `.bak` oraz `.tmp` mają identyczne hashe przed/po. Także oryginalne 36 instancji/rodziców/pozycji/skal, szuflady, ostrzeżenia i cienie przeszły pełną sekwencję.

Faktyczna wysokość głównych akcji, nawigacji i poszerzonej Kroniki wynosi 46,22 px przy tym Canvas scale, powyżej przyjętych 44 px. Próba kontaktów znalazła 51 ciemniejszych próbek; w 540×960 było ich 56. Są to próby renderowania, z ograniczeniami ruchu między klatkami opisanymi niżej.

Obejrzano bezpośrednio `ui390/Ogrod.png` i `Kronika.png` w rzeczywistym rozmiarze. Nie ma widocznego ucięcia etykiet, listu ani panelu nagrody; cztery podpisy nawigacji pozostają rozdzielone i czytelne. Prawa nowa grządka mieści się w kadrze. Świat jest mniejszy niż w 540×960 z powodu istniejącego dopasowania kamery do ośmiu grządek; nie wymaga to zmiany zaakceptowanych kwiatów. To Game View z pełną zgłoszoną strefą bezpieczną, nie kontrola fizycznego urządzenia z wycięciem ekranu.

## Zapisany zakres prezentacji

- Górny HUD zachowuje istniejące waluty i koszyk. Skrócona, klikalna Kronika otwiera istniejącą zakładkę zadań, obok pozostaje pogoda.
- Przyciski pielęgnacji i cztery wejścia nawigacji zachowują funkcje. Główne kontrolki oraz przezroczyste poszerzenia Kroniki i zmiany gatunku mają po 64 jednostki referencyjne wysokości. To nie jest automatycznie 64 piksele telefonu: helper mierzy wysokość po przeliczeniu Canvas i wymaga co najmniej 44 faktycznych pikseli.
- Zwykły komunikat znika po 3,8 s z przejściem 0,16 s. `statusLabel` pozostaje aktywny; widoczność prowadzi `CanvasGroup`. Karta nie przechwytuje raycastów. Timer zwykłego komunikatu jest wstrzymany pod szufladą.
- Ostrzeżenia pozostają widoczne do zastąpienia tekstu przez grę. Rozpoznanie jest listą aktualnych fragmentów wiadomości (`brakuje`, `błąd`, `nie można`, limit, naprawa zegara itd.), nie typowanym API ważności. Nowe teksty krytyczne wymagają uzupełnienia tej listy lub późniejszego jawnego poziomu komunikatu.
- Otwarta szuflada ukrywa wybór grządki, pielęgnację, pogodę i małą Kronikę wraz z ich możliwością trafienia. Wejście do Ogrodu i pozostała nawigacja pozostają dostępne. Dezaktywacja komponentu przywraca widoczność, a listener Kroniki jest dodawany/usuwany parami.
- Sześć cieni to współdzielony materiał i małe meshe: 97 wierzchołków oraz 160 trójkątów na kontakt, alfa koloru 0,17. Sorting `-3990` umieszcza je nad podłożem i pod przedmiotami; bez nowych świateł, źródeł tekstur i natywnych cieni. Mesh powstaje w Play, nie jest tymczasowym assetem zapisanym w YAML. Ponowny instalator używa istniejących obiektów.

Kadr 540×960 pokazuje mniejszą zajętość ekranu przez HUD i zachowane podpisy akcji. Dom, ścieżka i ogród są bardziej widoczne. Lampy nie należy zmniejszać na podstawie wcześniejszego kadru samego świata: w rzeczywistym kadrze telefonu jej skala odpowiada miejscu przy ganku. Cienie są spokojne; mocniejsza alfa nie jest potrzebna bez wyniku próby kontaktu.

## Niezależny dowód zachowania kwiatów

Porównanie wykonano tylko odczytem zapisanej sceny; nie używało żywego Editor i nie zmieniało YAML. Bazowy commit: `76f8b8bf039dc2a092ed9a7ca87edbe810f1529f`.

- Liczba zapisanych grządek: `6 → 6`; liczba oraz unikalność referencji kwiatowych SpriteRendererów: `36 → 36`.
- Identyczne uporządkowane referencje `root`, `soil`, `flowers` i czterech źródłowych faz każdego gatunku.
- Identyczne pełne dokumenty GameObject, Transform i SpriteRenderer wszystkich kwiatów: aktywność, komponenty, sprite, materiał, kolor, sorting, pozycja, skala i rotacja.
- Identyczne pozycje, skale, rotacje i rodzice także na całym łańcuchu przodków. Listy dzieci wspólnych przodków pominięto, ponieważ celowo dodano tam kontaktowe cienie i elementy innych zakresów.
- SHA256 pełnego uporządkowanego snapshotu przed/po: `46cfeaa510b8554b04c5c05a704e648c5441bd735e68ab0cc51d3deb7a2d20c1`.

Szczegóły i identyfikatory 36 instancji są w `flower-identity-2026-10-13.json`. Skrypt porównania: `C:/Users/kretowicz_k/Documents/Codex/2026-10-13/1/work/visual-audit/CompareSceneFlowers.ps1`.

`work/flowers-start.json` i wcześniejszy wynik `CodexGardenReview.Flowers` równy `{}` nie są dowodem: dynamiczna klasa snapshotu nie została poprawnie zserializowana przez JsonUtility. Powyższe porównanie ma niezależne, rzeczywiste dane YAML.

Inspekcja instalatorów: `InstallGardenVisualFocus` ma snapshot i końcową asercję kwiatów, a jego zapis dotyczy UI i cieni. `InstallResidentActivity` pracuje na rigu Basi, klipach oraz kończynie; nie ma pętli modyfikującej `garden.beds` ani kwiaty. `InstallGardenActionReactions` instaluje osobne efekty reakcji. Ostatecznym dowodem ich wspólnego wpływu na zapisane kwiaty jest porównanie sceny, nie sam komentarz w kodzie.

W runtime istniejący `NativeGarden` zmienia niewielką rotację wiatru i dobiera sprite fazy do stanu uprawy. Helper porównuje podczas swojej pracy tożsamość, rodzica, lokalną pozycję i skalę oryginalnych 36 kwiatów; nie traktuje legalnej fazy i wiatru jako uszkodzenia artu. Osiem grządek powstaje z osobnego profilu QA, a nie przez zapis ośmiu grządek do sceny użytkownika.

## Bezpieczne uruchomienie `GardenVisualFocusEvidence.Begin`

Helper nie uruchamia się automatycznie. Operator ustawia osobny profil przed wejściem w Play. Musi on istnieć, dawać osiem zgodnych wpisów roślin i osiem obiektów grządek, a co najmniej jedna dodana grządka od indeksu 6 musi być pusta. Nie przerabiać normalnego profilu gracza w celu przygotowania testu.

Istniejący osobny plik `C:/Users/kretowicz_k/Documents/Codex/2026-10-13/1/work/validation/eightbed-fixture.json` miał podczas odczytu schema 2; obecne DTO ma schema 4. To fixture do migracji w osobnej ścieżce, nie dowód bieżącego schematu. Po wczytaniu potwierdzić aktualną migrację i faktyczny stan ośmiu grządek.

Pierwszy rzeczywisty UI Play użył już `work/validation/ui-eight-540.json`; niezależny odczyt tego pliku po próbie potwierdził schema 4, osiem wpisów roślin i pustą dodaną grządkę. Poniższe wywołanie używa dokładnie tej istniejącej osobnej ścieżki. Jeśli drugi Play ma inny fixture, zmienić razem ścieżkę SessionState oraz argument `Begin`, aby odpowiadały faktycznemu `SaveProfilePath`.

Przykład ustawienia przed Play, przez operatora Editor:

```csharp
var qaPath = @"C:\Users\kretowicz_k\Documents\Codex\2026-10-13\1\work\validation\ui-eight-540.json";
UnityEditor.SessionState.SetString(GardenSaveRepository.ValidationSavePathKey, qaPath);
```

Ustawić rzeczywisty Game View w aktywnej grupie Android na 540×960; grupy 0 nie zakładać jako aktywnej. Kamera musi renderować cały `Screen` i nie mieć `targetTexture`. Po wejściu w Play, zamknięciu szuflady i zakończeniu wczytywania:

```csharp
var qaPath = @"C:\Users\kretowicz_k\Documents\Codex\2026-10-13\1\work\validation\ui-eight-540.json";
var garden = UnityEngine.Object.FindFirstObjectByType<NativeGarden>();
GardenVisualFocusEvidence.RequireIsolatedProfile(garden, qaPath);
var probe = garden.GetComponent<GardenVisualFocusEvidence>();
if (!probe) probe = garden.gameObject.AddComponent<GardenVisualFocusEvidence>();
probe.garden = garden;
probe.Begin(qaPath,
    @"C:\Users\kretowicz_k\Documents\Codex\2026-10-13\1\work\validation\ui540",
    540, 960, 8);
```

Dla drugiego, osobnego Play ustawić Game View na 390×844 oraz wywołać:

```csharp
probe.Begin(qaPath,
    @"C:\Users\kretowicz_k\Documents\Codex\2026-10-13\1\work\validation\ui390",
    390, 844, 8);
```

`probe` musi należeć do bieżącego Play; po ponownym wejściu znaleźć/dodać go tak jak w pierwszym przykładzie. Nie uruchamiać ponownie na ślepo po timeout. Sprawdzić `probe.Finished`, `probe.Passed`, `probe.Failure`, `probe.Report`; poprawny koniec daje log `GARDEN_VISUAL_FOCUS_PASS` i JSON z `passed: true`. Oczekiwany czas to około 13–16 s plus renderowanie/zapis PNG; 30 s jest rozsądnym pierwszym oknem oczekiwania, nie gwarantowanym limitem. Game View powinien pozostać aktywny: helper używa `WaitForEndOfFrame`.

Po zakończeniu obu prób i wyjściu z Play operator wywołuje `GardenSaveRepository.ClearValidationPath()`. Helper pozostaje komponentem tylko tego Play i nie jest zapisywany do sceny.

### Gwarancje i zakres sprawdzenia

- `Begin` odrzuca normalny profil gracza, inną ścieżkę niż faktycznie załadowane `SaveProfilePath` i każdą ścieżkę wewnątrz `Application.persistentDataPath`. Odrzuca też zapis obrazów do katalogu profilu gracza, otwartą szufladę, brak instalacji/wyposażenia UI i równoległe uruchomienie.
- Helper nie wywołuje `Save`, `RefreshState`, kupowania, sadzenia, zbioru ani sprzedaży. Zegar gry może normalnie zapisywać wyłącznie wcześniej wskazany profil QA. SHA256 normalnego profilu oraz `.bak` i `.tmp` jest sprawdzany przed/po helperze; przygotowanie sesji przed `Begin` wymaga osobnej kontroli operatora.
- Pierwsze sprawdzenie geometrii zbiera wszystkie osiem centrów (`root.position + up * 0.35`, zgodnie z istniejącym tap targetem), dokładne piksele, `Screen.safeArea`, `camera.pixelRect`, ich część wspólną i projekcję bounds własnego collidera. `EventSystem.RaycastAll` musi nie znaleźć zasłaniającego UI. `Physics2D.OverlapPointAll` musi trafić własną grządkę, a priorytet studni/gościa/stołu i najbliższej grządki musi rozstrzygnąć właściwy indeks. Ta część niczego nie klika ani nie wybiera.
- Wszystkie osiem rekordów `bedTouches` zapisuje się również przy pierwszej nieudanej asercji. To dowód dostępności centrów, nie pełnego obrysu każdego kwiatu lub każdego punktu całego collidera.
- Kontrolki UI sprawdzane są po rzeczywistej projekcji do ekranu: strefa bezpieczna, wysokość minimum 44 px, pierwsze trafienie EventSystem. Kronika, Sklep, Okolica, koszyk i wybór gatunku otwierają istniejące szuflady przez zdarzenia pointer-down/up/click; bez bezpośredniego `onClick.Invoke`.
- Kontrola obejmuje wygaśnięcie zwykłego komunikatu, zachowanie ważnego ostrzeżenia, przejrzystość raycastów, wstrzymanie timera podczas szuflady i powrót kontroli po zamknięciu. Przed asercją ukrycia w szufladzie jest teraz oczekiwanie `fadeSeconds + 0.05`, aby nie mylić trwającego przejścia z błędem gry.
- Sześć cieni ma poprawny mesh, materiał, położenie i sorting. Kontakt jest także porównywany na prawdziwych pikselach zrzutów z włączonym/wyłączonym cieniem. Próba minimum sześciu ciemniejszych próbek jest wstępnym dowodem renderowania; ruch NPC i wiatru między klatkami może wpływać na próbki. Nie zastępuje stabilnego baseline ani oceny wizualnej obrazów.
- UI i wybór grządki są przywracane, podobnie włączenie cieni i wybrany obiekt EventSystem. Przerwanie Play przed końcem oznacza brak zakończonego dowodu, nie PASS.

Pliki wyniku: `visual-focus-validation.json`, `Toast.png`, `Ogrod.png`, `Ostrzezenie.png`, `Kronika.png`, `Kontakt_on.png`, `Kontakt_off.png`. Obrazy muszą mieć dokładnie wymiary aktualnego `Screen`; RenderTexture o zadanym rozmiarze nie spełnia warunku.

## Dwie niewdrożone małe poprawki graficzne

Poniższe są propozycjami po obejrzeniu źródłowego artu i referencji. Nie zmieniono ich assetów, shaderów ani sceny.

1. **Delikatny ruch samych koron istniejących drzew.** Obecny `Assets/ImportedEmber/gold-tree.png` ma czytelny zakotwiczony pień i duże plamy liści; w kadrze telefonu drzewa są statyczne. Osobny wariant natywnego shaderu może poruszać jedynie górne partie o około 0,5–1 px w 540×960, z niezależnymi fazami i nieruchomym dołem. Istniejący `PaintedPlant.shader` jest punktem technicznym odniesienia, lecz jego maski surowego UV nie kopiować bezmyślnie do atlasu. Maskę korony oprzeć na lokalnej wysokości sprite’a i jego bounds, z dolnym pniem zablokowanym. Nie przypisywać wariantu kwiatom. Warunek odbioru: brak dryfowania pnia i cienia, brak rozciągniętych konturów, czytelność w obu rozmiarach telefonu.
2. **Kilka drobnych, źródłowych akcentów trawy przy krawędzi ścieżki.** Referencja `Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` ma spokojne jednolite podłoże i rzadkie kępki. Dostępny oryginalny asset `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/unity-publish-repo/ember-isles/public/assets/sprites/art-composition/bd-grass-tuft@2x.webp` został obejrzany; ma przezroczystość i ciepły kontur zgodny z zestawem. Ewentualnie zaimportować kopię do osobnego katalogu artu Unity i użyć 3–5 małych kępek przy zakręcie drogi i skraju ganku. Nie zagęszczać wnętrza grządek ani miejsc tapnięć; bez colliderów, powtarzanej kratki i nowych kwiatów. `stone.png` to pełna nieprzezroczysta tekstura brukowa, a `decorations_stone_default.png` to obły dekor w ziemnej obwódce; nie udają referencyjnych płaskich szarych stopni, więc nie są proponowane jako szybki chodnik.

Kierunek i nienaruszalność kwiatów są zapisane w `ArtDirection/VisualDirection.md`. Te małe propozycje nie wymagają nowych płatnych obrazów ani Unity AI Generator.

## Dostępne narzędzia Unity a użycie generatorów AI

Faktycznie użyte są bezpłatne oficjalne CLI/Pipeline oraz natywne komponenty Unity. Zainstalowany Assistant `2.20.0-pre.2` zawiera narzędzie `Unity.AssetGeneration.GenerateAsset` i możliwości image/spritesheet/humanoid animation. Probe operatora 16:42 wykazał: konto SignedIn, sieć dostępna, brak powiązanego Cloud Project, Cloud `NotConnected`, brak pobranych rekordów abonamentu i punktów. Nie potwierdza to darmowego limitu generowania. Generator nie został wywołany w tym zakresie, trial/zakupy/warunki nie były aktywowane.

[Oficjalne Unity AI FAQ](https://unity.com/features/ai) potwierdza bezpłatność CLI/MCP i brak wymogu abonamentu AI dla samego MCP. [Dokumentacja Unity Credits](https://docs.unity.com/en-us/ai/credits/credits-about) opisuje zużywanie kredytów przy generowaniu zasobów. Zewnętrzne generowanie artu przez operatora i natywny Animator to osobne działania; nie opisywać ich jako użycia Unity AI Generator.

Dodatkowe rozpoznanie CLI znalazło istniejącą organizację `kacperkretowicz` (owner) oraz Cloud project `Mój ogrodek`. Operator po QA odczytał LegacyId `kacperkretowicz`, powiązał istniejący projekt i wykonał oba przygotowane odczyty asynchroniczne poza `Assets`. Raw SDK potwierdził o 17:40:54 CEST: przydział i saldo **0**, `CanSpendPoints=false`, `HasAiSubscription=false`, `EligibleForFreeGrant=false`, `FreeCreditsGranted=false`, warunki AI niezaakceptowane; włączenie obu funkcji AI ma wartość true. To rzeczywiste wartości, nie wcześniejsze unknown. Dane i sanitized dowody opisuje `Docs/Evidence/unity-ai-access-2026-10-13.md`. Generator, trial, grant, akceptacja warunków i płatności nie były uruchomione.
