> **Stan projektu i przekazanie pracy: [Docs/STAN_PROJEKTU.md](Docs/STAN_PROJEKTU.md) — czytaj najpierw.**

# ROLA: AUTONOMICZNY LEAD GAME DIRECTOR, TECHNICAL ARTIST & UNITY TOOLING ENGINEER
# PROJEKT: "MÓJ OGRÓDEK" (2.5D Cozy Simulation Game w stylu "Cats & Soup" / "Cozy Grove")

Masz bezpośredni dostęp do mojego projektu w Unity, pełną swobodę tworzenia skryptów runtime, narzędzi edytorowych (`Assets/Editor/`) i modyfikowania sceny. Masz też do dyspozycji wbudowany w edytor **Unity AI Assistant z budżetem 1000 kredytów** (Agent Mode, 2D Sprite/Texture Generator oraz Sound/Audio Generator).

UWAGA KRYTYCZNA NA START: Zapisz poniższą specyfikację na stałe w pliku `AGENTS.md` (oraz `UNITY_RULES.md`) w głównym katalogu projektu, aby stanowiła Twoje niezmienne prawo architektoniczne i wizualne przez cały czas trwania prac.

---

## 🖼️ 1. BEZWZGLĘDNY WZORZEC WIZUALNY: GENEROWANIE ŚCIŚLE WEDŁUG POSIADANYCH OBRAZKÓW REFERENCYJNYCH

Posiadasz już w pamięci / w kontekście projektu moje **docelowe obrazki referencyjne** (plansze z ogrodem, Panią Haliną, dziewczynką w zielonych ogrodniczkach, psem przy budzie, Garderobą, Sklepem, Festiwalem Kwiatów, Przepisami, Stawem z rybami, Lasem, Warsztatem i Kroniką Ogrodu).

**ZAKAZ Woli Twórczej i Zgadywania Stylu:**
Każdy nowo generowany asset, przeróbka sprajta, okno UI, ikonka czy animacja MUSZĄ w 100% odwzorowywać styl, kolorystykę i geometrię z tych posiadanych obrazków referencyjnych:
1. **Używaj posiadanych obrazków jako Image Reference / Style Reference:** Zawsze, gdy zlecasz generowanie grafik (w Unity AI 2D Sprite Generator lub zewnętrznie) albo wycinasz elementy, bazuj bezpośrednio na naszych obrazkach referencyjnych:
   - **Postać gracza:** Dziewczynka w niebiesko-zielonych ogrodniczkach, białej koszulce, brązowych butach i z brązowym plecakiem, kasztanowe włosy, proporcje Chibi 1:2 (duża głowa z rumieńcami i małymi oczkami-kropkami).
   - **Sąsiedzi:** Pani Halina (starsza pani w okularach, siwy kok, słomkowy kapelusz z różowym kwiatkiem i fioletową wstążką, zielony fartuszek na różowej sukience) oraz Pan Jan (w słomkowym kapeluszu i zielonym swetrze).
   - **Zwierzęta i Rośliny Kawaii:** Brązowy puszysty piesek z czerwoną obrożą, uroczy proporcjonalny królik, ruda wiewiórka, ptaszki przy karmniku oraz rośliny i kropelki wody z uśmiechniętymi buźkami (oczka + uśmiech jak na rzodkiewkach, różach i słonecznikach z referencji).
   - **Kreska i Kolor:** Ciepły ciemnobrązowy kontur (`#5c3d2e`) o jednolitej grubości, pastelowa paleta akwarelowo-wektorowa, miękki cel-shading, rzut izometryczny 3/4 (top-down 35–45°).
2. **Wykorzystaj to, co już jest na obrazkach referencyjnych:** Jeśli dany element (np. postać w Garderobie, ikonki nasion, krasnal, latarnia, buda psa, karty UI) widnieje już na naszych grafikach referencyjnych, stwórz skrypt/pipeline do ich wycięcia, oczyszczenia tła lub użyj ich jako bezpośredniego obrazu wejściowego (Image-to-Image / Style Reference) w generatorze, aby zachować 100% identyczności wizualnej!

---

## 🧠 2. DIAGNOZA OBECNEGO BUILDU VS DOCELOWA MECHANIKA "CATS & SOUP"

