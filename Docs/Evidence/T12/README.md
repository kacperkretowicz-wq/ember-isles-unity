# T12 — dźwięki i reakcje oparte na zdarzeniach

Autor: Codex 1, 15.10.2026. Gałąź `codex/t12-audio-reakcje` od `dadf4b7`, stacked na PR #21 (base PR: main). Bez merge. Koszt generacji / Unity AI / pakietów: 0.

Implementacja:
- Sadzenie i progresja zachowują istniejące zdarzenia. Podlewanie, przelanie i zbiór słuchają wyłącznie zatwierdzonego `ActionCommitted` T03; odrzucenie/powtórzenie nie odtwarza efektu. Przelanie używa źródłowego `sfx/error.mp3`, bez drugiego dźwięku zwykłego podlewania.
- Wszystkie sygnały, w tym otwarcie/zamknięcie arkusza i ustawienia, dzielą istniejące cztery AudioSource. Każdy rodzaj ma 45 ms cooldown czasu nieskalowanego. Pełny pool odrzuca nowy efekt; nie ucina zajętego. Rezerwacja na długość klipu utrzymuje limit także bez urządzenia audio / w batchmode.
- Niezależne suwaki Czynności i Interfejs, globalny mute, zapis/wczytanie preferencji. Zmiana głośności dotyczy też zajętych głosów; zero zatrzymuje kategorię. Preferencje QA mają osobny klucz, zapamiętany w Awake.
- Kontrolka Głośność jest w istniejącym wierszu Dźwięk sklepu; otwiera panel ze sliderami i Gotowe. Panel zasłania świat, a istniejący otwarty arkusz przechwytuje dotyk. UI tworzone raz w runtime, bez zapisu sceny.
- Cztery dodatkowe klipy ładowane raz z Resources. Brak klipu/AudioSource, mute lub wyłączona prezentacja nie blokują zatwierdzenia akcji. Nie dodano muzyki ani ambientu: 19 źródeł to krótkie efekty, a synteza WebAudio nie jest plikiem do importu.
- CozyVfxController ponownie używa jednego ParticleSystem, limit 24 cząsteczek i 120 ms cooldownu, sprząta przy disable. WorldBubbleUI sprząta widoczność i liczy tylko zatwierdzone kliknięcia. Efekty nie wypłacają nagród.

## Pochodzenie

`audio-mapping.csv` i `audio-mapping.json` porównują wszystkie 19 MP3 ze snapshotu `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`: cztery istniejące + cztery nowe. Wszystkie osiem użytych plików ma identyczne bajty SHA256 ze źródłem. Mono, PCM, DecompressOnLoad; bez stratnej rekompresji MP3. Licencje CC0 zachowano w `Assets/Audio/Garden/`; źródłowe mapowanie Kenney w `source-snapshot/ember-isles/art-source/import/audio/README.md` i `src/audio/touchFeedback.js`.

Pozostałe 11 plików pozostaje w banku źródeł: build/coin/collect dla przyszłej budowy/sprzedaży/odbioru; chime, page i inne tap/UI nie dublują obecnych sygnałów; grow/sparkle/land/alternatywny harvest nie dodają drugiej warstwy dźwięku do każdej czynności. Nie usunięto źródeł, nie wygenerowano zamienników.

## Walidacja

Końcowe lokalne EditMode **47/47 PASS** (41,65 s), PlayMode **11/11 PASS** (123,71 s), failed=0/skipped=0. Unity 6000.6.5f1, batchmode `-nographics`, kopia `Library/T12/TestProject`. T12: 3 testy EM + 3 PM; pozostałe to regresje T01–T11, w tym 100 czynności NPC. Limiter/cooldown/mute/suwaki i ponowne wczytanie preferencji, zdarzenia przelania/duplicate, brak klipu bez blokady akcji oraz VFX bez nagród i bez nowych systemów przy kolejnych wywołaniach. Komunikat wizualny po przelaniu to Przelane.

`source-hashes.json`: 383 pliki kodu, assetów i konfiguracji identyczne z testowaną kopią (opis SOURCE.md wyłączony, bo to dokumentacja). Normalny profil SHA256 przed/po: `2FD0558DDA47A4A7EDE5811C0F3E36FC4A2E3C3964ACF6C767370BAA51968CA1`. Scena SHA256 `2B232BA6836502A08BE2F4DC6B49AB539E75EA33168B546612B6D40AA1695027`, bez diffu. Chronione obiekty/Inbox/scena/pakiety/ProjectSettings bez zmian.

Finalne XML: editmode.xml, playmode.xml; metryki w validation.json. Pełne logi lokalnie Library/T12/editmode-verified.log i playmode-verified.log. Wstępne wyniki zachowane lokalnie; pierwszy PlayMode 10/11 miał błędne zliczanie obcych systemów VFX w teście, zastąpione sprawdzeniem reuse. Nie jest to końcowy wynik.

Panel audio sprawdzono i obejrzano w prawdziwym Play Mode żywego Editora na odrębnym profilu: audio-settings.png, 540×960. Editor pozostawiony w Edit Mode, scena czysta. Odtworzono tylko trzy pliki GDKEditionAutoGen automatycznie usuwane przez pakiet GDK, bez commitowania tych zmian.

**WYMAGA AKCEPTACJI WLASCICIELA (odsluch).** Odsłuch/nagranie fizycznego telefonu jest T17. Sprawdzenie mapowania, PCM lub liczników w Editorze nie dowodzi słyszalności na urządzeniu. Nie zatwierdzono balansu głośności ani odbioru telefonu.

Rollback: cofnąć commit T12 na gałęzi przeglądowej; nie odtwarzać całej sceny ani Inbox. Lokalny STAN sprzed przełączenia gałęzi jest w `Library/T12/STAN-before.md` i stash `t12-preserve-local-stan`.
