# W1-r2 — checklista odbioru

Nowe wyniki 16.10.2026; `before/` to historyczny obraz W1 z `f9164e9`, nie nowy render bazowy. Jedna wykonana kompozycja, jedna ukończona seria renderów poprawkowych; wcześniejszy start Unity z SIGKILL nie wytworzył obrazu. Nie wykonano drugiej korekty sceny.

| Kryterium | Wynik | Dowód / ograniczenie |
|---|---|---|
| Plan przed implementacją | PASS | PLAN.md; zapisany przed zmianami kodu kompozycji |
| Referencje karty T52 | PASS | Otworzono 5 obrazów v3 oraz OWN, R01, wycinek R04, JS i wycinek płotu; README/skala-v3 oraz dokumenty karty przeczytane |
| Dom ~1,0× makiety | PASS | 643 → 778 px; 0,827 → 1,000×; świat nadal 4,4 u szerokości |
| Mniej pustej trawy | PASS | 44,6% → 30,1295% pasa roboczego, cel ≤39%; ortho 8,004474 → 6,616966 |
| Kluczowe obiekty w kadrze 1080×2340 | PASS | 12/12 pełnych bounds poza pasami HUD/doku standardowego profilu; LayoutValidator_W1R2 |
| Sześć pustych rabat, ich proporcje i siatka | PASS | Te same bounds/GUID/originalne grafiki; rysowanie startu bez kwiatów i twarzy |
| Stół Basi i NPC | PASS zakresu | Te same bounds/transformy co przed korektą; kolejność po kotwicach w renderze PASS; animacja/telefon nie badane |
| Stragan przy ganku i 0,410 domu | PASS | Kotwica podglądu (−0,95; −7,05) u; szerokość 319 px / 778 px ≈0,410; oryginalny sprite/pivot/PPU zachowane |
| Cień 0,25–0,30 oraz starszy limit ≤0,28 | PASS | SpriteRenderer alpha 0,27, PNG 69/255; kolor #4A4026 |
| Styk pod obiema beczkami i pivot | PASS | ShadowContact bez zmiany progów: 100% styku, 0% wycieku, ΔL*=8,568; brak problemów |
| Etykieta pary w kadrze | PASS | Pełny prostokąt (40,1360,317,64), brak kolizji; PASS wszystkich 4 profili ZoomSheet. Prawdziwa kotwica poza kadrem zachowana, strzałka wskazuje lewy brzeg |
| Etykieta szklarni w podstawowym kadrze | PASS | (40,360,551,64), brak kolizji z dachem i inną etykietą |
| Ciągły płot / otwory bram | PASS zakresu | Istniejące kontrole W1, geometria niezmieniona; Całość pokazuje działkę 20×20, nie całą mapę |
| Ścieżki W1 | ZNANY BRAK | Dane i poligony identyczne; szerokie wstęgi i stara odnoga do logicznego miejsca straganu pozostają; brak docelowej oprawy |
| Zatwierdzona mapa v3 i scena produkcyjna | PASS ochrony | Brak diffu w Architektura_mapy_v3, PlanSceny, Assets/Scenes, importach i ProjectSettings; Apply false |
| Kontur, światło, brak twarzy/awatara | PASS ochrony | Oryginalnych ilustracji nie zmieniano; żadnych nowych obiektów ani generacji |
| LayoutValidator W1 / EditMode | PASS | 51/51, zero skipped; oryginalna mapa i poligony ścieżek niezmienione |
| Ogólny RenderCheck z #38 | FAIL zachowany | 74 PASS / 123 FAIL: bramy poza startem (ground/safe-area/shadow), próbka cienia krzesła, pełne trasy na częściowym kadrze, porównanie pikseli z kolażem v3. Nie podmieniono wyniku na kontrole W1 |
| ZoomSheet / wszystkie formaty UI | FAIL zachowany | 11/14 regionów PASS, 3 FAIL: A06 i LABEL_GH pod HUD w cropie SE; G03 przy 25% 29,8659% detalu <30%. Wszystkie regiony w standard/notch, Pro Max, Dynamic Island poza HUD; czytelność straganu przy 25% nadal FAIL |
| DepthRule | PASS delta / FAIL stary baseline | 42 wpisy kodu +319 YAML; 7 spoza bazowego PR narzędzia przed i po, 0 nowych przez r2; baseline nie odświeżany |
| UI produkcyjne / urządzenia / Gemini | NIEZWERYFIKOWANE | To podgląd W1 i screen-space kapsuły w dowodzie, bez wdrożenia HUD, pan/tap ani nowych ocen zewnętrznych |
| Zakazy | PASS | Brak subagentów, merge, pakietów, generacji i wydatków; wyłącznie Unity batchmode z flock |

Werdykt: wymagane poprawki kadru 1080×2340 i cienia wykonane; **pełny odbiór wizualny/UI pozostaje NIE** z powodu jawnych FAIL i znanych braków powyżej.
