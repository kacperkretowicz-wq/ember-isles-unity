# STAN PROJEKTU — Mój Ogródek (Unity)

> **Czytaj najpierw ten plik.** Aktualizuj go przy każdej zmianie statusu karty lub nowej decyzji właściciela.
> Ostatnia aktualizacja: 15.10.2026 09:35 (Europe/Warsaw), Grok Bot (koordynator) — incydent PC offline, stos B na starej bazie, plan F1, nowe zasady.

## Bieżąca faza
**M0 - zabezpieczony start.** T01 (#1), T06 (#2), T02 (#5) i T49-logika (#4) scalone do main. Import Inbox lokalny (1063 PNG) bez zmian. W toku: T03 (Grok Build, wznowione) i T49-Editor (Codex 1). Następne: T04/T05. Baseline T02 (authored-before.png) na listę tak/nie 19:30.
Kredyty Unity AI w M0: 0 wydanych (saldo 997).
**15.10 rano:** grupa A (#8, #12, #14, #15, #10) czeka na akceptację właściciela; stos B (#17–#24) jest HOLD do przebazowania (F1). Szczegóły w sekcji niżej.

## 15.10.2026 — incydent, stara baza stosu B, plan F1 (Grok Bot)

### Incydent 15.10 rano
- PC BOK-016 był offline ok. **08:28–09:10** (Europe/Warsaw). Koordynator **nie wysłał alertu**, właściciel sam to zauważył. W tym czasie modele na PC nie pracowały i nie dało się pobrać zrzutów.
- Przyczyna braku alertu: nie było cyklicznego health checku z natychmiastowym powiadomieniem.

### Stos B na starej bazie
- Stos B: **#17 T07 → #18 T08 → #19 T09 → #20 T10 → #21 T11 → #22 T12 → #23 T13 → #24 T14** oraz cloud agent **T15 (bc-40854cb0)** wyrosły ze **starego main bez T52 (#12) i T04 (#14)**.
- Skutek: ich zrzuty/filmy pokazują stary, nieuporządkowany ogród z dziewczynką; po scaleniu grupy A będą konflikty (`MojOgrodekSprite.unity`, `CozyPlayerWork.cs`/`CozyWorkInstaller.cs` usuwane w T04, `NativeGarden.cs`, `GardenActionCommit.cs`).
- Pełna ocena: `ocena-15-10.md` (koordynator), zadania F1–F7.

### Plan naprawy F1
1. Akceptacja właściciela grupy A: **#8 T03, #12 T52, #14 T04, #15 T05** (+ #10 T49 po obejrzeniu par).
2. Scalenie w kolejności #8 → #12 → #14 → #15 (→ #10), każdy po zielonym `ci`.
3. Przebazowanie #17…#24 (i T15) na nowy main: konflikty rozwiązuje Codex 1, sekwencyjnie, jeden operator Editora.
4. Ponowne nagranie dowodów T07–T14 na nowym ogrodzie bez dziewczynki; kadr T10 liczony od nowa na układzie T52.
- Do tego czasu (bez decyzji właściciela): F2 (usunięcie `AgentScripts/T10*.cs` z #20) i F3 (jeden klip animacji na akcję w #17/#18) — Codex 1 od 09:20.

### Nowe zasady (od 15.10)
- **Sprawdź bazę przed każdą kartą:** nowa karta startuje z aktualnego `origin/main` albo z gałęzi, która zawiera wszystkie wcześniejsze karty z planu (T52/T04 itd.). Koordynator weryfikuje `git merge-base` przed zleceniem; stackowanie na gałęzi bez wymaganych kart jest zabronione.
- **Health check co 30 min:** PC online, procesy modeli żyją, logi rosną, limity. Przy awarii (PC offline, agent zawieszony, limit) **natychmiastowy alert do właściciela**, bez czekania na pytanie.
- Dowody wizualne kart oceniane przez Gemini, zanim trafią do właściciela.

### Stan PR (15.10, 09:35)
| PR | Karta | Gałąź | Stan |
|---|---|---|---|
| #8 | T03 podlewanie/zbiór | grok/t03-akcje-bez-awatara | grupa A, czeka na akceptację; brak zrzutu ziemi (F6) |
| #10 | T49 maski (Editor) | codex/t49-editor | grupa A, czeka na obejrzenie par |
| #12 | T52 układ ogrodu | codex/t52-uklad-ogrodu | grupa A, decyzja wizualna właściciela |
| #14 | T04 bez dziewczynki | codex/t04-bez-awatara | grupa A, po #8 i #12 |
| #15 | T05 krople bez twarzy | codex/t05-krople-bez-twarzy | grupa A, po #14 |
| #13 | STAN 23:32 (docs) | coord/stan-2130 | otwarty, nie scalać (zastąpiony tym wpisem) |
| #17 | T07 Basia | codex/t07-basia-czynnosci | stos B, HOLD; F3 w toku (Codex 1) |
| #18 | T08 Zdzisław | codex/t08-zdzislaw | stos B, HOLD; F3 w toku (Codex 1) |
| #19 | T09 życie NPC | codex/t09-zycie-npc | stos B, HOLD do F1 |
| #20 | T10 HUD i kadr | codex/t10-hud-kadr | stos B, HOLD; F2 w toku (Codex 1) |
| #21 | T11 dotyk/grupa | grok/t11-dotyk-grupowy | stos B, HOLD do F1 |
| #22 | T12 dźwięki | codex/t12-audio-reakcje | stos B, HOLD do F1 |
| #23 | T13 samouczek | grok/t13-tutorial | stos B, HOLD do F1 (+ pytanie F7) |
| #24 | T14 stragan | grok/t14-sprzedaz | stos B, HOLD do F1 |
| — | T15 zapis (cloud agent bc-40854cb0) | — | na starej bazie, do przebazowania w F1 |

### Stan modeli (15.10, 09:35)
- **Codex 1:** F2 + F3 (od 09:20) w żywym Editorze; jedyny operator Editora. Rano limit tygodniowy ~86% — pilnować.
- **Codex 2:** wolny (zapas).
- **Grok Build:** T14 skończony (#24); wstrzymany do F1 (nowe karty dopiero na nowej bazie).
- **Cursor 2/3, cloud agents:** T15 (bc-40854cb0) na starej bazie; nowych zleceń brak do F1.
- **Gemini:** ocena wizualna grupy A (fallback `gemini-3-flash-preview`, 3.8-flash daje 503).
- **Claude:** logowanie właściciela po południu 15.10.

## Status kart
| Karta | Nazwa | Status |
|---|---|---|
| T00 | prywatne repo GitHub, LFS i CI dla Unity | **zrobione** (bez ochrony gałęzi — brak GitHub Pro; testy w CI działają; build Android odłożony) |
| T01 | zabezpieczenie pracy i aktualne reguły | **zrobione** – PR #1 scalony (squash) 14.10 |
| T02 | ochrona 6 rabat, 36 kwiatów i stołu | **zrobione** – PR #5 scalony (squash) 14.10; CI zielone; baseline authored do potwierdzenia właściciela ; **baseline zaakceptowany 14.10 tylko jako ochrona techniczna** - uklad sceny do poprawy w T52 |
| T03 | akcje bez zależności od postaci | w toku – PR #8, CI PlayMode ponowione; wizual na tak/nie |
| T04 | usunięcie pozostałości awatara z produkcji | do zrobienia |
| T05 | krople i rośliny bez twarzy | do zrobienia |
| T06 | masowy import wszystkich zatwierdzonych assetów 2D do Inbox | narzędzie + paczka Inbox w main (PR #2, #9); integracja w grze → T53 |
| T49 | konwersja masek i shader przebarwiania | logika w main; Editor w PR #10 (A/B właściciela); CI swap-fix 473d40a |
| T52 | porzadek ukladu ogrodu (spojna skala, rozmieszczenie wg koncepcji, usuniecie zbednych obiektow) | **wysoki priorytet** - Codex 1 w Editorze zaraz po T49-Editor; zrzuty przed/po do akceptacji wlasciciela |
| T53 | integracja 1063 assetow z Inbox w calej grze (katalog, mapowanie do roslin/dekoracji/UI, prefaby) | do zrobienia - po LFS PR i T52; Grok Build: katalog/dane i testy, Codex 1: prefaby/scena |
| T07 | Basia, pełna czynność i powrót dłoni | do zrobienia |
| T08 | Zdzisław i drugie pełne zachowanie | do zrobienia |
| T09 | autonomiczne życie NPC i obsada stacji | do zrobienia |
| T10 | kompaktowy HUD i kadr | do zrobienia |
| T11 | wygodny dotyk i działania grupowe | do zrobienia |
| T12 | dźwięki i reakcje oparte na zdarzeniach | do zrobienia |
| T13 | tutorial i pierwsze trzy minuty | do zrobienia |
| T14 | pierwsza sprzedaż i stragan | do zrobienia |
| T15 | bezpieczeństwo zapisu i przerwania | do zrobienia |
| T50 | przeniesienie banku testów JS do Unity Test Framework | do zrobienia |
| T16 | pełny odbiór wycinka w Editorze | do zrobienia |
| T17 | pierwszy aktualny Android i telefon | do zrobienia |
| T18 | pełny katalog i brakujące pola | do zrobienia |
| T19 | szybki i deterministyczny czas offline | do zrobienia |
| T20 | pogoda zastępcza, cache i bezpieczniki | do zrobienia |
| T21 | parcele i kamera większego ogrodu | do zrobienia |
| T22 | dom, szklarnia i realne koszty | do zrobienia |
| T23 | fabuła, sąsiedzi i cele | do zrobienia |
| T24 | pełna symulacja i strojenie ekonomii | do zrobienia |
| T25 | kuchnia, piwniczka, warsztat | do zrobienia |
| T26 | urządzenie i dekoracje | do zrobienia |
| T27 | mapa, wyprawy i las bez awatara | do zrobienia |
| T28 | album, kolekcje i dostępność treści | do zrobienia |
| T51 | polska lokalizacja i odmiana plural.js | do zrobienia |
| T45 | łowienie przy strumieniu przed premierą | do zrobienia |
| T29 | pasieka i łąka zapylaczy | do zrobienia |
| T30 | tygodniowy rytm i wystawy | do zrobienia |
| T31 | zwierzęta i spokojne minigry | do zrobienia |
| T32 | ogród po długiej przerwie | do zrobienia |
| T33 | mistrzostwo i ujścia monet D90+ | do zrobienia |
| T34 | optymalizacja Built-in i atlasów | do zrobienia |
| T35 | backend i warunki prawdziwej pogody | do zrobienia |
| T36 | wspólne IAP i weryfikacja | do zrobienia |
| T37 | dobrowolne reklamy, zgody i Koło | do zrobienia |
| T38 | opcjonalna chmura i odzyskiwanie | do zrobienia |
| T39 | prywatność, licencje i usuwanie danych | do zrobienia |
| T40 | playtest docelowych odbiorczyń | do zrobienia |
| T41 | iOS, podpisy i urządzenie | do zrobienia |
| T42 | release candidate i komplet materiałów | do zrobienia |
| T43 | obsługa awarii i pierwszej aktualizacji | do zrobienia |
| T44 | herbaciarnia i współpraca z sąsiadami | do zrobienia |
| T46 | leśna polana i Kajtek | do zrobienia |
| T47 | młyn i wzgórze pogody | do zrobienia |
| T48 | oranżeria, motylarnia i sezonowe paczki | do zrobienia |


## Ustalenia z właścicielem (kuballo / kacperkretowicz-wq)
1. **Wymaganie: całkowity brak dziewczynki** (ani postać gracza, ani mieszkanka). Gracz działa dotykiem, bez awatara. T01 wykazał pozostałość w starej scenie; usunięcie runtime pozostaje T04.
2. **Wszystkie ~700 assetów 2D zatwierdzone** do importu (`Docs/Plan/brakujace-assety.md`), masowo narzędziem z menu „Ogrodek AI” (T06).
3. **Grok Bot koordynuje** kolejkę i **scala PR-y do main tylko po zielonym CI**.
4. **Decyzje tak/nie właściciela**: dni robocze 9:10 i 17:10, 5–8 pytań, miniatury przy rzeczach wizualnych.
5. **Codex 1** — jedyny operator edytora Unity. **Codex 2/3** — zapas na limity, nigdy równolegle w edytorze.
6. **Grok Build** — port logiki JS→C#, testy, polskie teksty. Nie dotyka sceny.
7. **Cursor** — zastępstwo/pomoc (właściciel będzie miał 3 stanowiska Cursor, jedno z Grokiem przez Cursor — do eksperymentów).
8. **Recenzja kodu**: Codex do czwartku 15.10, od piątku 16.10 Claude.
9. **Gemini = „oczy”**: ocena zrzutów i nagrań.
10. **Unity AI** — tylko sprite'y i dźwięki (bez kodu i animacji).
11. **Bez twarzy na roślinach.** Kontur `#5c3d2e`.
12. **Bez reklam pełnoekranowych (interstitial)** — *do potwierdzenia*.
13. Na PC BOK-016: **autoweryfikacja wyłączona, „zawsze zezwalaj” włączone** — agenci pracują tylko w folderach projektu, bez usuwania bez kopii.
14. **Praca nocna dozwolona**; jeśli PC jest wyłączony → logika/testy/buildy na komputerze Grok Bota i w GitHub Actions; zadania edytorowe czekają.
15. **GitHub Pro nie kupiony** → brak ochrony gałęzi main (dyscyplina: merge tylko po zielonym CI).
16. Gatunki spoza 22 z wersji 1.0 zostają w danych, ukryte flagą, odblokowywane w aktualizacjach.

17. **(14.10, lista 19:30)** Baseline T02 zaakceptowany wylacznie jako ochrona techniczna. Wlasciciel: scena wyglada jak rano - losowe ustawienie, rozne skale, zbedne obiekty. Porzadek ukladu = karta T52 (Codex 1, przed/po do akceptacji).
18. **Podlewanie:** ziemia po podlaniu widocznie ciemnieje (mokra) i przesycha z czasem; **mozna przelac** rabate - widoczny efekt i konsekwencja dla rosliny (T03, Grok Build).
19. **Reklamy:** tylko dobrowolne za nagrode, bez pelnoekranowych.
20. **Pies z czerwona obroza zostaje** w wersji 1.0.
21. **Limit rabat w 1.0 = 24.**
22. **Karnet sezonowy i Klub Ogrodniczki poza 1.0**, ukryte flaga do czasu testow.
23. **1063 zaimportowane grafiki** commitujemy do repo przez Git LFS (osobny PR) i integrujemy w calej grze (T53). Wlasciciel ma licencje na wszystkie assety; Codex 1 moze tworzyc wlasne narzedzia edytora.

## Kluczowe ścieżki (PC BOK-016)
- **Kopia repo z T00 (historyczna kopia startowa):** `C:\Users\kretowicz_k\Documents\ember-isles-unity-clean` → https://github.com/kacperkretowicz-wq/ember-isles-unity (prywatne, `main`).
- **Żywy projekt otwarty w edytorze:** `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity` (od T01: `origin`=ember-isles-unity; dawny origin zachowany jako `web-archive`; praca na gałęziach codex/t01-stan-lokalny i codex/t06-import-assetow). To jest aktywny folder roboczy, bez przenoszenia Editora na kopię T00.
- **Kopia zapasowa:** `C:\Users\kretowicz_k\Documents\ember-unity-backup-14-10.zip` (bez Library/Temp/Logs/obj/Builds/source-snapshot).
- **Plan:** `Docs/Plan/` w repo (oryginał: `Desktop\Mój ogródek`). Stara gra webowa: repo `ember-isles` (ostatni commit `ef5bec0`).
- CI: `.github/workflows/ci.yml` (GameCI, Unity 6000.6.5f1).

## Zasada CI - oszczedzanie minut GitHub Actions (od 14.10.2026)

- Limit darmowy: 2000 min/miesiac dla prywatnego repo. Minuty sa prawie zuzyte.
- **Przed kazdym pushem agent uruchamia testy Unity lokalnie na PC** (Unity 6000.6.5f1, batchmode) na zywym projekcie lub w kopii `C:\Users\kretowicz_k\Documents\ember-isles-unity-clean`:
  `Unity.exe -batchmode -nographics -projectPath <projekt> -runTests -testPlatform EditMode -testResults <plik>.xml`  (PlayMode analogicznie, `-testPlatform PlayMode`). Wynik (liczba testow / bledow) wpisz w opis PR.
- Na zywym projekcie, gdy edytor jest otwarty, uzyj kopii clean (Unity nie otworzy dwa razy tego samego projektu).
- CI: brak przebiegu na push do main; PR tylko z Docs/** lub *.md nie odpala Unity; drafty nie odpalaja Unity; na PR tylko EditMode. PlayMode: etykieta `playmode` na PR albo reczny workflow_dispatch.
- Pracuj na drafcie PR, oznacz jako ready dopiero gdy lokalne testy przeszly. Nie pushuj co commit - grupuj zmiany.

## Otwarte pytania
- Rozstrzygnięte zleceniem właściciela T01: pracujemy w żywym folderze, origin wskazuje ember-isles-unity.
- Build Android w CI — odłożony (wymaga pliku .ulf / UNITY_LICENSE dla unity-builder).
- Rozstrzygniete 14.10: brak reklam interstitial, tylko rewarded.
- GitHub Pro (ochrona gałęzi) — na razie nie.
- Codemagic / Mac do iOS — później (T41).

### 14.10.2026 — Codex 1, T02
**Aktualny status T02: PR #5 do main, implementacja i lokalne EditMode 7/7 PASS; podpis baseline'u i CI oczekują.** Tabela koordynatora opisuje rozpoczęcie T02; szczegółowy aktualny wynik zapisano w tym wpisie.
- Fetch origin i gałąź codex/t02-ochrona-ogrodu od origin/main f27de85 (T01 scalony). Koordynator scalił T06 PR #2 do main 1f1495a w trakcie pracy T02; lokalna baza kodu T02 nadal f27de85, bez merge/rebase. Nieśledzone Inbox/Inbox.meta oraz Docs/AssetImport/t06-*.json nie są usuwane ani commitowane. Dodatkowe pliki usług Unity poza T02 pozostają lokalnie.
- Zakres własności: Assets/Editor/SceneAutoFixer.cs, CozyAssetPostprocessor.cs, Assets/AgentScripts/ProtectedGarden, Assets/Tests/EditMode/T02ProtectedGardenTests.cs, AgentScripts/T02*, Docs/Evidence/T02 i ten wpis. Operator otwartego Unity: tylko Codex 1, Unity CLI/Pipeline, PID 17636, 6000.6.5f1. Model sesji bez zmiany konfiguracji; 0 kredytów i pakietów.
- Manifest z zapisanej sceny Edit Mode: 43 korzenie (6 rabat, 36 kwiatów, stół), potomne renderery i wszystkie parenty; GlobalObjectId/GUID/path, sprite, local/world transforms, PPU/pivot i hashe meta 215 współdzielonych tekstur/faz. Guard obejmuje parenty i nieaktywne fazy katalogu. Brak/uszkodzenie manifestu blokuje normalizację importów.
- Menu Ogrodek AI/Ochrona ogrodu/dry-run i Apply weryfikuje baseline, raportuje pominięcia i nie zapisuje sceny. Stary masowy SceneAutoFixer.Apply pozostaje zablokowany do podpisu właściciela/odbioru T02. Nie wykonano opaque rig installera ani rollbacku sceny.
- Nowe dowody: Docs/Evidence/T02/README.md, manifest, dry-run/apply i lokalne EditMode. Proponowany baseline: authored-before.png, obecna zapisana scena SHA256 a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50. Authored-before/after po dwukrotnym Apply identyczne bajtowo (SHA256 4ecc0f32850c80278582d8f50905996285af5993da4b6674aa4bc6b0546e6530). Kompilacja completed/failed=false, Edit Mode/dirty=false. Historyczny T01 kadr obejrzano; fazy Play Mode nie zastępują authored baseline'u.
- Odbiór właściciela baseline'u OCZEKUJE; review i CI na końcowym PR także. Obecność wycofanej postaci w zapisanej scenie pozostaje T03/T04, twarze kropli T05. Nie deklarujemy odbioru telefonu, produkcyjnych licencji ani pełnego ukończenia M0.
- Finalne lokalne EditMode 7/7 PASS (T01 1 + T02 6), 38.91 s: 0 chronionych zmian po dry-run/Apply/ponownym Apply, ochrona parentów/potomków/215 importerów, reimport stołu, uszkodzony manifest, raport i odrzucenie driftu bez rollbacku. Raport: 394 pozycje sceny + 2149 importów/kompensacji. Wyniki w editmode-tests-final.json; compilation.json i scenes-final.json potwierdzają kompilację i dirty=false.
- PR #5: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/5 do main. Commit implementacji 7528d3f, gałąź wypchnięta; baseline wskazany w PR do podpisu. CI nie wystartowało przy konflikcie dokumentacji z T06; ten commit uzgadnia dokument bez merge, wynik końcowego HEAD do sprawdzenia. Nie scalono PR ani nie wypchnięto main.

## Dziennik

### 14.10.2026 20:40 - Grok Bot (koordynator)
- Scalone squash: PR #9 Inbox LFS (d04044d, CI zielone, bez sceny) oraz PR #7 STAN docs (5a4bb7, CI zielone).
- Otwarte: PR #8 T03 (EditMode 25/25; PlayMode CI ponowione po fail; zmiana widoczna — ziemia/podlewanie — na listę tak/nie); PR #10 T49-Editor (A/B właściciela; CI wcześniej PlayMode PASS na d70a062; Codex dopchnął 473d40a zachowanie swap runnera, nowy CI w toku).
- PC BOK-016 online: Unity PID 17636; Codex 1 na codex/t52-uklad-ogrodu (T52 cleanup layout, scena lokalnie brudna); Grok Build idle po fixie T03 (grok-t03-fix.log).
- Nie zlecono T04/T05 — czekamy na zielone CI #8 i decyzję wizualną.
- Kredyty Unity AI: bez zmian w tej rundzie.

### 14.10.2026
- Plan Astry oceniony (7,5 → 8,5), poprawki wprowadzone; plan przechodzi 36 kontroli spójności.
- T00: kopia zapasowa zip; czysta kopia; nowe prywatne repo `ember-isles-unity` z nową historią (commit `6975c4e`), LFS (537 obiektów, ~40 MB), .gitignore/.gitattributes (UnityYAMLMerge), szablon PR, plan w `Docs/Plan`.
- CI dodane (`14356fa`) po nadaniu zakresu `workflow`; poprawka miejsca na dysku (`2bc0b89`).
- Ochrona gałęzi niemożliwa (prywatne repo bez Pro).
- Sekrety `UNITY_EMAIL`, `UNITY_PASSWORD` ustawione przez właściciela; `UNITY_LICENSE` brak (brak pliku .ulf).

- **Decyzja właściciela:** build Android w CI odłożony — job tylko ręcznie (workflow_dispatch). Testy EditMode/PlayMode w CI działają i aktywują licencję Personal samym `UNITY_EMAIL`+`UNITY_PASSWORD` (bez .ulf). Na razie projekt ma 0 testów. Nie zajmujemy się teraz `UNITY_LICENSE`.
- CI: `permissions: checks: write` (raport testów), `free-disk-space` przed obrazem Unity.
- CI zielone na `7d131de` (run 38566151558, po ponowieniu): pierwsza próba padła na kodzie 137 (brak pamięci na runnerze) — przy powtórce ponowić joby (`gh run rerun --failed`).

## Jak przejąć pracę (dla nowego agenta)
1. Przeczytaj ten plik, potem `Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md` i kartę, którą bierzesz z `03_PLAN_WYKONAWCZY.md`.
2. Sprawdź `gh run list` (CI) i otwarte PR-y. Nie pracuj na `main` — gałąź `t<NN>-krotki-opis`, PR z szablonem.
3. Edytor Unity: tylko Codex 1. Inni — kod/dane na gałęziach, bez sceny i prefabów.
4. Nic nie usuwaj bez kopii; nie przepisuj historii; nie wysyłaj wiadomości w imieniu właściciela.
5. Po skończeniu: zaktualizuj status karty i Dziennik w tym pliku w tym samym PR.
### 14.10.2026 — Codex 1, T01
- Operator: wyłącznie Codex 1, model sesji bez zmiany konfiguracji. Blokady: AGENTS.md, UNITY_RULES.md, SceneAutoFixer.cs, Assets/Tests, Docs/STAN_PROJEKTU.md, Docs/Evidence/t01-*, Docs/Handoff/t01-*; T06 osobno Assets/Editor/importer, Inbox i jego testy. Nie blokujemy całego repo.
- Root i otwarty Editor potwierdzone: żywy ember-unity, Unity 6000.6.5f1, PID 17636. Start HEAD ef6423f, branch unity/port-2026-10-13; 489 plików w commicie bezpieczeństwa b41b91b. Ten commit przechowuje lokalną pracę i nowe pliki, nie został wysłany do starego repo.
- Kopia odtwarzalna: C:/Users/kretowicz_k/Documents/ember-unity-t01-backup-20261014/source-complete.zip (1617 istniejących plików, SHA256 792c0c1f2fafd056d4d4b0ee6cd2807a74a707527c2a87a4c318baaefdb8ba0e); history.bundle zachowuje całą lokalną historię. Branch backup/t01-before-sync. Odtworzenie: rozpakować zip do nowego folderu; historię sklonować z bundle. Nie nadpisywać otwartego projektu.
- Remote unity przemianowany na origin; dawny origin zachowany jako web-archive. Fetch wykonany. Nowa gałąź codex/t01-stan-lokalny oparta na origin/main; historia webowa nie jest scalana. Porównanie bajtów po normalizacji LFS: repo T00 zawierało już prawie cały bieżący kod i grafikę; odzyskano brakujące dokumenty planu/CI z main. W PR trafiają aktualne reguły, zabezpieczenie i dowody, bez bezpośredniego push main.
- Stare sprzeczne AGENTS/UNITY_RULES zachowane w Docs/Handoff/t01-history; aktualne zasady: bez awatara, bez twarzy roślin/owoców/kropel. SceneAutoFixer.Apply blokuje przed mutacją do odbioru T02. To nie pełne wykonanie T02/T04/T05.
- Editor zastano w Play Mode. Zapisano t01-scene-before.png oraz t01-game-before.png, następnie zatrzymano Play Mode. Nie zapisano runtime do sceny.
- Świeża kompilacja ukończona bez błędów C#. Konsola zawiera osobne problemy usług UnityConnect/AI Assistant (Token Exchange / odświeżanie rozmów), więc nie deklarujemy konsoli wolnej od wszystkich błędów usług. Nie wydano kredytów.
- Dodano test blokady starego auto-fix oraz test ładowania sceny 6/36 na osobnym profilu; wyniki poniżej po wykonaniu. Pełny odbiór wizualny i brak dziewczynki w runtime pozostają T02–T05.
- Nowe wyniki T01: EditMode 1/1 PASS (blokada Apply), PlayMode 1/1 PASS (6 rabat/36 kwiatów, izolowany zapis), recompile completed/failed=false. Zrzut wykazał istniejącą dziewczynkę w historycznej scenie: do usunięcia w T04, nie udajemy wdrożenia. CI oczekuje na PR.

- CI próba 38568880343: Linux Unity przerwany sygnałem Killed/exit 137 przed testami i bez XML. Zmiana ogranicza job workers do 2, wyłącza niezamówione code coverage i grafikę w testach. coverageEnabled=false jest wspieraną opcją GameCI v4 (action.yml); testy nadal obowiązkowe, Android nadal odłożony. Następny run weryfikuje hipotezę, nie deklarujemy PASS przed wynikiem.

- Próba CI 38570130929 wykazała błąd GameCI CLI v0.1.72: Unknown argument noCoverageEnabled mimo udokumentowanego inputu akcji. Wycofano ten input; zachowano -nographics i -job-worker-count 2. Testy nie zostały pominięte.

### 14.10.2026 — Codex 1, T06
- Menu Ogrodek AI > Import assetów (+ alias Import Ember 2D do Inbox). Editor-only importer: pinned source catalog, dry-run, weryfikacja hash oryginału/PNG, import po jednym pliku, zatrzymanie/wznowienie, idempotentne aliasy z zachowaniem GUID/meta. Sprite Single/Bilinear/Uncompressed, brak mipmap i NPOT rescale, jawne metadane pivotu. Nie zapisuje scen ani nie instaluje postaci.
- Tools/prepare_ember_inbox.py odzyskuje konkretne bloby z read-only repo webowego. Wszystkie 16 pinów z raportu dostępne lokalnie, bez fetch/merge/generacji. Pierwsza kontrola REGISTRY: 12103 wpisów, statusy present=12102/missing=1, ścieżki 0 faktycznych braków w przypiętym drzewie; status historyczny nie jest dowodem bieżącego braku.
- Aktualna lista po usunięciu nieprodukcyjnych prób/referencji Haliny: 1644 wiersze, 1141 kandydatów Sprite (1063 różne PNG po hashu) i 503 maski/tinty deferred-T49. To nie 1644 braki gry ani historyczne 700 potwierdzone bez pomiaru. Katalog obejmuje oryginały/eksporty oraz warianty commitów z gałęzi. Golden pozostaje archiwalne.
- PNG zachowuje piksele zdekodowanego oryginału; nie deklarujemy odzyskania informacji utraconej w źródłowym WebP. Licencje do weryfikacji przed wydaniem. Wszystko w Inbox-only, bez podpięcia do gry; dziewczynka/garderoba i 3D/RTS nie są importowane.
- EditMode T01+T06 5/5 PASS: auto-fix blokada, ponowny import GUID/piksele/meta/kompresja, uszkodzony hash, traversal oraz brak źródła. Sprawdzenie stop/wznowienie wykonane na rzeczywistym katalogu. Nowe raporty lokalnie Docs/AssetImport; kopie w Library/T06Sources, Sprite w Assets/ImportedEmber/Inbox. Pełne katalogi i paczka binarna zostaną zabezpieczone osobnym lokalnym snapshotem; mały PR narzędzia obejmuje kod, testy, instrukcję i podsumowanie, nie tysiące plików kandydatów.
- T02 pełne zabezpieczenie transytywne nie jest wykonane; bezpieczny zakres obecnego zlecenia T06 ograniczono do nowego Inbox. Zero zmian zaakceptowanej sceny, katalogu i importerów grafik 6/36/stołu. Nie wydano kredytów.
### T01/T06 — końcowa walidacja 14.10.2026
- PR #1: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/1 do main. CI 38570874887 na a95db68: XML potwierdza EditMode 1/1 oraz PlayMode 1/1 PASS, zbiorczy ci zielony.
- PR #2: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/2, baza gałęzi T01 (osobny mały diff; po merge T01 retarget do main). CI 38571804043 na b549fcb: XML potwierdza EditMode 5/5, PlayMode 1/1 PASS, ci zielony. Android pozostał odłożony. Dokumentacyjne domknięcie powoduje jeszcze run CI na nowym HEAD.
- Import zakończony: 1141 pozycji Sprite → 1063 różne PNG, 78 aliasów zawartości. Pełny raport 1644 wiersze: wszystkie mają wynik, maski/tinty 503 deferred-T49, błędy źródeł/konwersji 0. Liczby nie oznaczają produkcyjnego odbioru tych assetów.
- Ponowny pełny import: imported=0, duplicate=1141. Porównano 2126 PNG/meta: added=0, changed=0, removed=0. 1141 zdekodowanych oryginałów i kopii PNG: identyczne piksele/alpha/wymiary, hashe poprawne. Po imporcie ponownie EditMode 5/5 i PlayMode 1/1 PASS.
- Brak zmian śledzonych plików sceny, katalogu danych i dotychczasowego ImportedEmber. SHA256 sceny a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50, Editor Edit Mode/dirty=false. Na końcowym odczycie po wyczyszczeniu historycznych logów: compiling=false, compilationFailed=false, consoleErrors=0. Poprzednie problemy usług Unity pozostają udokumentowane, nie są błędami C#.
- Pełne kandydaty/raporty zachowane w lokalnej gałęzi backup/t06-inbox-local, commit 00189e6660c804e5c875bf0c9c8e01d0804bb798 (bez push). ZIP C:/Users/kretowicz_k/Documents/ember-unity-t01-backup-20261014/t06-inbox-and-sources.zip: 4958 plików, CRC wszystkich poprawne, SHA256 36bf5cba2cf8fc53281a735cc4ee3efd308498995fb2ac4dc6f1e4147c9a7d89. Zawiera Inbox, pełne raporty i cache oryginałów/PNG; można odtworzyć do osobnego folderu, bez nadpisywania żywego projektu. Pozostają w żywym folderze jako zabezpieczone pliki poza małym PR kodu.
- Pakiet GDK sam usuwał śledzone pliki GeneratedAutoGen po Play Mode; przywrócono kopie z HEAD, niczego celowo nie usunięto. Obecny snapshot obejmuje tę samą konfigurację co baza.
- Reguły awatara i twarzy są zaktualizowane; nie deklarujemy ukończenia T02/T04/T05, odbioru wizualnego ani licencji. Bez kredytów, merge, bezpośredniego push main i zmian webowego repo.

### 14.10.2026 19:20 - Grok Bot (koordynator)
- PR #4 (T49-logika, tylko kod, asmdef bez silnika) i PR #6 (STAN) zielone w CI na bazie a91940e; scalone squash do main (9d9d7ce, a263ebd).
- T03: poprzednia sesja Grok Build zakończyła się o 17:45 w trakcie lokalnego testu Unity, bez commita (zmiany w CozyPlayerWork/GardenCareEffects/NativeGarden + GardenActionCommit i T03ActionCommitTests na dysku). Wznowiono 19:15 z poleceniem rebase na main, bez lokalnego Unity; testy weryfikuje CI na PR.
- Codex 1 bezczynny od 16:26 (po T02) - zlecono 19:15 T49-Editor w żywym projekcie (menu konwersji masek, import 503 masek do Inbox/Masks, shader Built-in, dowody wizualne do odbioru właściciela). Logi: %USERPROFILE%\ember-agent-logs (codex1-t49-editor.log, grok-t03-resume.log).
- Box Grok Bota chwilowo nie odpowiadał (Shell timeout); koordynacja przez GitHub i PC BOK-016.

### 14.10.2026 17:20 - Grok Bot (koordynator)
- PR #5 (T02) CI zielone (EditMode 11/11, PlayMode 1/1): scalony squash do main `a91940e`. Brak zmian wizualnych sceny (rendery przed/po identyczne); podpis baseline authored-before.png zostaje na listę tak/nie 19:30.
- PR #4 (T49-logika): konflikt tylko w Docs/STAN_PROJEKTU.md względem main — rozwiązany zwykłym merge z main; push gałęzi, CI do ponownego odczytu. Bez sceny/prefabów.
- PC BOK-016 online: Unity PID 17636, Codex 1 zakończył T02 (~202k tokenów), Grok Build zakończył T49-logikę. Box Shell/Read niedostępne w tej rundzie — praca przez GitHub + PC.
- Zlecenie: Grok Build → T03 (akcje bez zależności od postaci) w worktree ember-grok-t49 po domknięciu PR #4 lub równolegle w nowej gałęzi od main. Codex 1 czeka na zielone CI #4, potem T49-Editor; T04/T05 po T03.
### 14.10.2026 16:25 - Grok Bot (koordynator)
- Review PR #1 i #2: brak usuniętych assetów (zmiany AGENTS/UNITY_RULES mają kopię w Docs/Handoff/t01-history), brak sekretów, zgodne z kartami. PR #1 scalony squash; PR #2 przebazowany na main (był oparty na gałęzi T01), PlayMode raz padł na OOM (exit 137) w GitHub Actions, ponowienie zielone, scalony squash.
- Start: Codex 1 → T02 headless (codex exec) w żywym projekcie, gałąź codex/t02-ochrona-ogrodu. Grok Build → T49 część logiczna (port tint-mask JS→C# + testy EditMode) w worktree C:\Users\kretowicz_k\Documents\ember-grok-t49, gałąź grok/t49-tint-mask-logic. Logi: %USERPROFILE%\ember-agent-logs.

### 15.10.2026 — Codex 1, T52 v2 przygotowanie
- F2/F3 zakonczone wg raportu koordynatora. Potwierdzony root/origin i Editor PID 37020; przed zmiana galezi Edit Mode, dirty=false, Assets/Scenes/MojOgrodekSprite.unity.
- Lokalny STAN z T12 zabezpieczony stash codex-t52v2-preserve-t12-stan-2026-10-15. Nie sledzone AgentScripts i maski Inbox pozostawione bez zmian.
- Galaz codex/t52-uklad-ogrodu: zwykle lokalne merge origin/main (ef39c55), potem origin/grok/t03-akcje-bez-awatara (9cddfb9). Oba konflikty tylko STAN; zachowano origin/main zgodnie ze zleceniem.
- Przeczytano nowa karte z origin/grokbot/t52-karta-referencje i obejrzano wszystkie 6 referencji z ember-agent-logs/t52-ref. Brak przebudowy, nowych dowodow i testow v2; stare Evidence T52 to odrzucone v1.
- BLOKADA: po zmianie galezi Pipeline status nadal ready, ale komendy glownego watku (eval/list_open_scenes/editor_status/focus/autotick) koncza sie timeoutem. Proces odpowiada; recompile_status completed. Mozliwe okno przeladowania sceny - oczekiwanie na sprawdzenie przez wlasciciela. Nie restartowano Editora, nie zapisano starej sceny z pamieci do nowej galezi. 0 push, 0 kredytow, 0 pakietow.

## T52 v2 - wznowienie Codex 1 (15.10.2026)
- Potwierdzono branch codex/t52-uklad-ogrodu, baza 9cddfb9. Ponowny modal modified externally usuniety przez Reload przy potwierdzonym czystym stanie; API play=false, dirty=false.
- Zapisano przebudowe v2 przez Editor API; 43 tozsamosci i importery zachowane, manifest PENDING T52. Dowody v1 zabezpieczone w Library/T52/v2-backup i *-v1.png. Nowe dowody robocze w Docs/Evidence/T52.
- Testy w toku: pierwsze uruchomienie korzystalo ze starej zaladowanej kompilacji v1; ochrona PASS, stare wspolrzedne/liczba archiwum FAIL. Odbywa sie rekompilacja nowych kryteriow v2. Brak push i odbioru Gemini/wlasciciela.

### T52 v2 — wynik lokalny 15.10.2026, Codex 1
- Scena zapisana przez Editor API, Edit Mode/dirty=false. 43 GlobalObjectId i wszystkie 4803 wcześniejsze ID sceny zachowane. Manifest PENDING T52 v2. EditMode 28/28 PASS, PlayMode 1/1 PASS; końcowy T52 3/3 PASS.
- before/after 540×960 i compare-07 oraz pomiary/braki w Docs/Evidence/T52/README.md. Brak białego płotu/krzesła i łaty ziemi; proporcja NPC do rabaty poniżej celu. Nie jest to pełny odbiór wizualny.
- Gemini ≥8 NIE uzyskane: automatyczna kontrola zablokowała wysłanie prywatnych obrazów do Gemini; wymagana konkretna zgoda na payload. Bez merge main, 0 kredytów/pakietów.
- Incydent formatowania manifestu: zdiagnozowane wyłącznie uszkodzone kodowanie nazw ścieżek; odtworzono z poprawnego snapshotu API z zachowaniem PENDING, walidacja i T52 PASS.

- Publikacja 15.10 10:31: jeden push, HEAD a3e1f8a38bdf00943edc786056cb0c354d290741. PR #12 opis v2 z compare-07 i brakami. CI run 38706264177: plan PASS, EditMode PENDING na odczycie; brak restartow/etykiety playmode/merge. Koncowy Editor API play=false, dirty=false, 43 chronione korzenie. Ocena Gemini czeka na zgode na przeslanie obrazow.


### T52 v2 — runda poprawek 1, start 15.10.2026 (Codex 1)
- Root/origin/branch potwierdzone, HEAD a3e1f8a. Editor PID 37020, Edit Mode, dirty=false. Lokalny STAN i scena/dowody zabezpieczone w Library/T52/r1-backup. Nieśledzone pliki innych kart pozostają bez zmian. Karta odczytana z origin/main 6e5df5e, bez merge/rebase.
- Zakres: wyłącznie scena, manifest ochrony, T52 walidator/testy/dowody i STAN. 0 kredytów/pakietów; samokontrola max 4 iteracje, LayoutValidator przed lokalnymi testami i jednym pushem.
- Iterace 1–2: dopracowanie istniejących assetów i pustawego dołu; odkryta kolizja komunikatu HUD z dachem. Zakres rozszerzony o punktową korektę istniejącego GardenHudFocus: komunikat w zajmowanym przez Kronikę górnym pasie, bez nowego UI. Biblioteka T10 nie jest instalowana na nowo.

### T52 v2 — runda 1, wynik lokalny 15.10.2026 (Codex 1)
- Cztery samokontrole Camera.Render 540×960, checklisty wszystkich iteracji w Docs/Evidence/T52/README.md; after i compare-07 nadpisane, before zachowany bajtowo. Dom 53,7% szerokości kadru, meble zmniejszone, NPC przy stacjach, oba płoty/ścieżka ciągłe, 2 łaty/4 grupki kamieni, 2 ławki przy ramie; toast HUD przeniesiony do pasa Kroniki.
- LayoutValidator 32/32 PASS; EditMode 29/29 PASS (46,23 s), PlayMode 2/2 PASS (6,47 s, izolowany profil, komunikat i powrót Kroniki). 43 chronione korzenie/importery i wszystkie 4845 wcześniejszych ID sceny zachowane. 0 kredytów/pakietów. Skutki uboczne testów T02/GDK zabezpieczone i odtworzone z HEAD.
- Braki: białe proste przęsło i białe krzesło; wykorzystano najjaśniejszą istniejącą zamkniętą kremową furtkę jako przęsła i drewniane krzesło. NPC 1,80 / rabata 2,026 = 0,888; literalne zakresy NPC/dom nadal niespełnione, jawny EXCEPTION z uzasadnieniem rigu i sprzeczności proporcji, dopuszczony punktem 9 zlecenia. Nie jest to liczbowy PASS tych zakresów.
- Publikacja: jeden push po lokalnych bramkach; bez force, merge, etykiety playmode. PR #12 nadal CONFLICTING z main; zgodnie ze zleceniem nie wykonywano merge/rebase. Stary CI a3e1f8a miał proces Killed/awarię runnera, nie jest nowym PASS. Nowy CI do odczytu po push; odbiór Gemini wykonuje koordynator.
