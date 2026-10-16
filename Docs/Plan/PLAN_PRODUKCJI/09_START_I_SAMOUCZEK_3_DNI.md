# Start uszczuplony i samouczek pierwszych trzech dni

16.10.2026 · gałąź `codex/start-samouczek-3dni` · baza `b2a15a2`.

**Status: specyfikacja do odbioru + zaimplementowana i sprawdzona czysta logika C#.** Nie jest to wdrożenie T13/T14 do gry. Nie uruchamiano Unity ani nie zmieniano scen, prefabów, mapy v3, grafik, narzędzi scen i istniejących cen. Nowy profil ma sześć pustych grządek i zasoby do pierwszego cyklu. Stragan działa od początku przy zachodniej drodze, bez beczek. Pierwsza pętla prowadzi do własnego plonu i sprzedaży, a kolejne dwa dni utrwalają tę czynność i pokazują opcjonalną rozbudowę.

`[D]` oznacza decyzję właściciela, `[F]` fakt z odczytanego repo, `[P]` propozycję tego opracowania. Wszystkie nowe liczby startu, terminy odsłonięć i teksty są `[P]` do odbioru. Kod umożliwia ich sprawdzenie; nie nadaje im statusu zatwierdzonego balansu.

## 1. Podstawa i granice

- `[D]` Bieżące zlecenie i `/workspace/koordynacja/USTALENIA_KACPRA.md`: start 15.10 23:14, uszczuplenie zasobów 16.10 09:01, stragan przy drodze 13:14, wcześniejsze zablokowane obiekty 13:19. Bez awatara, psa, buziek roślin/owoców/kropli, beczek, reklam przerywających i presji utraty.
- Plan: [decyzje D01–D28](01_DECYZJE_I_AKTUALIZACJE.md), [biblia](02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md) r.2/3/6/17, [karty T13–T15](03_PLAN_WYKONAWCZY.md), [QA](06_QA_I_ODBIOR.md), [koncepcja](../koncepcja-gry.md) §2/3, [mapa wzorców](../WZORCE_INDEX.md), dane `rosliny.csv`, `madrosc-1-100.csv`, `katalog-zrodlowy.json`, `symulacja-zalozenia.json` i rejestry pakietu.
- Odczytano `/workspace/koordynacja/hayday-kopia/HAYDAY_ZASADY.md` oraz nowszy `/workspace/koordynacja/review/HAYDAY_POMIARY.md`. Nowszy raport oddziela obserwację filmów od naszych decyzji: nie potwierdza powszechnej parceli pod każdy budynek ani obowiązkowych 20 poziomów w 3 h. Nie kopiujemy kwot, XP, zwierząt czy czasów produkcji Hay Day. Wcześniejsza zapowiedź obiektu jest wiążącą decyzją **naszego** projektu.
- `[F]` W bazie nie ma `GardenTutorial.cs` ani `GardenFirstDay.cs`. `NativeGarden` ma bezpośredni stan, wydarzenia akcji i `GardenSaveRepository`; jego `ResetState()` nadal wypełnia sześć grządek, DTO startuje ze 120 monetami i 24 wody. To rozbieżność wdrożenia, nie nowa decyzja. Tego kodu nie poprawiamy w tym zleceniu.
- `[F]` Unity 6000.6.5f1, Built-in, test-framework 1.8.0. Nowa biblioteka ma własny asmdef, puste zależności, `overrideReferences: true` i `noEngineReferences: true`. Dodatkowa kompilacja jako .NET Standard 2.1 / C# 9 sprawdza granicę BCL bez Unity.

Otworzono wszystkie obrazy wskazane dla T13: R01 w `ArtDirection/References/` i jego kopię w `Referencje/T52/`, `after-misja-haliny.png`, `after-list.png`, `after-halina.png`, pełny R07. Przeczytano `layout-384x688.json`. Wykorzystujemy tożsamość Haliny i spokojny, krótki komunikat. Nie przenosimy buziek, liczb ani trzech równoległych zadań z ilustracji. W tym zadaniu nie ma nowego UI do renderowania; `LayoutValidator`, porównanie kadru i odbiór telefonu pozostają warunkiem przyszłej integracji wizualnej T13/T14.

## 2. Zasoby startowe

Jedynym nowym plikiem parametrów, w tym **wszystkich kwot monet używanych przez moduł/model**, jest [samouczek-konfiguracja.json](dane/samouczek-konfiguracja.json). [Dane kroków](dane/samouczek-3-dni.json) zawierają klucze nagród, bez kopiowania kwot. [CSV](dane/samouczek-3-dni.csv) jest równoważnym eksportem kroków, UTF-8 z BOM i separatorem `;`.

