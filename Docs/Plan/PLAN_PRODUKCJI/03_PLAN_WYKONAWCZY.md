# Plan wykonawczy — 54 konkretne zadania (T00–T53)

Wersja 1.0, 14.10.2026. Zadania są **zaplanowane**, nie wykonane. Obowiązuje [rejestr decyzji](01_DECYZJE_I_AKTUALIZACJE.md) i [instrukcja pracy](04_INSTRUKCJE_DLA_AGENTOW.md). Wszystkie ścieżki kodu poniżej odnoszą się do zweryfikowanego `ember-unity`, a nazwy JS do jego banku źródłowego. Nazwy nowych plików są propozycją wykonawczą: przed utworzeniem sprawdzić, czy ich rola nie istnieje pod inną nazwą.

W kartach Codex oznacza **Codex 1, `gpt-6.1-sol`, Codex CLI/potwierdzony kcode**, jedynego operatora Editor. Port logiki JS→C#, testy UTF i lokalizację PL wykonuje **Grok Build CLI jako główny autor (rola G)**, a **Cursor Pro tylko zastępczo/pomocniczo**, gdy Grok Build jest niedostępny; praca w rozłącznych plikach; w Cursor wybrać `gpt-6.1-sol` jeśli dostępny, w Grok odczytać faktyczny model. Moc podana w karcie. Codex 2 i 3 to zapas na limity, bez równoległego operatora. Koordynator Grok Bot pilnuje kolejki i scala nowe PR-y. Review: Codex w osobnym kontekście do 15.10; Claude od piątku 16.10. Gemini ocenia rzeczywiste nagrania. Każdy model i zastosowany effort zapisane w raporcie.

Zakres **1.0 / po premierze** jest jawny w każdej karcie. Gdy karta ma oba, każdy zakres ma własną gałąź/PR, np. T22-v1 oraz T22-update; odbiór jednego nie oznacza wykonania całej późniejszej części. Nowe karty zachowują numerację T49–T51, a T45 został przeniesiony do F2. Aktualizacja 14.10 (Grok Bot) dodała T00 przed T01 bez zmiany pozostałych numerów.

Każda karta kończy się `Docs/Evidence/Txx/`: metadane commita, diff, wynik testów, wymagany obraz/film i brak naruszenia profilu. Wspólny rollback: odwrócić wyłącznie commit/instalator tej karty na kopii roboczej, zachować dane i poprzedni poprawny prefab. Nie stosować `git reset --hard` do aktywnego projektu. Karty zmieniające zapis dodają migration fixture i kopię przed migracją; karty zmieniające scenę mają Undo/revert instalatora.

**Wzorce (od 15.10.2026):** każda karta z elementem wizualnym, UI, sceną lub animacją ma sekcję **„Wzorce (obowiązkowe)”**: konkretne pliki referencji w repo i co z nich brać, czego nie brać, mierzalne kryteria oraz obowiązkową samokontrolę przed pushem. Każda karta ma też **„Dokumenty”** z linkami do dokumentów w repo. Przed startem karty wykonawca czyta kartę, linkowane dokumenty i sekcję Wzorce oraz otwiera każdy obraz. Mapa: [`Docs/Plan/WZORCE_INDEX.md`](../WZORCE_INDEX.md). Audyt źródeł: [`Docs/Plan/AUDYT_MOJ_OGRODEK_15-10.md`](../AUDYT_MOJ_OGRODEK_15-10.md).

## F0 — zgodny punkt startowy

### T00 — prywatne repo GitHub, LFS i CI dla Unity

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K, średnia; zgoda właściciela na utworzenie repo i dostęp GitHub wymagana przed startem. **Zależności:** brak; decyzja właściciela. **Koszt:** S–M.
- **Pliki:** nowe prywatne repo GitHub projektu `ember-unity`, `.gitignore` (szablon Unity: `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`), `.gitattributes` z Git LFS dla grafiki (`*.png`, `*.psd`, `*.webp`, `*.jpg`) i audio (`*.wav`, `*.ogg`, `*.mp3`), `.github/workflows/` GameCI.
- **Wykonaj:** po zgodzie właściciela utwórz prywatne repo; na kopii roboczej dodaj `.gitignore` i reguły LFS, wypchnij bieżący stan `ember-unity` łącznie z niezacommitowanymi zmianami jako pierwszy commit bazowy (bez przepisywania historii starego Ember Isles). Skonfiguruj GameCI na każdy PR: build (Android) i testy Unity Test Framework EditMode/PlayMode; licencja Unity w sekretach repo ustawiana przez właściciela. Zabezpiecz gałąź `main`: merge tylko przez PR po zielonym CI. Editor i scena pozostają w rękach Codex 1; T00 nie zmienia plików gry.
- **Odbiór:** repo jest prywatne; świeży klon otwiera projekt bez brakujących assetów; `git lfs ls-files` obejmuje grafikę i audio; testowy PR uruchamia build i UTF z zielonym wynikiem lub jawnym raportem błędów bazowych; ochrona gałęzi aktywna. Bez publikacji w sklepach.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md`, `Docs/Plan/PLAN_PRODUKCJI/07_KONTEKST_UNITY.md`, `.github/workflows/ci.yml`, `AGENTS.md`, `Docs/Plan/WZORCE_INDEX.md`.

### T01 — zabezpieczenie pracy i aktualne reguły

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K + Codex 1, średnia. **Zależności:** T00. **Koszt:** S–M.
- **Pliki:** `AGENTS.md`, `UNITY_RULES.md`, `Docs/Handoff`, `.gitattributes`, krótki `STATE.md`.
- **Wykonaj:** potwierdź ścieżkę, HEAD, dirty diff i aktywnego właściciela Editor; zabezpiecz również pliki nieśledzone. Spisz rozbieżności z D01–D28. Zastąp sprzeczne wymagania buziek/awatara aktualną regułą, zachowaj historię dokumentu. Sprawdź LFS dla nowych binariów; nie przepisuj historii starego repo.
- **Odbiór:** komplet zmian bazowych możliwy do odtworzenia; obie instrukcje zgodne; brak usuniętych plików gry i brak publikacji/merge. Snapshot zawiera aktualne zmiany, nie tylko HEAD.
- **Dokumenty:** `AGENTS.md`, `Docs/Plan/AGENTS.md`, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D01–D28), `Docs/Handoff/t01-history/`, `Docs/Plan/WZORCE_INDEX.md`.

### T02 — ochrona 6 rabat, 36 kwiatów i stołu

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka. **Zależność:** T01. **Koszt:** M.
- **Pliki:** `SceneAutoFixer.cs`, `CozyAssetPostprocessor.cs`, instalator w `AgentScripts/`, manifest protected objects.
- **Wykonaj:** zbierz GUID/ścieżkę obiektu, sprite, local/world transform, parent, PPU/pivot. Porównaj obecny kadr z dowodem zaakceptowanego ogrodu; nie cofaj automatycznie całej sceny. Wprowadź dry-run i blokadę transytywną chronionych parentów/importów.
- **Odbiór:** Apply i ponowne Apply zmieniają 0 chronionych pól; raport wskazuje każdą pominiętą zmianę; stół nie przesuwa się; wybrany baseline ma podpis właściciela. Wcześniejszy masowy auto-fix pozostaje zablokowany do tego odbioru.
- **Wzorce (obowiązkowe):** Zrobione (#5). Sekcja obowiązuje przy każdej zmianie baseline.
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — docelowy układ, w którym chronione 6 rabat/36 kwiatów/stół mają nowe transformy po T52.
    - `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png` (gra JS, 390×844) — te same obiekty i grafiki rabat/kwiatów co w grze JS (identyfikacja, nie pozycja).
  - Nie bierzemy: przywracania starego „losowego” ustawienia sceny jako wzorca; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: `protected-objects.json`: ponowne Apply = 0 zmian chronionych pól; po T52 te same GUID sprite'ów 6/36/stół, zmienione wyłącznie transformy zatwierdzone przez właściciela; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D04, O01), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V01, `Docs/Plan/WZORCE_INDEX.md`.

### T03 — akcje bez zależności od postaci

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T01–T02. **Koszt:** M.
- **Pliki:** `NativeGarden.cs`, `CozyPlayerWork.cs`, istniejące efekty pielęgnacji i reguły transakcji.
- **Wykonaj:** rozłącz oczekiwanie na dawny komponent ruchu awatara. Zatwierdzaj stan przez jeden kontrolowany punkt; animacje odczytują zdarzenie. Dodaj trwałe rozróżnienie przyjętego action/cycle, blokadę duplikatu oraz bezpieczne anulowanie prezentacji. Usuń tekst „Idziesz podlać”.
- **Odbiór:** podlewanie/zbiór działa bez obiektu awatara, bez drogi i przy reduced motion; 10 powtórzonych callbacków daje 1 wynik; przerwanie po commit nie traci plonu. Nie zmieniać źródłowej dawki 30.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 3 (podlewanie): ciemna, mokra ziemia wokół roślin, strumień z konewki, krople spadające na rabatę.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — `weather-rain` (kropla bez twarzy), `shovel`, konewka; kształt ikon akcji.
    - `Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/after-ziemia.png` — wygląd ziemi w grze JS.
    - `Docs/Plan/Referencje/js-top1/pastel-ui-2026-10-06/czynnosci.png`, `Docs/Plan/Referencje/js-top1/storybook-panels-2026-10-06/after-czynnosci.png` — menu czynności przy rabacie (ergonomia R03).
  - Nie bierzemy: dłoni/ramienia postaci z konewką (R04 panel 3), uśmiechniętych kropli i rzodkiewek, serduszek jako waluty; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 3 zrzuty w tym samym kadrze: ziemia sucha / mokra / przelana (decyzja właściciela 14.10); średnia jasność (L*) ziemi mokrej ≥ 15% niższa niż suchej; przelana ma osobny, widoczny stan (kałuża/połysk) i komunikat; tekst „Podlewasz…”, brak „Idziesz podlać”; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D01, decyzje 14.10: podlewanie), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.2.1–2.2, r.13, `Docs/Plan/koncepcja-gry.md` §3, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.2, `Docs/Plan/WZORCE_INDEX.md`.

### T04 — usunięcie pozostałości awatara z produkcji

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, jedyny operator Editor. **Zależność:** T03. **Koszt:** S.
- **Pliki:** bindingi sceny, dawne instalatory awatara, zależności prefabu/kontrolera i lista assetów builda przez Editor API.
- **Wykonaj:** usuń wycofany obiekt, jego role/bindingi, klipy, prefaby i dedykowane części z produkcyjnej biblioteki oraz zależności builda; usuń garderobę gracza. Wspólny kod rzeczywistych NPC zachowaj po sprawdzeniu zależności. Historia w kopii/Git pozostaje do odtworzenia zmiany, bez przyszłej roli mieszkańca.
- **Odbiór:** pętla gry działa bez awatara, brak obiektu i odwołań w scenie, eksporcie produkcyjnym oraz buildzie; żadnego kosztu grafiki/animacji tej postaci. Halina/Basia/Zdzisław nadal działają.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — kadr bez żadnej postaci gracza; NPC jako jedyne postacie (zwierzęta, w tym pies, dopiero w T31 — decyzja 15.10 11:12; brak psa nie jest błędem T04).
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04), `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05), `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` (R06), `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — wyłącznie jako lista tego, co USUWAMY: dziewczynka w ogrodniczkach z plecakiem i jej garderoba.
  - Nie bierzemy: dziewczynki w żadnej roli (także NPC), jej klipów, prefabów, garderoby; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 0 rendererów/obiektów/odwołań dziewczynki w scenie, prefabach i buildzie (audyt Editor API); Halina, Basia, Zdzisław widoczni i animowani na kadrze po T04 (ten sam kadr co T52); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D01, D02, D20; decyzje 15.10 11:12), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V01, `Docs/Plan/WZORCE_INDEX.md`.

### T05 — krople i rośliny bez twarzy

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia. **Zależność:** T03. **Koszt:** S.
- **Pliki:** `CozyVFXAndBubbleFactory`, referencje kropli dawnego komponentu, aktywne prefaby VFX i ich referencje.
- **Wykonaj:** użyj oryginalnego `weather-rain` lub już posiadanej kropli bez twarzy. Znajdź wszystkie aktywne referencje do starej uśmiechniętej kropli; przełącz je przez API Editor. Raportuj twarze w assetach, nie podmieniaj chronionych kwiatów.
- **Odbiór:** każde źródło emisji pokazane na klatce 100%; brak twarzy; serduszka są opcjonalnym efektem, nie nową walutą; 0 generacji.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — `weather-rain`: docelowa kropla bez twarzy (kształt, błękit wody).
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 3: tylko wielkość i rytm kropli względem rośliny.
    - `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md` — zasada „kwiaty bez buzi”, błękit `#4c98d2` dla wody.
  - Nie bierzemy: oczu i uśmiechów kropli z R04 panel 3; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: V02: 0 twarzy na kroplach/roślinach we wszystkich aktywnych wariantach; dowód w naturalnej skali gry na kadrze 390×844 (nie tylko powiększenie laboratoryjne); 8–12 kropli na gest, życie 300–500 ms (biblia r.13); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D03), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.8, r.13, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V02, `Docs/Plan/WZORCE_INDEX.md`.

