# PRZEKAZANIE dla bota-następcy — Ember Isles / „Mój Ogródek” (Unity)

> **Stan na:** sobota 17.10.2026, ok. 03:05 (czas Europe/Warsaw, CEST). Zlecenie: Kacper Kretowicz (prośba z 16.10: dokument przekazania ok. 03:00; pełna aktualizacja o 10:30 razem z procentami limitów).
> **Przygotował:** Grok Bot (executor koordynacji). Dokument tylko **zbiera** stan i decyzje. Niczego tu nie zmieniono ani nie rozstrzygnięto.
> **Sekretów tu nie ma.** Są tylko nazwy katalogów kont i zmiennych. Nigdy nie czytaj ani nie wypisuj `auth.json`, `.credentials*`, `*.env`, `hosts.yml`, keyringów itp.
> **Oznaczenia:** ✅ zweryfikowane w plikach, `gh` lub `ps` w trakcie pisania; ⚠️ **NIEZWERYFIKOWANE** (z dziennika, pamięci albo starego pliku, nie dało się potwierdzić).
> **Kopia w repo:** `Docs/Handoff/PRZEKAZANIE_2026-10-17.md`, gałąź `docs/przekazanie-2026-10-17`, draft PR #60 (tylko dokumentacja, nie scalać bez potrzeby; worktree `/workspace/wt-docs-przekazanie`, sparse checkout tylko `Docs/Handoff`).
> **Do aktualizacji o 10:30:** sekcje 1, 5 (procenty limitów), 6 i 7 (patrz sekcja 8).

---

## Spis
1. Streszczenie stanu (17.10, ok. 03:00)
2. Plan produkcji: etapy, zadania, statusy, PR
3. Wszystkie decyzje i zakazy Kacpra (z datami)
4. Otwarte pytania tak/nie czekające na Kacpra
5. Konta, limity, uruchamianie modeli, zasady przydziału
6. Otwarte PR, ich stan i kolejność scalania
7. Co pracuje w nocy (procesy, gałęzie, worktree, prompty, harmonogram)
8. Routine'y i harmonogram raportów
9. Co zostało do zrobienia (priorytety)
10. Ważne ścieżki plików i narzędzia
11. Lista rzeczy niezweryfikowanych

---

## 1. Streszczenie stanu (17.10, ok. 03:00)