| Zasób | Start | Status i uzasadnienie |
|---|---:|---|
| Puste grządki | 6 | `[D]` Jak zatwierdzony start; bez zastępowania chronionych obiektów i 36 historycznych kwiatów. |
| Podarowane nasiono stokrotki | 1 | `[D/P]` Jeden specjalny pierwszy cykl, katalogowy wyjątek około 25 s. To nasiono do posadzenia, nie gotowy kwiat na siódmej grządce. |
| Zwykłe nasiona stokrotki | 5 | `[P]` Razem z prezentem wystarczają do obsadzenia całego startowego ogrodu. Nie dajemy szerokiego zapasu wszystkich gatunków. |
| Monety | 12 | `[P]` Jedna dziesiąta obecnych 120. Obowiązkowe działania używają darmowej stokrotki; kwota daje mały zapas na dobrowolny zakup z istniejącego katalogu. Nie finansuje od razu pierwszej pary za modelowe 40. Nie jest wynikiem pełnego balansu PR#48. |
| Woda — pole `water` | 24 | `[F/P]` Zachowujemy liczbę istniejącego DTO; brak podstaw do wymyślenia przelicznika litrów/dawki. Uszczuplamy głównie monety i różnorodność zapasu. Model zużycia wody opisano niżej, jego jednostki nie są nową regułą produkcyjną. |
| Rosa | 0 | `[P]` Samouczek nie wymaga premium, przyspieszania ani zakupu Rosy. |
| Mądrość / licznik zbiorów | 0 / 0 | `[F/P]` Poziom 1 według tabeli. Punkty z rzeczywistych akcji nalicza dotychczasowa progresja; samouczek nie dopisuje osobnego XP. |
| Plony, materiały, nawozy, dekoracje | 0 | `[P]` Każdy pierwszy plon pochodzi z ręcznego zbioru. Nie uruchamiamy nowych receptur przez przypadkowy prezent. |
| Powiadomienia / zakup pakietu startowego | wyłączone / brak | `[D]` Zgoda dobrowolna, globalnie maks. 2 powiadomienia dziennie; brak oferty pakietu. |

Po pierwszej potwierdzonej sprzedaży jest **jedno zwykłe nasiono** (`replant`). Zastępuje zużyty prezent i pozwala ponownie obsadzić sześć miejsc. Inne kroki nie dopisują monet, nawozu ani Rosy. Monety ze sprzedaży pochodzą wyłącznie z rzeczywistej, jawnej wyceny straganu. Nie ma nagrody za samo zalogowanie ani spóźniony odbiór.

Sześć grządek, dostępność uprawy i straganu, studnia oraz posiadany dom to startowe otoczenie. Wygląd domu L2 i ekonomia L1 wynikają z ustaleń 15.10 23:14; ten moduł nie zmienia domu. Pokazujemy rekomendowaną stokrotkę. Nie nadpisujemy listy już odblokowanych gatunków w starym profilu i nie usuwamy jego zasobów.

## 3. Jeden cel i zasada odsłaniania

Liczymy **trzy systemy w pierwszym tygodniu**, także ostrożnie wliczając startowe: uprawa, stragan, rozbudowa grządek. Dostępność dwóch elementów rdzenia od początku nie oznacza dwóch równoległych zadań. Posadź → podlej → zbierz → sprzedaj to kolejne czynności jednej pętli, mieszczące się w pierwszych trzech minutach aktywnej gry. Odstęp 10 minut dotyczy następnej zapowiedzi/nowego systemu, a nie każdego dotknięcia konewki.

`[P]` Po posadzeniu zwykłej stokrotki mija co najmniej 600 **aktywnych** sekund do zapowiedzi rozbudowy. Od tej zapowiedzi do udostępnienia rozbudowy mija kolejne co najmniej 600 aktywnych sekund, a ogród musi mieć co najmniej 24 h. Przerwa offline nie zużywa tych odstępów. To konserwatywny parametr przeciw lawinie okien po powrocie; dokładna interpretacja czasu jest do odbioru.

| System | Wcześniejszy obiekt / informacja | Najwcześniejsza dostępność w tym scenariuszu |
|---|---|---|
| Uprawa `cultivation` | Sześć istniejących pustych grządek | Start. |
| Stragan `stall` | Istniejący stragan przy **zachodniej drodze**, skierowany do klientów, bez beczek | Start; pierwsze użycie w kroku 05. Bez blokady L7. |
| Rozbudowa `plot_expansion` | Istniejące miejsce przyszłej pary, zamknięte, obejrzane w kroku 07; warunek opisany, bez „Na sprzedaż” | D2 + zapowiedź + odstęp aktywny. Osobno: dostępność → stać gracza → zakup → rzeczywiste 8 grządek. |
| Prośby sąsiadów | Istniejący zablokowany punkt/tablica, bez przyjmowania zleceń i pop-upu | Nie włączamy w D1–D7 w tej propozycji. Termin kolejnej karty do ustalenia. |
| Warsztat / szklarnia / targ / łowienie | Obecne, zablokowane obiekty odpowiednich systemów; warunek z jednego katalogu albo „Wkrótce” bez zakupu, gdy system niegotowy | Wyłącznie zapowiedź; ta maszyna nigdy ich nie odblokowuje. |