### T06 — masowy import wszystkich zatwierdzonych assetów 2D do Inbox

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, Editor; Grok Bot/G przygotowuje manifest i źródła poza Editor. **Zależności:** T01–T02. **Koszt:** M–L.
- **Pliki:** rozbudowa `EmberLibraryWindow`/`CozyAssetPostprocessor`, mały importer i `Assets/ImportedEmber/Inbox/manifest.json`; pliki źródeł przypięte commitem.
- **Wykonaj:** pełny katalog A–H z `brakujace-assety.md`, około 700 logicznych assetów; master + zamknięty PR #714 + `w7-pl-f-owoce-pnacza`, `w7-ha-1`, `w7-or-1`. Uwzględnij `a2-04`, `a5-02ar2`, `w7-cr-*`, `art-composition`, `art-scale`, `house-l2-default`, warstwy domu i `.tint` budynków. Menu „Ogrodek AI/Import Ember 2D do Inbox” wykonuje dry-run, konwersję potrzebnych formatów, import, wznowienie i manifest. Nie scala całych starych PR. Oryginały wysokiej jakości, nie wycięte miniaturki z plansz. Kolejka wszystkich masek idzie do T49.
- **Odbiór:** każdy element raportu ma manifest: assetId/rodzina/źródło/commit/hash/format/rozmiar/alpha/licencja/GUID/status, zmapowane duplikaty lub konkretna blokada odzyskania. Przy drugim uruchomieniu 0 nowych kopii tego samego assetu; 0 zmian chronionego ogrodu; licencja nieznana nie blokuje Inbox, lecz użycie w wydaniu. Starsze odrzucone testy 2D oznaczyć archiwalne w Inbox, nie podpiąć do gry. Bez 3D/RTS oraz wycofanej postaci. Import 0 kredytów; zgoda właściciela już udzielona.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/05abb3423dbc1900a510cad885ae8f8e124ce1cb4f55b84d04f78ad44059dad1.png` (A01: ikony sprite25); `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia); `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty); `Docs/Plan/ikony-i-assety-do-uzycia/6eda4cd5de7003fd4f2436e69972ce2e68a07200d2eebb602e135fc324da56da.png` (A04: części zwierząt, pozy Haliny, fazy roślin); `Docs/Plan/ikony-i-assety-do-uzycia/16c7663f800617ccb9d99de609374e5966cbe68cf3ee47b9e4c3f6ec9f405970.png` (A05: warstwy domu L1–L4) — indeks tego, co ma trafić do Inbox (rodziny i nazwy); oryginały z repo JS, nie wycinki z plansz.
    - `Docs/Plan/brakujace-assety.md` — lista A–H brakujących assetów.
  - Nie bierzemy: wycinania miniaturek z plansz jako assetów; dziewczynki i garderoby; starych odrzuconych testów 2D jako produkcyjnych.
  - Kryteria mierzalne: każda pozycja plansz A01–A05 ma wpis w manifeście (zaimportowana / duplikat / blokada odzyskania); PNG z alfą, ≥ 2× rozmiaru na ekranie (STYLE); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md`, `Docs/Plan/brakujace-assety.md`, `Docs/Plan/przydatne-z-repo.md`, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D12, D19), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.8, r.15, `Docs/Plan/WZORCE_INDEX.md`.

### T49 — konwersja masek i shader przebarwiania

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; Codex 1, wysoka jako jedyny operator importu i shaderów w Editor. **Zależności:** T02, T06. **Koszt:** L.
- **Pliki:** `src/world/garden/tintMaskMaterial.js` tylko odczyt, kolejka masek; rozszerzenie importera, `Assets/ImportedEmber/Inbox/Masks`, planowany shader tint-mask Built-in i adapter materiałów.
- **Wykonaj:** zinwentaryzuj wszystkie około 762 maski z raportu (.mask/.rgba; dokładne formaty i count w manifeście). Dla każdej .rgba odczytaj wymiary/stride/kanały z metadanych, skonwertuj bezstratnie do PNG; błędy wymiarów blokują konkretny plik. Dane maski bez korekcji sRGB; alpha sprite’u i jego kontur pozostają oddzielnie. Port kolejności tintu/kanałów z JS, obsługa `.tint`, dach/ściany/ganek, kwiaty i budynki. Nie atlasuj lokalnych UV bez mapowania. Menu „Ogrodek AI/Konwertuj maski i sprawdź tint”; dry-run, wznowienie i brak duplikatów.
- **Odbiór:** wszystkie pozycje mają konwersję albo jawny błąd/duplikat; PNG z poprawnym wymiarem i sumą kontrolną, piksele/maska zgodne z oracle JS, brak przebarwienia konturu/alpha i artefaktów na 48/72/128 px. A/B 3 rodziny (roślina, dom, szklarnia); chronione 6/36/stół bez zmian. 0 kredytów AI, powtórne uruchomienie idempotentne.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/16c7663f800617ccb9d99de609374e5966cbe68cf3ee47b9e4c3f6ec9f405970.png` (A05: warstwy domu L1–L4) — warstwy domu: dachy copper/red_tile/slate/wood_shingle, ściany brick/ochre/provence/whitewash/wood, ganki.
    - `Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/` (`after-dach.png`, `after-style*.png`, `after-ganek.png`, `after-drzwi.png`, `after-okiennice.png`, `after-plot.png`) — wygląd wariantów przebarwienia w grze JS (oracle wizualny).
    - `Docs/Plan/Referencje/js-top1/storybook-estate-2026-10-06/after-szklarnia-1.png` … `-3.png` — szklarnia L1–L3 w JS.
  - Nie bierzemy: przebarwiania konturu i alfy; masowego przemalowania chronionych kwiatów (D27).
  - Kryteria mierzalne: A/B 3 rodzin (roślina, dom, szklarnia) w tym samym kadrze obok zrzutu JS; różnica wariantów widoczna: ΔE ≥ 10 w obszarze maski między wariantami; poza maską ΔE < 2; kontur/alfa bez zmian na 48/72/128 px; szklarnia: para przed/po MUSI pokazywać zmianę (ocena 15.10: brak zmiany = FAIL); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md`, `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.8, r.15, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D26, O08), `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V08, `Docs/Plan/WZORCE_INDEX.md`.

### T52 — układ ogrodu według referencji właściciela (przebudowa 15.10)

