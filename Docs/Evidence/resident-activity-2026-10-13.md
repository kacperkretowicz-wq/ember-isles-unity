# Aktywność mieszkańców — 13 października 2026

## Stan wdrożony: Basia

Projekt: `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity`.
Scena: `Assets/Scenes/MojOgrodekSprite.unity`.

Główny agent zastosował `AgentScripts/InstallResidentActivity.cs` w żywym
edytorze. Pliki wygenerowane przez Unity oraz zapis sceny potwierdzają:

- `Assets/Animations/ResidentActivities/BasiaActivities.controller` zawiera
  stany `Idle`, `Greeting`, `ArrangeBouquet` oraz parametry `Greet` i
  `ArrangeBouquet`. Powitanie może przerwać pracę przez przejście Any State.
- `Basia_ActivityIdle.anim` i `Basia_ActivityGreeting.anim` są osobnymi kopiami
  oryginalnych klipów. Źródłowy kontroler i klipy w `MainResidents` zachowano.
- `Basia_ArrangeBouquet.anim` jest natywnym, niepętlącym się klipem 5,8 s.
  Sekwencja: przygotowanie, zgięcie ręki, trzy ruchy przedramienia/dłoni,
  pochylenie głowy i spokojny powrót. Rysunek starej prawej ręki ustępuje
  nowym segmentom w 0,52 s. W finalnej korekcie powraca przez przejście
  alpha w 4,56–4,74 s, a nowe segmenty wyłączają się w 4,75 s.
- Źródłowe głowa, włosy, tułów, strój i nogi pozostają oryginalnymi częściami A5.
  Nowe są wyłącznie rękaw/bark i przedramię/dłoń, wygenerowane built-in imagegen
  według oryginalnych plików Basi. Pełny prompt i pochodzenie zapisano w
  `Assets/Art/ResidentActivities/SOURCE.md`. Nie są to assety Cats & Soup.
- Unity zaimportowało dwa sprite'y z rzeczywistą przezroczystością:
  `Basia_UpperArm` 266 × 516 px i `Basia_ForearmHand` 558 × 212 px,
  512 pixels per unit, bilinear, bez kompresji i mipmap.
- Komponent `GardenResidentActivity` jest zapisany na obiekcie `Basia` z
  odwołaniami do istniejącego Animatora i `GardenBouquetDisplay`.
  `firstReactionDelay = 1.15`, `repeatDelay = 24`.
- Aktywność reaguje na rzeczywistą widoczność bukietów, odczytuje ich istniejące
  identyfikatory i nie wywołuje `Save`, `Ensure`, tworzenia, sprzedaży, zwrotu,
  odbioru nagrody ani zmiany ekwipunku. Po usunięciu ostatniego bukietu powraca
  do Idle; odświeżenie trwa maksymalnie około 0,3 s plus przejście 0,22 s.

Główny agent początkowo wywołał `InstallResidentActivity.AlignStation(0)` i
zapisał pierwsze stanowisko Basi przy lewym miejscu na bukiet, w pozycji
`(3.7141378, 2.5880075, 0)` i skali
`(0.78, 0.78, 0.78)`, zamiast poprzedniej pozycji około `(5.37, 2.10, 0)`.
`CozyResident` jest wyłączony, a jego `home` odpowiada nowemu stanowisku.
Klip nie animuje korzenia postaci ani nóg. Ta pozycja wymaga jeszcze oceny
z rzeczywistych kadrów pod kątem kontaktu ze stołem, krzesłem i warstwami.

Po naprawie zasłonięcia `AlignReadableStation()` zmieniło wyłącznie kolejność
dwóch istniejących punktów prezentacji i wyrównało Basię do prawego punktu.
Aktualny zapis sceny potwierdza `(4.3164635, 2.6205657, 0)` i skalę 0,78.
Tylko pracująca ręka ma własne sortowanie nad stołem; ciało zachowuje głębię
wyznaczaną od nieruchomych stóp.

## Zweryfikowane działanie; osobna ocena wyglądu

Poprawiony rzeczywisty przebieg `resident-fixed` zakończył się PASS:
150 klatek, zero błędów runtime, zero naruszeń korzenia i nóg. Oryginalną
treść wyniku skopiowano do
`Docs/Evidence/resident-activity-functional-PASS-2026-10-13.txt`; SHA256
kopii jest zgodny z plikiem wyniku. Nie jest to dowód końcowej jakości artystycznej.

