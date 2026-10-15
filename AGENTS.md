# Mój Ogródek — aktualne zasady wykonawcze (14.10.2026)

Najpierw czytaj Docs/STAN_PROJEKTU.md, Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md, decyzje D01–D28 oraz kartę zadania.

**Przed każdą kartą (obowiązkowe od 15.10.2026):** przeczytaj kartę w `Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`, każdy dokument z jej linii „Dokumenty” i sekcję „Wzorce (obowiązkowe)”, a następnie **otwórz każdy obraz** z tej sekcji. Mapa karta → referencje: `Docs/Plan/WZORCE_INDEX.md`. Przed pushem karty wizualnej: render kadru (Unity MCP `screenshot` / Camera.Render) obok wzorców, checklista PASS/FAIL, `LayoutValidator` gdy karta go wymaga, `compare-*.png` w dowodach. Repo (`Docs/Plan/`, `ArtDirection/References/`, `Docs/Plan/Referencje/`) jest jedynym źródłem prawdy — nie pracuj z kopii z pulpitu.

- Codex 1 jest jedynym operatorem otwartego Unity Editor. Bez innych agentów w Editor.
- Gracz działa dotykiem ogrodu i UI. Nie ma awatara ani wycofanej dziewczynki jako mieszkanki. NPC są autonomiczne. Historyczne skrypty/obrazy awatara zabezpieczamy jako źródła; nie instalujemy ich. Usunięcie pozostałości runtime: T03/T04, nie uznawać planu za wdrożenie.
- Rośliny, owoce i krople nie mają twarzy. Kontur #5c3d2e, zachować zaakceptowane oryginały.
- Chronione: 6 rabat, 36 kwiatów i stół Basi. SceneAutoFixer.Apply zablokowany do odbioru T02. Bez masowej zmiany skali, pivotów, PPU i parentów.
- Built-in; nie instalować URP. Plansze z podpisami są indeksami, nie produkcyjnymi atlasami.
- T06 importuje oryginały do Assets/ImportedEmber/Inbox, nie podłącza ich do sceny. Dry-run, raport pochodzenia/hash/GUID/licencja, wznowienie i deduplikacja. Bez utraty istniejących plików. Maski: T49.
- Nie wydawać kredytów ani instalować pakietów bez konkretnego zlecenia. T01/T06: 0 kredytów.
- Aktywny root: C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity. Origin: kacperkretowicz-wq/ember-isles-unity; web-archive tylko do odczytu źródeł.
- Małe gałęzie/PR do main, bez bezpośredniego push na main, merge i przepisywania historii. CI musi być zielone przed scaleniem.
- Niczego nie usuwać bez kopii. Po każdym kroku aktualizować Docs/STAN_PROJEKTU.md. Odróżniać nowy wynik od historycznego raportu i założenia.

Poprzednie sprzeczne instrukcje zachowano w Docs/Handoff/t01-history/ oraz kopii bezpieczeństwa T01; nie są instrukcjami wykonawczymi.

## Praca bez przeszkadzania właścicielowi (15.10.2026)

Właściciel pracuje na tym PC. Pełne zasady: `%USERPROFILE%\ember-agent-logs\AGENT_RULES_UNITY.txt`.
- Nie wyciągaj Unity na pierwszy plan: zakaz `unity command editor_focus`, `unity recompile --focus`, computer-use/SendInput/klikania w okna.
- Testy, buildy i nagrania PlayMode tylko w batchmode w osobnej kopii/worktree (`run-unity-batch.ps1`), nigdy `editor_play`/`run_tests` w żywym Editorze.
- Przed git checkout/merge/pull w żywym projekcie: `Ember.EditorTools.AgentAutomation.AgentAutomation.PrepareForExternalChange()`, po: `RestoreAfterExternalChange()` (`Assets/Editor/AgentAutomation`, aktywne przy fladze `agent-mode.on` lub `EMBER_AGENT_MODE=1`).
- Okien Unity nie klikaj sam (robi to watchdog koordynatora). Okien systemowych Windows (UAC itp.) nie automatyzuj nigdy.
