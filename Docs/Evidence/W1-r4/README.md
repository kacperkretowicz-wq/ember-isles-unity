# W1-r4 — grafika działki i regresje walidatora

Nowy wynik 16.10.2026, Unity 6000.6.5f1, Linux/OpenGLCore, niezapisany podgląd W1. Pełne dowody: `/workspace/koordynacja/review/w1-r4/`, końcowe obrazy w `final/`. Własna ocena wyglądu dla zleconych poprawek: **TAK**. Odbiór właściciela i integracja z produkcją pozostają osobnymi krokami.

- Ścieżki: pełna tekstura `Assets/ImportedEmber/stone.png`, wspólne UV siatki, szerokość 0,82 kratki; przy stole 0,62 i krótkie dojście 0,52, zgodnie z miejscem między chronionymi obiektami. P02 styka się z deskami ganku przed drzwiami.
- Zachodnie pola i oznaczone miejsca G08/G09: pełne grafiki świata, 12 kwietników bez twarzy, 6 drzew, 7 krzewów, 5 głazów. Dekoracje w miejscach kupowanych par znikają przed zakupem; rezerwacja zamkniętego miejsca nadal blokuje drogi/NPC. Walidator dopuszcza wyłącznie zawartą w niej, jawnie przypisaną ozdobę.
- Każdy sprite świata ma cień; również słupki/paliki mają cienie. Dwie warstwy po 0,265, wspólny miękki profil kontaktu i rzutu w prawo/dół. Mediana pomiaru jasności na diagnostycznym obrazie: **38,33%**; nakładanie cieni i płot wpływają na pojedyncze próbki. Surowe pomiary zachowane, bez usuwania nietypowych próbek.
- C#: footprint/podstawa z tolerancją 0,25 i kontrolą zawarcia; skan wszystkich metadanych użytego wpisu na `beczk`/`barrel`; wszystkie 10 etapów. Oryginalna fixture A z PR #49 wykrywa oba błędy. Historyczny kanoniczny rejestr nie jest teraz traktowany jako czysta fixture.

Wyniki: **PlanLogicValidator 2015 PASS / 0 FAIL**, **SceneLogicLint 10/10 etapów 0 FAIL**, **render + etykiety 289 PASS / 0 FAIL**, **EditMode 59/59 PASS**, Python raportu **3/3 PASS**. Pozostają jawne ostrzeżenia: warunkowy status straganu w C# oraz niepełny, kupowany blok C w etapie 5 w Pythonie.

SceneLogicLint pochodzi z `a0ecd2c490499d77fcc983238d3acdec6623c4ee` (PR #49). Adapter eksportuje dokładne stany `do_zakupu` i przenosi tę samą regułę zawartej ozdoby do kontroli L3. Oryginały, jawny diff i hashe są w dowodach. Progi kolizji, tras i dojść nie są zmieniane.

Mapa v3, PlanSceny, ImportedEmber, ProjectSettings i produkcyjna scena mają 0 zmian; sprawdzenie źródeł obejmuje 3307 plików. Sześć pierwotnych rabat, stół i postacie zachowują skale oraz pozycje r3; usunięto jedynie nadmiar rezerwacji ławki, przy identycznym środku i rysunku. Nic nie jest zapisywane do sceny produkcyjnej. Bez stodoły, beczek, awatara, generacji, pakietów i wydatków.

Odtworzenie: instrukcja W1-r4 w `Tools/SceneLoop/README.md`. Początkowe próby Unity obejmują błąd bufora UPM tylko do odczytu, błąd zależności w testach (naprawiony bez dodawania pakietu) i SIGKILL/137. Każdy log zachowany. Ukończone są dwie kompozycje renderu; runda 1 zachowana jako wynik pośredni z drzewem zasłaniającym rabatę, runda 2 jest wynikiem końcowym.
