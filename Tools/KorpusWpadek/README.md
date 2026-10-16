# Korpus wpadek walidatorów (narzędzie #10, ValidatorParity)

Mamy dwa walidatory logiki planu sceny:
- C# `Assets/Editor/SceneBuild/PlanLogicValidator.cs` (L1–L13, w Unity, gałąź `claude/w1-petla`),
- Python `Tools/SceneLogicLint/scene_logic_lint.py` (bez Unity, < 0,1 s).

Każda sytuacja, w której jeden przepuścił to, co złapał drugi, trafia tu jako **wpadka**: minimalny plan + rejestr
+ `expected.json` z listą błędów, które **muszą** paść. `run_corpus.py` puszcza lint na każdej fixture i kończy się
kodem 1, jeśli którakolwiek wpadka przechodzi. Dzięki temu znana wpadka nie wróci niezauważona.

```
python3 Tools/KorpusWpadek/run_corpus.py                 # tabela: wpadka → ZŁAPANA / PRZEPUSZCZONA, exit 1 przy przepuszczeniu
python3 Tools/KorpusWpadek/run_corpus.py --json wynik.json
python3 -m unittest discover -s Tools/KorpusWpadek/tests
python3 -m unittest discover -s Tools/SceneLogicLint/tests
```

## Rozjazd C# ↔ lint dla dowolnego planu

```
python3 Tools/KorpusWpadek/run_corpus.py --csharp-report <bledy.txt | renderchek.json | LogicReport.json> \
    --plan <plan.json> --rejestr <rejestr.json> [--etapy cs|wszystkie] [--json rozjazd.json]
```
Wypisuje: wspólne FAIL, **tylko C#** (lint przepuszcza → dopisz regułę i wpadkę do korpusu; exit 1) oraz **tylko lint**
(C# przepuszcza → zgłoś autorowi PlanLogicValidator). Czyta format `bledy.txt` z W1-r3 (`N. [plan L4] Id: opis (kratka …)`),
`LogicReport.ToText()` (`FAIL L4 [start] Id: opis`) i JSON (`renderchek.json` → `walidator.findings`, albo `LogicReport.ToJson()`).
Domyślnie lint liczy te same etapy co C#: start i „po wszystkich zakupach” (`zakupy_par`).
Porównanie idzie po kluczu C# (Rule, Id) — reguły zgodności w lincie zapisują go w polu `cs` każdego wpisu;
dla kolizji dochodzi id obiektu, dla tras nazwa trasy i brakująca ścieżka. Stare reguły lintu (bez pola `cs`) są
dopasowywane do C# po kodzie reguły i id obiektu (`STARE_DO_CS` w `run_corpus.py`).

## Korpus (16.10.2026)

| Wpadka | Fixture | Co się stało |
|---|---|---|
| A | `A-stragan-obrys-beczki` | 09:05 — C# 0 FAIL, lint: obrys straganu 3x2 ≠ podstawa 2x1,2 z rejestru; rejestr straganu z beczkami (decyzja Kacpra: bez beczek) |
| B | `B-w1r3-runda2` | W1-r3 runda 2 — lint 10/10 etapów 0 FAIL, C#: P02 pod Domem na 0,26 kratki, zatoka W1 w Domu, trasy Basi do nieistniejącej P13 |
| C | `C-w1r3-runda1` | W1-r3 runda 1 — lint 0 FAIL, C# 63 FAIL L4: ukośne odcinki zatok, ślepe końce i przerwy, ścieżka pod grządką na 0,03 kratki, stare trasy |
| _baza | `_baza-czysta` | kontrola fałszywych alarmów: minimalny plan bez wpadek musi dać 0 BŁĘDÓW |

Fixture B ma dołączony prawdziwy raport C# rundy 2 (`csharp-runda2.txt`); runner pokazuje dla niej rozjazd 4 wspólne / 0 / 0.
Fixture A ma raport C# „0 FAIL” (`csharp-0fail.txt`) — rozjazd pokazuje 2 błędy „tylko lint” (to luka po stronie C#).
Wyniki na prawdziwych planach: `raporty/`.

## Jak dodać nową wpadkę (jedna fixture + expected)

1. Utwórz katalog `fixtures/<Litera>-<krotki-opis>/` (np. `D-brama-w-trawie`).
2. `plan.json` — **minimalny** plan w formacie, który czyta lint i C# (`schema_version: 2`, `layout_ogrodu` z
   `obiekty`, `sciezki` z `szerokosc_kafelki`, …). Najprościej skopiuj `fixtures/_baza-czysta/plan.json` (0 błędów) i
   wprowadź tylko tę jedną wadę, z tymi samymi współrzędnymi co w prawdziwym raporcie.
