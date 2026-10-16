# T09 — autonomiczne życie NPC i obsada stacji

**WYMAGA AKCEPTACJI WLASCICIELA. Bez merge.**

Gałąź codex/t09-zycie-npc jest oparta na T08 99a2bc1766248cfd199b8db8255955c3c2ab7d92 (PR #18), dalej T07 #17. PR ma bazę main i zawiera ten stos. Otwarte T03/T04/T05/T49-Editor/T52 pozostają HOLD.

## Implementacja

- Kalendarz: Idle → ChooseStation → Walk → Reserve → Anticipate → Work → Recover → Release → Rest. Obie istniejące czynności T07/T08 oraz publiczne żądania używają tej samej rezerwacji. Odstępy deterministyczne 20–45 s; zachowany minimalny cooldown obserwacji 36 s oraz timer Basi.
- Mały kontrakt GardenStationReservations: jeden właściciel na stację, jedna stacja na właściciela, globalnie maksymalnie dwa lease w scenie, czas 10 s, odnowienie co 2 s. Token zawiera generację; stary token nie zwalnia nowszego przydziału. Disable, destroy, przerwanie i pauza zwalniają; wygaśnięcie powoduje przerwanie gestu, bez późniejszego odnowienia starego tokenu.
- Wersja T09 obsadza dwa rzeczywiście istniejące i skalibrowane stanowiska: Basia — bieżący stół/ekspozycja; Zdzisław — obecny punkt obserwacji żywego motyla. Nie udaje gotowych czynności przy zamkniętych/przyszłych miejscach. Brak bukietu lub motyla oznacza oczekiwanie, bez stworzenia zasobu.
- Walk korzysta z istniejącego GardenNavigation i kończy nieosiągalną trasę timeoutem; typowy cykl ma zerowy dystans, bo NPC już stoją przy swoich stanowiskach kontaktu. Film i próba 100 zajęć sprawdzają te zakotwiczone stanowiska, nie są odbiorem spacerów między wszystkimi lokacjami. Nie zmieniano GardenNavigation ani nie uruchamiano mutującego CozyStationLayerBuilder.Apply — nie było potrzeby przebudowy grafu/warstw ani dotykania chronionego stołu.
- T07/T08 nadal są właścicielami gestów, powrotu dłoni, notatnika, mrugania i reduced motion. Kalendarz nie zapisuje kości Animatora. Stare kołysanie root CozyResident jest wyłączone przy skonfigurowanej obsadzie; nie przesuwa to zapisanej sceny.
- Brak odwołań do wypłat, zbioru, przyznawania przedmiotów lub zapisu w kontrakcie i kalendarzu. Fixture najpierw jawnie tworzy bukiet przez istniejący serwis, potem zamraża NativeGarden i porównuje cały JSON oraz hashe zapisów.

## Dowody i odtwarzanie

- EditMode: editmode.xml. PlayMode: playmode.xml. Obejmują regresje T07/T08 oraz nowy fixture T09 i sześć testów kontraktu lease.
- B/telemetry.csv: każda zmiana fazy, liczba lease i ukończonych zajęć. B/validation.txt oraz B/checks.txt: końcowy wynik i kontrola profilu. Osobny test batchmode zapisuje analogiczne dane do PlayMode/.
- Film A/B to porównanie kalendarza WYŁĄCZONEGO (A) i WŁĄCZONEGO (B), z tymi samymi T07/T08, grafiką, bukietem i kamerą. A nie jest odtworzeniem dawnego harmonogramu T08 ani odbiorem grafiki. Pierwsze 50 s każdej sekwencji, rzeczywisty Unity Editor, 960×640, 10 fps, bez audio. AB.mp4: A po lewej, B po prawej, 1920×640. Bez generacji obrazu. Klatki w Library/T09; eksport B obejmuje wyłącznie nowe klatki 00000–00499 sprzed przyspieszenia.
- Dłuższa obserwacja B odbywa się po nagranym fragmencie z Time.timeScale=5 i krokiem symulacji 0,25 s; nominalny krok nagrania 0,05 s. To symulacja ponad 10 minut, nie 10 minut filmu ani test wydajności telefonu. Pełne gesty/przerwania T07/T08 mają osobne wcześniejsze i ponowione lokalne testy.
- Pierwsza próba doszła do 100 zajęć, lecz nie zaliczyła asercji natychmiastowego zwolnienia Basi: brakowało hooka Suspend przy disable. Zachowana lokalnie w Library/T09/Failed-disable wraz z niezaliczonym logiem; poprawiona implementacja i końcowe wyniki są oddzielne. Nie zaliczono przerwanego batchmode starego kodu.
- Polecenia Unity CLI zawsze wskazują jawny --project-path, ponieważ batchmode też publikuje połączenie Pipeline. Żywy Editor: PID 37020. Kopia testowa: Library/T07/Validation, Unity 6000.6.5f1 -batchmode -nographics, osobno EditMode/PlayMode. Bez PlayMode CI, etykiety playmode i restartu #13.

## Granice odbioru

Odbiór wizualny właściciela i telefon pozostają niewykonane. Historyczna dziewczynka i układ sceny mogą być widoczne na bazie T08: ich usunięcie/przestawienie należy do wstrzymanych T04/T52, które nie są częścią tego stosu. Film T09 nie oznacza akceptacji tych pozostałości. Chronione 6 rabat, 36 kwiatów i stół bez zmian źródeł/sceny. Inbox nietknięty, 0 kredytów, brak pakietów/URP.

Cofnięcie przed merge: zamknąć PR T09; źródła sprzed zmian w Library/T09/Backup. Nie resetować całego checkoutu ani nie usuwać nieśledzonych plików. Runtime kalendarza nie jest zapisany w scenie/prefabach.

Kontrola kopii testowej: local-validation.json obejmuje 306 plików. Wszystkie źródła C#, sceny, animacje i konfiguracje są zgodne po normalizacji CRLF/LF; wszystkie pliki T09 są identyczne bajtowo. Jedynie dwa pliki meta automatycznego GDK oraz meta folderu Resources/Zdzislaw mają inne regenerowane GUID w kopii. Nie zmienia to bindingów assetów/animacji (ich własne meta zgodne). Nie deklarujemy identyczności wszystkich surowych bajtów bazowego checkoutu.

## Końcowy wynik lokalny, 15.10.2026

EditMode **26/26 PASS** (46,91 s), PlayMode **4/4 PASS** (254,90 s), failed=0/skipped=0. PlayMode zawiera T01, pełne fixture T07/T08 i T09. B w Editorze: **1770,25 s, 100 ukończonych zajęć, 802 zmiany faz, maxLease=2, aborted=0**, disable natychmiast zwalnia obie rezerwacje. Niezależny fixture batchmode: **1801,8 s, 100 ukończonych zajęć, 800 zmian faz, maxLease=2, aborted=0**. Oba: 53 Basia / 47 Zdzisław, pełny JSON i hashe obu profili niezmienione. A2: 60,05 s, kalendarz wyłączony, zero zajęć/lease, JSON i hashe zgodne. Eksport A/B obejmuje pierwsze 50 s każdej sekwencji; końcowe przyspieszone klatki B są wyłączone z filmu.

editor-final.json: rzeczywisty Editor Edit Mode, dirty=false, compilationFailed=false; ProtectedGarden.ValidateBaseline bez wyjątku. Scena, oryginalne animacje, kontrolery i chronione assety bez diffu względem T08. Brak dowodu fizycznego urządzenia lub odbioru właściciela.
