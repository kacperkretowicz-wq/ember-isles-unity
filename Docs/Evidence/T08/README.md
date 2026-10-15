# T08 — Zdzisław: obserwacja, mruganie i notowanie

**WYMAGA AKCEPTACJI WLASCICIELA. Nie scalać.**

Gałąź codex/t08-zdzislaw jest oparta na T07 dbdd3e614134a5bbc720f30be53333bdd975fad4 (PR #17). PR T08 do main zawiera T07 + T08. T03/T04/T05/T49-Editor/T52 nie były scalane ani podmieniane.

## Zmiana

- Oryginalne grafiki, scenę i kontrolery zachowano. Nowe kontrolery/klipy w Resources/Zdzislaw powstały przez AnimatorController/AnimationUtility w Editorze. Runtime wybiera wariant z Visuals/ albo bez niego; nie zapisuje wyboru do sceny.
- Odczyt T07 wykazał klipy L/P bez prefiksu Visuals/ przy obecnym rigu z tym prefiksem. T08 ma rozwiązywalne bindingi w obu wariantach. Nie deklarujemy testu integracji ze wszystkimi nadal otwartymi wizualnymi PR.
- Jeden właściciel transformów: root pozostaje zakotwiczony (wyłączony stary CozyResident, który poruszał root), procedura steruje wyłącznie Visuals, bazowa warstwa Animatora tułowiem i ramionami, osobna warstwa Gaze tylko głową. Procedura mrugania steruje wyłącznie nowymi rendererami powiek. Brak proceduralnych zapisów do kości Animatora.
- Po obserwacji 4,6 s następuje notowanie: 200/250/1000/350 ms. Notes to mały natywny mesh z konturem #5c3d2e, parentowany do dłoni, bez generacji/teksturowania i bez Inbox. Praca dłoni ma osobny pomiar kontaktu; wszystkie klatki notowania sprawdzają położenie notesu poniżej twarzy.
- Mruganie 120 ms co 3–7 s, faza zależna od identyfikatora instancji. Dwa nowe renderery korzystają z istniejącej grafiki powiek; pierwotny ukryty renderer i plik PNG pozostają nietknięte.
- 36 s cooldown od startu obserwacji obejmuje żądania automatyczne, publiczne RequestObservation i ponowne enable. Zniknięcie/wyłączenie/ukrycie/deszczowe schronienie motyla przerywa gest i uruchamia pojedynczy płynny powrót do idle; nie restartuje CrossFade w każdej klatce.
- SetReducedMotion/flag wyłącza hop, squash i kołysanie Visuals; gest notowania pozostaje. To API komponentu, bez dodawania nowego ekranu ustawień. T08 nie zmienia monet, plonów ani zapisów.

## Dowody

A.mp4: oryginalny kontroler z T07. B.mp4: T08. AB.mp4: A po lewej, B po prawej; ten sam kontrolowany kadr, krótszy wariant zatrzymany na ostatniej klatce. B zawiera trzy pełne cykle, zniknięcie motyla w czterech momentach notowania (0,10/0,32/0,90/1,65 s), w trzech momentach obserwacji (0,10/1,30/3,90 s) oraz pełny cykl reduced motion.

Źródło filmu: prawdziwy Unity Editor Play Mode, 640×640 na wariant, Time.captureFramerate=60, PNG co drugi krok, film 30 fps. Oczekiwanie na cooldown przyspieszano tylko poza nagrywanymi fragmentami. To kontrolowane odtwarzanie, bez pomiaru wydajności telefonu. Brak audio. Surowe klatki i niezaliczone wcześniejsze próby pozostają lokalnie w Library/T08.

A/validation.txt i B/validation.txt opisują konkretne sekwencje. XML lokalnych UTF: editmode.xml i playmode.xml. Lokalny batchmode -nographics na Unity 6000.6.5f1 w odizolowanej kopii Library/T07/Validation (baza kodu T07 cf4abe9 + dokładne pliki T08; dbdd3e6 względem cf4abe9 różni dokumentacja). Nie uruchamiano drugiego Editora na żywym katalogu.

Próby wykryły i rozdzieliły: błędną konfigurację wyłączonego motyla/kamery fixture, rzeczywisty restart CrossFade podczas anulowania oraz asercję kontaktu błędnie obejmującą odsuwanie dłoni w trakcie przerwania. Nie są zaliczone jako PASS. Kontakt jest mierzony wyłącznie w stabilnej fazie pracy; twarz i root/stopy we wszystkich próbkach.

Hash normalnego profilu oraz pełny JSON ogrodu są sprawdzane w każdej kompletnej izolowanej sekwencji. Pierwszy krótki start po odrzuceniu argumentu JSON CLI nie miał potwierdzonego fixture; został zatrzymany i nie jest dowodem. Nie rozciągamy wyniku hash na całą sesję.

## Granice i cofnięcie

Odbiór właściciela filmu i fizyczny telefon pozostają niewykonane. 0 kredytów Unity AI, brak pakietów/URP, Inbox nietknięty. Chronione 6 rabat, 36 kwiatów i stół pozostają bez diffu. T07 jest nadal HOLD i nie został scalony. Nie restartowano CI #13 ani PlayMode CI; nie dodawano etykiety playmode.

Cofnięcie przed merge: zamknąć PR T08. Lokalne odtworzenie źródeł z Library/T08/Backup w osobnym folderze; nie resetować otwartego projektu i nie usuwać cudzych plików. useT08=false zachowuje stary kontroler do porównania (publiczna ochrona cooldownu pozostaje częścią T08).

## Końcowy wynik 15.10.2026, około 02:39 Europe/Warsaw

- Lokalne EditMode 20/20 PASS (50,76 s), PlayMode 3/3 PASS (86,39 s); failed=0, skipped=0. PlayMode obejmuje T01, regresję T07 i pełny fixture T08.
- Finalny B: 2038 próbek / 1019 PNG, maxRoot=0, maxFoot=0, maxWritingContact=0,05658465 w stabilnej pracy; wszystkie kontrole twarzy, przerwań, cooldownu, reduced motion i zapisu PASS.
- A: 726 próbek / 363 PNG, oryginalny kontroler. B i AB: 33,97 s, AB 1280×640 / 30 fps. A/B nie jest synchronizacją faz po pierwszej czynności; krótsze A zatrzymano na końcu.
- editor-final.json: zakończone Play Mode, scena dirty=false, compilationFailed=false; ProtectedGarden.ValidateBaseline wykonał się bez wyjątku. Brak diffu sceny/oryginalnych animacji/ImportedEmber/T07.
- local-validation.json porównuje SHA256 wszystkich nowych/zmienionych źródeł i zasobów T08 z dokładną kopią uruchomioną w batchmode.

## F3 — 15.10.2026

Po lokalnym merge poprawki Basi #17 do #18 zachowano wyłącznie zestaw T08 Visuals/: jeden kontroler i siedem klipów (GUID i zawartość bez zmian). Usunięto zabezpieczone 2674 linie drugiego zestawu assetów z meta. Runtime i baker używają jednej hierarchii; test sprawdza bezpośrednie bindingi. Dedykowana inspekcja Editor API T08: 22/22 bindingów trafiają w faktyczną hierarchię sceny, żaden prefab nie zawiera komponentów Basi/Zdzisława. Bez zmiany sceny i nowych filmów; wcześniejsze A/B powyżej są historyczne.

Finalne EditMode 18/18 PASS (39,6715381 s), PlayMode 3/3 PASS (84,6260168 s), 0 failed/skipped; XML i JSON f3-*. Źródła zgodne z kopią poza trzema auto-generowanymi plikami GDK. HOLD — czeka na F1 po akceptacji grupy A.