**Zakres:** wersja 1.0. **Status:** pierwsza wersja (#12, 14.10) **odrzucona przez właściciela 15.10 09:32** („układ jest zły”); przebudowa zatwierdzona 15.10 09:38.

- **Autor:** Codex 1 (zapas: Codex 2), wysoka, jedyny operator Editor; ocena Gemini przed pokazaniem właścicielowi. **Zależności:** T02, T03 (#8), T06. **Koszt:** M.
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
  - Wokół: łaty ziemi i kamienie rozrzucone oszczędnie po trawie, krzewy na obrzeżach. HUD u góry i dolny dok (5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album) nie zasłaniają domu ani rabat.
  - **Start = 6 pustych rabat** (decyzja 15.10 11:12): układ musi wyglądać dobrze także z pustymi rabatami (nowy profil, T13); dowód `after-empty.png` obok `after.png`. Bez psa i innych zwierząt (T31).
  - **Skala spójna z postaciami:** wysokość NPC ≈ 1,2–1,4 szerokości jednej rabaty; wysokość domu ≈ 2,5–3 wysokości NPC; stół sięga NPC do pasa. Ta sama skala dla wszystkich obiektów jednej kategorii.
- **Pliki:** `Assets/Scenes/MojOgrodekSprite.unity`, `protected-objects.json` (aktualizacja transformów 6/36/stół za zgodą właściciela), Docs/Evidence/T52.
- **Wykonaj:** pozycje i skale wyłącznie z assetów już zaimportowanych do gry (Inbox/Art, bez generowania, 0 kredytów). Dziewczynka (postać gracza) nie może być widoczna. Nadmiarowe obiekty do nieaktywnego `_Odlozone`, niczego nie kasować. Edytor API, jeden operator.
- **Odbiór:** `before.png`, `after.png` (ten sam kadr, 1000×1000 lub pionowy 9:16) oraz `compare-07.png` (obok siebie: after i 07). **Gemini ≥ 8/10** względem 07/R04/JS, zanim trafi do właściciela; decyzja wizualna właściciela. Lokalne EditMode/PlayMode PASS; ochrona T02 (6 rabat, 36 kwiatów, stół) — te same obiekty, nowe transformy.
- **Wzorce (obowiązkowe):**
  - **NADRZĘDNE od 15.10 15:12 — `Docs/Plan/Architektura_mapy_v3/` (ZATWIERDZONE przez właściciela):** przeczytaj `README.md` i `skala-v3.md`, otwórz `makieta-v3-start.png`, `makieta-v3-mapa-oddalona.png`, `architektura-mapy-v3.png`, `szkic-wlasciciela-14-47.jpg`, `grzadki-ok-dom-za-maly.png`. Przebudowa #12 według v3: ogrodzona działka 20×20 kratek, dom 4×4 kratki (~1,74× obecnego, ≈ 2,2 szer. rabaty), 6 pustych grządek 2×2 w siatce 2×3 jak makieta v1, stół z Basią, stragan, fundament szklarni, 4 bramy; bez przypadkowych obiektów (studnia, latarnie, luźne kamyki/krzaki usunięte); kadr startowy = `makieta-v3-start.png` przy zoomie 1,0. Gdzie kryteria niżej (OWN/07: dom w lewym górnym rogu, stykające się rabaty, płotki, ławki) są sprzeczne z v3 — **obowiązuje v3**; OWN/R01/R04 zostają wzorcem stylu.
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — GŁÓWNY wzorzec układu: dom z gankiem lewy-górny róg, zwarty blok 6 stykających się rabat, niski brązowy płotek z drzewem za rabatami, stół+ławka+białe krzesło po prawej, biały płot z tyłu po prawej, łaty ziemi i kamienie.
    - `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`), `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg` (wycinek R04, panel 2) — potwierdzenie układu dom–rabaty–stół i proporcji.
    - `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png` (gra JS, 390×844) — siatka 3×2, rozstaw 2,7 z `LayoutSource.json`, kamera 2.5D.
    - `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg` — tylko płot sztachetowy (ciągły). Psa i budy NIE stawiamy (zwierzęta w T31, decyzja 15.10 11:12).
    - `Docs/Plan/gemini-code-1791970852681.md` (historyczny; część o dziewczynce nieaktualna — D01/D02) — tabela skali w jednostkach (dom 3,8u, drzewo 2,4u, postać 1,45u, studnia/stół 1,1u, rabata/płot 0,75u, pies/królik 0,45u, motyl/ptak 0,22u) jako kontrola krzyżowa.
    - `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json` — wysokość górnych kapsuł HUD (y 10–60 px przy 384×688) i doku (y ≥ 616) — strefy, których świat nie może potrzebować.
  - Nie bierzemy: dymka „Goil”, buziek kwiatów, kapeluszowej postaci z lewej krawędzi; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: dom: szerokość ≥ 1/3 kadru (cel 0,5–0,6), lewy-górny róg; ganek widoczny; 6 rabat: odstęp między sąsiednimi rabatami ≤ 0,02u (stykają się), blok 80–85% szerokości i ~1/3 wysokości kadru; stół: odległość krawędzi od bloku rabat ≤ 0,3u, górna krawędź na wysokości 1. rzędu; płot: brak przerw > 0,02u między przęsłami; skala: NPC 1,2–1,4 × szerokość rabaty; dom 2,5–3 × NPC; rzut 3/4 (35–45°), `TransparencySortMode.CustomAxis (0,1,0)`, pivot dół; wszystkie kluczowe obiekty w ortho bounds, niezasłonięte przez HUD/dok; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (decyzje 14.10 i 15.10, w tym 11:12), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, r.8, r.9.1, r.12.1, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V01, V05, V07, `Docs/Plan/gemini-code-1791970852681.md` (historyczny; część o dziewczynce nieaktualna — D01/D02), `Docs/Plan/WZORCE_INDEX.md`.

### T53 — integracja zaimportowanych assetów z Inbox w całej grze

**Zakres:** wersja 1.0. **Status:** karta z decyzji właściciela 14.10 (lista 19:30), wpisana do planu 15.10 w kolejności z `Docs/STAN_PROJEKTU.md` (po PR LFS i T52).

- **Autor:** Grok Build (zapas: Cursor), wysoka — katalog, mapowanie danych i testy; Codex 1, wysoka — prefaby i scena (jedyny operator Editor). **Zależności:** T06, T52, PR LFS z grafikami Inbox. **Koszt:** L.
- **Pliki:** `Assets/ImportedEmber/Inbox/manifest.json`, katalog/mapowanie assetId → roślina/dekoracja/UI/budynek, prefaby; bez zmian chronionych 6/36/stół.
- **Wykonaj:** podłącz zaimportowane grafiki (ok. 1063) tam, gdzie gra ma dla nich rolę: rośliny i fazy, ikony sklepu/albumu/ekwipunku, dekoracje, budynki, UI. Najpierw posiadane assety, generacja tylko wykazanego braku (dopisek właściciela w `ZRODLO_prompt_dla_Astry.md`: „wykorzystać zamiast tworzyć nowe, można zanimować”). Ponowny przegląd twarzy na wszystkich plikach Inbox.
- **Odbiór:** raport assetId → użycie / świadomie nieużyte / brak; 0 twarzy na roślinach i kroplach; zrzuty ekranów, na których assety zostały podpięte, obok wzorców; EditMode PASS.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/05abb3423dbc1900a510cad885ae8f8e124ce1cb4f55b84d04f78ad44059dad1.png` (A01: ikony sprite25); `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia); `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty); `Docs/Plan/ikony-i-assety-do-uzycia/6eda4cd5de7003fd4f2436e69972ce2e68a07200d2eebb602e135fc324da56da.png` (A04: części zwierząt, pozy Haliny, fazy roślin); `Docs/Plan/ikony-i-assety-do-uzycia/16c7663f800617ccb9d99de609374e5966cbe68cf3ee47b9e4c3f6ec9f405970.png` (A05: warstwy domu L1–L4) — co i gdzie podpiąć (sklep, album, ekwipunek, dekoracje, budynki, UI).
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — jedna rodzina ikon i przedmiotów (sklep, urządzanie, narzędzia).
    - `Docs/Plan/Referencje/js-docs/GARDEN_STORYBOOK_DIRECTION_2026-10-06.md` — zasada: ikona przedmiotu = ten sam przedmiot w świecie, jedna grubość kreski.
    - `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md` — tokeny palety, kreska, cień.
  - Nie bierzemy: grafik z twarzami (ponowny przegląd twarzy wszystkich 1063 plików Inbox — ocena #15), dziewczynki/garderoby, archiwalnych testów 2D; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: V02 na wszystkich podpiętych grafikach: 0 twarzy na roślinach/owocach/kroplach; V08: ikony czytelne w 48/72 px, bez halo alfy; każdy podpięty asset: pivot dół, alfa, kontur w tolerancji D27, wpis w manifeście; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (decyzje 14.10: 1063 grafiki, T53), `Docs/Plan/PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md`, `Docs/Plan/brakujace-assety.md`, `Docs/Plan/przydatne-z-repo.md`, `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.8, `Docs/Plan/WZORCE_INDEX.md`.

## F1 — dopracowany działający ogród

### T07 — Basia, pełna czynność i powrót dłoni

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka; analiza filmu M, odbiór O. **Zależności:** T02, T06. **Koszt:** M.
- **Pliki:** `CozyRigAndAnimationBuilder`, `GardenResidentActivity`, kopia `Basia_ArrangeBouquet_SingleOutlineCandidate.anim` przez Editor API.
- **Wykonaj:** tabela bindingów, jeden obrys ramienia, cztery fazy 180/280/900/440 ms jako punkt startu; utrzymuj kontakt dłoni z łodygą i położenie stołu. Zapisz A/B w tym samym kadrze.
- **Odbiór:** 3 pętle i przerwanie w 3 fazach; brak skoku dłoni i nóg, bez nowych artefaktów; właściciel wybiera wariant na filmie, nie na sumie PASS.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/storybook-people-2026-10-06/after-basia.png` — wygląd i proporcje Basi.
    - `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg` (wycinek R04, panel 2) — styl postaci w świecie: obrys, proporcje chibi, cień.
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — stół Basi po prawej stronie bloku rabat (pozycja po T52).
  - Nie bierzemy: nagrań na starym ogrodzie; dwóch kopii tego samego klipu (ocena #17); buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: fazy 180/280/900/440 ms (biblia r.12.2) jako start A/B; jeden obrys ręki, dłoń w kontakcie z łodygą, brak skoku na końcu; Basia stoi przy stole z T52; wysokość postaci ≈ 1,45u (±10%); jakość ruchu: wzorzec Cats & Soup (przygotowanie–kontakt–powrót), 3 pętle + przerwania; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4, r.12, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V03–V07, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D04), `Docs/Plan/ZRODLO_prompt_dla_Astry.md` (dopisek właściciela: jakość animacji Cats & Soup), `Docs/Plan/WZORCE_INDEX.md`.

### T08 — Zdzisław i drugie pełne zachowanie

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka; analiza M. **Zależność:** T07. **Koszt:** M.
- **Pliki:** `GardenZdzislawObservation`, `CozyProceduralAnimator`, kontroler NPC przez API.
- **Wykonaj:** zachowaj obserwację L/P, dodaj mruganie i notowanie zgodnie z r.12; rozdziel gaze/torso, zweryfikuj cooldown 36 s. Brak jednoczesnych zapisów Animator i proceduralnego ruchu do tej samej kości.
- **Odbiór:** motyl może zniknąć w dowolnej chwili, a NPC wraca do idle; brak teleporta i zasłaniania twarzy; reduced motion działa.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/storybook-people-2026-10-06/after-zdzislaw.png` — wygląd Zdzisława.
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — panel 3: styl portretów sąsiadów.
    - `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg` (wycinek R04, panel 2) — styl postaci w świecie.
  - Nie bierzemy: zasłaniania twarzy notesem; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: notes nieruchomy względem dłoni, fazy 200/250/1000/350 ms; motyl ≈ 0,22u, Zdzisław ≈ 1,45u; mruganie 100–140 ms co 3–7 s, niezsynchronizowane z innymi NPC; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4, r.12, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V04–V07, `Docs/Plan/WZORCE_INDEX.md`.

### T09 — autonomiczne życie NPC i obsada stacji

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka. **Zależności:** T07–T08. **Koszt:** M–L.
- **Pliki:** `GardenResidentActivity`, `GardenNavigation`, `CozyStationLayerBuilder`, mały kontrakt rezerwacji jeśli go brak.
- **Wykonaj:** stany z P04A, max 2 mocne czynności, lease stacji i bezpieczne zwalnianie; pracę dobieraj z istniejących miejsc. Nie naliczaj zasobów podczas dekoracyjnego zajęcia.
- **Odbiór:** 10 min obserwacji i 100 zmian zajęcia (zał.), zero zakleszczeń/zdublowanych slotów; brak zmian monet/plonów bez jawnej akcji graczki.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — stacje pracy: stół, rabaty, ławeczki, ścieżka do ganku.
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panele 1–2: mieszkańcy w świecie.
    - `Docs/Plan/Referencje/js-top1/storybook-people-2026-10-06/after-kolejka.png` — kolejka klientów przy straganie w JS.
  - Nie bierzemy: chodzenia przez rabaty/stół; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: ≤ 2 wyraziste czynności w kadrze naraz; chód 0,65–0,85 u/s, squash maks. 1,03/0,97; validator: ścieżki NPC nie przecinają bounds rabat i stołu; NPC nie nachodzą na siebie poza Y-sortem; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4 (P04A), r.12, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` V05, V06, `Docs/Plan/WZORCE_INDEX.md`.

### T10 — kompaktowy HUD i kadr

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, wyłącznie Codex 1 w Editor, Cursor przygotowuje kod. **Zależności:** T02, T06. **Koszt:** M.
- **Pliki:** `GardenNavigation`, `GardenHudFocus`, `GardenDrawerTouchLayout`, instalator UI, kamera.
- **Wykonaj:** dok 5 wejść w kolejności **Sklep, Spiżarnia, Urządź, Okolica, Album** (decyzja właściciela 15.10 11:12, biblia r.9.1); przypisz dotychczasowe funkcje (Pracownia, sąsiedzi, mapa, ustawienia) do tych wejść lub małego skrótu i pokaż właścicielowi; schowana środkowa Kronika, oddziel Rosa od wody, podpisy, SafeArea. Ustaw kadr przez kamerę/layout, nie skalowanie kwiatów.
- **Odbiór:** 390×844/540×960/320 szer./tablet, duży tekst, dach widoczny; przyciski nie nachodzą; stałe UI ≤20% Safe Area jako cel do pomiaru.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg`, `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`) — górne kapsuły (Mądrość zielona, monety złota, Rosa niebieska, zegar piaskowy), kremowy dok z piaskowym rantem i dużym promieniem.
    - `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json` — prostokąty HUD/doku przy 384×688, tolerancja ±6 px (skalować do 390×844).
    - `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png` (gra JS, 390×844) — rozmieszczenie HUD w obecnej grze.
    - `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-hud.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-844-hud.png`, `Docs/Plan/Referencje/js-top1/pastel-ui-2026-10-06/ogrod.png` — HUD JS na telefonie.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — UI kit: btn-*, panel-*, tab-on/off, ui-close, toast.
  - Nie bierzemy: wartości 17/10000/2 i angielskich etykiet; stałej belki Kroniki na środku; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: stałe UI ≤ 20% Safe Area, dach domu widoczny; cele dotyku ≥ 52 px (STYLE; biblia ≥ 48 — obowiązuje ostrzejsze); tekst ≥ 16 px / roboczy 18, kontrast ≥ 4,5:1; nagłówki Baloo 2, tekst Atkinson Hyperlegible Next (brak pliku Atkinson w repo — T51); dok = 5 wejść Sklep, Spiżarnia, Urządź, Okolica, Album (decyzja 15.10 11:12), kolejność od lewej, polskie etykiety, prostokąty wg LAYOUT ±6 px; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (decyzje 15.10 11:12), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.9, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.5, V08, `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`, `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json`, `Docs/Plan/WZORCE_INDEX.md`.

