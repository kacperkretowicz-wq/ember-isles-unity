# Mój Ogródek — instrukcje i plan produkcji

Wersja 1.0, 14 października 2026. Przygotowano na podstawie wszystkich materiałów z tego folderu, pięciu referencji, pięciu plansz assetów oraz odczytu aktualnego projektu Unity i danych źródłowych. To gotowy pakiet planistyczny, nie raport z wdrożenia gry.

**Nadrzędna aktualizacja właściciela: gra nie ma sterowanej postaci ani awatara wykonującego polecenia gracza.** Graczka dotyka ogrodu, przedmiotów i paneli. Mieszkańcy żyją i pracują samodzielnie. Jakość ich ruchu ma czerpać z Cats & Soup. Wykorzystujemy posiadane grafiki; nowe powstają dopiero dla wykazanego braku.

## Kolejność czytania

**Wykonawcy implementacji startują z [instrukcji dla agentów](PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md).** `ZRODLO_prompt_dla_Astry.md` jest nieaktualnym źródłem planowania, nie poleceniem startowym.

1. [Decyzje, aktualizacje i rozstrzygnięte sprzeczności](PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md) — co obowiązuje, co ze starych promptów przestało obowiązywać.
2. [Biblia gry i plan produkcji — 30 rozdziałów](PLAN_PRODUKCJI/02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md) — cały projekt gry i sposób wykonania.
3. [Plan wykonawczy](PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md) — kolejność zadań, zależności, pliki, modele, moc rozumowania, rezultaty i odbiór.
4. [Instrukcje dla agentów i narzędzi](PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md) — gotowe polecenie startowe, podział odpowiedzialności i zasady pracy.
5. [Assety i import z Ember Isles](PLAN_PRODUKCJI/05_ASSETY_I_IMPORT.md) — mapowanie wszystkich plansz, skąd brać oryginały i jak ich użyć.
6. [Kontrola jakości](PLAN_PRODUKCJI/06_QA_I_ODBIOR.md) — wymagane testy logiki, animacji, telefonu i ochrony zapisów.
7. [Aktualny kontekst Unity](PLAN_PRODUKCJI/07_KONTEKST_UNITY.md) — zweryfikowany punkt startowy, odmienny od części starych opisów.
8. [Źródła i ograniczenia](PLAN_PRODUKCJI/08_ZRODLA_I_WERYFIKACJA.md) — pochodzenie danych oraz sprawdzone wymagania zewnętrzne.
9. [Stan pakietu](PLAN_PRODUKCJI/STATE.md) — wykonane planowanie i pierwszy krok implementacji.
10. [Mapa wzorców kart](WZORCE_INDEX.md) — karta → referencje (od 15.10). Przed każdą kartą: przeczytaj kartę, jej „Dokumenty” i „Wzorce”, otwórz każdy obraz.
11. [Audyt folderu „Mój ogródek” 15.10](AUDYT_MOJ_OGRODEK_15-10.md) — inwentarz, braki, sprzeczności i zmiany kart.

## Co zrobić najpierw

Wykonawca zaczyna od **T00–T06** w planie. T00 zakłada prywatne repo GitHub z LFS i CI (po zgodzie właściciela), potem zabezpiecza aktualne zmiany, uzgadnia punkt odniesienia chronionego ogrodu, aktualizuje sprzeczne instrukcje w repo Unity, rozłącza podlewanie od dawnego komponentu ruchu postaci i zastępuje krople z buźkami posiadanymi kroplami bez twarzy. Następnie dopracowuje Basię, Zdzisława, dotyk i HUD. Nowe lokacje nie wyprzedzają odbioru tego wycinka.

W tym zleceniu zapisano dokumentację i dane w niniejszym folderze. Nie zmieniano sceny, kodu ani ustawień aktywnej gry, nie uruchamiano nowych agentów, generacji i zakupów, nie scalano PR-ów.

## Tabele i rejestry

- [Pełne dane 66 gatunków](PLAN_PRODUKCJI/dane/rosliny.csv), [100 poziomów Mądrości](PLAN_PRODUKCJI/dane/madrosc-1-100.csv), [dane źródłowe JSON](PLAN_PRODUKCJI/dane/katalog-zrodlowy.json).
- [Inwentaryzacja PNG Unity](PLAN_PRODUKCJI/dane/unity-png.csv), [kandydaci do importu](PLAN_PRODUKCJI/dane/kandydaci-do-importu.csv), [hashe materiałów wejściowych](PLAN_PRODUKCJI/dane/materialy-wejsciowe.csv).
- [Pokrycie wymagań](PLAN_PRODUKCJI/dane/pokrycie-wymagan.csv), [walidacja pakietu](PLAN_PRODUKCJI/WALIDACJA.md).

CSV używa UTF-8 i średnika, aby dało się wygodnie otworzyć go w polskim Excelu. Tabele roślin i poziomów znajdują się również w głównym dokumencie. Oryginalne prompty i obrazy pozostawiono bez zmian.

**Repo jako jedno źródło prawdy (15.10):** ten folder jest w repo jako `Docs/Plan/`. Plansze assetów: `Docs/Plan/ikony-i-assety-do-uzycia/`; referencje wizualne: `ArtDirection/References/` + `Docs/Plan/Referencje/` (T52, R02 i manifest storybook, wybrane zrzuty gry JS, wycinki, dokumenty stylu JS). `ZRODLO_prompt_dla_Astry.md` i `gemini-code-1791970852681.md` dodane jako materiał historyczny (wymaganie sterowanej dziewczynki w nich jest nieaktualne — D01/D02).