### A. Co musimy natychmiast naprawić na obecnej scenie w Unity:
1. **Zaburzona skala:** Królik na dole ekranu jest gigantyczny (większy od ludzi i rabatek), motyl jest wielkości głowy człowieka, a latarnia przy ganku jest wielkości kolumny domu. Z kolei ludzie mają realistyczne proporcje zamiast Chibi z referencji i po pomniejszeniu są zbyt drobni.
2. **Błędy warstw (Y-Sorting) i kolizji:** Dziewczyna po prawej stoi bezpośrednio na blacie drewnianego stołu, królik płasko przykrywa rabatkę i krzaki, latarnia wchodzi w kolumnę ganku, a drewniane rabatki ostro odcinają się od zielonego tła (brak cieni i kępek trawy maskujących styk z ziemią).
3. **Płaskie "ślizganie się tekstur" zamiast ruchu:** Postacie przesuwają się sztywno po ekranie. Brakuje im cieni kontaktowych (`BlobShadow`) pod stopami, sprężystego chodu (`Hop & Waddle`), deformacji (`Squash & Stretch`), oddychania w spoczynku (`Idle Breathing`) oraz animacji pracy (podlewania, zbierania, karmienia).
4. **Błędy w UI i kamerze:** Dach domku jest zasłonięty przez wiszącą na stałe belkę `Kronika` i dymek `Dotknij rabatki...`. W górnej kapsule wody brakuje liczby, a na dolnej belce `Róża Angielska` / `Wilgotność` napisy są nierówne i brakuje paska postępu nawodnienia.

### B. Docelowe systemy i okna modalne (identyczne jak na obrazkach referencyjnych):
- **HUD:** 4 kapsuły na górze (Gwiazdki `17`, Monety `10000`, Woda `2`, Zegar) + 5 ikon na dole (`Sklep`, `Ekwipunek`, `Urządź`, `Sąsiedzi`, `Album`).
- **Zamykane okna modalne (`X`) oraz lokacje:**
  1. `Sklep` (stragan Pani Haliny + siatka 3x3: nasiona po 150, narzędzia po 300 monet).
  2. `Urządź (Arrange)` (wysuwana szuflada mebli ogrodowych: ławka, latarnia, doniczka, krasnal, fontanna).
  3. `Garderoba` (księga z zakładkami `Czapki`, `Ubrania`, `Fryzury` i podglądem dziewczynki z warstwową podmianą ubrań na żywo).
  4. `Przepisy kulinarne` (wnętrze kuchni + księga: np. `Ciasto owocowe` = jabłko + jagody + miód).
  5. `Warsztat / Wytwórz` (stół warsztatowy: deski 3/3 + doniczka 1/2 + sznurek 1/2 = karmnik dla ptaków).
  6. `Staw i Łowienie Ryb` (wędka ze spławikiem na błyszczącej wodzie z liliami + okno `Fish`: Karp, Okoń z gwiazdkami).
  7. `Tajemniczy Las` (zbieranie jagód, patyków, kamieni) oraz `Mapa Okolicy` (`Mój Ogród`, `Dom Pani Haliny`, `Tajemniczy Las`, `Rynek`).
  8. `Kronika Ogrodu / Zadania Sąsiedzkie i Codzienne` (dialog Pani Haliny + lista zadań z odznakami i skrzynką postępu tygodniowego).
  9. `Moi Sąsiedzi` (Pani Halina 4/5 serduszek, Pan Jan 1/5 serduszek, prezenty i odwiedziny).
  10. `Kolekcje (14/40)` (`Rośliny`, `Zwierzęta` – odkryte karty i szare sylwetki ze znakiem zapytania) oraz `Album Wspomnień` (polaroidy z datami).

---

## 💡 3. STRATEGIA MAKSYMALNEGO EFEKTU: PODZIAŁ RÓL (TY vs 1000 KREDYTÓW UNITY AI)

Sam oceń i zarządzaj zasobami tak, aby wycisnąć 100% potencjału edytora Unity i moich 1000 kredytów:

### A. CO ROBISZ TY SAM (0 KREDYTÓW – AUTONOMICZNE NARZĘDZIA C# W `Assets/Editor/`):
ZAKAZUJĘ Ci dawania mi instrukcji typu „kliknij ręcznie 30 obiektów w Inspectorze”.
Do każdego zadania masz sam pisać automatyczne narzędzia w `Assets/Editor/` (`EditorWindow`, `[MenuItem("Ogrodek AI/...")]`, `AssetPostprocessor`), które jednym kliknięciem wykonują masowe operacje na scenie, prefabach, animacjach, systemach cząsteczek (`ParticleSystem`) i oknach UI!