Nazwy systemów w JSON są lokalnymi kategoriami prowadzenia, a nie nowym katalogiem zakupów. Mapowanie przyszłego adaptera: `stall` → obiekt W2 `S`; `plot_expansion` → wpis `para-08` i obiekty `A1+A2`; późniejszy targ → `w2-X7-11` / `X7-11`. Szklarnia i pozostałe obiekty zachowują ID swojego katalogu. Nie dodajemy pozycji/skal, nowych działek ani cen do W2/v3. Rozbieżność z obecną dostępnością `para-08` od poziomu 1 jest jawna w sekcji 9.

Każdy nowy system wymaga **wcześniejszego osobnego** kroku zapowiedzi. Konstrukcja danych jest odrzucana, jeżeli próbuje uruchomić system bez zapowiedzi, dodać czwarty system lub jednocześnie zapowiedzieć i uruchomić dwie nowości. Ciche, już stojące zablokowane obiekty nie tworzą kolejki nowych celów. Brak właściwego obiektu w mapie blokuje przyszłą integrację tego odsłonięcia, nie daje zgody na przebudowę mapy.

## 4. Sesja 1 minuta po minucie

To orientacyjny przebieg przy jednej czynności co 30 s, bez obowiązku punktualności. Minuta oznacza czas **aktywny od startu**, nie zegar filmu Hay Day. Ogród zawsze pozwala zakończyć sesję. Gotowość zwykłej rośliny zależy w grze od istniejących reguł; model przyjmuje katalogowe 15 minut bez stresu.

| Minuta | Jeden aktualny cel / zdarzenie | Co robi prowadzenie |
|---:|---|---|
| 0 | 00:00 powitanie (01), 00:30 posadzenie prezentu (02) | Krótki dymek Haliny; wskazana jedna pusta grządka. |
| 1 | 01:00 podlewanie (03), 01:30 zbiór (04) | Prezent dojrzewa 25 s od sadzenia. Nie czekamy na podejście NPC. |
| 2 | 02:00 pierwsza sprzedaż (05), 02:30 zwykłe sadzenie (06) | Basia czeka bez terminu. Po cenie i potwierdzeniu: wpływ straganu oraz jedno nasiono. Pokazujemy zwykłe 15 min. |
| 3 | Samodzielna pielęgnacja znanych grządek | Brak następnego systemu i nakazu pobytu. |
| 4 | Ten sam spokojny cykl | Bez dodatkowego zlecenia. |
| 5 | Ten sam spokojny cykl albo wyjście | Brak okna rozbudowy. |
| 6 | Ten sam cykl | Bez monitu reklamowego/powiadomienia. |
| 7 | Ten sam cykl | Nie przyznajemy plonu za samo czekanie. |
| 8 | Ten sam cykl | Można zakończyć sesję. |
| 9 | Ten sam cykl | Brak nowej prośby Haliny. |
| 10 | Ten sam cykl | Odstęp nadal liczy się od ukończonego kroku 06. |
| 11 | Ten sam cykl | Jedna pomoc tylko na życzenie/potrzebę. |
| 12 | Najwcześniej 12:30 obejrzenie zamkniętej pary (07) | Informacja o przyszłej rozbudowie, bez zakupu. |
| 13 | Oczekiwanie na własny zwykły plon (08) | Pozostaje tylko ten cel. |
| 14 | Oczekiwanie lub wyjście | Profil 15 min kończy przed dojrzeniem zwykłej stokrotki. |
| 15 | Oczekiwanie, jeśli gracz został | Bez wymuszonego powiadomienia. |
| 16 | Ten sam cel zbioru | Przerwanie niczego nie odbiera. |
| 17 | W modelu 17:30 pierwszy zwykły zbiór (08) | Ręczny odbiór. |
| 18 | 18:00 zwykła sprzedaż (09), 18:30 koniec pierwszej pętli (10) | Jedna krótka informacja o powrocie. |
| 19 | Własny wybór: sadzenie albo koniec | Bez nowego systemu. |
| 20 i dalej | Ta sama poznana pętla | Nie nagradzamy ciągłego pozostawania w aplikacji. |

Cel pierwszych monet to około 2–3 min **przy działaniu gracza**. Brak reakcji nie kończy kroku za gracza. Po 20 aktywnych sekundach w bieżącym kroku można pokazać jedną podpowiedź; po dwóch odrzuceniach automatyczna pomoc dla tego kroku milknie. Przycisk „Pomoc” nadal ma pełny tekst. Prezent nie przyspiesza kolejnych cykli.

## 5. Dni 1–3 i różne długości sesji

`[P]` D1 oznacza wiek ogrodu 0–24 h, D2 od 24 h, D3 od 48 h. Dzień nie jest serią logowań. Założenie o 23:55 nie odblokowuje D2 pięć minut później. Zmiana strefy i DST nie przestawiają tych progów. Po tygodniu nieobecności nie resetujemy D1, nie skracamy upraw i nie odtwarzamy kolejki powiadomień.

W D1 krótki profil kończy po zapowiedzi i wraca do pierwszego zwykłego zbioru. Profil 45 min to trzy sesje po 15 min (09/15/21); profil 90 min to trzy po 30 min w tych godzinach. Gracz nie musi wybrać profilu w aplikacji — są to wyłącznie scenariusze testowe.

