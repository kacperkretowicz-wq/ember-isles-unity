# Następny port UI: dotyk i czytelność pracowni/sklepu

13.10.2026. Pierwsza część dokumentu zachowuje przegląd sprzed kopii18:30. **Po wykonanej przez operatora kopii18:32:11 przygotowano rzeczywisty port C# i installer**, opisane na końcu. Wyniki195/195 pozostają dowodem głównego HUD; osobny odbiór wnętrza pracowni czeka na wykonanie w Editor. Źródła: `Assets/Scripts/GardenWorkshopView.cs`, `GardenSeedShop.cs`, `AgentScripts/InstallGardenWorkshop.cs`, `InstallGardenSeedShop.cs`.

## Granica dotychczasowego PASS

`GardenVisualFocusEvidence` ma PASS 195/195 w rzeczywistych 540×960 i 390×844 z ośmioma grządkami. Obejmuje główne wejścia, koszyk, pielęgnację, pogodę, małą Kronikę i zmianę gatunku oraz otwieranie szuflad. **Nie mierzy przycisków wewnątrz compose/owned/basket/store, nie pokazuje wielojakościowego koszyka i nie dowodzi czytelności tych kontrolek.** Poprawne mechaniki jakości i save roundtrip także nie są odbiorem dotykowego UI.

## Konkretne rozmiary i problem nakładania

Przelicznik potwierdzony przez aktualny Game View 390×844: `390/540 = 0,72222`. Wymagane 44 rzeczywiste piksele wysokości odpowiadają około 60,93 jednostki referencyjnej. Przy otwieraniu szuflady `GardenChronicle` skaluje ją od 0,97: dlatego projektować **64 ref**, dające około 46,22 px po otwarciu i 44,84 px na początku, z końcowym pomiarem faktycznego rect.

| Obecna kontrolka | Źródłowy rozmiar | Szacowana wysokość 390 po otwarciu | Ocena |
| --- | --- | --- | --- |
| Jakość na karcie łodygi | 84×26 | 18,78 px | Za mała; caption font14 to około10,1px |
| Naczynie / kształt / cofnij | 150×40 / 150×40 / 100×40 | 28,89 px | Za małe |
| Ułóż bukiet / Do ogrodu ze sadzenia | 350×52 / 300×52 | 37,56 px | Za małe |
| Ułóż bukiet / Moje bukiety z koszyka | 220×40 | 28,89 px | Za małe |
| Sprzedaj plony / Do ogrodu z koszyka | 220×50 | 36,11 px | Za małe |
| Sprzedaj / Daj Halinie / Postaw na własnym bukiecie | 68×42 | 30,33 px | Za małe; trzy akcje są ciasne w karcie219×149 |
| Koszyk / Zabierz ze stołu pod listą bukietów | 220×44 | 31,78 px | Za małe |
| +2 rabatki w sklepie | 450×54 | 39,00 px | Za mała wysokość |
| Karta nasion w sklepie | 144×176 | 127,11 px | Cała karta jest Button; pola36px z ceną nie są osobnym przyciskiem |
| Karta wyboru gatunku | 144×142 | 102,56 px | Cała karta spełnia wysokość; tekst wymaga osobnego przeglądu |

To kalkulacja z odczytu kodu, nie nowy runtime pomiar tych małych kontrolek. W 540 także jakość26, opcje40 i własne akcje42 są poniżej44px; przyciski52/54 spełniają próg dopiero w większym widoku.

### Nakładanie jakości jest udowodnione na poziomie prostokątów

Aktualna karta łodygi ma144×90. `composeNames` ma środek `(0,-20)` i rozmiar136×42: obszar tekstu `x[-68,68], y[-41,1]`. `CreateQualityButton` dodaje dziecko z anchor/pivot `(1,0)`, offset `(-7,6)`,84×26. Jego obszar względem karty to `x[-19,65], y[-39,-13]`: **cały przycisk84×26 leży wewnątrz prostokąta etykiety**. Powstaje nad tekstem jako późniejsze dziecko.

Przycisk pojawia się dopiero dla `choices.Length > 1`. Etykieta jest wtedy `rule.name + "\n" + QualityName + " · " + available + " w koszyku"`; długa nazwa/jakość może dołożyć linię przez Wrap i VerticalOverflow. Głównie zasłonięta jest informacja o jakości/liczbie; dokładne glyphy zależą od danych i muszą być pokazane w mieszanym QA koszyku. Nie twierdzić, że samo otwarcie pustej pracowni potwierdziło brak nakładania.

## Proponowany spójny układ z istniejącego artu

