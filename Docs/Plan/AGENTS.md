# Instrukcje dla tego folderu planowania

Wykonawca startuje z `PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md`, następnie czyta `00_ZACZNIJ_TUTAJ.md`, `PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` i kartę zadania przed pracą. `ZRODLO_prompt_dla_Astry.md` (dawniej `Prompt dla codexa.md`) to nieaktualne źródło planowania: jego decyzje są już przeniesione do D01–D28 i nie jest instrukcją dla wykonawców.

- **Przed każdą kartą (od 15.10):** przeczytaj kartę w `PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`, wszystkie dokumenty z jej linii „Dokumenty” i sekcję „Wzorce (obowiązkowe)”, a potem otwórz każdy obraz z listy. Mapa: `WZORCE_INDEX.md`. Bez tego nie zaczynaj pracy.
- Mój Ogródek nie ma postaci sterowanej bezpośrednio ani pośrednio przez gracza. Dotyk dotyczy ogrodu i UI; NPC działają autonomicznie.
- Rośliny, owoce i krople nie mają twarzy.
- Wykorzystuj istniejące oryginały grafik z folderów i repo. Plansze assetów są indeksami podglądowymi, nie produkcyjnymi atlasami.
- Chroń zaakceptowane 6 rabat, 36 kwiatów i stół Basi. Aktualny `SceneAutoFixer` w Unity wymaga zabezpieczenia przed kolejnym masowym uruchomieniem.
- Aktywny projekt Unity jest w `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity`. Ten folder na pulpicie zawiera plan i źródła wejściowe; nie jest checkoutem gry.
- Nie zmieniaj oryginalnych promptów i obrazów przy aktualizacji planu (jedyny wyjątek: zmiana nazwy i nagłówek źródłowego promptu na polecenie właściciela 14.10). Zapisuj dokumenty w `PLAN_PRODUKCJI`.
- Nie traktuj samego planu jako wykonanej implementacji. Zmiany gry wykonuj dopiero w ramach zlecenia implementacji z konkretną kartą, we właściwym projekcie, z aktualnymi zasadami ochrony i QA.
- Nie uruchamiaj innych agentów, nie scalaj PR-ów i nie wydawaj kredytów tylko dlatego, że plan opisuje role/narzędzia. Plan jest instrukcją przyszłej produkcji.
- Odróżniaj fakt z plików, historyczny raport, założenie projektowe i wynik nowego testu. Nie kopiuj liczb ze starych handoffów jako bieżącego stanu.

Walidacja dokumentacji: `python PLAN_PRODUKCJI/narzedzia/waliduj_plan.py` (Windows i Linux; poza BOK-016 wskaż kopie plików kontrolnych zmiennymi `OGRODEK_UNITY_ROOT` i `OGRODEK_SOURCE_DIR`). Skrypty w `narzedzia` zapisują wyłącznie artefakty planu, nie wykonują instalacji w Unity.
