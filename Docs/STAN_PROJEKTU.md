# STAN PROJEKTU — Mój Ogródek (Unity)

> **Czytaj najpierw ten plik.** Aktualizuj go przy każdej zmianie statusu karty lub nowej decyzji właściciela.
> Ostatnia aktualizacja: 15.10.2026 15:25 (Europe/Warsaw), Grok Bot (koordynator) — **architektura mapy v3 ZATWIERDZONA przez właściciela 15:12** (`Docs/Plan/Architektura_mapy_v3/`); następny krok: przebudowa T52 (#12) wg v3 przez następnego koordynatora.
> Wcześniejsza aktualizacja: 14.10.2026 20:40 (Europe/Warsaw), Grok Bot (koordynator) — #9+#7 scalone; #8/#10 otwarte; Codex na T52.
> Wcześniejsza aktualizacja: 14.10.2026 21:35 (Europe/Warsaw), Grok Bot — PR #8 T03 przebazowane na main (bed + podlewanie/przelanie); wizual na tak/nie.

## Bieżąca faza
**M0 - zabezpieczony start.** T01 (#1), T06 (#2), T02 (#5) i T49-logika (#4) scalone do main. Import Inbox lokalny (1063 PNG) bez zmian. W toku: T03 (Grok Build, wznowione) i T49-Editor (Codex 1). Następne: T04/T05. Baseline T02 (authored-before.png) na listę tak/nie 19:30.
Kredyty Unity AI w M0: 0 wydanych (saldo 997).
**15.10 rano:** grupa A (#8, #12, #14, #15, #10) czeka na akceptację właściciela; stos B (#17–#24) jest HOLD do przebazowania (F1). Szczegóły w sekcji niżej.

## 15.10.2026 15:12 — architektura mapy v3 ZATWIERDZONA (właściciel)

- Właściciel 15:12: „w końcu układ jest git, brawo”. Pliki i liczby: [`Docs/Plan/Architektura_mapy_v3/README.md`](Plan/Architektura_mapy_v3/README.md) (makieta startu, mapa oddalona, plan z legendą, `skala-v3.md`, szkic właściciela 14:47).
- Kluczowe: ogrodzona działka 20×20 kratek; dom 4×4 kratki (~1,74×); 6 pustych grządek 2×2 w siatce 2×3 jak makieta v1; zoom 1,0 start / 1,4 maks. / 0,25 Całość, kamera trzyma się działki przy zoomie ≥ 0,45; 4 bramy do miejsc z planu (Okolica/Łąka, Zagajnik, łowisko/Pole/Młyn, Leśna Polana); Hay Day = układ i skala, styl i kolory = nasze referencje, animacje jak Cats & Soup; bez przypadkowych obiektów; propozycje spoza planu oznaczone.
- v1 i v2 odrzucone (v1: mała mapa, mały dom, przypadkowe obiekty; v2: własny rozkład stref zamiast koncepcji właściciela).
- Wpięte jako nadrzędny wzorzec: `WZORCE_INDEX.md` (MAPA-v3), karty **T52** i **T21** w sekcji „Wzorce (obowiązkowe)” (v3 ma pierwszeństwo nad sprzecznymi kryteriami OWN/07 co do układu).
- **Następny krok:** przebudowa **T52 (#12)** według v3 — zleca **następny koordynator (nowy Grok Bot)** po przejęciu pracy (Codex, Editor, `-Visual`, effort xhigh, po merge main do `codex/t52-uklad-ogrodu`); obecny koordynator nie startuje budowy (prośba właściciela: przekazanie pracy). Potem grupa A → F1 → T53 → T07… wg planu.

## 15.10.2026 15:10 — stan bieżący i przekazanie koordynacji (Grok Bot)

- **main = `ddf452e`** (#34). Scalone 15.10: #25, #27–#34 (docs, AgentAutomation, CI self-hosted, generator A/B).
- **Grupa A czeka na właściciela:** #8 T03 (brak 3 zrzutów ziemi), #12 T52 v2 r3 (`ca8a432`, MERGEABLE, CI zielone, Gemini 7–8/10), #14 T04 (7/10), #15 T05 (7/10), #10 T49 (5/10 — wraca do poprawki). Kolejność scalania #8 → #12 → #14 → #15 (→ #10).
- **Stos B #17–#26 HOLD do F1** (stara baza bez T52/T04; rebase i nowe dowody po grupie A).
- **T52 wstrzymane:** właściciel odrzucił architekturę mapy v1 i v2 i podał własną koncepcję (szkic 14:47): duża mapa przesuwana palcem, w środku ogrodzona działka z **większym domem** i 6 grządkami w siatce, dużo miejsca na rozwój, długie kręte ścieżki do miejsc do odblokowania, lasy na obrzeżach odkrywane później; zoom: przybliżenie = działka, oddalenie = cała mapa. **Hay Day = wzór układu i skali**, styl i kolory nasze (referencje), animacje jak w Cats & Soup. Trzymamy się planu (24 grządki w 1.0, ceny i poziomy z kart). Architektura v3 w przygotowaniu; budowa dopiero po akceptacji właściciela i wpisaniu do planu.
- **Grafiki z Inbox (~1000+) używamy bez przeróbek** (decyzja właściciela 15.10). Porównania zrzutów układu ekranu (Tools/EvidenceCompare) — tak. Inspiracje Gemini: wybrane 1, 6, 8 (układ ogrodu, strefy odblokowania, targ) — tylko pomysły, nie 1:1.
- **Przekazanie:** pełny pakiet dla następnego koordynatora (zasady pracy z właścicielem, decyzje, dostępy bez sekretów, rutyny, ryzyka, pierwsze kroki) poza repo: `Desktop\Mój ogródek\HANDOFF_GROK_BOT.md` na BOK-016 oraz `/workspace/plan/HANDOFF_GROK_BOT.md` na boxie.
- **Ryzyko:** dysk C na BOK-016 ma ok. 7,7 GB wolnego (rano ~13 GB) — do sprzątnięcia kopii tymczasowych / decyzji właściciela.

## 15.10.2026 — Codex 2: generator porównań evidence A/B

- Zlecenie dodatkowe zatwierdzone o 12:25 według promptu koordynatora z ok. 12:50. Osobny worktree `ember-wt-abcompare`, gałąź `codex/evidence-ab-compare`, baza `7cbc77a`. Zakres zapisu: `Tools/EvidenceCompare/` i ten wpis; bez komend Unity, zmian Assets/ProjectSettings/.github ani zapisu w żywym projekcie.
- Implementacja: Python 3.12 + istniejący Pillow; pasek wzorzec | kandydat | diff, metadane, siatka tercji/kolumn, manifest/katalog batch i JSON z hashami, wymiarami, procentem i obszarami zmian. Z prev: heatmapa i ramki; bez prev: krawędzie wzorca, jawnie bez oceny 1:1 i bez punktacji jakości. Istniejące pliki nie są nadpisywane.
- Weryfikacja lokalna: 22/22 unittest PASS (syntetyczne obrazy w tmp), w tym niezależny flood-fill, metryki, batch, EXIF/alfa, Unicode i ochrona plików. Otwarto wzorce T52: OWN, R01 (oryginał i kopia), R04 panel 2, JS i wycinek R05 z płotem. To narzędzie pomocnicze, nie wykonanie/odbiór T52 ani LayoutValidator.
- Demo z kopii plików T52 w tmp, poza repo: `%USERPROFILE%\ember-agent-logs\ab-compare-demo\`; oba tryby i puste rabaty. `after.png` 540×960 vs `after-v1.png` 1000×1000 wymaga jawnego `--prev-fit contain`: metryka tylko wspólnej części, zapisane dopasowanie i ostrzeżenie. Obejrzano wszystkie trzy paski; bez nowego renderu/testów Unity i bez Gemini. Koszt: 0 kredytów, 0 nowych pakietów.
- Instrukcja i ślad zgody 12:25: `Tools/EvidenceCompare/README.md`. Publikacja: jeden commit i zwykły push gałęzi, osobny PR do main do oceny koordynatora; bez merge. URL/HEAD, końcowe PNG i akapit do ręcznego doklejenia w `PROMPT_VISUAL_LOOP` trafiają do `%USERPROFILE%\ember-agent-logs\codex-ab-compare-wynik.txt`; plików zasad nie edytowano.

## 15.10.2026 11:10 — CI na self-hosted runnerze BOK-016 (decyzja właściciela 11:03)
- Pierwszy zielony run: PR #32, 15.10 11:08–11:29 (EditMode 16/16, licencja Unity OK obok otwartego Editora). Minuty GitHub-hosted wyczerpane / blokada płatności do 1.11, więc CI działa na **darmowym self-hosted runnerze na PC BOK-016**: nazwa `bok016-ember`, etykiety `self-hosted,windows,unity,bok016`, katalog `C:\actions-runner\ember`, checkout w `C:\actions-runner\ember\_work` (**nigdy** żywy `ember-unity`).
- Uruchamianie: zadanie Harmonogramu `EmberActionsRunner` (przy logowaniu użytkownika `kretowicz_k`, ukryte przez `start-hidden.vbs`, log `runner-console.log`). Konto użytkownika (licencja Unity). Nie jest usługą Windows (brak hasła domenowego) - **działa tylko po zalogowaniu i przy włączonym PC**.
- Workflow `ci.yml`: plan/test/ci na `[self-hosted, windows, unity]`, Unity 6000.6.5f1 bezpośrednio (`-batchmode -nographics -runTests`, ukryte okno, `EMBER_AGENT_MODE=1`), `Library/` zostaje między runami. Reguły bez zmian: concurrency, pomijanie Docs/*.md/draftów, PlayMode tylko z etykietą `playmode` / ręcznie, wymagany check `ci`. Android ręcznie, nadal GitHub-hosted (do 1.11 nie ruszy).
- Jeden runner = jeden job naraz (kolejka). Batch Unity runnera działa równolegle z otwartym Editorem na innym projekcie (ta sama licencja).
- Health check co 30 min: `Get-Process Runner.Listener` + status runnera w `gh api repos/kacperkretowicz-wq/ember-isles-unity/actions/runners` (`online`); gdy nie działa: `Start-ScheduledTask EmberActionsRunner`.

## 15.10.2026 11:12 — decyzje właściciela: dok, start, zwierzęta

- **Dok = 5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album** (biblia r.9.1 i T10 poprawione).
- **Start = 6 pustych rabat**, graczka sadzi w samouczku (T13; T52 ma dowód z pustymi rabatami; chronione obiekty T02 zostają w scenie). Pytanie F7 zamknięte.
- **Zwierzęta, w tym pies, na razie pomijamy** — robi je T31 na swoim miejscu w planie. Wymóg psa usunięty z T04/T52 i z zadania F4 oceny koordynatora; brak psa w #14 nie jest błędem.
- Szczegóły: `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (decyzje 15.10 11:12), `Docs/Plan/WZORCE_INDEX.md`.

## 15.10.2026 ~12:00 — wzorce przypięte do kart, audyt folderu „Mój ogródek” (Grok Bot)

- Przyczyna: wzorce z planu nie były przypięte do kart, więc modele pracowały bez celu (m.in. odrzucony T52 #12). Właściciel 10:45–10:47: pełny audyt folderu, repo jako jedno źródło prawdy.
- Zrobione (PR docs): sekcja **„Wzorce (obowiązkowe)”** w 43 kartach z warstwą wizualną i linia **„Dokumenty”** w 54 kartach (`Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`), karta T53 wpisana po T52, mapa `Docs/Plan/WZORCE_INDEX.md`, audyt `Docs/Plan/AUDYT_MOJ_OGRODEK_15-10.md`.
- Do repo dodane brakujące materiały: plansze A01–A05 (`Docs/Plan/ikony-i-assety-do-uzycia/`), R02 + manifest storybook, wybrane zrzuty gry JS (`Docs/Plan/Referencje/js-top1/`), STYLE_BIBLE_v1, layout R01, kierunek oprawy, wycinki R05/R07, `ZRODLO_prompt_dla_Astry.md`, `gemini-code-*.md`. Referencje R01/R04–R07 bez duplikatów: `ArtDirection/References/` (README z mapą).
- Zasada dla wszystkich agentów (AGENTS.md, Docs/Plan/AGENTS.md, `ember-agent-logs\AGENT_RULES_UNITY.txt` doklejany przez start-codex/start-grok): przed kartą przeczytaj kartę, jej „Dokumenty” i „Wzorce”, otwórz każdy obraz.
- Kandydaci do poprawki (szczegóły w audycie): T03 #8 (brak zrzutów ziemi), T05 #15 (skala dowodu), T49 #10 (szklarnia bez zmiany), T07–T14 #17–#24 (stara baza / brak porównań).
- Do decyzji właściciela (19:30): propozycje [P] (dok, start i pies rozstrzygnięte 11:12 — sekcja wyżej).

## 15.10.2026 — incydent, stara baza stosu B, plan F1 (Grok Bot)

### Incydent 15.10 rano
- PC BOK-016 był offline ok. **08:28–09:10** (Europe/Warsaw). Koordynator **nie wysłał alertu**, właściciel sam to zauważył. W tym czasie modele na PC nie pracowały i nie dało się pobrać zrzutów.
- Przyczyna braku alertu: nie było cyklicznego health checku z natychmiastowym powiadomieniem.

### Stos B na starej bazie
- Stos B: **#17 T07 → #18 T08 → #19 T09 → #20 T10 → #21 T11 → #22 T12 → #23 T13 → #24 T14** oraz cloud agent **T15 (bc-40854cb0)** wyrosły ze **starego main bez T52 (#12) i T04 (#14)**.
- Skutek: ich zrzuty/filmy pokazują stary, nieuporządkowany ogród z dziewczynką; po scaleniu grupy A będą konflikty (`MojOgrodekSprite.unity`, `CozyPlayerWork.cs`/`CozyWorkInstaller.cs` usuwane w T04, `NativeGarden.cs`, `GardenActionCommit.cs`).
- Pełna ocena: `ocena-15-10.md` (koordynator), zadania F1–F7.

### Plan naprawy F1
1. Akceptacja właściciela grupy A: **#8 T03, #12 T52 (po przebudowie — pierwsza wersja odrzucona 15.10 09:32), #14 T04, #15 T05** (+ #10 T49 po obejrzeniu par).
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
| #12 | T52 układ ogrodu | codex/t52-uklad-ogrodu | **ODRZUCONY przez właściciela 15.10 09:32** („układ jest zły”); przebudowa wg referencji zatwierdzona 09:38 (karta T52 w 03_PLAN_WYKONAWCZY, Docs/Plan/Referencje/T52) |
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
- **Gemini:** ocena wizualna grupy A (wtedy fallback `gemini-3-flash-preview`, 3.8-flash dawał 503; od 10:18 główny `gemini-3.8-flash` z backoff).
- **Claude:** logowanie właściciela po południu 15.10.

### Modele i moc (od 15.10 10:18, decyzja właściciela; testy OK 10:20–10:30)
| Agent | Model (dokładne id) | Moc | Gdzie ustawione |
|---|---|---|---|
| Codex 1 / Codex 2 (PC BOK-016, box) | `gpt-6.1-sol` | per zadanie: `high`/`xhigh` karty Edytora/scen i złożony kod, `medium` proste poprawki i docs (domyślnie `medium`) | `config.toml` w `.codex` i `.codex2` (PC i box); PC launcher `%USERPROFILE%\ember-agent-logs\start-codex.ps1 -Account 1\|2 -Effort ...` (`-c model_reasoning_effort=...`) |
| Grok Build CLI (PC) | `grok-4.7` (backend: `grok-4.7-build`), nie `-build-fast` | `xhigh` (Extra High), okno sesji 500k | `%USERPROFILE%\.grok\config.toml`: `[models] default="grok-4.7"`, `default_reasoning_effort="xhigh"`, `[model."grok-4.7"] context_window=500000`; launcher `start-grok.ps1` |
| Cursor (cursor-agent, box: HOME, ~/cursor2, ~/cursor3) | `auto` | — | `~/.cursor/cli-config.json` każdego konta; wywołanie `--model auto`. ~/cursor3: limit do 08.11.2026 |
| Gemini (ocena zrzutów) | `gemini-3.8-flash` | backoff 5/10/20/40/60 s przy 429/5xx | `/workspace/review/gemini_review.py` (box); `gemini-3-flash-preview` tylko w ostateczności, logowany (`gemini_fallback.log`, pole `fallback`) |

Sesja Codex 1 na T52 (start 10:08) dokończy pracę na `gpt-6.1-sol`/`low` (stare ustawienie); nowa moc obowiązuje od następnego uruchomienia.

## Status kart
| Karta | Nazwa | Status |
|---|---|---|
| T00 | prywatne repo GitHub, LFS i CI dla Unity | **zrobione** (bez ochrony gałęzi — brak GitHub Pro; testy w CI działają; build Android odłożony) |
| T01 | zabezpieczenie pracy i aktualne reguły | **zrobione** – PR #1 scalony (squash) 14.10 |
| T02 | ochrona 6 rabat, 36 kwiatów i stołu | **zrobione** – PR #5 scalony (squash) 14.10; CI zielone; baseline authored do potwierdzenia właściciela ; **baseline zaakceptowany 14.10 tylko jako ochrona techniczna** - uklad sceny do poprawy w T52 |
| T03 | akcje bez zależności od postaci | w toku – PR #8, CI PlayMode ponowione; wizual na tak/nie |
| T03 | akcje bez zależności od postaci | w toku – PR #8 przebazowane na main; CI do ponowienia; wizual ziemia/przelanie na tak/nie |
| T04 | usunięcie pozostałości awatara z produkcji | implementacja; lokalne EditMode 30/30 i PlayMode 2/2 PASS; PR stacked po #8 i #12 |
| T05 | krople i rośliny bez twarzy | lokalne EditMode 32/32 i PlayMode 2/2 PASS; osobny PR stacked na T04; WYMAGA AKCEPTACJI WLASCICIELA |
| T06 | masowy import wszystkich zatwierdzonych assetów 2D do Inbox | narzędzie + paczka Inbox w main (PR #2, #9); integracja w grze → T53 |
| T49 | konwersja masek i shader przebarwiania | logika w main; Editor w PR #10 (A/B właściciela); CI swap-fix 473d40a |
| T52 | układ ogrodu według referencji właściciela | **pierwsza wersja (#12) odrzucona 15.10 09:32**; przebudowa wg 07-owner-ref/R01/R04/JS (Codex 1), Gemini ≥8/10 przed pokazaniem właścicielowi |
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

### 14.10.2026 — Grok Build, T03 poprawka CI i przelanie

- CI PR #8 było czerwone: `GardenActionResult` nie miało `bed`, a `CozyPlayerWork` i `GardenCareEffects` czytały numer rabatki z wyniku. Pole jest na wyniku; odrzucenie bez rabatki ma `-1`.
- Nowa decyzja właściciela: ziemia ciemnieje po podlaniu i jaśnieje, gdy wilgotność spada (`GardenBedSoilTint.Paint` na `SpriteRenderer`, bez edycji sceny i prefabów). Powyżej `OverwaterAbove` = 100 rabata jest przelana (bardzo ciemna ziemia z niebieskim odcieniem), roślina rośnie w tempie `FloodGrowth` = 0,05 aż przeschnie albo gracz odsączy, a status jest po polsku. Dawka zostaje 30. Sufit zapisu wilgotności to 160.
- Szczegóły: `Docs/Evidence/T03/README.md`.
- Lokalny batchmode Unity 6000.6.5f1 na tym worktree: EditMode 25/25, PlayMode 1/1, bez błędów CS. Zdalne CI PR #8 jest werdyktem po pushu.

### 14.10.2026 19:26 — Grok Build, T03
- Gałąź `grok/t03-akcje-bez-awatara` od `origin/main` `a263ebd`. Bez edytora Unity, bez zapisu sceny, bez Inbox i bez kredytów. Wynik testów ma podać CI; lokalny batchmode nie był uruchamiany.
- Podlewanie i zbiór zatwierdza `GardenActionCommit` zanim ruszy animacja. `CozyPlayerWork` i `GardenCareEffects` tylko odtwarzają zdarzenie. Brak rig-a, ścieżki albo `GardenMotion.Reduced` nie cofa wyniku. Tekst „Idziesz podlać” usunięty. `GardenCultivationRules.WaterDose` zostaje 30.
- Zapis rozróżnia `operationId` czynności i `sourceCycleId` cyklu. Powtórka tej samej czynności albo tego samego cyklu zbioru nie daje drugiego wyniku. Anulowanie prezentacji nie oddaje plonu. Przerwana konewka po wczytaniu zapisu nie blokuje następnego podlania.
- Widać zmianę: wilgotność, punkty, koszyk i dźwięk podlewania dzieją się w momencie zatwierdzenia, przed końcem konewki. W trakcie konewki status to „Podlewasz: …”, potem „Rabatka podlana. Wilgotność +30.”. Koordynator decyduje, czy to idzie do odbioru właściciela. Szczegóły: `Docs/Evidence/T03/README.md`.

### 14.10.2026 16:25 - Grok Bot (koordynator)
- Review PR #1 i #2: brak usuniętych assetów (zmiany AGENTS/UNITY_RULES mają kopię w Docs/Handoff/t01-history), brak sekretów, zgodne z kartami. PR #1 scalony squash; PR #2 przebazowany na main (był oparty na gałęzi T01), PlayMode raz padł na OOM (exit 137) w GitHub Actions, ponowienie zielone, scalony squash.
- Start: Codex 1 → T02 headless (codex exec) w żywym projekcie, gałąź codex/t02-ochrona-ogrodu. Grok Build → T49 część logiczna (port tint-mask JS→C# + testy EditMode) w worktree C:\Users\kretowicz_k\Documents\ember-grok-t49, gałąź grok/t49-tint-mask-logic. Logi: %USERPROFILE%\ember-agent-logs.


### 14.10.2026 — Codex 1, T52 w toku
- Nowe zlecenie właściciela: uporządkowanie zapisanej sceny na osobnej gałęzi codex/t52-uklad-ogrodu od origin/main a263ebd. Jawnie wolno przestawiać/skalować 6/36/stół, bez usuwania. Kopia sceny i meta Library/T52/Backup; poprzedni baseline zabezpieczony w Docs/Evidence/T52. Dziewczynka pozostaje do T04, tylko inwentaryzacja. 0 kredytów/pakietów, jeden operator Unity.

### 14.10.2026 — Codex 1, T52 zapis sceny
- Scena zapisana przez Editor API (odpowiednik Ctrl+S): siatka rabat 3×2, strefa stołu, ścieżki i dekoracje na krawędziach. 20 nadmiarowych propsów w nieaktywnym _Odlozone, 0 usunięć. Te same 43 chronione ID i importery. Baseline T02 jawnie zaktualizowany na zlecenie właściciela; poprzedni w Evidence/T52. AgentScripts pozostają pomocnicze, poza PR. Game view 1000×1000, ten sam kadr przed/po; poprawiono proporcje aktywnej grupy Android bez zmiany build targetu.
- Dziewczynka i jej bindingi nietknięte do T04; obecność na zdjęciach jest pozostałością, nie zgodą na postać. WYMAGA AKCEPTACJI WLASCICIELA; lokalna walidacja trwa.

### 14.10.2026 — Codex 1, T52 walidacja końcowa
- EditMode 19/19 PASS (w tym wszystkie T02 i trzy nowe testy układu), PlayMode smoke 1/1 PASS, compilationFailed=false. Raport verification.json: 43 ID i wszystkie chronione importery identyczne; 20 obiektów odłożonych, zero usuniętych ID sceny. Zapisany układ i Game view przed/po w Docs/Evidence/T52; nowa karta Docs/Plan/PLAN_PRODUKCJI/T52_UKLAD_OGRODU.md.
- PPU propsów 100; jawne zachowane wyjątki tła trawy i światła latarni 61.42857. Baseline T02 zmieniony tylko za jawnie udzieloną zgodą na layout. Nowy układ/baseline WYMAGA AKCEPTACJI WLASCICIELA. Nie wykonano T04, odbioru telefonu ani merge. Poprawka CI zachowuje swap runnera po potwierdzonym Killed/137; wyniki nowych PR do sprawdzenia.

- PR T52 #12: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/12; osobna gałąź od main, obrazy przed/po i WYMAGA AKCEPTACJI WLASCICIELA w opisie. T49 Editor #10: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/10. Niczego nie scalono. CI końcowych commitów oczekuje; nie deklarujemy zielonego przed wynikiem.

- Rozwiązanie konfliktu dokumentacji: zachowano decyzje właściciela i wpisy koordynatora z origin/main f5a4bb7 oraz końcowe wyniki T52. Nie scalano gałęzi/PR ani nie przepisywano historii. Paczka Inbox dodana równolegle przez PR #9 pozostaje nietknięta; nie jest częścią zmian T52.

## Aktualny wynik Codex 1 — T49/T52 (uzupełnienie tabeli koordynatora)
| Karta | Nowy wynik | Odbiór |
|---|---|---|
| T49 Editor | PR #10; 26/26 lokalne EditMode i 1/1 PlayMode PASS; CI końcowego HEAD w toku | A/B właściciela oczekuje |
| T52 | PR #12; układ zapisany, 19/19 lokalne EditMode i 1/1 PlayMode PASS | WYMAGA AKCEPTACJI WLASCICIELA; CI po uzgodnieniu dokumentu |

- Nowy wpis koordynatora z origin/main 617891f zachowany bez zmian; historyczne „scena brudna” z 20:40 nie jest wynikiem końcowym T52. Nowy wynik editor-final.json potwierdza zapis i dirty=false.

- T52 pierwszy CI PlayMode: Unity zabite Killed/137 przed wynikiem, mimo swap-storage=false; bez błędu C# lub FAIL testu. Dodano 8 GiB swap na efemerycznym runnerze testów i odczyt free -h. Testy oraz wymagane bramki pozostają bez zmian. Wynik nowego HEAD musi potwierdzić tę poprawkę.

### 14.10.2026 — Codex 1, T04 rozpoczęte
- Zlecenie 22:35: codex/t04-bez-awatara od T52 401cb85 + merge T03 305503a; oba wpisy dokumentacji zachowane. PR #8 i #12 mają zielone CI; bez merge do main i bez zmiany ich gałęzi.
- Kolizja nieśledzonego Inbox: 2239 plików zgodnych z T03 (PNG SHA256, tekst po normalizacji CRLF). Dopasowano wyłącznie indeks Git i commit rozpoznający istniejące pliki; żadnego zapisu/usuwania w Inbox.
- Operator Editor wyłącznie Codex 1, PID 17636, 6000.6.5f1. Scena T52 czysta. Zakres T04: wycofana postać, dedykowane assety/instalatory, binding NativeGarden, testy i Docs/Evidence/T04. Model sesji bez przełączania; 0 kredytów/pakietów. NPC, pies i układ T52 chronione.

### 14.10.2026 — Codex 1, T04 implementacja
- Editor API: usunięto 30 obiektów dziewczynki i 45 plików/meta; pełny spis i hashe w Docs/Evidence/T04/removal.json, kopia Library/T04/Backup oraz historia Git. Binding NativeGarden usunięty, dedykowane instalatory/generator i garderoba poza Assets. Wspólne rig/shadow/animacje NPC zachowane.
- Układ ogrodu zgodny przed/po; jedyna różnica odczytu Transform to sterowana przez Canvas skala HUD (bez zmiany zapisanego transformu). Diff sceny przed rekompilacją: usunięta hierarchia/binding oraz nowe pola serializacji T03, bez innych zmian. Baseline T02 waliduje. GeneratedAssets automatycznie usunięte przez Unity zostały odtworzone z Git jako historyczne źródła poza Assets. Lokalna weryfikacja w toku.

### 14.10.2026 — Codex 1, T04 lokalnie PASS
- EditMode 30/30, PlayMode 2/2 PASS; rzeczywista zapisana scena water/harvest bez awatara, normalny profil bez zmian. Kompilacja bez błędów; scena zapisana, dirty=false. Zrzut after.png 1000x1000 w kadrze T52 sprawdzony wizualnie.
- Brak bazowy: pies nie występował w scenie T52 ani w jej sprite rendererach; T04 zachowuje stan, ale nie deklaruje jego działania (D28/T31 do implementacji). Halina/Basia/Zdzisław zachowują komponenty; biblioteka NPC i wspólny runtime pozostają. Dowody Docs/Evidence/T04/README.md.
- PR #14 do main utworzony: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/14 . Scalać dopiero po #8 i #12. Zielone CI oczekuje; T05 jeszcze nie rozpoczęte. 0 kredytów/generacji.

### 14.10.2026 — Codex 1, T04 CI zielone / start T05
- T04 PR #14 HEAD 127f659: CI run 38635218779 attempt 3 zakończony SUCCESS (EditMode i PlayMode + ci). Dwie wcześniejsze próby EditMode Killed/137 przed testami; ponowiono bez zmiany asercji. Bez merge.
- Dopiero po zielonym CI utworzono codex/t05-krople-bez-twarzy od T04. T05: inwentaryzacja emisji i dowody przed/po, oryginalna kropla bez twarzy, bez ingerencji w chronione kwiaty i Inbox. 0 generacji. WYMAGA AKCEPTACJI WLASCICIELA.

### 14.10.2026 — Codex 1, T05 referencje poprawione
- Audyt przed: deszcz/strumień/odpryski już wskazywały oryginalny Assets/ImportedEmber/drop.png bez twarzy. Uśmiechnięty HappyDrop używany tylko przez niepodłączony VFX_Watering.prefab i jego materiał; odłączono przez Editor API. Materiał Rain miał pustą teksturę — podpięto tę samą oryginalną kroplę.
- HappyDrop zabezpieczono w Docs/Evidence/T05/retired i Library/T05/Backup, usunięto z Assets przez API. Cutter nie wycina już twarzy, factory używa oryginału bez generacji. Scena i chronione kwiaty bez zmian; 6 źródeł w klatkach przed/po (aktywne, prefaby i legacy opisane osobno). WYMAGA AKCEPTACJI WLASCICIELA.

### 14.10.2026 — Codex 1, T05 lokalnie PASS
- EditMode 32/32, PlayMode 2/2 PASS; kompilacja bez błędów. 6 par klatek źródeł emisji 1000x1000 (powiększony laboratoryjny PreviewScene/BakeMesh, nie gameplay/telefon), raport 276 oryginalnych faz roślin: 0 wykrytych twarzy. HappyDrop wycofany po zabezpieczeniu; po audycie 0 referencji produkcyjnych.
- WYMAGA AKCEPTACJI WLASCICIELA. Scena i chronione oryginały bez zmian; Rain materiał jawnie wskazuje oryginalną kroplę. Dowody Docs/Evidence/T05/README.md. 0 generacji/kredytów; bez merge. PR #15: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/15 . Stacked na #14, scalać dopiero po #14/#8/#12 i odbiorze właściciela. CI tego PR do potwierdzenia.

### 15.10.2026 00:13 — Codex 2 zastepstwo
- Przejęcie jedynego operatora Editor do ~01:06 na zlecenie właściciela. Start T05 b5a7e2b; śledzone pliki czyste, nieśledzone AgentScripts i Inbox/Masks nietknięte. Fetch origin wykonany; main 8ae2f4a zawiera #16.
- Kopia clean na codex/t05-local-verification z dokładnego HEAD T05. Nowe batchmode EditMode 6000.6.5f1 -nographics w toku; XML jeszcze brak, nie jest to PASS. Historyczne 32/32 i 2/2 nie zastępują tej weryfikacji. Bez push/rebase/merge, PlayMode CI i kredytów.
- Nowy wynik kopii clean: EditMode XML codex2-editmode.xml 32/32 PASS, failed=0, skipped=0; proces batchmode zakończony. Uruchomiono lokalne PlayMode; rebase/push nadal czekają na jego XML.
- 15.10 00:18: Nowe lokalne PlayMode XML codex2-playmode.xml 2/2 PASS, failed=0, skipped=0. Oba zestawy na b5a7e2b w clean, Unity 6000.6.5f1 batchmode -nographics; XML w Docs/Evidence/T05. W clean testy przepisały tylko raporty T02 apply/dry-run (kopie zachować); aktywna scena Edit Mode/dirty=false. T05 nadal WYMAGA AKCEPTACJI WLASCICIELA.

## 15.10.2026 10:30–10:45 — praca bez okien i fokusu na PC właściciela (Grok Bot)

Prośba właściciela: Unity nie może wyskakiwać na główny ekran, a okna (zapis, „modified externally”, zgody) odpowiadamy my.
- **Przyczyny:** agenci wołali `unity command editor_focus` i `unity recompile --focus` (aktywuje okno Unity); `editor_play` i PlayMode `run_tests` w żywym Editorze; git checkout pod otwartą sceną dawał modal „The open scene(s) have been modified externally” (10:02 zablokował Codex 1). Poranne UAC: Codex 2 (`.codex2`) nie miał ukończonego setupu sandboxa „elevated”, więc każde polecenie odpalało `codex-windows-sandbox-setup.exe` (to też przyczyna „zawieszeń” codex2 o 04:10 i 05:15).
- **Zasady (obowiązują):** `%USERPROFILE%\ember-agent-logs\AGENT_RULES_UNITY.txt`, doklejane automatycznie przez `start-codex.ps1` i `start-grok.ps1`; skrót w AGENTS.md (PR #29). Testy, buildy i nagrania tylko `run-unity-batch.ps1` (batchmode, ukryte okno, odmawia uruchomienia na żywym ember-unity). Launchery uruchamiać przez `run-hidden.ps1`.
- **PR #29:** `Assets/Editor/AgentAutomation` (aktywne przy `agent-mode.on` / `EMBER_AGENT_MODE=1`): zapis scen przed Play, Game view „Play Unfocused”, `PrepareForExternalChange()` / `RestoreAfterExternalChange()` wokół operacji git, `AgentDialogs`.
- **Na PC:** watchdog okien `unity-dialog-watchdog.ps1` (Reload tylko przy czystej scenie, Save przy pytaniu o zapis, reszta → `dialog-alert.txt`); HKCU `ForegroundLockTimeout` = 2147483647 (kopia w `backup-1015`); Codex 2 `[windows] sandbox = "unelevated"` (bez UAC, test 10:34). UAC systemu nie ruszany.
- **MCP Unity (decyzja właściciela 10:33):** lokalny serwer `unity mcp --project-path <ember-unity>` (com.unity.pipeline, bez tokenu chmury) zarejestrowany w Codex 1/2 (`unity_editor`) i Grok (`unity-pipeline`). Test na żywym Editorze odpali się sam po zwolnieniu Editora przez Codex 1 (`ember-agent-logs\mcp-test\mcp-test-report.txt`).