- **Projekt:** przytulna mobilna gra ogrodnicza 2D „Mój Ogródek / Ember Isles”. To port z three.js do **Unity 6000.6.5f1** w stylu Hay Day (Hay Day daje układ i skalę, nasze referencje styl i kolory, Cats & Soup animacje). Repo: prywatne `github.com/kacperkretowicz-wq/ember-isles-unity`. ✅
- **main = `0af8ecd`** (16.10 19:31, merge #49). Od 19:32 16.10 nic nie scalono. ✅ Otwartych PR: **24** w chwili sprawdzania, teraz 25 z draftem #60 tego dokumentu. ✅
- **Kacper odrzucił wygląd 16.10 o 22:36:** W1 (#40) jest lepszy, ale nieprzyjęty, a W2 (#54, wtedy r11) nieprzyjęty. W nocy trwają rundy poprawek:
  - **W1:** r8 i r9 wypchnięte do #40, head `6928608` (02:18): lint 0 FAIL, render 452/0, EditMode 156/0. ✅ Brak odbioru wizualnego r9 przez koordynatora i brak kolejnej rundy. W1 stoi od ok. 02:18.
  - **W2:** r12–r15 wypchnięte do #54, head `1edfc10` (02:16): EditMode 75/75, odbiór 0 FAIL, trawa 47,76%. ✅ **r16 przerwał limit konta** (`.codex2`). Odbiór r16 pada na `layout_r16.py` („Nie można podłączyć P-r16-pasieka”). Zmiany r16 są **niezacommitowane** w `/workspace/wt-w2-budowa` (119 pozycji w `git status`). Poprawka r16b jest zaplanowana na 04:07. ✅
  - **#54 jest znowu CONFLICTING**, bo baza `claude/w1-petla` przesunęła się na W1-r9. Konflikt dotyczy tylko `Docs/STAN_PROJEKTU.md` (sprawdzone `git merge-tree`). ✅
- **Stragan (#58, Claude B):** model „sprzedaż każdemu klientowi z kolejki” i plac targowy jako wczesne odblokowanie są wypchnięte (`12549cb`, em-5 196/196). Runda 2 (PROMPT-B3, od 02:31) zrobiła lokalny commit **`7c6e164` (02:53), NIEWYPCHNIĘTY** (gałąź ahead 1):
  - plac poza tempem miejsc i krok samouczka „odblokuj plac” przed Basią;
  - `GardenEvidence.cs` na kolejce klientów;
  - przywrócone progi testów ≤50% / +25%.
  
  Unity **em-6 na `7c6e164`: 196/197, 1 FAIL** `T13TutorialTests.ExistingProfileStaysUntouchedAndBasiaDoesNotCompleteTheSale`. ✅ Spec panelu T14 (`Docs/Plan/SPEC_T14_PANEL_STRAGANU.md`, 228 linii) leży w drzewie jako **nieśledzony plik**. **Claude B trafił na limit sesji ok. 03:02 (reset 07:30).** Nie ma zaplanowanego wznowienia B. ✅
- **Claude A** (T24 progi odkryć + „Urządź”, gałąź `claude/urzadz-t24`):
  - etap A wypchnięty jako `9d9ab4d` ✅ (wpis 02:50 w ocena.md mówi „bez commita”, to nieaktualne);
  - etap B („Urządź”) niezacommitowany w `/workspace/wt-claude-a-noc` (nowy `GardenDecor.cs`, 486 linii, i zmiany w 4 plikach);
  - limit sesji od 02:22, reset 06:20. Wznowienie `resume-0621.sh` czeka (PID 82965). ✅ Draft PR jeszcze nie istnieje.
- **Konta Codex są prawie wyczerpane** (szczegóły w sekcji 5): `.codex-b` i `.codex-c` mają 100% tygodnia do 23.10 09:08. `.codex` ma 98% tygodnia, a jego 5 h odnawia się o 04:06. `.codex2` ma 46% tygodnia, 5 h do 06:35. `.codex-a` ma 5 h do 04:06 (tydzień nieznany). Konto `.codex-d` było nieużywane od 12.10 (⚠️ czy jest zalogowane?).
- **Teraz (03:05) nie pracuje żaden model.** Czekają 4 harmonogramy: 04:07 `.codex-a` (narzędzia r2), 04:07 `.codex` (W2-r16b), 06:21 Claude A. Claude B i `.codex2` (od 06:35) **nie mają zleceń**. Kacper chciał, żeby modele pracowały całą noc. Obecna przerwa wynika z limitów.
- **Zasoby:** RAM ok. 7–12 GB dostępne, dysk 38 GB wolne (71%). Box po restarcie ok. 00:38 (uptime ok. 2:22). PC Kacpra BOK-016 jest **offline** (ListMachines: connected=false), więc CI na self-hosted runnerze nie działa. ✅
- **Cisza do Kacpra do raportu 10:30** (raport musi zawierać procenty limitów).

---

## 2. Plan produkcji: etapy, zadania, statusy, PR

**Źródło planu:** `Docs/Plan/PLAN_PRODUKCJI/` w repo (`01_DECYZJE_I_AKTUALIZACJE.md`, `02_BIBLIA…`, `03_PLAN_WYKONAWCZY.md` z 54 kartami T00–T53, `04…08`, `STATE.md`, `dane/`, `narzedzia/`). Kopia źródłowa leży w `/workspace/moj-ogrodek/PLAN_PRODUKCJI`. Status kart w repo: `Docs/STAN_PROJEKTU.md`.

Mapa v3 (`Docs/Plan/Architektura_mapy_v3/`) jest zatwierdzona 15.10 15:12 i **nietykalna**. Nowe plany tylko ją uzupełniają.

### 2a. Budowa sceny warstwami (decyzja Kacpra, USTALENIA „Plan i architektura”)
Kolejność: W1 mapa, trawa, ścieżki, płot, dom, grządki → W2 budowle i strefy → W3 spójność → W4 ikony, grafika, cienie, postacie → W5 animacje → W6 ograniczenia i etapy → W7 rozgrywka, odblokowania, scenariusze. Każda warstwa przechodzi odbiór.

| Warstwa | Status | PR / gałąź | Uwagi |
|---|---|---|---|
| W0 narzędzia sceny | **zrobione** (scalone 16.10) | #38, #45, #46, #49 | PlanSceneBuilder, SceneLogicLint, AutoFixLoop, korpus wpadek |
| W1 | **w toku, wygląd NIE** (22:36) | #40 `claude/w1-petla` @`6928608` | r9: plan 0 FAIL, render 452/0, EditMode 156/0. Odbiór wizualny r9 do zrobienia. Do poprawy: dwa style płotów, widoczne prostokąty rezerwacji, płaska trawa (ocena r8), powtarzalne rabaty (Kacper). Plac targowy pokazany jako zablokowany z kłódką |
| W2 | **w toku, wygląd NIE** (22:36) | #54 `codex/w2-budowa` @`1edfc10` (base `claude/w1-petla`) | r15 75/75. r16 przerwany (niezacommitowany), r16b zaplanowany 04:07. CONFLICTING tylko w STAN_PROJEKTU.md |
| W2 logika | **gotowe (draft)** | #57 `codex/w2-logika-odblokowan` @`0e36c97` | przeszkody, działki, tabliczki, wspólny cel, zapis. Scalać po #55. Pytania w sekcji 4 |
| W3 spójność | **czeka** | — | po odbiorze W1/W2 |
| W4 assety | **częściowo** | #50 `codex/w4-assets` @`2d1ac46` (base `claude/w1-petla`) | stragan L1 bez beczek + tabliczka z kłódką. Po 22:39 stragan ma być **dużym placem targowym** wg R04, więc ten asset prawdopodobnie nie wystarczy (⚠️ brak decyzji co do nowego assetu) |
| W5 animacje | **czeka** | — | m.in. animacja bukietu Basi od nowa (#17 odrzucony) |
| W6 ograniczenia i etapy | **czeka** | — | |
| W7 rozgrywka i odblokowania | **częściowo** (logika) | #53, #55, #57, #58, `claude/urzadz-t24` | patrz karty T13, T14, T21, T22, T24, T26 |

### 2b. Karty T00–T53 (`03_PLAN_WYKONAWCZY.md`)
Statusy ustalone z `Docs/STAN_PROJEKTU.md` (main), `review/KOLEJKA_PR.md`, `gh` i dziennika. Karty bez PR są „do zrobienia”.

**F0 — zgodny punkt startowy**

| Karta | Status | PR |
|---|---|---|
| T00 repo, LFS, CI | zrobione (CI self-hosted na BOK-016; billing GitHub Actions zablokowany do 1.11) | — |
| T01 zabezpieczenie i reguły | zrobione | #1 |
| T02 ochrona 6 rabat, kwiatów, stołu | zrobione | #5 |
| T03 akcje bez postaci | gotowy, **pominięty przy scalaniu 16.10** (zmienia wygląd: tint gleby, efekty podlewania). **Wymaga akceptacji Kacpra.** Blokuje #14 i #15 | #8 |
| T04 bez awatara | czeka (wizualny, po #8 i #12 + akceptacja) | #14 |
| T05 krople bez twarzy | czeka (po #14) | #15 |
| T06 import Inbox | zrobione (narzędzie + paczka); integracja w T53 | #2, #9 |
| T49 maski/przebarwianie | logika scalona (#4). Editor #10: Kacper 15.10 23:23 „OK co do idei, poprawić maski, nie scalać przed poprawką”. Narzędzie TintCoverage (#41) scalone | #10 |
| T52 układ ogrodu | #12 (r3) **NIE** (15.10 23:23), CONFLICTING, HOLD. Układ realizowany warstwami W1/W2 wg v3 | #12, #40, #54 |
| T53 integracja assetów Inbox | do zrobienia (częściowo W4 #50) | — |

**F1 — dopracowany działający ogród**

| Karta | Status | PR |
|---|---|---|
| T07 Basia | **odrzucone** („do wyrzucenia”, 15.10 23:23). #17 zamknięty, robić od nowa w W5 | (#17 closed) |
| T08 Zdzisław | czeka na akceptację wizualną | #18 |
| T09 życie NPC | po #18 | #19 |
| T10 HUD i kadr | „decyzja po mojej stronie; przyciski ładne, pasujące do stylu” (Kacper 15.10 23:23). Tytuł PR: WYMAGA AKCEPTACJI | #20 |
| T11 dotyk grupowy | HOLD (łańcuch) | #21 |
| T12 dźwięki | HOLD | #22 |
| T13 samouczek | HOLD (#23). Nowy start + samouczek 3 dni: draft #55 | #23, #55 |
| T14 sprzedaż i stragan | HOLD (#24). Ekonomia straganu: draft #58. Panel T14: spec gotowa (koordynacja + nieśledzony plik w wt-claude-rdzen), UI do zrobienia (Codex) | #24, #58 |
| T15 zapis | HOLD | #26 |
| T50, T16, T17 | do zrobienia | — |
| (testy rdzenia) | draft, stacked na #26 | #43 |

**F2 — dane i pełna alpha**

| Karta | Status | PR |
|---|---|---|
| T21 parcele i kamera | częściowo: odblokowania mapy #53, logika W2 #57 | #53, #57 |
| T22 dom, szklarnia, koszty | częściowo w #53 (katalog, zakup, Halina) | #53 |
| T24 symulacja i ekonomia | model tempa #48 **przyjęty jako baza** (16.10 13:14). Progi odkryć (maks. 2 gatunki naraz): `claude/urzadz-t24` @`9d9ab4d`, bez PR | #48, (gałąź) |
| T26 urządzenie i dekoracje | **w toku** (Claude A, etap B „Urządź”, niezacommitowany) | — |
| T18–T20, T23, T25, T27, T28, T51, T45 | do zrobienia (T28 album: Kacper „NIE dla albumu”, 15.10 19:48) | — |

**F3–F5** (T29–T48): nierozpoczęte.

### 2c. Narzędzia jakości (stała zgoda Kacpra na tworzenie narzędzi)
Lista: `/workspace/koordynacja/asystent-narzedzi/PROPOZYCJE_NARZEDZI.md`.
- **Scalone 16.10:** 1–3 (w #40 oraz #45/#46), 4 GoldenFrame #47, 5 ZoomSheet #42, 6 TintCoverage #41, 7 DepthRule #44, 9 ShadowContact #39, 10 Korpus #49, 11 UnityBatchRunner #51, 12 VisibilityCheck #52.
- **Otwarte:** 13 ReloadPixelParity #56 (draft) i 14 Polerka offline #59 (draft, `13c1aad`, 40/40 unittest). Polerka wymaga kalibracji: dużo fałszywych alarmów.
- **8 StackGuard:** zbędny.
- **Uwaga:** poprawki do #59 leżą niezacommitowane w `/workspace/wt-narzedzia` (`Tools/Polish/` nieśledzone; gałąź lokalna wskazuje `0af8ecd`, a nie `13c1aad`). Runda r2 jest zaplanowana na 04:07.

---

## 3. Wszystkie decyzje i zakazy Kacpra (z datami)

Źródło główne: `/workspace/koordynacja/USTALENIA_KACPRA.md` (✅ przeczytany w całości; tam są pełne brzmienia). Uzupełnienia pochodzą z `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md`, z handoffu poprzedniego bota (`Docs/Handoff/HANDOFF_GROK_BOT.md`, 15.10 15:25) i z pamięci bota. **Przy sprzeczności obowiązuje decyzja późniejsza.**

### 3.1 Rola, tryb pracy, komunikacja
- Koordynator jest kierownikiem projektu. Gra ma iść do przodu, nic nie pomijamy, blokady rozwiązujemy (narzędzie, inny model, ktoś nad tym siedzi).
- Kacper dał pełne zgody na pracę autonomiczną. **Nic nie wysyłamy w imieniu Kacpra.** **Wizualne PR scalamy tylko po jego akceptacji.**
- Raport tak/nie codziennie o 19:30. Piszemy prostą, naturalną polszczyzną. Propozycje mają być tylko sensowne: Kacper krytykował bezsensowne zadania i słabą polszczyznę.
- Pamiętać wszystko, co pisze Kacper. Raz zapomniany został limit Claude'a, tego nie powtarzać.
- Gdy skończy się limit Groka, powiedzieć Kacprowi.
- **16.10 (noc):**
  - pełna zgoda na użycie analizy Hay Day, referencji wizualnych, ~1000 assetów projektu i nowej generacji, żeby znaleźć nowe pomysły na styl i kolory;
  - **zero wiadomości do raportu 10:30**;
  - modele mają pracować całą noc;
  - zespół pracuje przez noc, mapa i miejsca mają być dopracowane;
  - stała zgoda na tworzenie nowych narzędzi.
- **16.10:** przekazanie ok. 03:00 (ten plik). Raport 10:30 **z procentami limitów**, a wtedy ten plik ma być zaktualizowany o procenty i bieżący stan.
- Gra ma być przyjemna, ale też wymagająca i wciągająca (16.10).
- (Odziedziczone, handoff 15.10) Odpowiadać po polsku, krótko i konkretnie. Kacper nie lubi długich wywodów, pytań o drobiazgi, kopiowania referencji 1:1 i przypadkowych obiektów. Alert natychmiast przy awarii (PC offline, zawieszony model, limit bez zastępstwa, brak dysku), ale **tej nocy obowiązuje cisza do 10:30**. Na PC Kacpra żadnych okien na pierwszym planie, wszystko w tle.

### 3.2 Plan i architektura
- **GŁÓWNY plan = PLAN_PRODUKCJI + repo.** Mapa v3 zatwierdzona 15.10 15:12 („w końcu układ jest git, brawo”) i **NIENARUSZALNA**. Wcześniej rozpisane zadania (T52, grupa A, F1, T53, T07…) idą dalej.
- Architektura obejmuje ruch postaci, rów i wodę, które drzewa gdzie, co obok czego, plan rozgrywki i rzeczy, o których nikt nie pomyślał.
- Budowa warstwami W1–W7 z odbiorem (sekcja 2a).
- Hay Day = układ i skala; nasze referencje = styl; Cats & Soup = animacje. **Bez psa, postaci gracza i buziek** (pies i zwierzęta dopiero w T31; twarze mają tylko NPC).
- 15.10 (handoff): ~1000 grafik z Inbox używamy bez przeróbek. Repo jest jedynym źródłem prawdy.

### 3.3 Jakość sceny (zakazy)
- Logika sceny ponad wynik. **Każdy FAIL logiki = NIE.** Oceniamy surowo.
- **Zakaz składania obiektów z ikon.** Każdy obiekt to jeden spójny izometryczny sprite z cieniem. Cienie pod wszystkim.
- Najpierw plan sceny i inwentarz assetów, potem narzędzie Unity rozmieszcza obiekty wg planu. Bez czterech rund prób.
- Korzystamy z narzędzi Unity (Unity AI, 1000 pkt) albo budujemy własne.
- **16.10 13:21:** NIE używać jako referencji obrazu „po” (`review/porownanie-przed-po/po.png`) ani obrazu z generatora. Układ ma wynikać z logiki i pierwotnych ustaleń (PLAN_PRODUKCJI, HAYDAY_ZASADY, POMIARY). Sceneria ma być ciekawa i wypełniona rzeczami do użycia albo kupienia/odblokowania.
- **16.10 22:38 (lewitacja):** obiekty nie mogą lewitować. Cień kontaktowy dokładnie pod podstawą, pivot u podstawy, sortowanie wg Y. Nic nie stoi na ścieżce ani nie nachodzi na inny obiekt. Podział na strefy (rdzeń, sad, łąka/rabaty, staw, działki) zamiast równego rozsypu krzewów. **Lint i regresja lewitacji obowiązkowe; FAIL lewitacji = wygląd NIE.**

### 3.4 Modele
- **Grok NIE robi scen ani grafiki. Scenę ustawiają wyłącznie Codexy.** Antigravity (agy) został zatrzymany 16.10 ok. 21:20 za złamanie tej zasady (robił W2-r11).
- Codex robi self-review, potem jedną ocenę wykonuje Antigravity (4 konta, rotacja). Cel ≥8/10.
- **Codex: maksymalnie `xhigh`, nigdy `ultra`** (naruszenie z 16.10 09:28 usunięte).
- **Claude Opus 5.5: maksymalnie `--effort max`, nigdy ultracode** (16.10).
- Claude: Opus do najcięższej pracy, Sonnet do lżejszej. **16.10 15:40:** drugie konto Claude (B, `CLAUDE_CONFIG_DIR=/home/box/.claude-b`). Gdy A trafi na limit, pracę przenosimy na B, albo B dostaje duże zadania W2 na Opus 5.5.
- Cursor dsw59406 (`~/cursor3`): limit do 08.11, używać `~/cursor2`.
- **Tylko jeden model naraz w Unity.** Równolegle tylko gdy trzeba. RAM: nigdy więcej niż 2 ciężkie procesy, przed startem sprawdzić `free -g`. Batch tylko pod `flock /workspace/koordynacja/unity-batch.lock` przy available >4 GB.

### 3.5 Decyzje datowane (chronologicznie)
- **15.10 19:48 (lista 1–22):**
  1. T52 r3 nie jest scalany;
  2. bez beczki przy straganie;
  3. **bez tabliczek „Na sprzedaż”**, tylko miejsca do odblokowania;
  4. **tak, najpierw 3 pierwsze dni**;
  5. samouczek do 3 min z nawozem dopuszczalny, ale szukamy lepszych opcji;
  6. tak dla animacji odsłonięcia;
  7. sąsiedzi różni;
  8. bez pay-to-win;
  9. nie każdy poziom musi dawać coś widocznego;
  10. wymiana sadzonek i limitowany przedmiot dopuszczalne;
  11. tęcza tak, bez ikony pogody;
  12. pory roku i festiwal tak;
  13. łowienie tak;
  14. nie dla płatnych kompanów;
  15. super nawóz od Haliny losowo albo za duży quest;
  16. nie dla pakietu startowego;
  17. wystawa ładna, pocztówka nierozstrzygnięta;
  18. ulepszenia wizualne domu i szklarni dopuszczalne;
  19. nie dla kalendarza i serii;
  20. odcinki Haliny do przerobienia (bezsensowne, słaba polszczyzna);
  21. **nie dla albumu**;
  22. powiadomienia tylko za zgodą, maks. 2 dziennie.

  ⚠️ Pełna lista jest **tylko w niezacommitowanej** kopii `/workspace/ember-unity/Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md`, nie ma jej w main.
- **15.10 20:18:** Hay Day ma ktoś naprawdę przechodzić (nie tylko oglądać), analiza ma być długa i rzetelna.
- **15.10 20:37:** cisza do raportu 23:00 (wyjątek: logowanie Google do emulatora).
- **15.10 (środowisko):** emulator Hay Day na boxie NIE działa (nested KVM crash). Nie próbować KVM.
- **15.10 23:14:**
  1. force-push #26: TAK (wykonany);
  2. Hay Day: emulator na PC Kacpra 16.10 08:00, 8 h danych (później zmienione, patrz 16.10 rano);
  3. plan sceny raczej TAK; stragan nie za duży (skala 0,41 domu) — później zmienione 13:14 i 22:39;
  4. dom L2 wygląd + ekonomia L1, dok 4 wejścia bez Albumu: TAK;
  5. start gry jak teraz (6 pustych grządek + stokrotka) — później doprecyzowane 16.10 09:01 i 22:36.
- **15.10 23:23 werdykty:** #10 OK co do idei, poprawić maski, nie scalać; #12 T52 r3 NIE (r4 przez narzędzie); #17 DO WYRZUCENIA (zamknąć, od nowa w W5); #20 HUD i #8 podlewanie: decyzja po stronie koordynatora (przyciski ładne; #8 najpierw render i kontrola logiki).
- **15.10 23:30–23:33:** stos #18–#26 przepiąć bez T07 i zamknąć #17 (wykonane 16.10 01:40, testy 81/81 + 13/13).
- **16.10 rano:**
  - Hay Day: zamiast emulatora długie przejścia innych graczy (od poziomu 1). Bez dekompilacji i reverse engineeringu;
  - tylko legalne, darmowe źródła, nic nie kupujemy;
  - na BOK-016 Kacper pracuje: wszystko tylko w tle, bez okien.
- **16.10 09:01:**
  1. start nie pusty, tylko uszczuplony (zasoby pod samouczek);
  2. wzorce kadrów: screeny z gry + ulepszenie przez Codexa OK;
  3. **stragan BEZ beczek**;
  4. nic nie kupujemy, Hay Day z filmów.
- **16.10 13:14:**
  1. **model tempa z #48 = baza** do strojenia;
  2. W2: trawa w kadrze telefonu do ~60%, budżet obiektów wyraźnie wyżej, ma wyglądać pełno;
  3. W1 niezatwierdzone bez nowego assetu straganu; **stragan NIE przed domem**, tylko w logicznym miejscu sprzedaży (przy ścieżce, na skraju od strony drogi/klientów).
- **16.10 13:19 (W2):**
  - cała szeroka trawa ma mieć sieć ścieżek i miejsca do odblokowania: zablokowane działki i rozszerzenia, działki pod przyszłe budynki z tabliczką poziomu/kłódką. **Zasada Hay Day: każdy nowy system pojawia się wcześniej na mapie jako zablokowany obiekt** (`HAYDAY_ZASADY.md`);
  - trawa ~50–60%;
  - stragan na skraju przy ścieżce;
  - **stodoła NIE jako budynek** (zablokowana działka pod nią OK).
- **16.10 22:36:**
  1. **W1 #40 lepiej, ale NIE zaakceptowane.** Powtarzalne identyczne rabaty wyglądają nienaturalnie (zrzut `…/attachments/fc5f83c1….png`). Do poprawy trawa i rozmieszczenie, więcej jakości, przytulności, kolory wg referencji;
  2. **W2 #54 NIE zaakceptowane.** Z bliska obiekty źle rozmieszczone, część bez sensu, część niepasująca do terenu. Ma być różnorodnie, ciekawie, przytulnie, logicznie, kolory wg referencji/Hay Day, najwyższa jakość, **na naszych istniejących assetach**;
  3. **stragan z dala od domu, sprzedaje WSZYSTKIM klientom** (nie tylko kupcom). Model ekonomii zmienić (Claude B, #58) z zachowaniem balansu. **Klik w stragan otwiera widok jak obraz referencyjny** (stoisko ze sprzedawcą u góry, nasiona do kupienia na dole), spec panelu do T14;
  4–7. zostawione koordynacji (utrzymać): limit działek 48 h / 3 na tydzień; start **12 monet / 1+5 nasion / 24 wody**; koszty przeszkód **35/15/25**; **max 2 gatunki naraz**. Cel: przyjemne i wciągające.
- **16.10 22:38:** lewitacja (sekcja 3.3).
- **16.10 22:39 (stragan = plac targowy):** stragan to **DUŻE, osobne miejsce** na mapie (plac targowy wg referencji R04: stoisko ze sprzedawcą, towary i nasiona), **jedno z PIERWSZYCH odblokowań**. Tabliczka z kłódką od startu, odblokowanie wcześnie w samouczku. Nie mały obiekt przy drodze. W2: strefa/plac z dojściem. W1: pokazany jako zablokowany z tabliczką. Dane #55/#57/#58: stragan jako wczesne odblokowanie zamiast dostępnego od startu.
- **16.10 23:40 (odpowiedzi koordynatora z upoważnienia Kacpra na 8 pytań #58):**
  1. kolejka 2 osoby (dom L1) / 4 (dworek), klient co 20 min, partia do 10 szt./60 monet, obsługa automatyczna: TAK;
  2. rezerwa „nie sprzedawaj” w T14: TAK;
  3. plac za 10 monet, stopień 1, tabliczka od startu, pierwszy cel: TAK;
  4. **plac NIE liczy się do limitu 3 miejsc/tydzień** (otwiera go samouczek);
  5. strażnik tempa **zostaje 8 chwil** w pierwszych 3 h (bez obniżania do 7), naprawa przez progi odkryć (T24);
  6. odkrycia maks. 2 gatunki naraz: TAK, osobne zadanie T24;
  7. samouczek #55: krok „odblokuj plac za 10 monet” przed sprzedażą Basi: TAK;
  8. cel na monety po dworku („Urządź” z dekoracjami): TAK, osobne zadanie.

### 3.6 Odziedziczone po poprzednim bocie (handoff 15.10, nadal obowiązujące, o ile nie zmienione wyżej)
- Dok = 5 wejść (Sklep, Spiżarnia, Urządź, Okolica, Album) z 15.10 11:12. **Zmienione 15.10 23:14:** dok 4 wejścia bez Albumu (także 19:48 pkt 21).
- Start = 6 pustych grządek, sadzenie w samouczku (11:12). Doprecyzowane 16.10: start uszczuplony 12 monet / 1+5 nasion / 24 wody.
- Mapa v3: działka 20×20, dom 4×4 (~1,74×), 6 grządek 2×2 w siatce 2×3, zoom 1,0 / 1,4 / 0,25, 4 bramy, 24 grządki w 1.0 (+16 po premierze). Szczegóły w `Docs/Plan/Architektura_mapy_v3/README.md` i `skala-v3.md`.
- Układ nie jest kopią 1:1 referencji: ma być podobny, lepszy, logiczny, bez przypadkowych obiektów (15.10 12:06).
- Wykrywanie limitu Codexa tylko frazą „hit your usage limit”.
- Sprawdzić bazę gałęzi przed każdą kartą (`git merge-base`). Stackowanie na gałęzi bez wymaganych kart jest zabronione.
- Gemini tylko do oceny zrzutów i tylko przez koordynatora.

---

## 4. Otwarte pytania tak/nie czekające na Kacpra

> Pytania rozstrzygnięte już 22:36 (pkt 4–7) i 23:40 (8 odpowiedzi) pominięto. Nie zadawać ich ponownie.

**A. #55 start + samouczek** (`/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/WYNIK.md`, sekcja „Pytania”). Pkt 1 (12 monet / 1+5 / 24 wody) rozstrzygnięty 22:36.
1. Czy pierwszy tydzień ograniczamy do uprawy, straganu i opcjonalnej rozbudowy, a dzień 3 utrwala pętlę bez nowego systemu próśb/warsztatu?
2. Czy D2/D3 liczymy jako 24/48 h wieku ogrodu, a odstęp jako 10 min aktywnej gry (z przerwą po powrocie offline)?
3. Czy zakup pierwszej pary może nastąpić później niż D2, z „Później” bez blokady samouczka?

Do tego sprzeczności ze starszymi dokumentami: 120→12 monet, stragan L7→start (teraz plac jako wczesne odblokowanie), Album i pies w starym planie.

**B. #57 logika W2** (`/workspace/koordynacja/noc/codex-c-w2logika/WYNIK.md`). Pkt 2 (koszty 35/15/25) rozstrzygnięty 22:36; czasy oczyszczania 60/30/45 s ⚠️ nie zostały wprost potwierdzone.
1. Czy przesunąć udostępnienie funkcji w kroku 11 samouczka z D2 na D3?
2. Mapowanie materiałów deski→plank, kamienie→stone, sznurki→rope, bez nowych typów?
3. Koszt herbaciarni dokładnie jak w katalogu r8, bez dodatkowych 3 ziół z biblii r.5?

**C. Panel T14** (`/workspace/koordynacja/specs/T14-panel-straganu.md` §12; plik zaktualizowany przez Claude B 02:57):
1. Za ladą stoi Pani Halina (istniejący sprite i portret R01)? (alternatywa: Basia albo sprzedawczyni bez twarzy)
2. Zakładki „Narzędzia” i „Dekoracje” od startu zablokowane jako „Wkrótce”?
3. „Max 2 gatunki naraz” = maks. 2 nowe gatunki w jednej chwili i maks. 2 znaczki „Nowość” (a nie limit zakupu trzeciego gatunku)?
4. „Nie sprzedawaj” działa na cały gatunek (wszystkie jakości)? (alternatywa: „zostaw N sztuk”)

**D. #53 odblokowania mapy** (`review/CLAUDE_ODBLOKOWANIA.md`, 9 pytań). ⚠️ **Status niepewny:** miały iść w raporcie 22:30, ale w USTALENIA nie ma zapisu odpowiedzi. Część mogła się zdezaktualizować przez decyzję 22:39 (pyt. 8 „stragan od startu” jest sprzeczne z decyzją o placu jako wczesnym odblokowaniu). Lista:
1. stany zablokowane → wkrótce → do kupienia → odblokowane, tabliczka stopień wcześniej;
2. Halina jeden cel naraz, kolejny ≥10 min po nowości;
3. Halina odpoczywa 45 min po prośbie;
4. dom L2 i szklarnia L1 do kupienia, gdy systemy działają;
5. parcela 2 w 1.0 za 900 monet;
6. 20 działek W2 r7 jako „Wkrótce”;
7. nadmiar monet stroimy po stronie straganu;
8. ~~stragan od startu~~ (nieaktualne po 22:39);
9. rabaty 7–24 w parach i miejsce na parę 23–24.

**E. Akceptacje wizualne** (zawsze po stronie Kacpra): W1 (#40, najnowszy render r9), W2 (#54, najnowszy r15/r16b), #8 T03, #10, #12, #14, #15, #18–#20, #50 oraz nowy asset placu targowego (W4).

**F. Odziedziczone otwarte z handoffu 15.10** (⚠️ nie wiadomo, czy zamknięte):
- czy T52 obejmuje kamerę/zoom, czy zostają w T21;
- przycisk „Odsącz” (T03);
- Basia za młodo;
- dźwięk przelania (#22);
- billing GitHub Actions / self-hosted do 1.11;
- dysk C na BOK-016;
- pocztówka (19:48 pkt 17).

---

## 5. Konta, limity, uruchamianie modeli, zasady przydziału

### 5.1 Limity (czas Europe/Warsaw)
Źródło: zdarzenia `rate_limits` w sesjach Codexa, `rate_limit_event` w stream-json Claude'a i linie „hit your usage limit” w logach. **To odczyt z ostatniej sesji danego konta, nie odczyt na żywo.**

| Konto | 5 h | Tydzień | Stan z | Uwagi |
|---|---|---|---|---|
| Claude A (domyślny, `CLAUDE_CONFIG_DIR` nieustawiony) | **100%**, reset **06:20** | **59%**, reset **23.10 00:00** | 02:22 | „hit your session limit · resets 6:20am” ✅ |
| Claude B (`CLAUDE_CONFIG_DIR=/home/box/.claude-b`) | **100%**, reset **07:30** | **22%**, reset **22.10 15:00** | ok. 03:02 | „hit your session limit · resets 7:30am” ✅ |
| Codex `.codex` | **100%**, reset **04:06** | **98%**, reset **22.10 08:30** | 01:09 | po 04:06 zostaje ok. 2% tygodnia ✅ |
| Codex `.codex2` | **100%**, reset **06:35** | **46%**, reset **22.10 14:50** | 02:39 | najzdrowsze konto Codex ✅ |
| Codex `.codex-a` | limit 5 h do **04:06** (wg wpisu 01:45) | ⚠️ nieznany (14.10: 48%, reset 20.10 12:17) | — | ⚠️ |
| Codex `.codex-b` | — | **100%**, reset **23.10 09:08** | 01:32 | ✅ (log r9b) |
| Codex `.codex-c` | — | **100%**, reset **23.10 09:08** | 01:32 | ✅ (log r15) |
| Codex `.codex-d` | ⚠️ | ⚠️ (12.10: 54%, reset 18.10 05:57) | 12.10 | katalog istnieje, nieużywany od 12.10; **nie wiadomo, czy zalogowany** |
| Antigravity (agy: HOME domyślny, `/home/box/agy2`, `agy3`, `agy4`) | ⚠️ | ⚠️ | — | tylko jedna ocena po self-review Codexa; **nigdy scena** |
| Cursor (`~/.cursor`, `~/cursor2`, `~/cursor3`) | ⚠️ | ⚠️ | — | `cursor3` (dsw59406) limit do 08.11; używać `cursor2` |
| Gemini (`GEMINI_API_KEY`…`_4`) | ⚠️ | ⚠️ | — | tylko ocena zrzutów; skrypt z handoffu (`/workspace/review/gemini_review.py`) **nie istnieje już na boxie** |
| Grok (ten bot) | ⚠️ | ⚠️ | — | gdy limit się skończy, powiedzieć Kacprowi |

**Procenty do raportu 10:30 trzeba odczytać na nowo.** Codex: ostatnie `"primary"/"secondary"` z `used_percent` w najnowszym `~/.codex*/sessions/**/rollout-*.jsonl`. Claude: ostatni `rate_limit_event` w bieżącej sesji jsonl (pole `unifiedWindows.five_hour/seven_day.utilization`). Nie logować się i nie czytać plików z poświadczeniami.

### 5.2 Jak uruchamiać modele (komendy z istniejących skryptów)
Wszystko na boxie, `HOME=/home/box`, `TZ=Europe/Warsaw`. Prompt zawsze z plików `PROMPT*.md`. W każdym prompcie powtarzamy: bez merge, mapa v3 nietykalna, nie czytać plików z danymi logowania, Unity tylko przez flock.

- **Codex (zalecane, z ponawianiem):** `/workspace/koordynacja/noc/grok-runda/codex-retry.sh <CODEX_HOME> <worktree> <PROMPT.md> <log>`. W środku:
  `CODEX_HOME=$1 HOME=/home/box timeout 5000 codex exec --skip-git-repo-check -m gpt-6.1-sol -c model_reasoning_effort=xhigh -s workspace-write --add-dir /workspace/koordynacja --add-dir /home/box/agent-data/agents/17bba816-1b32-4230-bbc8-0c046ead2dbf/attachments -C <worktree> "<prompt>" < /dev/null > <log>.tryN`
  Do 6 prób, 300 s przerwy przy „at capacity”. Na końcu `EXIT=` w logu.
  - **`< /dev/null` obowiązkowe:** bez tego `codex exec` czeka na stdin (incydent 16.10 17:39).
  - Effort **xhigh, nigdy ultra**.
- **Codex (prosty):** `/workspace/koordynacja/run-codex.sh <konto bez kropki, np. codex2> <prompt> <log>`. Działa w `/workspace/ember-unity` z network_access. Uwaga: to stary checkout na `codex/t52-uklad-ogrodu`, więc do nowych zadań używaj codex-retry.sh z właściwym worktree.
- **Claude (stragan, z watchdogiem):** `/workspace/koordynacja/noc/claude-stragan/run-claude.sh A|B [PROMPT]`. Ustawia `HOME=/home/box`; dla B `CLAUDE_CONFIG_DIR=/home/box/.claude-b`, dla A unset. Wywołuje:
  `claude -p "<prompt>" --model opus --effort max --dangerously-skip-permissions --output-format stream-json --verbose --add-dir /workspace/koordynacja --add-dir /workspace/hayday --add-dir /workspace/moj-ogrodek`
  Zapisuje `claude.pid`, `claude.session`, `claude.account`. `watchdog.sh` co 5 min sprawdza proces i po limicie A przełącza na B (`PROMPT-B.md`). Pętla „czekaj do 20:32” w watchdogu jest dziś nieaktualna, wymaga edycji przed ponownym użyciem.
- **Claude A (noc):** `/workspace/koordynacja/noc/claude-a-noc/start.sh` / `resume-0621.sh`. Ta sama komenda `claude -p … --model opus --effort max …`, w `cwd /workspace/wt-claude-a-noc`, bez `CLAUDE_CONFIG_DIR`.
- **Effort Claude: maksymalnie `max`, nigdy ultracode.**
- **Antigravity:** `/workspace/koordynacja/run-agy.sh <HOME konta> <prompt> <out>` (`agy --dangerously-skip-permissions --add-dir … -p`, timeout 1500 s). **Tylko ocena, nigdy scena.**
- **Testy Unity (EditMode):** `/workspace/koordynacja/noc/claude-stragan/run-em.sh <N>`: `flock /workspace/koordynacja/unity-batch.lock`, czeka na available >4 GB, potem `/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -nographics -projectPath <wt> -runTests -testPlatform EditMode -testResults …`.
- **Odbiór sceny:**
  - W2: `Tools/SceneLoop/review-w2.sh <nowy-katalog>` w `/workspace/wt-w2-budowa` (lint, plan, korpus, EditMode pod flock, render);
  - W1: `Tools/SceneLoop/review-w1-r9.sh <nowy-katalog>` w `/workspace/wt-w1-r4`.
  
  Katalog wyjściowy musi być nowy.
- **Git push z boxa:** helper credential wskazuje nieistniejące `/usr/bin/gh`. Pushuj z `-c credential.helper='!/usr/local/bin/gh auth git-credential'` (`gh` jest zalogowany jako `kacperkretowicz-wq`). `gh pr edit` pada na GraphQL (Projects classic), więc opisy PR aktualizuj przez REST (`gh api -X PATCH repos/…/pulls/N`).

### 5.3 Zasady przydziału
- **Scena (W1/W2/W4):** tylko Codex (`xhigh`), każde konto we **własnym worktree**. Jeden proces na worktree (skrypty sprawdzają to `pgrep`). Ocena: self-review + jedna ocena agy + koordynator. Do Kacpra trafia tylko to, co koordynator uzna za „TAK”.
- **Kod rdzenia, ekonomia, testy, specyfikacje:** Claude (Opus, `max`). A domyślnie, B gdy A ma limit albo dla dużych zadań. Ciężkie, nieinteraktywne prace bez sceny może robić też Codex.
- **Unity:** jeden operator naraz (flock). Brak Editora GUI na boxie. Na BOK-016 nic na pierwszym planie.
- **Przy limicie:** od razu przekazać pracę innemu kontu (karta, gałąź, co zrobione, co dalej). Commitować często, bo limity zabierają niezacommitowaną pracę. Rzeczywisty limit wykrywamy tylko po linii „hit your usage limit” / `usage_limit_reached`.
- **Grok (koordynator):** nie robi scen ani grafiki. Commituje, pushuje i otwiera drafty za modele, które działają bez commitów (prompty Codexa: „bez commit/merge”).

---

## 6. Otwarte PR, ich stan i kolejność scalania

Stan z `gh pr list` o 03:02. CI dla draftów nie rusza, a runner self-hosted na BOK-016 jest offline. „Wizualny” = wymaga akceptacji Kacpra. Czasy aktualizacji przeliczone z UTC.

| PR | Tytuł (skrót) | Gałąź → base | Draft | Mergeable | Ostatni commit | Testy (z plików/dziennika) | Wizualny |
|---|---|---|---|---|---|---|---|
| 59 | Narzędzia polerki scen | `codex/narzedzia-polerki` → main | tak | ✅ MERGEABLE | `13c1aad` (17.10 00:42) | unittest 40/40 | nie (narzędzie); kalibracja w toku |
| 58 | Strojenie straganu: kolejka klientów, plac, 3 miejsca/tydz., T14 sell | `claude/stragan-ekonomia` → `claude/odblokowania-mapy` | tak | ✅ | **remote `12549cb`**; lokalnie `7c6e164` niewypchnięty | em-5 196/196 (12549cb); em-6 196/197 (7c6e164, FAIL T13) | nie (ekonomia), ale decyzje Kacpra |
| 57 | W2: logika odblokowań (C#) | `codex/w2-logika-odblokowan` → main | tak | ✅ | `0e36c97` | NUnit 140/0, samouczek 72/0, sim 7 dni OK | nie; scalać **po #55** |
| 56 | ReloadPixelParity + Skipped w runnerze | `tools/reload-pixel-parity` → main | tak | ✅ | `30d5b99` | EditMode 115/115, Python 224/224 | nie |
| 55 | Start uszczuplony + samouczek D1–D3 | `codex/start-samouczek-3dni` → main | tak | ✅ | `64f0036` | sim offline 72/0; **w Unity nieuruchomione** | nie (logika); pytania w sekcji 4A; brak kroku „plac” (decyzja 23:40 pkt 7) |
| 54 | W2: budowa farmy | `codex/w2-budowa` → `claude/w1-petla` | tak | ❌ **CONFLICTING** (tylko `Docs/STAN_PROJEKTU.md`) | `1edfc10` (02:16) | EditMode 75/75, odbiór 0 FAIL, trawa 47,76% | **TAK** (NIE z 22:36) |
| 53 | Odblokowania i ekspansja mapy | `claude/odblokowania-mapy` → `claude/tempo-ekonomia` | tak | ✅ | `ed3b191` | em 179/179, offline 69/69 | nie; 9 pytań (4D) |
| 50 | W4: stragan L1 bez beczek + tabliczka | `codex/w4-assets` → `claude/w1-petla` | tak | ✅ | `2d1ac46` | — | **TAK** |
| 48 | T24 model ekonomii, tempo | `claude/tempo-ekonomia` → `claude/testy-rdzenia` | tak | ✅ | `0ee5296` | EditMode 155/155 | nie; baza przyjęta 13:14 |
| 43 | Testy rdzenia | `claude/testy-rdzenia` → `grok/t15-zapis` | tak | ✅ | `2138092` | 136/136–138/138 | nie |
| 40 | W1: rejestr, walidator, pętla renderu | `claude/w1-petla` → main | tak | ✅ | `6928608` (02:18) | render 452/0, EditMode 156/0 | **TAK** (NIE z 22:36) |
| 26 | T15 zapis (HOLD) | `grok/t15-zapis` → main | nie | ✅ | `2d413f7` | nt/26: 81/81 + 13/13 (16.10 01:40) | tak (łańcuch) |
| 24 | T14 sprzedaż i stragan (HOLD) | `grok/t14-sprzedaz` → main | nie | ✅ | `ca67b0d` | — | tak |
| 23 | T13 tutorial (HOLD) | `grok/t13-tutorial` → main | nie | ✅ | `2a1abac` | — | tak |
| 22 | T12 dźwięki (HOLD) | `codex/t12-audio-reakcje` → main | nie | ✅ | `9019eca` | — | tak |
| 21 | T11 dotyk grupowy | `grok/t11-dotyk-grupowy` → main | nie | ✅ | `9c998aa` | — | tak |
| 20 | T10 HUD — WYMAGA AKCEPTACJI | `codex/t10-hud-kadr` → main | nie | ✅ | `fff2903` | — | **TAK** |
| 19 | T09 życie NPC | `codex/t09-zycie-npc` → main | nie | ✅ | `70b9a50` | — | tak |
| 18 | T08 Zdzisław | `codex/t08-zdzislaw` → main | nie | ✅ | `0253425` | — | tak |
| 15 | T05 krople bez twarzy | `codex/t05-krople-bez-twarzy` → main | nie | ✅ | `7f7d94c` | — | tak |
| 14 | T04 bez awatara | `codex/t04-bez-awatara` → main | nie | ✅ | `9b01ac3` | — | tak |
| 12 | T52 v2 r3 — WYMAGA AKCEPTACJI | `codex/t52-uklad-ogrodu` → main | nie | ❌ CONFLICTING | `fd582da` | — | **TAK** (NIE z 15.10 23:23) |
| 10 | T49 Editor: maski i shader | `codex/t49-editor` → main | nie | ✅ | `6ec3908` | CI: CANCELLED/SKIPPED | **TAK** (poprawić maski) |
| 8 | T03 akcje bez postaci | `grok/t03-akcje-bez-awatara` → main | nie | ✅ | `beb1f16` | CI: CANCELLED/SKIPPED | **TAK** (zmienia wygląd), pominięty 16.10 |

**Gałęzie z pracą bez PR:**
- `claude/urzadz-t24` @`9d9ab4d` (stacked na #58; draft ma powstać z base `claude/stragan-ekonomia`);
- lokalny commit `7c6e164` na `claude/stragan-ekonomia`.

**Łańcuchy i kolejność scalania** (z `review/KOLEJKA_PR.md`, zaktualizowane):
1. Niewizualne bez decyzji Kacpra (zgoda ogólna na scalanie po zielonych testach): **#56** (narzędzie) i **#59** (po kalibracji i commicie poprawek z wt-narzedzia). Przed scaleniem: zdjąć draft, zmergować main, testy offline/EditMode zielone.
2. Logika rozgrywki (dotyka decyzji Kacpra, więc dopiero po odpowiedziach z sekcji 4): **#55 → #57**. Osobno łańcuch HOLD: **#21 → #22 → #23 → #24 → #26 → #43 → #48 → #53 → #58 → (`claude/urzadz-t24`)**.
3. Wizualne **tylko po akceptacji Kacpra:** #8 → (#12 albo zastąpienie przez W1/W2) → #14 → #15; #10; #18 → #19; #20; #40 → #50 i #54 (oba stoją na `claude/w1-petla`).
4. **Nie scalać bez Kacpra:** #8, #10, #12, #14, #15, #18, #19, #20, #40, #50, #54 oraz łańcuch HOLD.

---

## 7. Co pracuje w nocy (03:05)

### 7.1 Procesy (✅ `ps`)
| PID | Co | Start | Stan |
|---|---|---|---|
| — | **żaden model teraz nie pracuje** | — | Claude B zakończył się ok. 03:02 (limit). Unity em-6 skończył 03:02 (kod 0, 196/197) |
| 78180 | `noc/grok-runda/rano-0407.sh` | 02:26 | czeka do 04:07, potem **`.codex-a`** w `/workspace/wt-narzedzia` z `PROMPT-narzedzia-r2.md`, log `review/polerka/codex-narzedzia-r2.log` |
| 84671 | `noc/grok-runda/rano-r16b.sh` | 02:39 | czeka do 04:07, potem **`.codex`** (ok. 2% tygodnia!) w `/workspace/wt-w2-budowa` z `review/w2-budowa/PROMPT-r16b.md`, log `review/w2-budowa/codex-r16b.log` |
| 82965 | `noc/claude-a-noc/resume-0621.sh` | 02:36 | czeka do 06:21, potem **Claude A** (Opus max) w `/workspace/wt-claude-a-noc` z `PROMPT-2.md` (dokończ etap B „Urządź”, testy, push, draft PR base `claude/stragan-ekonomia`, raport `review/CLAUDE_A_NOC.md`). Wyjście: `session-2.jsonl`, `EXIT` |

### 7.2 Worktree i stan pracy
| Worktree | Gałąź / HEAD | Kto | Niezacommitowane |
|---|---|---|---|
| `/workspace/wt-w2-budowa` | `codex/w2-budowa` @`1edfc10` (= remote) | Codex (W2) | **r16 częściowy** (119 pozycji, 20 plików +5767/−1309). Przed commitem r16b ewentualnie `git merge origin/codex/w2-budowa` |
| `/workspace/wt-w1-r4` | `w1-r4-local` @`6928608` (= `origin/claude/w1-petla`) | Codex (W1) | czysto; **brak zaplanowanej rundy W1-r10** |
| `/workspace/wt-claude-rdzen` | `claude/stragan-ekonomia` @`7c6e164` (**ahead 1**) | Claude B | `Docs/Plan/SPEC_T14_PANEL_STRAGANU.md` (nieśledzony), `Docs/Evidence/T02/*.json` (nadpisywane przez Unity, **nie commitować**), `tempo-ekonomia-final.*` (nie commitować) |
| `/workspace/wt-claude-a-noc` | `claude/urzadz-t24` @`9d9ab4d` (= remote) | Claude A | etap B: `GardenDecor.cs` (nowy) + `GardenCultivationClock.cs`, `GardenSaveRepository.cs`, `NativeGarden.cs`, `CoreSaveTests.cs` |
| `/workspace/wt-narzedzia` | `codex/narzedzia-polerki` (lokalnie @`0af8ecd`; PR #59 = `13c1aad`) | Codex (narzędzia) | `Tools/Polish/` (nieśledzone), `Docs/STAN_PROJEKTU.md`, usunięte `__pycache__` |
| `/workspace/wt-start-samouczek` | `codex/start-samouczek-3dni` @`64f0036` | (#55) | czysto |
| `/workspace/wt-w2-logika` | `codex/w2-logika-odblokowan` @`0e36c97` | (#57) | 2 pozycje |
| `/workspace/wt-w4-assets` | `codex/w4-assets` @`ca3de97` | (#50) | czysto |
| `/workspace/ember-unity` | `codex/t52-uklad-ogrodu` @`fd582da` | stary checkout | **niezacommitowane:** `01_DECYZJE…` (decyzje 15.10 19:48), `LOGIKA_SCENY.md`, `STAN_PROJEKTU.md`, `HAYDAY_ANALIZA.md`, `PLAN_SCENY_OGROD.md`, `PlanSceny/`. **Nie kasować** |
| `wt-tools-*`, `wt-autofix`, `wt-lint`, `wt-w0`, `wt-claude-w1` | gałęzie scalonych narzędzi / stare | — | do sprzątnięcia, gdy zabraknie dysku (sprawdzić dirty przed usunięciem) |

### 7.3 Co wydarzyło się po raporcie 22:30 (16.10) do teraz
- 22:42–23:30: W2-r12 i r12b (`.codex-c`): C# 34/34, geometria 406/406; odbiory r12b/r12c.
- 23:06–23:29: W1-r8 (`.codex`): plan 3542/0, grounding 732/0, regresje lewitacji 11/11, plac targowy z kłódką.
- 23:01–23:21: Claude B wdrożył zmianę modelu straganu wg 22:36/22:39 (`1cb0ab8`…`12549cb`, em-5 196/196).
- 23:40: odpowiedzi na 8 pytań straganu (sekcja 3.5).
- 23:40–00:40: runda narzędzi (`.codex`), z której powstał draft **#59** (`13c1aad`).
- 23:43–01:24: W2-r13 (trawa 48,34%, odbiór 0 FAIL) i r14 (EditMode 69/69, trawa 50,49%).
- **ok. 00:38: restart boxa.** Procesy padły, pliki odtworzone ok. 00:50, zadania wznowione 00:52–00:53. Runda narzędzi `.codex` przerwana (stąd niezacommitowane zmiany w wt-narzedzia).
- 01:21–02:22: Claude A, T24 etap A (288 przebiegów, 0 zbiegów ≥3 gatunków, ≥8 chwil), `9d9ab4d`; limit 02:22.
- **01:32: `.codex-b` i `.codex-c` na 100% tygodnia** (do 23.10). Przejście na `.codex2`: W2-r15/r15b/r15c (`1edfc10`, 75/75) i W1-r9/r9c (`6928608`, 452/0, 156/0).
- Commity koordynatora: #54 `dbe5c45` (r13), `04f2a51` (r14), `431e604` (merge W1-r8), `1edfc10` (r15); #40 `c89acb0` (r8), `6928608` (r9).
- Oceny koordynatora: W2-r14 NIE dla Kacpra („konfetti” na łąkach, pusty środek, tabliczka 10 na rogu placu). W2-r15 lepiej, ale jeszcze NIE. W1-r8 NIE (dwa style płotów, prostokąty rezerwacji, płaska trawa). W1-r9 wygląda lepiej od r8, odbiór niepełny.
- 02:18–02:39: W2-r16 (`.codex2`) przerwany limitem (do 06:35); odbiór r16 FAIL (pasieka).
- 02:31–03:02: Claude B runda 2 (`7c6e164` lokalnie, em-6 196/197); limit do 07:30.

---

## 8. Routine'y i harmonogram raportów

> ⚠️ Definicji routine'ów nie ma na dysku (`/home/box/agent-data/agents/17bba816-…/automations/` jest pusty). Poniżej to, co wynika z dziennika `ocena.md` i z pamięci.

- **Strażnik + health co ok. 30 min** (całą dobę), wpis na górze lub na końcu `/workspace/koordynacja/ocena.md`. Sprawdza:
  - zgodność z ustaleniami (scena tylko Codex, effort, v3, brak merge wizualnych);
  - procesy i logi modeli, realne linie limitu;
  - Unity (flock, jeden operator, brak Editora GUI);
  - stan PR;
  - RAM, dysk, load.
  
  Alert idzie **do rodzica (koordynatora), nie do Kacpra**, w czasie ciszy. Kluczowy alert to bezczynne modele, bo Kacper chce pracy całą noc.
- **03:00, przekazanie:** ten plik (`/workspace/koordynacja/PRZEKAZANIE.md`).
- **10:30, raport poranny dla Kacpra (17.10):** musi zawierać:
  - **procenty limitów** wszystkich kont (sekcja 5.1, odczyt na nowo);
  - co zrobiono w nocy, co gotowe do akceptacji (W1/W2 z renderami), pytania tak/nie (sekcja 4);
  - nowe metody i narzędzia (Kacper chce o nich słyszeć).
  
  **W tym samym czasie zaktualizować ten plik** (sekcje 1, 5, 6, 7) o procenty i bieżący stan.
- **19:30 codziennie:** lista tak/nie (propozycje [P] + rzeczy wizualne do akceptacji).
- 16.10 były też raporty 08:30, 13:00, 20:00, 22:30 (22:30 wysłany 22:23). ⚠️ Czy na 17.10 są inne routine'y (np. kontrola jakości co 2 h, „pomysły 12:16”, „przegląd zrzutów 13:07” z handoffu 15.10), nie dało się sprawdzić.
- **Harmonogram nocy (skrypty w tle):** 04:07 `.codex-a` narzędzia r2 i `.codex` W2-r16b; 06:21 Claude A (PROMPT-2). **Brak:** wznowienia Claude B po 07:30, zlecenia dla `.codex2` po 06:35 i rundy W1-r10.

---

## 9. Co zostało do zrobienia (priorytety)

**P0 (rano, przed 10:30):**
1. **Claude B, `7c6e164`:** naprawić FAIL `T13TutorialTests.ExistingProfileStaysUntouchedAndBasiaDoesNotCompleteTheSale` (prawdopodobnie przez nowy krok „market” w samouczku). Potem push na `claude/stragan-ekonomia`, zacommitować `Docs/Plan/SPEC_T14_PANEL_STRAGANU.md` i zaktualizować opis #58 przez REST. Wznowienie B możliwe od 07:30 (`run-claude.sh B` z nowym promptem typu „kontynuacja PROMPT-B3”). Albo naprawi to inne konto.
2. **W2:** dopilnować r16b (04:07, `.codex` ma ok. 2% tygodnia i może paść). Gdy padnie, przejąć na `.codex2` od 06:35. Potem odbiór `review-w2.sh <nowy katalog>`, ocena koordynatora, commit i push na #54. **Rozwiązać konflikt #54** (`Docs/STAN_PROJEKTU.md`, merge `origin/claude/w1-petla`, bez force).
3. **W1:** odbiór wizualny r9 i zlecenie rundy W1-r10 (Codex): różnorodne rabaty (bez identycznych powtórzeń), jeden styl płotu, bez widocznych prostokątów rezerwacji, żywsza trawa, kolory z referencji, przytulność, plac targowy zablokowany z tabliczką.
4. **Konta:** `.codex2` od 06:35 to jedyne sensowne konto Codex. ⚠️ Sprawdzić bez logowania, czy `.codex-d` działa (krótki test „OK” w trybie exec). Planować pracę pod limity tygodniowe: `.codex` do 22.10, `.codex-b/-c` do 23.10.
5. Raport 10:30 z procentami i aktualizacja tego pliku.

**P1 (17.10):**
- #55: dodać krok „odblokuj plac targowy za 10 monet” przed sprzedażą Basi (23:40 pkt 7). Odpalić Unity dla #55. Potem #57 na #55.
- Panel T14 (UI wg specu, widok jak R04: sprzedawca u góry, siatka nasion z ceną na dole, rezerwa „nie sprzedawaj”, zakładki z kłódką). UI robi Codex, logika jest gotowa w #58.
- Claude A: dokończyć „Urządź” (T26) i otworzyć draft PR; zbalansować D7 bez ~1600 monet bez celu.
- W4: asset **dużego placu targowego** (stoisko ze sprzedawcą i towarem, wg R04) z istniejących assetów albo nowej generacji (zgoda z 16.10 noc).
- #59: commit poprawek z wt-narzedzia, kalibracja progów polerki (runda r2), potem scalenie jako narzędzie.
- Zebrać odpowiedzi Kacpra na pytania z sekcji 4 i wpisać je do USTALENIA_KACPRA.md.

**P2:**
- Łańcuch HOLD #21–#26 → #43 → #48 → #53 → #58 (po decyzjach).
- Grupa A (#8/#14/#15/#10) po akceptacji.
- W3–W6.
- Zacommitować decyzje 15.10 19:48 do `01_DECYZJE…` w repo (dziś tylko w brudnym `/workspace/ember-unity`).
- Sprzątanie starych worktree przy dysku <12 GB.

---

## 10. Ważne ścieżki plików i narzędzia

**Koordynacja (box):**
- `/workspace/koordynacja/USTALENIA_KACPRA.md`: decyzje Kacpra. **Czytać przed każdym zleceniem i aktualizować przy każdej nowej wiadomości.**
- `/workspace/koordynacja/ocena.md`: dziennik strażnika (najnowsze wpisy na końcu pliku; starsze z 16.10 na górze).
- `/workspace/koordynacja/PRZEKAZANIE.md`: ten plik.
- `/workspace/koordynacja/review/KOLEJKA_PR.md`: kolejka PR (stan 16.10 19:55).
- `/workspace/koordynacja/review/CLAUDE_STRAGAN.md`, `CLAUDE_ODBLOKOWANIA.md`, `CLAUDE_TEMPO.md`, `CLAUDE_RANO.md`, `CLAUDE_NOC.md`, `HAYDAY_POMIARY.md`: raporty modeli.
- `/workspace/koordynacja/review/w2-budowa/`: prompty `PROMPT-r*.md`, logi `codex-r*.log`, audyty `r*-audyt/`, odbiory `odbior-r*/`, `STATUS.md`.
- `/workspace/koordynacja/review/w1-r7/`: prompty i logi W1 r7–r9, `STATUS-r9.md`, `odbior/`, `r9-audyt/`.
- `/workspace/koordynacja/review/polerka/`: wyniki narzędzia polerki (W1, W2, r2).
- `/workspace/koordynacja/specs/T14-panel-straganu.md`: spec panelu straganu (§12 pytania).
- `/workspace/koordynacja/noc/`:
  - `claude-stragan/` (PROMPT, PROMPT-B/B2/B3, STATUS, watchdog, run-claude.sh, run-em.sh, em-*.xml, sim-*);
  - `claude-a-noc/` (PROMPT, PROMPT-2, STATUS, start.sh, resume-0621.sh);
  - `grok-runda/` (codex-retry.sh, rano-0407.sh, rano-r16b.sh, PROMPT-narzedzia*.md);
  - `codex-c-w2logika/WYNIK.md` (pytania #57);
  - `codex-c-etap/` (#55).
- `/workspace/koordynacja/asystent-narzedzi/`: `PROPOZYCJE_NARZEDZI.md` (status narzędzi 1–14), `STAN.md`, `MAPA_KODU.md`.
- `/workspace/koordynacja/hayday-kopia/` i `/workspace/hayday/`: `HAYDAY_ZASADY.md`, `HAYDAY_ANALIZA.md`, `ANALIZA_FILMY.md`, `POMIARY.md`, kadry.
- `/workspace/koordynacja/unity-batch.lock`: wspólny flock Unity.
- `/workspace/koordynacja/run-codex.sh`, `run-agy.sh`.
- Referencje: `/workspace/koordynacja/t52-delivery/ArtDirection/References/` (R04 = `Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif`, prawy dolny kwadrant = widok straganu).
- Zrzuty Kacpra z uwagami: `/home/box/agent-data/agents/17bba816-1b32-4230-bbc8-0c046ead2dbf/attachments/` (`fc5f83c1….png` rabaty W1; `03a410fe….png`, `a0e3d94d….png` lewitacja).

**Repo (`Docs/`):**
- `Docs/Plan/PLAN_PRODUKCJI/` (01–08, STATE, WALIDACJA);
- `Docs/Plan/Architektura_mapy_v3/` (nietykalne);
- `Docs/Plan/WZORCE_INDEX.md`;
- `Docs/STAN_PROJEKTU.md`;
- `Docs/Handoff/HANDOFF_GROK_BOT.md` (handoff 15.10: dostępy do PC BOK-016, runner, MCP Unity);
- na gałęziach: `Docs/Plan/MODEL_STRAGANU.md`, `Docs/Tests/SYMULACJA_STRAGAN.md`, `API_ODBLOKOWAN_W2.md`, `09_START_I_SAMOUCZEK_3_DNI.md` (#55).

**Narzędzia w repo:**
- `Tools/SceneLoop/`: pętla W1/W2, `review-w2.sh`, `review-w1-r9.sh`, `review-batch.sh`;
- `Tools/SceneLint`, `Tools/SceneLogicLint`, `Tools/KorpusWpadek`, `Tools/AutoFixLoop`, `Tools/GoldenFrame`, `Tools/VisibilityCheck`, `Tools/UnityBatch`, `Tools/EvidenceCompare`;
- `Tools/Polish` (#59), `Tools/Tempo/run-stall-sweep.sh` (#58), `Tools/OnboardingSim` (#55).

**Maszyny:**
- Box (Unity 6000.6.5f1 w `/home/box/Unity/Hub/Editor/6000.6.5f1/`; brak Editora GUI).
- PC Kacpra **BOK-016** (machineId `717e6bd2-7e01-4942-8a63-14bced601518`, teraz offline). Na nim CI self-hosted i żywy projekt. Kacper tam pracuje, więc wszystko tylko w tle.

---

## 11. Lista rzeczy niezweryfikowanych (⚠️)
1. Definicje routine'ów (godziny, prompty). Katalog automations jest pusty, a harmonogram pochodzi z dziennika.
2. Limity: `.codex-a` (tydzień), `.codex-d` (czy zalogowany, jaki limit), Antigravity, Cursor, Gemini, Grok. Procenty Claude/Codex to ostatnie odczyty z sesji, nie stan na żywo.
3. Czy 9 pytań #53 (CLAUDE_ODBLOKOWANIA) trafiło do raportu 22:30 i czy Kacper na nie odpowiedział.
4. Czy czasy oczyszczania przeszkód 60/30/45 s są przyjęte (22:36 potwierdzono tylko koszty 35/15/25).
5. Czy potrzebny jest nowy asset placu targowego (W4), czy wystarczy rozbudowa obecnego (#50) — brak decyzji.
6. Otwarte punkty z handoffu 15.10 (T52 kamera/T21, „Odsącz”, Basia, dźwięk przelania, billing, dysk C, pocztówka).
7. Stan PC BOK-016 i runnera CI (offline w nocy; normalne, jeśli PC jest wyłączony).
8. Czy r16b na `.codex` (2% tygodnia) w ogóle wystartuje i skończy. Czy `rano-0407.sh` na `.codex-a` przejdzie (limit tygodniowy nieznany).
9. Pełna treść 62 starszych faktów z pamięci (niewidoczne w tej sesji). Decyzje zebrano z USTALENIA, 01_DECYZJE, handoffu i widocznej pamięci.
