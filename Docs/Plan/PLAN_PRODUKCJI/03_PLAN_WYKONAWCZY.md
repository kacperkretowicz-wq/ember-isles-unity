# Plan wykonawczy — 52 konkretne zadania (T00–T51)

Wersja 1.0, 14.10.2026. Zadania są **zaplanowane**, nie wykonane. Obowiązuje [rejestr decyzji](01_DECYZJE_I_AKTUALIZACJE.md) i [instrukcja pracy](04_INSTRUKCJE_DLA_AGENTOW.md). Wszystkie ścieżki kodu poniżej odnoszą się do zweryfikowanego `ember-unity`, a nazwy JS do jego banku źródłowego. Nazwy nowych plików są propozycją wykonawczą: przed utworzeniem sprawdzić, czy ich rola nie istnieje pod inną nazwą.

W kartach Codex oznacza **Codex 1, `gpt-6.1-sol`, Codex CLI/potwierdzony kcode**, jedynego operatora Editor. Port logiki JS→C#, testy UTF i lokalizację PL wykonuje **Grok Build CLI jako główny autor (rola G)**, a **Cursor Pro tylko zastępczo/pomocniczo**, gdy Grok Build jest niedostępny; praca w rozłącznych plikach; w Cursor wybrać `gpt-6.1-sol` jeśli dostępny, w Grok odczytać faktyczny model. Moc podana w karcie. Codex 2 i 3 to zapas na limity, bez równoległego operatora. Koordynator Grok Bot pilnuje kolejki i scala nowe PR-y. Review: Codex w osobnym kontekście do 15.10; Claude od piątku 16.10. Gemini ocenia rzeczywiste nagrania. Każdy model i zastosowany effort zapisane w raporcie.

Zakres **1.0 / po premierze** jest jawny w każdej karcie. Gdy karta ma oba, każdy zakres ma własną gałąź/PR, np. T22-v1 oraz T22-update; odbiór jednego nie oznacza wykonania całej późniejszej części. Nowe karty zachowują numerację T49–T51, a T45 został przeniesiony do F2. Aktualizacja 14.10 (Grok Bot) dodała T00 przed T01 bez zmiany pozostałych numerów.

Każda karta kończy się `Docs/Evidence/Txx/`: metadane commita, diff, wynik testów, wymagany obraz/film i brak naruszenia profilu. Wspólny rollback: odwrócić wyłącznie commit/instalator tej karty na kopii roboczej, zachować dane i poprzedni poprawny prefab. Nie stosować `git reset --hard` do aktywnego projektu. Karty zmieniające zapis dodają migration fixture i kopię przed migracją; karty zmieniające scenę mają Undo/revert instalatora.

## F0 — zgodny punkt startowy

### T00 — prywatne repo GitHub, LFS i CI dla Unity

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K, średnia; zgoda właściciela na utworzenie repo i dostęp GitHub wymagana przed startem. **Zależności:** brak; decyzja właściciela. **Koszt:** S–M.
- **Pliki:** nowe prywatne repo GitHub projektu `ember-unity`, `.gitignore` (szablon Unity: `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`), `.gitattributes` z Git LFS dla grafiki (`*.png`, `*.psd`, `*.webp`, `*.jpg`) i audio (`*.wav`, `*.ogg`, `*.mp3`), `.github/workflows/` GameCI.
- **Wykonaj:** po zgodzie właściciela utwórz prywatne repo; na kopii roboczej dodaj `.gitignore` i reguły LFS, wypchnij bieżący stan `ember-unity` łącznie z niezacommitowanymi zmianami jako pierwszy commit bazowy (bez przepisywania historii starego Ember Isles). Skonfiguruj GameCI na każdy PR: build (Android) i testy Unity Test Framework EditMode/PlayMode; licencja Unity w sekretach repo ustawiana przez właściciela. Zabezpiecz gałąź `main`: merge tylko przez PR po zielonym CI. Editor i scena pozostają w rękach Codex 1; T00 nie zmienia plików gry.
- **Odbiór:** repo jest prywatne; świeży klon otwiera projekt bez brakujących assetów; `git lfs ls-files` obejmuje grafikę i audio; testowy PR uruchamia build i UTF z zielonym wynikiem lub jawnym raportem błędów bazowych; ochrona gałęzi aktywna. Bez publikacji w sklepach.

### T01 — zabezpieczenie pracy i aktualne reguły

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K + Codex 1, średnia. **Zależności:** T00. **Koszt:** S–M.
- **Pliki:** `AGENTS.md`, `UNITY_RULES.md`, `Docs/Handoff`, `.gitattributes`, krótki `STATE.md`.
- **Wykonaj:** potwierdź ścieżkę, HEAD, dirty diff i aktywnego właściciela Editor; zabezpiecz również pliki nieśledzone. Spisz rozbieżności z D01–D28. Zastąp sprzeczne wymagania buziek/awatara aktualną regułą, zachowaj historię dokumentu. Sprawdź LFS dla nowych binariów; nie przepisuj historii starego repo.
- **Odbiór:** komplet zmian bazowych możliwy do odtworzenia; obie instrukcje zgodne; brak usuniętych plików gry i brak publikacji/merge. Snapshot zawiera aktualne zmiany, nie tylko HEAD.

### T02 — ochrona 6 rabat, 36 kwiatów i stołu

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka. **Zależność:** T01. **Koszt:** M.
- **Pliki:** `SceneAutoFixer.cs`, `CozyAssetPostprocessor.cs`, instalator w `AgentScripts/`, manifest protected objects.
- **Wykonaj:** zbierz GUID/ścieżkę obiektu, sprite, local/world transform, parent, PPU/pivot. Porównaj obecny kadr z dowodem zaakceptowanego ogrodu; nie cofaj automatycznie całej sceny. Wprowadź dry-run i blokadę transytywną chronionych parentów/importów.
- **Odbiór:** Apply i ponowne Apply zmieniają 0 chronionych pól; raport wskazuje każdą pominiętą zmianę; stół nie przesuwa się; wybrany baseline ma podpis właściciela. Wcześniejszy masowy auto-fix pozostaje zablokowany do tego odbioru.