Zachować dotychczasowy kremowy papier, brązowy kontur, font, RoundedGardenPanel, szałwię/terakotę, oryginalne ikony plonów, saszetek i czterech bukietów. Nie wprowadzać nowych estetyk AI, modeli ani grafik. Docelowo wszystkie rzeczywiste przyciski mają co najmniej64ref wysokości i rozdzielone pola hit.

### 1. Wyższa responsywna szuflada

- Szerokość około500ref, ograniczona do bieżącej safeArea minus marginesy. Wysokość `min(760ref, safeAreaHeight - topCurrencyReserve84 - bottomNavigationReserve80)`; aktualne 500ref jest za niskie na większe kontrolki.
- Zachować stały nagłówek i istniejące ×, nadać × minimum64ref pola hit. Treść w pionowym ScrollRect, footer poza przewijanym obszarem.
- Przykład przy760ref: nagłówek około `y=334`, komunikat/draft około270, oryginalne trzy stem icons około215 i cena158; viewport wyboru łodyg około312ref wysokości z centrum `y=-22`. Opcje naczynie/cofnij/kształt w jednym rzędzie przy `y=-232`, trzy144×64 z12ref odstępu. Główne Ułóż bukiet przy `y=-324`, wysokość64. To **proponowane liczby**, do przeliczenia i odbioru w obu viewportach.
- Zachować aktualną kolejność warstw: nawigacja i koszyk nad osłoną; pielęgnacja/pogoda pod szufladą pozostają niedostępne dla raycastów. Nie rozciągać niewidzialnych hit rectangles na sąsiednie akcje.

### 2. Karty łodyg: dwa osobne pola dotyku

- Dwie kolumny, cell około222×184, odstęp12ref; sześć gatunków w trzech przewijanych rzędach. Wewnętrzna szerokość456ref mieści dwie222ref karty.
- Każda nowa osłona karty ma górny obszar Dodaj łodygę około222×104 i dolny, **osobny sibling**, wybór jakości około206×64. Między obszarami8ref. Nie używać jakości jako nakładki na podpis/dotyk dodania.
- Reparentować istniejący `composeCards[i]` do górnego obszaru, zachowując jego Button, icon i referencje. `composeNames[i]` zachować, dać mu około148×80 obok oryginalnej ikony42–48ref: miejsce na nazwę oraz pełną jakość/liczbę, bez autoshrink do nieczytelnego fontu.
- Zapisać sześć QualitySlot RectTransformów w instalacji UI. Minimalna późniejsza zmiana `CreateQualityButton(index)` tworzy swoją kontrolkę w tym slocie zamiast na caption. `Refresh/CycleQuality/AddStem` zachowują wybory, rezerwacje i logikę. Gdy istnieje jedna jakość, osobny dolny tekst może pokazywać tę jakość bez aktywnego przycisku; geometria nie powinna skakać po kliknięciu.
- Font tekstu akcji około19–20ref; etykieta jakości ma pełną informację i oznaczenie wyboru. Jakość nie staje się nowym gatunkiem ani nowym plonem.

### 3. Własne bukiety, koszyk i sklep

- Własne bukiety: jedna kolumna w obecnym ScrollRect, karta około456×210. Oryginalny bukiet, pełna nazwa i cena nad trzema osobnymi przyciskami144×64: Sprzedaj, Daj Halinie, Postaw. Zachować istniejącą pulę i indeksy `ownedCards`/tablic akcji; content height wyliczać z nowych cellSize/spacing.
- Koszyk: większe wiersze tekstu mieszanych jakości, pionowe przewijanie. Ułóż/Moje bukiety oraz Sprzedaj/Do ogrodu w dwóch rzędach minimum64ref; żadna operacja nie zmienia swojego celu ani ceny.
- Sklep: istniejące pełne seed cards są już wystarczająco duże do dotyku. Zachować je i ich sześć gatunków; opcjonalna wspólna siatka dwóch kolumn tylko jeśli przegląd nazw wymaga więcej szerokości. Rozbudowę przenieść do stałego footer450×64 z przestrzenią nad nim. Samo zwiększenie54→64 w obecnym położeniu zostawia około2ref odstępu od dolnych kart i wychodzi poza stary500ref panel — potrzebny reflow.
- Sadzenie i przyciski powrotu: zachować obecne całe karty, zwiększyć mniejsze dolne akcje do64ref. Nie dodawać nowego formularza zakupowego.

## Kolejność wykonania i zachowanie źródła

