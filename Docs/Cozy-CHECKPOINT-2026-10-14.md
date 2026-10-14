# Mój Ogródek — zapis etapu,14 października2026

Projekt: C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity
Scena: Assets/Scenes/MojOgrodekSprite.unity

## Zapis i uruchomiona gra

Kod, assety, prefaby i zmiany sceny wykonane w trybie edycji zostały zapisane w projekcie. Kopia ZIP zawiera Assets, Packages, ProjectSettings, Docs, ArtDirection, AgentScripts, AGENTS.md, UNITY_RULES.md i README.md. Nie zawiera odtwarzalnych katalogów Library/Temp ani pamięci procesu Unity.
Unity pozostawiono w Play Mode. Przywrócono NativeGarden, EventSystem i spacer dziewczynki. Nie zamykano gry przy tym zapisie.
Aktualna sesja działa na oddzielnym profilu testowym vfx-profile.json; jego kopia znajduje się obok raportu jako Zapis_biezacej_gry_testowej.json. Dane zwykłego profilu nie zostały zastąpione wynikami prób. Zmiany obiektów powstające w Play Mode nie zostały zapisane jako sztuczny stan sceny autorskiej.

## Co faktycznie wykonano

- Specyfikacja celu została zapisana w AGENTS.md i UNITY_RULES.md. Powstał audyt, plansze referencyjne i wstępny planer użycia Unity AI.
- Naprawiono część skali świata według rzeczywistych bounds: dom3,8u, ludzie1,45u, stół/studnia1,1u, królik0,45u. Skorygowano położenie latarni i osoby przy stole, pivots, PPU, Y-sorting, kamerę i ścieżki nawigacji.
- Aktorzy mają Visuals/BlobShadow, oddychanie, Hop/Waddle/Squash i cienie reagujące na skok.
- Dziewczynkę wycięto z konkretnej referencji Garderoby. Podział na10 części zachowuje piksele obrazu w pozycji spoczynkowej. Zainstalowano Unity2D Animation16.0.1, kości, SpriteSkin i wagi; wszystkie10 skórek były prawidłowe w próbie runtime.
- Zaimplementowano dojście dziewczynki do rabatki, pracę ramion i konewki, strumień kropli oraz powrót do spoczynku. NativeGarden zatwierdza podlewanie po zakończeniu ruchu. Konewkę wycięto z istniejącej grafiki i naprawiono jej brakujący import sprajta.
- Stół i studnię rozbito na warstwy Back_Layer/Character_Slot/Front_Layer; grafika jest podziałem istniejącego źródła. Slot postaci pozostaje bez pełnej logiki zajmowania stacji.
- Dodano menu narzędzia4: prefab uśmiechniętych kropli, prefab serduszek i prefab WorldBubbleUI. Kropla, serce i koszyk pochodzą z posiadanych plansz. Dymek kości jest wyciętym kandydatem; nie jest jeszcze podpięty do psa.
- Serduszka są wywoływane po podlewaniu. Bąbelek dojrzałej, wybranej rabatki uruchamia istniejący zbiór.
- Wcześniej poprawiono konkretne problemy szuflady UI i dodano wygenerowaną paczkę nasion rzodkiewki.

## Sprawdzone w tym etapie

- Dwie zakończone pętle podlewania,20 wyemitowanych kropli i2 wywołania serduszek w osobnym profilu.
- Próba bąbelka przez uGUI GraphicRaycaster/PointerEventData: wskazany cel Reference bubble,1 przyjęte kliknięcie, licznik zbiorów3→4. Fizyczny dotyk nie został sprawdzony. Wstrzykiwanie wejścia CLI nie jest dostępne przy obecnym legacy Input.
- Konewka miała rzeczywistą wysokość około0,32u.
- Nagranie animacji pochodzi z prawdziwego Game View edytora. Podczas izolowanej próby wyłączono obsługę wejścia; po niej sterowanie przywrócono. Nie jest to pomiar FPS telefonu ani odbiór mobilny.
- Nie powtarzano całego zestawu testów UI.
- W tym etapie nie wykonywano płatnych generacji. Ostatnie wcześniej potwierdzone saldo Unity AI wynosiło993 kredyty; przy tym zapisie nie odpytywano konta ponownie.

## Czego z pełnego celu jeszcze nie ukończono

1. Narzędzie1: automatyczne, aktualne oceny wszystkich assetów i komplet paczek promptów dla całej specyfikacji. Obecny raport jest audytem zasobów i listą braków, nie automatycznym dowodem zgodności ilustracji.
2. Narzędzie2: pełna kontrola wszystkich docelowych drzew/płotów/zwierząt, trawa i kamyki przy deskach, finalna kompozycja i odbiór wszystkich kolizji.
3. Narzędzie3: Halina i Pan Jan Chibi z referencji, pies/ptaki/wiewiórka/ryby i nowy królik w docelowym stylu; pełne warstwy garderoby, uzupełnienia ukrytych części ciała i dopracowanie łączeń; praca przy wszystkich stacjach. Brak kompletnych pętli zbierania jagód, karmienia psa i łowienia. Rabatki i buda nie mają jeszcze kompletnego podziału stacji i obsady slotów.
4. Narzędzie4: kurz pod stopami, błyski stawu, liście/pyłek, bąbelki psa/jagód i napis Goi! oraz ich docelowe powiązania z systemami gry. Bieżąca implementacja obejmuje podlewanie/serca i zbiór rabatki.
5. Narzędzie5: nie zbudowano jeszcze kompletnego CozyUIGenerator ani finalnych4 kapsuł i5 ikon. Pozostaje usunięcie środkowych belek, właściwy licznik wody, nawadnianie jako pasek oraz kamera/HUD dokładnie według plansz.
6. Docelowe okna i lokacje: sklep Haliny3x3 z nowymi cenami; Urządź i meble; Garderoba z czapkami/ubraniami/fryzurami na żywo; kuchnia/przepisy; warsztat i karmnik; staw/ryby; las i mapa4 miejsc; rozbudowana Kronika, zadania dzienne/tygodniowe; relacje, prezenty i wizyty sąsiadów; kolekcje roślin/zwierząt i album datowanych polaroidów. Istniejące prototypowe sklepy/zadania/sąsiedzi nie są pełną realizacją tych plansz.
7. Rośliny z buźkami w4 etapach wzrostu, pełny docelowy styl świata i festiwal kwiatów.
8. Pełne ASMR/SFX z Unity AI oraz odbiór fizycznego audio.
9. Finalny odbiór wyglądu/ruchu i grywalności, urządzenie mobilne, touch, build i walidacja całej specyfikacji.

Cel pozostaje nieukończony. Ten zapis zabezpiecza działający etap; nie oznacza jakości ani kompletności Cats & Soup.