### T11 — wygodny dotyk i działania grupowe

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T03, T10. **Koszt:** M.
- **Pliki:** `GardenCameraGesture`, `GardenSelection`, istniejące akcje pielęgnacji, drawer UI.
- **Wykonaj:** pan/tap 12 dp, hold 350 ms, swipe >6 rabat, alternatywne duże przyciski, deduplikacja celów. ScrollRect/modal przechwytuje zdarzenia przed światem.
- **Odbiór:** tap, drag, drugi palec, pointer-cancel, brak zasobu w połowie gestu, obrót ekranu. 24 rabaty nie wymagają 24 osobnych potwierdzeń; brak przypadkowego zbioru podczas przewijania.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/pastel-ui-2026-10-06/czynnosci.png`, `Docs/Plan/Referencje/js-top1/storybook-panels-2026-10-06/after-czynnosci.png` — menu czynności przy rabacie (ergonomia R03, oryginału R03 brak).
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 1: szuflada przedmiotów nad dokiem, ogród widoczny.
    - `Docs/Plan/Referencje/T52/04-JS-threejs-ogrod-6-rabat.png` (gra JS, 390×844) — przycisk grupowy „Zbierz dojrzałe (8)”.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: cele ≥ 52 px, odstęp ≥ 8; przycisk grupowy pojawia się od 7. rabaty (06 r.5), nie nachodzi na dok; menu czynności nie zasłania wybranej rabaty; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.9 (P09B), `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.5, `Docs/Plan/WZORCE_INDEX.md`.

### T12 — dźwięki i reakcje oparte na zdarzeniach

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia. **Zależności:** T03, T05–T06. **Koszt:** M.
- **Pliki:** `GardenAudioFeedback`, `CozyVfxController`, `WorldBubbleUI`, tabela audio.
- **Wykonaj:** porównaj 19 źródłowych audio z 4 istniejącymi, podłącz brakujące potrzebne sygnały; pooling, limiter 4 głosów, niezależne suwaki, mute, cooldown. VFX nie nalicza nagród.
- **Odbiór:** nagranie/słuch na telefonie w T17; Editor potwierdza mapowanie i limity. Brak dźwięku nie uniemożliwia gry; 0 kosztów generacji, dopóki istnieją odpowiednie źródła.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — `weather-rain`, efekty pogody, ikony plonów do lotu do koszyka.
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 3: rytm kropli; serduszka tylko jako opcjonalny efekt.
    - `Docs/Plan/przydatne-z-repo.md` — §1: 13 efektów UI + 6 dotyku z repo JS.
  - Nie bierzemy: serduszek jako waluty/nagrody; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 8–12 kropli/gest, 300–500 ms; ≤ 96 aktywnych cząstek; zbiór: jedna reprezentatywna ikona leci do koszyka, reszta liczbą; mapa zdarzeń z `sfx.js`, ≤ 4 głosy, cooldown 80 ms; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.13, r.14, `Docs/Plan/przydatne-z-repo.md` §1, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.6, `Docs/Plan/WZORCE_INDEX.md`.

### T13 — tutorial i pierwsze trzy minuty

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia; polski review R. **Zależności:** T03, T06, T10–T11. **Koszt:** M.
- **Pliki:** istniejąca historia/nawigacja; źródła `onboarding.js`, `firstDay.js`, `tests/e2e/first-hour.mjs`.
- **Wykonaj:** start nowego profilu = **6 pustych rabat** (decyzja 15.10 11:12, F7 zamknięte): graczka sadzi pierwsze nasiona w samouczku; chronione obiekty T02 zostają w scenie, nowy profil nie wypełnia rabat kwiatami (np. `PrepareEmptyStart`). 4 etapy (posadź → podlej → zbierz → sprzedaj) i jednorazowa stokrotka 25 s, pomoc po bezczynności, pierwsza klientka Basia. Przygotuj UI sprzedaży; T14 kończy transakcję. Startować na osobnym nowym profilu.
- **Odbiór:** każdy etap przetrwa restart; pominięcie wskazówki nie blokuje gry; zwykła stokrotka zachowuje 15 min. Pełny odbiór tutorialu dopiero razem z T14.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`) — baner „Kronika ogrodu”, karta Haliny z portretem w ramce i dymkiem, wstęga i lista „Zadania sąsiedzkie” z naklejkami.
    - `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json` — prostokąty Kroniki (baner, karta, portret, dymek, lista), ±6 px.
    - `Docs/Plan/Referencje/js-top1/halina-reference-2026-10-06/after-misja-haliny.png`, `Docs/Plan/Referencje/js-top1/halina-reference-2026-10-06/after-list.png` — Kronika/list Haliny w JS.
    - `Docs/Plan/Referencje/js-top1/storybook-rewards-2026-10-06/after-halina.png` — nagroda od Haliny.
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — panel 1: karta zadań dnia z nagrodami.
  - Nie bierzemy: powtórzonych tekstów „Podlej róże” z R01, stale zasłoniętego dachu; nowej twarzy Haliny; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: portret Haliny identyczny z R01 (bez generowania nowej twarzy); układ Kroniki wg LAYOUT ±6 px (przeskalowany); tryb duży +25% bez obcięcia przy 320 px; start: 6 pustych rabat na nowym profilu (decyzja 15.10 11:12) — zrzut pierwszej klatki z 6 pustymi rabatami, potem po pierwszym sadzeniu; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/koncepcja-gry.md` §2, `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.6, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.5, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D11; decyzje 15.10 11:12), `Docs/Plan/WZORCE_INDEX.md`.

### T14 — pierwsza sprzedaż i stragan

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależność:** T13. **Koszt:** M.
- **Pliki:** `GardenCropInventory`, adapter straganu/UI; `stall.js`, `market.js`.
- **Wykonaj:** transakcja wybranej partii, klient Basia, jawna cena i liczba, quest/reward raz. Nie zmieniaj cen na 150/300 z planszy. Na początek podstawowy stragan, bez całego bazaru.
- **Odbiór:** posadź→podlej→zbierz→sprzedaj→reload; pieniądze zgadzają się co do monety; cancel i double-tap nie sprzedają ponownie.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 4: stragan z pasiastą markizą, sprzedawca w okienku, karty towaru w siatce w dolnym arkuszu, koralowe X.
    - `Docs/Plan/Referencje/js-top1/storybook-estate-2026-10-06/after-stragan.png`, `Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/after-stragan.png` (+ `-pusty`, `-320`, `-ciemny`, `-duzy-tekst`) — stragan w JS i jego stany.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `w7-stall-l1/l2/l3`, `stall`, `stall-bunting`, kosze plonów.
    - `Docs/Plan/koncepcja-gry.md` — §12: ta wizualizacja targu jest dobra.
  - Nie bierzemy: cen 150/300 z planszy (D11); nowego sprite'a straganu, gdy jest w A03; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: sprite straganu z A03/Inbox; cena i liczba jawne, karta ≥ 52 px; arkusz nie zasłania straganu; po pierwszej sprzedaży wskazówka pierwszej rozbudowy (koncepcja §2 p.5: zakup 7. rabaty, cena 40+40·k); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/koncepcja-gry.md` §2, §3, §12, `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.2, r.6, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D11; decyzje 15.10 11:12), `Docs/Plan/WZORCE_INDEX.md`.

### T15 — bezpieczeństwo zapisu i przerwania

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T03; wyłączna blokada `NativeGarden` poza T13/T14. **Koszt:** M.
- **Pliki:** `GardenSaveRepository`, `NativeGarden.OnApplicationPause`, testy migracji.
- **Wykonaj:** walidacja `.tmp`, hash, dobre `.bak`, deduplikacja pause/focus, przyszły schema bez resetu. Nie pisz nowego repozytorium zapisów. Sekrety/transakcje sklepu nie trafiają do jawnych logów.
- **Odbiór:** restart/kill przy każdym etapie, uszkodzenie głównego/tmp/bak, brak miejsca, zapis legacy, przyszły schema. Normalny profil ma identyczny SHA256 przed/po QA.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.17, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.3, `Docs/Plan/WZORCE_INDEX.md`.

### T50 — przeniesienie banku testów JS do Unity Test Framework

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; wysoka dla oracle czasu/zapisu; Codex 1 uruchamia lokalny UTF, Grok Bot batchmode w oddzielnej kopii. **Zależności:** T03, T15. **Koszt:** L.
- **Pliki:** `tests/garden-*.test.js`, `sprite25-*.test.js`, E2E/fixtury tylko odczyt; `Assets/Tests/EditMode`, `PlayMode`, testowe asmdef i fixtures; manifest parity w Docs/Evidence.
- **Wykonaj:** odczytaj bank około 200 źródłowych plików testowych (nie 200 asercji), zapisz plik→nazwane przypadki→reguła→C# test→zakres 1.0/po premierze. Przenieś wszystkie istotne przypadki 1.0 przed T16/T42; pozostałe wraz z portem dalszych modułów. Te same fixtures, seed, UTC i granice; EditMode dla czystej logiki, PlayMode dla UI/integracji. Rozstrzygnięte odstępstwa mają osobny test zamiast cichego usunięcia oracle.
- **Odbiór:** liczba plików i przypadków jawna, żadnej nieopisanej luki dotyczącej 1.0; deterministyczne porównanie JS/C#, migracje/save/duplikaty/catch-up, poprawny runner UTF i CI tego commita. Raport nie udaje wykonania przyszłych testów ani fizycznego telefonu. Stare 1476 porównań nie zastępuje portu tego banku.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.18, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.2–3, `Docs/Plan/przydatne-z-repo.md` §7, `Docs/Plan/WZORCE_INDEX.md`.

### T16 — pełny odbiór wycinka w Editorze

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, wysoka jako niezależny reviewer; M do obrazów. **Zależności:** T07–T15, T50. **Koszt:** M.
- **Pliki:** istniejące Evidence, fixtury, `Docs/Evidence/T16`.
- **Wykonaj:** G0–G3 z `06_QA_I_ODBIOR.md`, nowa konsola/log, pełne flow, powtórka 540×960 po ostatnim diffie.
- **Odbiór:** brak mieszania historycznych 1293 PASS z nowym wynikiem. Każdy błąd ma reprodukcję, zrzut i zadanie naprawy. Brak komponentów Evidence w zapisanej scenie produkcyjnej.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/WZORCE_INDEX.md` — wzorce każdego ekranu z kart T02–T15, T49, T52, T53.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: każdy ekran wycinka porównany ze swoimi wzorcami (`compare-*.png`); V01–V10 z 06; Gemini ≥ 8/10 na ekran przed pokazaniem właścicielowi; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md`, `Docs/Plan/WZORCE_INDEX.md`, `Docs/Plan/WZORCE_INDEX.md`.

### T17 — pierwszy aktualny Android i telefon

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia + właściciel O. **Zależność:** T16. **Koszt:** M.
- **Pliki:** istniejący build script/ustawienia, pakiet dowodów.
- **Wykonaj:** zbuduj nowy development ARM64 APK z nazwanym commitem, zainstaluj na dostępnym Androidzie za pomocą istniejącego procesu, wykonaj 20-minutowy scenariusz.
- **Odbiór:** faktyczny dotyk, słyszalność, safe area, background/kill/restart, temperatury i profiler; model/OS w raporcie. Bez telefonu oznaczyć G4 oczekujące, nie zastępować go emulatorem.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-hud.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-844-hud.png` — kadr telefonu w JS.
    - `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json` — strefy HUD/doku.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: zrzuty z fizycznego telefonu porównane z dowodami T10/T52 (te same proporcje kadru); safe area: HUD i dok nie wchodzą pod wycięcie/pasek; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.6, `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.19–20, `Docs/Plan/WZORCE_INDEX.md`.

## F2 — dane i pełna alpha

### T18 — pełny katalog i brakujące pola

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T17, T06. **Koszt:** M.
- **Pliki:** `GardenRulesSource.json`, `GardenSpeciesCatalog`, `GardenProgressionSourceData`; eksport danych.
- **Wykonaj:** 66 rekordów, 100 poziomów, soil/climate/dew/color/storyOnly; pełny raport 66×6 grafiki oraz brakujących upraw; na 1.0 aktywne tylko 22 ID z r.10, pozostałe zachowane jako dane przyszłych aktualizacji. Napraw teksty U+FFFD z historycznego eksportu.
- **Odbiór:** 0 zgubionych ID, pola i liczby zgodne z przypiętym JS; nowy gatunek dopiero po kompletnym flow, nie przez sam wpis w menu.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/6eda4cd5de7003fd4f2436e69972ce2e68a07200d2eebb602e135fc324da56da.png` (A04: części zwierząt, pozy Haliny, fazy roślin) — fazy roślin bud/ready/weak/dead.
    - `Docs/Plan/ikony-i-assety-do-uzycia/05abb3423dbc1900a510cad885ae8f8e124ce1cb4f55b84d04f78ad44059dad1.png` (A01: ikony sprite25) — ikony roślin i nasion.
  - Nie bierzemy: faz z twarzami; redukcji do 4 faz (D10).
  - Kryteria mierzalne: raport 66×6: każdy stan ma obraz albo oznaczony brak; 0 twarzy; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D07, D10), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.3, r.10, `Docs/Plan/PLAN_PRODUKCJI/dane/rosliny.csv`, `Docs/Plan/WZORCE_INDEX.md`.

