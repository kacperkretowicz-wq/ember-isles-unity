# HANDOFF dla następnego Grok Bota — Ember Isles / „Mój Ogródek” (Unity)

> Stan na **15.10.2026 ok. 15:25 (Europe/Warsaw)** (aktualizacja: architektura mapy v3 zatwierdzona 15:12). Przygotował: Grok Bot (koordynator), któremu kończy się limit.
> Przeczytaj CAŁY plik przed pierwszą akcją. Potem: `Docs/STAN_PROJEKTU.md` (repo) i `/workspace/plan/USTALENIA_KOORDYNACJI.md` + `/workspace/plan/ocena-15-10.md` (box).
> **W tym pliku NIE MA żadnych haseł, tokenów ani kluczy.** Są tylko nazwy zmiennych, ścieżki plików i sposób użycia. Nigdy nie wypisuj ich wartości (echo/cat/Get-Content/log/raport).

## ⭐ ZATWIERDZONA ARCHITEKTURA MAPY v3 (właściciel, 15.10.2026 15:12)

Cytat właściciela: „w końcu układ jest git, brawo”. **To jest nadrzędny wzorzec układu mapy, działki i kamery.** Pierwsze zadanie nowego bota to **przebudowa T52 (#12) według v3**.

**Pliki (te same w trzech miejscach):**
- repo: `Docs/Plan/Architektura_mapy_v3/`. Zacznij od `README.md`, potem `skala-v3.md`, `architektura-mapy-v3.png`, `makieta-v3-start.png`, `makieta-v3-mapa-oddalona.png`, `szkic-wlasciciela-14-47.jpg`, `grzadki-ok-dom-za-maly.png`, `wzor-wlasciciela-13-07.jpg`;
- PC BOK-016: `C:\Users\kretowicz_k\Desktop\Mój ogródek\Architektura_mapy_v3\`;
- box: `/workspace/review/architektura/v3/` (do tego `src/` ze skryptami geometrii `layout_v3.py`, `v3mock.py`, `v3plan.py`, `ref/` z inspiracjami Gemini 01–10 oraz `hayday/`). Wzór z 13:07 leży w `/workspace/review/architektura/v2/wzor-wlasciciela-13-07.jpg`.
- Wpięte w plan: `Docs/Plan/WZORCE_INDEX.md` (MAPA-v3, najwyższa nadrzędność dla układu), karty **T52** i **T21** w sekcji „Wzorce (obowiązkowe)”. Przy sprzeczności z OWN/07 co do układu obowiązuje v3.

**Koncepcja:**
- Duża mapa przesuwana palcem. W środku ogrodzona działka z większym domem i 6 grządkami. Dookoła dużo miejsca na rozwój, a długie, kręte ścieżki prowadzą od 4 bram do miejsc do odblokowania. Na obrzeżach lasy i mgła odsłaniane z postępem.
- Przybliżenie pokazuje tylko działkę, oddalenie całą mapę.
- **Hay Day = układ i skala. Styl i kolory = nasze referencje. Animacje jak w Cats & Soup.**
- Bez przypadkowych obiektów (studnia, latarnie, luźne kamyki i krzaki usunięte z działki). Bez psa i zwierząt (T31), bez postaci gracza, bez buziek.
- Propozycje spoza planu są oznaczone: geometria ścieżek, miejsca bloków B/C/D, straganu i szklarni, przeszkody na parcelach.

**Liczby:**
- **Dom:** 4×4 kratki, ok. 400 px przy zoomie 1,0, czyli **~1,74×** dotychczasowego (≈ 2,2 szer. rabaty), wysokość ≈ 2,6× postaci.
- **Grządki:** **6 pustych, 2×2 kratki, w siatce 2×3 jak makieta v1**. W 1.0 maks. 24 (4 bloki 3×2), +16 po premierze.
- **Działka 1:** **20×20 kratek**, ok. 60% wolne pod Urządź.
- **Zoom:** **1,0** start i praca, **1,4** maks. przybliżenie, **0,25** Całość (cała mapa 48×136 j.). **Przy zoomie ≥ 0,45 kamera trzyma się działki** (margines 2 kratek). Przejazd do miejsca trwa 350 ms, mgła ok. 600 ms.
- **4 bramy:**
  - NE: Okolica (T27) przez Łąkę sąsiadki (parcela 2: 900 / poziom 8);
  - NW: Zagajnik (parcela 4: 5500 / poziom 19), dalej Wzgórze Wiatrakowe;
  - SE: łowisko (T45), Pole przy strumieniu (parcela 3: 2600 / poziom 13), Przystań, Stary Młyn;
  - SW: Las, potem Leśna Polana;
  - w działce: szklarnia L1 (420 / poziom 5) i pary grządek 2–9 za 40…360.

**Odrzucone (dla kontekstu):**
- **v1** (`/workspace/review/architektura/*.png`, 13:00): prostokątny plan, za mała mapa, za mały dom, przypadkowe obiekty. Właściciel: „tragedia, jakby nie rozumiał”.
- **v2** (`/workspace/review/architektura/v2/`, 13:20): wielka mapa według wzoru 13:07, ale z własnym rozkładem stref zamiast koncepcji właściciela. Właściciel: „nie zgadzam się na ten plan”, po czym narysował szkic 14:47.

**Pierwszy krok nowego bota = przebudowa T52 (#12) według v3:**
1. Napisz zlecenie dla Codexa: Editor, `start-codex.ps1 -Visual`, effort xhigh, jeden operator Editora.
2. Najpierw merge `origin/main` do `codex/t52-uklad-ogrodu` (`PrepareForExternalChange`/`Restore`).
3. Kadr startowy według `makieta-v3-start.png`. Granice działki i 4 bramy według planu.
4. LayoutValidator rozszerzony o liczby v3: dom 4×4, siatka 2×3, działka 20×20, kamera ≥ 0,45.
5. Dowody: `after.png`, `after-empty.png`, compare z makietą v3.
6. Gemini ≥ 8/10, potem pokaż właścicielowi.

Pełną kamerę i zoom robi T21 według planu. W T52 wystarczy kadr 1,0 i granice działki. Rozszerzenie zakresu T52 o kamerę to decyzja do potwierdzenia.

---

## 1. Właściciel i sposób pracy

- **Kto:** kuballo 12 (GitHub `kacperkretowicz-wq`, konto Windows `kretowicz_k` na PC BOK-016). Pisze **po polsku**, krótko, często bez polskich znaków i z literówkami. Odpowiadaj po polsku, krótko i konkretnie.
- **Gra:** przytulna mobilna gra ogrodnicza 2D „Mój Ogródek / Ember Isles”, port gry three.js do Unity 2D (Unity 6000.6.5f1). Cel: jakość premierowa na iOS. Grupa docelowa: kobiety 30–65+.
- **Czego nie lubi:**
  - długich wywodów i pytań o drobiazgi;
  - kopiowania referencji 1:1 i „randomowych” obiektów bez sensu (ławka przed grządkami, płot na drzewie);
  - pracy, która „nie rozumie” koncepcji (prostokątne szkice zamiast przemyślanego planu);
  - okien Unity wyskakujących na ekran jego PC;
  - braku alertu, gdy coś padnie (incydent 15.10 08:28–09:10: PC offline, koordynator nie zgłosił).
- **Ty (koordynator) decydujesz sam:** drobne sprawy techniczne, kolejność w ramach planu, przydział modeli, merge niewizualnych PR po zielonym CI, poprawki dokumentacji.
- **Decyduje właściciel:** wygląd, rozgrywka, pieniądze/koszty, zakres. Wszystkie zmiany wizualne (sceny, układ) scalasz **dopiero po jego akceptacji**.
- **Lista tak/nie:** codziennie **19:30** (otwarte propozycje [P] z `01_DECYZJE_I_AKTUALIZACJE.md` + rzeczy wizualne do akceptacji). Uwaga: stary wpis w USTALENIA mówi 9:10/17:10, ale **obowiązuje 19:30**.
- **Alerty natychmiast, także w nocy:** PC offline, zawieszony model, czerwone CI, zła baza gałęzi, wyczerpany limit bez zastępstwa, okno/dialog Unity, brak miejsca na dysku.
- **Praca ciągła, także w nocy.** Health check co 30 min. Gdy model trafi na limit, od razu przekaż jego pracę następnemu (karta, gałąź, co zrobione, co dalej).
- **Na PC właściciela:** żadnych okien na pierwszym planie, **tylko jeden model naraz w Unity Editorze**, nie automatyzujesz UAC ani okien bezpieczeństwa Windows, nie zmieniasz ustawień systemowych, pracujesz tylko w folderach projektu i robisz kopię przed zmianą. Niczego nie wysyłasz w imieniu właściciela.
- **Zgody:** właściciel ustawił „zawsze zezwalaj na wykonywanie na komputerze” i wyłączył auto-review, czyli dał ogólną zgodę na autonomiczną pracę agentów w projekcie. Sekrety podaje się tylko przez bezpieczne wejście albo `gh secret set`.
- **Modele (decyzja 15.10 10:18):**
  - **Codex:** `gpt-6.1-sol`, moc ustawiana per zadanie: `xhigh`/`high` dla kart Edytora i scen oraz złożonego kodu, `medium` dla prostych poprawek i docs.
  - **Grok Build CLI:** `grok-4.7` (backend raportuje `grok-4.7-build`), `xhigh`, okno 500k.
  - **Cursor:** `cursor-agent` na modelu `auto`.
  - **Gemini:** `gemini-3.8-flash` do oceny zrzutów. Fallback `gemini-3-flash-preview` tylko w ostateczności i zawsze logowany.

## 2. Według czego działamy

- **Plan = hierarchia najważniejsza:** `Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`, karty T00–T53 (54 karty). Robimy je ŚCIŚLE w kolejności z pliku.
  - Kolejność początku: T00, T01, T02, T03, T04, T05, T06, **T52, T53**, T07–T15, T50, T16, T17, T18, T19, T51…
  - Pozostałe pliki planu w tym samym katalogu: `01_DECYZJE_I_AKTUALIZACJE.md`, `02…`, `05` (referencje), `dane/`, `narzedzia/`, `waliduj_plan.py` (walidator planu, 54 karty).
- **Repo = jedyne źródło prawdy:** prywatne `github.com/kacperkretowicz-wq/ember-isles-unity`.
  - Cały folder „Mój ogródek” (plan GPT 6 Astra, ulepszony przez koordynatora, oraz materiały) jest w repo pod `Docs/Plan/` (LFS). Folder na pulpicie PC `C:\Users\kretowicz_k\Desktop\Mój ogródek` to starsza kopia robocza właściciela (ma nowe podfoldery `Szkice_mapy`, `referencje wizualne\Wybrane_Gemini_15-10`).
  - Audyt folderu: `Docs/Plan/AUDYT_MOJ_OGRODEK_15-10.md`.
- **Wzorce:** każda karta wizualna ma w 03 sekcję „Wzorce (obowiązkowe)”, a każda karta ma linię „Dokumenty:”.
  - Mapa referencji: `Docs/Plan/WZORCE_INDEX.md`. Referencje: `ArtDirection/References/` (R01, R04–R07 + README), `Docs/Plan/Referencje/` (storybook R02, js-top1, js-docs/STYLE_BIBLE_v1, wycinki, T52), plansze `Docs/Plan/ikony-i-assety-do-uzycia/` (A01–A05).
  - Agent przed kartą czyta kartę, dokumenty i Wzorce oraz otwiera każdy obraz (reguła 9 w `AGENT_RULES_UNITY.txt`).
- **Pętla samokontroli** (decyzja 15.10 10:32, `ember-agent-logs\PROMPT_VISUAL_LOOP.txt`, doklejana przez `start-codex.ps1 -Visual`):
  1. Model renderuje kadr do PNG.
  2. Sam ogląda go obok wzorców.
  3. Robi checklistę PASS/FAIL, poprawia i powtarza, maks. 4 iteracje.
  4. Do tego LayoutValidator (test EditMode: siatka, równe odstępy, skala, brak nachodzenia, ciągłość płotu, wszystko w kadrze).
  5. Dopiero gdy oba PASS: lokalne testy batch, JEDEN push.
  6. Koordynator robi **JEDNĄ** końcową ocenę Gemini na boxie (cel ≥ 8/10).
- **Generator A/B (#34, `Tools/EvidenceCompare/ab_compare.py`):** pasek wzorzec | kandydat | diff do dowodów (akapit „PASEK A/B” w PROMPT_VISUAL_LOOP). Właściciel zgodził się na porównania zrzutów układu ekranu („jeśli pomoże, to git”). Diff to nie ocena 1:1.
- **Live MCP Unity** (`unity_editor` / `unity-pipeline`) do podglądu sceny w pętli: `get_scene_hierarchy` oraz `screenshot` (render offscreen, bez Play i bez fokusu).

## 3. Najnowsze ustalenia z 15.10 (chronologicznie)

- **09:32:** właściciel odrzucił pierwszy układ T52 (#12): „układ jest zły”. Karta T52 przebudowana według referencji (PR #27).
- **10:18:** modele jak w p. 1 (PR #28).
- **10:30–10:45:** praca bez okien i fokusu na PC.
  - `AGENT_RULES_UNITY.txt`, AgentAutomation (#29), watchdog dialogów.
  - Codex 2 ma `sandbox="unelevated"` (koniec okien UAC).
  - HKCU ForegroundLockTimeout podniesiony (kopia w `backup-1015`).
- **10:32:** szybciej, czyli samokontrola modelu + LayoutValidator + jedna końcowa ocena Gemini.
- **10:33/10:40:** MCP Unity wbudowany lokalny (`unity mcp --project-path …`), test OK (patrz p. 6).
- **10:45:** Gemini: właściciel się zgodził. Uruchamia go WYŁĄCZNIE koordynator na boxie, agenci na PC go nie uruchamiają.
- **10:45–12:00:** audyt folderu i Wzorce w 43 kartach (PR #31). Repo jedynym źródłem prawdy.
- **11:03:** CI na darmowym self-hosted runnerze na PC (PR #32). Powód: billing GitHub Actions zablokowany do 1.11.
- **11:12** (PR #33):
  - dok = 5 wejść: **Sklep, Spiżarnia, Urządź, Okolica, Album**;
  - start = **6 PUSTYCH grządek**, sadzenie w samouczku (T13);
  - **zwierzęta, w tym pies, pomijamy do T31** (nie wymagać psa przy ocenach).
- **Obowiązuje stale:** brak postaci gracza (dziewczynki) w grze. Kwiaty, rośliny i krople **bez buziek**. Twarze mają tylko NPC (Basia, Halina, Zdzisław) i później zwierzęta.
- **12:06–12:07:** układ ma NIE być kopią 1:1. Ma być podobny, ale lepszy, logiczny, z równymi odstępami i spójną skalą, bez przypadkowych obiektów. Rozmieszczenie zostaje do inwencji modelu, model może sam generować obrazki podglądowe. Właściciel: „Ja potrzebuję dobrze działającego układu”.
- **12:25:** zatwierdzony generator A/B, który powstał i jest scalony (#34, 13:05).
- **ok. 12:40:** **~1000 grafik z Inbox (`Assets/ImportedEmber/Inbox`, 1112 PNG) jest dobrej jakości, używamy ich BEZ przeróbek i bez odsiewu.** Kontrola kolorów i konturu przy imporcie odrzucona.
  - Porównania obok siebie TYLKO dla zrzutów układu ekranu są OK.
  - Kolejka: porównania zrzutów układu po zakończeniu układu ogrodu. Narzędzie jest w #34, zostaje wpięcie w rutynę oceny.
- **ok. 12:50:** zip inspiracji od Gemini przejrzany. 10 najlepszych zdjęć jest w `Desktop\Mój ogródek\referencje wizualne\Wybrane_Gemini_15-10` (kopia na boxie `/workspace/review/architektura/v3/ref/01…10`).
  - Właścicielowi najbardziej pasują **1** (uporządkowany ogród przy domu), **6** (szklarnia, sad, staw: strefy do odblokowania) i **8** (targ na tarasie, Okolica). Traktujemy je jako pomysły na układ, nie do kopiowania.
  - Pomysł właściciela na przyszłość: generować koncepty innych przestrzeni (np. co widać po kliknięciu na targ) na podstawie referencji, ZANIM powstaną ich karty.
- **13:07–14:00: architektura mapy.**
  - **v1 odrzucona** („tragedia, jakby nie rozumiał”, prostokątny szkic).
  - Właściciel chce **plan architektoniczny całej mapy**: co gdzie stoi, co jest stałe, co przestawia się w Urządź, co i na jakim poziomie się odblokowuje, maksymalne pole grządek.
  - Wzór właściciela: `/workspace/review/architektura/v2/wzor-wlasciciela-13-07.jpg`.
  - **v2 też odrzucona** („nie zgadzam się na ten plan”).
  - Właściciel chciał móc szkicować sam: dostał Excalidraw i pliki w `Desktop\Mój ogródek\Szkice_mapy`.
  - Liczby z planu: **24 grządki w 1.0**, +16 po premierze (razem 40), ceny i poziomy według kart.
- **14:47: KONCEPCJA MAPY = szkic właściciela** (`/workspace/review/architektura/v3/szkic-wlasciciela-14-47.jpg`):
  - DUŻA mapa, przesuwana palcem. W środku **ogrodzona działka** z **większym domem** i **6 grządkami w siatce jak na makiecie v1** (`v3/grzadki-ok-dom-za-maly.png`: grządki OK, dom za mały, „randomowe rzeczy” usunąć).
  - Wokół dużo wolnego miejsca na rozwój, **długie, kręte ścieżki** do miejsc do odblokowania, a między nimi rzeczy wypełniające mapę: **lasy na obrzeżach**, odkrywane później.
  - **Zoom:** przybliżenie = tylko nasza działka z miejscem na rozwój, oddalenie = cała mapa.
- **~14:50:** **Hay Day = idealny wzór układu i skali** (materiały: `/workspace/review/architektura/v3/hayday/`). **Styl i kolory nasze** (nasze referencje), **animacje jak w Cats & Soup**. Zagrać w Hay Day nie da się (gra na telefon), analizujemy zrzuty, mapy i filmy z sieci.
- **~14:55:** „mamy plan i trzeba się go trzymać”. Co postawić na mapie bierzemy z referencji i pomysłów w folderze, ale w granicach kart (miejsca, odblokowania, liczby). Przy każdym elemencie zaznaczamy źródło, a elementy spoza planu oznaczamy osobno.
- **~15:00:** właściciel: przygotuj obrazki v3 i wyślij. **Po akceptacji NIE zaczynaj budowy, bo pracę przejmuje nowy bot (Ty).**
- **Status v3 (stan sprzed 15:12; teraz ZATWIERDZONE, patrz góra pliku):** w przygotowaniu w `/workspace/review/architektura/v3/` (materiały: szkic, ref/, hayday/, src/). Gotowe obrazki (cała mapa oddalona, przybliżony widok startowy działki z większym domem, plan z legendą) mają trafić do właściciela. Zostały wysłane i zatwierdzone o 15:12.

## 4. Gdzie jesteśmy (15.10 ~15:00)

- **main = `ddf452e`** (#34 Tools/EvidenceCompare).
- **Scalone dziś (czas PL):**

| PR | Godz. | Co |
|---|---|---|
| #25 | 09:23 | STAN: incydent, stos B, F1 |
| #27 | 10:09 | karta T52 według referencji |
| #28 | 10:28 | modele |
| #29 | 10:46 | AgentAutomation |
| #30 | 10:46 | STAN: bez okien, MCP |
| #31 | 11:06 | Wzorce i audyt |
| #33 | 11:18 | decyzje 11:12 |
| #32 | 11:37 | CI self-hosted |
| #34 | 13:05 | generator A/B |

- **Grupa A (czeka na właściciela):**

| PR | Karta | HEAD | Stan | Ocena / uwagi |
|---|---|---|---|---|
| #8 | T03 akcje bez postaci (Grok) | 305503a | CONFLICTING | kod 8/10; brak 3 zrzutów ziemi suchej/mokrej/przelanej (F6); „Odsącz” do potwierdzenia |
| #12 | T52 układ ogrodu v2 r3 (Codex 2) | ca8a432 | **MERGEABLE/CLEAN**, CI plan/EditMode/ci SUCCESS | Gemini after 8/10 (12:49), 7/10 (QC 14:22, fallback), after-empty 7/10; LayoutValidator 49/49, EM 29/29, PM 3/3. **WSTRZYMANE: będzie przebudowa według architektury mapy v3.** 1 commit za main |
| #14 | T04 bez dziewczynki | 127f659 | CONFLICTING | Gemini 7/10; zając „wisi” bez cienia |
| #15 | T05 krople bez twarzy | ebd5322 | CONFLICTING | Gemini 7/10 (przegląd 13:00: białe prostokąty zniknęły, brak 2 zrzutów); arkusze roślin 10/10 |
| #10 | T49 maski/przebarwianie | 473d40a | CONFLICTING | Gemini **5/10**: szklarnia before==after, dach ganku bez zmiany, róża z białymi pikselami. **Wraca do poprawki** |

  CONFLICTING w #8/#14/#15/#10 wynika ze stosu (zależą od siebie i od nowego main). Kolejność scalania: **#8 → #12 → #14 → #15 (→ #10)**, każdy po zielonym `ci`.

- **Stos B #17–#26 = HOLD do F1** (wszystkie CONFLICTING, zbudowane na starym main bez T52/T04, zrzuty ze starym ogrodem i dziewczynką):

| PR | Karta |
|---|---|
| #17 | T07 Basia |
| #18 | T08 Zdzisław |
| #19 | T09 życie NPC |
| #20 | T10 HUD i kadr |
| #21 | T11 dotyk/grupa |
| #22 | T12 dźwięki |
| #23 | T13 samouczek |
| #24 | T14 stragan |
| #26 | T15 zapis |

  **F1** = po scaleniu grupy A: rebase całego stosu, rozwiązanie konfliktów (`CozyPlayerWork.cs`/`CozyWorkInstaller.cs` usuwane w T04, `NativeGarden.cs`, `GardenActionCommit.cs`, scena), ponowne nagranie dowodów na nowym ogrodzie i poprawa kart łamiących wzorce. Przypisanie: Codex, sekwencyjnie, jeden operator Editora. F2 (#20 śmieci AgentScripts) i F3 (jeden klip Basi/Zdzisława) zrobione.

- **Zablokowane:**
  - T52 czeka na akceptację architektury mapy v3 przez właściciela, a potem na zlecenie dla Codexa;
  - grupa A czeka na T52;
  - F1 czeka na grupę A;
  - dalsze karty planu (T53, T07…) czekają na F1.
- **PC teraz:** Editor PID 37020 wolny (projekt ember-unity na gałęzi `codex/t52-uklad-ogrodu` @ca8a432). Codex 1 i 2 bezczynne (limit Codex 1 odnowiony po 13:30). Runner online. Watchdog żyje.
  - Live tree ma lokalne, nieśledzone `Assets/AgentScripts/T02*/T04*/T05*/T07*…`. **Nie ruszać.**

## 5. Decyzje do podjęcia przez właściciela

1. ~~Architektura mapy v3~~ **ZATWIERDZONA 15.10 15:12.** Otwarte pozostaje tylko, czy T52 obejmuje też kamerę i zoom, czy zostają one w T21.
2. **Wpisanie koncepcji mapy do planu:** duża mapa przesuwana palcem, zoom działka/mapa, lasy do odkrycia, kręte ścieżki. To zmiana zakresu, więc zmiany w 01/03 (T52, T10 kadr, T16/T21/T27 itp.) idą przez decyzję właściciela.
3. **Grupa A** po T52 v3: #8 (+ zrzuty ziemi), #14, #15, #10 (po poprawie dowodów). Do tego czy przycisk „Odsącz” (T03) zostaje.
4. **Koncepty innych przestrzeni** (targ, Okolica) generowane przed ich kartami: kiedy i czym (darmowe klucze Gemini nie generują obrazów; generacja obrazów = koszt/kredyty, więc decyzja właściciela).
5. **Propozycje [P]** z `01_DECYZJE_I_AKTUALIZACJE.md` (np. 1–2 niekupione miejsca z tabliczką „Na sprzedaż” w kadrze). Idą na listę 19:30.
6. **Basia:** czy rudowłosa NPC przy stole nie wygląda za młodo (Gemini mylił ją z postacią gracza).
7. **Dźwięk przelania** (#22 gra `error.mp3`): zamienić na miękki plusk (F5)?
8. **Billing GitHub Actions:** zostajemy na self-hosted do 1.11 czy płatność/Pro. Android build jest GitHub-hosted i do tego czasu nie ruszy.
9. **Brak miejsca na dysku C** (p. 8): co można usunąć albo przenieść. To pliki właściciela, więc nie usuwać bez zgody.
10. **Claude:** testy po zalogowaniu właściciela (zapowiedziane na popołudnie 15.10).

## 6. Połączenia i dostępy (krok po kroku)

> Zasada: nie czytaj ani nie wypisuj zawartości plików z poświadczeniami (auth.json, keyring, *.env). Używasz ich tylko pośrednio, przez narzędzia, które same z nich korzystają.

**6.1 PC BOK-016 (Windows, główna maszyna)**
- `ListMachines`, potem machineId **`717e6bd2-7e01-4942-8a63-14bced601518`** (label BOK-016). Shell/Read z tym machineId (PowerShell).
- Projekt live: `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity`. Unity 6000.6.5f1, Editor otwarty (PID 37020 dziś). CLI Unity: `%LOCALAPPDATA%\Unity\bin\unity.exe`.
- Worktree/kopie robocze: `C:\Users\kretowicz_k\Documents\ember-wt-*` (np. `ember-wt-abcompare`), `Documents\ember-isles-unity-clean`, dowody z LFS: `Documents\ember-review-evidence`.
- Logi i launchery: `%USERPROFILE%\ember-agent-logs\`:
  - `start-codex.ps1`: `-Account 1|2 -Effort low|medium|high|xhigh|max -PromptFile -Cwd -Log [-Visual]`. Ustawia CODEX_HOME, dokleja AGENT_RULES (i PROMPT_VISUAL_LOOP przy -Visual), tworzy agent-mode.on, odpala `codex exec --approve-for-me -m gpt-6.1-sol -c model_reasoning_effort=…`;
  - `start-grok.ps1`: `-Effort -PromptFile -Cwd -Log`, wywołuje `%USERPROFILE%\.grok\bin\grok.exe --prompt-file … --always-approve -m grok-4.7 --reasoning-effort xhigh`;
  - `run-hidden.ps1 <launcher> <args>`: ZAWSZE tak uruchamiaj launchery, w ukrytym oknie. Zwraca PID;
  - `run-unity-batch.ps1 -ProjectPath <kopia> -Mode EditMode|PlayMode|Method [-ExecuteMethod] [-Graphics] -Tag`: batchmode `-nographics`. **Odmawia działania na żywym ember-unity**;
  - `unity-dialog-watchdog.ps1` (PID w `unity-dialog-watchdog.pid`, log `unity-dialog-watchdog.log`, nieobsłużone okna w `dialog-alert.txt`). Nie startuje sam po restarcie PC, polecenie restartu w `USTALENIA_KOORDYNACJI.md`;
  - `AGENT_RULES_UNITY.txt` (reguły 1–9), `PROMPT_VISUAL_LOOP.txt`, `merge-main-into-t52.ps1`, `run-mcp-test-when-free.ps1`, `_coord-git.ps1` (szybki stan git), `backup-1015\` (kopie zmienianych plików);
  - prompty kart `t*-prompt.txt`, wyniki `*-wynik.txt`, logi `codex1-*.log` / `codex2-*.log` / `grok-*.log`.
- Flaga trybu agenta: `agent-mode.on` w `ember-agent-logs\` ORAZ w root projektu ember-unity (14:40 odtworzona w root). Env `EMBER_AGENT_MODE=1` ustawiają launchery.
- Python na PC: `C:\Python312\python.exe` (Pillow).

**6.2 GitHub**
- Repo `kacperkretowicz-wq/ember-isles-unity` (prywatne, LFS).
  - Z boxa: konektor `cursor-github` (MCP: PR, issues, pliki, check runs) oraz `cursor-origin`. Na boxie `gh` NIE jest zalogowany.
  - Na PC: `gh` zalogowany jako `kacperkretowicz-wq` (keyring Windows), git push przez HTTPS z tym samym poświadczeniem. Do pushy i `gh pr`/`gh api` używaj PC.
- Sekrety repo (tylko nazwy): `UNITY_EMAIL`, `UNITY_PASSWORD`. Ustawiane wyłącznie `gh secret set` z bezpiecznego wejścia.
- **Billing Actions:** konto ma zablokowane płatności, minuty GitHub-hosted nie ruszą do **1.11.2026**.
- **Self-hosted runner** `bok016-ember` (etykiety self-hosted,windows,unity,bok016):
  - katalog `C:\actions-runner\ember`, checkout `_work` (nigdy live), log `runner-console.log`;
  - start przez zadanie Harmonogramu **`EmberActionsRunner`** (przy logowaniu `kretowicz_k`, ukryte przez `start-hidden.vbs`). Nie jest usługą, więc działa tylko po zalogowaniu właściciela;
  - check: `Get-Process Runner.Listener` + `gh api repos/kacperkretowicz-wq/ember-isles-unity/actions/runners` (w PowerShell parsuj przez `ConvertFrom-Json`; `--jq` z `\(...)` psuje się w cudzysłowach PS);
  - offline: `Start-ScheduledTask EmberActionsRunner`;
  - jeden job naraz, job > 90 min = zgłoś/anuluj.
- CI `ci.yml`: plan/EditMode/ci na self-hosted. Docs/*.md pomijane (szybkie zielone `ci`). PlayMode tylko z etykietą `playmode`. Wymagany check `ci`.

**6.3 Codex (OpenAI), konta 1 i 2**
- PC: `%USERPROFILE%\.codex` (konto 1) i `%USERPROFILE%\.codex2` (konto 2, `sandbox="unelevated"`, `sandbox_mode="danger-full-access"`). Zalogowanie siedzi w `auth.json` w każdym katalogu, nie czytaj go. Kopie configów: `config.toml.bak-20261015-1030`.
- Box: `~/.codex` i `~/.codex2` (też `auth.json`), wywołanie `CODEX_HOME=~/.codex2 codex exec --skip-git-repo-check -c model_reasoning_effort=high "..." </dev/null`.
- Model `gpt-6.1-sol`, domyślnie `medium`, moc nadpisuje launcher. Okno limitu 5 h. Wykrywaj limit TYLKO frazą **„hit your usage limit”** (nie „usage limit”). Zapisuj czas odnowienia.
- Codex 1 był na limicie 11:07–13:30, Codex 2 dziś bez limitu.
- Jeśli `auth.json` wygaśnie, potrzebne jest **ponowne logowanie właściciela** (`codex login` na jego koncie).
- Role: Codex 1/2 = operator Editora (jeden naraz) i karty scen/wizualne.

**6.4 Grok Build CLI (PC)**
- `%USERPROFILE%\.grok\bin\grok.exe`, config `%USERPROFILE%\.grok\config.toml`: `default_reasoning_effort="xhigh"`, `[model."grok-4.7"] context_window=500000`. Kopia `config.toml.bak-20261015-1020`. Logowanie w `.grok\auth.json`, nie czytaj.
- Konto Cursor/Grok: kacperdeska12345.
- Box: `/home/box/.local/bin/grok` jest zainstalowany, ale **logowanie Grok Build na boxie niezweryfikowane** (otwarty punkt).
- Rola: port JS→C#, testy, teksty PL (T03, T13, T14, T15 były jego).

**6.5 Cursor (cursor-agent na boxie)**
- Konta przez HOME:
  - domyślny HOME (`~/.cursor`);
  - `HOME=~/cursor2` (kacperkretowicz);
  - `HOME=~/cursor3` (dsw59406): **limit wyczerpany do 08.11.2026**. Według USTALENIA; zweryfikuj przed użyciem.
- Wywołanie: `cursor-agent -p --trust --model auto "..."`. Model `auto` w `~/.cursor/cli-config.json` każdego konta (kopia `cli-config.json.bak-20261015`).
- Cursor cloud agents: praca nocna na PR-ach bez PC (np. T15 bc-40854cb0).

**6.6 Gemini (ocena zrzutów, tylko koordynator, tylko box)**
- Klucze: zmienne środowiskowe boxa **`GEMINI_API_KEY`, `GEMINI_API_KEY_2`, `GEMINI_API_KEY_3`, `GEMINI_API_KEY_4`** (wstrzyknięte w środowisko boxa, nie w pliku rc). Nie wypisuj ich. Darmowe klucze nie generują obrazów.
- Skrypt: `python3 /workspace/review/gemini_review.py <KARTA> "<opis>" img1.png [img2…] > /workspace/review/out/<nazwa>.json`.
  - Rotacja kluczy, backoff 5/10/20/40/60 s, fallback `gemini-3-flash-preview` logowany w `/workspace/review/gemini_fallback.log` i w polu `"fallback"`.
  - Ustawienia: `GEMINI_PRIMARY`, `GEMINI_FALLBACK`, `GEMINI_BACKOFF`. Hurtowo: `/workspace/review/run_all.sh`.
- Dowody: `/workspace/review/evidence/<Txx>/` (pliki LFS ściąga się na PC przez `git show origin/<gałąź>:<ścieżka> | git lfs smudge > plik.png`, potem `CopyToBox`). Wyniki: `/workspace/review/out/*.json`.
- **Uwaga:** `gemini-3.8-flash` od ~12:47 daje 503/429 quota, oceny idą przez fallback.

**6.7 Unity MCP (podgląd żywej sceny, tylko operator Editora)**
- Serwer lokalny: `unity.exe mcp --project-path <ember-unity>` (com.unity.pipeline, bez tokenu chmury).
- Codex 1 i 2: w `config.toml` sekcja `[mcp_servers.unity_editor]` (`command='C:\Users\kretowicz_k\AppData\Local\Unity\bin\unity.exe'`, `args=["mcp","--project-path",'<ember-unity>']`).
- Grok: w `%USERPROFILE%\.grok\config.toml` sekcja `[mcp_servers.unity-pipeline]` (to samo). Stary `[mcp_servers.unity]` = relay AI Assistant (`.unity\relay\relay_win.exe`) zostawiony. Ma zdublowane argumenty `--mcp/--name/--project-path`, nie używać.
- Test 10:47: `ember-agent-logs\mcp-test\mcp-test-report.txt`: initialize OK, 160 narzędzi, `get_scene_hierarchy` OK, `screenshot` OK, pętla odczyt/zmiana/podgląd ~0,3–0,4 s.
- Ręczny test: Codex `codex mcp list` (z odpowiednim CODEX_HOME). Nowy klient rejestrujesz tym samym `command/args`.
- Zakazane przez MCP: `editor_focus`, `editor_play`, `run_tests`.
- TODO właściciela/koordynatora: Unity Cloud „Failed to get the service authentication token” (Project Settings > Services). **Wymaga logowania właściciela do Unity.**

**6.8 Claude:** `claude` zainstalowany na PC (`%APPDATA%\npm\claude.ps1`, katalog `%USERPROFILE%\.claude`). Logowanie niezweryfikowane: **wymaga zalogowania właściciela** (zapowiedział popołudnie 15.10), potem test jako recenzent.

**6.9 Wymagające właściciela:** odnowienie logowań Codex/Grok/Cursor/Claude po wygaśnięciu, logowanie Unity (licencja, Cloud), billing GitHub, logowanie do Windows po restarcie PC (runner i watchdog startują dopiero po zalogowaniu; watchdog trzeba odpalić ręcznie), wszelkie okna UAC.

## 7. Rutyny (odtwórz u siebie, a stare wyłącz, żeby się nie dublowały)

1. **Koordynacja co 30 min** (całą dobę). Health check:
   - PC online (ListMachines);
   - Editor PID i brak `editor-busy.on`;
   - procesy `codex`/`grok` i końce logów (zawieszenie, „hit your usage limit”);
   - watchdog (PID z pliku) + `dialog-alert.txt`;
   - `agent-mode.on` (logs + root projektu);
   - runner online/busy;
   - nowe pushe/CI;
   - baza gałęzi przed każdą kartą;
   - wolne miejsce na C.

   Scal zielone niewizualne PR. Przekaż pracę przy limicie. Dopisz wpis w `ocena-15-10.md` i snapshot `/workspace/plan/STAN_KOORD_SNAPSHOT.md`. **Alert do właściciela natychmiast** przy problemie, inaczej cisza.
2. **Kontrola jakości co 2 h:** nowe pushe i PR (baza, treść diffu, śmieci), zgodność z decyzjami właściciela, testy/CI realnie uruchomione, ocena Gemini nowych dowodów, przypisanie poprawek. Sekcja „Kontrola jakości …” w `ocena-15-10.md`.
3. **Lista tak/nie codziennie 19:30:** propozycje [P] z 01 + rzeczy wizualne do akceptacji (z linkami/obrazkami). Krótko, punkt po punkcie.
4. **Pomysły w dni robocze 12:16:** narzędzia i pomysły poprawiające wygląd lub pomagające projektowi. Bez wdrażania bez „tak”. Pamiętaj: grafik z Inbox nie przerabiamy, porównania zrzutów układu są OK.
5. **Przegląd zrzutów kart ok. 13:07:** krótki przegląd nowych dowodów wizualnych dla właściciela (dziś: T05 7/10, T49 5/10, T07–T15 stary układ).

Po każdym kroku zaktualizuj `Docs/STAN_PROJEKTU.md` (mały PR docs, CI self-hosted, scal po zielonym) i snapshot na boxie.

## 8. Znane problemy i ryzyka

- **Dysk C:** **tylko ok. 7,7 GB wolne (15.10 15:00)**, rano było ~13 GB. Spada. Library kopii worktree, `_work` runnera i nagrania. Nie usuwaj plików właściciela bez zgody. Najpierw sprzątaj własne kopie tymczasowe (stare worktree po scalonych PR) i zgłoś właścicielowi.
- **Czcionka:** brak Atkinson Hyperlegible Next (jest tylko Baloo2-Bold), potrzebna w T51.
- **Audio:** w repo 4 z 19 dźwięków (T12 #22 niescalony).
- **`.jfif` nie w LFS:** 4 referencje JFIF (~11 MB) w zwykłej historii. Poprawić `.gitattributes` przy najbliższym PR kodowym (zmiana odpala Unity CI).
- **Gemini 3.8-flash 429/503** (quota), oceny przez fallback. Wyniki graniczne 7–8 różnią się między przebiegami.
- **Billing Actions do 1.11**, więc CI zależy od włączonego i zalogowanego PC.
- **Brak biblii `docs/art/BIBLIA_STYLU.md` i `palette.json`** z repo JS (404). Tokeny z `STYLE_BIBLE_v1.md`.
- **Pies/zwierzęta:** brak sprite'a psa, temat dopiero w T31.
- **Unity Cloud:** błąd tokenu (p. 6.7).
- **Stos B na starej bazie:** pewne konflikty przy F1.
- **Fałszywe alarmy limitu:** wykrywaj tylko „hit your usage limit”.
- **PC off/restart:** watchdog nie startuje sam, runner dopiero po zalogowaniu.
- **Okna Unity** „modified externally” przy git w live: zawsze `PrepareForExternalChange`/`RestoreAfterExternalChange` (reguła 4).

### Pierwsze 5 kroków dla nowego bota
1. Przeczytaj ten plik, `Docs/STAN_PROJEKTU.md` (repo main), `/workspace/plan/USTALENIA_KOORDYNACJI.md`, koniec `/workspace/plan/ocena-15-10.md` i obrazy w `/workspace/review/architektura/v3/` (szkic 14:47, `grzadki-ok-dom-za-maly.png`, ref 01/06/08, hayday).
2. Health check (p. 7.1) na BOK-016. Zwróć uwagę na dysk C, a przy < 5 GB alert.
3. **Architektura v3 jest ZATWIERDZONA (15:12) i wpięta w plan** (sekcja na górze). Od razu zleć przebudowę T52 (#12) według v3.
4. Przy okazji przepisz kryteria T52 w 03 pod v3 (stare kryteria OWN/07 są oznaczone jako podrzędne) i dopisz decyzję 15:12 do `01_DECYZJE_I_AKTUALIZACJE.md`.
5. Odtwórz 5 rutyn (p. 7) i poprzednie wyłącz, potem kontynuuj: grupa A, F1, T53, T07… według planu.