### T03 — akcje bez zależności od postaci

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T01–T02. **Koszt:** M.
- **Pliki:** `NativeGarden.cs`, `CozyPlayerWork.cs`, istniejące efekty pielęgnacji i reguły transakcji.
- **Wykonaj:** rozłącz oczekiwanie na dawny komponent ruchu awatara. Zatwierdzaj stan przez jeden kontrolowany punkt; animacje odczytują zdarzenie. Dodaj trwałe rozróżnienie przyjętego action/cycle, blokadę duplikatu oraz bezpieczne anulowanie prezentacji. Usuń tekst „Idziesz podlać”.
- **Odbiór:** podlewanie/zbiór działa bez obiektu awatara, bez drogi i przy reduced motion; 10 powtórzonych callbacków daje 1 wynik; przerwanie po commit nie traci plonu. Nie zmieniać źródłowej dawki 30.

### T04 — usunięcie pozostałości awatara z produkcji

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, jedyny operator Editor. **Zależność:** T03. **Koszt:** S.
- **Pliki:** bindingi sceny, dawne instalatory awatara, zależności prefabu/kontrolera i lista assetów builda przez Editor API.
- **Wykonaj:** usuń wycofany obiekt, jego role/bindingi, klipy, prefaby i dedykowane części z produkcyjnej biblioteki oraz zależności builda; usuń garderobę gracza. Wspólny kod rzeczywistych NPC zachowaj po sprawdzeniu zależności. Historia w kopii/Git pozostaje do odtworzenia zmiany, bez przyszłej roli mieszkańca.
- **Odbiór:** pętla gry działa bez awatara, brak obiektu i odwołań w scenie, eksporcie produkcyjnym oraz buildzie; żadnego kosztu grafiki/animacji tej postaci. Halina/Basia/Zdzisław nadal działają.

### T05 — krople i rośliny bez twarzy

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia. **Zależność:** T03. **Koszt:** S.
- **Pliki:** `CozyVFXAndBubbleFactory`, referencje kropli dawnego komponentu, aktywne prefaby VFX i ich referencje.
- **Wykonaj:** użyj oryginalnego `weather-rain` lub już posiadanej kropli bez twarzy. Znajdź wszystkie aktywne referencje do starej uśmiechniętej kropli; przełącz je przez API Editor. Raportuj twarze w assetach, nie podmieniaj chronionych kwiatów.
- **Odbiór:** każde źródło emisji pokazane na klatce 100%; brak twarzy; serduszka są opcjonalnym efektem, nie nową walutą; 0 generacji.

### T06 — masowy import wszystkich zatwierdzonych assetów 2D do Inbox

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, Editor; Grok Bot/G przygotowuje manifest i źródła poza Editor. **Zależności:** T01–T02. **Koszt:** M–L.
- **Pliki:** rozbudowa `EmberLibraryWindow`/`CozyAssetPostprocessor`, mały importer i `Assets/ImportedEmber/Inbox/manifest.json`; pliki źródeł przypięte commitem.
- **Wykonaj:** pełny katalog A–H z `brakujace-assety.md`, około 700 logicznych assetów; master + zamknięty PR #714 + `w7-pl-f-owoce-pnacza`, `w7-ha-1`, `w7-or-1`. Uwzględnij `a2-04`, `a5-02ar2`, `w7-cr-*`, `art-composition`, `art-scale`, `house-l2-default`, warstwy domu i `.tint` budynków. Menu „Ogrodek AI/Import Ember 2D do Inbox” wykonuje dry-run, konwersję potrzebnych formatów, import, wznowienie i manifest. Nie scala całych starych PR. Oryginały wysokiej jakości, nie wycięte miniaturki z plansz. Kolejka wszystkich masek idzie do T49.
- **Odbiór:** każdy element raportu ma manifest: assetId/rodzina/źródło/commit/hash/format/rozmiar/alpha/licencja/GUID/status, zmapowane duplikaty lub konkretna blokada odzyskania. Przy drugim uruchomieniu 0 nowych kopii tego samego assetu; 0 zmian chronionego ogrodu; licencja nieznana nie blokuje Inbox, lecz użycie w wydaniu. Starsze odrzucone testy 2D oznaczyć archiwalne w Inbox, nie podpiąć do gry. Bez 3D/RTS oraz wycofanej postaci. Import 0 kredytów; zgoda właściciela już udzielona.

### T49 — konwersja masek i shader przebarwiania

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; Codex 1, wysoka jako jedyny operator importu i shaderów w Editor. **Zależności:** T02, T06. **Koszt:** L.
- **Pliki:** `src/world/garden/tintMaskMaterial.js` tylko odczyt, kolejka masek; rozszerzenie importera, `Assets/ImportedEmber/Inbox/Masks`, planowany shader tint-mask Built-in i adapter materiałów.
- **Wykonaj:** zinwentaryzuj wszystkie około 762 maski z raportu (.mask/.rgba; dokładne formaty i count w manifeście). Dla każdej .rgba odczytaj wymiary/stride/kanały z metadanych, skonwertuj bezstratnie do PNG; błędy wymiarów blokują konkretny plik. Dane maski bez korekcji sRGB; alpha sprite’u i jego kontur pozostają oddzielnie. Port kolejności tintu/kanałów z JS, obsługa `.tint`, dach/ściany/ganek, kwiaty i budynki. Nie atlasuj lokalnych UV bez mapowania. Menu „Ogrodek AI/Konwertuj maski i sprawdź tint”; dry-run, wznowienie i brak duplikatów.
- **Odbiór:** wszystkie pozycje mają konwersję albo jawny błąd/duplikat; PNG z poprawnym wymiarem i sumą kontrolną, piksele/maska zgodne z oracle JS, brak przebarwienia konturu/alpha i artefaktów na 48/72/128 px. A/B 3 rodziny (roślina, dom, szklarnia); chronione 6/36/stół bez zmian. 0 kredytów AI, powtórne uruchomienie idempotentne.

### T52 — układ ogrodu według referencji właściciela (przebudowa 15.10)