1. Zarchiwizować bieżące PASS oraz snapshot sceny/prefabów, małych kontrolek, referencji view i liczby listenerów. Pracować na właściwym checkoutcie; nie uruchamiać ponownie starego InstallGardenWorkshop jako przebudowy istniejącej hierarchii.
2. Jeden idempotentny installer presentation przez żywy Editor: nowa geometria szuflady, kontenery/scroll/quality slots; zachowane istniejące przyciski, tablice, fonty, sprite refs, persistent callbacks. Własne bukiety mają listener z Awake — nie dodawać drugiego persistent listenera, który powieli ekonomiczną akcję.
3. Minimalna zmiana tylko prezentacji w GardenWorkshopView dla hosta i etykiety jakości. Nie zmieniać GardenCropInventory/GardenBouquets/Source pricing, banku52 gatunków, saves/clock, lot quality/color, draft reservation, max2–3 łodyg, koszyka, rozbudowy lub seed stock.
4. Kwiaty: zachować sześć źródłowych grządek i36 instancji, wszystkie fazy/sprite/materials/transforms. Porównać read-only zapis sceny do snapshotu sprzed portu; runtime może legalnie zmienić fazę i wiatr. Nie zmieniać world layout/camera w ramach tego portu.
5. Osobny rozszerzony helper UI dla wnętrza pracowni/sklepu na izolowanym QA profile; bieżący helper195 nadal uruchomić jako regresję głównego HUD.

## Wymagany odbiór następnego portu

- Rzeczywiste Screen540×960 i390×844, właściwy Game View, kamera bez substitute RenderTexture; zmierzone min44px wysokości **i szerokości** każdej aktywnej małej akcji, safeArea i rozdzielone hit rects.
- Fixture ze stockiem zawierającym co najmniej dwie jakości jednego gatunku, długą nazwą, wielocyfrową liczbą i pustym gatunkiem; obrazy compose przed/po zmianie jakości, z1/2/3 łodygami, własnym bukietem i sklepem.
- Prawdziwe EventSystem first hit/pointer-down/up/click dla jakości, Dodaj, Cofnij, naczynia, kształtu, Compose i wszystkich trzech owned actions; żadnego `onClick.Invoke` jako dowodu trafienia.
- Zmiana jakości wywołuje dokładnie CycleQuality i nie dodaje łodygi; dodanie/cofnięcie zmienia draft dokładnie raz. Drag na scroll nie klika karty ani akcji; viewport mask nie przechwytuje fixed footer.
- Ekonomiczne kliknięcia wykonuje się wyłącznie w osobnym QA: liczby łodyg/jakość/cena/seed stock/bukiety/monety przed/po, zapis–reload i hashe normalnego profilu oraz kopii. Mechaniczne testy jakości nie zastępują pomiaru UI.
- Brak zasłoniętych glyphów, elipsy ukrywającej jakość/cenę, tekstu poza kartą, nakładających się pól lub uciętej ostatniej karty po scroll. Zachowane źródłowe grafiki i polskie podpisy.

**Stan przed końcową kopią18:30: rozpoznany konkretny następny krok, brak wdrożenia małych kontrolek.**

## Port przygotowany po kopii18:32:11

Operator potwierdził kopię projektu/sceny i profilu oraz zlecił wykonanie. Zapisane źródła: `GardenWorkshopView.cs`, `GardenSeedShop.cs`, nowe `GardenDrawerTouchLayout.cs`, `GardenDrawerTouchEvidence.cs` oraz `AgentScripts/InstallGardenDrawerTouch.cs`. Statyczna kompilacja całego bieżącego `Assets/Scripts` razem z instalatorem przeszła bez błędów. To nie jest jeszcze dowód instalacji ani działania dotyku w żywym Editor. Editor/Play obsługuje wyłącznie operator.

### Konkretna prezentacja i konsumenci danych