Poniższa tabela rozpisuje pierwsze 15 minut kolejnych dni dla najkrótszego profilu. Dłuższe profile mogą mieć już wykonane zbiory/sprzedaże; takie kroki są zaliczane bez wymagania powtórki.

| Minuta sesji | D2 — profil 15 min/dzień | D3 — profil 15 min/dzień |
|---:|---|---|
| 0 | Zbierz zwykłą stokrotkę (08), sprzedaj (09) | Zaliczenie drugiej wcześniejszej zwykłej sprzedaży albo jeden cel sprzedaży (15). |
| 1 | Krótka informacja o powrocie (10) | Zakończenie prowadzenia (16); bez nowej mechaniki. |
| 2 | Pielęgnuj wybrane grządki | Znana pętla; ustawienia pomocy dostępne na życzenie. |
| 3 | Znana pętla, uzupełnienie darmowych nasion gdy potrzeba | Znana pętla; bez narzuconej listy trzech zadań. |
| 4 | Ten sam cykl | Dowolna znana czynność albo wyjście. |
| 5 | Ten sam cykl | Dowolna znana czynność albo wyjście. |
| 6 | Ten sam cykl; nie spalaj przerwy offline | Dowolna znana czynność albo wyjście. |
| 7 | Około 07:30 zakup pary albo „Później” (11) | Żaden system nie uruchamia się tylko z powodu wieku konta. |
| 8 | Kolejne poprawne podlewanie (12), drugi zbiór (13), podsumowanie (14), jeśli liczniki już wystarczą | Znana uprawa / sprzedaż. |
| 9 | Znana pętla | Znana uprawa / sprzedaż. |
| 10 | Znana pętla | Znana uprawa / sprzedaż. |
| 11 | Znana pętla | Znana uprawa / sprzedaż. |
| 12 | Znana pętla | Znana uprawa / sprzedaż. |
| 13 | Znana pętla | Znana uprawa / sprzedaż. |
| 14 | Znana pętla albo zakończenie | Znana uprawa / sprzedaż albo zakończenie. |

To minima prowadzenia, nie lista czynności do wykonania w każdej minucie. Jeżeli nie ma jeszcze drugiego poprawnie podlanego cyklu lub gotowego plonu, pozostaje **jeden** aktualny cel, bez podsumowania wyprzedzającego czynność. D2/D3 przesuwają się z postępem gracza; nie ma terminu utraty treści.

## 6. Kontrakt szesnastu kroków

Pełne teksty wyzwalaczy, podpowiedzi, nagród i odsłonięć są zapisane w JSON i CSV. Skróty 01–16 w tabelach oznaczają stabilne ID `s01_witaj` … `s16_twoj_rytm`, nie indeks widoczny dla gracza.

| Krok | Cel i warunek zatwierdzenia | Podpowiedź Haliny | Nagroda / odsłonięcie |
|---|---|---|---|
| 01 | Zapoznanie się z ogrodem; potwierdzone powitanie | „To Twój ogród. Zacznijmy od jednej stokrotki.” | Startowy przydział ma osobny paragon; nie wypłacamy go za powitanie drugi raz. |
| 02 | Pierwsze zatwierdzone sadzenie | „Dotknij pustej grządki i wybierz stokrotkę od Haliny.” | Roślina na jednej grządce; znika jedno nasiono. |
| 03 | Pierwszy poprawnie podlany cykl; wcześniejszy zbiór pomija zbędne podlewanie | „Dotknij konewki, a potem swojej stokrotki.” | Reakcja ziemi, bez osobnego XP samouczka. |
| 04 | Pierwszy ręcznie zebrany plon | „Kiedy stokrotka dojrzeje, dotknij jej i wybierz Zbierz.” | Rzeczywisty plon do spiżarni. |
| 05 | Pierwsza zatwierdzona sprzedaż | „Otwórz stragan przy zachodniej drodze. Sprawdź ilość i cenę, potem potwierdź.” | Rzeczywista zapłata klienta + jedno zwykłe nasiono z `replant`. |
| 06 | Co najmniej 150 aktywnych sekund i pierwszy zwykły siew | „Ta stokrotka rośnie zwyczajnie: około 15 minut. Możesz wrócić później.” | Zwykły cykl, bez premium. |
| 07 | 600 aktywnych sekund po 06 i obejrzany **zablokowany** obiekt rozbudowy | „Obok grządek jest miejsce na następną parę. Obejrzyj je; dzisiaj niczego nie kupujesz.” | Trwały znacznik zapowiedzi; bez opłaty. |
| 08 | Pierwszy zwykły zbiór, także sprzed nadejścia wskazówki | „Twoja stokrotka poczekała. Zbierz ją wtedy, kiedy chcesz.” | Plon według uprawy; bez premii za punktualność. |
| 09 | Pierwsza zwykła sprzedaż | „Wystaw tyle, ile chcesz sprzedać. Cena jest widoczna przed potwierdzeniem.” | Wyłącznie rzeczywista transakcja straganu. |
| 10 | Potwierdzenie krótkiego zakończenia pierwszej pętli | „Możesz posadzić następną stokrotkę albo zakończyć na dziś. Ogród poczeka.” | Zwinięcie prowadzenia; bez nawozu i serii. |
| 11 | D2, ukończona zapowiedź, odstęp 600 aktywnych sekund; rzeczywiste ≥8 grządek **albo Później** | „Jeśli masz ochotę, dodaj parę grządek. Najpierw sprawdź koszt. Możesz też wybrać Później.” | Dostępna funkcja rozbudowy; zakup dopiero po walidacji ekonomii i układu. Odłożenie niczego nie przyznaje. |
| 12 | D2 i co najmniej dwa **różne zwykłe cykle** poprawnie podlane | „Posadź i podlej kolejną stokrotkę. Gdy zabraknie wody, pobierz ją ze studni.” | Utrwalenie opieki, bez nowego narzędzia. |
| 13 | D2 i dwa zwykłe zbiory | „Dojrzałe kwiaty czekają. Zbierz wybrany plon.” | Rzeczywiste plony. |
| 14 | D2, przeczytana krótka informacja o samodzielności | „Dobrze Ci idzie. Możesz zostać przy sześciu grządkach i rozwijać ogród w swoim tempie.” | Brak nowej mechaniki i bonusu za obecność. |
| 15 | D3 i dwie zwykłe sprzedaże; wcześniejsze są zaliczane | „Wybierz gotowy plon na stragan. Ogród rozwijasz wtedy, kiedy masz ochotę.” | Rzeczywiste płatności; prośby, targ i warsztaty pozostają zamknięte. |
| 16 | D3, zakończenie prowadzenia | „Znasz już swój ogród. Pomoc znajdziesz w ustawieniach. Wróć, kiedy zechcesz.” | Zachowany postęp; przypomnienia tylko w dobrowolnych ustawieniach. |

