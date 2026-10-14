# Mój Ogródek — aktualne zasady wykonawcze (14.10.2026)

Najpierw czytaj Docs/STAN_PROJEKTU.md, Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md, decyzje D01–D28 oraz kartę zadania.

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