- Panel maksymalnie500×760ref, ograniczony safeArea, z zachowanym ×64ref; Kronika i sąsiadka mają dotychczasowe500ref wysokości. Główna nawigacja i koszyk pozostają nad osłoną świata.
- Karta łodygi222×184ref: istniejący Dodaj222×104 oraz osobny sibling jakości206×64 z8ref odstępu. Pełna jakość jest w dolnym polu; podpis gatunku/liczby nie leży pod przyciskiem jakości. Opcje naczynie/cofnij/kształt i główne Ułóż mają64ref wysokości.
- Sadzenie i sklep mają30 kart dokładnie ze `NativeGarden.SupportedGroundSpecies()`. Odkrycia są dostępne przez `CanGrowSpecies`; zablokowane karty pokazują źródłowy próg, bez zmiany cen i progów. Sadzenie ma dwie kolumny210ref wysokości, sklep222ref. Oryginalne sześć Button/icon refs jest ponownie użyte; dodatkowe karty są kopiami tego samego źródłowego wzoru.
- Kompozycja pokazuje gatunki z oryginalnej grupyflower, przez `IsBouquetSpecies`. `composeSpeciesIds` ma kolejność katalogu, więc helpery i kolejni konsumenci muszą mapować poID, nie zakładać indeksu róży0 lub zgodności z sześcioma grządkami.
- Koszyk obsługuje52 katalogowe ID i wszystkie zachowane ID z save przez `StockSpeciesIds`. Dodaje nowy wiersz także po początkowym uruchomieniu, przyRefresh/ponownym otwarciu. Prezentfig/tree_of_life bez artu pozostaje z pełną nazwą, liczbą nasion i uczciwym komunikatem; nie tworzy fikcyjnej ikony/uprawy/ceny.
- Własne bukiety zachowują pulę26 i wszystkie source callback refs; jedna kolumna456×210 z trzema osobnymi144×64 akcjami. Stałe footery są poza maskowanymi listami. Sklep ma dwa niezależne64ref wiersze: +2rabatek i Dźwięk. Ten drugi wywołuje `GardenAudioFeedback.ToggleSound`, a label jest związany z `soundLabel`. Poziom, tytuł i punkty Mądrości mają osobną sekcję ponad listą sklepu.
- `RebindCards` usuwa wyłącznie własne runtime listenery, po czym dodaje po jednym. Nie usuwa ani nie przepisuje persistent callbacków. Logika lotów/rezerwacji/cen/2–3łodyg/bukietów/seed stock/rozbudowy/save pozostała w natywnych systemach.

### Instalacja przez operatora

W Edit Mode, na `Assets/Scenes/MojOgrodekSprite.unity`, po instalacji źródłowego audio i30-ground progression:

```csharp
InstallGardenDrawerTouch.Apply()
```

Installer odrzuca Play lub inną scenę. Zachowuje snapshot36 oryginalnych flower rendererów: reference/sprite/enabled/localPosition/localScale/localRotation i liczbę persistent callbacków wszystkich wcześniejszych przycisków. Po zmianach wymaga identyczności. Nie zapisuje danych gracza; zapisuje scenę UI przez Editor. Bieżący port dotyczy tej faktycznie używanej sceny — stare demonstracyjne prefaby nie zostały przebudowane ani przedstawione jako zaktualizowane.

### Osobne rzeczywiste QA wnętrza

Po przygotowaniu osobnego profilu poza `Application.persistentDataPath`, ustawieniu SessionState przed Play, uruchomieniu8 grządek i rzeczywistego Android GameView540×960 lub390×844:

```csharp
var garden = UnityEngine.Object.FindAnyObjectByType<NativeGarden>();
var evidence = garden.gameObject.AddComponent<GardenDrawerTouchEvidence>();
evidence.garden = garden;
evidence.Begin(exactAbsoluteQaProfile, exactAbsoluteOutputDirectory, 390, 844);
```

Entry wraca natychmiast; oczekiwać około15–25s i `Finished`, a następnie odczytać `Passed`/`Report`. Ta próba świadomie wykonuje ekonomiczne działania wyłącznie na izolowanym QA. Po zakończeniu przywraca jego wejściowy stan; normalny primary/.bak/.tmp i normalna preferencja dźwięku są porównane przed/po. Profil normalny jest odrzucany przed przygotowaniem fixture. Przerwanie Play przed końcem nie jest PASS.

Pomiar obejmuje rzeczywisty Screen bez RenderTexture, width iheight>=44px, safeArea, całe pola wewnątrzviewport, pierwsze trafienie EventSystem oraz pointer-down/up/click. Wszystkie30 kart sadzenia i sklepu, oba pola każdej karty kompozycji, stałe footery i własne akcje są mierzone po przewinięciu. Fixture ma999 plain i12grand róż, długą Hortensję, nowe gift-only wiersze, trzy własne bukiety; helper sprawdza zmianę jakości bez dodania łodygi, pojedyncze dodanie/cofnięcie, naczynie/kształt, limit3, source preview89 dla dwóch grand róż w round jar, przewijanie bez kliknięcia, Compose/Sell/Gift/Display/TakeBack oraz zapis–reload. Dostępność ostatniej nowej karty jest potwierdzana zakupem dokładnie1 nasiona i zmianą gatunku dodatkowej pustej grządki. Instancje źródłowych kwiatów i położenia oryginalnych grządek pozostają sprawdzane.

Wynik: `drawer-touch-validation.json`, szczegółowe pikselowe rekordy `touches`, rzeczywiste PNG sklepu/koszyka/jakości/1–3łodyg/własnych bukietów. Jeszcze brak zakończonych raportów540/390 dla tego rozszerzonego zakresu; wcześniejsze195/195 ich nie zastępuje. Po tym wymagany ponowny główny HUD195 oraz oddzielny wizualny przegląd PNG.