### T19 — szybki i deterministyczny czas offline

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T15, T18. **Koszt:** L.
- **Pliki:** `GardenCultivationClock`, reguły/history/time fixtures.
- **Wykonaj:** chunked >15 min, budżet 2 ms/klatkę, podział po zdarzeniach, cursor i seed; analityka tylko z dowodem zgodności. Zachowaj źródłowy limit 72 h.
- **Odbiór:** 15 min/24h/72h/7d, cofnięcie czasu i restart w środku; wynik równy oracle; monety i licznik zbiorów nie rosną offline; profil urządzenia bez długiego blokowania startu.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.17.2, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.3, `Docs/Plan/WZORCE_INDEX.md`.

### T20 — pogoda zastępcza, cache i bezpieczniki

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T19. **Koszt:** M–L.
- **Pliki:** adapter pogody, `GardenCultivationClock`; `weatherEngine.js`, `forecast.js`, `seasons.js`, `crises.js`.
- **Wykonaj:** deterministyczny region/day seed, ważność cache 6 h, timeout 2500 ms, maksymalnie 1 kryzys / 72 h, darmowa obrona. Realne deszcz→słońce: zachowaj bonus jakości i garnuszek 30 min (zał. w zakresie 20–40), jeden eventId, wybór 1 nawozu/nasiona/kropli, bez ponownej wypłaty i bez udawania realnego zdarzenia w fallbacku. Odtwarzaj historyczne segmenty bez zapytań sieciowych dla każdego kroku.
- **Odbiór:** offline/GPS odmowa/timeout/zmiana regionu/restart; ta sama data daje ten sam fallback. Prawdziwe komercyjne API czeka na T35, nie blokuje prototypu.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/storybook-help-weather-2026-10-06/after-pogoda.png` (+ `-ciemna`, `-duzy-tekst`, `after-region.png`) — panel pogody i regionu w JS.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — ikony weather-sun/rain/fog/frost/snow.
  - Nie bierzemy: udawania prawdziwej pogody w fallbacku; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: oznaczenie „pogoda ogrodowa” w trybie zastępczym; ikony pogody z A02, czytelne w 48 px; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.7.1, r.13, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D16, D22), `Docs/Plan/WZORCE_INDEX.md`.

### T21 — parcele i kamera większego ogrodu

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T11. **Koszt:** M.
- **Pliki:** `GardenExpansion`, `GardenNavigation`, dane layoutu i reguły ziemi.
- **Wykonaj:** dwie parcele na 1.0, źródłowy koszt 900 i maks. 24 gruntowe; po premierze parcele 3–4 oraz pojemność 40, ścieżki i camera bounds; bez dotykania bazowych 6 rabat / 36 kwiatów. Nie importuj automatycznie 40 pól z `land.js`.
- **Odbiór:** ceny par 40…360, łączny koszt 1800, zakup raz, rollback/anulowanie/reload; rośliny nadal czytelne na telefonie; dodatkowe 16 po premierze ma własną symulację cen, bez przycinania legacy >24.
- **Wzorce (obowiązkowe):**
  - **NADRZĘDNE od 15.10 15:12 — `Docs/Plan/Architektura_mapy_v3/` (ZATWIERDZONE):** parcele, bramy i ścieżki wg `architektura-mapy-v3.png`; kamera i zoom wg `skala-v3.md` §3: zoom 1,0 start/praca, 1,4 maks. przybliżenie, 0,25 Całość (cała mapa 48×136 j.), przy zoomie ≥ 0,45 kamera trzyma się działki 1 (margines 2 kratek), poniżej płynne przejście w Całość; dotknięcie miejsca = przejazd 350 ms; dotknięcie kłódki = warunek odblokowania; mgła ok. 600 ms. Ceny i poziomy parcel z planu (2: 900/poz. 8, 3: 2600/poz. 13, 4: 5500/poz. 19).
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg` — bazowa parcela pozostaje bez zmian.
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) + `Docs/Plan/Referencje/wycinki/05-R07-mapa-moj-ogrod-dom-haliny.jpg` — panel 2: „Mój Ogród” z góry, płoty jako granice parcel.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: kadr bazowych 6 rabat identyczny z T52; kamera pokazuje 6–10 czytelnych rabat (biblia r.5); nowe parcele poza chronionym rdzeniem; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5 (P05A), `Docs/Plan/koncepcja-gry.md` §7, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D09), `Docs/Plan/WZORCE_INDEX.md`.

### T22 — dom, szklarnia i realne koszty

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; scenę zapisuje wyłącznie Codex 1. **Zależności:** T18, T21, T49. **Koszt:** L.
- **Pliki:** dane budynków/importer warstw; `house.js`, `greenhouse.js`, `renovation.js`.
- **Wykonaj:** na 1.0 dom L1–L2 i szklarnia L1/4; po premierze dom L3–L4 oraz szklarnia 6/8. Warstwy domu i style obu budynków przez maski z T49; przenieś potwierdzone ceny 420/950/2400 i wymagania poziomów 5/9/15; walidacja gatunku i klimatu przed posadzeniem.
- **Odbiór:** ceny domu 400/1500/4000 i prestiż 1/1,3/1,7/2,2, wymogi poziomów, brak nakładania dachów, profil zachowuje warianty. Zamknięcie animacji remontu nie cofa transakcji.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/16c7663f800617ccb9d99de609374e5966cbe68cf3ee47b9e4c3f6ec9f405970.png` (A05: warstwy domu L1–L4) — warstwy domu L1–L4.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `w7-greenhouse-l1/l2/l3`, `gold-house-l2`.
    - `Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/` (`after-dom*.png`, `after-dobudowki*.png`, `after-style*.png`) — dom i rozbudowy w JS.
    - `Docs/Plan/Referencje/js-top1/storybook-estate-2026-10-06/after-szklarnia-1.png` … `-3.png` — szklarnia.
    - `Docs/Plan/Referencje/T52/02-R04-panel2-halina-dom-rabaty.jpg` (wycinek R04, panel 2) — dom z gankiem i dachem z terakoty.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: dom ≥ 1/3 szerokości kadru (T52), brak nakładania dachów; warstwy domu wyrównane (przesunięcie 0 px między warstwami); style przez maski T49; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, r.8, `Docs/Plan/koncepcja-gry.md` §6, `Docs/Plan/PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md`, `Docs/Plan/WZORCE_INDEX.md`.

### T23 — fabuła, sąsiedzi i cele

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; review R wysoka do tekstów. **Zależności:** T14, T18. **Koszt:** L.
- **Pliki:** `GardenStoryBook`, `GardenChronicle`, `GardenNeighborOrders`, `GardenJournalView`; story/quests/goals/neighborChains.
- **Wykonaj:** mapowanie 14 chapterId; na 1.0 aktywuj pierwsze 6 rozdziałów i poziomy 1–25, resztę po premierze; 3 cele, docelowo 12 kamieni i 30 kartek; źródłowe dialogi plus oznaczone dodatki. Tabela claim flag i istniejących nagród.
- **Odbiór:** pierwszy/ostatni rozdział, częściowy progress, reload, duplikat claim, brak permanentnej utraty serii za przerwę. Portret Haliny nie zmienia tożsamości.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`) — Halina i Kronika.
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — panel 3 „Moi Sąsiedzi”: portret w kole, postęp relacji, prezent, przycisk „Odwiedź”.
    - `Docs/Plan/Referencje/js-top1/neighbor-avatars-2026-10-06/` (`after-*.png`, `gallery.png`) — awatary sąsiadów w JS.
    - `Docs/Plan/Referencje/js-top1/halina-reference-2026-10-06/after-pelny-list.png` — pełny list Haliny.
  - Nie bierzemy: nazw/relacji z planszy jako reguł („Pan Jan Znajomy 1/5”); nowej twarzy Haliny; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: Halina identyczna z R01; każdy sąsiad ma awatar z istniejącego zestawu; duży tekst bez obcięcia; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4, r.6, `Docs/Plan/koncepcja-gry.md` §5, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (O06), `Docs/Plan/WZORCE_INDEX.md`.