Potwierdzone w tej wersji: rzeczywisty autonomiczny start, renderer starej
ręki wyłączony i dwa nowe włączone, naturalne zakończenie oraz odrębne
przerwania przez powitanie i usunięcie bukietu. Po samym ruchu struktura
JSON i bajty pliku profilu nie zmieniły się. Normalny profil użytkownika
pozostał nietknięty. Odległość dłoni od widocznej podstawy łodyg wyniosła
0,003 jednostki w `.24` i 0,005 w `.46`.

Niezależny przegląd obrazów `.24/.46/.75`, `returned_idle` i klatek wokół
podmiany ręki potwierdził:

- Poprawione stanowisko pokazuje głowę, koszulę i część zielonego tułowia,
  a dolna część ciała pozostaje naturalnie za stołem. Pierwsza wersja miała
  widoczną praktycznie samą głowę; to zasłonięcie usunięto.
- W odsłoniętym powrocie nie widać pustej dziury barku ani rozłączenia łokcia.
  Ręka jest ciągła. Sama widoczność rendererów nie była podstawą tej oceny;
  obejrzano rzeczywisty obraz.
- W `.24/.46` róże zasłaniają znaczną część łokcia i dłoni. Fizyczny kontakt
  jest poprawny, ale główne poprawki kompozycji są słabiej czytelne niż
  odsunięcie ręki w powrocie. Pozycja źródłowych oczu nie została zmieniona;
  ruch głowy jest pochyleniem, nie nowym rysunkiem spojrzenia.
- Nowe segmenty mają gładszy i cieńszy obrys niż powiększony stary raster.
  To nadal widoczna różnica wykończenia w zbliżeniu i punkt do dalszej
  pracy, nie pełna zgodność z referencją.
- Klatki `frame_0055` → `frame_0056` ujawniły zmianę kształtu/obrysu oraz
  około 19 px przesunięcia dłoni w zbliżeniu 900 × 900, czyli około
  0,065 jednostki. Funkcjonalny PASS nie wykrywał tego skoku.

Kadry oceny zachowano w `Docs/Evidence/ResidentActivity-2026-10-13`.

Po zgodzie na krótką korektę zapisaną wyłącznie w instalatorze przygotowano
dopasowanie końcowych kątów dwóch stawów do oryginalnego punktu dłoni oraz
natywny crossfade alpha 0,18 s w 4,56–4,74 s. Reset alpha jest także w
Idle/Greeting. Nie zmieniono długości ręki, materiałów, grafiki źródłowej,
stanowiska, nóg ani głównych kluczy kontaktu `.24/.46`.
Główny agent zastosował tę korektę i ponowił rzeczywiste QA. Finalny przebieg
`resident-final` zakończył się PASS: 152 klatki, zero błędów runtime,
zero naruszeń korzenia i nóg, nadal poprawny kontakt, przerwania, widoczność
segmentów i niezmieniony zapis. Oryginalny finalny wynik zachowano jako
`Docs/Evidence/resident-activity-final-functional-PASS-2026-10-13.txt`,
z potwierdzonym zgodnym SHA256 kopii.

Przegląd finalnych klatek powrotu 53–56 oraz Idle potwierdził, że dawne
nagłe przesunięcie dłoni około 19 px zostało wyraźnie ograniczone: końcowe
pozycje dłoni są teraz blisko siebie, a powrót odbywa się z przejściem alpha.
Nie wyznaczono nowej różnicy pikselowej automatycznym pomiarem, więc nie
należy podawać ścisłej wartości pozostałego przesunięcia.

Pozostałe ograniczenie jest widoczne w `frame_0055`: podczas 0,18 s
przejścia przenikają się dwa różne obrysy ręki. Jest to krótkie nałożenie
nowej, cieńszej zgiętej ręki i starego, grubszego rastra, nie dwie stale
włączone, w pełni nieprzezroczyste kończyny. Klatka 56 i Idle pokazują
ponownie jedną źródłową rękę. Płynność podmiany poprawiono, ale pełna
zgodność kształtu i stylu nadal pozostaje zadaniem artystycznym.

