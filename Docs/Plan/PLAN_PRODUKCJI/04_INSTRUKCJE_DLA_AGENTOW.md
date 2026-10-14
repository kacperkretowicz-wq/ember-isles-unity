# Instrukcje operacyjne dla agentów i właściciela

Aktualizacja 14.10: Grok Bot koordynuje i scala nowe PR-y; Codex 1 jest jedynym operatorem Unity; Grok Build jest głównym autorem portu JS→C#, testów i lokalizacji PL, a Cursor tylko zastępczo/pomocniczo; Codex 2/3 są zapasem na limity. To instrukcje przyszłej implementacji. W ramach przygotowania tego planu nie uruchomiono agentów w wymienionych usługach i nie przekazano im wiadomości.

## Jeden start dla każdego wykonawcy

0. Ten plik jest punktem startowym każdego wykonawcy. `ZRODLO_prompt_dla_Astry.md` jest nieaktualnym źródłem planowania. Pierwsza karta to T00 (repo GitHub, LFS, CI) po zgodzie właściciela.
1. Otwórz `00_ZACZNIJ_TUTAJ.md`, decyzje D01–D28, bieżący `STATE.md`, kontekst Unity i swoją kartę Txx.
2. Potwierdź projekt poleceniem `git rev-parse --show-toplevel`, sprawdź HEAD, branch, dirty status i modyfikacje współdzielonych plików. Aktualny root musi być `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity` albo jawnie utworzona z niego kopia/worktree z zachowanym stanem.
3. Odczytaj aktualne `AGENTS.md` i `UNITY_RULES.md`. Stare polecenia awatara/buziek są rozstrzygnięte przez najnowszą instrukcję właściciela; T01 ma je poprawić. Nie pytaj ponownie o tę samą decyzję.
4. Zablokuj dla siebie listę plików, zapisz zakres, model, effort i przewidywany wynik. Nie obejmuj własnością całego repo bez potrzeby.
5. Zacznij od odczytu istniejącej klasy i testu problemu. Nie twórz duplikatu systemu tylko dlatego, że prompt opisuje go w przyszłym czasie.
6. Wykonaj minimalny kompletny zakres: reguła, integracja, UI, save/reload i testy, jeżeli dotyczą funkcji. Dla animacji dołącz prawdziwy film.
7. Zakończ raportem z dowodami i znanymi brakami. Zaktualizuj krótki stan, nie dopisuj kolejnej wielostronicowej historii do `HANDOFF.md`.

## Gotowy prompt startowy do wykonania pierwszego zadania

```text
Pracujesz nad istniejącym Mój Ogródek w Unity, nie nad webową wersją Ember Isles.
Pakiet instrukcji: C:/Users/kretowicz_k/Desktop/Mój ogródek/PLAN_PRODUKCJI.
Najpierw przeczytaj 01_DECYZJE_I_AKTUALIZACJE.md, 07_KONTEKST_UNITY.md,
06_QA_I_ODBIOR.md i kartę T01 z 03_PLAN_WYKONAWCZY.md.

Wykonaj T01: zabezpiecz aktualne niecommitowane zmiany i nieśledzone pliki,
potwierdź właściwy root/branch/HEAD, ustal jednego właściciela otwartego Editor
i uzgodnij AGENTS.md oraz UNITY_RULES.md z najnowszymi decyzjami właściciela.
Nie ma awatara ani wycofanej postaci również jako mieszkanki; nie produkuj jej assetów/animacji. Gracz działa dotykiem.
Rośliny, owoce i krople bez twarzy. Chronione: 6 rabat, 36 kwiatów, stół Basi.
Zachowaj gotowe systemy i chronione kwiaty. Zatwierdzony pełny import około 700 assetów jest kartą T06 po T02, przez menu „Ogrodek AI” do Inbox z manifestem. Built-in, nie URP.
Nie uruchamiaj starego masowego SceneAutoFixer ani instalatora awatara.
Nie modyfikuj webowego mastera, nie scalaj PR-ów, nie wydawaj kredytów.

Zakończ T01 konkretnym raportem: stan wejściowy, lista zabezpieczonych zmian,
diff instrukcji, lokalizacja odtwarzalnej kopii i lista blokad plików.
Następna karta to T02; nie deklaruj jej wykonania na podstawie tego raportu.
```

Ten prompt staje się poleceniem działania dopiero gdy właściciel uruchomi pracę implementacyjną. Samo jego zapisanie w pliku nie zmienia działającej gry.

## Interfejsy i modele

