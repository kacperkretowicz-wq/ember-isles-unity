# QA i odbiór — co naprawdę oznacza „gotowe”

Instrukcja wykonawcza dla każdej karty Txx. Aktualizacja 14.10: osobno zakres MVP 1.0 i przyszłych aktualizacji; nowe karty T49–T51 oraz T45 przed premierą. W tym zleceniu sprawdzono dokumentację i pliki źródłowe; poniższe scenariusze gry są planem nowych testów, nie deklaracją ich wykonania.

## Bramy odbioru

Obowiązuje definicja z rozdziału 18 biblii. G0 oznacza ochronę sceny i profilu; G1 poprawność kompilacji, reguł i zapisów; G2 obraz i ruch; G3 UI oraz dotyk; G4 fizyczne urządzenie; G5 test z docelowymi odbiorczyniami; G6 gotowość konkretnego wydania i zgodę właściciela. Pierwszy wycinek wymaga G0–G4 na Androidzie. iPhone jest dodatkowym warunkiem G4 przed wydaniem iOS. G5 poprzedza rozbudowę kolejnych miejsc i monetyzację, a G6 nie wynika automatycznie z wcześniejszych bramek.

## 1. Zanim uruchomisz test gry

1. Zapisz project path, HEAD, dirty diff, Unity version, platformę, datę i ID zadania. Jeśli Editor ma niezapisane zmiany innego wykonawcy, nie zatrzymuj ani nie zapisuj ich w ciemno.
2. Wskaż osobny absolutny plik QA. W Editor użyj istniejącego `SessionState` pod `GardenSaveRepository.ValidationSavePathKey`, ustawionego **przed** Play Mode. Normalna ścieżka i QA muszą być różne także po normalizacji.
3. Ustal właściwy normalny profil i jego backup z kodu/ustawień. Zapisz tylko SHA256 i istnienie plików, nie prywatną zawartość w raporcie. Jeśli brak pliku przed testem, po teście ma nadal nie istnieć.
4. Zapisz snapshot chronionych obiektów: 6 rabat, 36 kwiatów, stół Basi, także wpływ parentów i importera. Nie opieraj identyfikacji wyłącznie na aktualnych nazwach.
5. Wyodrębnij nowe logi od historycznej konsoli. Ustaw deterministyczny czas/seed dla scenariusza, bez zmiany zegara systemowego normalnego profilu.
6. Własne komponenty Evidence dodawaj tymczasowo. Po próbie zatrzymaj Play, usuń override i komponenty testowe, sprawdź profile/chronione obiekty oraz dopiero wtedy zapisuj scenę autorską.

Nie uruchamiaj batchmode na otwartym tym samym katalogu projektu. Linux bez GPU używa odrębnej kopii i nie daje końcowej akceptacji grafiki. Jeśli bridge raportuje trwającą kompilację, poczekaj na końcowy stan; pierwszy błąd odczytu statusu nie jest automatycznie błędem kodu.

## 2. Testy mechaniki i danych

| ID | Przypadek | Oczekiwany wynik |
|---|---|---|
| L01 | Posadzenie z zerem nasion / nieznanym ID / niewłaściwym miejscem | Brak mutacji i czytelny powód; nie pobiera monet |
| L02 | Zwykła stokrotka kontra jednorazowy prezent | 15 min katalogowo; prezent około 25 s tylko raz, flagę zachowuje reload |
| L03 | Podlewanie bez obiektu awatara i bez ścieżki NPC | Poprawna transakcja według reguł; brak oczekiwania na animację postaci |
| L04 | 10 tych samych zgłoszeń akcji | Jeden skutek dla operationId/cycleId |
| L05 | Zbiór w trakcie lotu poprzedniej nagrody | Jeden plon na cykl, brak podwójnych monet/questów |
| L06 | Wilgotność na granicach min/max, po przelaniu | Źródłowe zachowanie, +30 z limitem 100; darmowe odsączenie |
| L07 | Jakości i partie | Suma ilości równa stanowi; sprzedaż właściwej partii, jakość policzona raz |
| L08 | 1.0 6→24 gruntowe; docelowo 40 po premierze | Ceny pierwszych 9 par 40…360, suma 1800; dodatkowe 16 wymaga własnego cennika; legacy >24 bez utraty danych |
| L09 | Poziomy 1/2/25/26/50/51/75/76/100 | Dokładne progi z CSV; nagroda raz, tytuły z polskimi znakami |
| L10 | Ukończenie ostatniego rozdziału i powtórny claim | Brak nagrody drugi raz, brak indeksu poza tablicą |
| L11 | Niedokończony bukiet / przepis / remont | Materiały zgodne z polityką anulowania; brak stworzonego przedmiotu po rezygnacji |
| L12 | Receptura zawiera niedostępny składnik | Nie oferować martwego łańcucha jako dostępnego; wyjaśnić unlock |
| L13 | Dekoracyjna praca NPC przez 10 min | Nie zmienia coin/dew/plonów/licznika zbiorów |
| L14 | Mapa, wyprawa, zamknięcie i reload | Timer trwały, nagroda dopiero po ręcznym odbiorze, jeden claim |
| L15 | Koło, restart przed końcem obrotu | Ten sam zapisany wynik; brak kupna obrotu za pieniądze/Rosę |