Finalne obrazy punktowe i klatki przejścia zachowano w
`Docs/Evidence/ResidentActivityFinal-2026-10-13`. Helper zapisuje kadry
z nominalną częstością do 12 Hz (`nextFrame = Time.time + 1/12`), a nie
24 Hz. Koszt zapisu PNG może zmniejszyć faktyczną częstość. Numeru klatki
nie należy przeliczać na dokładny czas klipu przy założeniu 24 fps;
przejście zlokalizowano przez rzeczywistą zmianę obrysów w zapisanych
obrazach. Punkty `.24/.46/.75` są natomiast próbkowane z rzeczywistego
postępu Animatora.

Finalny wynik jest funkcjonalnym PASS z przeprowadzoną oceną wizualną
i wskazanymi ograniczeniami. Nie jest pełną akceptacją jakości równą
referencjom ani Cats & Soup. Po zgłoszeniu source ready autor nie
prowadził kolejnego strojenia C# podczas końcowego QA i rozpoczęcia builda.

### Historia pierwszego FAIL i poprawki

Aktualizacja po pierwszym rzeczywistym QA: przebieg zatrzymał się przy
znormalizowanym postępie 0,24, na asercji widoczności obu nowych segmentów
i wyłączenia starej ręki. Kadry w
`C:\Users\kretowicz_k\Documents\Codex\2026-10-13\1\work\validation\resident-first`
potwierdzają dodatkowo zasłonięcie tułowia/ramienia przez cały stół.
To rzeczywisty FAIL, nie ukończona walidacja.

Przyczyny rozpoznane: dotychczasowy syntetyczny binding DiscreteCurve nie
sterował skutecznie rzeczywistymi rendererami w Play Mode; po przeniesieniu
stanowiska aktualizowana od stóp grupa Basi ma około 4622, poniżej stołu 4629.
Źródłowy raster stołu ma nieprzezroczyste piksele dokładnie nad środkiem piersi
i prawym barkiem obecnego stanowiska.

Przygotowana korekta, oczekująca zastosowania przez głównego agenta:

1. `InstallResidentActivity.Apply()` odczytuje kanoniczny binding renderera
   przez `AnimationUtility.GetAnimatableBindings`, zapisuje krzywe skokowe
   przez FloatCurve i przed zapisaniem wymaga skutecznego natywnego
   `SampleAnimation` w 0,24 oraz powrotu w Idle/Greeting.
2. `InstallResidentActivity.AlignReadableStation()` ustawia prawy istniejący
   punkt jako pierwszy w `display.slots` i oblicza kontakt Basi około
   `(4.32, 2.61)`. Nie przenosi slotów, stołu ani kwiatów. W tym miejscu
   pierś i barki wypadają poza nieprzezroczystym blatem, podczas gdy biodra
   i nogi pozostają naturalnie za stołem.
3. Wyłącznie `BouquetActivityArm` otrzymuje własny SortingGroup z
   `sortAtRoot=true`, order stołu +1, poniżej bukietów. Cały mieszkaniec
   zachowuje dotychczasowe sortowanie od stóp.

Powtórzone QA i nowe kadry muszą potwierdzić tę korektę. Natywny sample
instalatora sam nie dowodzi poprawnego przejścia w Animatorze ani jakości
warstw w ruchu.

Pierwszy FAIL pozostaje historią. Poprawiony wynik funkcjonalny i kadry
opisano wyżej. Dalszy przegląd jakości i najnowszej korekty return nadal
nie uzasadnia twierdzenia, że animacja dorównuje Cats & Soup.

## Dokładne uruchomienie QA

Wymagania przed uruchomieniem:

1. Edytor skończył kompilację bez błędów; właściwa scena jest otwarta.
2. Przed wejściem w Play Mode ustawiono istniejący mechanizm
   `GardenSaveRepository.ValidationSavePathKey` na osobny, absolutny plik
   profilu. Helper odmawia pracy z normalnym profilem użytkownika.
3. `NativeGarden` i jego zapis są załadowane poprawnie, nie trwa podlewanie ani
   lot nagrody, `Time.timeScale > 0`, `Animator.speed > 0`.
4. Basia ma wdrożone nowe części ręki i kontroler, stół ma rzeczywisty display
   z miejscem `slots[0]`, a gatunek `rose` istnieje w katalogu.
5. Helper dodaje się dopiero w Play Mode na tymczasowym obiekcie. Nie zapisuje
   się go w scenie ani prefabie.

Przykładowe przygotowanie osobnego profilu w Edit Mode, przez bieżący `eval`:

```csharp
var dir = @"C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity\Docs\Evidence\resident-activity-live";
System.IO.Directory.CreateDirectory(dir);
UnityEditor.SessionState.SetString(GardenSaveRepository.ValidationSavePathKey,
    System.IO.Path.Combine(dir, "fixture.json"));
return "Resident QA uses an isolated fixture; enter Play Mode now.";
```