Nie uzależniamy samouczka od Basi jako animowanego obiektu. Oferta tutorialowa ma istnieć w panelu także bez NPC/animacji, bez terminu wygaśnięcia i bez internetu. Jej cena pochodzi z istniejącego kalkulatora. Zakup, brak odbiorcy, zmieniona wycena, anulowanie czy double-tap nie liczą sprzedaży. Włączenie tej trwałej oferty jest zadaniem przyszłego adaptera T14, nie nową logiką cen w tym module.

## 7. Pomijanie i przypadki brzegowe

| Przypadek | Zachowanie |
|---|---|
| „Pomiń prowadzenie” / wyłącz pomoc | `SetGuidanceDisabled(true)`: ukrywa automatyczne podpowiedzi i traktuje informacyjne powitanie/podsumowania jako pominięte czytanie. Nadal zalicza wyłącznie prawdziwe czynności ogrodu, nie dodaje zakupu i nie omija progów czasu. Powrót do pomocy jest dostępny. |
| Gracz zrobił coś wcześniej | Pierwsza prawdziwa zwykła uprawa/sprzedaż może spełnić lekcje pierwszej pętli. Nie żądamy ponownego zużycia prezentu. Zebrany już kwiat nie musi zostać podlany. |
| „Później” przy rozbudowie | Dostępne tylko po rzeczywistym uruchomieniu opcjonalnego kroku 11. Zapisujemy odłożenie; nie zmieniamy liczby grządek, monet ani nagród. Gracz może kupić później poprzez istniejący system. |
| Brak monet / wydanie wszystkiego na coś innego | Podstawowy siew stokrotki kosztuje według katalogu 0. Samouczek nigdy nie wymaga płatnego gatunku ani rozbudowy. Nie wyświetlamy oferty IAP jako ratunku. |
| Brak nasion | Zwykła stokrotka pozostaje darmową ścieżką zakupu/siewu. Nie przyznajemy drugiego szybkiego prezentu. Jednorazowy przydział wymaga trwałego paragonu. |
| Brak wody / przelanie | Darmowa studnia i istniejące darmowe odsączenie, bez reklamy/Rosy. Jeśli studnia ma cooldown, jeden komunikat o czasie, bez kary i bez drugiego celu. Dokładna jednostka/zużycie to rozbieżność z bazą, opisana w sekcji 9. |
| Sześć grządek zajętych przed krokiem siewu | Zaliczamy wcześniejszy siew z liczników; jeżeli naprawdę potrzebny kolejny cykl, gracz najpierw odbiera gotowy plon lub czeka. Nie czyścimy grządek. |
| Zamknięcie przed transakcją | Brak zatwierdzonego faktu, brak kosztu/nagrody, powrót do tego samego kroku. |
| Zamknięcie po transakcji, w trakcie efektu | Zapisany fakt jest zaliczony po powrocie; efekt nie odpowiada za plon, monety ani postęp. Nie odtwarzamy wypłaty. |
| Tło / uśpienie telefonu | `ObserveTime(utc, 0)` po powrocie; uprawa rozlicza czas swoim istniejącym zegarem. Bez dopisywania aktywnych minut, zbioru i sprzedaży offline. |
| Offline od pierwszego uruchomienia | Lokalny program i konfiguracja; brak konta, backendu i zgód reklamowych na ścieżce. Pogodę zastępuje dotychczasowy fallback; brak sieci nie zatrzymuje samouczka. |
| Powrót po kilku dniach | Stan pozostaje; jeden krok na wywołanie, maks. jedna nowość, aktywny odstęp nadal obowiązuje. Później wykonany D1 nie jest porażką. |
| Cofnięcie zegara | `lastObservedUtcSeconds` nie maleje; ujemny upływ daje 0. Aktywny delta musi być nieujemny i nie większy od upływu UTC. Nie zmieniamy zegara systemowego. |
| Duży skok zegara w przyszłość | Może spełnić próg wieku, ale nie tworzy aktywnych minut, plonów, pieniędzy ani kaskady nowości. To nie mechanizm ochrony zakupów premium. |
| Brak miejsca / uszkodzony zapis | Zachowaj ostatni poprawny plik i kopię, nie resetuj ogrodu ani nie ponawiaj przydziału. UI informuje o braku utrwalenia. Obsługę dysku realizuje istniejący `GardenSaveRepository`; tu jest walidowany DTO, bez IO profilu. |
| Nieznany/future schema lub zmieniona wersja programu | Odrzucamy wczytanie bez mutacji wejściowego DTO. Wymagana jawna migracja i kopia; brak automatycznego „naprawienia” przez nowy profil. |
| Starszy/rozwinięty profil | Nie wywoływać `Create()` tylko dlatego, że nie ma jeszcze pola samouczka. Adapter musi migrować fakty ze znanych danych albo wyłączyć nowe prowadzenie; bez przydziału startowego i przycinania zasobów. |

