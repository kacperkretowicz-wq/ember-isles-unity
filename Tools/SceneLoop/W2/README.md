# W2 — r16b: margines wyposażenia po odbiorze 75/81 (offline)

Wszystkie sześć FAIL z `odbior-r16b-2` kończyło się tym samym LayoutValidator:
`R16-LAKA-N-krzew-1` miał 9,42477 px od góry zamiast wymaganych 24 px.
Wcześniejsze asercje R12/R13/R14/R16 przechodziły. Generator sprawdza teraz
pełną alfę krzewów, podszytu i ula przed przyjęciem pozycji. Kontrola danych C#
dzieli listę wyposażenia z LayoutValidator; Python niezależnie sprawdza jego
105 elementów. Regresje odtwarzają starą pozycję i próg na czterech krawędziach.

Nowe offline: Python **99/99**, C# **76/76**, geometria **584/584**, wybrane
asercje NUnit **14/14**; 6 assemblies skompilowanych. Krzew ma 150,5203 px
marginesu; wszystkie elementy wyposażenia ≥58,3584 px. Zmieniło się wyłącznie
16 rekordów północnej łąki (krzew + 15 drobnych nasadzeń), bez dodawania/usuwania
obiektów. Trawa **46,9747% PIL**, wobec 46,9672% na wejściu; istniejący próg
45–60% bez zmiany. To wartość bliska dolnej granicy orientacyjnego celu 50–60%,
bez dodatkowej przebudowy gęstości mapy.

Dowody: `/workspace/koordynacja/review/w2-budowa/fix-r16b-frame/`.
Scena/prefab pozostają dokładnie stanem wejściowym. **Unity nie uruchamiano**;
81/81 EditMode, nowy render i zapis/reload/prefab wymagają odbioru koordynatora
po regeneracji. Bez commit/merge/push i osłabiania testów EditMode.

# Historia — r16: kontynuacja r16b (offline, bez Unity)

Zachowano częściowe zmiany r16b na `5255ef5`. Podejście pasieki wyznaczane jest
poza rzeczywistą podstawą i marginesem drogi; regresja odtwarza błąd starej pozycji.
Uzupełniono fixturę bramki 81 EditMode oraz obsługę brakujących stref w kontrakcie C#.
`prepare.py`, `verify.py`, `audit_r16.py OUT`, walidatory `quality_r12/13/14/16.py`,
`compile.py OUT --rules` i 97 testów Python W2 przechodzą. Wybrane asercje danych
można odtworzyć przez `offline_editmode.py OUT --bin KATALOG_KOMPILACJI`.
To adaptery danych/alfy, bez wykonania testów sceny Unity.

Nowe dowody: `/workspace/koordynacja/review/w2-budowa/r16-audyt/resume-r16b/`.
Polerka zachowuje surowy kandydat dotyczący wiszących liści `gold-bush` (49 instancji);
diagnoza i pomiar właściwych stóp w `POLERKA_TRIAGE.json` / `polish-canopy-probe.json`.
Trawa PIL 46,9672%; rdzeń, kamera, 20 działek i 50 przeszkód zachowane.
Odbiór 81 EditMode, render i LayoutValidator sceny pozostają u koordynatora.

Poniżej historia r15 i wcześniejszych rund.

# W2 — r15: czytelne kępy, zagajniki i wyposażony targ (bez Unity)

R15 odpowiada na odrzucenie wyglądu r14. `layout_r15.py` używa sześciu
źródłowych kwiatów świata w skali 0,155–0,35 D. Łąki mają po 20 kęp, gęsty
środek i luźniejsze obrzeża; nie występują miniatury 2–9 px z r14. Nowe
pochodne kwiatów i płotka są bajtowo identyczne z oryginałami. Lokalne skale
i GUID dotyczą wyłącznie W2; oryginalne importery pozostają bez zmian.

Wnętrze uzupełniają dwa mieszane zagajniki (5+12 drzew), trzy grupy miedz
z odłożonym zbożem i skrzyniami, solitery i kwietniki przy dojściach. R14
zachowuje ścieżki do ławek nad stawami. Grupy zbiorów przesuwają się razem:
płotki zachowują wspólną oś. Rezerwacje obejmują rzeczywiste podstawy, dolną
alfę drzew, wszystkie drogi, płoty, działki, znaki i chroniony rdzeń.

Plac targowy ma 90 px marginesu od lewej krawędzi telefonu i wycięty narożnik
przy tabliczce 10; kontrakt wymaga odstępu 24 px od pełnej alfy tabliczki.
Dwie skrzynki warzyw, dwa kosze, trzy donice, meble i sprzedawca uzupełniają
stoisko. Drugie stoisko ma `Locked`, `zablokowany=true` i brak aktywnej
sprzedaży. Kłódka całego targu pozostaje na poziomie 2, a działki 8–27
rosną według odległości. Bez dodatkowych podpisów i etykiet kosztów.

```bash
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/prepare.py
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/verify.py /tmp/r15-geometry.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r12.py /tmp/r15-contact.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r13.py /tmp/r15-zones.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r14.py /tmp/r15-natural.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/compile.py /tmp/r15-compile --rules
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s Tools/SceneLoop/W2/tests
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/audit_r15.py /tmp/r15-kadry
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/polish_r14.py /tmp/r15-kadry --render /tmp/r15-kadry/podglad-PIL-bez-nakladki.png
```

`audit_r15.py` porównuje historyczny Unity r14 z bieżącym PIL, w tym kadry
2×/3× oraz repozytoryjne wzorce. Eksporter polerki rozpoznaje numer rundy.
Wywołanie polerki bez eksportu czyta zapisany YAML r14; należy zachować ten
raport osobno od spójnej prognozy r15. Heurystyczne alarmy wymagają triage.

