# W1-r5 — stragan przy drodze klientów

**TAK dla zleconej korekty usytuowania. Pełny odbiór W1: NIE — czeka na docelowy asset W4 i akceptację właściciela.** Nowy wynik 16.10.2026, Unity 6000.6.5f1, Linux/OpenGLCore, niezapisany podgląd Camera.Render.

Stragan stoi w zatoczce przy P09 od bramy NE prowadzącej do Okolicy. Jego footprint to 2×1,2 kratki, pozycja (10; 3,4), front +y, klient (11; 5,2). Zmieniono P05, zatokę W1 i trasy sprzedaży. W431 przesunięto 0,8 kratki obok drzewa, zachowując sprite i cień; inne obiekty i drogi r4 bez zmian. Kadr przesunięto w X o 0,55u, zachowując Y, zoom i dom 778 px.

Walidator przestał wymagać ustawienia przed domem. Bada położenie poza frontem/osią, skraj farmy, krótkie dojście od wskazanej drogi i bramy klientów oraz rezerwację W4. Pozostałe kontrole kolizji, dostępu i etapów rozbudowy zachowano. SceneLogicLint PR #49 dostaje jawny port tej samej reguły; oryginał, diff i hashe w dowodach. Cztery negatywne przypadki wykrywa zarówno C#, jak i Python.

Wyniki: **2045 PASS / 0 FAIL C#; SceneLogicLint 10/10 etapów 0 FAIL; render 291 PASS / 0 FAIL; EditMode 62/62; Python raportu 4/4.** Szczegóły i ograniczenia: [CHECKLISTA.md](CHECKLISTA.md). Oryginalne pliki v3, PlanSceny, ImportedEmber, ProjectSettings i sceny produkcyjnej: **3308 plików, 0 zmian**. 0 kredytów, 0 nowych pakietów, bez subagentów.

[Porównanie r5 po lewej, historyczne r4 po prawej](compare-r4-r5.png) · [kadr obok v3](compare-v3-start.png) · [rezerwacja pod W4 z danych](rezerwacja-W4-plan.png). V3 jest wzorcem chronionej geometrii; jej dawne miejsce straganu zastępuje decyzja 13:14. Nie używano odrzuconego po.png ani generowanych ilustracji jako źródła układu.

Pełne PNG/JSON/logi i status publikacji: `/workspace/koordynacja/review/w1-r5/STATUS.md`, końcowe obrazy w `final/`. Plan przed zmianą: PLAN.md; opis korekt i nieudanych startów: KOREKTY.md. Dwie ukończone kompozycje; log błędu kompilacji testu i dwóch przerwań 137 zachowany. Końcowe render i EditMode zakończone rc=0 z LP_NUM_THREADS=1, MALLOC_ARENA_MAX=2, przez review-batch.sh, HOME=/home/box, wspólny flock i available >4G. Bez zapisu sceny i Play Mode.

Obecny sprite jest tymczasowy i częściowo schowany lewym bokiem za dachem domu. W4 ma wymienić go w podanej rezerwacji; zgodność nowego obrazu trzeba sprawdzić renderem, bo nowego pliku jeszcze nie ma. To nie jest deklaracja wdrożenia rozgrywki, produkcyjnego UI ani akceptacji W1.

Odtworzenie: instrukcja W1-r5 w `Tools/SceneLoop/README.md`. Wejście HEAD 6b3c8bb na lokalnym aliasie w1-r4-local; cel publikacji istniejąca claude/w1-petla / draft PR #40, bez merge.

Publikacja W1-r5 z tej sesji zablokowana: git add zwrócił Read-only file system dla index.lock worktree. HEAD nadal 6b3c8bb; zmiany pozostają w drzewie, pełny pakiet źródeł i instrukcja publikacji w zewnętrznym STATUS.md. Bez commit/push/merge.