Można użyć już przygotowanego przez głównego agenta osobnego profilu QA.
Brak `fixture.json` powoduje zwykłą inicjalizację profilu przez istniejący
`NativeGarden`; normalny profil nie jest kopiowany ani nadpisywany.

Po wejściu w Play Mode należy wykonać dokładnie ten kod przez `eval`:

```csharp
var g = UnityEngine.Object.FindAnyObjectByType<NativeGarden>();
var r = UnityEngine.Object.FindAnyObjectByType<GardenResidentActivity>();
var holder = new UnityEngine.GameObject("Resident activity evidence (temporary)");
var e = holder.AddComponent<GardenResidentActivityEvidence>();
e.garden = g;
e.resident = r;
e.outputDirectory = @"C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity\Docs\Evidence\resident-activity-live";
e.recordFrames = true;
e.requireFingertipContact = true;
e.contactTolerance = .24f;
return "Resident evidence started on the isolated profile.";
```

Standardowe wywołanie CLI przy obecnym dostawcy Pipeline:

```powershell
$project = 'C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity'
$snippet = @'
// W tym miejscu dokładny kod C# z odpowiedniego bloku powyżej.
'@
unity command eval --caller plugin --skill unity-feature-implementation --project-path $project $snippet
```

Kontrola wyniku przez `eval`:

```csharp
var e = UnityEngine.Object.FindAnyObjectByType<GardenResidentActivityEvidence>();
return e == null ? "missing evidence runner" :
    "finished=" + e.Finished + "; passed=" + e.Passed + "; failure=" + e.Failure;
```

Pierwsza reakcja w helperze ma 0,55 s zamiast produkcyjnych 1,15 s; ponowienie
jest odsunięte na 1000 s, żeby nie przeszkadzało w odrębnych przypadkach.
Normalny przebieg zajmie około 15–25 s czasu symulacji z kosztami zapisu PNG
zależnymi od maszyny. Po około 30 s należy odczytać status. Przy awarii
warunku helper kończy się z `FAILED.txt`, `Finished=true`, `Passed=false`
i komunikatem `RESIDENT_ACTIVITY_FAILED`. Sukces daje `validation.txt`,
`Finished=true`, `Passed=true` i `RESIDENT_ACTIVITY_PASS`.

Kadry punktowe powstają przy znormalizowanym postępie `.24/.46/.75`, czyli
około 1,392 / 2,668 / 4,35 s klipu. Każdy punkt ma obraz sceny 540 × 960 i
zbliżenie 900 × 900. Dodatkowe kadry: `returned_idle`, `greet_interrupt`,
`empty_table_idle`. Folder `frames` zbiera zbliżenia z nominalną częstością
do 12 klatek/s.

Helper tworzy prawdziwy bukiet przez `Create` i `AddToExhibition` na kopii
osobnego profilu. Dodatkowe dwie róże są zużywane przez istniejące reguły;
potem porównywane są cała struktura JSON i bajty zapisane na dysku przed
samą prezentacją i po niej. `CancelExhibition` jest osobnym, celowym działaniem
testowym i jego wynik staje się nowym punktem odniesienia. Na czas sprawdzania
wyłączony jest `NativeGarden.Update`, aby wzrost i jego cykliczny zapis nie
zmieniały porównania; Animator nadal działa.

Sprawdzane są: automatyczny start i widoczność właściwych segmentów,
kontakt dłoni z pierwszym widocznym bukietem w granicy 0,24 jednostki,
powrót do Idle, jeden zakończony cykl, osobne liczenie przerwań przez `Greet`
i usunięcie bukietu, odmowa pracy przy pustym stole, zakotwiczenie korzenia
i obu nóg na każdej klatce, brak zmian zasobów/roszczeń/zapisu przez
prezentację oraz niezmieniony SHA256 lub brak normalnego pliku użytkownika.
Stan osobnego profilu i ustawienia aktywności są przywracane po sukcesie
albo błędzie. Po zakończeniu i wyjściu z Play Mode należy wywołać
`GardenSaveRepository.ClearValidationPath()` w Edit Mode.

Ocenę wizualną trzeba wykonać osobno: szyja, bark, łokieć, podmiana sylwetki
ręki, kontakt ze stołem, warstwy krzesła i zgodność palety/obrysu w skali gry.
Widoczność właściwych rendererów nie dowodzi braku szwu ani dobrej animacji.