Dowody i samooceny: `/workspace/koordynacja/review/w2-budowa/r15-audyt/`.
Scena i prefab pozostają zapisanym r14. **Unity nie uruchamiamy**; 75 EditMode
wyłącznie kompilujemy. Bramka odbioru odrzuca historyczny XML r14 69/69.
Nowy render silnika, LayoutValidator sceny, save/reload/prefab oraz odbiór
wyglądu pozostają u koordynatora. Bez commit/push/merge, pakietów i kredytów.

Poniżej historia wcześniejszych rund; wymaganie drobnych kwiatów r14 jest
zastąpione przez czytelne kępy r15.

# W2 — r14: naturalne łąki, mieszany las i czytelny targ (bez Unity)

`layout_r13.py` zachowuje podział stref i nakłada `layout_r14.py`: ciągłe,
deterministyczne losowanie bez siatki, zatoki obrysu łąk, gęstsze środki,
sześć źródeł kwiatów i małe kwiaty pomiędzy kępami. Najbliżsi sąsiedzi są
porównywani po źródłowym PNG, także przy różnych rozmiarach. Las ma liściaste,
iglaste i dwa dzikie owocowe, trzy rozmiary, zmienny skraj i podszyt. Kopie
PNG są bajtowo identyczne z oryginałami; różne skale dotyczą wyłącznie W2.

Targ ma wklęsły obrys poza działkami/tabliczkami i ≥36 px marginesu telefonu.
W4 stoi z tyłu pośrodku, towar po bokach, sprzedawca obok, ławka/stół i dwie
donice pozostawiają wejście od zachodniej drogi. Pozycja S r14:
**(-14,84287; -1,47243)**, kotwica w telefonie **(280; 850)**.
Punkty klienta i wejścia są przeliczone z układu r14. Poziom **2**, wielkość
W4, zasady dystansu od domu/drogi, rdzeń, kamera i ekonomia pozostają objęte
wcześniejszymi regresjami. Dwa solitery, dwa kamienie, dwa kwietniki przy
rozwidleniach, pusty drogowskaz i dojścia do istniejących ławek porządkują polany.

Kontakt drzew obejmuje dolne 18% rzeczywistego profilu alfy, także niskie
gałęzie. Rezerwacje targu chronią pełne wyposażenie przed nasadzeniami.
`W2NaturalContract`, `quality_r14.py`, negatywne regresje C#/Python i rozszerzony
LayoutValidator pilnują naturalności, kadru, tabliczek oraz akcentów. Bramka
odbioru wymaga **69 EditMode** i nowych metod r14; historyczne 64/64 r13 nie
stanowi odbioru r14. Unity w tej rundzie nie uruchamiamy.

```bash
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/prepare.py
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/verify.py /tmp/r14-geometry.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r12.py /tmp/r14-contact.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r13.py /tmp/r14-zones.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/quality_r14.py /tmp/r14-natural.json
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/W2/compile.py /tmp/r14-compile --rules
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s Tools/SceneLoop/W2/tests
```

Dowody: `/workspace/koordynacja/review/w2-budowa/r14-audyt/`. `audit_r14.py`
tworzy kadry 2×/3× r13 Unity ↔ r14 PIL i porównania ze wzorcami repo.
`polish_r14.py OUT --render PNG` używa gotowych narzędzi
`/workspace/wt-narzedzia/Tools/Polish` na spójnej prognozie generatora. Nie
łączy nowego planu ze starą sceną r13. Alarmy heurystyczne i ich klasyfikacja
są odrębnym dowodem; nie zastępują renderu i LayoutValidatora w silniku.

Poniżej historia r13 i wcześniejszych rund. Dawne pozycje S i liczniki
nie są bieżącym kontraktem r14.

# W2 — r13: strefy i duży zachodni targ (offline, bez Unity)

Bieżący generator nakłada `layout_r13.py` na przypięte źródła r8 i wcześniejsze
korekty geometrii. Jeden sad owocowy w dokładnych rzędach, dwie łąki, las
liściasty/iglasty gęstniejący na zachodnim i wschodnim skraju, dwie jawne polany,
spokojne stawy z ławką, kamieniem i trzcinami. Nadmiarowe nasadzenia i stare
powiązania są zachowane w `w2_odlozone` oraz `r13_sloty_zrodlowe`. W działkach
stoją wyłącznie jawne przeszkody z oryginalnej pięćdziesiątki.

Targ: duży brukowany plac, cały w stałym kadrze, oryginalny W4 bez beczek,
Zdzisław jako sprzedawca, dwie skrzynki towaru, skrzynia nasion, ławka/stół i
kwietne donice. Kłódka **2** w głębi kadru, przed działkami **8–27**. Bruk jest
częścią rzeczywistej powierzchni dróg i unii pokrycia; nie maskujemy go jako
trawy. S zachowuje (-12,75; 0), skalę i odsunięcie od domu. Mechanika sprzedaży
pozostaje poza sceną budowy.