T06 — importer: manifest obejmuje cały zatwierdzony katalog A–H, w tym a2-04/a5-02ar2/w7-cr-*/art-composition/art-scale/house-l2-default/.tint i gałęzie. Każdy wiersz ma import/duplikat/konkretną blokadę, drugie uruchomienie nie tworzy kopii. Inbox nie aktywuje niedokończonej funkcji i nie narusza chronionej sceny.

T49 — maski i tint: pełna kolejka około 762 masek, znany rozmiar/stride/kanały, bezstratne PNG, brak sRGB na danych maski, zgodność pikseli z tintMaskMaterial.js. Sprawdź roślinę, dom, szklarnię, nieprzebarwiony kontur i alpha.

T50 — manifest około 200 źródłowych plików testowych: plik, liczba nazwanych przypadków, odpowiednik C#, runner oraz zakres 1.0/aktualizacja. Wszystkie przypadki MVP mają wynik nowego UTF; odłożone nie są liczone jako PASS. T51 — plural.js i testy PL dla 0/1/2/4/5/11/12/14/21/22/25/101/112, cen/czasów i dużego tekstu.

Koncepcja — garnuszek 20–40 min, zachowanie źródłowej poprawy jakości, jeden claim na realne weatherEventId, wybór nawozu/nasiona/kropli. Pakiety 5/15/40 mają ten sam nawóz i pojedyncze zużycie; reklama daje nawóz raz i dzieli limit 3/dzień. Wszystkie powody powiadomienia dzielą limit maks. 2/dzień, opt-in i ciszę; restart nie resetuje licznika. Po premierze: Karnet, Klub, ich claim/expiry/restore i brak utraty posiadanych rzeczy.

Pies — autonomiczne powitanie/siad/węszenie/głaskanie, bez sterowania, wypłat, obowiązkowego karmienia i smutku po nieobecności. Zapisuje się wariant/odblokowanie, nie dekoracyjny moment węszenia.

Porównania JS↔C#: każda przenoszona domena otrzymuje źródłowe testy i fixtury. Jeśli nowa reguła świadomie odchodzi od JS, test opisuje odstępstwo. Nie usuwaj przypadków oracle tylko po to, aby uzyskać zielony wynik.

## 3. Zapis, czas i awarie

| ID | Próba | Oczekiwanie |
|---|---|---|
| S01 | Kill przed transakcją | Brak częściowego kosztu i nagrody |
| S02 | Kill po commit, przed końcem efektu | Wynik trwały; brak odtwarzania wypłaty |
| S03 | Uszkodzony główny plik | Poprawny backup lub czytelny kontrolowany recovery; bez cichego resetu |
| S04 | Stary schema bez pola wersji i przyszły schema | Właściwa migracja starego; przyszły nie nadpisany |
| S05 | Brak miejsca / odmowa zapisu / niekompletny tmp | Poprzedni dobry zapis zachowany, komunikat i możliwość ponowienia |
| S06 | Pause+focus w krótkim odstępie | Jeden spójny zapis rewizji, brak wyścigu |
| S07 | 15min / 24h / 72h / 7dni offline | Powtarzalny wynik; brak automatycznego zbioru/monet; bez długiej blokady startu |
| S08 | Cofnięty zegar / zmiana strefy / DST | Delta nieujemna, nagroda dzienna/tygodniowa nie powielona |
| S09 | Przerwanie catch-up i ponowny start | Kursor i RNG dają ten sam wynik co oracle |
| S10 | Konflikt dwóch urządzeń | Wybór całej wersji i kopia obu, nigdy dodanie sald |
| S11 | Zakup pending/refund/reinstall/offline | Uprawnienie zgodne z dostawcą i jednym transactionId |
| S12 | Usunięcie danych/konta | Właściwy zakres, potwierdzenie, brak ponownego odtworzenia skasowanego profilu przez cache |

## 4. Obraz i ruch

Każdy film ma nazwę zadania, commit/hash sceny, rozdzielczość, czas próby i informację „Editor” albo model telefonu. `GardenLiveObserver` daje telemetrię; nie zastępuje nagrania. Model oglądający pojedyncze klatki nie może ogłosić odsłuchu ani płynności całego filmu bez jego sprawdzenia.

