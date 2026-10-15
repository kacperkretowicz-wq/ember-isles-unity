> **Nieaktualne źródło planowania. Wykonawcy startują z PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md**

# Prompt dla GPT 6 Astra: Biblia gry i plan produkcji „Mój Ogródek”

## A. Rola i zadanie

Jesteś jednocześnie **głównym projektantem gry, dyrektorem artystycznym, architektem Unity i producentem** małej, mobilnej gry „cozy”[cite: 3]. Robisz ją dla jednoosobowego dewelopera indie z Polski[cite: 3].

Napisz **JEDEN bardzo długi, wyczerpujący i wewnętrznie spójny dokument główny**: „Biblię gry i plan produkcji” gry „Mój Ogródek”[cite: 3]. Dokument ma rozpisać **dosłownie wszystko**, co trzeba zaprojektować i wyprodukować[cite: 3]. Po polsku[cite: 3]. Nazwy techniczne (klasy, pliki, pakiety) zostają po angielsku[cite: 3].

**Jak oddawać odpowiedź:**
- Najpierw **numerowany spis treści**, z rozdziałami z sekcji D[cite: 3]. Możesz je rozbić na podrozdziały, ale nie pomijaj żadnego[cite: 3].
- Następnie rozdziały po kolei[cite: 3]. Pisz maksymalnie szczegółowo, bez skracania tabel i bez streszczania. Jeśli realizujesz cały dokument w jednym ciągu, pisz tak długo, jak pozwala jedna odpowiedź, i zakończ dopiskiem „**Ciąg dalszy: rozdział X.Y, napisz ‘dalej’**”[cite: 3]. Na „dalej” kontynuuj **dokładnie** od tego miejsca, bez powtórzeń i bez kompresji stylu[cite: 3, 6]. Jeśli użytkownik poprosi o konkretny Pakiet (np. Pakiet 1: Rozdziały 1–6), wygeneruj wyczerpująco wyłącznie wskazany pakiet[cite: 6].
- Ostatnia część (po Rozdziale 30) kończy się dopiskiem „**KONIEC DOKUMENTU**”, kontrolą spójności (sekcja E7) i listą otwartych decyzji[cite: 3].

## B. Zasady obowiązujące w całym dokumencie

1. **Hierarchia źródeł:**
   - Koncepcja właściciela określa **przebieg, logikę i odczucie** gry[cite: 3].
   - Tam, gdzie wersja webowa (repo) ma już konkretne rozwiązanie, obowiązuje **rozwiązanie z repo**[cite: 3].
   - Decyzje rozstrzygnięte (sekcje C3, C7, C8) są ostateczne[cite: 3, 6].
   - Twoje dodatki oznaczaj **[PROPOZYCJA ASTRY]**: krótko „dlaczego lepsze lub dlaczego się opłaca” i koszt S/M/L[cite: 3]. Możesz kwestionować rozwiązania z repo, jeśli masz lepsze, ale zawsze jako [PROPOZYCJA ASTRY][cite: 3].
2. **Rośliny, kwiaty i kropelki nie mają twarzy ani buziek.** Twarze mają tylko postacie ludzkie i zwierzęta[cite: 3, 6]. Decyzja jest ostateczna i bezwzględna w całym dokumencie (w tym w promptach graficznych i efektach VFX)[cite: 3, 6].
3. **Najpierw ponowne użycie, potem tworzenie.** Duża część assetów już istnieje (C4)[cite: 3]. Każda pozycja w listach assetów ma status: `istnieje-gotowe` / `istnieje-do-poprawy` / `brak` oraz źródło (ścieżka w repo albo w Unity, albo „do potwierdzenia w inwentaryzacji”)[cite: 3]. Generowanie (Unity AI, inne narzędzia) tylko dla potwierdzonych braków[cite: 3].
4. **Konkret zamiast ogólników.** Liczby, tabele, wzory, czasy w sekundach i minutach, ceny, progi, rozmiary w px i jednostkach Unity[cite: 3]. Gdy liczba jest Twoim założeniem, oznacz ją `(zał.)` i dopisz, jak ją zweryfikować (symulacja, playtest)[cite: 3].
5. **Spójność.** Te same nazwy, waluty, poziomy i liczby w każdym rozdziale[cite: 3]. Gdy coś zmieniasz, zmień to wszędzie[cite: 3]. Na końcu dokumentu jest tabela kontroli spójności[cite: 3].
6. **Nie zgaduj stanu, którego nie znasz** (np. punktów oznaczonych „do weryfikacji” w C6)[cite: 3]. Nazwij założenie i zaplanuj zadanie, które je sprawdzi[cite: 3].
7. **Etyka:** bez lootboxów i losowości za pieniądze, bez „kup albo zniknie na zawsze”, bez pay-to-win, bez kar za nieobecność[cite: 3]. Rośliny nigdy nie giną bez szansy na ratunek[cite: 3]. Nie dopisuj automatycznego zbioru ani dochodu podczas nieobecności[cite: 5].
8. **Odbiorczynie:** kobiety 30–65+[cite: 3]. Duży, czytelny tekst, spokojne tempo, prosty język, bez żargonu gier[cite: 3].
9. **Mandat twórczy.** Nie tylko wypisuj pomysły[cite: 3]. **Rozwijaj myśli właściciela i wpisuj własne rozwiązania bezpośrednio do planu gry**[cite: 1, 3]. Każdy rozdział 2–9, 12–14 i 20–21 ma zawierać co najmniej 2–3 w pełni zaprojektowane elementy [PROPOZYCJA ASTRY]: reguły, liczby, przykład z życia graczki, wymagane assety i animacje[cite: 1, 3]. Przebieg i logika z koncepcji właściciela pozostają nienaruszone; propozycje je rozbudowują, nie zastępują[cite: 1, 3]. Rozdział 29 tylko je zbiera i priorytetyzuje[cite: 3].
10. **Buduj na tym, co działa w Unity (C6).** Nie projektuj od nowa systemów już zaimplementowanych i przetestowanych[cite: 1, 3]. Rozszerzaj je i wskazuj konkretne klasy[cite: 3]. Zmiana działającego systemu tylko jako [PROPOZYCJA ASTRY] z uzasadnieniem i kosztem migracji[cite: 3].
11. **Tylko narzędzia, które właściciel już ma (C5) + mikro-planowanie modeli i mocy obliczeniowej (C8).** Nie planuj pracy wokół płatnych dodatków (ElevenLabs, Suno, Tripo, Meshy, Cascadeur, płatne API, dokupowanie kredytów)[cite: 1, 3, 4]. Mogą pojawić się wyłącznie w krótkiej sekcji „Sugestie dodatkowe (opcjonalne)” w rozdziale 25, z uzasadnieniem, i plan musi działać bez nich[cite: 1, 3]. Do każdego zadania i aktywności przypisz konkretny model, interfejs/CLI (np. `6.1 Sol przez kcode`) oraz dokładny poziom mocy obliczeniowej (`niska` / `średnia` / `wysoka` / `maksymalna`).