`r13_assets.py` zapisuje niewielką pochodną trzcin z własnej geometrii wektorowej
(`reeds-r13.svg`, kontur #5c3d2e). Osobna pochodna tej samej ławki służy
odpoczynkowi nad wodą; oryginalny importer i reguła mebli przy stole nie zmieniają
się. Pozostałe nowe wpisy rejestru wskazują istniejące oryginały z pochodzeniem
/hash/GUID. Bez AI, pakietów i kredytów.

```bash
python3 Tools/SceneLoop/W2/prepare.py
python3 Tools/SceneLoop/W2/verify.py /tmp/r13-geometry.json
python3 Tools/SceneLoop/W2/quality_r12.py /tmp/r13-contact.json
python3 Tools/SceneLoop/W2/quality_r13.py /tmp/r13-zones.json
python3 Tools/SceneLoop/W2/compile.py /tmp/r13-compile --rules
python3 -m unittest discover -s Tools/SceneLoop/W2/tests
python3 Tools/SceneLoop/W2/audit_r13.py /workspace/koordynacja/review/w2-budowa/r13-audyt
```

`W2ZoneContract` i niezależny Python odrzucają rozsyp kwiatów, drugi/krzywy sad,
las na polanach, gąszcz przy stawie, przypadkowe drzewa w działkach, mały targ,
brak sprzedawcy/towaru/nasion/donic i obcięcie wyposażenia. `W2ContactGeometry`
obejmuje także całe nowe wyposażenie targu i stawów. LayoutValidator sprawdza
jego rzeczywistą aktywność i alfę w kadrze. Nowa bramka wymaga **64 EditMode**;
historyczne r12c **59/59** nie odbiera r13. W tym zadaniu wyłącznie kompilujemy
testy silnika. Odbiór Unity i wyglądu zostaje u koordynatora.

Audyt r12c, kadry przed/po 3×, porównania R04/R01/JS i wyniki offline:
`/workspace/koordynacja/review/w2-budowa/r13-audyt/`. Podgląd PIL jest jawnie
opisany; nie stanowi nowego renderu Unity. Kamera, rdzeń 6/36/stół, poziomy,
50 przeszkód (35/15/25 w danych), W1, mapa v3, sceny i prefab są chronione.

Poniżej historia wcześniejszych rund; dawne liczby nasadzeń i grup nie są
kontraktem bieżącej kompozycji r13.

# W2 — r12: jakość z bliska, bez Unity

Bieżące zlecenie 16.10 22:36–22:39 zastępuje wcześniejsze L1 straganu: osobny
plac 8,8×6,4 kratki z W4, kłódką **2**, ławką/stołem i kwiatami, z dojściem od
zachodniej drogi. W4 pozostaje w (-12,75; 0), daleko od domu. Działki pozostają
na poziomach **8–27**, ściśle wg odległości. Mechanika tutorialu nie jest wdrażana w W2.

`layout_r12.py` nakłada na źródłowy r8 i układ r9/r10/r11 kontrolę kontaktów,
podstaw, dróg i przęseł. Wykorzystuje wyłącznie istniejące warianty rejestru.
`prepare.py` tworzy kontakt wzdłuż dolnej alfy; płaskie obiekty mają krótki cień,
a Y-sort używa stóp/kotwicy z planu (także dla nieaktywnych obiektów), z ordinal ID
przy remisie; offset kontaktu cienia nie zmienia rangi obiektu. Oryginalne PNG, importery i wszystkie
131 rekordów rdzenia pozostają bez zmian. W2 ma proceduralną warstwę podłoża,
wyłączoną z pomiaru pokrycia razem z cieniami i cyframi.

`quality_r12.py` oraz `W2ContactGeometry` sprawdzają drogi, płoty i rozdzielenie
podstaw; Python sprawdza też alfę cienia, fizyczne podpory przęsła i teren.
LayoutValidator odrzuca przesunięcie samego sprite'a/cienia, skalę cienia i brak kontaktu.
Bramka odbioru wymaga teraz **59 EditMode** i 21 liczb (20 działek + targ).
Nie wolno stosować historycznego XML 54/54 jako odbioru r12.

Poprawka po odbiorze r12 **57/59**: walidacja odtworzonej sceny/prefabu zachowuje
manifest cieni z kontekstu źródłowego. Test zapisu sprawdza wszystkie publiczne
pola W2 i referencje do własnej hierarchii, również dla kwiatów nieaktywnych,
cieni i targu. Pełny LayoutValidator obejmuje też aktywną instancję prefabu.
Nowy odbiór Unity pozostaje wymagany; kompilacja offline nie jest wynikiem 59/59.

```bash
python3 Tools/SceneLoop/W2/prepare.py
python3 Tools/SceneLoop/W2/quality_r12.py /tmp/w2-contact.json
python3 Tools/SceneLoop/W2/verify.py /tmp/w2-geometry.json
python3 Tools/SceneLoop/W2/compile.py /tmp/w2-compile --rules
python3 -m unittest discover -s Tools/SceneLoop/W2/tests
python3 Tools/SceneLoop/W2/audit_r12.py /workspace/koordynacja/review/w2-budowa/r12-audyt --r11 /workspace/koordynacja/review/w2-budowa/odbior-r11
```

Nowe dowody, pełna lista ID/XY, kadry 3× i samoocena:
`/workspace/koordynacja/review/w2-budowa/r12-audyt/`. Odbiór rzeczywistego renderu,
LayoutValidator sceny oraz save/reload/prefab pozostaje do wykonania przez
koordynatora. **Unity w r12 nie uruchamiano**, `.unity/.prefab` bez zapisu,
bez nowych grafik źródłowych, wydatków i commit/push/merge.

Poniżej historia wcześniejszych kontraktów; L1 i liczniki 20/54 są historyczne.

# W2 — budowa r11 na planie r8

## Runda r11 — pozostałość tabliczki przy lewej krawędzi

`PLAN-r8.json` zawiera `W7-drogowskaz` jako dekoracyjny `znacznik_wjazdu`,
z grafiką `lock-sign.png`, bez parenta i poziomu. Nie ma go w katalogu odblokowań
ani harmonogramie r8: to pozostałość, nie zablokowany budynek/system. Generator
odkłada źródłowy rekord do `w2_odlozone`. Jego własne dojście `P7-wjazd-zachodni`
traci jedyny cel (potwierdzone przez C# i lint), więc trafia do
`w2_odlozone_sciezki`, z dokładną geometrią r10. Operacja jest po losowaniu zieleni.
Pozostałe 1295 obiektów i 43 drogi, poziomy 8–27, kamera, cienie i katalog bez zmian.

Każda kłódka musi mieć numer zgodny z poziomem powiązanej działki oraz widoczny
obrys/płot. Kontrakt danych wymaga relacji 1:1 i pełnego śladu; LayoutValidator
sprawdza też rzeczywiste sprite'y, w tym nieaktywne i bez metadanych.
Regresje odrzucają przywrócenie W7, brak numeru/parenta/śladu, duplikat relacji
i dodatkowy sprite kłódki. Bramka wymaga **54 przypadków EditMode**, w tym r11;
tutaj testy sceny tylko kompilujemy. **Unity nie uruchamiano.**
Dowody i decyzja: `/workspace/koordynacja/review/w2-budowa/r11/` oraz nadrzędny
`STATUS.md`. Poniższe sekcje zachowują historię.

## Runda r10 — dokładnie trzy korekty, bez Unity

- Generator nie tworzy etykiet kosztów ani znaczników przeszkód. Wszystkie 50
  rekordów oczyszczania i ich koszty/czas/nagrody pozostają w danych. Dawne PNG
  kosztów są zachowane jako nieużywane pochodne. Walidator odrzuca także
  nieaktywne i pozbawione referencji sprite'y kosztów, również po reload/prefabie.
- Oryginalny W4 bez beczek, z niezmienionym cieniem i skalą, stoi przy zewnętrznej
  `P7-zachod-laka`, podstawa `(-12,75; 0)`. Minimum od środka domu: **2 D**;
  punkt klienta przed frontem `+y` najwyżej **0,25 D** od drogi. Przebudowana tylko
  własna odnoga `P-stall`; wszystkie pozostałe pozycje i główne drogi jak w r9.
- Poziomy **8–27** wynikają z sortowania odległości **w kratkach** od środka
  rdzenia `(10,10)` (remis: ordinal ID), nie z odległości w spłaszczonym rzucie.
  Kolejny poziom = `max(minimum_r8, poprzedni+1)`. Minima r8, harmonogram,
  ceny i Soon pozostają. Indeks, katalog i liczby tabliczek są zgodne.

Bramka wymaga teraz **48 EditMode** i czterech metod regresji r10; tych testów
tutaj tylko kompilujemy. Poprawka lintu dotyczy wyłącznie kontraktu W2 z `runda>=10`.
`Validation/POCHODZENIE.json` zachowuje hashe upstream i osobno hashe lokalnej
poprawki; korpus i reguły W1 bez zmiany. Offline: `compile.py --rules`,
`verify.py`, vendored lint/korpus oraz `python3 -m unittest discover -s Tools/SceneLoop/W2/tests`.
Dowody i końcowy raport: `/workspace/koordynacja/review/w2-budowa/r10/` i nadrzędny
`STATUS.md`. **Unity nie uruchamiano; brak nowego odbioru obrazu.** Poniżej historia.

## Runda r9 — 16.10.2026, bez Unity

Aktualne wejście to `Source/r8/`: PLAN, katalog, harmonogram, rejestr i STATUS,
przypięte hashami w `pochodzenie.json`. Pliki r7 oraz W1 i mapa v3 pozostają źródłami
historycznymi bez edycji. Wyniki są w `Composition/`; buduje je `prepare.py` z
`layout_r9.py`, a scenę/prefab tworzy wyłącznie `W2FarmGenerator` przez Editor API.

- Dwadzieścia działek ma osobne przesunięcia, nowe dojścia i unikalne proponowane
  poziomy ściśle rosnące z rzutowaną odległością od domu. R8 ma powtórzenia progów;
  r9 podnosi je minimalnie do kolejnej wolnej liczby, nigdy poniżej minimum r8.
  `poziom_r8` i `stopien_r8` zachowują te minima. Indeks, tabliczki i metadane są spójne.
  Harmonogram, dziewięć par rabat, ceny i blokada Soon działek pozostają zgodne z r8.
- Pełna alfa wszystkich tabliczek/płotów oraz obrys każdej działki muszą mieścić się
  w stałym telefonie 1080×2340 z marginesem 18 px. Generator zostawia 20 px przy
  dopasowaniu działek; kamera i skala assetów pozostają stałe. Rezerwacje omijają rdzeń.
- Stragan to oryginał W4 bez beczek, przy zachodniej drodze, dostępny od L1,
  z cieniem. Łukowa szklarnia GH, mylona z krytym wozem, jest odłożona w
  `w2_odlozone`; nie powstaje w scenie W2. Wspólne dojścia stołu/ławki pozostają.
- 24 miejsca: sześć chronionych aktywnych rabat z ziemią i 18 zamkniętych ram,
  w dziewięciu parach r8. Wszystkie 36 chronionych roślin pozostaje nieaktywne.
- Dokładnie 50 przeszkód r8: 10 drzew, 20 krzaków, 20 kamieni. Dziesięć zwykłych
  drzew i 20 krzaków zastąpiono przeszkodami; ich rekordy zachowano w `w2_odlozone`.
  Każda przeszkoda ma oryginalny sprite świata, cień i mały koszt −35/−15/−25.
  Czas 60/30/45 s, dzień 8, XP 5/3/4 i pojedynczy materiał są z r8.
  To metadane budowy, bez uruchomionej mechaniki płatności/usuwania.
- Liczby poziomów i koszty są wyłączone z pokrycia trawy, razem z cieniami,
  tintami i proceduralnym płotem rdzenia. Pełny kadr i próg alfy 16/255 bez zmiany.

Nowy `W2PlanContract` sprawdza te reguły w rzeczywistym C# bez silnika i przy Build.
`W2LayoutValidator` sprawdza również rzeczywistą hierarchię i kamerę. Dodano regresje
obcięcia działki/tabliczki na wszystkich czterech krawędziach, duplikatu poziomu i
zmiany kontraktu przeszkody. Bramka wymaga **41 przypadków EditMode**, w tym nowych
metod r9, oraz zachowania 50 oznaczeń w scenie i prefabie. Kompilacja tych testów
nie oznacza ich wykonania w Unity.

Bieżący raport i dokładne wyniki: `/workspace/koordynacja/review/w2-budowa/STATUS.md`,
dowody `/workspace/koordynacja/review/w2-budowa/r9/`. Podgląd PIL jest opisany jako
PIL. Zastanych `.unity/.prefab` nie zapisano ani nie edytowano tekstowo. Odbiór obrazu,
rzeczywistej trawy, EditMode i reload w Unity pozostaje do wykonania przez koordynatora.

Poniżej zachowano wcześniejsze raporty r7 i poprzednich korekt.

## Korekta r7 — warm baseline, ograniczony szum renderu i odtwarzanie stanu

Wejście `odbior-r7-render/editmode.xml`: **26/28 PASS**. Reload zmienia 1 piksel
z 2527200 o 1/255 w [537,1338]; zimna para render→render bez operacji zmienia
ten sam piksel tak samo, warm para ma 0 różnic. To dowód szumu zimnego renderu
silnika. Jedna odrzucana klatka r6 nadal nie wystarczyła po reloadzie.

Każdy domyślny Render (baseline, save, reload, prefab) odrzuca teraz dwie
klatki przed odczytem; cold pozostaje wyłącznie diagnostyczny. Test i bramka
PNG stosują jednocześnie max deltę ≤2/255 i ≤0,01% zmienionych pikseli
(maksymalnie 252 przy 1080×2340, bez zaokrąglania w górę). Warm para bez
operacji nadal wymaga dokładnej równości. Każda różnica jest mierzona i
raportowana; `reload_pixels_equal` nie jest ustawiane na true przy szumie.
RGBA jest mierzone w EditMode, RGB w PNG. Progi trawy, widoczności straganu,
kompozycja, kamera, sortowanie, walidatory i assety pozostają bez zmian.

Render najpierw przywraca kamerę/maski i zwalnia własny RT, następnie odtwarza
RenderTexture.active i na samym końcu GL.sRGBWrite. Zagnieżdżone finally
obejmują też błędy. Regresja izolacji sprawdza oddzielnie każde pole i oba
stany dynamic resolution/sRGB, odczytane bezpośrednio przed Render. Nie
porównuje globalnego stanu sprzed SaveScene z późniejszym stanem wejściowym.

**Unity nie uruchamiano.** Nowych 28 EditMode/renderów nie wykonano.
Backup i wyniki offline: `/workspace/koordynacja/review/w2-budowa/fix-r7-render-state/`.
Nadrzędny raport: `/workspace/koordynacja/review/w2-budowa/STATUS.md`.
Poniższe sekcje opisują historię, w tym poprzednią tolerancję 0.

## Korekta r6 — render→render i stały render target, bez Unity

Wejście `odbior-r6-sorting/editmode.xml`: historyczne **27/28 PASS**, ten sam
FAIL `after explicit group update` mimo unikalnych orderów. Niedeterminizm
renderu jest hipotezą; r6 nie zapisał miar różnicy.

`W2ReviewRunner.Render` używa ARGB32, sRGB, jednej próbki bez MSAA/HDR/dynamic
resolution, SolidColor i `GL.Clear` koloru/głębi przed każdym renderem. Domyślnie
odrzuca jeden render rozgrzewkowy, a dopiero kolejny odczytuje do Texture2D bez
mipmap. Przywraca także clearFlags, allowMSAA/HDR/dynamic resolution oraz
GL.sRGBWrite, target i RenderTexture.active. Nie zmienia QualitySettings ani
importerów. Jawny tryb sRGB zachowuje reguły Unity dla projektu Gamma.

Regresja najpierw przechwytuje dwa zimne rendery bez rozgrzewki i bez
`UpdateAllSortingGroups`; ich różnica służy diagnostyce. Następnie tworzy
rozgrzany baseline **bez update grup** i porównuje z następnym pojedynczym
renderem bez operacji. W obu parach nie ma save/reload ani zmian świata.
Każda asercja pikseli po update/save/reload/prefabie zawiera liczbę zmienionych
pikseli, maksymalną deltę kanału RGBA (0–255), bbox (początek lewy-dół, obie
granice włącznie; `empty` przy zgodności) i wyniki obu par render→render.
Diagnostyka trafia także do wyjścia NUnit, gdy test przejdzie.

To świadomie zastępuje poprzedni kontrakt „pierwszy zimny Camera.Render po
Build”. Test unikalnych orderów przed renderem pozostaje. **Tolerancja 0**
w EditMode i bramce PNG: bez pomiaru i oceny krawędzi brak uzasadnienia do
dopuszczenia ≤8/255 i ≤0,1% pikseli. Brak etykiet i trawa 45–60% bez zmian.

**Unity nie uruchamiano.** 28 przypadków wymaga nowego odbioru koordynatora,
np. `odbior-r7-render-determinism` przez istniejący wrapper, w nowym katalogu.
Backup/dowody: `/workspace/koordynacja/review/w2-budowa/fix-r6-render-determinism/`.
Poniższe sekcje r5 i wcześniejsze opisują historię.


## Korekta r5 — deterministyczna kolejność świata, bez Unity

Wejście `odbior-r5-reload-labels/editmode.xml`: **24/25 PASS**, jedyny FAIL
`SavedSceneAndPrefabKeepExactPhonePixels`, etap `after explicit group update`
jeszcze przed zapisem. W planie jest 89 remisów bazowego order / 181 grup,
w tym identyczne Y. Poprzedni update w helperze renderu nie wystarczył.

`Build` finalizuje wszystkie grupy i samodzielne meshe płotu po utworzeniu
całej hierarchii, przed zwróceniem kamery. Zachowuje kolejność bazowego DepthOrder,
następnie Y (grupa: stopy/podstawa; mesh: środek bounds), a dokładne remisy
rozstrzyga `StringComparer.Ordinal` ID i stały indeks części płotu. Nadaje
unikalne ordery od 5000 i wywołuje `SortingGroup.UpdateAllSortingGroups()`.
Lokalne Soil/Visuals/Glazing/liczba i płaszczyzny ziemi/dróg/cieni bez zmian.
Płot jest w tym samym rankingu, żeby kompresja orderów nie zmieniła jego
relacji do całego świata. To kontrakt statycznej kompozycji W2; W1 bez zmiany.

LayoutValidator wymaga dokładnego oczekiwanego orderu każdej grupy i mesha;
nie wymaga już starej kolizyjnej wartości DepthOrder. To zmiana kontraktu
sortowania z zachowaniem głębi i dodaniem jednoznaczności, bez tolerancji.
Nowe regresje sprawdzają unikalność przed pierwszym renderem, powtórną budowę,
zepsuty order grupy/płotu, zapisane wartości i ponowne jawne odświeżenie.
Asercja identycznych pikseli i tolerancja **0** pozostają. Bramka wymaga
**28 przypadków** oraz nowych metod, odrzuca stare 25/25.

**Unity nie uruchamiano.** Nowy EditMode, gęstość Camera.Render 45–60%,
LayoutValidator sceny, obscured=0 i dokładne piksele po save/reload/prefabie
wymagają odbioru koordynatora w nowym katalogu, np. `odbior-r6-sorting`.
Nie uruchamiać ponownie w istniejącym `odbior-r5-reload-labels`.
Backup/dowody tej korekty: `/workspace/koordynacja/review/w2-budowa/fix-r5-sorting/`.

## Bieżąca korekta po odbiorze r4 — 16.10, bez uruchamiania Unity

`odbior-r4-1710/` to historyczny odbiór: 19/19 EditMode, LayoutValidator 0 FAIL,
59,872032% trawy, stragan obscured=0, **reload FAIL i wygląd NIE**.
Nowe źródła usuwają wszystkie `TextMesh` nazw/`L…*`. Na 20 oryginalnych
W4 zostaje wyłącznie mała liczba poziomu, z tego samego fontu Baloo2,
wypieczona w pochodnym sprite'cie na płótnie 512×512 z tym samym pivotem/skalą.
10 grafik `Generated/level-7.png`…`level-16.png` ma pochodzenie i hashe
w `Composition/level-numbers.json`. Liczby są wewnątrz deski, poza kłódką.
Nie zmieniono proponowanych poziomów/cen ani statusu ekonomii r7.

`W2FarmRoot` odtwarza niezapisywane przez Camera ustawienia CustomAxis/up i
aspect po OnEnable, także w EditMode. `Render` synchronizuje SortingGroup
przed Camera.Render; zachowano pierwotną kolejność reload → instancja prefabu →
wyłączenie instancji → render. Stare różnice obejmują całe pola zasłaniania
sprite'ów (111714 pikseli >8/255, max 193), więc nie uzasadniają tolerancji AA.
Związek z kolejką grup wymaga potwierdzenia engine; analiza w `AUDYT-RELOAD.md`.

Runner zapisuje telefon przed zapisem, po zapisie (`telefon-saved.png`), po
reload oraz z samego prefabu (`telefon-prefab.png`), wraz ze stanami kamery.
`finish_review.py` wymaga **dokładnie tych samych pikseli, tolerancja 0** we
wszystkich trzech porównaniach i zapisuje `reload-pixels.json` również przy
niezgodności. Zestaw to **25 przypadków EditMode, tylko skompilowanych**:
nowe negatywne kontrole liczby/braku etykiet, lifecycle kamery oraz pełny
save/reload/prefab. Regresja wymaga też identycznego kadru po jawnym odświeżeniu
grup i po dezaktywacji dodatkowego prefabu. Liczby nigdy nie liczą się do
trawy; test porównuje pomiar z włączonymi i wyłączonymi liczbami.

Nowe kontrole offline: PlanLogicValidator **3412 PASS / 0 FAIL**, lint etapy
0/1 **0 FAIL** (1106 wcześniejszych ostrzeżeń statusów assetów), korpus **14/14**,
upstream **56+9 PASS**, geometria/pochodne **156/156**, bramka **8/8**,
czyste regresje C# **8/8**, kompilacja **6 assemblies + 3 W2 z bieżących .rsp i
analizatorów PASS**. Projekcja PIL: **59,610913% trawy**, bez liczb/tekstu,
cieni, tintów i proceduralnego płotu. Powtórne prepare: **100 plików
Composition/Generated identycznych**, **4262 pliki chronione bez zmian**.

Pełne dowody, backup i ograniczenia:
`/workspace/koordynacja/review/w2-budowa/fix-r4-reload-labels/`.
**Unity nie uruchamiano. Zastanych .unity/.prefab nie edytowano tekstowo;
trzeba przebudować je generatorem w kolejnym odbiorze Unity.** Nowy render,
25/25 EditMode, LayoutValidator sceny, rzeczywiste 45–60%, obscured=0 i ścisły
reload pozostają do odbioru. Przykładowy nowy katalog (nie uruchomiono):

```bash
Tools/SceneLoop/review-w2.sh /workspace/koordynacja/review/w2-budowa/odbior-r5-reload-labels
```

Poniższe sekcje zachowują historię wcześniejszych etapów W2.

Zlecenie 16.10.2026, gałąź `codex/w2-budowa`, baza `1beca6e` (#40).
Generator **nie edytuje W1, mapy v3, sceny produkcyjnej, importerów oryginałów ani ProjectSettings**.

`Source/` zawiera przypięty PLAN, rejestr, STATUS i telefon r7 oraz manifest W4.
Pochodna w `Composition/` zachowuje wszystkie 925 ID i dodaje 238 nasadzeń (1163 rekordy), dom, 22 rabaty (6 chronionych),
36 ukrytych kwiatów, stół Basi, budynki, działki i końce dojść. Statusy assetów oraz
niezatwierdzona ekonomia nie są awansowane do finalnych.

Poprawki budowy:

- 20 zamkniętych działek ma ciągły obrys i wyraźnie odmienną łąkę, obok zachowanych przęseł r7. Każda ma jedną rzeczywistą tabliczkę W4 z podpisem. Brak produkcji, zbiorów, NPC i zakupów na zamkniętych działkach.
- Drzewa i krzewy skupione w 14 gajach, z prześwitem po jednej stronie; siedem niskich kęp podszytu przerywa duże puste trawniki. Dodatki: 14 drzew, 98 krzewów, 70 kęp kwiatów i 56 kwietników. Razem z sadami 142 drzewa. Nasadzenia omijają podstawy, drogi, rezerwacje, rdzeń oraz pełny rysunek tabliczek. Wszystkie przesunięcia zapisuje `build.json`.
- Gęstość po zagęszczeniu: projekcja PIL **59,57985% pustej trawy**, przed korektą 66,0785%. Stałe 1080×2340 i zoom, alfa ≥16/255; cienie, tinty, tekst i proceduralny płot rdzenia wykluczone. `verify.py` wymaga 45–60%. To nie jest render Unity; `W2ReviewRunner` zapisze osobny pomiar `gestosc.json` z Camera.Render i sprawdzi ten sam zakres.
- Stragan W4 pozostaje w zachodniej zatoce r7 przy P01/P-stall, poza osią domu. W C# wydzielono jawny kontrakt `W2-r7-zachod`; stare reguły NE dla W1 zachowano.
- Zachodnia droga ma dodatkowe wygięcia między zachowanymi węzłami dojść. Osie są te same dla grafu, kolizji i renderu; jedna sieć, zero cykli. Wspólny, miękki brzeg usuwa wewnętrzne obrysy modułów.
- Każdy sprite oraz proceduralne przęsło ma osobny kontaktowy cień multiply zielenią: V −38%, H w tolerancji 10°, S −10…25%, prawo–dół, zasięg 0,22 wysokości. Drogi mają mikrostyk. Maska nie zmienia oryginalnych PNG. Referencja: `/workspace/hayday/POMIARY.md`, §11.
- Rabaty składają ziemię i ramę, szklarnia ramę i szklenie. Chronione kwiaty są nieaktywnymi dziećmi rabat. Instancje korygują pivot przesunięciem; importery pozostają nietknięte.

## Odtworzenie danych bez Unity

```bash
python3 Tools/SceneLoop/W2/prepare.py
python3 Tools/SceneLoop/W2/verify.py /tmp/w2-geometry.json
python3 Tools/SceneLoop/W2/preview.py /tmp/w2-podglad.png
python3 Tools/SceneLoop/W2/compile.py /tmp/w2-compile --rules
Tools/SceneLint/build.sh Tools/SceneLoop/W2/Composition/w2.plan.json Tools/SceneLoop/W2/Composition/w2.registry.json
```

`prepare.py` ma seed 72026 i generuje wyłącznie kompozycję W2 oraz jej nowe pochodne
w `Assets/Scenes/W2/Generated/`. `w4-provenance.json` potwierdza kopie 4 PNG i ich
`.meta`; źródłowe GUID zachowano. `Source/W4-manifest.json` zachowuje pochodzenie i
status licencji autorskiego rysunku W4. Żaden plik danych logowania nie jest wejściem.

`compile.py` używa istniejącego kompilatora/bibliotek Unity, bez uruchomienia Editora.
Opcja `--rules` wykonuje osiem rzeczywistych kontroli C#, w tym W1 i negatywne
przypadki W2. Nie wykonuje EditMode ani renderu.

Po poprawce CS0246 kompilacja respektuje bezpośrednie referencje każdego asmdef;
testy W2 nie otrzymują Newtonsoft ani przechodnich assemblies. Testy czytają
plan przez `JsonUtility`, a pomiary `Coverage`/`Visibility` mają typowane wyniki
z zachowanymi polami raportów JSON. Istniejący plugin JSON jest używany wyłącznie
przez zależne od niego assemblies edytorowe oraz osobny program `RulesTests.cs`
poza `Assets`. Nie dodano pakietu ani referencji do niego w testowym asmdef.

## Odbiór w środowisku Unity

```bash
Tools/SceneLoop/review-w2.sh
```

Domyślne dowody: `/workspace/koordynacja/review/w2-budowa/odbior/`.
Istniejący katalog wyników nie jest nadpisywany; kolejny podaj jako argument.
Skrypt wykonuje dane/geometrię, rzeczywisty PlanLogicValidator, przypięty
SceneLogicLint i korpus 14, następnie EditMode `W2FarmGeneratorTests` (także ochrona tabliczek i pomiar gęstości), Camera.Render
telefonu 1080×2340 i Całości. Każdy start Unity przechodzi przez `review-batch.sh`
(wspólny flock, HOME=/home/box, RAM >4 GiB, brak drugiego Unity).

W2FarmGenerator tworzy scenę przez `EditorSceneManager.NewScene(EmptyScene, Additive)`.
Własny pusty scaffold zapisuje pod unikalną ścieżką sesji W2 **przed** dodaniem
obiektów; dzięki temu drugi Build nie zapisuje pierwszej budowy i nie trafia na
ograniczenie Unity dotyczące otwartych scen bez ścieżki. Zapisane sceny wejściowe
(clean/dirty) pozostają otwarte, bez zapisu. Przy cudzej scenie bez ścieżki generator
odmawia przed zmianami — użytkownik sam decyduje o jej zapisie. Nie ma fallbacku
Single na scenach użytkownika. Wyniki zapisuje przez Editor API:

- `Assets/Scenes/W2/W2Farma.unity`
- `Assets/Scenes/W2/W2Farma.prefab`
- persistent mesh/material bundle w swoim `Generated/`.

Stare wyniki W2 otrzymują kopię przed zapisem; wcześniejsze bundle pozostają pod
nową nazwą z zachowanym GUID. Generator nie wyszukuje ani nie zastępuje korzeni W1.
Nie dodaje sceny do build settings. Wyłącznie przy jednej pustej, czystej scenie
startowej batch runner tworzy własny bootstrap przez `NewScene(EmptyScene, Single)`
i nadaje mu ścieżkę sesji. Testy także zaczynają od własnego EmptyScene/Single;
pozostałe sceny są addytywne. Własne pliki sesji i `.meta` są kopiowane do
`Path.GetTempPath()/ember-w2-scenes/` przed usunięciem przez AssetDatabase.
Zapisany wynik nie jest usuwany. Osobno otwarta scena wynikowa blokuje Persist. Menu: `Tools/Ember/W2/Build separate scene and prefab`.

Odbiór wymaga także wszystkich pikseli straganu widocznych w rzeczywistym renderze,
LayoutValidator, zachowania 6/36/stołu oraz identycznego obrazu po reload sceny.
Sprawdzany jest również zapis i instancjonowanie prefabu. Dopiero wtedy powstają
`compare-*.png`, checklista oraz `odbior-automat.json`.

## Stan bieżący i granice

Raport po polsku: `/workspace/koordynacja/review/w2-budowa/STATUS.md`.
W tym sandboxie **nie uruchamiano Unity**. Natywne `.unity/.prefab`, EditMode, render,
shader i reload czekają na wykonanie skryptu odbioru. Podgląd PIL służy kontroli
danych; jest opisany jako PIL i nie zastępuje renderu.

Historyczny pomiar PIL po samym skupieniu zieleni wynosił 66,08% pustej trawy;
zagęszczenie obniżyło go do 59,57985%. Bieżąca korekta jest opisana poniżej.
Tintów łąk, cieni i tekstu nie doliczono do zajęcia. Automatyczny PASS logiki nie
oznacza akceptacji wyglądu. UI, gospodarka, animacje i wydajność urządzenia nie
są implementowane przez tę scenę budowy. Bez wydatków, pakietów, merge i subagentów.

## Korekta po odbiorze 8/13 EditMode — 16.10

XML `odbior-editmode-5fail/editmode.xml` jest historycznym wynikiem 8 PASS / 5 FAIL.
Korekta W2 przesuwa tylko sześć nasadzeń kolidujących z rysunkiem drogowskazu,
studnię W i krzew DB15 zasłaniające stragan. Drogi, kamera, stragan, wszystkie
tabliczki i chronione obiekty zachowują pozycje. Projekcja PIL po korekcie:
**59,610913% trawy** (cel 45–60%); to bieżący pomiar zamiast wcześniejszych 66,08%
oraz 59,57985%. Rysunek W4 służy 20 podpisanym działkom i jednemu drogowskazowi.
Walidator sprawdza rolę oraz jedną tabliczkę z tekstem na każdego parenta działki;
ochrona nasadzeń obejmuje wszystkie 21 rysunków. Nowe testy zachowania scen
zapisanych (clean/dirty) i negatywny test pustego podpisu rozszerzają zestaw do
16 przypadków. **Nowego EditMode/renderu nie uruchamiano.** Dowody korekty:
`/workspace/koordynacja/review/w2-budowa/fix-editmode-5fail/`.

## Korekta OneTimeSetUp 0/16 — 16.10

`odbior-editmode-setup/editmode.xml`: wszystkie 16 przypadków przerwane przez
runtime API `SceneManager.CreateScene`; wcześniejszy wybór tego API był błędny.
Obecne sceny tworzy/otwiera tylko EditorSceneManager. Nowe regresje bezpiecznego
odrzucenia scen bez ścieżki (clean/dirty) i renderu przy obcej scenie zwiększają
zestaw do **19**. `finish_review.py` wymaga pełnego zestawu wraz z tymi metodami;
stare 13/16 przypadków nie stanowi odbioru bieżących źródeł.

Render używa wolnej maski sceny, bez zmiany rendererów w innych scenach, oraz
przywraca maski, aspect, targetTexture i RenderTexture.active w `finally`.
Zmiana kadru Całość ma własne `finally`. Persist zapisuje tylko bundle W2 zamiast
wywoływać globalne SaveAssets. `Run` odmawia poza batchmode. Tabliczki, stragan,
osiem wcześniejszych przesunięć, chroniony rdzeń i dane kompozycji bez zmian.

Dowody offline i audyt: `/workspace/koordynacja/review/w2-budowa/fix-editmode-setup/`.
Nowy wynik Unity/EditMode/renderu nadal wymaga odbioru koordynatora; w tej korekcie
**nie uruchamiano Unity**.