Powiadomienia: domyślnie `false`, odmowa nie blokuje kroku 16. Dobrowolne ustawienie można odwiedzić po ukończeniu; nie jest nowym systemem ekonomicznym. Zbiór, bazar, wystawa i inne powody korzystają z **jednej istniejącej kolejki**, maks. 2 wysłane dziennie łącznie. Propozycja ciszy 22–09 z D23/T32 pozostaje do testu. Restart nie resetuje budżetu, cofnięta data nie wypłaca nowej puli, zaległe wiadomości nie są wysyłane hurtem. Ten moduł nie wysyła powiadomień ani nie prosi systemu iOS o zgodę; waliduje parametry domyślnej odmowy i limitu. Faktyczna kolejka pozostaje zakresem T32.

## 8. Logika, zapis i przyszła integracja

Pliki: [core](../../../Assets/Scripts/Onboarding/OnboardingMachine.cs), [DTO i JSON](../../../Assets/Scripts/Onboarding/OnboardingData.cs), [walidacja](../../../Assets/Scripts/Onboarding/OnboardingValidation.cs), [testy EditMode](../../../Assets/Tests/EditMode/Onboarding/OnboardingMachineTests.cs), [narzędzie offline](../../../Tools/OnboardingSim/README.md).

`OnboardingMachine.Create(program, config, utc)` tworzy stan nowego prowadzenia i oczekujący przydział startowy. `Advance(utc, foregroundSeconds, facts)` aktywuje jeden kwalifikujący się krok i kończy najwyżej jeden. Bramka dnia, aktywnego czasu i poprzedniej zapowiedzi nie zależy od animacji. `ObserveTime` zapisuje czas bez uruchamiania następnego celu — do pauzy i wznowienia. `DeferOptionalStep` działa wyłącznie dla już aktywnego opcjonalnego celu. `ActiveStep` i `ExportState()` zwracają kopie; caller nie mutuje wnętrza maszyny przez DTO.

`OnboardingFacts` to snapshot **zatwierdzonych** liczników ogrodu: prezentowy i zwykły siew, poprawnie podlane **różne cycleId**, zbiory i sprzedaże. Nie są to kliknięcia przycisków. Licznik sprzedaży odpowiada zatwierdzonej transakcji rzeczywistego plonu, a nie jego wystawieniu. Ponowne podlewanie tego samego cyklu nie zwiększa `ordinaryWatered`. Fakty informacyjne obejmują odczyt powitania/podsumowań i obejrzenie zamkniętego obiektu. Snapshot nie jest drugim źródłem prawdy o walucie. Spójność i deduplikację cykli/operationId zapewnia dotychczasowy właściciel transakcji.

Stan serializowalny przechowuje schema/program/config ID, początek i ostatnie UTC, aktywny czas, kursor i bieżący krok, czas aktywacji, ukończone/odłożone kroki, ostatnią nowość, obejrzane zapowiedzi, dostępne systemy, ustawienie pomocy, odrzucenia wskazówek, oczekujące intencje nagród i potwierdzone identyfikatory. `OnboardingJson` używa BCL `DataContractJsonSerializer`, bez pakietu NuGet. Walidacja odrzuca m.in. dziury w prefiksie kroków, nieznane ID, future schema, ujemny czas, zapowiedź/odblokowanie bez właściwego kroku oraz powieloną nagrodę.