Lokalne `codex exec --help` potwierdziło opcje `-C`, `-m`, `-c`, `-s`, `-o` oraz czytanie promptu z stdin. Nie znaleziono `kcode` w PATH podczas odczytu. Nie podawać wymyślonego `kcode --effort`; najpierw sprawdzić rzeczywiście zainstalowany wrapper. Nazwy modeli/poziomy z aplikacji nie dowodzą automatycznie ich dostępności w każdym zewnętrznym IDE.

Przykład uruchomienia **po przygotowaniu konkretnej karty i właściwej kopii projektu**:

```powershell
$gardenProject = 'C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity'
$taskPromptPath = 'C:\Users\kretowicz_k\Desktop\Mój ogródek\PLAN_PRODUKCJI\zadanie-aktywne.txt'
Get-Content -LiteralPath $taskPromptPath -Raw | codex exec -C $gardenProject -m gpt-6.1-sol -c 'model_reasoning_effort="medium"' -s workspace-write -
```

`zadanie-aktywne.txt` jest nazwą przyszłej karty, nie plikiem już wygenerowanym ani obowiązkowym dodatkowym wejściem do czytania planu. Pole `model_reasoning_effort` i wartości należy potwierdzić w danej wersji CLI/profilu; jeśli CLI je odrzuci, wybrać wspierany poziom w aplikacji i zanotować rzeczywisty, bez cichego zastępowania. Przykład nie jest wykonanym poleceniem. Nie używać flag pomijających zabezpieczenia jako domyślnego sposobu pracy.

| Rodzaj pracy | Główny model/interfejs | Moc | Drugi etap |
|---|---|---|---|
| Port JS→C#, dane, testy i PL | Grok Build CLI lub Cursor Pro; rzeczywisty model z konfiguracji, w Cursor `gpt-6.1-sol` jeśli dostępny | średnia | Codex 1 integruje/uruchamia w Editor, review R |
| Trudne reguły czasu/zapisu/płatności | Grok Build (zapas: Cursor); ten sam model i jawny effort w raporcie | wysoka lub maksymalna według karty | Codex 1 lokalna integracja, niezależny review |
| Scena, UI, import Inbox, maski, rig/animacje | **Wyłącznie Codex 1 `gpt-6.1-sol` / Codex CLI + Unity CLI/Editor** | średnia layout/import, wysoka ruch, max profil/shader według karty | Gemini ocenia film, właściciel A/B |
| Review i polski tekst | Codex w osobnym kontekście do 15.10; Claude od piątku 16.10, rzeczywisty model w raporcie | wysoka, jeśli wspierana | Niedostępny Claude: review pozostaje w Codex |
| Ocena nagrań | Gemini multimodalne / posiadane konto | wysoka analiza, jeśli wspierana | Realny film, rozdzielczość i commit; właściciel odbiera |
| Kolejka/Git/LFS/CI/merge | Grok Bot koordynator, Linux bez GPU | średnia, jeśli wspierana | Scala nowe PR-y po zielonym CI i wymaganym odbiorze; nie steruje Editor |
| Potwierdzony brak 2D/audio | Unity AI GPT Image 1.5 / Unity Sound Generator | nie dotyczy | Budżet 1000 = 3 + 997, limity i rezerwa z r.25 |
| Zadanie Canvas (opcjonalne) | Właściciel ręcznie, Gemini 4 Argon Canvas w przeglądarce | jeśli interfejs ma wybór, odczytać; inaczej brak sterowania | Eksport + źródło, Gemini ocena, G kod, Codex 1 import |
| Zapas na limity | Codex 2 lub Codex 3 | zgodna z przejmowaną kartą | Dopiero po zatrzymaniu Codex 1 i przekazaniu blokady; nigdy drugi równoległy operator |

Grok Build (zapas: Cursor) może przygotować importowy manifest i czyste testy równolegle do pracy Codex 1 w innych plikach. Kod przechodzi PR, a instalatory w otwartym Editor uruchamia tylko Codex 1. Konta Codex 2/3 nie są stałymi autorami ani recenzentami; przejęcie po limicie zapisuje punkt stanu, blokady, otwartą scenę i poprzedni wynik. Figma/Stitch/Antigravity/Jules pozostają opcjonalnymi istniejącymi narzędziami pomocniczymi.



Jeśli potrzebny wynik Canvas, koordynator przygotowuje dla właściciela samowystarczalne zadanie, np. „Zaprojektuj dwa stany karty Klubu: aktywny i wygasły, z istniejącą kremową kartą, konturem #5c3d2e, dużym tekstem PL, bez nowej grafiki postaci”. Dołącza lokalne referencje, kryteria rozmiaru i eksportu, wymagane stany, zakres 1.0/aktualizacja. Zadanie jest opcjonalne i nie blokuje kart. Właściciel wykonuje je ręcznie w Gemini 4 Argon Canvas przez przeglądarkę i zwraca eksport oraz plik źródłowy; nie ma automatycznego wysyłania zadania do jego konta. Przykładowe zastosowania: prototyp ekranu karnetu, wariant karty Klubu, układ stylów domu/szklarni. Canvas ma koszt 0 kredytów Unity AI.

