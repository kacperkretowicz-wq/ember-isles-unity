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

Finalna sekwencja B: kod cf4abe9, 1004 obserwowane klatki / 502 zapisane PNG; maxContact=0,01129079, maxPalmStep=0,02148645. Film B obejmuje wyłącznie te 502 nowe klatki. A: kod main 8ae2f4a, 1700 obserwowanych klatek.

Uwaga o izolacji: pierwszy krótki start Play Mode po odrzuconym argumencie JSON CLI nie miał jawnie ustawionego fixture T07; został zatrzymany i nie jest dowodem. Potwierdzenie niezmienności hasha normalnego profilu dotyczy kompletnych nagranych sekwencji A/B i lokalnego testu, nie całej sesji startowej.

Kopia clean: nieudany checkout lokalnego commitu zatrzymano po braku obiektów LFS (bez push). Wszystkie 95 różnic były zgodne z plikami T07; po pełnej kopii 19 istniejących plików, patcha i indeksu odtworzono poprzedni HEAD ebd5322. Oryginalny STAN zachowany. Nowe pliki T07 przeniesiono do Library/T07Backup/failed-checkout-untracked. Właściwe testy wykonuje osobny worktree Library/T07/Validation.

Finalne lokalne UTF na cf4abe9: EditMode 18/18 PASS; PlayMode 2/2 PASS; failed=0, skipped=0. Oba zestawy w Unity 6000.6.5f1 batchmode -nographics, worktree Library/T07/Validation. XML: editmode.xml i playmode.xml. Pierwszy start kopii cache pakietów był niepełny i zakończył się błędami brakujących plików pakietów; poprawiony cache z tego samego istniejącego projektu, bez instalacji, doprowadził do powyższych świeżych PASS. Wyników wcześniejszych startów nie zaliczano.

## F3 — 15.10.2026

Historyczne filmy i bindings.csv powyżej nie są nowymi dowodami F3. Bieżący odczyt Editor API na odziedziczonym rigu T10: klip Visuals/ 29/29 bindingów, bez prefiksu 0/29. Zachowano klip Visuals/ i jego GUID; runtime i baker używają wyłącznie tej hierarchii. Oryginalne zaakceptowane animacje pozostają. Bez zmiany sceny i bez nowych filmów.

Przeniesienie GardenBasiaT07Evidence do Editor sprawdzono i cofnięto: Unity odmawia dodania editor script przez AddComponent w PlayMode; pierwszy PM 1/2 FAIL. Helper pozostaje #if UNITY_EDITOR w Scripts, poza buildem gracza. Wynik nie jest pomijany; po cofnięciu wykonywana jest pełna walidacja finalnych plików.

Finalna walidacja F3 po cofnięciu przeniesienia helpera: EditMode 17/17 PASS (45,1592041 s), PlayMode 2/2 PASS (18,4576096 s), 0 failed/skipped. Pliki f3-editmode.xml / f3-playmode.xml i f3-source-verification.json dotyczą tej poprawki. Scena i zachowany klip Visuals z GUID identyczne. HOLD — czeka na F1 po akceptacji grupy A.