## Rozpoznane rozszerzenie: Pan Zdzisław — przygotowana instalacja

Aktualny Zdzisław zachowuje źródłowy rig `SourceResidentCutout`, nieruchome
nogi i korzeń w `(-5.087, 3.54, 0)`, skala 0,78. `CozyResident` jest wyłączony.
Kontroler `Assets/Animations/MainResidents/zdzislaw.controller` ma Idle i
Greeting, a klipy mają odpowiednio 18,8 s i 2,65 s. Źródłowe powieki są
ukryte; ich prostokątny pasek nie jest poprawnym mrugnięciem.

Źródłowy `source-snapshot/ember-isles/src/core/garden/residents.js` opisuje
Zdzisława jako „Pszczelarz i leśnik”, lubiącego lawendę, słonecznik, rumianek
i dziką różę. Sensowne rozszerzenie prezentacji to obserwowanie owada lub
zmiany pogody z jego obecnego stanowiska, bez nowej ekonomii czy fikcyjnej
pracy przy nieistniejącym ulu.

Proponowany pierwszy etap:

- Osobny `Observe` 4–5 s: chwila zaciekawienia, pochylenie głowy 2–3°, krótki
  spokojny ruch ramienia najwyżej 1–2°, drugi ogląd i powrót. Bez obracania
  całej sylwetki, chodzenia, przesuwania nóg i dużego gestu prostą wycinanką.
- Reakcja na faktyczny, widoczny `GardenButterfly` blisko głowy lub na zmianę
  `NativeGarden.IsRaining`, z odstępem około 30–40 s. Referencje cache'owane;
  odczyt pogody/owada jest prezentacją i nie dopisuje postępu.
- Nowy kontroler jako kopia oryginalnego, zachowane `Greet`; powitanie
  przerywa Observe i wraca do Idle. Źródłowe klipy pozostają bez zmian.
- Bez przypisywania istniejącemu motylowi funkcji pszczoły ani nowych praw
  do nektaru/miodu. Prawdziwe spojrzenie oczu i mrugnięcie potrzebują
  odpowiedniej grafiki, a ruch do kapelusza potrzebowałby zgiętej ręki.

Po rozpoznaniu przygotowano oddzielne nowe pliki:

- `Assets/Scripts/GardenZdzislawObservation.cs` — sam odczyt bieżącego motyla
  i kierunku; brak wywołań zapisu, ekwipunku, upraw czy nagród.
- `AgentScripts/InstallZdzislawObservation.cs`, `Apply()` — jawny instalator
  do zastosowania przez głównego agenta w Edit Mode.

Instalator wymaga rzeczywistego `GardenButterfly` w tej samej scenie i jego
źródłowych rendererów. Tworzy własne assety w
`Assets/Animations/ZdzislawActivities`, kopie oryginalnych Idle/Greeting,
klipy obserwacji w lewo/prawo i natywny BlendTree `ButterflySide` w stanie
`ObserveButterfly`. Klip trwa 4,6 s. Głowa pochyla się do 2,9°, prawa ręka
do 2,8° albo lewa do 2,2°; tułów do 0,35°, bez ruchu korzenia i nóg.
To pochylenie głowy ku stronie owada, a nie nowe grafiki kierunku oczu.

Runtime wymaga aktywnego motyla, co najmniej jednego aktywnego renderera ze
sprite'em i alpha >0,25, pozycji w viewport kamery oraz odległości od głowy
nie większej niż 6,25 jednostki. Pierwsza możliwość reakcji: 0,95 s,
odstęp następnych: 36 s. Zniknięcie/ukrycie owada powoduje powrót do Idle;
`Greet` przerywa obserwację. Liczniki Start/Complete/Interrupted są wyłącznie
diagnostyką prezentacji.

Stan w chwili przygotowania tych plików: instalacja i żywe QA Zdzisława
oczekują. Autor nie wywoływał edytora. Źródłowych animacji/kontrolera,
grafiki, pozycji Zdzisława ani kwiatów nie zmodyfikowano. Po zgłoszeniu
gotowości autor wstrzymał zapisy C# na czas pierwszej serii Play głównego
agenta. Należy ocenić rzeczywiste klatki i zakończyć QA Basi oraz Zdzisława
przed stwierdzeniem jakości ruchu.
