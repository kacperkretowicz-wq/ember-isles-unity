# STAN PROJEKTU — Mój Ogródek (Unity)

> **Czytaj najpierw ten plik.** Aktualizuj go przy każdej zmianie statusu karty lub nowej decyzji właściciela.
> Ostatnia aktualizacja: 14.10.2026, 14:50 (Europe/Warsaw), Grok Bot.

## Bieżąca faza
**M0 — start.** T00 (repo + CI) zrobione. Następne: T01 → T02 → T06 → T49 → T03–T05 (plan: `Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`).
Kredyty Unity AI w M0: 0 wydanych (saldo 997).

## Status kart
| Karta | Nazwa | Status |
|---|---|---|
| T00 | prywatne repo GitHub, LFS i CI dla Unity | **zrobione** (bez ochrony gałęzi — brak GitHub Pro; testy w CI działają; build Android odłożony) |
| T01 | zabezpieczenie pracy i aktualne reguły | do zrobienia |
| T02 | ochrona 6 rabat, 36 kwiatów i stołu | do zrobienia |
| T03 | akcje bez zależności od postaci | do zrobienia |
| T04 | usunięcie pozostałości awatara z produkcji | do zrobienia |
| T05 | krople i rośliny bez twarzy | do zrobienia |
| T06 | masowy import wszystkich zatwierdzonych assetów 2D do Inbox | do zrobienia |
| T49 | konwersja masek i shader przebarwiania | do zrobienia |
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
1. **Dziewczynka usunięta** całkowicie (ani postać gracza, ani mieszkanka). Gracz działa dotykiem, bez awatara.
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

## Kluczowe ścieżki (PC BOK-016)
- **Repo (czysta kopia, źródło prawdy dla Git):** `C:\Users\kretowicz_k\Documents\ember-isles-unity-clean` → https://github.com/kacperkretowicz-wq/ember-isles-unity (prywatne, `main`).
- **Żywy projekt otwarty w edytorze:** `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity` (stary git: gałąź `unity/port-2026-10-13`, remote `origin`=ember-isles, `unity`=nowe repo). **Uwaga: dwa foldery są rozłączne** — zmiany z żywego folderu trzeba przenieść do repo (decyzja otwarta).
- **Kopia zapasowa:** `C:\Users\kretowicz_k\Documents\ember-unity-backup-14-10.zip` (bez Library/Temp/Logs/obj/Builds/source-snapshot).
- **Plan:** `Docs/Plan/` w repo (oryginał: `Desktop\Mój ogródek`). Stara gra webowa: repo `ember-isles` (ostatni commit `ef5bec0`).
- CI: `.github/workflows/ci.yml` (GameCI, Unity 6000.6.5f1).

## Otwarte pytania
- Który folder jest roboczy dla Codexa 1: przełączyć edytor na czystą kopię repo czy podpiąć żywy folder pod nowe repo?
- Build Android w CI — odłożony (wymaga pliku .ulf / UNITY_LICENSE dla unity-builder).
- Potwierdzenie: brak reklam interstitial.
- GitHub Pro (ochrona gałęzi) — na razie nie.
- Codemagic / Mac do iOS — później (T41).

## Dziennik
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