| ID | Sprawdź | PASS |
|---|---|---|
| V01 | Porównanie chronionego ogrodu | Te same sprite/transform/importer; maska obrazu nie wykazuje nieuzgodnionej zmiany |
| V02 | Buźki | Żadnych na kwiatach, warzywach, owocach i kroplach we wszystkich aktywnych wariantach |
| V03 | Basia przygotowanie/kontakt/powrót | Jeden obrys ręki, zero skoków, dłoń przy rekwizycie, powrót do idle |
| V04 | 3 pętle i przerwania | Brak dryfu kończyn/root, bez zawieszonego ToolSocket i stacji |
| V05 | Y-sorting | Poprawny przód/tył blatu, stóp i kwiatów; cień przy ziemi |
| V06 | Chód NPC | Widoczna praca nóg/tułowia, brak ślizgania całej tekstury i podwójnego hop |
| V07 | Skala | Ocena bounds i alfy, bez sztywnego skalowania chronionych elementów |
| V08 | Małe UI | Ikony czytelne w realnej skali 48/72 px; brak obcięcia, halo alfy i podpisu z planszy |
| V09 | Reduced motion | Brak zbędnego squash/skoków/lotu kamery; czytelna informacja o akcji pozostaje |
| V10 | Noc i pogoda | UI kremowe, kontrast i cele dotyku czytelne; deszcz nie zasłania rabat |

Automatyczny pixel-diff stosować tylko z identycznym seedem, czasem, kamerą i maską animowanych obszarów. Nie wprowadzać arbitralnego progu jako dowodu artystycznej jakości. Każda różnica chronionych obiektów wymaga wyjaśnienia; estetykę przyjmuje właściciel w A/B.

## 5. UI i fizyczny dotyk

Minimalna macierz: 320×568, 375×812, 390×844, 540×960, urządzenie 21:9, tablet 4:3. Orientacja domyślnie pionowa; jeśli obrót jest dozwolony, osobny scenariusz dla poziomej. Dla każdego kluczowego ekranu: tekst normalny/+25%, reduced motion, safe area, długi polski tytuł, lista pusta/pełna, brak zasobów, zakup w toku.

Scenariusz pointer: tap pola → przytrzymanie → przeciągnięcie → anulowanie → pointer poza ekranem → dotyk panelu nad polem → ScrollRect → drugi palec → zamknięcie modala. Podczas scrolla nie wolno pielęgnować rabaty pod oknem. Po 7. rabacie dostępna alternatywa grupowej akcji z dużym przyciskiem. Na telefonie sprawdzić wygodę jedną ręką, nie tylko obrys RectTransform.

Cel roboczy: co najmniej 48 jednostek logicznych dla aktywnych celów; próg 12 dp pan/tap po poprawnym przeliczeniu; dolne 35% ekranu mieszczą główne akcje. Te liczby są parametrami testowymi, nie potwierdzeniem ergonomii bez użytkowniczki.

## 6. Audio, wydajność i urządzenie

- Sprawdzić głośnik i słuchawki, mute, przejście do tła, utratę audio focus, limity głosów i brak przesterowania. Sam `AudioSource.isPlaying` oraz `outputSignalObserved=false` nie potwierdzają fizycznego dźwięku.
- 20-minutowy przebieg: ogród, serie działań, każde okno, przeciąganie kamery, noc/deszcz, pauza/wznowienie, pełne 24 pola oraz 4 szklarniowe w 1.0; po premierze osobny pomiar 40 + 8.
- Zapisać rzeczywisty FPS/frametime P50/P95/P99, pamięć początek/koniec, GC, liczbę głosów/cząstek, temperaturę jeśli narzędzie ją udostępnia. `Application.targetFrameRate=60` nie jest wynikiem 60 FPS.
- Sprawdzić 60 FPS aktywnie / 30 FPS bezczynnie na wyświetlaczu rzeczywistego urządzenia. Osiągalne odświeżanie zależy od systemu.
- Fizyczny Android najpierw; iPhone przed wydaniem. Linux/Editor/emulacja rozdzielczości mają osobne etykiety dowodów.

## 7. Format dowodu i zakończenie

```json
{
  "taskId": "Txx",
  "status": "SPRAWDZONE-EDITOR",
  "projectPath": "...",
  "gitCommit": "...",
  "dirtyDiffHash": "...",
  "unityVersion": "6000.6.5f1",
  "device": null,
  "viewport": "390x844",
  "testsRun": [],
  "checksPassed": 0,
  "checksFailed": 0,
  "notVerified": [],
  "normalSaveHashUnchanged": null,
  "protectedObjectsUnchanged": null,
  "qaOverrideCleared": null,
  "evidenceComponentsRemoved": null,
  "screenshots": [],
  "video": null,
  "reviewer": null,
  "ownerAcceptance": "oczekuje"
}
```

To wzór, nie prawdziwy wynik. Zero oznacza brak uruchomionych sprawdzeń, a nie sukces. Pola null pozostają niezweryfikowane. Gotowa karta ma komplet wymaganego dowodu, nienaruszony profil, usunięty override, zapis poza Play oraz osobny wynik właściciela tam, gdzie karta dotyczy wyglądu. Nie ma automatycznego merge po samej kompilacji.