## C. Kontekst (wbudowany, żeby dokument był samowystarczalny)

### C1. Przebieg i logika gry (koncepcja właściciela; szczegóły w `koncepcja-gry.md`)
- **Wizja:** przytulna gra ogrodnicza na telefon[cite: 3]. Inspiracje: **Cats & Soup** (stopniowe skalowanie miejsc pod nowe rośliny, spokojne tempo, „żywy” świat, w którym postacie fizycznie chodzą, schylają się i pracują) i Cozy Grove[cite: 2, 3]. Graczki wracają często i chętnie płacą za rzeczy, które cieszą[cite: 3].
- **Samouczek z mentorką:**
  1. mały start;
  2. sadzenie, podlewanie, zbiór;
  3. pierwsza roślina rośnie błyskawicznie;
  4. pierwsza sprzedaż i pierwsze pieniądze;
  5. pierwsza rozbudowa;
  6. prowadzenie wygasa stopniowo, bez poczucia porzucenia[cite: 3].
- **Pętla:** opieka nad roślinami → sprzedaż → zadania dla sąsiadów i mentorki → rozbudowa przestrzeni i domu[cite: 3]. Później zwierzęta i kompani[cite: 3]. W tle minigierki, zadania okresowe, pory roku[cite: 3].
- **Systemy z koncepcji:**
  - dokupowanie miejsca na grządki[cite: 3];
  - mocna personalizacja domu (kolor, kształt, dodatki z bonusami)[cite: 3];
  - poziomy, które odblokowują rośliny, sąsiadów, współpracę i nowe miejsca[cite: 3];
  - stopniowe, efektowne odkrywanie świata i odblokowywanie nowych lokacji pasujących do klimatu gry[cite: 3];
  - rytm tygodnia (dzień targowy i dzień wystawy, goście spoza miasteczka, limitowane rzeczy)[cite: 3];
  - **prawdziwa pogoda u graczki** (dopasowanie upraw, losowe zdarzenia, np. zalanie po długim deszczu, ochrona roślin, tęcza)[cite: 3];
  - pory roku, minigierki, kompani[cite: 3];
  - monetyzacja przez płatne przyspieszenia (np. nawóz), wygodę i reklamy z nagrodą skracające wzrost[cite: 3].
- **Pomysły właściciela, których nie ma w repo (oceń i rozpisz):** sobotnia wymiana sadzonek, tęcza do zebrania, łowienie ryb, płatny super nawóz[cite: 3].

### C2. Stan wersji webowej (repo `kacperkretowicz-wq/ember-isles`, `master`, snapshot `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`, 14.10.2026): specyfikacja i bank logiki
- **Technika:**
  - three.js 0.180, Vite, Capacitor iOS[cite: 3].
  - Czysta, deterministyczna logika w `src/core/garden/*`: 105 modułów JS, bez DOM[cite: 3].
  - Testy: ok. 500 według `CURRENT_STATE.md`; wpisy z 11.10 mówią o ok. 1650–1700 testach Node + E2E, **do potwierdzenia**[cite: 3].
  - Boty playtestowe i symulator ekonomii `garden-sim.mjs`, który może dać golden traces dla testów C#[cite: 3].
  - Zapis `localStorage` z kopią zapasową, kwarantanną uszkodzeń i migracjami[cite: 3].