## Pliki, Git i Editor

- Jedno zadanie = jeden branch = jeden PR. Nie tworzyć stu otwartych drobnych branchy; zakończyć review albo odłożyć pracę do czytelnego stanu.
- Aktywny dirty checkout najpierw zabezpieczyć. Worktree z samego HEAD nie zawiera niecommitowanych zmian — nie wolno przedstawiać go jako aktualnego portu. Zabezpieczenie powinno obejmować kod, `.meta`, scenę, nowe grafiki, dokumenty i stan potrzebny do odtworzenia; generated Library/Temp nie są źródłem.
- Wyłącznie Codex 1 (lub jawnie przejmujące jego rolę konto zapasowe po zatrzymaniu poprzedniego) zapisuje `MojOgrodekSprite.unity` i używa instalatorów w danej chwili. Inni pracują w oddzielnych plikach albo osobnych kopiach. Żadnego drugiego Unity batchmode na tym samym otwartym katalogu.
- Nie tekstowo edytować `.unity`, `.prefab`, `.anim`, `.controller`. C# Editor API, Undo, jawny dry-run, lista dotkniętych obiektów, save poza Play Mode.
- Docelowe pliki C# zwykle do 400–600 wierszy. Rozdzielać według odpowiedzialności, nie po arbitralnej linii i nie kosztem rozbijania prostych reguł na dziesiątki plików.
- Nie wykonywać `git clean`, hurtowego restore lub reset na cudzych zmianach. Nie przepisywać historii repo przy włączaniu LFS. Zmiana branchy nie jest kopią zapasową.
- Merge wymaga zielonego CI właściwego commita i zgody właściciela na konkretny rezultat, zgodnie z dostarczonym procesem. Publikacja sklepu i nowy wydatek są osobnymi działaniami.

## Szablon karty zlecenia

```text
ID: Txx
Cel dla graczki:
Decyzje obowiązujące: Dxx
Punkt startowy: root / branch / HEAD / stan dirty / snapshot
Autor: K / Codex 1 / Grok Build-Cursor / R / M / właściciel Canvas
Zakres: 1.0 lub konkretna aktualizacja po premierze
Model: dokładna nazwa potwierdzona w narzędziu
Interfejs: Codex CLI / Cursor / Grok / inny z posiadanej listy
Effort: rzeczywisty low/medium/high/max albo brak sterowania
Pliki wyłącznie do zapisu:
Pliki tylko do odczytu:
Nie zmieniaj:
Zależności zakończone:
Kroki z karty:
Wynik i testy:
Dowody do zapisania:
Rollback:
Pozycja budżetu Axx: 0 dla importu/masek/kodu/animacji natywnych albo wycena generatora
Saldo planu: 997; odczyt salda konta przed jobem i po nim
Editor: Codex 1, potwierdzona blokada
```

## Instrukcja review

Reviewer czyta decyzje, diff i dowody, a nie tylko opis autora. Sprawdza zależności sceny, zachowanie zapisu, idempotencję nagród, prawdziwy model sterowania, brak twarzy roślin/kropli, utrzymanie chronionego ogrodu i brak zbędnych generacji. Dla animacji ogląda początek, kontakt, powrót i przerwanie w rzeczywistej skali. Wynik: zaakceptowane technicznie / poprawki z reprodukcją / niezweryfikowane. Akceptacja techniczna nie zastępuje odbioru obrazu przez właściciela.

## Szablon oddania

```text
Txx — tytuł
Status: ZAIMPLEMENTOWANE / SPRAWDZONE-EDITOR / SPRAWDZONE-URZADZENIE
Co działa dla graczki:
Commit i zmienione pliki:
Testy z datą i dokładnym zakresem:
Film/kadry/logi:
Hash normalnego profilu przed/po: zgodny / nie sprawdzono
Chronione obiekty przed/po: zgodne / różnice
Urządzenie i warunki: model/OS albo wyłącznie Editor
Model/interfejs/effort i koszt kredytów:
Niezweryfikowane:
Sposób cofnięcia:
Następna karta:
```

Nigdy nie wpisywać „100% gotowe” na podstawie kompilacji, samego JSON ani obecności plików. `STATE.md` aktualizować krótką aktualną treścią; decyzje dopisywać jako pojedyncze ID z powodem i wpływem.
