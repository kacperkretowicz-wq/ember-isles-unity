# Plony i jakość wynikająca z pielęgnacji — 13.10.2026

## Wdrożony zakres

Nowe rzeczywiste sadzenie i odrost byliny rozpoczynają zapisany cykl uprawy. Cykl
ma stabilny `cycleId`, czas posadzenia, bieżące godziny stresu, łączne godziny stresu,
liczbę podlewań i milimetry deszczu. Ten sam stały krok zegara live/offline zapisuje
stres według granic wilgotności gatunku. Dobra wilgotność zmniejsza bieżący stres
dwa razy szybciej; historia `stressTotal` pozostaje i wpływa na jakość zbioru.
Odsączenie zeruje bieżący stres, zachowując łączny stres cyklu.

Zbiór używa oryginalnego FNV-1a/Mulberry32 z kluczem
`seed + ':' + cycleId + ':harvest'`. Pierwszy rzut daje ilość z przedziału włącznie;
następny, gdy jest potrzebny, daje jakość. Przy stresie poniżej 1 h szanse wynoszą
25% okazały / 45% ładny / 30% zwykły. Od 1 h szansa ładnego wynosi 35%, reszta jest
zwykła. Stres **większy** niż połowa tolerancji wymusza zwykły plon. Istniejące
źródłowe flagi `weak`, `nibbled`, `hardened` zachowują oryginalny wpływ na ilość
i jakość; nie dodano generatora szkodników, kryzysów ani nowych sposobów hartowania.

Tolerancje i rzadkości wyeksportowano z rzeczywistych 66 `PLANTS` w source-snapshot.
Katalog zachowuje 52 istniejące wpisy graficzne, a odblokowane są nadal 6 gatunków. Funkcja Edytora
`GardenCatalogCareMigration.Apply()` odświeża wyłącznie dane reguł istniejących
wpisów katalogu; nie podmienia kwiatów, sprite'ów faz ani woreczków nasion.

## Zapis i konsumenci plonów

Schema 4 dodaje stosy `GardenStock.lots` z jakością, kolorem i informacją o czasie
zbioru. Stosy są właścicielem plonów. Pole `GardenStock.inventory` pozostaje
zgodnym wstecznie agregatem do odczytu; każdy zapisany agregat musi być równy sumie
stosów. Mutacje plonów w jednym miejscu aktualizują agregat. Zapis z rozbieżną
sumą jest odrzucany i odzyskiwany z poprawnego `.bak`.

Rzeczywisty Unity `JsonUtility` zamienia nieobecne/null tablice na puste `[]`.
Dlatego stan ma jawne `lotsInitialized`; dawny agregat przy pustej, niezainicjowanej
tablicy przechodzi do zwykłego stosu, a zainicjowane stosy nadal wymagają dokładnej
zgodności sum. Normalizacja odbywa się przed podniesieniem schematu, także przy
zapisie wykonanym przez sam zegar. W próbie Unity serializer zmienił liczbę godzin
stresu z `1.9999999999999933` na `1.9999999999999931` (1 ULP); wyłącznie asercja
numeryczna zapisu używa tolerancji `1e-12`. Ilości, ID i jakość są nadal sprawdzane dokładnie.

Stary stock migruje raz do zwykłego stosu z nieznanym wiekiem. Ilości, nasiona,
nieznane gatunki i istniejące bukiety pozostają. Nie można odtworzyć historycznej
opieki dawnych cykli: ich pierwszy zbiór pozostaje zwykły, a kolejne realne sadzenie
lub odrost rozpoczynają rejestrowaną pielęgnację. Unity ma własny allocator cykli;
nie deklarujemy migracji identyfikatorów ani zapisu Three.js.

Sprzedaż zaokrągla cenę **sztuki** przed mnożeniem przez ilość: słaby ×0,6,
zwykły ×1, ładny ×1,3, okazały ×1,7. Trzy okazałe róże kosztują 3 ×27 =81,
a nie zaokrąglone 3 ×16 ×1,7 =82.

Zamówienia Haliny akceptują dowolną jakość i zdejmują stosy od najniższej ceny
jednostki, zachowując cenniejsze kwiaty. Ich ustalona nagroda nadal jest liczona
ze zwykłej ceny bazowej, dokładnie jak w oryginalnym `orders.js`.

Pracownia pozwala wybrać jakość na istniejącej karcie gatunku. Szkic, cena i atomowe
ułożenie korzystają z tych samych stosów. Nieudana kompozycja nie zużywa części
plonów. Bukiet przejmuje rzeczywistą jakość/kolor łodyg i zachowuje źródłowe
zaokrąglenie wartości całego bukietu. Stosując źródłowe mnożniki, okrągły słoik
z jedną okazałą i jedną zwykłą różą ma wartość 71.