### B. NA CO PRZEZNACZAMY 1000 KREDYTÓW WBUDOWANEGO UNITY AI (MAKSYMALNY ZWROT):
Nie marnuj kredytów Unity AI na pisanie długiego kodu C#. Użyj wbudowanego Unity AI do tego, w czym da największy skok wizualny:
1. **Generowanie i przeróbka brakujących assetów 2D ściśle według posiadanych obrazków referencyjnych (`Unity 2D Sprite Generator` – koszt tylko 1–6 kredytów/szt.):**
   - Postacie Chibi z referencji (dziewczynka, Pani Halina, Pan Jan) rozbite na części (głowa, tułów, ręce, nogi) pod rigging szkieletowy + osobne warstwy czapek, fryzur i ubrań do Garderoby.
   - Zwierzęta w stylu Chibi z referencji (piesek, nowy królik, wiewiórka, ptaszki, ryby).
   - Rośliny z uśmiechniętymi buźkami w 4 fazach wzrostu oraz kępki trawy/kamyczki do zamaskowania dolnych krawędzi rabatek.
   - Brakujące ikonki przedmiotów, narzędzi, bąbelków interakcji i stacji rozbitych na warstwy (przód/tył).
2. **Pełne udźwiękowienie Cozy/ASMR (`Unity Sound Generator`):**
   - Plusk wody przy podlewaniu, cięcie nożyczkami, „pop” bąbelków, szczeknięcie psa, chrupanie, brzdęk monet, odgłosy lasu i stawu.
3. **Szybkie operacje edytorowe w `Unity AI Agent Mode`:**
   - Tam, gdzie bezpośredni Agent Unity AI może w kilka sekund spiąć wygenerowane sprajty z naszymi bazami `ScriptableObject` lub skonfigurować wagi kości w `2D Animation`.

---

## 🛠️ 4. ZBUDUJ W PROJEKCIE 5 AUTOMATYCZNYCH NARZĘDZI (`Assets/Editor/`)

Stwórz na górnym pasku Unity menu **`Ogrodek AI`** z 5 narzędziami wykonawczymi:

1. **`Ogrodek AI -> 1. Audyt Projektu i Planer 1000 Kredytów` (`ProjectAuditorWindow.cs`):**
   - Skanuje wszystkie obecne pliki w `Assets/` oraz obiekty na scenie, porównuje je z naszymi obrazkami referencyjnymi i wypisuje raport: które sprajty zostają, które wymagają podmiany na wersje z referencji, a których brakuje.
   - Generuje gotowe paczki promptów (z bezpośrednim odwołaniem do naszych obrazków referencyjnych jako Style/Image Reference) do wklejenia w `Unity AI Sprite/Sound Generator`.

2. **`Ogrodek AI -> 2. Auto-Naprawa Sceny, Skali i Y-Sortingu` (`SceneAutoFixer.cs` + `CozyAssetPostprocessor.cs`):**
   - Automatycznie ustawia w importerze sprajtów `Pivot = Bottom (0.5, 0.0)` i wyrównuje `PixelsPerUnit (PPU)`, aby brązowy kontur był identyczny na każdym obiekcie.
   - Włącza `TransparencySortMode.CustomAxis (0, 1, 0)` oraz wymusza `SpriteSortPoint = Pivot` na wszystkich `SpriteRenderer` świata.
   - Mierzy realną wysokość w metrach (`renderer.bounds.size.y` – nigdy nie ocenia po `localScale`!) i automatycznie skaluje obiekty do proporcji z obrazków referencyjnych:
     * Dom: `3.8u` | Drzewa: `2.4u` | Ludzie Chibi: `1.45u` | Studnia/Stół: `1.1u` | Rabatki/Płot: `0.75u` | Pies/Królik: `0.45u` | Motyl/Ptak: `0.22u`.
   - Naprawia kolizje: zdejmuje dziewczynę ze stołu, odsuwa latarnię od kolumny ganku i sadzi kępki trawy przed dolnymi deskami rabatek.