### T24 — pełna symulacja i strojenie ekonomii

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; koordynator uruchamia bank JS. **Zależności:** T18–T23. **Koszt:** M.
- **Pliki:** kopia narzędzia `garden-sim.mjs`, fixtury i raport balance; bez zmian w web master.
- **Wykonaj:** 100 seedów×3 profile×90 dni dla zakresu 1.0: 22 gatunki, 24 gruntowe + 4 szklarniowe, dom L2, 2 parcele i proste łowienie; realne akcje, ceny, woda, stres, stragan. Pozostałe gatunki i miejsca otrzymują nowy przebieg przy aktualizacji. Porównaj płatny nawóz z bezpłatną ścieżką, nie kosmetyczny model z biblii jako dowód całego balansu.
- **Odbiór:** powtarzalne wyniki D1/3/7/14/30/90 P10/50/90; brak ekonomicznej blokady bez płatności i brak zysku offline; każda zmiana ceny z diffem/regułą i migracją.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.3, `Docs/Plan/PLAN_PRODUKCJI/dane/`, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (O09), `Docs/Plan/WZORCE_INDEX.md`.

### T25 — kuchnia, piwniczka, warsztat

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T23; ponowne strojenie T24 po zmianie. **Koszt:** L.
- **Pliki:** `GardenWorkshopView`, dane receptur; kitchen/cellar/bouquets.
- **Wykonaj:** start→proces→gotowe→odbierz; zużycie partii jakości, jawne brakujące składniki, anulowanie zgodne ze źródłem. Wykorzystaj istniejące bukiety, nie pisz ich drugi raz.
- **Odbiór:** przetwórstwo kończy się po offline, lecz produkt i monety nie odbierają się same; double claim daje 0; każda receptura ma dostępne źródło składników.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` (R06) — panel 2: „Przepisy kulinarne” jako karta książki ze składnikami.
    - `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05) — panel 4: warsztat — stół, materiały x/y, przycisk „Wytwórz”.
    - `Docs/Plan/Referencje/js-top1/storybook-pantry-2026-10-06/` (`after-kuchnia*.png`, `after-piwniczka*.png`, `after-bukiety*.png`) — kuchnia/piwniczka/bukiety w JS.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — słoiki, kosze, przetwory.
  - Nie bierzemy: literówek z planszy („Mied z ogrodu”); buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: brakujące składniki jako x/y, przycisk nieaktywny przy braku; karty ≥ 52 px, tekst ≥ 16 px; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.2, `Docs/Plan/koncepcja-gry.md` §3, `Docs/Plan/WZORCE_INDEX.md`.

### T26 — urządzenie i dekoracje

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia, lokalny Editor. **Zależności:** T06, T21–T22. **Koszt:** M.
- **Pliki:** istniejący edytor ogrodu lub mały adapter, dane dekoracji; decorCollections/house.
- **Wykonaj:** gotowe ławki/płot/latarnia/pergola, preview, kolizje, zatwierdzenie, anulowanie i jeden krok cofnięcia. Chronione rabaty/stół nie są ruchomymi dekoracjami.
- **Odbiór:** wyjście bez zatwierdzenia nie pobiera waluty; reload odtwarza wygląd; fontanna nie blokuje przejścia; status kolekcji pochodzi z save.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 1: tryb „Urządź” — szuflada dekoracji nad dokiem, ogród widoczny.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — ławki, płoty, latarnie, pergola, staw, donice (warianty default/sage).
    - `Docs/Plan/Referencje/js-top1/storybook-decor-2026-10-06/after-urzadzanie.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-przymiarka.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-decor_layouts.png` — przymiarka i układy w JS.
  - Nie bierzemy: fontanny i postaci z R04 panel 1 jako obowiązkowego elementu; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: przy otwartej szufladzie ogród zajmuje ≥ 60% ekranu; podgląd (ghost), kolizje, chronione rabaty/stół nieprzesuwalne; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.9, `Docs/Plan/koncepcja-gry.md` §6, `Docs/Plan/WZORCE_INDEX.md`.

### T27 — mapa, wyprawy i las bez awatara

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T21, T23. **Koszt:** M–L.
- **Pliki:** UI mapy i adaptery places/villageMap/walk/tripTicket.
- **Wykonaj:** 7 punktów wsi, 10 źródłowych miejsc wypraw, mgła i timer, dotykowe zbieranie z punktów. Import trail-* oraz istniejących ilustracji.
- **Odbiór:** niedostępna lokacja wyjaśnia warunek; powrót zawsze możliwy; brak ruchu awatara; nagroda tylko raz po odbiorze, czas po reload zgodny.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) + `Docs/Plan/Referencje/wycinki/05-R07-mapa-moj-ogrod-dom-haliny.jpg` — panel 2: mapa wsi — etykiety w dymkach, rzeka, dróżka, domki.
    - `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05) — panel 2: spacer po lesie — dymki znalezisk (bez postaci).
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `trail-*` (birch, fog, hill, meadow, mountain, orchard, stream).
  - Nie bierzemy: postaci idącej po mapie; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 7 punktów z polskimi etykietami w dymkach; mgła nad zablokowanymi, przycisk powrotu zawsze widoczny; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/koncepcja-gry.md` §4, `Docs/Plan/WZORCE_INDEX.md`.

### T28 — album, kolekcje i dostępność treści

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T18, T23, T26. **Koszt:** M.
- **Pliki:** `GardenJournalView`, kolekcje; album/journal/plural źródłowe.
- **Wykonaj:** odkryte gatunki, zwierzęta, polaroidy; dynamiczny licznik zamiast 14/40; duży tekst, rodziny ramek z plansz, polskie odmiany.
- **Odbiór:** każda karta wskazuje regułę unlock; odkrycie przetrwa zmianę nazwy/pliku; brak U+FFFD; 1/2/5/12/22 formy poprawne.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/storybook-2026-10-06/R02-album-and-ui.png` (R02) — Album: dwukolumnowe botaniczne karty z dużymi obrazami (układ wybrany przez właściciela).
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — panel 4: „Kolekcje” z zakładkami, sylwetki nieodkrytych.
    - `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05) — panel 1: polaroidy wspomnień.
    - `Docs/Plan/Referencje/js-top1/storybook-tabs-2026-10-06/after-album.png`, `Docs/Plan/Referencje/js-top1/pastel-ui-2026-10-06/album.png` — album w JS.
  - Nie bierzemy: licznika 14/40 jako wartości; tekstów „gracza z psem”; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 2 kolumny (1 przy dużym tekście); licznik wyliczany z katalogu; sylwetka + wskazówka dla nieodkrytych; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.9.2, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D11; decyzje 15.10 11:12), `Docs/Plan/WZORCE_INDEX.md`.

### T51 — polska lokalizacja i odmiana plural.js

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia; Codex 1 integruje tabelę PL w Editor; review R według daty. **Zależności:** T10, T13, T18. **Koszt:** M.
- **Pliki:** `src/core/garden/plural.js`, `tests/plural.test.js` i stringi modułów tylko odczyt; istniejący adapter tekstów lub tabela PL Unity Localization; tests i font stack.
- **Wykonaj:** wyeksportuj teksty z kontekstem/parametrami, stabilne klucze, UTF-8. Port funkcji plural dokładnie z repo, bez prostego „końcówka 2–4”. Przykłady: 0/1/2/4/5/11/12/14/21/22/25/101/112, format czasu, liczb i cen sklepowych. PL dla wszystkich aktywnych ekranów 1.0; teksty przyszłych modułów oznaczone odłożone. Duży tekst +25%, Atkinson i fallback ze znakami ąćęłńóśźż.
- **Odbiór:** oracle JS/C# bez różnic w przeniesionych przypadkach, brak U+FFFD i surowych kluczy na ekranie; wszystkie stringi 1.0 z tabeli, brak obcięcia 390×844/540×960 i 320 szer. Przed piątkiem review Codex, od 16.10 Claude; bez dobudowy wersji EN.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md` — Baloo 2 700–800 dla nagłówków, Atkinson Hyperlegible Next dla tekstu, ≥ 16 px, kontrast 4,5:1.
    - `Docs/Plan/Referencje/js-top1/storybook-settings-2026-10-06/after-duzy-tekst.png`, `Docs/Plan/Referencje/js-top1/storybook-settings-2026-10-06/after-waski-320.png` — duży tekst i 320 px w JS.
    - `Docs/Plan/Referencje/js-docs/GARDEN_STORYBOOK_DIRECTION_2026-10-06.md` — typografia.
  - Nie bierzemy: angielskich tekstów z plansz.
  - Kryteria mierzalne: polskie znaki ąćęłńóśźż w obu krojach; brak obcięcia przy 320/390/540 i +25%; plik fontu Atkinson dodany z licencją (w repo jest tylko `Assets/Fonts/Baloo2-Bold.ttf`); kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.22, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.5, `Docs/Plan/WZORCE_INDEX.md`.

### T45 — łowienie przy strumieniu przed premierą

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka dla reguł; Codex 1, średnia dla integracji UI w Editor. **Zależności:** T11, T15, T27. **Koszt:** M dla 1.0, L dla późniejszej przystani.
- **Pliki:** UI stawu/strumienia, dane 3 ryb do albumu, istniejące pond/stream i rekwizyt wędki.
- **Wykonaj:** F2/1.0: od M5 i rozdziału 3 (zał.) proste miejsce przy strumieniu, bez budowy pełnej przystani. Dotykowy zarzut, branie 1500 ms i tryb bez pośpiechu; wpis ryby w albumie po odbiorze lub wypuszczeniu, bez konieczności kontroli postaci. Po premierze pełna przystań M24/r.10/koszt 3000 + materiały z r.5 oraz osobno wystrojony mostek/handel rybami.
- **Odbiór:** trzy kompletne ryby i zapis albumu, dotyk/audio/reduced motion, brak kary za nietrafienie, powrót do ogrodu i reload bez duplikacji. Obecny wariant przechodzi playtest T40. Bez nowego budynku jako warunku wejścia do minigry.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` (R06) — panel 3: staw z liliami, spławik, karty ryb z gwiazdkami.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `trail-stream`.
  - Nie bierzemy: nagłówka „Fish”, postaci z wędką; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 3 karty ryb w albumie; sygnał brania widoczny 1500 ms, tryb bez pośpiechu; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/koncepcja-gry.md` §12, `Docs/Plan/WZORCE_INDEX.md`.

## F3 — beta i pierwsze nowe miejsce