Nagrody mają stałe ID `onboarding:<programId>:start` albo `onboarding:<programId>:<stepId>`. Maszyna wystawia **intencję**, nie zmienia portfela. Adapter stosuje intencję idempotentnie w istniejącym rejestrze paragonów, a potem wywołuje `AcknowledgeReward`. Przerwanie między tymi czynnościami powoduje ponowienie **tego samego** ID. Bez trwałej deduplikacji po stronie ogrodu sam DTO nie gwarantuje atomowości portfela — to obowiązkowy warunek przyszłej integracji.

Przyszły zapis wykorzystuje **jedną obecną kopertę** `UnityGardenSave`: stan samouczka, fakty/cycleId, uprawy, portfel i paragony tej samej rewizji. Nie tworzymy osobnego repozytorium profili. Przy przyjęciu akcji: walidacja → transakcja ogrodu → aktualizacja faktów/prowadzenia i zastosowanie intencji → zapis całej rewizji → prezentacja. Błąd zapisu nie może uruchomić efektu sugerującego trwały odbiór. Zmiana wartości lub struktury programu/config wymaga nowego ID i jawnej migracji, nie edycji starego ID pod zapisanym stanem.

Kupon szybkiej stokrotki należy zużyć w **tej samej transakcji co pierwszy siew** i przypisać do konkretnego cycleId z zapisanym startem i czasem 25 s. Restore nie wywołuje ponownie `Create`, nie zeruje timerów ani nie przyznaje kuponu. W tym zleceniu sprawdzono tę zasadę w modelu oraz trwałość intencji; podłączenie do `GardenCultivationClock` i zapisów telefonu nie zostało wykonane.

`IsSystemAvailable()` jest zgodą prowadzenia na pokazanie funkcji, nie pełnym `CanBuy`. Istniejący katalog nadal sprawdza gotowość systemu, poziom, miejsce, materiały i środki. Adapter ma uzgodnić tę dodatkową bramkę z jednym katalogiem odblokowań. Nie dublować celu Haliny z `NextGoal`: kiedy samouczek ma cel, drugi selektor nie może pokazywać równoległego zadania.

## 9. Sprzeczności i kwestie do odbioru

Poniższych źródeł nie zmieniono. Nowsze jawne decyzje są zapisane jako decyzje, a nierozstrzygnięte warianty jako propozycje. Przed integracją koordynator musi uzgodnić kontrakty; testy nowego modułu nie są zgodą na zmianę starej gry.

| Źródła / temat | Rozbieżność | Skutek dla odbioru |
|---|---|---|
| `NativeGarden.ResetState()` vs decyzje 15.10 11:12/23:14 | Baza nadal zaczyna z obsadzonymi grządkami; wymagane sześć pustych. | Zlecić adapter nowego profilu osobno, bez usuwania chronionych obiektów. |
| Biblia r.3.1 / DTO vs start uszczuplony 09:01 | Obecnie 120 monet; tutaj propozycja 12. | Kacper odbiera konkretny przydział. Nie zmieniono wartości w `UnityGardenSave`. |
| Biblia r.6 / T14 vs odstęp i limit nowych rzeczy | Stary plan pokazuje parę grządek i nowe zlecenie w 3–5 min; tutaj zapowiedź ≥12:30, rozbudowa D2, zlecenia poza D1–D7. | Wymaga akceptacji harmonogramu, bez samowolnego przepisywania T14/T23. |
| Katalog Claude `para-08`, API W2 vs niniejszy scenariusz | `para-08` jest do kupienia od M1/startu; tutaj dopiero po zapowiedzi, D2 i odstępie. | Nowa bramka dotyczy propozycji samouczka. Przed integracją trzeba jawnie uzgodnić katalog i `NextGoal`. |
| W2 r7 `S` / stare `HAYDAY_ZASADY` vs zlecenie i API W2 | Stragan opisany jako L7, choć ma działać od startu. | `S` = stragan tutorialowy; późniejszy targ `X7-11` jest odrębny. Nie poprawiano mapy/katalogów. |
| 01 D28 / biblia r.4/10 / T31 vs ustalenia | Plan nadal zawiera psa w 1.0; aktualne zlecenie: bez psa. | W D1–D3 i danych brak psa; dalszy zakres T31 do koordynacji. |
| 01 decyzja 15.10 11:12 / biblia r.9.1 / WZORCE_INDEX vs 15.10 23:14 | Stary dok ma pięć wejść z Albumem; nowsza decyzja: cztery bez Albumu. | Samouczek nie wymaga Albumu. Tu nie zmieniono doku ani kart UI. |
| Biblia r.11 / koncepcja vs ustalenia 15.10 19:48 | Starsza oferta pakietu startowego D3 i kalendarz serii, odrzucone w ustaleniach. | Brak takich kroków, nagród i pop-upów. |
| Koncepcja §2 propozycja nawozu na koniec D1 | To byłby kolejny nowy system przed spokojnym opanowaniem uprawy. | Tutaj brak nawozu; do odbioru ograniczenia zakresu. |
| Ochrona T02 / biblia r.5 vs pusty start | 36 chronionych kwiatów to techniczny baseline, nie przydział nowego profilu. | Nie kasować źródeł; sposób pustego startu osobno w adapterze. |
| Pole `water`, `NativeGarden.Water`, studnia vs uproszczony model | W bazie podlewanie zwiększa wilgotność o 30, nie odejmuje `state.water`; studnia zapisuje 100 litrów i cooldown 60 s. Model używa umownej 1 jednostki na cykl i darmowego uzupełnienia. | Nie twierdzimy, że sprawdzono produkcyjny bilans wody. Zachowano startowe 24; produkcyjne jednostki i ratunek zweryfikować przy integracji/T24. |
| Starszy `HAYDAY_ZASADY` vs `HAYDAY_POMIARY` | Nowe pomiary korygują progi/czasy i rozróżniają sklep, tablicę oraz katalog od obiektu na mapie. | Korzystamy z konstrukcji pętli, nie przenosimy starych liczb HD. 10 min to nasz parametr, nie wynik pomiaru filmu. |
| 01/02/03 vs dokumenty koordynacji | W checkoutcie plan kończy aktualizacje na 15.10 11:12; zlecenie i ustalenia mają nowsze decyzje. | Zachowano ślad obu źródeł; ten dokument nie udaje aktualizacji całego rejestru decyzji. |