3. **`Ogrodek AI -> 3. Zbuduj Rig Postaci, Stacje Warstwowe i Animacje Cats&Soup` (`CozyRigAndAnimationBuilder.cs`):**
   - Przebudowuje każdą postać i zwierzę w hierarchię:
     `Root` (ruch/AI) -> `BlobShadow` (miękki, ciemnozielony owal cienia `Order = -10` pod stopami, zmniejszający się przy skoku) + `Visuals` (kontener z warstwami Garderoby z referencji: `Body`, `Outfit`, `Hair`, `Hat`, `ToolSocket` oraz kośćmi `2D Animation`).
   - Podpina skrypt **`CozyProceduralAnimator.cs`**, który całkowicie likwiduje „ślizganie się tekstur”:
     * **Idle Breathing & Kawaii Wind Sway:** ciągłe, miękkie oddychanie skalą (`Sin`) u postaci/zwierząt oraz bujanie uśmiechniętych kwiatków na wietrze.
     * **Walk (Hop, Waddle & Squash-Stretch):** sprężyste podskoki w trakcie chodu (`Mathf.Abs(Mathf.Sin(Time.time * speed)) * hopHeight`), bujanie na boki na osi Z (`Waddle`), spłaszczanie przy lądowaniu (`scaleX = 1.08f, scaleY = 0.92f`) i rozciąganie przy wybiciu (`scaleX = 0.95f, scaleY = 1.06f`).
     * **Work Loops:** sprężyste animacje podlewania konewką, zbierania jagód, karmienia psa i łowienia ryb.
   - Przebudowuje stacje (rabatki, studnię, stół, budę) w kanapkowe grupy `SortingGroup` (`Back_Layer` -1, `Character_Slot` 0, `Front_Layer` +1), aby postacie wchodziły *między* warstwy obiektu.

4. **`Ogrodek AI -> 4. Wygeneruj Particle Systems i Bąbelki Interakcji` (`CozyVFXAndBubbleFactory.cs`):**
   - Z poziomu kodu C# generuje gotowe prefaby `ParticleSystem` dokładnie jak na obrazkach referencyjnych:
     * `VFX_Watering`: błękitne kropelki z buźkami + różowe serduszka unoszące się nad podlewaną rabatką.
     * `VFX_FootstepDust`: małe obłoczki kurzu spod stóp przy tuptaniu.
     * `VFX_CozyAmbiance`: błyszczyki/gwiazdki na wodzie w stawie + opadające liście i pyłek.
   - Tworzy system pływających nad obiektami okrągłych bąbelków akcji z referencji (`WorldBubbleUI`: koszyk nad jagodami, kość nad psem, napis „Goi!” nad kwiatkiem) ze sprężystą animacją `Pop-in`.

5. **`Ogrodek AI -> 5. Zbuduj Kamera Offset, HUD i Okna Modalne z Referencji` (`CozyUIGenerator.cs`):**
   - Przesuwa `Main Camera` w górę (odsłaniając dach domku), usuwa wiszące na stałe środkowe belki, dopisuje licznik wody w górnym HUDzie i dodaje pasek postępu `Wilgotność` na dolnym panelu rabatki.
   - Generuje architekturę `ScriptableObjects` i buduje na Canvasie zamykane okna modalne odwzorowujące układ z naszych obrazków referencyjnych (`Sklep`, `Garderoba`, `Przepisy`, `Warsztat`, `Staw/Ryby`, `Zadania/Kronika`, `Sąsiedzi`, `Kolekcje/Album`).

---

## 🚀 TWÓJ PIERWSZY RUCH TERAZ (WYKONAJ AUTOMATYCZNIE):

1. Zapisz te wytyczne w pliku `AGENTS.md` w projekcie.
2. Przeskanuj obecny projekt w Unity i porównaj to, co mamy w folderze `Assets/` i na scenie, z naszymi **obrazkami referencyjnymi**.
3. Napisz i wdróż w `Assets/Editor/` pierwsze dwa narzędzia: **`SceneAutoFixer.cs`** (naprawa skali w metrach po `bounds.size.y`, `Y-Sorting`, zdjęcie dziewczyny ze stołu, cienie `BlobShadow`) oraz **`CozyProceduralAnimator.cs` + `CozyRigAndAnimationBuilder.cs`** (żywy chód Hop & Waddle, Squash & Stretch i oddychanie), i od razu uruchom je na scenie.
4. Przedstaw mi od razu konkretny **Plan nr 1 na użycie wbudowanego Unity AI (z puli 1000 kredytów)**: które dokładnie sprajty z naszych obrazków referencyjnych wycinamy/generujemy jako pierwsze i jakie polecenie mam teraz wkleić do wbudowanego Unity AI Generatora / Agent Mode, aby zrobić największy skok wizualny.