3. `rejestr.json` — rejestr assetów (format `AssetRegistry`, z `siatka` i `odniesienie`); kopia z `_baza-czysta`
   wystarcza, chyba że wpadka dotyczy rejestru.
4. `expected.json`:
   ```json
   {"wpadka": "D", "data": "17.10.2026", "opis": "co przepuścił który walidator",
    "zrodlo": "ścieżka do raportu / commit",
    "musza_pasc": [{"regula": "brama_poza_plotem", "obiekt": "G11"}],
    "csharp_raport": "csharp.txt"}
   ```
   Pola dopasowania w `musza_pasc`: `regula` (wymagane), `obiekt`, `sciezka`, `trasa`, `w_obiekcie`, `z` (drugi obiekt
   kolizji), `zawiera` (fragment opisu), `xy` (± 0,011 kratki), `etap`. Opcjonalnie `etapy` (lista etapów zakupów;
   domyślnie wszystkie), `czysty: true` (fixture kontrolna — 0 błędów), `csharp_raport` (plik z raportem C# w katalogu
   fixture — runner wypisze rozjazd), `csharp_musza_pasc` (lista `[Rule, Id]`, którą powinien dać C#; pod przyszły test EditMode).
5. `python3 Tools/KorpusWpadek/run_corpus.py` — nowa wpadka powinna być **PRZEPUSZCZONA**, dopóki nie dopiszesz reguły
   w lincie; po dopisaniu reguły (z testem w `Tools/SceneLogicLint/tests/`) ma być **ZŁAPANA**, a `_baza-czysta` nadal CZYSTA.

## Podpięcie fixtures do C# PlanLogicValidatorTests (później, bez uruchamiania Unity teraz)

Gdy `PlanLogicValidator` będzie na gałęzi bazowej, test EditMode może czytać ten sam korpus:

```csharp
// Assets/Tests/EditMode/SceneBuild/PlanLogicValidatorTests.cs
[TestCaseSource(nameof(Korpus))]
public void KorpusWpadek_CSharpLapie(string dir)
{
    var exp = JObject.Parse(File.ReadAllText(Path.Combine(dir, "expected.json")));
    var reg = AssetRegistry.Parse(File.ReadAllText(Path.Combine(dir, "rejestr.json")));
    var report = PlanLogicValidator.Validate(File.ReadAllText(Path.Combine(dir, "plan.json")), reg);
    foreach (var pair in exp["csharp_musza_pasc"] ?? new JArray())
        Assert.That(report.Fails.Any(f => f.Rule == (string)pair[0] && f.Id == (string)pair[1]), report.ToText());
}
static IEnumerable<string> Korpus() => Directory.GetDirectories(Path.Combine(Application.dataPath, "../Tools/KorpusWpadek/fixtures"));
```
`csharp_musza_pasc` w fixture A jest dziś puste (C# nie ma reguły obrysu straganu ani beczek w rejestrze);
docelowe pary są w `csharp_powinno_pasc_po_naprawie_cs`. Fixture `_baza-czysta` powinna w C# dać `report.Pass == true`.
