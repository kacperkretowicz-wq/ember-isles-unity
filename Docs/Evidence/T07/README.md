# T07 — Basia, czynność i powrót dłoni

Status: WYMAGA AKCEPTACJI WLASCICIELA (film A/B). Bez merge do main.

- A: niezmieniona czynność z main 8ae2f4a, 5,8 s. B: T07, fazy 180/280/900/440 ms.
- AB.mp4: identyczny kadr kamery, A po lewej, B po prawej. Każdy wariant zawiera 3 pełne pętle, Greet w fazach 0,09 / 0,32 / 0,95 s oraz anulowanie rzeczywistej wystawy. Sekwencje mają różne długości; końcowa klatka B jest zatrzymana do końca A. A.mp4/B.mp4 są pełnymi osobnymi nagraniami, bez zmiany tempa.
- Źródło: rzeczywisty Unity Editor Play Mode, nominalnie 60 kroków/s, zapis co drugi krok, 640×640. To kontrolowane odtwarzanie, nie pomiar FPS telefonu. Oryginalne PNG klatek pozostają lokalnie w Library/T07.
- Tabela bindings.csv obejmuje oryginał i dwa nowe klipy (z Visuals/ i bez). Wszystkie ścieżki rozwiązują się do istniejącej górnej części Basi. Klipy wykonano przez AnimationUtility/AssetDatabase; oryginał pozostaje bez zmian.
- GardenResidentActivity nakłada własny AnimatorOverrideController tylko podczas działania. Bez zapisu sceny, podmiany istniejących kontrolerów, zmian stołu/rabat/kwiatów, importu Inbox lub generacji.
- T07 wybiera bliższy z dwóch istniejących punktów blatu dla pierwszego bukietu (kolejność prezentacji, bez przesuwania punktów). Dwa istniejące wycinki ramienia dopasowane lokalnie do barku/łokcia/palców na podstawie aktualnych pivotów i PPU. Metadane i oryginalne grafiki nietknięte.
- Kontakt w świecie podąża za faktycznym bukietem; przerwanie wraca od poprzedniej wyrenderowanej pozycji dłoni przez 440 ms. Zawsze widoczne oryginalne ramię albo oba połączone segmenty, bez alpha-crossfade.
- Play Mode main zweryfikowany. Wariant bindingów bez Visuals/ zweryfikowany statycznie; integracja z nadal otwartym T52 wymaga ponownej oceny po jego przyjęciu. Nie scalano T03/T04/T05/T52.
- A/B: źródło artystyczne i powrót są do wyboru właściciela. Metryki markerów nie stanowią automatycznej akceptacji szwów, sylwetki ani ilustracji.

Walidacja: A/validation.txt, B/validation.txt i telemetry.csv. Lokalne wyniki UTF będą zapisane obok przed pushem.

Środowisko: Unity 6000.6.5f1 Built-in, Windows. 0 kredytów, bez nowych pakietów. PID 17636 wymagał odzyskania po timeoutach wątku głównego podczas rekompilacji; zapisane pliki i log zabezpieczono w Library/T07/Backup, nowy PID 37020. Nie uruchamiano PlayMode CI ani akcji dla #13.