### T29 — pasieka i łąka zapylaczy

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T24–T28, T40. **Koszt:** M–L.
- **Pliki:** apiary/pollinators/hybridization dane i adaptery, istniejące ule/łąka/miód.
- **Wykonaj:** najpierw porównaj istniejący `apiary.js` z propozycją r.5; opisuj różnice. Podepnij odblokowanie, ręczny odbiór miodu/wosku, kwiaty i grafikę.
- **Odbiór:** pełny koszt→animacja→produkcja→odbiór→przepis→reload; brak automatów zarabiających poza sesją. Pierwsza nowa lokacja dopiero po G5 z T40.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `beehive`, `bd-meadow-cool/warm`.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — miód (`*miod`).
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: ul i łąka z A03, bez generowania; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/koncepcja-gry.md` §13, `Docs/Plan/WZORCE_INDEX.md`.

### T30 — tygodniowy rytm i wystawy

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T23–T24, T28. **Koszt:** M.
- **Pliki:** bazaar/exhibitions/festyn, UI i kalendarz.
- **Wykonaj:** niedziela≠co 7 dni od założenia; wagi jury 35/25/20/10/10, raz naliczane wpisowe i nagroda; sezonowy festyn co 4. wydarzenie.
- **Odbiór:** zmiana czasu/strefy/ponowna instalacja z save nie duplikuje nagrody; wydarzenie powraca; popyt liczony raz.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` (R06) — panel 1: „Festiwal kwiatów” — wstęga, girlanda lampionów, stoisko z szyldem, karty nagród.
    - `Docs/Plan/Referencje/js-top1/storybook-pantry-2026-10-06/after-wystawy.png` — wystawy w JS.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `festival-garland`, `stall-bunting`.
  - Nie bierzemy: odliczania „znika na zawsze”/FOMO, tekstu „Event-exklusive”; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: brak licznika presji czasu; wydarzenie wraca; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.7, `Docs/Plan/koncepcja-gry.md` §9, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D14), `Docs/Plan/WZORCE_INDEX.md`.

### T31 — zwierzęta i spokojne minigry

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Codex 1, wysoka dla animacji; Grok Build (zapas: Cursor), średnia dla reguł (dwa podzadania bez wspólnych plików). **Zależności:** T09, T25, T28. **Koszt:** L.
- **Pliki:** istniejące zwierzęta/animatory; animals/minigames/riddles, części w7-an-1.
- **Wykonaj:** w 1.0 pies-kompan (powitanie, siad, węszenie, głaskanie) i gotowy królik; po premierze kura/owca z gotowych części i ptaki według inwentaryzacji. Po premierze użyj 6 wyeksportowanych źródłowych minigier, usuń płatne losowanie, dodaj opcję bez presji czasu.
- **Odbiór:** kontakt łap/dzioba, ograniczona liczba akcji, brak smutku karzącego nieobecność, żadnego dochodu offline; Koło z trwałym wynikiem i jawnymi szansami.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05) + `Docs/Plan/Referencje/wycinki/06-R05-pies-buda-plot.jpg` — panel 3: brązowy puszysty pies z czerwoną obrożą, buda, miski, kość w dymku, karmnik z ptakami.
    - `Docs/Plan/Referencje/js-top1/storybook-animals-2026-10-06/` (`after-kroliki.png`, `after-kury.png`, `after-owce.png`, `after-zagrody.png`, `after-krolik-glaskanie.png`) — zwierzęta w JS.
    - `Docs/Plan/ikony-i-assety-do-uzycia/6eda4cd5de7003fd4f2436e69972ce2e68a07200d2eebb602e135fc324da56da.png` (A04: części zwierząt, pozy Haliny, fazy roślin) — części kury i owcy `w7-an-1`.
  - Nie bierzemy: postaci karmiącej psa; serduszek jako waluty; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: pies ≈ 0,45u (≈ 1/3 wysokości NPC), czerwona obroża; głaskanie 150/250/600/200 ms; zwierzęta, w tym pies, wyłącznie w tej karcie, w jej miejscu w planie (decyzja 15.10 11:12); BRAK sprite'a psa w repo Unity i w zwierzętach JS (kura/królik/owca) — źródło grafiki ustalić przy starcie T31; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator. Walidator `LayoutValidator` (EditMode) obowiązkowy dla tej karty.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D28, decyzje 14.10: pies, 15.10 11:12: zwierzęta tylko w T31), `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.4, r.12, `Docs/Plan/koncepcja-gry.md` §13, `Docs/Plan/WZORCE_INDEX.md`.

### T32 — ogród po długiej przerwie

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), średnia; R do tekstów. **Zależności:** T19–T20, T23. **Koszt:** M.
- **Pliki:** returnInvitation/reminders/dailyLeaves źródłowe, ustawienia powiadomień, tryb urlopowy.
- **Wykonaj:** opt-in, maksymalnie 2 powiadomienia dziennie łącznie według koncepcji; wszystkie powody dzielą limit, cisza w godzinach 22–9, brak utraty serii; urlop blokuje nowe kryzysy, nie przyznaje premii.
- **Odbiór:** odmowa zgody nie blokuje gry; powrót po 7 dniach bez kary i lawiny wydarzeń; przerwane powiadomienie nie zmienia salda.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/storybook-rewards-2026-10-06/after-dymek.png` — dymek powitania.
    - `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`) — karta Haliny jako forma powitania po przerwie.
  - Nie bierzemy: komunikatów obwiniających za nieobecność.
  - Kryteria mierzalne: jedna karta powitania, bez lawiny wydarzeń; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.7, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D23), `Docs/Plan/WZORCE_INDEX.md`.

### T33 — mistrzostwo i ujścia monet D90+

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia. **Zależności:** T24, T28, T30. **Koszt:** M.
- **Pliki:** rozszerzenie postępu/albumu, dane P03B/P07B.
- **Wykonaj:** 66 gatunków, srebro/złoto/diament, renowacje rynku i kolejne edycje; jednorazowe transakcje, bez resetu ogrodu i inflacji nagród.
- **Odbiór:** D90+ ma cel przy pełnym domu i 24 polach; koszt nie daje się odsprzedać z zyskiem; wszystkie nowe liczby potwierdzone symulacją.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.7.2, `Docs/Plan/koncepcja-gry.md` §16, `Docs/Plan/WZORCE_INDEX.md`.

### T34 — optymalizacja Built-in i atlasów

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, maksymalna; lokalny profiler V. **Zależności:** T17, T18, T26, T31. **Koszt:** L.
- **Pliki:** `GardenSpriteAtlasPrebuild`, `PaintedPlant`, `QuietGround`, polityka FPS/import.
- **Wykonaj:** zmierz baseline; UI/NPC najpierw; kwiaty tylko z bezpiecznym przeliczeniem UV. ASTC A/B, pooling, 60 FPS aktywnie / 30 FPS po 5 s, brak wymuszonej migracji do URP.
- **Odbiór:** realne 20 min na telefonie, brak dryfu pamięci, brak pogorszenia konturu i lokalnych UV; raport klatek i energii, nie deklaracja na podstawie targetFrameRate.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - zaakceptowane dowody T52/T10/T53 (Docs/Evidence) — kadr przed atlasowaniem jako wzorzec pikselowy.
  - Nie bierzemy: pogorszenia konturu i lokalnych UV.
  - Kryteria mierzalne: ten sam seed/kamera: różnica w obszarze maski ΔE < 2, kontur identyczny; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.19, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.4 (pixel-diff), `Docs/Plan/WZORCE_INDEX.md`.

## F4 — usługi i wydanie

### T35 — backend i warunki prawdziwej pogody

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka; koordynator K. **Zależności:** T20, T40; decyzja O02 przed komercjalizacją. **Koszt:** M–L.
- **Pliki:** osobny minimalny serwis pogody/config, adapter klienta i instrukcja utrzymania.
- **Wykonaj:** sprawdź istniejące konta/usługi, quota, licencję; cache regionów, timeout i limity, tajne klucze poza aplikacją. Nie aktywuj płatnej usługi bez zgody właściciela.
- **Odbiór:** awaria/limit/niepoprawna odpowiedź uruchamia fallback; brak nieskończonych retry; monitoring i procedura wyłączenia; jawny koszt albo brak aktywacji.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.17.3, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D16, O02), `Docs/Plan/WZORCE_INDEX.md`.

### T36 — wspólne IAP i weryfikacja

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), maksymalna; niezależny review R. **Zależności:** T15, T24, T35 i O04. **Koszt:** L.
- **Pliki:** adapter Unity IAP 5.4.4, serwer entitlement, store product config.
- **Wykonaj:** na 1.0 paczki nawozu 5/15/40 (obok darmowych źródeł: Halina co kilka dni, garnuszek tęczy T20, reklama T37 1–3/dzień — wszystkie dają ten sam przedmiot) i pierwszy styl domu/szklarni; po premierze Karnet sezonowy i miesięczny Klub Ogrodniczki z r.11. Transakcja raz, walidacja serwerowa, odtworzenie trwałych zakupów, refund, pending, wygasanie i 48 h łaski gdy dotyczy. Ceny z API sklepu.
- **Odbiór:** sandbox obu sklepów, podwójny callback, brak sieci, reinstall, zwrot; nie przyznawać zakupów na podstawie samego callbacku UI; własność transakcji jednoznaczna.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — panel 4: siatka kart produktów, cena z monetą, koralowe X.
    - `Docs/Plan/Referencje/js-top1/storybook-tabs-2026-10-06/after-sklep.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-shop_seeds.png` — sklep w JS.
  - Nie bierzemy: cen z planszy; płatnej losowości; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: cena z API sklepu; karty ≥ 52 px; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.11, `Docs/Plan/koncepcja-gry.md` §14, §16, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D14, D21), `Docs/Plan/WZORCE_INDEX.md`.

### T37 — dobrowolne reklamy, zgody i Koło

**Zakres:** 1.0 według r.10; rozszerzenie tej karty po premierze.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T31, T35, O04. **Koszt:** M–L.
- **Pliki:** adapter reklam, UMP/prywatność UI, źródłowe ads/adProvider.
- **Wykonaj:** na 1.0 jedna oferta 1 nawozu za film, 1–3 razy/dzień i wspólny licznik z dawnym plant_rush; bez bezpośredniego skracania 4 h. Koło i inne placementy po premierze. Dotychczasowy Mock jako tryb testowy; CanRequestAds, privacy options, ATT tylko gdy dotyczy. Reward po zweryfikowanym completion i idempotentnym ID. Żadnych interstitiali.
- **Odbiór:** w 1.0 odmowa/timeout/no-fill/powtórzony callback, 1 nawóz raz, wspólny cap i brak automatycznego skrótu. Po premierze darmowe Koło bez reklam i szanse 100%; żadnej płatnej losowości. Rzeczywisty SDK i wersja zapisane w raporcie.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif` (R07) — panel 1: zielony przycisk odbioru nagrody.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — btn-green/gold i stany disabled/pressed.
  - Nie bierzemy: pełnoekranowych reklam (D14, decyzja 14.10).
  - Kryteria mierzalne: oferta zawsze dobrowolna, przycisk zamknięcia ≥ 52 px; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.11.1, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D14), `Docs/Plan/WZORCE_INDEX.md`.

### T38 — opcjonalna chmura i odzyskiwanie

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), maksymalna. **Zależności:** T15, T35–T36. **Koszt:** L.
- **Pliki:** adapter tożsamości, cloud save, ustawienia konta.
- **Wykonaj:** local-first, logowanie dostępne/odmowa, rewizje i CAS, backup konfliktu, wybór całego zapisu; nie sumuj monet. Tożsamość międzyplatformowa wymaga jawnego linkowania.
- **Odbiór:** dwa urządzenia, offline, konflikt, reinstalacja i przywracanie zakupów; brak obowiązkowego konta dla ogrodu. Prawo do zakupu oddzielone od wyboru zapisu.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.17.3, `Docs/Plan/WZORCE_INDEX.md`.

### T39 — prywatność, licencje i usuwanie danych

**Zakres:** wersja 1.0.