Pytania tak/nie do Kacpra:

1. Czy przyjmujemy propozycję **12 monet, 1 szybkiego nasiona + 5 zwykłych nasion stokrotki i obecnych 24 wody**, bez Rosy, nawozu i gotowych plonów?
2. Czy w pierwszym tygodniu zostają **uprawa, stragan i opcjonalna rozbudowa**, a dzień 3 utrwala pętlę bez otwierania próśb/warsztatu?
3. Czy progi D2/D3 liczymy od **24/48 h wieku ogrodu**, a przerwę między nowościami jako **10 minut aktywnej gry**?
4. Czy pierwszy zakup grządek może nastąpić później niż D2, z jawnym „Później” i bez blokady reszty prowadzenia? W modelu profile 15 i 45 min nie mają jeszcze środków przy pierwszym pokazaniu oferty.

## 10. Nowa walidacja i ograniczenia

Uruchomienie: `bash Tools/OnboardingSim/run-offline.sh`. Szczegółowy opis runnera i lokalnych zależności: [README](../../../Tools/OnboardingSim/README.md). To prawdziwy NUnit uruchamiany przez jawny offline cel `dotnet test`, bez pobierania pakietów i bez procesu Unity. Czysty core kompiluje się jako .NET Standard 2.1, runner jako .NET 8.

Wynik końcowego uruchomienia jest w [WYNIK.md](../../../Tools/OnboardingSim/Results/WYNIK.md), [NUnit XML](../../../Tools/OnboardingSim/Results/nunit-results.xml) i [raporcie symulacji](../../../Tools/OnboardingSim/Results/symulacja-3-dni.md). Testy wspólne obejmują każdy z 17 prefiksów (przed/po 16 krokach), aktywny krok, uszkodzony/future zapis, idempotencję nagród, cofnięty zegar, brak monet, wcześniejsze działania i bramki czasu. Dodatkowe testy offline sprawdzają sześć przebiegów oraz rzeczywiste granice timerów modelu.

Symulator ma trzy profile 15/45/90 min/dzień i dla każdego wariant zerowych monet, zwykłych nasion i wody (kupon pierwszego siewu pozostaje). Używa jednej czynności co 30 s, minimalnego plonu jednej sztuki, jawnych cen wejściowych i modelowego odstępu klienta 120 s. Wzrost trwa po wyjściu, ale ręczny zbiór/sprzedaż tylko w sesji. DTO jest serializowany i odtwarzany między sesjami i po krokach; autorytatywny model ogrodu/paragonów pozostaje w pamięci narzędzia. To test wznowienia prowadzenia, nie fizyczne zabicie iOS ani test niezawodności dysku.

Raport odróżnia zablokowany obiekt, dostępną funkcję, zakup i faktyczne 8 grządek. Mierzy najwyżej jeden cel i jedną zapowiedź/nowy system na wywołanie oraz w przesuwanym oknie 10 aktywnych minut; start ma dwa dostępne systemy bazowe. Raportuje oczekiwanie osobno od niemożliwej ścieżki. Brak blokady w sześciu deterministycznych przebiegach nie zastępuje T24 z popytem, stresem, jakością, limitami straganu i innym stylem gracza.

Nie wykonano integracji z `NativeGarden`, prawdziwą ofertą Basi, `GardenSaveRepository`, katalogiem odblokowań, powiadomieniami i UI, ani testów Unity/urządzenia. Nie zmieniono cen, scen i mapy w celu uzyskania zielonej symulacji. Następny krok po odbiorze parametrów to osobne, uzgodnione podłączenie T13/T14/T15 i test migracji, przerwań oraz kadru na kopii projektu.