Koszyk pokazuje liczby jakości i rzeczywistą wartość. Wybrana rabatka ma krótką
wskazówkę wynikającą z progów wilgotności. `NativeGarden.LastHarvest` i
`LastHarvestQuality` udostępniają wynik dla oprawy zbioru; istniejące zdarzenia
`Planted`, `Watered`, `Harvested` nadal emitują się tylko przy udanej czynności.

## Dowody i ograniczenia

W osobnym harnessie wykonano 1476 wektorów z rzeczywistym JavaScript
`harvestPlot` i `itemUnitPrice`: 6 gatunków, 2 ziarna, 24 ID cyklu, granice stresu
oraz kombinacje flag słabości, podgryzienia i zahartowania. Ilość, jakość i cena
jednostkowa C# zgadzały się dla każdego wektora. Wykonano także rzeczywiste
`fulfillOrder` i porównano zdejmowanie tańszych plonów; migracja agregatu nie
naliczyła plonów drugi raz. Poprzednie 22 sprawdzenia zegara oraz 19 odizolowanych
testów zapisu/zegara nadal przechodzą w harnessie z serializacją System.Text.Json.

`GardenQualityEvidence.Run(katalog)` przygotowuje 24 odizolowane sprawdzenia
w Unity: dane aktywnego katalogu, migracja, sumy stosów, wiek, progi jakości,
zaokrąglenia, konsumpcja, atomowy szkic, stres live/offline, reset bylin i pliki
tymczasowe. Samo istnienie tych sprawdzeń nie jest wynikiem PASS. Root wykonuje
kompilację, `UnityEngine.JsonUtility`, te scenariusze oraz Play Mode na osobnym
profilu SessionState. Testy nie odczytują profilu użytkownika w AppData.

Po korekcie normalizacji root wykonał w rzeczywistym Unity Editor **24/24 PASS**
dla `GardenQualityEvidence` i **23/23 PASS** dla `GardenClockEvidence`; kompilacja
zakończyła się bez błędów. Ponowiony rzeczywisty `GardenPersistenceEvidence`
uzyskał **22/22 PASS** po korekcie rozpoznawania brakującej wersji starego pliku
(`persistence-editor-fixed.json`). Unity `JsonUtility` stosuje inicjalizatory pól
również przy braku pola JSON; mały osobny odczyt wersji rozpoznaje ten przypadek
przed właściwą migracją. Ilości plonów i nasion starych sześciu rabatek pozostają
w jednym kanonicznym magazynie. Pełne odpowiedzi są w folderze bieżącego zadania
`work/validation/*-editor-fixed.json`. `GardenQualityRuntimeEvidence` dodaje
odizolowany scenariusz rzeczywistych czynności i UI; jego wynik Play Mode
musi zostać odczytany oddzielnie. Same testy Edytora nie dowodzą tego scenariusza.

Root wykonał następnie rzeczywisty Play Mode na osobnym sześciogrządkowym profilu:
**46/46 PASS**, bez błędów. Sanitized wynik zachowano w
[`quality-runtime-2026-10-13.json`](quality-runtime-2026-10-13.json); zawiera tylko
asercje oraz wynik, bez danych profilu użytkownika i bez ścieżek osobistych.
Próba użyła prawdziwych przycisków i raycastów UI: sadzenie z nasion przy zerowych
monetach, zakończone podlewanie, dojrzałość przez zapisany zegar, źródłowe trzy
okazałe róże za 81, koszyk za 97 z dodanym zwykłym kwiatem, świadomy wybór jakości,
bukiet za 89 i jego zapis, Halina zdejmująca tańsze plony za 53, sprzedaż ostatniej
okazałej róży za 27 oraz brak podwójnego dochodu przy pustym koszyku. Pula efektów
ma stale sześć obiektów; efekty były aktywne po zbiorze i zakończone po 1,6 s.
Pozycje oraz skale zaakceptowanych kwiatów w sześciu rabatkach pozostały zgodne.
To wynik tej wersji przed końcową korektą czytelności toasta; po korekcie root
powtórzy gate. Nie jest to dowód wykonania gry na fizycznym urządzeniu Android.

Nie portowano jeszcze epizodów pomocy/uśpienia, narzędzi opieki, kolorystycznych
wariantów kwiatów, podłoża, nawozów, sezonów, szklarni, zapylaczy, rynku czy starzenia
ceny. Kolor istniejącej metadanej jest zachowywany, ale nie losujemy nowej barwy,
której nie przedstawiają zaakceptowane grafiki. To port jakości/ilości i wspólnych
konsumentów, a nie deklaracja pełnej migracji gry ani akceptacji wizualnej.
