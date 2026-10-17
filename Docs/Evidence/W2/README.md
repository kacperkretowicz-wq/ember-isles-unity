# W2 — budowa odseparowana od W1 i v3 (16.10.2026)

Bieżąca korekta po `odbior-r4-1710/`: historyczne 19/19 EditMode i 0 FAIL
LayoutValidator, ale reload FAIL oraz wygląd NIE. Nowy generator usuwa nazwy i
`L…*`, zachowuje W4 z małą liczbą; odtwarza stan kamery i synchronizuje grupy
przed ręcznym renderem. **Nowych 25 testów EditMode/renderów nie wykonano.**
Walidatory/lint/korpus offline 0 FAIL, geometria 156/156, bramka 8/8, C# 8/8,
kompilacja 6 assemblies oraz 3 W2 z .rsp PASS. PIL 59,610913% trawy bez tekstu;
4262 pliki chronione bez zmian. Tolerancja reloadu pozostaje 0.
Dowody/analiza/backup: `/workspace/koordynacja/review/w2-budowa/fix-r4-reload-labels/`.
Zastane .unity/.prefab zachowano — przebuduje je następny odbiór Unity.
Poniżej historyczne wyniki poprzednich etapów.


Wejście: `1beca6e`, `codex/w2-budowa`, plan r7 koordynatora. Źródła i reprodukcja:
[`Tools/SceneLoop/W2/README.md`](../../../Tools/SceneLoop/W2/README.md).

Nowe kontrole poza Unity: rzeczywisty C# PlanLogicValidator 0 FAIL, SceneLogicLint
etapy 0/1 0 FAIL, korpus 14/14, upstream 56+9 testów, 140 kontroli danych/geometrii,
kompilacja 6 assemblies i 8 kontroli regresji rzeczywistego C# (w tym W1).
Pełne logi, hashe i aktualny status: `/workspace/koordynacja/review/w2-budowa/`.

**Nie ma jeszcze nowych dowodów Unity.** EditMode, telefon, Całość, porównania
`compare-*.png`, widoczność straganu, shader i reload są przygotowane w
`Tools/SceneLoop/review-w2.sh`; docelowe dowody w `review/w2-budowa/odbior/`.
Nie przenoszono historycznych PASS r7 ani W1 jako wyniku nowej sceny.

Zagęszczenie na kolejne zlecenie właściciela: **66,0785% → 59,57985% pustej trawy**
w projekcji PIL, cel 45–60%. 238 nowych nasadzeń, 14 gajów i siedem kęp podszytu;
142 drzewa z sadami, 1163 rekordy. Kadr/zoom, drogi, rdzeń i zachodni stragan bez zmian.
Nowe logi, kopia wejściowego W2, diff, podgląd i maska:
`/workspace/koordynacja/review/w2-budowa/zageszczenie/`. C# 3412 PASS / 0 FAIL;
75 plików odtworzonych identycznie, 3577 plików chronionych bez zmian.
PIL wyklucza cienie, tinty i tekst. Nowe testy EditMode sprawdzą też tabliczki
i gęstość rzeczywistego Camera.Render (`gestosc.json`); są skompilowane, jeszcze
nieuruchomione. Odbiór obrazu Unity pozostaje otwarty.
W1, v3, oryginały i ich `.meta` chroni snapshot wejściowy. Bez push i merge.

Korekta po rzeczywistym odbiorze Unity **8/13 PASS, 5 FAIL**:
`review/w2-budowa/fix-editmode-5fail/` zawiera kopię wejścia, diff i nowe wyniki
offline. Sześć nasadzeń ustępuje drogowskazowi, studnia W i DB15 ustępują
straganowi. Drogi, kamera, stragan i tabliczki bez ruchu. Nowa projekcja PIL:
**59,610913% trawy**. Rzeczywiste C# `AlphaBounds`: **0** przecięć zieleni z 21
rysunkami tabliczek oraz **0** obiektów przed straganem. PlanLogicValidator
3412 PASS / 0 FAIL, lint 0 FAIL, korpus 14/14, geometria 144/144, regresje C# 8/8;
kompilacja W2 z rzeczywistych `.rsp` Unity PASS. Generator obsługuje sceny bez
ścieżki przez `SceneManager.CreateScene`; LayoutValidator sprawdza 20 tabliczek
według roli i parenta. **Nowych 16 przypadków EditMode i renderu Unity nie
uruchamiano** — koordynator musi potwierdzić widoczność pikselową i reload.


## 16.10 — poprawka OneTimeSetUp, bez Unity

Nowszy odbiór `review/w2-budowa/odbior-editmode-setup/`: **0/16**, wszystkie
przerwane w przygotowaniu sceny. Wzmianka wyżej o obsłudze scen przez
`SceneManager.CreateScene` opisuje błędne historyczne źródła. Bieżący generator
używa `EditorSceneManager.NewScene(EmptyScene, Additive)` i własnych pustych
scaffoldów z nadaną ścieżką. Bootstrap testów jest własną sceną EmptyScene/Single.
Zapisane sceny clean/dirty zachowują stan; cudze sceny bez ścieżki są odrzucane
przed zmianami. Render nie przełącza cudzych rendererów, Persist nie używa
SaveAssets globalnie. Zestaw obejmuje **19 przypadków EditMode — tylko kompilacja**.
Nowe dowody offline, backup i audyt:
`/workspace/koordynacja/review/w2-budowa/fix-editmode-setup/`; aktualny polski raport:
`/workspace/koordynacja/review/w2-budowa/STATUS.md`. Dane i projekcja zachowane:
**59,610913% trawy**; render i pełny odbiór Unity nadal otwarte.