**Zakres:** wersja 1.0. **Status:** pierwsza wersja (#12, 14.10) **odrzucona przez właściciela 15.10 09:32** („układ jest zły”); przebudowa zatwierdzona 15.10 09:38.

- **Autor:** Codex 1 (zapas: Codex 2), jedyny operator Editor; ocena Gemini przed pokazaniem właścicielowi. **Zależności:** T02, T03 (#8), T06. **Koszt:** M.
- **Wzorzec docelowy (obowiązkowy):** `Docs/Plan/Referencje/T52/`:
  - `07-owner-ref.jpg` — **główny wzorzec właściciela** (mobilny mockup 2.5D),
  - `01-R01-halina-kronika-ogrodu.jpg` (R01), `02-R04-panel2-halina-dom-rabaty.jpg` (R04, Pani Halina przy domu),
  - `04-JS-threejs-ogrod-6-rabat.png` (zrzut oryginalnej gry JS; dane: `LayoutSource.json`, siatka 3×2, rozstaw 2,7).
  - Z referencji bierzemy **wyłącznie układ, proporcje i sąsiedztwo**. Kwiaty na referencjach mają buzie — **w grze bez twarzy** (D-decyzja). Liczby/teksty HUD z obrazów nie są regułami (D11).
- **Układ docelowy (co koło czego):**
  - **Dom** duży, w lewym górnym rogu kadru, z gankiem; szerokość domu **co najmniej ~1/3 szerokości kadru** (w referencjach 0,5–0,6). Kamienna ścieżka po lewej, prowadzi do ganku.
  - **6 rabat stykających się ze sobą** w jednym zwartym, ukośnym bloku 2.5D (3×2, bez trawnika ani ścieżki między rabatami), na środku-lewo, tuż przed domem. Blok zajmuje ok. 80–85% szerokości i ok. 1/3 wysokości kadru. Przy krawędziach bloku małe ławeczki.
  - **Niski brązowy drewniany płotek i drzewo bezpośrednio za rabatami** (między domem a blokiem rabat). **Biały sztachetowy płot z tyłu po prawej**, ciągły (bez pociętych przęseł).
  - **Stół, ławka i białe krzesło po prawej stronie rabat**, przylegające do bloku (górna krawędź stołu na wysokości pierwszego rzędu rabat). Stół Basi zostaje stołem Basi.
  - Wokół: łaty ziemi i kamienie rozrzucone oszczędnie po trawie, krzewy na obrzeżach. HUD u góry i dolny pasek nie zasłaniają domu ani rabat.
  - **Skala spójna z postaciami:** wysokość NPC ≈ 1,2–1,4 szerokości jednej rabaty; wysokość domu ≈ 2,5–3 wysokości NPC; stół sięga NPC do pasa. Ta sama skala dla wszystkich obiektów jednej kategorii.
- **Pliki:** `Assets/Scenes/MojOgrodekSprite.unity`, `protected-objects.json` (aktualizacja transformów 6/36/stół za zgodą właściciela), Docs/Evidence/T52.
- **Wykonaj:** pozycje i skale wyłącznie z assetów już zaimportowanych do gry (Inbox/Art, bez generowania, 0 kredytów). Dziewczynka (postać gracza) nie może być widoczna. Nadmiarowe obiekty do nieaktywnego `_Odlozone`, niczego nie kasować. Edytor API, jeden operator.
- **Odbiór:** `before.png`, `after.png` (ten sam kadr, 1000×1000 lub pionowy 9:16) oraz `compare-07.png` (obok siebie: after i 07). **Gemini ≥ 8/10** względem 07/R04/JS, zanim trafi do właściciela; decyzja wizualna właściciela. Lokalne EditMode/PlayMode PASS; ochrona T02 (6 rabat, 36 kwiatów, stół) — te same obiekty, nowe transformy.

## F1 — dopracowany działający ogród

### T07 — Basia, pełna czynność i powrót dłoni

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka; analiza filmu M, odbiór O. **Zależności:** T02, T06. **Koszt:** M.
- **Pliki:** `CozyRigAndAnimationBuilder`, `GardenResidentActivity`, kopia `Basia_ArrangeBouquet_SingleOutlineCandidate.anim` przez Editor API.
- **Wykonaj:** tabela bindingów, jeden obrys ramienia, cztery fazy 180/280/900/440 ms jako punkt startu; utrzymuj kontakt dłoni z łodygą i położenie stołu. Zapisz A/B w tym samym kadrze.
- **Odbiór:** 3 pętle i przerwanie w 3 fazach; brak skoku dłoni i nóg, bez nowych artefaktów; właściciel wybiera wariant na filmie, nie na sumie PASS.

### T08 — Zdzisław i drugie pełne zachowanie

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka; analiza M. **Zależność:** T07. **Koszt:** M.
- **Pliki:** `GardenZdzislawObservation`, `CozyProceduralAnimator`, kontroler NPC przez API.
- **Wykonaj:** zachowaj obserwację L/P, dodaj mruganie i notowanie zgodnie z r.12; rozdziel gaze/torso, zweryfikuj cooldown 36 s. Brak jednoczesnych zapisów Animator i proceduralnego ruchu do tej samej kości.
- **Odbiór:** motyl może zniknąć w dowolnej chwili, a NPC wraca do idle; brak teleporta i zasłaniania twarzy; reduced motion działa.

### T09 — autonomiczne życie NPC i obsada stacji

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka. **Zależności:** T07–T08. **Koszt:** M–L.
- **Pliki:** `GardenResidentActivity`, `GardenNavigation`, `CozyStationLayerBuilder`, mały kontrakt rezerwacji jeśli go brak.
- **Wykonaj:** stany z P04A, max 2 mocne czynności, lease stacji i bezpieczne zwalnianie; pracę dobieraj z istniejących miejsc. Nie naliczaj zasobów podczas dekoracyjnego zajęcia.
- **Odbiór:** 10 min obserwacji i 100 zmian zajęcia (zał.), zero zakleszczeń/zdublowanych slotów; brak zmian monet/plonów bez jawnej akcji graczki.

### T10 — kompaktowy HUD i kadr

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, wyłącznie Codex 1 w Editor, Cursor przygotowuje kod. **Zależności:** T02, T06. **Koszt:** M.
- **Pliki:** `GardenNavigation`, `GardenHudFocus`, `GardenDrawerTouchLayout`, instalator UI, kamera.
- **Wykonaj:** 4 wejścia, schowana środkowa Kronika, oddziel Rosa od wody, podpisy, SafeArea. Ustaw kadr przez kamerę/layout, nie skalowanie kwiatów.
- **Odbiór:** 390×844/540×960/320 szer./tablet, duży tekst, dach widoczny; przyciski nie nachodzą; stałe UI ≤20% Safe Area jako cel do pomiaru.

### T11 — wygodny dotyk i działania grupowe

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T03, T10. **Koszt:** M.
- **Pliki:** `GardenCameraGesture`, `GardenSelection`, istniejące akcje pielęgnacji, drawer UI.
- **Wykonaj:** pan/tap 12 dp, hold 350 ms, swipe >6 rabat, alternatywne duże przyciski, deduplikacja celów. ScrollRect/modal przechwytuje zdarzenia przed światem.
- **Odbiór:** tap, drag, drugi palec, pointer-cancel, brak zasobu w połowie gestu, obrót ekranu. 24 rabaty nie wymagają 24 osobnych potwierdzeń; brak przypadkowego zbioru podczas przewijania.

### T12 — dźwięki i reakcje oparte na zdarzeniach

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia. **Zależności:** T03, T05–T06. **Koszt:** M.
- **Pliki:** `GardenAudioFeedback`, `CozyVfxController`, `WorldBubbleUI`, tabela audio.
- **Wykonaj:** porównaj 19 źródłowych audio z 4 istniejącymi, podłącz brakujące potrzebne sygnały; pooling, limiter 4 głosów, niezależne suwaki, mute, cooldown. VFX nie nalicza nagród.
- **Odbiór:** nagranie/słuch na telefonie w T17; Editor potwierdza mapowanie i limity. Brak dźwięku nie uniemożliwia gry; 0 kosztów generacji, dopóki istnieją odpowiednie źródła.

### T13 — tutorial i pierwsze trzy minuty

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia; polski review R. **Zależności:** T03, T06, T10–T11. **Koszt:** M.
- **Pliki:** istniejąca historia/nawigacja; źródła `onboarding.js`, `firstDay.js`, `tests/e2e/first-hour.mjs`.
- **Wykonaj:** 4 etapy i jednorazowa stokrotka 25 s, pomoc po bezczynności, pierwsza klientka Basia. Przygotuj UI sprzedaży; T14 kończy transakcję. Startować na osobnym nowym profilu.
- **Odbiór:** każdy etap przetrwa restart; pominięcie wskazówki nie blokuje gry; zwykła stokrotka zachowuje 15 min. Pełny odbiór tutorialu dopiero razem z T14.

### T14 — pierwsza sprzedaż i stragan

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależność:** T13. **Koszt:** M.
- **Pliki:** `GardenCropInventory`, adapter straganu/UI; `stall.js`, `market.js`.
- **Wykonaj:** transakcja wybranej partii, klient Basia, jawna cena i liczba, quest/reward raz. Nie zmieniaj cen na 150/300 z planszy. Na początek podstawowy stragan, bez całego bazaru.
- **Odbiór:** posadź→podlej→zbierz→sprzedaj→reload; pieniądze zgadzają się co do monety; cancel i double-tap nie sprzedają ponownie.

### T15 — bezpieczeństwo zapisu i przerwania

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T03; wyłączna blokada `NativeGarden` poza T13/T14. **Koszt:** M.
- **Pliki:** `GardenSaveRepository`, `NativeGarden.OnApplicationPause`, testy migracji.
- **Wykonaj:** walidacja `.tmp`, hash, dobre `.bak`, deduplikacja pause/focus, przyszły schema bez resetu. Nie pisz nowego repozytorium zapisów. Sekrety/transakcje sklepu nie trafiają do jawnych logów.
- **Odbiór:** restart/kill przy każdym etapie, uszkodzenie głównego/tmp/bak, brak miejsca, zapis legacy, przyszły schema. Normalny profil ma identyczny SHA256 przed/po QA.

### T50 — przeniesienie banku testów JS do Unity Test Framework

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; wysoka dla oracle czasu/zapisu; Codex 1 uruchamia lokalny UTF, Grok Bot batchmode w oddzielnej kopii. **Zależności:** T03, T15. **Koszt:** L.
- **Pliki:** `tests/garden-*.test.js`, `sprite25-*.test.js`, E2E/fixtury tylko odczyt; `Assets/Tests/EditMode`, `PlayMode`, testowe asmdef i fixtures; manifest parity w Docs/Evidence.
- **Wykonaj:** odczytaj bank około 200 źródłowych plików testowych (nie 200 asercji), zapisz plik→nazwane przypadki→reguła→C# test→zakres 1.0/po premierze. Przenieś wszystkie istotne przypadki 1.0 przed T16/T42; pozostałe wraz z portem dalszych modułów. Te same fixtures, seed, UTC i granice; EditMode dla czystej logiki, PlayMode dla UI/integracji. Rozstrzygnięte odstępstwa mają osobny test zamiast cichego usunięcia oracle.
- **Odbiór:** liczba plików i przypadków jawna, żadnej nieopisanej luki dotyczącej 1.0; deterministyczne porównanie JS/C#, migracje/save/duplikaty/catch-up, poprawny runner UTF i CI tego commita. Raport nie udaje wykonania przyszłych testów ani fizycznego telefonu. Stare 1476 porównań nie zastępuje portu tego banku.

### T16 — pełny odbiór wycinka w Editorze

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka jako niezależny reviewer; M do obrazów. **Zależności:** T07–T15, T50. **Koszt:** M.
- **Pliki:** istniejące Evidence, fixtury, `Docs/Evidence/T16`.
- **Wykonaj:** G0–G3 z `06_QA_I_ODBIOR.md`, nowa konsola/log, pełne flow, powtórka 540×960 po ostatnim diffie.
- **Odbiór:** brak mieszania historycznych 1293 PASS z nowym wynikiem. Każdy błąd ma reprodukcję, zrzut i zadanie naprawy. Brak komponentów Evidence w zapisanej scenie produkcyjnej.

### T17 — pierwszy aktualny Android i telefon

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia + właściciel O. **Zależność:** T16. **Koszt:** M.
- **Pliki:** istniejący build script/ustawienia, pakiet dowodów.
- **Wykonaj:** zbuduj nowy development ARM64 APK z nazwanym commitem, zainstaluj na dostępnym Androidzie za pomocą istniejącego procesu, wykonaj 20-minutowy scenariusz.
- **Odbiór:** faktyczny dotyk, słyszalność, safe area, background/kill/restart, temperatury i profiler; model/OS w raporcie. Bez telefonu oznaczyć G4 oczekujące, nie zastępować go emulatorem.

## F2 — dane i pełna alpha

### T18 — pełny katalog i brakujące pola

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T17, T06. **Koszt:** M.
- **Pliki:** `GardenRulesSource.json`, `GardenSpeciesCatalog`, `GardenProgressionSourceData`; eksport danych.
- **Wykonaj:** 66 rekordów, 100 poziomów, soil/climate/dew/color/storyOnly; pełny raport 66×6 grafiki oraz brakujących upraw; na 1.0 aktywne tylko 22 ID z r.10, pozostałe zachowane jako dane przyszłych aktualizacji. Napraw teksty U+FFFD z historycznego eksportu.
- **Odbiór:** 0 zgubionych ID, pola i liczby zgodne z przypiętym JS; nowy gatunek dopiero po kompletnym flow, nie przez sam wpis w menu.

### T19 — szybki i deterministyczny czas offline

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T15, T18. **Koszt:** L.
- **Pliki:** `GardenCultivationClock`, reguły/history/time fixtures.
- **Wykonaj:** chunked >15 min, budżet 2 ms/klatkę, podział po zdarzeniach, cursor i seed; analityka tylko z dowodem zgodności. Zachowaj źródłowy limit 72 h.
- **Odbiór:** 15 min/24h/72h/7d, cofnięcie czasu i restart w środku; wynik równy oracle; monety i licznik zbiorów nie rosną offline; profil urządzenia bez długiego blokowania startu.

### T20 — pogoda zastępcza, cache i bezpieczniki

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T19. **Koszt:** M–L.
- **Pliki:** adapter pogody, `GardenCultivationClock`; `weatherEngine.js`, `forecast.js`, `seasons.js`, `crises.js`.
- **Wykonaj:** deterministyczny region/day seed, ważność cache 6 h, timeout 2500 ms, maksymalnie 1 kryzys / 72 h, darmowa obrona. Realne deszcz→słońce: zachowaj bonus jakości i garnuszek 30 min (zał. w zakresie 20–40), jeden eventId, wybór 1 nawozu/nasiona/kropli, bez ponownej wypłaty i bez udawania realnego zdarzenia w fallbacku. Odtwarzaj historyczne segmenty bez zapytań sieciowych dla każdego kroku.
- **Odbiór:** offline/GPS odmowa/timeout/zmiana regionu/restart; ta sama data daje ten sam fallback. Prawdziwe komercyjne API czeka na T35, nie blokuje prototypu.

### T21 — parcele i kamera większego ogrodu

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T11. **Koszt:** M.
- **Pliki:** `GardenExpansion`, `GardenNavigation`, dane layoutu i reguły ziemi.
- **Wykonaj:** dwie parcele na 1.0, źródłowy koszt 900 i maks. 24 gruntowe; po premierze parcele 3–4 oraz pojemność 40, ścieżki i camera bounds; bez dotykania bazowych 6 rabat / 36 kwiatów. Nie importuj automatycznie 40 pól z `land.js`.
- **Odbiór:** ceny par 40…360, łączny koszt 1800, zakup raz, rollback/anulowanie/reload; rośliny nadal czytelne na telefonie; dodatkowe 16 po premierze ma własną symulację cen, bez przycinania legacy >24.

### T22 — dom, szklarnia i realne koszty

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; scenę zapisuje wyłącznie Codex 1. **Zależności:** T18, T21, T49. **Koszt:** L.
- **Pliki:** dane budynków/importer warstw; `house.js`, `greenhouse.js`, `renovation.js`.
- **Wykonaj:** na 1.0 dom L1–L2 i szklarnia L1/4; po premierze dom L3–L4 oraz szklarnia 6/8. Warstwy domu i style obu budynków przez maski z T49; przenieś potwierdzone ceny 420/950/2400 i wymagania poziomów 5/9/15; walidacja gatunku i klimatu przed posadzeniem.
- **Odbiór:** ceny domu 400/1500/4000 i prestiż 1/1,3/1,7/2,2, wymogi poziomów, brak nakładania dachów, profil zachowuje warianty. Zamknięcie animacji remontu nie cofa transakcji.

### T23 — fabuła, sąsiedzi i cele

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; review R wysoka do tekstów. **Zależności:** T14, T18. **Koszt:** L.
- **Pliki:** `GardenStoryBook`, `GardenChronicle`, `GardenNeighborOrders`, `GardenJournalView`; story/quests/goals/neighborChains.
- **Wykonaj:** mapowanie 14 chapterId; na 1.0 aktywuj pierwsze 6 rozdziałów i poziomy 1–25, resztę po premierze; 3 cele, docelowo 12 kamieni i 30 kartek; źródłowe dialogi plus oznaczone dodatki. Tabela claim flag i istniejących nagród.
- **Odbiór:** pierwszy/ostatni rozdział, częściowy progress, reload, duplikat claim, brak permanentnej utraty serii za przerwę. Portret Haliny nie zmienia tożsamości.

### T24 — pełna symulacja i strojenie ekonomii

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; koordynator uruchamia bank JS. **Zależności:** T18–T23. **Koszt:** M.
- **Pliki:** kopia narzędzia `garden-sim.mjs`, fixtury i raport balance; bez zmian w web master.
- **Wykonaj:** 100 seedów×3 profile×90 dni dla zakresu 1.0: 22 gatunki, 24 gruntowe + 4 szklarniowe, dom L2, 2 parcele i proste łowienie; realne akcje, ceny, woda, stres, stragan. Pozostałe gatunki i miejsca otrzymują nowy przebieg przy aktualizacji. Porównaj płatny nawóz z bezpłatną ścieżką, nie kosmetyczny model z biblii jako dowód całego balansu.
- **Odbiór:** powtarzalne wyniki D1/3/7/14/30/90 P10/50/90; brak ekonomicznej blokady bez płatności i brak zysku offline; każda zmiana ceny z diffem/regułą i migracją.

### T25 — kuchnia, piwniczka, warsztat

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T23; ponowne strojenie T24 po zmianie. **Koszt:** L.
- **Pliki:** `GardenWorkshopView`, dane receptur; kitchen/cellar/bouquets.
- **Wykonaj:** start→proces→gotowe→odbierz; zużycie partii jakości, jawne brakujące składniki, anulowanie zgodne ze źródłem. Wykorzystaj istniejące bukiety, nie pisz ich drugi raz.
- **Odbiór:** przetwórstwo kończy się po offline, lecz produkt i monety nie odbierają się same; double claim daje 0; każda receptura ma dostępne źródło składników.

### T26 — urządzenie i dekoracje

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, lokalny Editor. **Zależności:** T06, T21–T22. **Koszt:** M.
- **Pliki:** istniejący edytor ogrodu lub mały adapter, dane dekoracji; decorCollections/house.
- **Wykonaj:** gotowe ławki/płot/latarnia/pergola, preview, kolizje, zatwierdzenie, anulowanie i jeden krok cofnięcia. Chronione rabaty/stół nie są ruchomymi dekoracjami.
- **Odbiór:** wyjście bez zatwierdzenia nie pobiera waluty; reload odtwarza wygląd; fontanna nie blokuje przejścia; status kolekcji pochodzi z save.

### T27 — mapa, wyprawy i las bez awatara

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T21, T23. **Koszt:** M–L.
- **Pliki:** UI mapy i adaptery places/villageMap/walk/tripTicket.
- **Wykonaj:** 7 punktów wsi, 10 źródłowych miejsc wypraw, mgła i timer, dotykowe zbieranie z punktów. Import trail-* oraz istniejących ilustracji.
- **Odbiór:** niedostępna lokacja wyjaśnia warunek; powrót zawsze możliwy; brak ruchu awatara; nagroda tylko raz po odbiorze, czas po reload zgodny.

### T28 — album, kolekcje i dostępność treści

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T23, T26. **Koszt:** M.
- **Pliki:** `GardenJournalView`, kolekcje; album/journal/plural źródłowe.
- **Wykonaj:** odkryte gatunki, zwierzęta, polaroidy; dynamiczny licznik zamiast 14/40; duży tekst, rodziny ramek z plansz, polskie odmiany.
- **Odbiór:** każda karta wskazuje regułę unlock; odkrycie przetrwa zmianę nazwy/pliku; brak U+FFFD; 1/2/5/12/22 formy poprawne.

### T51 — polska lokalizacja i odmiana plural.js

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; Codex 1 integruje tabelę PL w Editor; review R według daty. **Zależności:** T10, T13, T18. **Koszt:** M.
- **Pliki:** `src/core/garden/plural.js`, `tests/plural.test.js` i stringi modułów tylko odczyt; istniejący adapter tekstów lub tabela PL Unity Localization; tests i font stack.
- **Wykonaj:** wyeksportuj teksty z kontekstem/parametrami, stabilne klucze, UTF-8. Port funkcji plural dokładnie z repo, bez prostego „końcówka 2–4”. Przykłady: 0/1/2/4/5/11/12/14/21/22/25/101/112, format czasu, liczb i cen sklepowych. PL dla wszystkich aktywnych ekranów 1.0; teksty przyszłych modułów oznaczone odłożone. Duży tekst +25%, Atkinson i fallback ze znakami ąćęłńóśźż.
- **Odbiór:** oracle JS/C# bez różnic w przeniesionych przypadkach, brak U+FFFD i surowych kluczy na ekranie; wszystkie stringi 1.0 z tabeli, brak obcięcia 390×844/540×960 i 320 szer. Przed piątkiem review Codex, od 16.10 Claude; bez dobudowy wersji EN.

### T45 — łowienie przy strumieniu przed premierą

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka dla reguł; Codex 1, średnia dla integracji UI w Editor. **Zależności:** T11, T15, T27. **Koszt:** M dla 1.0, L dla późniejszej przystani.
- **Pliki:** UI stawu/strumienia, dane 3 ryb do albumu, istniejące pond/stream i rekwizyt wędki.
- **Wykonaj:** F2/1.0: od M5 i rozdziału 3 (zał.) proste miejsce przy strumieniu, bez budowy pełnej przystani. Dotykowy zarzut, branie 1500 ms i tryb bez pośpiechu; wpis ryby w albumie po odbiorze lub wypuszczeniu, bez konieczności kontroli postaci. Po premierze pełna przystań M24/r.10/koszt 3000 + materiały z r.5 oraz osobno wystrojony mostek/handel rybami.
- **Odbiór:** trzy kompletne ryby i zapis albumu, dotyk/audio/reduced motion, brak kary za nietrafienie, powrót do ogrodu i reload bez duplikacji. Obecny wariant przechodzi playtest T40. Bez nowego budynku jako warunku wejścia do minigry.

## F3 — beta i pierwsze nowe miejsce

### T29 — pasieka i łąka zapylaczy

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T24–T28, T40. **Koszt:** M–L.
- **Pliki:** apiary/pollinators/hybridization dane i adaptery, istniejące ule/łąka/miód.
- **Wykonaj:** najpierw porównaj istniejący `apiary.js` z propozycją r.5; opisuj różnice. Podepnij odblokowanie, ręczny odbiór miodu/wosku, kwiaty i grafikę.
- **Odbiór:** pełny koszt→animacja→produkcja→odbiór→przepis→reload; brak automatów zarabiających poza sesją. Pierwsza nowa lokacja dopiero po G5 z T40.

### T30 — tygodniowy rytm i wystawy

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T23–T24, T28. **Koszt:** M.
- **Pliki:** bazaar/exhibitions/festyn, UI i kalendarz.
- **Wykonaj:** niedziela≠co 7 dni od założenia; wagi jury 35/25/20/10/10, raz naliczane wpisowe i nagroda; sezonowy festyn co 4. wydarzenie.
- **Odbiór:** zmiana czasu/strefy/ponowna instalacja z save nie duplikuje nagrody; wydarzenie powraca; popyt liczony raz.

### T31 — zwierzęta i spokojne minigry

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Codex 1, wysoka dla animacji; Grok Build (zapas: Cursor), średnia dla reguł (dwa podzadania bez wspólnych plików). **Zależności:** T09, T25, T28. **Koszt:** L.
- **Pliki:** istniejące zwierzęta/animatory; animals/minigames/riddles, części w7-an-1.
- **Wykonaj:** w 1.0 pies-kompan (powitanie, siad, węszenie, głaskanie) i gotowy królik; po premierze kura/owca z gotowych części i ptaki według inwentaryzacji. Po premierze użyj 6 wyeksportowanych źródłowych minigier, usuń płatne losowanie, dodaj opcję bez presji czasu.
- **Odbiór:** kontakt łap/dzioba, ograniczona liczba akcji, brak smutku karzącego nieobecność, żadnego dochodu offline; Koło z trwałym wynikiem i jawnymi szansami.

### T32 — ogród po długiej przerwie

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia; R do tekstów. **Zależności:** T19–T20, T23. **Koszt:** M.
- **Pliki:** returnInvitation/reminders/dailyLeaves źródłowe, ustawienia powiadomień, tryb urlopowy.
- **Wykonaj:** opt-in, maksymalnie 2 powiadomienia dziennie łącznie według koncepcji; wszystkie powody dzielą limit, cisza w godzinach 22–9, brak utraty serii; urlop blokuje nowe kryzysy, nie przyznaje premii.
- **Odbiór:** odmowa zgody nie blokuje gry; powrót po 7 dniach bez kary i lawiny wydarzeń; przerwane powiadomienie nie zmienia salda.

### T33 — mistrzostwo i ujścia monet D90+

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T24, T28, T30. **Koszt:** M.
- **Pliki:** rozszerzenie postępu/albumu, dane P03B/P07B.
- **Wykonaj:** 66 gatunków, srebro/złoto/diament, renowacje rynku i kolejne edycje; jednorazowe transakcje, bez resetu ogrodu i inflacji nagród.
- **Odbiór:** D90+ ma cel przy pełnym domu i 24 polach; koszt nie daje się odsprzedać z zyskiem; wszystkie nowe liczby potwierdzone symulacją.

### T34 — optymalizacja Built-in i atlasów

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, maksymalna; lokalny profiler V. **Zależności:** T17, T18, T26, T31. **Koszt:** L.
- **Pliki:** `GardenSpriteAtlasPrebuild`, `PaintedPlant`, `QuietGround`, polityka FPS/import.
- **Wykonaj:** zmierz baseline; UI/NPC najpierw; kwiaty tylko z bezpiecznym przeliczeniem UV. ASTC A/B, pooling, 60 FPS aktywnie / 30 FPS po 5 s, brak wymuszonej migracji do URP.
- **Odbiór:** realne 20 min na telefonie, brak dryfu pamięci, brak pogorszenia konturu i lokalnych UV; raport klatek i energii, nie deklaracja na podstawie targetFrameRate.

## F4 — usługi i wydanie

### T35 — backend i warunki prawdziwej pogody

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; koordynator K. **Zależności:** T20, T40; decyzja O02 przed komercjalizacją. **Koszt:** M–L.
- **Pliki:** osobny minimalny serwis pogody/config, adapter klienta i instrukcja utrzymania.
- **Wykonaj:** sprawdź istniejące konta/usługi, quota, licencję; cache regionów, timeout i limity, tajne klucze poza aplikacją. Nie aktywuj płatnej usługi bez zgody właściciela.
- **Odbiór:** awaria/limit/niepoprawna odpowiedź uruchamia fallback; brak nieskończonych retry; monitoring i procedura wyłączenia; jawny koszt albo brak aktywacji.

### T36 — wspólne IAP i weryfikacja

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), maksymalna; niezależny review R. **Zależności:** T15, T24, T35 i O04. **Koszt:** L.
- **Pliki:** adapter Unity IAP 5.4.4, serwer entitlement, store product config.
- **Wykonaj:** na 1.0 paczki nawozu 5/15/40 (obok darmowych źródeł: Halina co kilka dni, garnuszek tęczy T20, reklama T37 1–3/dzień — wszystkie dają ten sam przedmiot) i pierwszy styl domu/szklarni; po premierze Karnet sezonowy i miesięczny Klub Ogrodniczki z r.11. Transakcja raz, walidacja serwerowa, odtworzenie trwałych zakupów, refund, pending, wygasanie i 48 h łaski gdy dotyczy. Ceny z API sklepu.
- **Odbiór:** sandbox obu sklepów, podwójny callback, brak sieci, reinstall, zwrot; nie przyznawać zakupów na podstawie samego callbacku UI; własność transakcji jednoznaczna.

### T37 — dobrowolne reklamy, zgody i Koło

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T31, T35, O04. **Koszt:** M–L.
- **Pliki:** adapter reklam, UMP/prywatność UI, źródłowe ads/adProvider.
- **Wykonaj:** na 1.0 jedna oferta 1 nawozu za film, 1–3 razy/dzień i wspólny licznik z dawnym plant_rush; bez bezpośredniego skracania 4 h. Koło i inne placementy po premierze. Dotychczasowy Mock jako tryb testowy; CanRequestAds, privacy options, ATT tylko gdy dotyczy. Reward po zweryfikowanym completion i idempotentnym ID. Żadnych interstitiali.
- **Odbiór:** w 1.0 odmowa/timeout/no-fill/powtórzony callback, 1 nawóz raz, wspólny cap i brak automatycznego skrótu. Po premierze darmowe Koło bez reklam i szanse 100%; żadnej płatnej losowości. Rzeczywisty SDK i wersja zapisane w raporcie.

### T38 — opcjonalna chmura i odzyskiwanie

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T15, T35–T36. **Koszt:** L.
- **Pliki:** adapter tożsamości, cloud save, ustawienia konta.
- **Wykonaj:** local-first, logowanie dostępne/odmowa, rewizje i CAS, backup konfliktu, wybór całego zapisu; nie sumuj monet. Tożsamość międzyplatformowa wymaga jawnego linkowania.
- **Odbiór:** dwa urządzenia, offline, konflikt, reinstalacja i przywracanie zakupów; brak obowiązkowego konta dla ogrodu. Prawo do zakupu oddzielone od wyboru zapisu.

### T39 — prywatność, licencje i usuwanie danych

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka, review R; treści zatwierdza właściciel. **Zależności:** T06, T35–T37. **Koszt:** M.
- **Pliki:** manifest pochodzenia, ekran ustawień, dokumenty prywatności/support.
- **Wykonaj:** wszystkie assety, audio i fonty; usuń unknown z wydania; w 1.0 kasowanie lokalnego ogrodu i odpowiednia prywatność. Gdy aktualizacja T38 wprowadzi tworzenie konta, odrębne usuwanie konta i ścieżka WWW dla Google Play; przywracanie zakupów, linki i ID wsparcia, lista SDK i brak Runtime AI.
- **Odbiór:** kompletna ścieżka użytkownika na obu platformach, deklaracje sklepowe zgodne z ruchem sieciowym. Brak dowodu pochodzenia blokuje konkretny asset, nie zostaje przykryty ogólną nazwą folderu.

### T40 — playtest docelowych odbiorczyń

**Zakres:** wersja 1.0.

- **Autor:** właściciel O, Codex średnia do analizy; review M opcjonalnie. **Zależności:** T17, T23, T28, T45. **Koszt:** M.
- **Pliki:** scenariusz testu, anonimowe notatki i backlog.
- **Wykonaj:** 5 osób, zadania z rozdziału 28, bez podpowiadania działania; notuj czas i pomyłki. Nie wysyłaj zaproszeń bez polecenia.
- **Odbiór:** 4/5 kończy pierwszą sprzedaż bez pomocy (cel zał.); lista najczęstszych barier naprawiona i sprawdzona. G5 poprzedza szeroką rozbudowę i monetyzację.

### T41 — iOS, podpisy i urządzenie

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia + właściciel O. **Zależności:** T34, T39, T40. **Koszt:** M–L.
- **Pliki:** konfiguracja builda, pipeline macOS/Xcode, sekrety podpisywania poza repo.
- **Wykonaj:** sprawdź dostępne środowisko iOS/chmury i aktualne wymagania; przygotuj TestFlight i test fizycznego iPhone’a. Brak Maca lub podpisu jest jawną blokadą dystrybucji; pozostałe prace mogą trwać.
- **Odbiór:** safe area/audio/background/restore/odmowy na urządzeniu; plik IPA i commit/hash; nie oznaczaj emulacji 390×844 jako PASS na iPhonie.

### T42 — release candidate i komplet materiałów

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K + Codex 1 średnia; review R/O. **Zależności:** T16–T17, T24, T28, T30–T32, T34–T37, T39–T41, T43, T45, T49–T51 w zakresie 1.0. **Koszt:** M.
- **Pliki:** release manifest, checklisty, opisy sklepów, aktualne nagrania.
- **Wykonaj:** zamroź zakres, zapewnij migrację z poprzedniego builda i audyt funkcji; wszystkie bramki G0–G6 na tym samym commicie. Funkcje odłożone wyłączone, niepokazywane jako gotowe.
- **Odbiór:** zielone CI i właściciel otrzymuje konkretne pliki do akceptacji. Publikacja oddzielnie po jego zgodzie, bez automatycznego merge.

### T43 — obsługa awarii i pierwszej aktualizacji

**Zakres:** 1.0: procedura i flagi; obsługa aktualizacji po premierze.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T35, T39, T40. **Koszt:** M.
- **Pliki:** flagi funkcji, support/runbook, wersjonowana konfiguracja.
- **Wykonaj:** przećwicz wyłączenie wadliwej funkcji, zachowaj podstawowy ogród; kopia konfiguracji, alarm kosztu, konflikt starego zapisu; przygotuj pierwszy bezpieczny update.
- **Odbiór:** rollback funkcji nie traci przedmiotów; offline nadal działa; wsparcie nie publikuje tokenów i pełnych zapisów; wersja i stan są jednoznaczne.

## F5 — kolejne miejsca, po wynikach beta

### T44 — herbaciarnia i współpraca z sąsiadami

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia; polskie teksty: R. **Zależności:** T25, T29, T40. **Koszt:** M.
- **Pliki:** istniejące przepisy/sąsiedzi, dane odblokowania, pergola/stół/herbata.
- **Wykonaj:** scenariusz i koszty z rozdziału 5, przygotowanie naparu, spotkanie NPC bez awatara, efekt uważności bez przewagi ekonomicznej.
- **Odbiór:** składniki mają źródło, proces/odbiór/reload poprawne, miejsce pasuje do parceli; assety z repo, generacja tylko wykazanego braku.

### T46 — leśna polana i Kajtek

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia; R do tekstów. **Zależności:** T27, T32, T40. **Koszt:** M.
- **Pliki:** istniejące wyprawy/kronika, map/forest/mushrooms/Kajtek.
- **Wykonaj:** 20-minutowa wyprawa, 3 jawne punkty zbioru, sezonowe przedmioty, spotkanie NPC i historia miejsca.
- **Odbiór:** każdy przedmiot ma użycie, gra nie wymaga spaceru awatarem, zapis wyprawy przetrwa pauzę; gotowe źródła użyte jako pierwsze.

### T47 — młyn i wzgórze pogody

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T20, T25, T35, T45. **Koszt:** L.
- **Pliki:** receptury, pogoda i wydarzenia, warstwy młyna i trail-hill/sundial.
- **Wykonaj:** źródło ziarna przed mąką, proces 3→1 / 15 min jako założenie; prognoza 24 h, odwołanie do tego samego garnuszka tęczy z T20, ruch koła/wiatraczka.
- **Odbiór:** nie ma martwych receptur, tęcza 20–40 min, jeden claim/weatherEventId, danym pogodowym towarzyszy pochodzenie i fallback; brak fałszywej pogody „u Ciebie” w trybie zastępczym.

### T48 — oranżeria, motylarnia i sezonowe paczki

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), wysoka dla animacji, średnia dla danych; M/O do odbioru. **Zależności:** T22, T28–T30, T34, T43. **Koszt:** L.
- **Pliki:** rozszerzenie szklarni/albumu, istniejące warstwy szklarni L3 i motyla, konfiguracja sezonu.
- **Wykonaj:** miejsce z rozdziału 5, ekspozycja bez nowych slotów ponad 8, kolekcja 5 motyli, małe paczki sezonowe P21A; każdy pakiet ma osobny branch.
- **Odbiór:** urządzenie utrzymuje budżet, kompletne odblokowanie i reload, żadnych treści „znikających na zawsze”, plany kolejnych paczek powstają dopiero po pomiarze mocy produkcyjnej.

## Zależności i wykorzystanie wielu kont

```mermaid
flowchart TD
  A[T01–T02 Ochrona] --> B[T06 Inbox i T49 maski]
  B --> C[T03–T17 Pętla i telefon]
  C --> D[T18–T28 zakres MVP, T45 łowienie, T50–T51]
  D --> E[T30–T32, T34 i T40 beta]
  E --> F[T35–T37, T39, T41–T42 premiera 1.0]
  F --> G[T29, T33, T38, T44, T46–T48 oraz rozszerzenia]
```

Diagram pokazuje etapy 1.0 oraz aktualizacje. Numery kart zachowano; kolejność wynika z faz, zależności i zakresu. T45 jest w F2. Grok Bot scala PR-y i pilnuje kolejki; Grok Build (zapas: Cursor) portuje kod, a wyłącznie Codex 1 stosuje zmiany w Editor. Codex 2/3 przejmują dopiero po limicie i przekazaniu blokady. Gemini ocenia film; ewentualne zadanie Canvas otrzymuje właściciel do opcjonalnej ręcznej realizacji.
