# Dźwięki czynności — zachowane źródło Ember Isles

Cztery pliki skopiowano bez zmiany bajtów z `public/assets/audio` oryginalnego
snapshotu `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`.

- `plant.mp3`: `sfx/plant.mp3`, źródłowy Kenney RPG Audio `dropLeather`.
- `harvest.mp3`: `sfx/harvest.mp3`, źródłowy Kenney RPG Audio `cloth1`.
- `unlock.mp3`: `sfx/unlock.mp3`, źródłowy Kenney Interface Sounds `confirmation_004`.
- `water.mp3`: `touch/water.mp3`, istniejący plik dotykowej reakcji podlewania.

Obie dołączone licencje Kenney to CC0. Pochodzenie i proces przygotowania są
w source `art-source/import/audio/README.md` oraz `src/audio/touchFeedback.js`.
To istniejące krótkie nagrania, nie nowo wygenerowane audio ani pełny port
syntezatora/pogody/muzyki źródłowego WebAudio.

Unity używa mono, Decompress On Load i PCM z zachowaną częstotliwością źródła.
PCM unika ponownej stratnej kompresji już stratnego MP3. Pool czterech głosów
nie przerywa zajętych efektów; dźwięk można wyciszyć. Normalne i QA preferencje
są osobne. Nie zmieniono DSP buffer ani globalnej głośności komputera.

Sam poprawny import/AudioSource nie dowodzi odbioru słuchowego na telefonie.

T12 (15.10.2026): dodatkowe zachowane klipy CC0 w Assets/Resources/GardenAudio: overwater = sfx/error, open = sfx/open, close = sfx/close, tap = touch/tap. Komplet porownania 19 plikow, hashe i sygnaly: Docs/Evidence/T12/audio-mapping.csv. Cztery istniejace pliki zachowano bez zmiany bajtow. Odbior sluchowy pozostaje T17.