- **Szczegóły obowiązujące (rozstrzygnięte na korzyść repo):**
  - **Samouczek:** 4 etapy posadź → podlej → zbierz → sprzedaj; 6 rabatek na start (`PLOT_START = 6`); prezentowa stokrotka gotowa po ok. 25 s; pierwsza klientka „Basia zza płotu”; podpowiedzi pierwszego razu czekają na działanie graczki (`onboarding.js`)[cite: 3].
  - **Sprzedaż:** przez panel straganu[cite: 3]. Stragan: 10 klientów, życzenia, mnożnik ×1,5–2,2, sława na 3 poziomach, napiwki (`stall.js`)[cite: 3]. Ceny targu = baza × jakość × pora × popyt; nasycenie popytu ma półokres 12 h (`market.js`)[cite: 3].
  - **Pani Halina:** sąsiadka, mentorka i narratorka (niesterowana postać NPC)[cite: 3, 5]. Listy w 14 rozdziałach, Kronika, zamówienia (`story.js`, `quests.js`, `residents.js`)[cite: 3]. Wygląd jak na R01[cite: 3]. Inne postacie: Marek (dostawy), Basia, Zdzisław, wędrowny handlarz, koneserzy[cite: 3, 5]. Pan Jan występuje w referencjach i zadaniu Codexa; jego rola nie jest opisana w repo, więc ją zaprojektuj[cite: 3].
  - **Mapa:** wieś jako osobny ekran z 7 punktami (Ogród, Zielnik, Hala wystaw, Domy sąsiadów, Studnia, Stragan, Rynek) i zamglonymi dróżkami (`villageMap.js`)[cite: 3]. 10 miejsc z prawdziwym czasem wyprawy (`places.js`)[cite: 3]. Targ w miasteczku z towarem zmienianym raz na dobę[cite: 3].
  - **Tydzień:** niedzielny bazar (+20–30% popytu, napiwki w Kroplach Rosy, `bazaar.js`)[cite: 3]. Wystawy co 7 dni od założenia ogrodu, z jury (jakość 35 / rzadkość 25 / świeżość 20 / różnorodność 10 / motyw 10), medalami i wpisowym[cite: 3]. Co 4. wydarzenie to festiwal sezonowy[cite: 3]. Koneserzy płacą 1,8–3,5× (`exhibitions.js`)[cite: 3]. Tygodniowy festyn ulicy (`festyn.js`)[cite: 3].
  - **Miejsce i dom:**
    - rabatki kosztują $40 + 40 \cdot k$, do 24 gruntowych[cite: 3, 6];
    - 4 parcele za 900 / 2600 / 5500 monet + materiały (`land.js`)[cite: 3];
    - szklarnia za monety z 4 → 6 → 8 miejscami[cite: 3];
    - dom ma 4 poziomy z mnożnikiem prestiżu 1,0 → 2,2[cite: 3];
    - personalizacja: elewacja, dach, ganek, drzwi, okiennice, płot, dróżka[cite: 3];
    - rozbudowy z bonusami: `stall_slots`, `prestige`, `care_bonus`, `guest_appeal`, `price_boost`, `rare_interest` (`house.js`)[cite: 3].
  - **Rośliny i postęp:**
    - 64 gatunki w 4 rzadkościach (egzotyczne w szklarni, mityczne za Krople Rosy)[cite: 3];
    - fazy wzrostu, jakość plonu, podłoża i nawozy (`soils.js`), hybrydy, bukiety[cite: 3];
    - „Mądrość Ogrodniczki”: 100 stopni w 4 epokach[cite: 3];
    - 3 cele dnia z serią, 12 kamieni milowych, Dziennik (30 kartek)[cite: 3].
  - **Pogoda:**
    - Open-Meteo z serwerem cache i wyborem regionu[cite: 3];
    - susza od 29 °C, przymrozek od 0 °C, burza, zalanie (deszcz ≥ 2,5 mm/h) z darmowym odsączaniem (`crises.js`)[cite: 3];
    - szkodniki zawsze z zapowiedzią i darmową obroną (`threats.js`)[cite: 3];
    - po zbyt długim stresie roślina staje się „Uśpiona”[cite: 3];
    - tęcza po deszczu: rośliny dojrzeją piękniejsze o jeden stopień (`surprises.js`)[cite: 3].
  - **Pory roku:** tryb realny albo dynamiczny (14 dni)[cite: 3]. Mnożniki: ulubiona +30%, zima ×0,5 (`seasons.js`)[cite: 3].
  - **Minigry:** 6 minigier ASMR, w tym Przegoń ślimaki i Koło Szczęścia (`minigames.js`), oraz rebusy[cite: 3]. Kuchnia, piwniczka i przetwory[cite: 3].
  - **Zwierzęta:** kura, królik, owca, kot stróż, pszczoły, zapylacze, skrzat Kajtek[cite: 3].
  - **Monetyzacja:**
    - StoreKit 2 (7d/30d, serwer weryfikacji, offline'owe bilety uprawnień, 48 h łaski) + Google Play Billing[cite: 3, 6];
    - Krople Rosy jako waluta premium[cite: 3];
    - 10 placementów reklam z nagrodą (Mock, bez SDK), w tym `plant_rush`, oraz „Bez reklam”[cite: 3];
    - pakiety (`bundles.js`) i ochronki[cite: 3].
- **Otwarte decyzje właściciela:**
  - reklamy przerywnikowe (`interstitialPolicy.js`), które dokument projektowy zakazuje[cite: 3];
  - Koło Szczęścia: tylko darmowe czy także płatne (płatne działałoby jak lootbox – rekomendacja prawna w C7: wyłącznie darmowe / reklama z nagrodą)[cite: 3, 6].
- **Znane problemy wersji web (nie powtarzać):**
  1. Chaos wieloagentowy: ponad 100 gałęzi, PR powyżej #700, kilku agentów w tych samych plikach, zawyżane „100% gotowe”[cite: 3].
  2. Pliki-giganty (`finishPanels.js` ok. 94 KB, `ui.js` ok. 87 KB) i CSS z 13 nakładającymi się warstwami[cite: 3].
  3. Repo 4,7 GB bez Git LFS. Dopisywany `HANDOFF.md` i sprzeczne dokumenty[cite: 3].
  4. Rozrost funkcji przed testem z graczkami[cite: 3].
  5. Kilka zmian kierunku artystycznego[cite: 3].
  6. Za dużo narzędzi naraz[cite: 3].
- **Niewykonane:** test na fizycznym telefonie (Android / iPhone), test z graczkami, TestFlight / Google Play Internal Testing[cite: 3, 6].

### C3. Decyzje stylu (ostateczne)
- **Kierunek:** malowane sprite'y 2.5D według **Biblii stylu v1**: R01 jest wzorcem nadrzędnym, R04 określa świat (uwaga: referencje obejmują zbiór R01, R02, R04, R05, R06, R07 – numer R03 celowo nie występuje)[cite: 3, 6]. Złoty zestaw v1 (dom, drzewo, krzew, ławka) jest zatwierdzony[cite: 3].
- **Paleta:** 36 kolorów zmierzonych na referencjach (`palette.json`): kremowy papier, szałwiowa zieleń, ciepłe drewno, terakota[cite: 3]. Nagroda, woda i zamknięcie mają kolory złoty, błękitny i koralowy[cite: 3].
- **Rysunek:**
  - ciepła brązowa kreska (świat `#5b3a22`–`#6a4126`, 2–3 px @2x; zadanie Codexa podaje kontur `#5c3d2e`, więc ujednolić)[cite: 2, 3];
  - światło z lewej u góry[cite: 3];
  - 2 tony + delikatny gradient[cite: 3];
  - cień kontaktowy z alfą ≤ 0,28[cite: 3].
- **Rośliny są bohaterami:** większe i bujniejsze niż w naturze, **bez twarzy**[cite: 3, 5]. Kropelki też bez twarzy[cite: 3].
- **Postacie i zwierzęta:** wygląd z referencji[cite: 3]. Dziewczynka w ogrodniczkach (chibi ok. 1:2), Pani Halina jak na R01, Pan Jan, Basia, Zdzisław, Marek, piesek z czerwoną obrożą, królik, wiewiórka, ptaszki[cite: 2, 3, 4].
- **UI:** kremowe przez całą dobę, jedna rodzina ikon, krój Atkinson Hyperlegible Next do tekstu[cite: 3].

### C4. Istniejące assety (inwentaryzacja jest obowiązkowa)
- `art-source/REGISTRY.json` (repo): ok. **10,1 tys. wpisów assetów i ok. 300 referencji**[cite: 3, 6]. Prawie wszystkie mają bramkę artystyczną „pending”, 12 ma „fail”[cite: 3, 6].
- Główne katalogi:
  - `art-source/plants/` (ok. 4,6 tys. plików; 37 gatunków przeszło potok sprite25)[cite: 3, 6];
  - `public/assets/` (ok. 4,4 tys.: sprites, icons, ui, portraits, backgrounds, vfx, audio, journal, tiles, textures)[cite: 3];
  - `art-source/sprites/` (ok. 700)[cite: 3];
  - `art-source/icons/` (ok. 400)[cite: 3];
  - `art-source/house/` (dom L2 w 7 warstwach)[cite: 3];
  - `art-source/style/` (paleta)[cite: 3].
  - Plus `characters/`, `ground/`, `fences/`, `ui/`, `narrative/`, `audio-touch/`, `licenses/`[cite: 3].
- Referencje R01, R02, R04, R05, R06, R07: Halina i Kronika, Album i UI, świat i panele, wspomnienia/spacer/zwierzęta/warsztat, festyn/przepisy/garderoba, zadania/mapa/sąsiedzi/kolekcje[cite: 3].
- **Projekt Unity:** opisany w C6 (ok. 505 PNG w `Assets/ImportedEmber` i `Assets/Art`)[cite: 3, 6].
- Licencje i pochodzenie wielu plików są „unknown/pending”. Trzeba to rozliczyć przed wydaniem[cite: 3, 6].

### C5. Ograniczenia, narzędzia i proces
- **Narzędzia, które właściciel JUŻ ma (zamknięta lista, tylko na nich planujesz):**
  - 3× Grok Bot (jeden jako koordynator), SuperGrok (w tym Grok Build CLI)[cite: 3];
  - 2× Cursor Pro[cite: 3];
  - 4× Codex / ChatGPT / `kcode` CLI (w tym modele klasy 6.1 Sol / GPT-Codex z wyborem mocy obliczeniowej: niska / średnia / wysoka / maksymalna): 2 konta główne + 2 zapasowe na wyczerpanie limitu[cite: 3];
  - 4× Gemini (m.in. analiza wideo z nagrań gry; „Argon”, jeśli dostępny w koncie)[cite: 3];
  - Claude: zablokowany do piątku, potem dostępny[cite: 3];
  - Unity AI Assistant + generatory, **1000 kredytów** (14.10 saldo **997**; generatory w becie, wynik traktuj jako placeholder do poprawy)[cite: 1, 3, 4];
  - Figma[cite: 3];
  - darmowe narzędzia Google: Stitch, Antigravity, Jules[cite: 3];
  - darmowe pakiety Unity (Test Framework, Timeline, 2D Animation/Sprite/Tilemap, Recorder) i GameCI[cite: 3].
  - Wszystko inne (ElevenLabs, Suno, Tripo, Meshy, Mixamo, Cascadeur, płatne API) **poza planem**: tylko w „Sugestiach dodatkowych (opcjonalnych)”[cite: 1, 3]. Audio: istniejące mp3 + darmowe licencje CC0 + dźwięki z Unity AI[cite: 3].
  - Część narzędzi ma limity 5 h i tygodniowe[cite: 3].
- **Koordynator (Grok Bot):** maszyna Linux z buildami i testami Unity w batchmode, **bez GPU**, więc bez edytora GUI, a renderowanie i nagrania tam są niepewne[cite: 3]. Scala PR tylko po zielonym CI i akceptacji właściciela[cite: 3].
- **Właściciel:** lokalny edytor Unity **6000.6.5f1** (Windows, z GPU; tam działa Unity CLI/MCP z `--project-path` oraz `kcode` / Codex)[cite: 3, 5]. Robi częste, krótkie playtesty i podejmuje decyzje artystyczne[cite: 3]. Testuje natychmiastowo na Androidzie przez USB, a build i podpis iOS idą przez chmurę (Codemagic lub Unity Build Automation)[cite: 3, 6].
- **Zasady procesu (lekcje z wersji web):**
  - jedno repo jako źródło prawdy, Git LFS od pierwszego commita[cite: 3];
  - jedno zadanie = jedna gałąź = jeden PR, z mierzalnymi kryteriami ukończenia[cite: 3];
  - właściciel obszaru: nigdy dwóch agentów w tych samych plikach[cite: 3];
  - limit ok. 400–600 wierszy na plik C#[cite: 3];
  - „gotowe” znaczy CI zielone + dowód (zrzut, log, nagranie w `Docs/Evidence`) + akceptacja właściciela[cite: 3, 5];
  - krótki `STATE.md`, który się nadpisuje, i osobny `DECISIONS.md`[cite: 3];
  - **minimalny zestaw narzędzi na start**[cite: 3].

### C6. STAN FAKTYCZNY PROJEKTU UNITY (14.10.2026)
Źródło: odczyt projektu `ember-unity` na komputerze właściciela oraz `Docs/` (handoffy 13–14.10)[cite: 3, 4, 5]. Buduj na tym; nie przeprojektowuj tego, co działa[cite: 1, 3].
- **Silnik i repo:** Unity 6000.6.5f1[cite: 3, 4, 5]. Jedna scena główna `Assets/Scenes/MojOgrodekSprite.unity` (+ `_Recovery/0.unity`, do usunięcia po weryfikacji)[cite: 1, 3]. Gałąź `unity/port-2026-10-13` w prywatnym `ember-isles` (zmiany z 14.10 nie są wypchnięte)[cite: 3, 4, 5]. Zasady agentów: `AGENTS.md` = `UNITY_RULES.md` (zakaz ręcznej edycji YAML scen/klipów, instalatory w `AgentScripts/`, dowody w `Docs/Evidence`, izolowany profil QA pod `GardenSaveRepository.ValidationSavePathKey`, zachowanie SHA256 normalnego profilu)[cite: 3, 4, 5].
- **Pakiety:** `com.unity.ai.assistant`, `purchasing 5.4.4`, `test-framework`, `timeline`, `2D sprite/tilemap`[cite: 3].
- **Zaimplementowane systemy (72 pliki C#):** zegar uprawy UTC w krokach 5 s z historią pogody (`GardenCultivationClock`, `GardenCultivationRules`, schema 4, `lotsInitialized`, `VersionProbe`), jakość i stosy plonów (`GardenCropInventory`), katalog gatunków (52 wpisy, 6 na start; `GardenSpeciesCatalog`), sklep nasion (`GardenSeedShop`, w tym nowa ikona nasion rzodkiewki 256 px), bukiety i ich ekspozycja (`GardenBouquets`, `GardenBouquetDisplay`, naprawiony `ScrollRect`), zamówienia sąsiadów (`GardenNeighborOrders`), rozbudowa grządek (`GardenExpansion`), Mądrość/postęp (`GardenProgressionRules`, naprawione przycięcie tytułu i punktów), zapis z migracją i profilem QA (`GardenSaveRepository`), fabuła i kronika (`GardenStoryBook`, `GardenChronicle`, `GardenJournalView`), pracownia (`GardenWorkshopView`), HUD/nawigacja (4 wejścia, `GardenNavigation`, `GardenHudFocus`), kamera gestami, efekty podlewania, motyl, reakcje czynności, dźwięki (`GardenAudioFeedback`), mieszkańcy (`CozyResident`, `CozyProceduralAnimator`, `GardenResidentActivity`, `GardenZdzislawObservation`), głębia/układ świata[cite: 1, 3, 4, 5]. Plus ok. 15 skryptów `*Evidence` (QA w edytorze)[cite: 3]. Logika C# zgodna z JS: 1476 porównań; pracownia 390×844: 1293 PASS[cite: 3, 4, 5].
- **Narzędzia edytorowe:** `CozyAiAssetPipeline`, `CozyRigAndAnimationBuilder`, `SceneAutoFixer`, `ProjectAuditorWindow`, `EmberLibraryWindow`, `GardenSpriteAtlasPrebuild`, `CozyAssetPostprocessor`, `CozyReferencePlayerInstaller`, `ImproveMainResidents`, `GardenCatalogCareMigration`; obserwator `AgentScripts/GardenLiveObserver.cs` (odczyt Animatorów/UI do 4×/s)[cite: 3, 4].
- **Animacje:** 27 `.anim`, 11 controllerów: Basia (idle, powitanie, układanie bukietu `Basia_ArrangeBouquet_SingleOutlineCandidate.anim` – 144/152 klatki PASS), Zdzisław (idle, powitanie, obserwacja motyla L/P z cooldownem 36 s – 49/49 PASS), Halina NPC (idle, powitanie, chód, podlewanie), motyl (lot, zawis), `TouchWatering`[cite: 1, 3, 4, 5]. Shadery: `PaintedPlant`, `QuietGround`, `GardenActionMotes`[cite: 3]. Atlas V2: 40 sprite'ów UI/NPC (kwiaty i podłoże z lokalnymi UV poza atlasem)[cite: 3, 5].
- **Assety:** ok. 505 PNG (498 w `Assets/ImportedEmber`: rośliny w 6 fazach `seed/sprout/growing/bud/ready/weak`, ikony, UI, `Animals/`, `BouquetWorldParts/`; 7 w `Assets/Art`), 4 mp3 (`harvest`, `plant`, `unlock`, `water`), prefaby `Imported/` i `UI/`[cite: 1, 3, 6]. Ogród: 6 rabat, 36 zaakceptowanych kwiatów (bezwzględnie zachować obraz, skalę, rozmieszczenie)[cite: 3, 4, 5].
- **Postacie:** Basia, Zdzisław (mieszkańcy), Pani Halina (mentorka NPC, niesterowana), motyl; zwierzęta w `Animals/` (niski priorytet)[cite: 3, 4, 5]. Graczka w ogrodniczkach, Pan Jan, Marek: obecność w Unity do weryfikacji i wdrożenia[cite: 3, 6].
- **Build:** Android ARM64 APK 0.1.0 (13.10) zbudowany, nietestowany na telefonie[cite: 3, 4, 5]. iOS: brak[cite: 3].
- **Unity AI:** 14.10 saldo 1000 → **997** (ikona rzodkiewki z GPT Image 1.5 pobrała 3 kredyty)[cite: 1, 3, 4, 6]. Kling V3 I2V Standard zablokował Basię jako postać chronioną prawem autorskim, więc **generatory animacji postaci są niepewne**; animacje postaci rób wyłącznie natywnie w Unity (rig 2D Animation / proceduralnie)[cite: 1, 3, 4, 6].
- **Znane problemy:** gesty mieszkańców poniżej jakości mobilnej (powrót ręki Basi, różnica obrysu starej i nowej ręki); za mało pełnych czynności (przygotowanie → kontakt → praca → powrót), brak mrugania i mimiki; skala/obrys/rozdzielczość postaci vs otoczenie; za dużo stałego UI; brakujące ikony do ujednolicenia; małe kontrolki pracowni niesprawdzone na telefonie; pełny PASS 540×960 po ostatnich poprawkach niepotwierdzony[cite: 1, 3, 4, 5].
- **Następne kroki z handoffu:** powrót ręki Basi → nowa pełna czynność mieszkańca z istniejących części + wdrożenie pełnego ruchu Dziewczynki w ogrodniczkach → kadr ogrodu → wspólna referencja ikon → dekoracje → dalsze systemy źródłowe[cite: 3, 4].

## (h) Obecnie trwające prace i obowiązkowe obszary jakości
Uwzględnij jako trwający strumień pracy o wysokim priorytecie[cite: 3]:
- 100% wierności obrazkom referencyjnym (postacie chibi, paleta, ujednolicony kontur `#5b3a22`–`#6a4126` / `#5c3d2e`, rzut 3/4) i pipeline wycinania/generowania brakujących assetów z referencji (rośliny i kropelki wody **bez buziek**)[cite: 2, 3, 6],
- poprawna skala (z bezwzględną ochroną 6 oryginalnych rabat, 36 kwiatów i stołu Basi), Y-sorting (`CustomAxis (0,1,0)`, `Pivot = Bottom`), warstwy stacji (`SortingGroup`), cienie kontaktowe (`BlobShadow`), maskowanie styków z ziemią[cite: 2, 3, 5, 6],
- „żywy” ruch w stylu *Cats & Soup*: `Hop & Waddle`, `Squash & Stretch`, `Idle Breathing`, mruganie, pełne animacje chodzenia, schylania się i zbierania plonów przez Dziewczynkę w ogrodniczkach oraz pracy mieszkańców, kołysanie roślin[cite: 2, 3, 4],
- VFX (woda bez buziek, kurz spod stóp, ambient) i bąbelki interakcji (`WorldBubbleUI`), udźwiękowienie cozy/ASMR[cite: 2, 3],
- kompaktowy HUD i okna modalne zgodne z referencjami (Sklep, Urządź, Garderoba, Przepisy, Warsztat, Staw, Las/Mapa, Kronika, Sąsiedzi, Kolekcje/Album, Ustawienia)[cite: 2, 3, 6],
- rozbudowa narzędzi edytorowych w `Assets/Editor/` (menu „Ogrodek AI”) zamiast ręcznego klikania[cite: 2, 3],
- rozsądne wydawanie 997 kredytów Unity AI (grafika i dźwięk po inwentaryzacji, nie kod i nie animacje postaci)[cite: 1, 3, 4].

---

### C7. KRYTYCZNE UZUPEŁNIENIA ARCHITEKTONICZNE, PROJEKTOWE I WYDAWNICZE (OBOWIĄZKOWE WYNIKI AUDYTU)

1. **Rozstrzygnięcie kolizji między `AGENTS.md` a stanem faktycznym projektu Unity (C6):**
   - Sześć oryginalnych rabat i 36 zaakceptowanych kwiatów na scenie `MojOgrodekSprite.unity` oraz stół bukietowy Basi są nienaruszalne; narzędzie `SceneAutoFixer.cs` nie może modyfikować ich skali ani pozycji[cite: 3, 4, 5, 6].
   - Skrypty `ProjectAuditorWindow`, `SceneAutoFixer`, `CozyRigAndAnimationBuilder`, `CozyAssetPostprocessor` i `CozyProceduralAnimator` już istnieją wśród 72 plików C# w projekcie — w rozdziałach 15 i 26 zaplanuj ich rozbudowę i audyt, a nie pisanie od zera pod nowymi nazwami[cite: 3, 6].
   - Ponieważ raport z 14.10 wskazuje na zbyt dużą powierzchnię zajętą przez stałe UI, w Rozdziale 9 zaprojektuj kompromis między obecnym minimalistycznym HUD-em (4 wejścia) a docelowym układem z referencji (np. zwijany/kompaktowy pasek dolny w strefie kciuka i kompaktowe kapsuły górne odsłaniające dach domu)[cite: 4, 6].

2. **Ergonomia dotyku dla kobiet 30–65+ połączona z żywym ruchem postaci (do Rozdziałów 2, 4, 9 i 12):**
   - Graczka wydaje polecenia wygodnym dotykiem obiektów na ekranie (stuknięcie rabatki lub gest „przytrzymaj i przeciągnij palcem po grządkach” — `Swipe-to-Water` / `Swipe-to-Harvest` odblokowywany powyżej 6 rabat, eliminujący konieczność 24-krotnego stukania w ekran przez osoby 60+), bez męczącego sterowania wirtualnym dżojstikiem[cite: 6].
   - Zdefiniuj strefy zasięgu kciuka (`Thumb Zones` – dolne 35% ekranu w orientacji pionowej) oraz próg rozróżniania przesuwania kamery od kliknięcia rabatki (`Pan vs. Tap threshold`, np. 12 dp)[cite: 6].

3. **Domknięcie pętli Endgame po 90. dniu i bezpieczniki pogody (do Rozdziałów 2, 3, 5 i 7):**
   - Zaprojektuj nieskończone ujścia dla nadmiaru monet (`Endgame Sinks`) po wykupieniu wszystkich 24 rabat, 4 parceli i 4 poziomów domu (np. Poziomy Mistrzostwa każdego z 64 gatunków w Zielniku – Srebrny/Złoty/Diamentowy, cykliczne renowacje Rynku i wsi, nieskończone stopnie nagród w wystawach)[cite: 6].
   - Wyjaśnij w Rozdziałach 5 i 9, jak 24 rabaty, szklarnia, dom L4, warsztat, staw i dekoracje mieszczą się w kadrze pionowym bez mikroskopijnej skali obiektów poprzez podział na przesuwane strefy i parcele ogrodu[cite: 6].
   - Zaprojektuj deterministyczny kalendarz pogody zastępczej (`Fallback Klimatyczny` dla Europy Środkowej, gdy graczka nie wyrazi zgody na GPS, gra działa offline lub serwer Open-Meteo nie odpowiada w ciągu 2500 ms) oraz wprowadź bezpiecznik pogodowy (`Cozy Weather Dampener`) ograniczający aktywne kryzysy (zalanie, przymrozek, suszę) do maksymalnie jednego zdarzenia na 48–72 godziny czasu rzeczywistego[cite: 6].

4. **Inżynieria mobilna Unity 6000.6.5f1 (do Rozdziałów 9, 15, 17 i 19):**
   - Zaprojektuj obsługę `OnApplicationPause(true)` i `OnApplicationFocus(false)` z natychmiastowym atomowym zapisem stanu (zapis do pliku `.tmp` + weryfikacja SHA256 + podmiana)[cite: 6].
   - Ponieważ `GardenCultivationClock` liczy czas w krokach co 5 s UTC, zaprojektuj algorytm szybkiego przeliczania dłuższej nieobecności (`Analytical / Chunked Catch-up` dla nieobecności powyżej 15 minut), aby po 24 godzinach przerwy gra nie wykonywała synchronicznie 17 280 pętli w wątku głównym przy starcie (ochrona przed błędem ANR na Androidzie i iOS Watchdog `0x8badf00d`)[cite: 6].
   - Zdefiniuj dynamiczne zarządzanie `Application.targetFrameRate` (60 FPS w trakcie dotyku i przewijania UI, automatyczny spadek do 30 FPS po 5 s bezczynności dla oszczędzania baterii i ograniczenia nagrzewania telefonu)[cite: 6].
   - Uwzględnij obsługę `Screen.safeArea` (Notch, Dynamic Island, zaokrąglone rogi, pasek gestów Androida Edge-to-Edge) oraz różnych proporcji ekranu (od 21:9 po iPad 4:3)[cite: 6].
   - W Rozdziale 19 rozstrzygnij problem wydajnościowy kwiatów i podłoża pozostających poza Atlas V2 (zgodność shaderów `PaintedPlant` i `QuietGround` z SRP Batcher w URP 2D, kompresja ASTC, strategia atlasowania 64 gatunków w 6 fazach wzrostu)[cite: 6].
   - W Rozdziale 17 uwzględnij lekki zapis w chmurze oparty na cichym logowaniu natywnym (`Sign in with Apple` / `Game Center` na iOS oraz `Google Play Games Services` na Androidzie) umożliwiający odzyskanie ogrodu i zakupów przy zmianie telefonu[cite: 6].

5. **Wymogi certyfikacyjne App Store i Google Play, Backend i AI (do Rozdziałów 9, 11, 15, 20, 21 i 23):**
   - Ponieważ pierwszy działający build z 13.10 to Android ARM64 APK 0.1.0, uwzględnij pełną integrację `Google Play Billing Library` obok `StoreKit 2` (wspólny interfejs C# na bazie `com.unity.purchasing`)[cite: 3, 5, 6].
   - W oknie Sklepu i Ustawień uwzględnij obowiązkowy przycisk **„Przywróć zakupy”** (`Restore Purchases`, wymóg Apple Guideline 3.1.1), dwuetapowy mechanizm **„Usuń konto i dane”** (`Account Deletion`, wymóg Apple Guideline 5.1.1(v) i RODO), linki do Polityki Prywatności i Regulaminu, formularz zgód reklamowych RODO (**CMP / Google UMP**) przed inicjalizacją reklam, ekran wyjaśniający przed **ATT** na iOS oraz przycisk **„Zgłoś problem / Kopiuj ID wsparcia”** dla obsługi klienta[cite: 6].
   - Dla Koła Szczęścia wyklucz płatne losowania za prawdziwe pieniądze (wyłącznie darmowe kręcenie dzienne + opcjonalne kręcenie za reklamę z jawnym wyświetleniem procentowych szans trafienia – `Odds Disclosure`)[cite: 6].
   - Zaprojektuj bezobsługową architekturę serwerową (`Zero-Maintenance Serverless`, np. Cloudflare Workers + KV / CDN / Unity Gaming Services) dla cache'u Open-Meteo, weryfikacji paragonów IAP i zdalnej konfiguracji (`Remote Config`)[cite: 6].
   - W Rozdziałach 11 i 23 uwzględnij wymogi sklepów z lat 2025–2026 dotyczące prowadzenia rejestru pochodzenia zasobów wygenerowanych przez AI w edytorze (`Pre-generated AI Asset Provenance Manifest`), potwierdź całkowity brak generowania treści AI w czasie rzeczywistym na telefonie graczki (brak `Runtime Generative AI`) oraz zaplanuj audyt czystości licencyjnej wszystkich 505 plików PNG w Unity w nawiązaniu do blokady postaci Basi przez filtr praw autorskich w Kling V3[cite: 4, 6].

---

### C8. SZCZEGÓŁOWE WYTYCZNE WŁAŚCICIELA: RUCH DZIEWCZYNKI (CATS & SOUP), ODBLOKOWYWANE MIEJSCA ORAZ MIKRO-ALOKACJA MODELI I MOCY OBLICZENIOWEJ (OBOWIĄZKOWE)

1. **Pełny ruch i animacje Dziewczynki w ogrodniczkach w stylu *Cats & Soup* (do Rozdziałów 4, 6, 12 i 15):**
   - Dziewczynka w ogrodniczkach NIE może być statyczną kukiełką stojącą w jednym miejscu! Zaprojektuj dla niej pełny, żywy system ruchu i pracy po ogrodzie dokładnie w duchu *Cats & Soup*:
     * Gdy graczka dotknie rabatki (lub przeciągnie palcem po grządkach), a także w ramach autonomicznego życia w ogrodzie, Dziewczynka **fizycznie chodzi i podbiega sprężystym krokiem (`Hop & Waddle` + `Squash & Stretch` + cień `BlobShadow`)** po ścieżkach między rabatkami, studnią, stołem bukietowym, domem i grządkami[cite: 2, 3].
     * Po podejściu do rabatki wykonuje pełną, wielofazową animację pracy: **schyla się nad rośliną** (wyraźne pochylenie tułowia i głowy w dół, ugięcie kolan, wyciągnięcie dłoni z kontaktem z kwiatem/warzywem), **zbiera plony** do koszyka/plecaka (`Harvest_PullAndGather`), **podlewa konewką** (`Watering_PourLoop`), **sadzi nasiona** (`Planting_SowSeeds`), **wyrywa chwasty / pielęgnuje podłoże**, a po skończeniu prostuje się ze sprężystym `Overshoot`, ociera czoło z uśmiechem i odnosi plony do kosza lub stołu!
     * Rozpisz dla niej w Rozdziale 4 i 12 kompletną maszynę stanów (`PlayerGardenAgent` + `CozyProceduralAnimator` + rig kości `2D Animation`), dokładne czasy trwania w milisekundach (ms) dla każdej fazy (anticipation → schylenie się → kontakt dłoni → zbiór/praca → wyprost/powrót), podział na warstwy sprajtów (głowa, mrugające oczy, tułów, ramię przednie/tylne, przedramię z dłonią, nogi, plecak, koszyk, warstwy ubrań z Garderoby) oraz bezkolizyjną współpracę na scenie z Basią, Zdzisławem, Panią Haliną i Panem Janem.

2. **Zaprojektowanie i rozbudowa miejsc do odblokowania pasujących do gry (do Rozdziałów 2, 3, 5, 7 i 11):**
   - Oprócz istniejących punktów z `villageMap.js` (Ogród, Zielnik, Hala wystaw, Domy sąsiadów, Studnia, Stragan, Rynek), `places.js` oraz Stawu, Tajemniczego Lasu, Kuchni i Warsztatu[cite: 3], **zaprojektuj od podstaw i wpleć w progresję gry nowe, idealnie pasujące do klimatu „Mój Ogródek” miejsca do odblokowania** (zarówno na rozszerzanych parcelach wokół ogrodu, jak i na mapie wsi oraz wypraw).
   - Uwzględnij i szczegółowo rozpisz m.in. takie miejsca jak:
     * **Pasieka i Kwietna Łąka Zapylaczy** (produkcja miodu do Kuchni, wosku do Warsztatu i przyspieszenie zapylania hybryd);
     * **Szklana Oranżeria i Motylarnia** (rozszerzenie szklarni dla rzadkich gatunków egzotycznych i kolekcji motyli obserwowanych przez Zdzisława);
     * **Herbaciarnia / Altana Degustacyjna w Ogrodzie** (miejsce spotkań z sąsiadami i koneserami, parzenie naparów z ziół i płatków kwiatów dających bonusy uważności);
     * **Stary Młyn Wodny nad Strumieniem / Przystań nad Stawem** (przetwarzanie zbóż/ziaren, rozbudowa łowienia ryb i budowa karmników);
     * **Wzgórze Wiatrakowe / Punkt Obserwacji Pogody** (miejsce powiązane z systemem prawdziwej pogody Open-Meteo, łapaniem Kropli Rosy podczas tęczy i przewidywaniem przymrozków/deszczu);
     * **Leśna Polana Ziół i Grzybów / Siedlisko Skrzata Kajtka** (głębsza strefa Tajemniczego Lasu z sezonowymi zbiorami).
   - Dla każdego miejsca podaj: warunek odblokowania (stopień Mądrości, rozdział historii Haliny, koszt w monetach i materiałach), jak wizualnie odsłania się na mapie (rozproszenie mgły / remont z animacją), co dokładnie robi tam graczka i Dziewczynka w ogrodniczkach, jakie daje nagrody i jakich assetów wymaga.

3. **Mikro-alokacja konkretnych modeli AI, interfejsów CLI i poziomów mocy obliczeniowej (do Rozdziałów 15, 25 i 26):**
   - Musisz zaplanować pracę narzędzi z listy C5 do najmniejszego szczegółu operacyjnego — wskazując **konkretny model, sposób wywołania (CLI / IDE) oraz poziom mocy obliczeniowej / rozumowania (`niska` / `średnia` / `wysoka` / `maksymalna`)** dla każdego typu aktywności i każdego zadania w Rozdziale 26!
   - Stosuj precyzyjną matrycę alokacji mocy (i rozwiń ją w Rozdziale 25):
     * **`6.1 Sol przez kcode` (lub `Codex CLI`) na mocy ŚREDNIEJ (`effort: medium`):** deterministyczny port modułów z JS do C#, pisanie standardowych klas `ScriptableObject`, migracje katalogów, podpinanie okien UI, pisanie testów jednostkowych EditMode, generowanie skryptów instalacyjnych w `AgentScripts/` — oszczędza limity 5-godzinne przy zachowaniu wysokiej precyzji kodu.
     * **`6.1 Sol przez kcode` (lub `Codex CLI`) na mocy WYSOKIEJ / MAKSYMALNEJ (`effort: high / max`):** trudna architektura wielowątkowa/przedziałowa (`GardenCultivationClock` chunked catch-up), matematyka animacji proceduralnych i rigów (`CozyProceduralAnimator`, schylanie się i inverse kinematics Dziewczynki), optymalizacja shaderów URP 2D (`PaintedPlant`, `QuietGround` pod SRP Batcher), integracja płatności (`StoreKit 2` + `Google Play Billing`) oraz głęboki audyt bezpieczeństwa zapisu `GardenSaveRepository`.
     * **`Cursor Pro` (2 konta, tryb lokalny z podglądem Edytora Unity):** szybkie iteracje wizualne na scenie `MojOgrodekSprite.unity`, dostrajanie wartości `RectTransform`, `SafeArea`, `SortingGroup` i krzywych animacji `.anim` na żywo z użyciem `GardenLiveObserver.cs`.
     * **`Claude` (dostępny od piątku, moc wysoka):** niezależne Code Review Pull Requestów pisanych przez modele `6.1 Sol / Codex`, pisanie i polerowanie polskich dialogów postaci (Pani Halina, Pan Jan, Basia, Zdzisław) z zachowaniem naturalnej polszczyzny dla grupy 30–65+ oraz weryfikacja spójności GDD.
     * **`Grok Bot` (Koordynator bez GPU + 2 boty wykonawcze) oraz `SuperGrok / Grok Build CLI`:** orkiestracja gałęzi Git/LFS, automatyczne odpalanie testów batchmode i `garden-sim.mjs` (1476 golden traces), masowa inwentaryzacja 10 100 wpisów w `REGISTRY.json` i audyt licencji.
     * **`Gemini` (4 konta, w tym analiza multimodalna wideo/obrazu):** analiza nagrań z `GardenLiveObserver` i klatek 390×844 / 540×960 pod kątem błędów obrysu ręki Basi, płynności schylania się Dziewczynki, kontrastu UI i zgodności z `palette.json` oraz referencjami `R01–R07`.
     * **`Unity AI Assistant` (budżet 997 kredytów):** wyłącznie generowanie potwierdzonych braków 2D (`GPT Image 1.5` ze Style Reference z `R01–R07`) oraz efektów dźwiękowych ASMR (`Unity Sound Generator`).

---

## D. Wymagany spis treści dokumentu (każdy rozdział obowiązkowy)

1. **Wizja i filary:** pitch w 3 zdaniach, 4–6 filarów, „czym nie jesteśmy”, grupa docelowa (kobiety 30–65+) i jej potrzeby, porównanie z Cats & Soup, Cozy Grove, Hay Day i Township (czego się uczymy)[cite: 3].
2. **Pętla gry i wszystkie systemy z dokładną logiką.** Dla każdego systemu: cel dla graczki, reguły, wzory, stany, liczby, interakcje z innymi systemami i źródło w repo (moduł JS / klasa C#) albo [PROPOZYCJA ASTRY][cite: 3]. Obejmij:
   - model sterowania (wygodny dotyk + gest przeciągania `Swipe-to-Water/Harvest` połączony z fizycznym podchodzeniem, schylaniem się i pracą Dziewczynki w ogrodniczkach)[cite: 6];
   - rośliny (6 faz, wzrost, woda, jakość, podłoża, nawozy, hybrydy)[cite: 3];
   - grządki i miejsce, dom (oraz pętla Endgame D90+ i nieskończone ujścia monet)[cite: 3, 6];
   - ekonomię (waluty, źródła i ujścia)[cite: 3];
   - stragan, targ, bazar, wystawy, festyn[cite: 3];
   - zamówienia i prośby sąsiadów[cite: 3];
   - poziomy i odblokowania[cite: 3];
   - pogodę (z `Fallbackiem Klimatycznym` i bezpiecznikiem `Cozy Weather Dampener`), kryzysy, szkodniki, tęczę, pory roku[cite: 3, 6];
   - zwierzęta i kompanów[cite: 3];
   - kuchnię i przepisy, warsztat i rzemiosło, łowienie i staw, las oraz nowe odblokowywane miejsca z C8[cite: 3];
   - kolekcje i album, garderobę, tryb „Urządź”[cite: 3];
   - cele dnia, Dziennik, Kronikę, powiadomienia[cite: 3];
   - czas offline (z algorytmem `Chunked Catch-up`) i tryb urlopowy[cite: 3, 6].
3. **Ekonomia w tabelach:**
   - pełna tabela 64 roślin: gatunek, rzadkość, poziom odblokowania, koszt nasion, czas wzrostu, plon, cena, ulubiona pora i pogoda, wrażliwości[cite: 3, 6];
   - krzywe kosztów slotów, ziemi, domu i nowych lokacji z C8[cite: 3];
   - krzywa poziomów Mądrości (1–100) oraz Poziomów Mistrzostwa Gatunków (Endgame)[cite: 3, 6];
   - przepływy walut na dzień 1, 3, 7, 14, 30 i 90+[cite: 3, 6];
   - symulacja przykładowej graczki (10 min dziennie / 30 min dziennie / płacąca)[cite: 3].
4. **Postacie:** graczka (Dziewczynka w ogrodniczkach – z pełnym opisem jej ruchu, chodzenia, schylania się i pracy w ogrodzie), Pani Halina, Pan Jan, Basia, Zdzisław, Marek, pozostali sąsiedzi, goście spoza miasteczka, zwierzęta i kompani (piesek, kot, królik, wiewiórka, ptaszki, kura, owca, pszczoły, motyl, skrzat Kajtek)[cite: 3, 4]. Dla każdej postaci:
   - wygląd zgodny z referencjami


Najnowsz akutalizacja - nie mamy sterować postacią, nie ma być w ogole postaci którą streujemy. Referencje stylistyczne i wygladwoe znajdują się w folderze referencje wizualne. Jesli chodzi o animacje, i ich jakosc cats & soup, jest tutaj kandydatem. Jest folder Ikony i assety do użycia, ktore musimy wykorzystać, zamaist tworzyć nowych. Mozna tez je zanimować jesli bedzi taka potrzeba i jest plik przydatne z repo - czyli z repo na githubie ember isles co bedziemy musieli wziac stamtąd.

Musisz polaczyc te prompty i wersje gry i znalezc wspolną przestrzen i wszystko rozplanować. Najwanziejsze - to co jest gotowe i mozna uzyc i jest jakoscioweto uzywamy, nie potrzebujemy tworzyc nowych rzeczy jesli nei sa potrzebne. Skupiamy sie na animacjach, logice, animacjach wszystkiego, aby to dobrze wygladalo i dobrze sie gralo. Rozplanuj wszystko i przygotuj to co zostalo opisane. Czyli full instrukcje, co trzeba robic, kto co robi i jak to robi. Uzywamy narzedzi ktore mamy. Musisz je dokladnie przyporządkować


Aktualna gra w Unity, ta otwarta teraz w edytorze, nad którą pracuje Codex, jest w folderze C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity.

Pozostałe miejsca na Twoim komputerze:

Stara wersja webowa (repo Ember Isles): C:\Users\kretowicz_k\Desktop\gra\ember-isles, a pełniejsza kopia, z której brałem grafiki i historię gałęzi, jest w C:\Users\kretowicz_k\.gemini\antigravity\scratch\ember-isles.
Paczka z projektem Unity i referencje: C:\Users\kretowicz_k\Desktop\ogrod (MojOgrodek_Unity_Aktualny.zip