- **Autor:** Grok Build (zapas: Cursor), wysoka, review R; treści zatwierdza właściciel. **Zależności:** T06, T35–T37. **Koszt:** M.
- **Pliki:** manifest pochodzenia, ekran ustawień, dokumenty prywatności/support.
- **Wykonaj:** wszystkie assety, audio i fonty; usuń unknown z wydania; w 1.0 kasowanie lokalnego ogrodu i odpowiednia prywatność. Gdy aktualizacja T38 wprowadzi tworzenie konta, odrębne usuwanie konta i ścieżka WWW dla Google Play; przywracanie zakupów, linki i ID wsparcia, lista SDK i brak Runtime AI.
- **Odbiór:** kompletna ścieżka użytkownika na obu platformach, deklaracje sklepowe zgodne z ruchem sieciowym. Brak dowodu pochodzenia blokuje konkretny asset, nie zostaje przykryty ogólną nazwą folderu.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/storybook-settings-2026-10-06/` (`after-dzwiek.png`, `after-wyglad.png`, `after-wygoda.png`, `after-zapis.png`, `after-waski-320.png`, `after-ciemny.png`) — ekran ustawień w JS.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: każdy przełącznik podpisany, ≥ 52 px; usuwanie danych z potwierdzeniem; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.23, `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (D17), `Docs/Plan/WZORCE_INDEX.md`.

### T40 — playtest docelowych odbiorczyń

**Zakres:** wersja 1.0.

- **Autor:** właściciel O, Codex średnia do analizy; review M opcjonalnie. **Zależności:** T17, T23, T28, T45. **Koszt:** M.
- **Pliki:** scenariusz testu, anonimowe notatki i backlog.
- **Wykonaj:** 5 osób, zadania z rozdziału 28, bez podpowiadania działania; notuj czas i pomyłki. Nie wysyłaj zaproszeń bez polecenia.
- **Odbiór:** 4/5 kończy pierwszą sprzedaż bez pomocy (cel zał.); lista najczęstszych barier naprawiona i sprawdzona. G5 poprzedza szeroką rozbudowę i monetyzację.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.28, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md`, `Docs/Plan/WZORCE_INDEX.md`.

### T41 — iOS, podpisy i urządzenie

**Zakres:** wersja 1.0.

- **Autor:** Codex 1, średnia + właściciel O. **Zależności:** T34, T39, T40. **Koszt:** M–L.
- **Pliki:** konfiguracja builda, pipeline macOS/Xcode, sekrety podpisywania poza repo.
- **Wykonaj:** sprawdź dostępne środowisko iOS/chmury i aktualne wymagania; przygotuj TestFlight i test fizycznego iPhone’a. Brak Maca lub podpisu jest jawną blokadą dystrybucji; pozostałe prace mogą trwać.
- **Odbiór:** safe area/audio/background/restore/odmowy na urządzeniu; plik IPA i commit/hash; nie oznaczaj emulacji 390×844 jako PASS na iPhonie.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/js-top1/2026-09-28/light-375-hud.png`, `Docs/Plan/Referencje/js-top1/2026-09-28/light-844-hud.png` — kadr telefonu.
  - Kryteria mierzalne: zrzuty z fizycznego iPhone'a zgodne z dowodami T10/T52; HUD poza wycięciem; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.20, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md` r.6, `Docs/Plan/WZORCE_INDEX.md`.

### T42 — release candidate i komplet materiałów

**Zakres:** wersja 1.0.

- **Autor:** Grok Bot K + Codex 1 średnia; review R/O. **Zależności:** T16–T17, T24, T28, T30–T32, T34–T37, T39–T41, T43, T45, T49–T51 w zakresie 1.0. **Koszt:** M.
- **Pliki:** release manifest, checklisty, opisy sklepów, aktualne nagrania.
- **Wykonaj:** zamroź zakres, zapewnij migrację z poprzedniego builda i audyt funkcji; wszystkie bramki G0–G6 na tym samym commicie. Funkcje odłożone wyłączone, niepokazywane jako gotowe.
- **Odbiór:** zielone CI i właściciel otrzymuje konkretne pliki do akceptacji. Publikacja oddzielnie po jego zgodzie, bez automatycznego merge.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/Referencje/T52/07-owner-ref.jpg`, `ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg` (R01, kopia: `Docs/Plan/Referencje/T52/01-R01-halina-kronika-ogrodu.jpg`), `ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif` (R04) — kierunek stylu zrzutów do sklepu.
  - Nie bierzemy: makiet podawanych jako zrzut gry (DIR).
  - Kryteria mierzalne: materiały sklepowe = prawdziwe zrzuty buildu RC; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.20, `Docs/Plan/PLAN_PRODUKCJI/06_QA_I_ODBIOR.md`, `Docs/Plan/Referencje/js-docs/GARDEN_STORYBOOK_DIRECTION_2026-10-06.md`, `Docs/Plan/WZORCE_INDEX.md`.

### T43 — obsługa awarii i pierwszej aktualizacji

**Zakres:** 1.0: procedura i flagi; obsługa aktualizacji po premierze.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T35, T39, T40. **Koszt:** M.
- **Pliki:** flagi funkcji, support/runbook, wersjonowana konfiguracja.
- **Wykonaj:** przećwicz wyłączenie wadliwej funkcji, zachowaj podstawowy ogród; kopia konfiguracji, alarm kosztu, konflikt starego zapisu; przygotuj pierwszy bezpieczny update.
- **Odbiór:** rollback funkcji nie traci przedmiotów; offline nadal działa; wsparcie nie publikuje tokenów i pełnych zapisów; wersja i stan są jednoznaczne.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.21, `Docs/Plan/WZORCE_INDEX.md`.

## F5 — kolejne miejsca, po wynikach beta

### T44 — herbaciarnia i współpraca z sąsiadami

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia; polskie teksty: R. **Zależności:** T25, T29, T40. **Koszt:** M.
- **Pliki:** istniejące przepisy/sąsiedzi, dane odblokowania, pergola/stół/herbata.
- **Wykonaj:** scenariusz i koszty z rozdziału 5, przygotowanie naparu, spotkanie NPC bez awatara, efekt uważności bez przewagi ekonomicznej.
- **Odbiór:** składniki mają źródło, proces/odbiór/reload poprawne, miejsce pasuje do parceli; assety z repo, generacja tylko wykazanego braku.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `w7-or-2-pergola-*`, `w7-or-2-table-*`, herbaty (`chamomile-tea`, `mint-tea`, `herbal-blend`).
    - `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif` (R06) — panel 2: karta książki dla przepisu naparu.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: miejsce z gotowych assetów, generacja tylko wykazanego braku; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/koncepcja-gry.md` §16, `Docs/Plan/WZORCE_INDEX.md`.

### T46 — leśna polana i Kajtek

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), średnia; R do tekstów. **Zależności:** T27, T32, T40. **Koszt:** M.
- **Pliki:** istniejące wyprawy/kronika, map/forest/mushrooms/Kajtek.
- **Wykonaj:** 20-minutowa wyprawa, 3 jawne punkty zbioru, sezonowe przedmioty, spotkanie NPC i historia miejsca.
- **Odbiór:** każdy przedmiot ma użycie, gra nie wymaga spaceru awatarem, zapis wyprawy przetrwa pauzę; gotowe źródła użyte jako pierwsze.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif` (R05) — panel 2: las — krzak jagód, grzyby, wiewiórka, dymki zbioru.
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `mushrooms-forest`, `trail-*`.
    - `Docs/Plan/ikony-i-assety-do-uzycia/05abb3423dbc1900a510cad885ae8f8e124ce1cb4f55b84d04f78ad44059dad1.png` (A01: ikony sprite25) — ikony zbiorów.
  - Nie bierzemy: postaci spacerującej; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: 3 jawne punkty zbioru w dymkach; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/WZORCE_INDEX.md`.

### T47 — młyn i wzgórze pogody

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), wysoka. **Zależności:** T20, T25, T35, T45. **Koszt:** L.
- **Pliki:** receptury, pogoda i wydarzenia, warstwy młyna i trail-hill/sundial.
- **Wykonaj:** źródło ziarna przed mąką, proces 3→1 / 15 min jako założenie; prognoza 24 h, odwołanie do tego samego garnuszka tęczy z T20, ruch koła/wiatraczka.
- **Odbiór:** nie ma martwych receptur, tęcza 20–40 min, jeden claim/weatherEventId, danym pogodowym towarzyszy pochodzenie i fallback; brak fałszywej pogody „u Ciebie” w trybie zastępczym.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `trail-hill`, `sundial`, `wheat-sheaf`.
    - `Docs/Plan/ikony-i-assety-do-uzycia/ff2afcb037605a94fd126b6f913014247934bc14e9f291232cad53758a7b0e45.png` (A02: UI kit, HUD/Kronika, pogoda, plony, narzędzia) — ikony pogody.
  - Nie bierzemy: buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: koło/wiatraczek jako warstwa animacji istniejącego budynku; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, r.13, `Docs/Plan/WZORCE_INDEX.md`.

### T48 — oranżeria, motylarnia i sezonowe paczki

**Zakres:** po premierze — aktualizacja.

- **Autor:** Grok Build (zapas: Cursor), wysoka dla animacji, średnia dla danych; M/O do odbioru. **Zależności:** T22, T28–T30, T34, T43. **Koszt:** L.
- **Pliki:** rozszerzenie szklarni/albumu, istniejące warstwy szklarni L3 i motyla, konfiguracja sezonu.
- **Wykonaj:** miejsce z rozdziału 5, ekspozycja bez nowych slotów ponad 8, kolekcja 5 motyli, małe paczki sezonowe P21A; każdy pakiet ma osobny branch.
- **Odbiór:** urządzenie utrzymuje budżet, kompletne odblokowanie i reload, żadnych treści „znikających na zawsze”, plany kolejnych paczek powstają dopiero po pomiarze mocy produkcyjnej.
- **Wzorce (obowiązkowe):**
  - Bierzemy z:
    - `Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png` (A03: ozdoby, budynki, stragany, mapa, złote warianty) — `w7-greenhouse-l3`.
    - `Docs/Plan/Referencje/js-top1/storybook-estate-2026-10-06/after-szklarnia-3.png` — szklarnia L3 w JS.
  - Nie bierzemy: treści „znikających na zawsze”; buzie/oczy na roślinach, owocach i kroplach (D03); dziewczynka/awatar gracza i jej garderoba (D01, D02, D20); liczby, ceny i teksty z makiet (17/10000/2, 150/300, angielskie podpisy, literówki — D11).
  - Kryteria mierzalne: ekspozycja bez nowych slotów ponad 8; kontur nowych grafik `#5c3d2e` (tolerancja istniejących `#5b3a22`–`#6a4126`, D27), światło z lewej-góry, cień kontaktowy alfa ≤ 0,28 (biblia r.8), kolory UI z tokenów `Docs/Plan/Referencje/js-docs/STYLE_BIBLE_v1.md`.
  - Samokontrola przed pushem (obowiązkowa): otwórz każdy plik z tej listy; render kadru (MCP `unity_editor`/`unity-pipeline` `screenshot` albo Camera.Render do PNG) obok wzorców; checklista PASS/FAIL dla każdego kryterium z tej sekcji (maks. 4 iteracje, `PROMPT_VISUAL_LOOP`); tam, gdzie kryterium jest mierzalne na scenie — test EditMode `LayoutValidator` (bounds w świecie/kamerze). Do dowodów `compare-*.png` (po lewej gra, po prawej wzorzec). Końcową ocenę Gemini (≥ 8/10) robi koordynator.
- **Dokumenty:** `Docs/Plan/PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md` r.5, `Docs/Plan/WZORCE_INDEX.md`.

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
