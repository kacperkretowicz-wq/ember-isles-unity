# Mój Ogródek — biblia gry i plan produkcji

Wersja 1.0 • 14.10.2026 • dokument główny. Czytać razem z [rejestrem decyzji](01_DECYZJE_I_AKTUALIZACJE.md), który ma pierwszeństwo przy konflikcie. Plan opiera się na istniejącym Unity, a nie na tworzeniu nowej gry od zera.

## Spis treści

1. Wizja, odbiorczynie i filary
2. Pętla gry oraz reguły wszystkich systemów
3. Ekonomia, rośliny, poziomy i symulacja
4. Postacie, mieszkańcy i zwierzęta bez awatara gracza
5. Ogród, mapa i odblokowywane miejsca
6. Pierwsza sesja, fabuła i prowadzenie
7. Rytm powrotów, pogoda i endgame
8. Biblia obrazu i zasady użycia assetów
9. Interfejs, dotyk i komplet ekranów
10. Zakres treści i definicje wydania
11. Uczciwa monetyzacja
12. Pełna specyfikacja animacji
13. Efekty, światło i reakcje świata
14. Dźwięk, muzyka i haptyka
15. Architektura Unity i narzędzia edytora
16. Dane i port logiki z wersji webowej
17. Zapis, czas, chmura i backend
18. Testy i bramki jakości
19. Wydajność, atlasowanie i urządzenia
20. Buildy, dystrybucja i wydanie
21. Aktualizacje i obsługa po wydaniu
22. Dostępność i polska lokalizacja
23. Pochodzenie zasobów, prywatność i formalności
24. Ryzyka i sposób ich ograniczenia
25. Ludzie, modele, interfejsy i limity
26. Zadania wykonawcze i przekazywanie pracy
27. Harmonogram i zależności
28. Playtesty i pomiary sukcesu
29. Rejestr propozycji Astry
30. Kontrola spójności E7 i otwarte decyzje

Rozdziały 1–4 wynikają z zachowanego spisu D. Nazwy 5–30 zostały odtworzone z pozostałych wymagań, ponieważ plik źródłowy urywa spis przy rozdziale 4. Nie są cytatem z brakującej części.

## 1. Wizja, odbiorczynie i filary

Mój Ogródek to spokojna gra na telefon o pielęgnacji pięknego ogrodu i poznawaniu jego sąsiadów. Graczka sadzi, podlewa, zbiera, sprzedaje i urządza miejsce bez sterowania ludzkim awatarem. Mieszkańcy i przyroda nadają mu życie, a kolejne wizyty przynoszą nowe kwiaty, rozmowy i zakątki bez kar za nieobecność.

Sześć filarów: czytelne działanie dotykiem; rośliny jako centrum obrazu; pełne czynności mieszkańców; troska zamiast presji; stopniowe odkrywanie; wykorzystywanie istniejącej dobrej pracy. Gra nie jest RTS-em, grą zręcznościową z joystickiem, kopią ekonomii idle, farmą przerywnikowych reklam ani projektem generowania nowych grafik dla samej generacji.

Główne odbiorczynie mają 30–65+ lat, różne doświadczenie z telefonem i różną sprawność dłoni. Potrzebują krótkich czytelnych komunikatów, przycisków dających pewność, możliwości przerwania w dowolnej chwili i zabawy bez wyścigu. Nie zakładamy, że każda osoba chce minimum bodźców: ma być też widoczna radość z kwiatu, remontu i spotkania.

| Inspiracja wskazana przez właściciela | Co przyjmujemy jako kierunek projektu | Własna realizacja |
|---|---|---|
| Cats & Soup | Rytm małych prac, przygotowanie/kontakt/powrót, żywa scena | Basia układa bukiet; Zdzisław śledzi motyla; brak dochodu za samo patrzenie |
| Cozy Grove | Ciepło spotkań i stopniowe odkrywanie historii | Listy Haliny, Kronika i miejscowe wspomnienia |
| Hay Day | Czytelne przejście od plonu do towaru | Nasiona → plon → bukiet/przetwór → stragan |
| Township | Satysfakcja z odsłonięcia nowego miejsca | Remont małej lokacji po spełnieniu warunków, bez budowy wielkiego miasta |

To interpretacja kierunku, nie audyt bieżących wersji tych gier. Ich grafik, dźwięków i postaci nie kopiujemy.

## 2. Pętla gry oraz reguły wszystkich systemów

### 2.1 Jedna akcja i jeden właściciel stanu

Dotyk → sprawdzenie reguł → atomowa zmiana stanu → zapis → zdarzenie prezentacji → animacja/VFX/dźwięk. Operacja ma identyfikator, cel i wersję cyklu uprawy. Ponowne przyjęcie tego samego identyfikatora nie pobiera nasion, nie wypłaca monet i nie zbiera ponownie. Animacja nie jest właścicielem pieniędzy ani warunkiem wykonania podlewania. `NativeGarden` pozostaje istniejącym punktem integracji; wydzielamy małe reguły, gdy wymaga tego test, bez drugiego obiektu „GameManager”.

Akcja ogrodu jest niezależna od ruchu postaci. UI mówi „Podlewasz rabatkę”. NPC mogą zareagować po zakończonej pracy; nie chodzą do wskazanych rabat jako zastępczy awatar. Brak NPC, ścieżki lub animacji nie zmienia wyniku transakcji. Poprzednią integrację sterowania usuwa techniczna karta T04.

### 2.2 Reguły domen

| System i cel | Reguła, stan i liczby | Integracja / źródło |
|---|---|---|
| Sadzenie | Pusta rabata + dostępny gatunek + nasiono + zgodne miejsce. Zdejmij 1 nasiono, utwórz cycleId i stan seed; kolor losuj raz, zapisz wynik | `GardenSeedShop`, `GardenSpeciesCatalog`, `plants.js`, `content.js` |
| Wzrost | UTC, krok źródłowy 5000 ms; wilgotność i pogoda wpływają na tempo i stres; 5 faz wzrostu oraz grafika weak. Nie losować ponownie po reload | `GardenCultivationClock/Rules`, `plants.js` |
| Woda | Dawka +30 punktów wilgotności, sufit 100. Istniejące reguły zużycia, studni i deszczu przejąć z `water.js`. Nie podlewać niedostępnej rabaty; przelanie prowadzi do darmowego odsączenia | `NativeGarden.WaterSelected`, `water.js`, `care.js` |
| Jakość | weak/plain/fine/grand, mnożniki ceny 0,6/1/1,3/1,7. Plony przechowywać w partiach jakości, a nie jednej liczbie bez pochodzenia | `GardenCropInventory`, `content.js`, `quality` w regułach uprawy |
| Stres i ratunek | Przekroczenie zakresu wilgotności i progu stresu uruchamia ostrzeżenie; po długim stresie stan Uśpiona, nigdy bezpowrotny zgon. Darmowa droga ratunku zawsze dostępna | `care.js`, `plants.js`; audyt starych etykiet dead |
| Podłoża i nawozy | Walidować soilReq; nawóz zmienia parametry jednej wskazanej uprawy, bez nieograniczonego mnożenia. Dane z `SOILS/FERTILIZERS`; zużycie tylko po poprawnej transakcji | `soils.js`; rozszerzenie istniejących PlantRule i zapisów |
| Hybrydy | Dopuszczona para, warunki i zapis wyniku z seedem. Wydatek i próba jeden raz; po porażce czytelne wyjaśnienie, bez płatnej losowości | `hybridization.js`, Zielnik, zapylacze |
| Zbiór | Tylko ready i aktywny cycleId. Utwórz partię z ilością, jakością i czasem; aktualizuj Mądrość i zadania raz; reset zgodny z crop/perennial | `GardenCropInventory`, `GardenProgressionRules` |
| Rabaty | Start 6, kupowanie po 2, v1 maksimum 24 gruntowe. Cena kolejnej pary 40+40k, k=(liczba−6)/2 | `GardenExpansion`, `content.js`; D09 opisuje różnicę z land.js |
| Parcele i dom | 4 parcele; zakupy kolejno 900/2600/5500 + materiały. Dom 4 poziomy: koszty i prestiż z tabel w r.3 | `land.js`, `house.js`, `renovation.js` |
| Szklarnia | 4→6→8 odrębnych slotów; gatunki szklarniowe nie trafiają do zwykłych rabat. Klimat i soilReq walidowane przed zakupem | `greenhouse.js`, `climate.js` |
| Stragan | Sprzedaż przez panel, jawna partia/ilość/cena. Zlecenie klienta konsumuje plony i płaci jeden raz; 10 typów klientów opisanych w źródle | `stall.js`, `market.js`, `GardenCropInventory` |
| Targ i bazar | Cena = baza × jakość × sezon × popyt, zaokrąglenie w jednym miejscu według JS. Popyt ma półokres 12 h; niedzielny bazar wzmacnia popyt 20–30% według źródła | `market.js`, `bazaar.js`; nie mnożyć jakości drugi raz |
| Wystawa i festyn | Co 7 dni od założenia ogrodu; co 4. wydarzenie sezonowe. Wagi jury 35/25/20/10/10 sumują się do 100. Jedno zgłoszenie ma trwały ID i jednokrotne odebranie | `exhibitions.js`, `festyn.js` |
| Sąsiedzi i dostawy | Widoczne wymagania, częściowy postęp, kompletna atomowa wymiana; brak ukrytej kary za odmowę. Rozszerzyć istniejące zamówienia o łańcuchy | `GardenNeighborOrders`, `orders.js`, `neighborChains.js` |
| Mądrość | 100 poziomów; progi z danych, nie interpolowane. Jednorazowe gratyfikacje, brak wypłaty historycznych poziomów drugi raz | `GardenProgressionRules`, `GardenProgressionSourceData` |
| Pogoda | Najpierw cache regionu, limit oczekiwania 2500 ms; potem deterministyczny klimat zastępczy. Osobny dampener aktywuje najwyżej 1 kryzys/72 h (zał.) | `weatherEngine.js`, `forecast.js`, `crises.js`, r.7 |
| Zwierzęta | Obecność/obserwacja, karmienie jawne, animacje po wydarzeniu. Nie wprowadzać automatycznej sprzedaży jaj/miodu podczas nieobecności | `animals.js`, `apiary.js`, `pollinators.js` |
| Kuchnia/piwniczka | Receptura zużywa wskazane partie, start procesu zapisany; zakończenie tworzy gotowy do odbioru produkt, nie monety | `kitchen.js`, `cellar.js` |
| Warsztat | Podgląd brakujących składników, atomowe zużycie; wynik jako przedmiot do urządzenia, nie samoczynne stawianie obiektu | `GardenWorkshopView`, źródłowe dane receptur |
| Staw/las/wyprawy | Staw: dobrowolna minigra. Las: dotykanie punktów zbioru i wybór trasy; brak chodu awatara. Wyprawa: realny czas, odbiór ręczny, bez blokowania ogrodu | `places.js`, `walk.js`, `tripTicket.js`; łowienie jest propozycją właściciela |
| Album/Kronika/Dziennik | Album = odkryte gatunki i wspomnienia; Kronika = historia; Dziennik = 30 kartek postępu. Każdy unlock ma ID, nie zależy od otwarcia okna | `album.js`, `journal.js`, `GardenChronicle`, `GardenJournalView` |
| Urządź | Wybór, podgląd, walidacja kolizji, zatwierdź/anuluj. Anulowanie nie pobiera materiałów; jeden krok cofnięcia (zał.) | `decorCollections.js`, `house.js`, r.9 |
| Garderoba | Ekran i assety garderoby gracza usunięte. Kosmetyczne stroje rzeczywistych mieszkańców dopiero po premierze | D02/D20; bez aktywnego rigu awatara |
| Cele i powiadomienia | 3 cele dnia, 12 kamieni milowych docelowo. Powiadomienia opt-in, maks. 2 dziennie łącznie, cisza 22–9 (zał.), bez utraty serii za przerwę | `quests.js`, `goals.js`, `reminders.js`; D23 |
| Offline/urlop | Upływa czas wzrostu i rozpoczętych procesów, ale nie następuje zbiór ani sprzedaż. Tryb urlopowy zatrzymuje nowe kryzysy, nie daje premii | r.17; źródłowy limit catch-up 72 h |

### 2.3 Dodatki do pętli

**P02A [PROPOZYCJA ASTRY] Koszyk działań, koszt M.** Po 7. rabacie przytrzymanie narzędzia przez 350 ms (zał.) włącza malowanie działań. Jedna rabata dostaje najwyżej jedno zlecenie na gest, maksymalnie 24; przed zatwierdzeniem pokazujemy liczbę i koszt. Powód: mniej powtarzanego dotyku. Przykład: graczka obejmuje 8 suchych rabat, widzi „Podlej 8”, zatwierdza raz. Assety: istniejąca konewka, obrys wyboru; animacja: fala wody 80 ms odstępu (zał.). Test: duplikaty/wyjście palca/UI/niedostępna woda nie tworzą dodatkowej nagrody.

**P02B [PROPOZYCJA ASTRY] Bezpieczne przerwanie, koszt S.** Czynność zawsze kończy transakcję przed efektem; zamknięcie aplikacji w dowolnej z 6 kontrolnych chwil (zał.) daje ten sam stan po powrocie. Przykład: telefon dzwoni podczas lotu plonu, plon nadal jest w koszyku. Assety: istniejący kosz i toast; animacja trwa do 500 ms (zał.) i może zostać pominięta. Cel: niezawodność przy codziennym użyciu telefonu.

### 2.4 Sześć minigier i rebusy

To docelowy bank minigier po premierze; 1.0 zawiera łowienie T45. Nazwy oraz ID poniżej pochodzą z `minigames.js`, wyeksportowanego do JSON. Źródło opisuje aktywności i nalicza nagrody na podstawie przekazanego wyniku; samo istnienie tej funkcji nie oznacza gotowej, odpornej na duplikaty minigry w Unity. Wszystkie aktywności są dobrowolne i nie zastępują pielęgnacji ogrodu.

| ID / nazwa | Docelowy przebieg dotyku | Warunek końca i dostępność | Gotowe zasoby i ruch |
|---|---|---|---|
| `dew_catcher` — Łapanie Porannej Rosy | Przesuwaj miseczkę albo dotykaj podświetlonego liścia; czysta kropla spada po łuku | [PROPOZYCJA ASTRY, M] 10 kropli, bez utraty za nietrafienie; opcja zatrzymania spadania (zał.) | Kropla bez twarzy, miska/wiadro, liść; sprężyste ugięcie liścia i plusk, nie animacja twarzy |
| `pruning_master` — Precyzyjny Sekator | Dotknij oznaczonego suchego pędu; duży przycisk „Przytnij” jako alternatywa | [PROPOZYCJA ASTRY, M] 5 pędów, brak obowiązkowego timingu i szkody po pomyłce (zał.) | Sekator, roślina, odcięty fragment; domknięcie ostrzy i opad fragmentu |
| `pollination_flight` — Pszczeli Lot i Zapylanie | Wybierz kolejny kwiat dotykiem; pszczoła sama wykonuje lot dekoracyjny. Nie steruj jej ruchem ani postacią | [PROPOZYCJA ASTRY, M] 5 połączeń, opcja podświetlenia następnego kwiatu, bez zegara (zał.) | Pszczoła, pyłek, istniejące kwiaty; lot, zawis i lądowanie |
| `pantry_sorting` — Spiżarnia Ogrodowa | Przenieś słoik na pasującą półkę lub wybierz słoik i miejsce dwoma dotknięciami | [PROPOZYCJA ASTRY, M] 6 słoików; błędne miejsce oddaje przedmiot do koszyka (zał.) | Słoiki, półka, woreczki; krótki osiad i drewniany akcent |
| `snail_patrol` — Przegoń Ślimaki | Przenieś ślimaka z liścia na bezpieczną trawę albo użyj dwóch dotknięć | [PROPOZYCJA ASTRY, M] 5 ślimaków; bez przemocy, straty roślin i licznika porażek (zał.) | Ślimak, sałata, trawa; powolny ruch i schowanie czułków |
| `fortune_wheel` — Koło Szczęścia Ogrodniczki | Jeden duży przycisk uruchamia obrót po trwałym zapisaniu wyniku; pominięcie animacji nie zmienia nagrody | Reguły i jawne szanse z r.11; darmowy obrót i opcjonalny reklamowy, nigdy zakup obrotu | Rama, koło i istniejące ikony monet/nasion/materiałów/Rosy; wygaszający obrót, bez buziek kropli |

[PROPOZYCJA ASTRY, M] Pierwsze pięć minigier może przyznać po 10 monet i 2 punkty Mądrości raz dziennie za ukończenie (zał., do symulacji T24 i strojenia T31); dalsze próby pozostają dostępne bez waluty i bez kosztu. Dzienny identyfikator nagrody obejmuje ID minigry, datę ogrodu i profil. Nie importować bez kontroli źródłowego naliczania nagród przy każdym wywołaniu `playMinigame(score)`. Rekord zapisujemy jako pamiątkę, nie warunek fabuły. To świadome odejście od źródłowego wynagradzania każdego wyniku, ograniczające nieskończone pompowanie monet. Różnice mają osobne testy; do końca tych prac wypłaty minigier pozostają wyłączone.

Rebusy korzystają z istniejących ilustracji i polskich tekstów `riddles.js`: odsłoń zagadkę → wybierz odpowiedź → otrzymaj wyjaśnienie. Nieudana odpowiedź pozwala próbować dalej; podpowiedź nie wymaga reklamy. W T31 odczytać rzeczywistą liczbę wpisów i przypisać stabilne ID, nie generować katalogu drugi raz. Nagrody źródłowe wymagają tego samego audytu jednorazowego odbioru. Odbiór całego zestawu: osoba rozumie zadanie bez dźwięku, przerwanie nie gubi postępu, a brak awatara nie blokuje żadnej aktywności.

## 3. Ekonomia, rośliny, poziomy i symulacja

### 3.1 Kanon i waluty

Monety służą zwykłym nasionom, remontom, wyposażeniu i wpisowemu. Krople Rosy służą mitycznym nasionom oraz późniejszym jawnym produktom premium; nie są wodą. Woda jest zasobem pielęgnacji ze studni/deszczu. Mądrość jest sumą punktów postępu, nie walutą do wydawania. W C# nowy profil inicjalizuje 120 monet i 24 wody; pierwsza sesja wymaga weryfikacji pełnego flow względem źródła.

Rejestr przepływów ma pola `operationId`, `reason`, `coinsDelta`, `dewDelta`, `itemDelta`, `sourceCycleId`. Żaden system prezentacji nie dodaje zasobów. Cena wyświetlana i pobierana jest liczona tym samym kalkulatorem. Napiwki, bonus sezonowy i jakość mają osobne składniki rozliczenia, aby nie mnożyć ich dwa razy.

### 3.2 Pełny katalog reguł

Źródło zawiera **66**, nie 64 rekordy. Poniższa tabela zachowuje wszystkie. Cena plonu jest ceną jednostki przy jakości plain, przed premiami. `G` = wymagana szklarnia; `R` = koszt Rosy zamiast monet. Poziom i liczba zbiorów to odrębne źródłowe warunki — nie wolno zamienić ich mechanicznie w AND. Pełne warunki i metadane w [CSV](dane/rosliny.csv) i [JSON](dane/katalog-zrodlowy.json). Pole `sun` to ekspozycja, nie pełny model preferowanej pogody; brak przypisania sezonu nie jest błędem.

<!-- GENERATED:PLANTS:START -->
Tabela A — pełne koszty, plon i warunki dostępu. „M” oznacza poziom Mądrości. Kolumna dostępu zapisuje dwa pola źródłowe; ich interpretacja należy do reguły odblokowania, nie do parsera tabeli.

| Gatunek / ID | Rzadkość | Nasiono | Wzrost (min) | Plon (szt.) | Cena 1 szt. | Dostęp |
| --- | --- | --- | --- | --- | --- | --- |
| Stokrotka (`daisy`) | pospolita | 0 monet | 15 | 1–2 | 2 | M1 / 0 zbiorów |
| Rzodkiewka (`radish`) | pospolita | 4 monet | 12 | 3–5 | 2 | M1 / 0 zbiorów |
| Sałata (`lettuce`) | pospolita | 6 monet | 30 | 2–3 | 6 | M1 / 8 zbiorów |
| Bratek (`pansy`) | pospolita | 10 monet | 90 | 3–6 | 4 | M1 / 20 zbiorów |
| Marchew (`carrot`) | pospolita | 10 monet | 150 | 4–6 | 4 | M1 / 28 zbiorów |
| Słonecznik (`sunflower`) | pospolita | 18 monet | 240 | 1–2 | 22 | M1 / 60 zbiorów |
| Ogórek Gruntowy (`cucumber`) | pospolita | 8 monet | 25 | 3–6 | 4 | M1 / 5 zbiorów |
| Aksamitka (`marigold`) | pospolita | 6 monet | 36 | 2–4 | 4 | M1 / 10 zbiorów |
| Rumianek (`chamomile`) | pospolita | 5 monet | 30 | 3–5 | 3 | M1 / 15 zbiorów |
| Mięta Pieprzowa (`mint`) | pospolita | 12 monet | 60 | 3–6 | 5 | M3 / 20 zbiorów |
| Szczypiorek (`chives`) | pospolita | 7 monet | 18 | 3–6 | 3 | M1 / 4 zbiorów |
| Bazylia Wołowa (`basil`) | pospolita | 9 monet | 26 | 2–5 | 5 | M2 / 7 zbiorów |
| Tulipan (`tulip`) | rzadka | 8 monet | 30 | 2–4 | 5 | M1 / 3 zbiorów |
| Żonkil (`daffodil`) | rzadka | 12 monet | 120 | 3–5 | 6 | M1 / 13 zbiorów |
| Truskawka (`strawberry`) | rzadka | 16 monet | 180 | 4–7 | 5 | M1 / 45 zbiorów |
| Pomidor (`tomato`) | rzadka | 24 monet | 360 | 4–8 | 7 | M1 / 80 zbiorów |
| Lawenda (`lavender`) | rzadka | 30 monet | 480 | 3–5 | 12 | M1 / 105 zbiorów |
| Poziomka (`wildstrawberry`) | rzadka | 28 monet | 600 | 5–9 | 8 | M1 / 140 zbiorów |
| Róża Angielska (`rose`) | rzadka | 35 monet | 300 | 2–4 | 16 | M1 / 50 zbiorów |
| Hortensja Bukietowa (`hydrangea`) | rzadka | 40 monet | 360 | 2–3 | 18 | M1 / 65 zbiorów |
| Dynia Olbrzymia (`pumpkin`) | rzadka | 32 monet | 420 | 1–2 | 35 | M1 / 75 zbiorów |
| Borówka Amerykańska (`blueberry`) | rzadka | 45 monet | 480 | 4–8 | 10 | M1 / 95 zbiorów |
| Piwonia Chińska (`peony`) | rzadka | 38 monet | 340 | 2–4 | 15 | M1 / 85 zbiorów |
| Irys Syberyjski (`iris`) | rzadka | 30 monet | 260 | 3–5 | 9 | M1 / 70 zbiorów |
| Malina Polana (`raspberry`) | rzadka | 34 monet | 400 | 5–9 | 7 | M1 / 90 zbiorów |
| Szałwia Lekarska (`sage`) | rzadka | 28 monet | 320 | 3–5 | 11 | M10 / 100 zbiorów |
| Koper Ogrodowy (`dill`) | rzadka | 14 monet | 65 | 3–5 | 6 | M3 / 23 zbiorów |
| Cynia Wytworna (`zinnia`) | rzadka | 18 monet | 110 | 2–4 | 8 | M4 / 36 zbiorów |
| Dalia Kaktusowa (`dahlia`) | rzadka | 26 monet | 180 | 2–5 | 12 | M5 / 48 zbiorów |
| Dzika Róża (`wild_rose`) | rzadka | 20 monet | 180 | 3–5 | 14 | M1 / 35 zbiorów |
| Dzwonek Karpacki (`bellflower`) | rzadka | 22 monet | 130 | 3–6 | 9 | M6 / 52 zbiorów |
| Porzeczka Czerwona (`redcurrant`) | rzadka | 42 monet | 300 | 4–8 | 12 | M7 / 68 zbiorów |
| Goździk Ogrodowy (`carnation`) | rzadka | 28 monet | 200 | 3–5 | 14 | M8 / 75 zbiorów |
| Agrest Cukrowy (`gooseberry`) | rzadka | 46 monet | 340 | 4–7 | 15 | M9 / 82 zbiorów |
| Storczyk Falenopsis (`orchid`) | egzotyczna | 60 monet | 600 | 2–3 | 30 | M1 / 115 zbiorów |
| Wanilia Pnąca (`vanilla`) | egzotyczna | 75 monet | 720 | 1–3 | 45 | M1 / 130 zbiorów |
| Cytryna Karłowa (`lemon`) | egzotyczna | 85 monet | 840 | 3–5 | 28 | M1 / 145 zbiorów |
| Strelicja Królewska (`bird_of_paradise`) | egzotyczna | 95 monet | 960 | 1–2 | 65 | M1 / 160 zbiorów |
| Królowa Nocy (`night_cactus`) | egzotyczna | 110 monet | 1440 | 1–1 | 120 | M1 / 175 zbiorów |
| Hibiskus Różany (`hibiscus`) | egzotyczna | 65 monet | 540 | 2–4 | 24 | M1 / 125 zbiorów |
| Passiflora (`passionfruit`) | egzotyczna | 70 monet | 660 | 3–5 | 22 | M1 / 135 zbiorów |
| Fikus Bonsai (`bonsai_ficus`) | egzotyczna | 120 monet | 1200 | 1–2 | 80 | M1 / 190 zbiorów |
| Kawowiec Arabski (`coffee`) | egzotyczna | 90 monet | 900 | 4–7 | 20 | M1 / 155 zbiorów |
| Muchołówka (`carnivorous_plant`) | egzotyczna | 80 monet | 780 | 2–3 | 38 | M12 / 170 zbiorów |
| Awokado Karłowe (`avocado`) | egzotyczna | 95 monet | 960 | 2–4 | 45 | M11 / 160 zbiorów |
| Imbir Lekarski (`ginger`) | egzotyczna | 75 monet | 720 | 3–5 | 28 | M10 / 145 zbiorów |
| Bambus Szczęścia (`lucky_bamboo`) | egzotyczna | 85 monet | 840 | 2–4 | 35 | M12 / 165 zbiorów |
| Eukaliptus Niebieski (`eucalyptus`) | egzotyczna | 110 monet | 1080 | 3–5 | 42 | M13 / 175 zbiorów |
| Figa Pospolita (`fig`) | egzotyczna | 130 monet | 1150 | 2–5 | 55 | M14 / 185 zbiorów |
| Aloes Drzewiasty (`aloe`) | egzotyczna | 70 monet | 660 | 2–4 | 30 | M10 / 150 zbiorów |
| Róża Damasceńska (`damask_rose`) | mityczna | 3 R | 1440 | 2–3 | 150 | M1 / 210 zbiorów |
| Paproć Księżycowa (`moon_fern`) | mityczna | 4 R | 1800 | 1–2 | 200 | M1 / 230 zbiorów |
| Błękitna Magnolia (`blue_magnolia`) | mityczna | 5 R | 2160 | 1–2 | 260 | M1 / 250 zbiorów |
| Złote Jabłko (`golden_apple`) | mityczna | 7 R | 2880 | 1–1 | 450 | M1 / 280 zbiorów |
| Kryształowy Lotos (`crystal_lotus`) | mityczna | 6 R | 2400 | 1–2 | 320 | M1 / 270 zbiorów |
| Gwiezdny Jaśmin (`star_jasmine`) | mityczna | 5 R | 1920 | 3–6 | 70 | M1 / 240 zbiorów |
| Kwiat Feniksa (`phoenix_blossom`) | mityczna | 8 R | 3600 | 1–1 | 600 | M25 / 300 zbiorów |
| Złota Lilia Wodna (`golden_waterlily`) | mityczna | 6 R | 2600 | 1–2 | 380 | M18 / 275 zbiorów |
| Drzewo Życia Bonsai (`tree_of_life`) | mityczna | 8 R | 3200 | 1–1 | 520 | M20 / 290 zbiorów |
| Szkarłatny Amarylis (`scarlet_amaryllis`) | mityczna | 5 R | 2200 | 1–2 | 290 | M17 / 260 zbiorów |
| Róża Słoneczna (`sun_rose`) | mityczna | 3 R | 300 | 2–4 | 500 | M99 / 9999 zbiorów; fabuła |
| Kropla Bursztynu (`amber_drop`) | mityczna | 4 R | 1500 | 1–2 | 210 | M15 / 100 zbiorów |
| Szafir Północy (`sapphire_iris`) | mityczna | 4 R | 1700 | 1–2 | 240 | M16 / 120 zbiorów |
| Rajska Orchidea Królewska (`grandma_orchid`) | mityczna | 5 R | 2000 | 1–2 | 280 | M17 / 140 zbiorów |
| Srebrzysty Szarotnik (`silver_edelweiss`) | mityczna | 6 R | 2100 | 1–2 | 300 | M18 / 160 zbiorów |
| Ognisty Krokus (`fire_crocus`) | mityczna | 7 R | 2500 | 2–4 | 180 | M19 / 180 zbiorów |

Tabela B — pełne parametry pielęgnacji. `dryRate`, `tolerance` i `window` pozostają surowymi wartościami kontraktu źródłowego; nie należy dopisywać im jednostki bez sprawdzenia sposobu użycia w `plants.js`. „—” oznacza brak przypisania, a nie odporność na każdą pogodę. Identyfikatory podłoży i szkodników zachowano bez tłumaczenia, aby umożliwić dokładne porównanie.

| ID | Ekspozycja | Wilgotność | dryRate | tolerance | window | Podłoże | Miejsce | Szkodniki | climateReq | Sezon |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| daisy | dowolna | 25–75 | 6 | 24 | 24 | standard | grunt | — | — | Wiosna |
| radish | dowolna | 35–80 | 8 | 20 | 24 | standard | grunt | snails | — | Wiosna |
| lettuce | półcień | 45–85 | 9 | 14 | 18 | standard | grunt | snails | — | Wiosna |
| pansy | półcień | 35–75 | 7 | 22 | 24 | standard | grunt | — | — | Wiosna |
| carrot | dowolna | 35–75 | 7 | 22 | 24 | standard | grunt | aphids | — | Jesień |
| sunflower | słońce | 30–65 | 10 | 14 | 18 | standard | grunt | aphids | — | Lato |
| cucumber | słońce | 40–80 | 8 | 18 | 20 | standard | grunt | aphids | — | Lato |
| marigold | słońce | 25–70 | 6 | 22 | 24 | standard | grunt | — | — | — |
| chamomile | słońce | 20–65 | 5 | 24 | 24 | standard | grunt | — | — | Wiosna |
| mint | półcień | 40–85 | 7 | 24 | 24 | standard | grunt | — | — | — |
| chives | dowolna | 35–75 | 7 | 22 | 24 | standard | grunt | aphids | — | Wiosna |
| basil | słońce | 30–70 | 8 | 18 | 20 | standard | grunt | — | — | Lato |
| tulip | słońce | 30–70 | 7 | 16 | 18 | standard | grunt | aphids | — | Wiosna |
| daffodil | słońce | 30–70 | 6 | 24 | 24 | standard | grunt | — | — | Wiosna |
| strawberry | słońce | 40–80 | 9 | 14 | 18 | standard | grunt | snails | — | Lato |
| tomato | słońce | 45–75 | 10 | 8 | 12 | standard | grunt | aphids | — | Lato |
| lavender | słońce | 15–50 | 4 | 10 | 12 | lime_sandy | grunt | — | — | Lato |
| wildstrawberry | półcień | 40–80 | 6 | 18 | 24 | peat_acidic | grunt | snails | — | — |
| rose | słońce | 30–70 | 7 | 14 | 16 | standard | grunt | aphids | — | Lato |
| hydrangea | półcień | 45–85 | 9 | 12 | 16 | peat_acidic | grunt | snails | — | Lato |
| pumpkin | słońce | 40–80 | 10 | 16 | 18 | standard | grunt | snails | — | Jesień |
| blueberry | słońce | 40–75 | 6 | 12 | 14 | peat_acidic | grunt | — | — | Jesień |
| peony | słońce | 30–70 | 7 | 16 | 18 | standard | grunt | aphids | — | Jesień |
| iris | półcień | 45–85 | 8 | 20 | 22 | standard | grunt | — | — | — |
| raspberry | słońce | 35–75 | 7 | 16 | 18 | standard | grunt | aphids | — | Lato |
| sage | słońce | 20–55 | 5 | 20 | 20 | lime_sandy | grunt | — | — | Jesień |
| dill | słońce | 30–70 | 7 | 20 | 22 | standard | grunt | — | — | Jesień |
| zinnia | słońce | 25–65 | 8 | 22 | 24 | standard | grunt | — | — | Lato |
| dahlia | słońce | 35–75 | 8 | 16 | 18 | standard | grunt | — | — | Jesień |
| wild_rose | słońce | 30–70 | 6 | 22 | 24 | standard | grunt | — | — | — |
| bellflower | półcień | 30–70 | 6 | 22 | 24 | standard | grunt | — | — | Jesień |
| redcurrant | półcień | 35–75 | 6 | 20 | 22 | standard | grunt | aphids | — | Jesień |
| carnation | słońce | 25–65 | 6 | 22 | 24 | standard | grunt | — | — | Lato |
| gooseberry | słońce | 35–70 | 6 | 20 | 22 | standard | grunt | — | — | Jesień |
| orchid | półcień | 30–60 | 5 | 10 | 12 | pine_bark | G | aphids | — | Zima |
| vanilla | półcień | 40–70 | 6 | 8 | 10 | pine_bark | G | — | — | — |
| lemon | słońce | 35–65 | 7 | 12 | 14 | standard | G | aphids | — | — |
| bird_of_paradise | słońce | 40–75 | 8 | 10 | 12 | standard | G | — | — | — |
| night_cactus | słońce | 15–45 | 3 | 14 | 8 | lime_sandy | G | — | — | Zima |
| hibiscus | słońce | 35–75 | 8 | 14 | 16 | standard | G | aphids | — | Zima |
| passionfruit | słońce | 40–75 | 7 | 14 | 16 | standard | G | — | — | — |
| bonsai_ficus | półcień | 25–55 | 4 | 18 | 20 | standard | G | — | — | — |
| coffee | półcień | 35–65 | 6 | 14 | 16 | peat_acidic | G | — | — | Zima |
| carnivorous_plant | słońce | 50–90 | 6 | 10 | 12 | peat_acidic | G | — | — | Zima |
| avocado | słońce | 30–65 | 5 | 14 | 16 | standard | G | — | — | Zima |
| ginger | półcień | 45–80 | 6 | 16 | 18 | peat_acidic | G | — | — | Zima |
| lucky_bamboo | półcień | 50–90 | 5 | 22 | 24 | standard | G | — | — | Zima |
| eucalyptus | słońce | 20–55 | 5 | 18 | 20 | standard | G | — | — | Zima |
| fig | słońce | 25–60 | 5 | 16 | 18 | standard | G | — | — | — |
| aloe | słońce | 15–50 | 4 | 26 | 28 | lime_sandy | G | — | — | Zima |
| damask_rose | słońce | 30–65 | 6 | 10 | 12 | standard | grunt | — | — | — |
| moon_fern | półcień | 50–85 | 5 | 12 | 14 | peat_acidic | grunt | — | — | — |
| blue_magnolia | słońce | 35–70 | 6 | 10 | 12 | lime_sandy | grunt | — | — | — |
| golden_apple | słońce | 35–65 | 5 | 14 | 16 | standard | grunt | — | — | — |
| crystal_lotus | słońce | 60–95 | 8 | 8 | 10 | standard | grunt | — | — | — |
| star_jasmine | półcień | 30–65 | 5 | 14 | 16 | standard | grunt | — | — | — |
| phoenix_blossom | słońce | 10–40 | 3 | 20 | 20 | lime_sandy | grunt | — | — | — |
| golden_waterlily | słońce | 65–95 | 7 | 10 | 12 | standard | grunt | — | — | — |
| tree_of_life | półcień | 30–60 | 4 | 16 | 18 | pine_bark | grunt | — | — | — |
| scarlet_amaryllis | słońce | 30–65 | 6 | 12 | 14 | standard | grunt | — | — | Zima |
| sun_rose | słońce | 35–75 | 6 | 24 | 24 | standard | grunt | — | — | — |
| amber_drop | słońce | 30–65 | 5 | 15 | 18 | standard | grunt | — | — | — |
| sapphire_iris | półcień | 45–80 | 6 | 14 | 16 | peat_acidic | grunt | — | — | — |
| grandma_orchid | półcień | 35–70 | 5 | 12 | 14 | standard | G | — | — | — |
| silver_edelweiss | słońce | 15–45 | 4 | 22 | 24 | lime_sandy | grunt | — | — | — |
| fire_crocus | słońce | 25–60 | 6 | 16 | 18 | standard | grunt | — | — | — |
<!-- GENERATED:PLANTS:END -->

Wrażliwości każdego gatunku wyznaczają zakres wilgotności, `dryRate`, `tolerance`, `window`, `pestRisk`, `soilReq` i `climateReq`. Nie dopisujemy rzekomo źródłowej ulubionej temperatury dla roślin bez takiego pola. Port musi przenieść pola z JSON, a nie przepisać tabelę opisową do kodu ręcznie.

### 3.3 Koszty i poziomy

| Liczba rabat po zakupie | Koszt pary | Łączny koszt od 6 |
|---:|---:|---:|
| 8 | 40 | 40 |
| 10 | 80 | 120 |
| 12 | 120 | 240 |
| 14 | 160 | 400 |
| 16 | 200 | 600 |
| 18 | 240 | 840 |
| 20 | 280 | 1120 |
| 22 | 320 | 1440 |
| 24 | 360 | 1800 |

To zakup **pary**, nie pojedynczej rabaty. Parcele nie kupują automatycznie dodatkowych 16 pól w wersji v1 (D09).

<!-- GENERATED:BUILDINGS:START -->
Parcele — dane zakupu. Pojemności gruntu i sadu poniżej opisują źródło JS; 1.0 stosuje limit 24 gruntowych; docelowe 40 (24 + 8 + 8) należy do rozbudowy po premierze, według D09.

| Poziom | Nazwa | Monety | Mądrość | Materiały | Grunt w JS | Miejsca sadu w JS |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Przytulna działka | 0 | 1 | — | 24 | 12 |
| 2 | Łąka sąsiadki | 900 | 8 | 3 × deski, 2 × kamienie, 1 × lina | 8 | 2 |
| 3 | Pole przy strumieniu | 2600 | 13 | 5 × deski, 4 × kamienie, 2 × lina | 8 | 2 |
| 4 | Zagajnik za domem | 5500 | 19 | 8 × deski, 6 × kamienie, 3 × lina | 0 | 6 |

Dom — cena jest kosztem danego przejścia; poziom startowy jest bezpłatny.

| Poziom | Nazwa | Monety | Mądrość | Sloty straganu | Prestiż |
| --- | --- | --- | --- | --- | --- |
| 1 | Przytulna Chatka Ogrodowa | 0 | 1 | 2 | 1 |
| 2 | Bielony Dworek z Gankiem | 400 | 5 | 4 | 1.3 |
| 3 | Dworkowa Posiadłość | 1500 | 12 | 6 | 1.7 |
| 4 | Rezydencja Ogrodowa | 4000 | 20 | 10 | 2.2 |

Szklarnia — potwierdzone `GREENHOUSE_LEVELS` i `upgradeGreenhouse` ze źródłowego `greenhouse.js`. To trzy kolejne opłaty (łącznie 3770 monet), a liczby slotów są docelowe: rozbudowa dodaje tylko brakujące. Stan początkowy regulacji: 22°C, wilgotność 65, zacienienie 20; szczegółowy wpływ klimatu wymaga portu reguł.

| Poziom | Nazwa | Monety | Mądrość | Sloty łącznie | Punkty za rozbudowę |
| --- | --- | --- | --- | --- | --- |
| 1 | Tunel foliowy | 420 | 5 | 4 | 20 |
| 2 | Drewniana szklarnia | 950 | 9 | 6 | 40 |
| 3 | Oranżeria wiktoriańska | 2400 | 15 | 8 | 60 |
<!-- GENERATED:BUILDINGS:END -->

Ceny szklarni 420/950/2400 i wymagania Mądrości 5/9/15 odczytano z `greenhouse.js`; tabela geometryczna `GREENHOUSE` sama ich nie zawiera. T22 przenosi te dane i porównuje zachowanie transakcji z Unity.

<!-- GENERATED:LEVELS:START -->
Pełne 100 poziomów — `reqPoints` jest progiem łącznym. Próg poziomu 100 nie jest propozycją do zgadywania ani gwarancją osiągnięcia w 90 dni.

| Poziom | Łączne punkty Mądrości | Tytuł | Epoka |
| --- | --- | --- | --- |
| 1 | 0 | Początkująca Ogrodniczka | 1 |
| 2 | 30 | Cierpliwa Sadowniczka | 1 |
| 3 | 75 | Znawczyni Grządek | 1 |
| 4 | 135 | Czuła Opiekunka | 1 |
| 5 | 210 | Doświadczona Gospodyni | 1 |
| 6 | 300 | Miłośniczka Natury | 1 |
| 7 | 410 | Mistrzyni Ziół | 1 |
| 8 | 540 | Królowa Rabat | 1 |
| 9 | 690 | Pani na Włościach | 1 |
| 10 | 860 | Złota Ogrodniczka | 1 |
| 11 | 1050 | Gospodyni Szklarni | 1 |
| 12 | 1260 | Opiekunka Oranżerii | 1 |
| 13 | 1500 | Zaklinaczka Kwiatów | 1 |
| 14 | 1770 | Znawczyni Mikroklimatu | 1 |
| 15 | 2070 | Mistrzyni Rebusów | 1 |
| 16 | 2400 | Kolekcjonerka Rzadkości | 1 |
| 17 | 2760 | Botaniczna Dama | 1 |
| 18 | 3150 | Strażniczka Gajów | 1 |
| 19 | 3570 | Mędrczyni Ogrodów | 1 |
| 20 | 4020 | Królowa Oranżerii | 1 |
| 21 | 4500 | Czarodziejka Flory | 1 |
| 22 | 5010 | Żywa Legenda Ogrodu | 1 |
| 23 | 5550 | Wieczna Ogrodniczka | 1 |
| 24 | 6120 | Mistrzyni Harmonii | 1 |
| 25 | 6720 | Arcymistrzyni Botaniki | 1 |
| 26 | 7350 | Właścicielka Kwitnącego Sadu | 2 |
| 27 | 8010 | Opiekunka Starych Drzew | 2 |
| 28 | 8700 | Złota Zbieraczka Owoców | 2 |
| 29 | 9420 | Mistrzyni Wiosennego Cięcia | 2 |
| 30 | 10170 | Gospodyni Sadów i Rabat | 2 |
| 31 | 10950 | Znawczyni Starych Odmian | 2 |
| 32 | 11760 | Królowa Letnich Plonów | 2 |
| 33 | 12600 | Czuła Strażniczka Pszczół | 2 |
| 34 | 13470 | Mistrzyni Miodowego Gaju | 2 |
| 35 | 14370 | Dama Wiejskiej Posiadłości | 2 |
| 36 | 15300 | Kolekcjonerka Zapachów | 2 |
| 37 | 16260 | Znawczyni Ziół Leczniczych | 2 |
| 38 | 17250 | Opiekunka Oczek Wodnych | 2 |
| 39 | 18270 | Czarodziejka Lilii Wodnych | 2 |
| 40 | 19320 | Królowa Słonecznego Ganku | 2 |
| 41 | 20400 | Gospodyni Srebrzystych Ros | 2 |
| 42 | 21510 | Mistrzyni Domowych Przetworów | 2 |
| 43 | 22650 | Kustoszka Chłodnej Piwniczki | 2 |
| 44 | 23820 | Koneserka Szlachetnych Miodów | 2 |
| 45 | 25020 | Architektka Zielonych Ścieżek | 2 |
| 46 | 26250 | Strażniczka Barw Natury | 2 |
| 47 | 27510 | Mistrzyni Cichej Cierpliwości | 2 |
| 48 | 28800 | Dama Wielkiego Kiermaszu | 2 |
| 49 | 30120 | Królowa Różanego Ogrodu | 2 |
| 50 | 31470 | Mistrzyni Pszczelarstwa i Sadu | 2 |
| 51 | 32850 | Właścicielka Wielkich Włości | 3 |
| 52 | 34260 | Opiekunka Stuletnich Dębów | 3 |
| 53 | 35700 | Pani Dworkowego Parku | 3 |
| 54 | 37170 | Znawczyni Tajemnic Ziemi | 3 |
| 55 | 38670 | Mistrzyni Rzadkich Hybryd | 3 |
| 56 | 40200 | Odkrywczyni Płomiennych Barw | 3 |
| 57 | 41760 | Czarodziejka Nocnych Kwiatów | 3 |
| 58 | 43350 | Królowa Bursztynowych Kropli | 3 |
| 59 | 44970 | Gospodyni Szlachetnych Drzew | 3 |
| 60 | 46620 | Kustoszka Wielkiego Herbarium | 3 |
| 61 | 48300 | Dama Wiosennych Przebudzeń | 3 |
| 62 | 50010 | Mistrzyni Letnich Nektarów | 3 |
| 63 | 51750 | Strażniczka Złotej Jesieni | 3 |
| 64 | 53520 | Opiekunka Zimowej Szklarni | 3 |
| 65 | 55320 | Pani na Czterech Porach Roku | 3 |
| 66 | 57150 | Królowa Kwiatowych Festiwali | 3 |
| 67 | 59010 | Znawczyni Tajników Zapylania | 3 |
| 68 | 60900 | Czarodziejka Błękitnych Róż | 3 |
| 69 | 62820 | Mistrzyni Czarnego Tulipana | 3 |
| 70 | 64770 | Kustoszka Pałacowej Oranżerii | 3 |
| 71 | 66750 | Dama Wiktoriańskiego Rosarium | 3 |
| 72 | 68760 | Strażniczka Leśnych Gajów | 3 |
| 73 | 70800 | Pani Botanicznego Spokoju | 3 |
| 74 | 72870 | Królowa Porannych Mgieł | 3 |
| 75 | 74970 | Arcymistrzyni Wielkiej Posiadłości | 3 |
| 76 | 77100 | Strażniczka Żywego Dziedzictwa | 4 |
| 77 | 79260 | Pani Wiecznych Bylin | 4 |
| 78 | 81450 | Kustoszka Starych Kronik | 4 |
| 79 | 83670 | Mistrzyni Złotego Jabłka | 4 |
| 80 | 85920 | Czarodziejka Drzewa Życia | 4 |
| 81 | 88200 | Królowa Feniksowych Płatków | 4 |
| 82 | 90510 | Dama Kryształowego Lotosu | 4 |
| 83 | 92850 | Strażniczka Szmaragdowych Paproci | 4 |
| 84 | 95220 | Pani Gwiezdnego Jaśminu | 4 |
| 85 | 97620 | Mistrzyni Błękitnej Magnolii | 4 |
| 86 | 100050 | Kustoszka Panteonu Flory | 4 |
| 87 | 102510 | Opiekunka Rajskich Nasion | 4 |
| 88 | 105000 | Dama Wiecznej Wiosny | 4 |
| 89 | 107520 | Czarodziejka Złotego Słońca | 4 |
| 90 | 110070 | Pani Harmonii z Naturą | 4 |
| 91 | 112650 | Mistrzyni Mistrzów Ogrodnictwa | 4 |
| 92 | 115260 | Strażniczka Zielonego Płomienia | 4 |
| 93 | 117900 | Dama Stuletniego Dziedzictwa | 4 |
| 94 | 120570 | Królowa Wszystkich Rabat | 4 |
| 95 | 123270 | Pani Wiecznego Rozkwitu | 4 |
| 96 | 126000 | Czarodziejka Czasu i Ziemi | 4 |
| 97 | 128760 | Strażniczka Niebiańskich Ogrodów | 4 |
| 98 | 131550 | Wielka Dama Zielonego Świata | 4 |
| 99 | 134370 | Matka Żywej Przyrody | 4 |
| 100 | 137220 | Legenda Wiecznego Ogrodu | 4 |

| Epoka | Zakres | Nazwa |
| --- | --- | --- |
| 1 | 1–25 | Epoka I: Ogródek przy domu |
| 2 | 26–50 | Epoka II: Kwitnący dworek |
| 3 | 51–75 | Epoka III: Włości i oranżeria |
| 4 | 76–100 | Epoka IV: Wieczny ogród |
<!-- GENERATED:LEVELS:END -->

### 3.4 Przepływy D1/D3/D7/D14/D30/D90+

Poniższy model jest **uproszczoną, obliczoną symulacją planistyczną**, nie wynikiem uruchomienia gotowej ekonomii Unity ani `garden-sim.mjs`. Izoluje wpływ częstotliwości powrotów i zakazu dochodu offline. Ma 6 rabat, rzodkiewkę (12 min, nasiono 4, średni plon 4, cena 2), start 120 monet, jakość plain, bez zamówień, remontów i losowych premii. W wariancie 10 min jest jedna sesja dziennie, w 30 min trzy dziesięciominutowe sesje; plon zbierany tylko w sesji. Płatny wariant ma tyle samo 10 min i kosmetyk bez wpływu na monety; ewentualny nawóz jest oddzielnym testem balansu, nie domyślną przewagą.

<!-- GENERATED:SIMULATION:START -->
| Profil | Dzień | Przychód narastająco | Nasiona narastająco | Saldo | Zebrane rabaty | Dochód offline |
| --- | --- | --- | --- | --- | --- | --- |
| 10 min, bezpłatny | 1 | 0 | 24 | 96 | 0 | 0 |
| 10 min, bezpłatny | 3 | 96 | 72 | 144 | 12 | 0 |
| 10 min, bezpłatny | 7 | 288 | 168 | 240 | 36 | 0 |
| 10 min, bezpłatny | 14 | 624 | 336 | 408 | 78 | 0 |
| 10 min, bezpłatny | 30 | 1392 | 720 | 792 | 174 | 0 |
| 10 min, bezpłatny | 90 | 4272 | 2160 | 2232 | 534 | 0 |
| 30 min, bezpłatny | 1 | 96 | 72 | 144 | 12 | 0 |
| 30 min, bezpłatny | 3 | 384 | 216 | 288 | 48 | 0 |
| 30 min, bezpłatny | 7 | 960 | 504 | 576 | 120 | 0 |
| 30 min, bezpłatny | 14 | 1968 | 1008 | 1080 | 246 | 0 |
| 30 min, bezpłatny | 30 | 4272 | 2160 | 2232 | 534 | 0 |
| 30 min, bezpłatny | 90 | 12912 | 6480 | 6552 | 1614 | 0 |
| 10 min, kosmetyk | 1 | 0 | 24 | 96 | 0 | 0 |
| 10 min, kosmetyk | 3 | 96 | 72 | 144 | 12 | 0 |
| 10 min, kosmetyk | 7 | 288 | 168 | 240 | 36 | 0 |
| 10 min, kosmetyk | 14 | 624 | 336 | 408 | 78 | 0 |
| 10 min, kosmetyk | 30 | 1392 | 720 | 792 | 174 | 0 |
| 10 min, kosmetyk | 90 | 4272 | 2160 | 2232 | 534 | 0 |

Wszystkie kwoty są monetami. Przychód i wydatek są narastające od startu. D1 ma zakup sześciu nasion; pierwsza dziesięciominutowa sesja kończy się przed dojrzeniem rzodkiewki. W modelu zbiór od razu uruchamia sprzedaż, wyłącznie podczas aktywnej sesji. W grze są to dwie jawne czynności UI. Wariant 30 min zaczyna sesje o 09:00, 15:00 i 21:00; wariant 10 min o 09:00. Wzrost między sesjami nie dodaje monet. Model celowo nie wydaje nadwyżki na rozbudowę, dlatego nie jest prognozą salda typowej graczki.

Odtworzenie: `python PLAN_PRODUKCJI/narzedzia/uzupelnij_tabele.py`. Dane: [CSV](dane/symulacja-uproszczona.csv) i [założenia](dane/symulacja-zalozenia.json).
<!-- GENERATED:SIMULATION:END -->

Model pokazuje, dlaczego sam katalog cen nie dowodzi dobrego balansu. Pełna symulacja T24 musi objąć dynamikę popytu, stany stresu, wodę, gratisową stokrotkę, cele, stragan i płatny nawóz. Co najmniej 100 seedów × 3 profile × 90 dni (zał.); raport P10/P50/P90 czasu do pierwszej pary rabat, domu L2 i nowej lokacji. Dochód offline ma wynosić dokładnie 0 w każdym przebiegu. Bez wyników nie deklarować retencji ani daty osiągnięcia poziomu 100.

**P03A [PROPOZYCJA ASTRY] Rezerwa na nasiona, koszt S.** UI sklepu pokazuje po zakupie saldo i ostrzega jedynie, gdy nie wystarczy na 6 najtańszych wybranych nasion; nie blokuje zakupu. Stokrotka nadal kosztuje 0. Przykład: graczka chce ławkę, widzi „Zostanie 8 monet”. Asset: istniejąca moneta i karta; animacja liczby 200 ms (zał.). Powód: czytelność bez ratunkowej sprzedaży premium.

**P03B [PROPOZYCJA ASTRY] Mistrzostwo gatunku, koszt M.** Po 90 dniach (zał.) i pierwszej wystawie: srebro za 10 poprawnych zbiorów + 300 monet, złoto 30 + 900, diament 75 + 2700 (zał.). Dalej numerowane edycje wpisu: koszt `min(50000, 3000 + 750*n)` monet (zał.), bez mnożnika zysku. Każdy z 66 gatunków używa tego samego schematu. Przykład: miłośniczka róż zamawia kolejną kartę zielnika. Assety: istniejąca róża, ramka, rozetka; animacja pieczęci 300 ms. Test: postęp nie resetuje upraw i nie tworzy zysku z własnego ujścia monet.

## 4. Postacie, mieszkańcy i zwierzęta bez awatara gracza

Gracz działa dotykiem ogrodu i UI, bez awatara. Wszystkie postacie w świecie są autonomicznymi mieszkańcami i gośćmi z poniższej tabeli. Wycofana postać nie należy do obsady, bibliotek assetów produkcyjnych, animacji ani budżetu.

| Postać | Funkcja i zachowanie | Wygląd/asset | Czynności do wykonania |
|---|---|---|---|
| Pani Halina | Mentorka, listy, pierwsza pomoc; przychodzi z kontekstem historii | Lokalna referencja dialogowa oraz istniejące części; zachować tożsamość | Idle, mruganie, powitanie, wskazanie kartki, podziękowanie, własne podlewanie dekoracyjne |
| Basia | Bukiety, pierwsza klientka, społeczny rytm ogrodu | Istniejący sprite i stół; nie przesuwać stołu | Poprawa powrotu dłoni, sięgnięcie po łodygę, złożenie bukietu, odłożenie, spojrzenie |
| Zdzisław | Obserwacja przyrody i kolekcja motyli | Istniejące sprite'y i klipy obserwacji L/P | Mruganie, wzrok za motylem, gest z notesem, odpoczynek; zachować cooldown 36 s, jeśli potwierdzi go bieżący kod |
| Pan Jan | [PROPOZYCJA ASTRY] Sąsiad naprawiający przedmioty i karmniki | Portret z planszy sąsiadów; pełna sylwetka do inwentaryzacji | Na początek dialog portretowy. Pełna praca: przygotuj drewno, przytrzymaj, popraw detal, odłóż narzędzie |
| Marek | Dostawy i odbiór umówionej paczki, nie automatyczny farmer | Źródłowe residents/portraits, sprawdzić oryginały | Wejście z paczką, położenie, podpis/skinienie, wyjście |
| Handlarz i koneserzy | Okresowe oferty i wystawy | Ponowne użycie posiadanych portretów; brak statusu produkcyjnego bez audytu | Krótkie powitanie i obejrzenie towaru; nie mnożyć modeli postaci |
| Pies | Autonomiczny kompan ogrodowy: wita powrót, odpoczywa, węszy; dotyk wywołuje głaskanie. Nie zbiera, nie zarabia i nie wymaga karmienia pod groźbą kary | Istniejący pies z czerwoną obrożą z referencji, oryginał do T06. Jeden wariant w 1.0; umaszczenia kosmetyczne po premierze | Powitanie ogonem 1,2 s, siad 0,8 s, węszenie 2 s (zał. do A/B), pełny powrót do idle |
| Kot | Stróż przy pierwszym zagrożeniu według `threats.js`; osobna rola od psa, po premierze | Posiadane części/portret do kwalifikacji | Sen, mycie, obserwacja; darmowy ratunek pozostaje dostępny bez kota |
| Królik/wiewiórka | Drobne spotkania w ogrodzie/lesie | Zachować dostępnego królika; wiewiórkę importować, gdy potrzebna lokacja | Królik węszy i skacze; wiewiórka odkłada orzech |
| Ptaki/kura/owca | Życie przy karmniku i zagrodzie | Gotowe części `w7-an-1`; nie generować drugiego zestawu | Dziób przy ziarnie, skrzydło, obrót głowy; owca skubie i przeżuwa |
| Pszczoły/motyl/Kajtek | Zapylanie, obserwacja, sekret lasu | Istniejący motyl, ul; Kajtek jako odblokowywany NPC | Lot po łuku, zawis, lądowanie; Kajtek odsłania wskazówkę, bez losowej płatnej nagrody |

**P04A [PROPOZYCJA ASTRY] Kalendarz aktywności NPC, koszt M.** Stan `Idle → ChooseStation → Walk → Reserve → Anticipate → Work → Recover → Release → Rest`. Maksymalnie 2 wyraziste czynności równocześnie w widocznym kadrze, odstęp losowany deterministycznie 20–45 s (zał.). Basia nie blokuje wejścia do warsztatu, kiedy pracuje. Assety istniejących mieszkańców, animacje z r.12. Korzyść: świat żyje bez chaosu i bez produkcji zasobów przez dekoracyjne AI. Przykład: graczka podlewa, a Basia kończy bukiet przy stole; nikt nie przerywa swojej czynności, żeby wykonywać za nią polecenia.

**P04B [PROPOZYCJA ASTRY] Jan naprawia karmnik, koszt M.** Po rozdziale 4 i poziomie 8 (zał.) prośba o 3 deski i 1 sznurek. Wynik: kosmetyczny karmnik oraz wpis do Kroniki; brak mnożnika monet. Przykład: po dostarczeniu materiałów oglądamy 5-sekundową pracę NPC, można ją zamknąć bez utraty nagrody. Asset: istniejący karmnik, drewno, portret Jana; pełna sylwetka dopiero po stwierdzeniu braku. Scena pracy musi mieć kontakt dłoni i niezależny moment odbioru.

## 5. Ogród, mapa i odblokowywane miejsca

Pierwsze 6 rabat i 36 kwiatów zachowują zaakceptowane obrazy, pozycje oraz skalę. Rozbudowa dokłada przestrzeń poza chronionym rdzeniem. Nie wciskamy 24 rabat, domu i wszystkich lokacji do jednego nieruchomego kadru. Kamera pokazuje około 6–10 czytelnych rabat naraz (zał.); przesunięcie i przyciski stref prowadzą do kolejnych części. Widok „Całość” służy orientacji, nie precyzyjnej pielęgnacji.

Mapa wsi ma 7 źródłowych punktów: Ogród, Zielnik, Hala wystaw, Domy sąsiadów, Studnia, Stragan, Rynek. To mapa wyboru miejsca, bez awatara przechadzającego się po mapie. Źródłowe 10 wypraw pozostaje w danych; ekran trasy ma czas, wymagania, możliwe znaleziska i przycisk powrotu do ogrodu. Kamera nie przejmuje kontroli bez dotyku użytkowniczki.

Pełne nowe miejsca poniżej są **[PROPOZYCJA ASTRY]** i aktualizacjami po premierze; koszt M–L każde. Ich liczby są `(zał.)` do T24. Wyjątek na 1.0: proste łowienie przy istniejącym strumieniu, bez budowy przystani, od Mądrości 5 i rozdziału 3 (zał.), trzy ryby do albumu. T45 realizuje ten zakres w F2. Pełna przystań i kolejne miejsca zachowują warunki poniżej. Numer rozdziału dotyczy docelowych 14 rozdziałów Haliny; w 1.0 aktywne są pierwsze 6.

| Miejsce | Odblokowanie: Mądrość / rozdział / koszt | Co robimy i nagroda | Odsłonięcie i assety |
|---|---|---|---|
| Kwietna Łąka Zapylaczy + Pasieka | 12 / 5 / 800 monet, 4 deski, 2 sznurki; parcela 2 | Posadź 3 różne kwiaty; zleć partię miodu, odbierz 1 po 4 h. Wosk 1 na 3 odebrane partie. Ułatwienie hybryd dopiero w ich źródłowych granicach | Mgła 600 ms, pojawienie gotowego ula 450 ms; istniejący ul, łąka, miód; koszt M |
| Herbaciarnia / Altana degustacyjna | 16 / 7 / 1600 monet, 6 desek, 3 zioła; parcela 2 | Przepis 2 zioła + 1 miód → 2 porcje po 10 min. Spotkanie odkrywa jedną wypowiedź; „uważność” oznacza spokojniejszy interfejs przez 10 min, nie przewagę ekonomiczną | Remont z 3 etapami w jednej scenie; istniejąca pergola, stół, herbata; M |
| Leśna Polana + siedlisko Kajtka | 20 / 9 / 2200 monet, 4 deski, 4 kamienie; wejście przez Las | Wyprawa 20 min, ręczny wybór 3 punktów ziół/grzybów; znaleziska do Kuchni i Kroniki. Brak chodu awatara | Mgła odsłania gotową polanę i ikonę Kajtka; istniejące map/forest/mushrooms; M |
| Przystań nad Stawem | 24 / 10 / 3000 monet, 8 desek, 3 sznurki; parcela 3 | Zarzut dotykiem, czytelny sygnał brania 1500 ms; opcja bez presji czasu. Ryba do albumu i jawnej sprzedaży; wybór „wypuść” daje ten sam wpis | Deski mostku kolejno, ciche kręgi; istniejący pond/stream, wędka do audytu; L |
| Stary Młyn Wodny | 30 / 11 / 4500 monet, 10 desek, 8 kamieni; dostęp do strumienia | 3 jednostki ziarna → 1 mąka po 15 min; dopiero po dodaniu legalnego źródła ziarna. Nie uruchamiać martwego łańcucha receptur | Koło wodne jako warstwa animacji, reszta z istniejących budynków tylko jeśli pasuje; brak korpusu potwierdzić; L |
| Wzgórze Wiatrakowe / obserwatorium pogody | 35 / 12 / 6000 monet, 12 desek, 10 kamieni | Prognoza 24 h i album tęcz. Pokazuje ten sam weatherEventId/garnuszek z r.13; nie wypłaca drugiej nagrody. Bez wymagania GPS | Odsłonięcie wzgórza, łagodny ruch wiatraczka; istniejący trail-hill/sundial; aktualizacja po premierze, M |
| Szklana Oranżeria + Motylarnia | 45 / 14 / 9000 monet, 16 desek, 12 kamieni; parcela 4, szklarnia L3 | Osobna strefa ekspozycyjna; nie dodaje nowych slotów upraw ponad 8 szklarniowych. 5 motyli do kolekcji z obserwacji; bez łapania i kary | Rozłożenie szklanych warstw, przelot motyla; gotowa szklarnia L3, motyl i album; L |

Pszczoły, motyle i miód nie wymagają 3 nowych walut. Materiały zachowują źródłowe ID (`plank`, `stone`, `rope`); zioła i miód to przedmioty. Nowe struktury przechodzą ten sam system zapisu, kosztów i odblokowań. Liczby w tej tabeli nie zastępują źródłowych danych istniejącej pasieki — T29 najpierw porówna `apiary.js`, a odstępstwo oznaczy jako propozycję.

**P05A [PROPOZYCJA ASTRY] Zakładki parcel, koszt S.** Cztery małe podpisane zakładki; dotknięcie przesuwa kamerę w 350 ms (zał.), z ograniczonym ruchem przełącza bez lotu. Przykład: graczka przechodzi z domu do pasieki bez pomniejszania kwiatów. Assety: istniejące znaki mapy; nie potrzebujemy nowej panoramy. Test: wybrana rabata pozostaje w obrębie Safe Area.

**P05B [PROPOZYCJA ASTRY] Remont widoczny w trzech krokach, koszt M.** Opłata jest jedna, a po niej widzimy odkrycie, posprzątanie, montaż po 500 ms (zał.). To animacja odsłonięcia, nie trzy obowiązkowe czekania. Przykład: stół herbaciany wyłania się spod liści. Assety: gotowe warstwy budynku i liście; zamknięcie filmu nie cofa opłaconego miejsca.

## 6. Pierwsza sesja, fabuła i prowadzenie

Tutorial źródłowy ma 4 etapy: posadź → podlej → zbierz → sprzedaj. Start to 6 rabat. Jednorazowa stokrotka prezentowa dojrzewa około 25 s; zwykła stokrotka nadal ma 15 min z katalogu. Prezent wymaga flagi zapisu i nie daje się odtwarzać resetem zegara ani otwieraniem dialogu. Pierwsza klientka to Basia zza płotu. Pierwsza sprzedaż odbywa się w panelu straganu, nie bezimiennym przyciskiem „sprzedaj wszystko”.

| Czas sesji (zał.) | Działanie | Tekst i dowód |
|---|---|---|
| 0–30 s | Zobacz ogród, zamknij krótkie powitanie | Halina: „To miejsce jest Twoje. Zacznijmy od jednej stokrotki.”; żadnej zgody reklamowej w tle |
| 30–60 s | Dotknij oznaczonej rabatki i posadź prezent | Jedna wskazówka, brak prowadzenia awatara; stan zapisany |
| 60–90 s | Podlej | „Dotknij konewki, a potem rabatki.”; reakcja rośliny i dźwięk, 0 opóźnienia od NPC |
| 90–120 s | Zbierz | Dojrzała roślina dostaje delikatną poświatę obrysu; plon trafia do ekwipunku |
| 120–180 s | Sprzedaj Basi | Panel pokazuje ilość i kwotę przed potwierdzeniem |
| 3–5 min | Zobacz kolejną parę rabat i pierwsze zlecenie | Halina wskazuje koszt 40 za parę, bez przymusu zakupu |
| 5–10 min | Samodzielny mały cel, zapis i wyjście | „Wróć, kiedy zechcesz. Ogród poczeka.” |

Fabuła wykorzystuje 14 źródłowych rozdziałów `story.js`/`GardenStorySource.json`; nie piszemy równoległych 14 rozdziałów. T23 mapuje każdy `chapterId`, warunek, nagrodę, tekst, flagę odebrania i wpis Kroniki. Wszystkie zakończenia muszą przetrwać zapis w połowie dialogu, odmowę nagrody i ponowne otwarcie. `GardenStoryBook`, `GardenChronicle` i `GardenJournalView` pozostają istniejącymi odbiorcami danych.

**P06A [PROPOZYCJA ASTRY] Pomoc tylko w potrzebnym momencie, koszt S.** Po 20 s bez poprawnego działania w aktywnym kroku (zał.) pojawia się pojedyncza strzałka; po 2 odrzuceniach znika do ponownego użycia „Pomoc”. Przykład: ktoś czyta dialog dłużej, ogród nie bombarduje go dymkami. Asset: istniejąca chmurka; animacja 180 ms. Ustawienie zachować w profilu.

**P06B [PROPOZYCJA ASTRY] List na spokojny powrót, koszt S.** Po przerwie co najmniej 3 dni (zał.) Halina daje informację, nie rekompensatę za „stratę”: „Twoje róże czekają. Zobaczmy je razem.” Maksymalnie raz na powrót, bez naliczania kary i bez wymuszonej reklamy. Asset: istniejąca kartka i portret; animacja otwarcia 250 ms. Test: zamknięcie listu nie blokuje akcji. Przykład: po tygodniu przerwy graczka czyta krótkie powitanie Haliny i wraca do wybranej rabaty, bez ekranu straty.

## 7. Rytm powrotów, pogoda i endgame

Pętla dnia: obejrzyj ogród → zadbaj o wybrane rośliny → odbierz własną rozpoczętą pracę → wybierz jeden cel. Pętla tygodnia: niedzielny bazar oraz wystawa co 7 dni liczonych od założenia ogrodu; to różne zegary. Sobotnia wymiana sadzonek jest spotkaniem NPC offline, nie systemem wymiany między kontami. Zdarzenia sezonowe wracają; nie obiecujemy zniknięcia dekoracji „na zawsze”.

### 7.1 Pogoda i ochrona spokoju

Region wybiera się ręcznie; GPS jest opcją, bez ciągłego śledzenia. Dostawca zwraca temperaturę, deszcz mm/h, wiatr i czas obserwacji. Cache starszy niż 6 h oznaczamy jako nieświeży zgodnie z bankiem źródłowym. Po 2500 ms braku odpowiedzi nie blokujemy gry. Kalendarz zastępczy ma seed `hash(regionId, rok, dzieńUTC, rulesVersion)`, 6-godzinne bloki (zał.), łagodne sezonowe zakresy i zapisany providerId. Ten sam blok daje tę samą pogodę po restarcie. Nie generujemy na starcie nowej suszy przez przypadkowy RNG.

Progi źródłowe: susza od 29°C, przymrozek od 0°C, zalanie przy deszczu ≥2,5 mm/h. Pogoda opisuje świat, a oddzielny `CozyWeatherDampener` przyznaje uprawnienie do kryzysu: odstęp 72 h (zał., w wymaganym przedziale 48–72), max 1 aktywny, zapowiedź, darmowa obrona, brak uruchamiania serii kryzysów za offline. Nie zmieniamy danych meteorologicznych, tylko ich wpływ na grę. Przeszła pogoda nie może po powrocie „wstecznie zabić” ogrodu.

Pory roku mają dwa źródłowe tryby: zgodny z kalendarzem oraz dynamiczny, ze zmianą co 14 dni. Wybór zostaje zapisany w profilu; przełączenie nie zeruje upraw i nie wypłaca ponownie nagród wydarzeń. Datę startu sezonu oraz strefę ogrodu przechowujemy jawnie. W kodzie JavaScript miesiące są numerowane od zera; w UI od stycznia do grudnia.

| Sezon | Miesiące trybu kalendarzowego | Dodatek temperatury | Mnożnik szansy deszczu | Mnożnik utraty wilgotności | Wydarzenie i mnożnik ceny |
|---|---|---:|---:|---:|---|
| Wiosna | marzec–maj | 0°C | 1,2 | 0,8 | Wiosenny Kiermasz Sadzonek, 1,25 |
| Lato | czerwiec–sierpień | +6°C | 0,7 | 1,3 | Festiwal Róż i Miodu, 1,30 |
| Jesień | wrzesień–listopad | −2°C | 1,1 | 0,7 | Jesienne Święto Plonów, 1,35 |
| Zima | grudzień–luty | −10°C | 0,5 | 0,4 | Zimowa Gala Oranżerii, 1,40 |

To parametry `seasons.js`, nie prognoza rzeczywistej pogody. Dla aktualnych pomiarów nie dodajemy drugi raz sezonowego ocieplenia. Źródłowa funkcja `getSeasonalGrowthMultiplier` stosuje kolejno: szklarnia → 1,25; preferowana pora → 1,3; pozostałe uprawy gruntowe zimą → 0,5; reszta → 1. To mnożnik tempa wzrostu, oddzielny od ceny wydarzenia. T20 przenosi tę kolejność, a T24 kontroluje wynik całej ekonomii. Lista preferowanych gatunków jest kompletna w tabeli pielęgnacji. Do pogody zastępczej oraz ilustracji używamy tego samego zapisanego trybu, żeby grudniowy obraz nie przeczył letnim regułom profilu dynamicznego.

### 7.2 D90+

Po premierze, po domu L4 i rozbudowie bazowego ogrodu do 24 rabat, graczka wybiera mistrzostwo, renowacje lub rozbudowę kolejnych parcel do 40 gruntowych. To późny rozwój; 1.0 nie wymaga pełnego domu L4 ani wszystkich 66 grywalnych gatunków. Mistrzostwo 66 gatunków i numerowane edycje wystaw pozostają ujściami monet. „Dzień 90” jest scenariuszem balansu, nie terminem utraty treści.

**P07A [PROPOZYCJA ASTRY] Sobotnia skrzynka wymiany, koszt M.** Raz w sobotę wybierz 1 z 3 jawnych ofert NPC (zał.), np. 3 pospolite nasiona za 2 inne pospolite. Nie ma losowego pudła i nie ma premium. Asset: istniejący exchange-box; klapka 450 ms. Oferta deterministyczna z daty, roszczenie zapisane. Ominięcie soboty niczego nie kasuje. Przykład: graczka wymienia trzy niepotrzebne nasiona na dwie nowe sadzonki widoczne przed zatwierdzeniem.

**P07B [PROPOZYCJA ASTRY] Renowacja rynku, koszt M.** Po pierwszej ukończonej wystawie graczka odkłada monety w projekcie o koszcie `500 + 250*n` (zał.). Wpłaty można robić w dowolnym czasie; nagroda to kolejna tabliczka pamiątkowa, bez wypłaty monet. Assety: rynek, girlanda, rozetka; zawieszenie 600 ms. Przykład: długotrwały cel obok codziennej pielęgnacji, bez terminu utraty.

## 8. Biblia obrazu i zasady użycia assetów

Styl pochodzi z pięciu lokalnych ilustracji. Kremowy papier, szałwia, ciepłe drewno, terakota; brązowy kontur, światło z lewej góry i delikatny cień kontaktowy. Zachować referencyjny charakter mieszkańców, domów i kwiatów. Nie kopiować błędnych napisów, przykładowych cen, twarzy roślin ani wycofanego awatara.

Docelowy kolor **nowych konturów: `#5c3d2e`**. Zakres `#5b3a22`–`#6a4126` jest tolerancją istniejących zaakceptowanych grafik, a nie alternatywnym docelowym kolorem. Nie przemalowywać masowo chronionych kwiatów. Dla nowego łączenia z istniejącą częścią zachować ciągłość obrysu. Grubość 2–3 px przy @2x, kontrola w realnej skali; cień alpha ≤0,28.

Katalog assetów ma **dwie niezależne osie**: stan roboczy `istnieje-gotowe / istnieje-do-poprawy / brak` oraz pewność weryfikacji/licencję. `istnieje-do-poprawy` w masowym spisie oznacza również „wymaga kwalifikacji”, nie ocenę, że każda grafika jest zła. Produkcyjne „gotowe” wymaga sprawdzenia alpha, rozmiaru, faz, pivotu, konturu, pochodzenia i wyglądu w grze.

Pipeline po Aktualizacji 14.10: wszystkie około 700 zatwierdzonych assetów 2D z raportu → przypięte oryginały także z PR #714 i gałęzi → masowy Inbox/manifest przez menu „Ogrodek AI” → kwalifikacja i podpięcie do gry. Warianty @1x/@2x oraz PNG/WebP nie są oddzielnymi przedmiotami. T49 konwertuje maski i podłącza shader, bez generowania nowych wariantów. Brak licencji nie zatrzymuje katalogowania w Inbox; blokuje użycie w wydaniu do wyjaśnienia. Szczegóły: [plan assetów](05_ASSETY_I_IMPORT.md).

**P08A [PROPOZYCJA ASTRY] Karta akceptacji grafiki, koszt S.** Jedna karta zawiera źródło, widok 100%, podgląd w 48/72/128 px (zał.) i status 5 kryteriów. Przykład: ikona róży może być dobra w pliku, ale nieczytelna w sklepie. Asset: istniejące róże; animacja niepotrzebna. Wynik przyjmowany tylko razem z miniaturą w prawdziwym UI.

**P08B [PROPOZYCJA ASTRY] Zestaw referencyjny ruchu i kreski, koszt S.** Zamiast kolejnych stylów utrzymujemy 6 obiektów porównawczych: kwiat, Halina, dłoń Basi, dom, kropla, karta UI (zał.). Każda paczka importu pokazuje je na jednej scenie QA z dwoma skalami kamery. Ruch testowy dłoni 2 s i kwiatu 4 s (zał.) ujawnia szwy i pogrubienie konturu. Źródła istnieją, koszt generacji 0. Przykład: przed zmianą obrysu Basi wykonawca porównuje ją z tym samym stołem i kwiatem przy identycznej kamerze; właściciel widzi rzeczywistą różnicę.

## 9. Interfejs, dotyk i komplet ekranów

### 9.1 Układ

Kremowe UI przez całą dobę. Tekst Atkinson Hyperlegible Next po potwierdzeniu oryginalnych plików i licencji. Minimalny tekst roboczy 18 jednostek UI, pomocniczy 16, nagłówek 24–28 (zał.); tryb duży +25%. Cel dotyku co najmniej 48 jednostek logicznych (zał.), odstęp 8. Nie traktować 48 fizycznych pikseli na ekranie 3× jako 48 dp.

Dolny dok ma **5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album** (decyzja właściciela 15.10.2026 11:12; jak R01, `07-owner-ref.jpg` i gra JS). Zastępuje dawne 4 wejścia (Sklep, Pracownia, Sąsiedzi, Więcej). Przypisanie dotychczasowych funkcji (Pracownia/bukiety i przepisy, sąsiedzi, mapa, ustawienia, urządzenie) do tych 5 wejść lub do małego skrótu przy górnych kapsułach ustala T10 i pokazuje właścicielowi. Bez stałej środkowej belki Kroniki. Górne kapsuły: Mądrość, monety, Rosa; pogoda/czas przez mały skrót. Woda pokazuje się przy pielęgnacji i studni. Dok 5-wejściowy ma być kompaktowy (wymiary z `Docs/Plan/Referencje/js-top1/r01-spec/layout-384x688.json`). Cel stałego UI: ≤20% Safe Area (zał.) oraz widoczny dach i wszystkie aktywne cele dotyku w bieżącej strefie.

`Screen.safeArea` przeliczana po zmianie rozmiaru/orientacji. Podstawowa orientacja pionowa; iPad 4:3 dostaje szerszy układ panelu, nie rozciągnięte ikony. Gesty: tap <12 dp przemieszczenia (zał.), pan po przekroczeniu progu, przytrzymanie 350 ms dla malowania narzędziem. Konwersja px→jednostki przez CanvasScaler i zweryfikowane DPI z fallbackiem, nie `Screen.dpi` bez kontroli. ScrollRect ma pierwszeństwo nad kamerą; modal przejmuje raycast; dotyk zwolniony nad UI nie zbiera rabaty.

### 9.2 Ekrany i stany

| Ekran | Zawartość i główna akcja | Puste/brak zasobu/anulowanie |
|---|---|---|
| Sklep nasion | Nazwa, gatunek, czas, koszt, miejsce uprawy, „Kup”; ikony seed-* | Zablokowany gatunek wyjaśnia warunek. Brak monet nie otwiera automatycznie płatnej oferty |
| Ekwipunek | Partie plonów, materiały, filtry; źródłowe jakości | „Tutaj znajdziesz zebrane plony”; liczba 0 nie pokazuje przycisku sprzedaży |
| Stragan/Rynek | Oferta klienta i własny towar; kwota przed zatwierdzeniem | Zmieniony popyt wymaga odświeżenia wyceny, nie cichej innej ceny |
| Urządź | Dolna szuflada, podgląd, obrót jeśli asset ma wariant, zatwierdź/cofnij | Czerwone obramowanie kolizji + tekst; anulowanie przywraca stary stan |
| Bukiety/Pracownia | Wybór istniejących kwiatów i jakości, wynik, ekspozycja | Nie dublować już działającego `GardenBouquets`; puste miejsce mówi, co posadzić |
| Przepisy/Kuchnia | Receptura, dostępne i brakujące składniki, czas | Początek procesu wymaga kompletu; wynik czeka bez straty |
| Warsztat | Karmnik/dekoracja, materiały, „Wytwórz” | Wynik do ekwipunku, bez nałożenia na chroniony ogród |
| Staw | Spławik, kolekcja ryb, tryb bez limitu reakcji | Ominięte branie nie karze; wyjście nie zabiera sprzętu |
| Las/Mapa | Punkty miejsc, wymagania, czas wyprawy, odbiór | Zawsze wrócisz do ogrodu; brak sterowania postacią |
| Kronika/Zadania | Portret Haliny, krótka treść, jedna nagroda, historia | Odebrane nagrody mają potwierdzenie; brak ponownego claim |
| Sąsiedzi | Portret, relacja, prośba, prezenty | Brak prezentu nie zmniejsza przyjaźni; wartości serc z danych, nie obrazka |
| Album/Kolekcje | Gatunki, zwierzęta, fotografie, filtr | Sylwetka pokazuje wskazówkę odkrycia; licznik wyliczany z katalogu |
| Ustawienia | Dźwięk, muzyka, haptyka, duży tekst, ogranicz ruch, pomoc, prywatność | Każde ustawienie zapisywane niezależnie, bez resetu ogrodu |
| Zakupy/konto | Cena sklepowa, przywróć zakupy, pomoc/ID, usuń dane/konto | Wyłączone przy braku integracji; stan offline wyjaśniony, żadnych martwych przycisków |
| Karnet sezonowy | Po premierze: darmowa i premium ścieżka, jawne nagrody, postęp i archiwum | Nieodebrane zdobyte nagrody nie przepadają; żadnego płatnego losowania |
| Klub Ogrodniczki | Po premierze: korzyści, cena i okres, przywróć, zarządzaj subskrypcją | Pending/wygaśnięcie nie usuwa ogrodu ani posiadanych kosmetyków |
| Garderoba | Usunięty ekran i assety gracza; stroje rzeczywistych NPC po premierze | Brak pustego przycisku |

**P09A [PROPOZYCJA ASTRY] Jedna podpowiedź celu, koszt S.** Na HUD maksymalnie jeden krótki cel, np. „Bukiet dla Basi: 2/3”; pełna lista dopiero po tap. Po 2 s bezczynności pasek zwija szczegóły (zał.), nie chowa nagle przycisku pod palcem. Asset: istniejąca task-ribbon; animacja 180 ms. Test z dużym tekstem i 320 px szerokości. Przykład: graczka widzi prośbę Basi o bukiet, zwija ją jednym dotknięciem i odsłania dach oraz ogród.

**P09B [PROPOZYCJA ASTRY] Tryb wygodnej pielęgnacji, koszt M.** Dwa duże przyciski „Podlej suche” i „Zbierz dojrzałe” pokazują listę zaznaczonych rabat i koszt, działają obok gestu swipe. Odblokowane powyżej 6 rabat. Assety: konewka/kosz; sekwencja 80 ms na pole, skrócona w reduced motion. Przykład: graczka z ograniczoną precyzją nie musi przeciągać po małych celach.

## 10. Zakres treści i definicje wydania

| Etap | Musi zawierać | Nie uznajemy za ukończone na podstawie |
|---|---|---|
| Wycinek jakościowy | Chronione 6 rabat/36 kwiatów, 2 pełne czynności NPC, tutorial, pierwsza sprzedaż, zapis i telefon; F0 obejmuje masowy Inbox | Filmu, pustych menu ani samego importu |
| Alpha ogrodu — zakres 1.0 | Maks. 24 gruntowe, 4 szklarniowe L1, 22 gatunki, dom L1–L2, 2 parcele, prosty stragan/przetwórstwo, pogoda z fallbackiem, pierwsze 6 rozdziałów, łowienie T45 | Pełnego katalogu danych 66/100 bez działającej pętli |
| Beta — zakres 1.0 | Album 22 gatunków i 3 ryb, pies i istniejący królik, prosty bazar/wystawa, duży tekst, safe area, zapis/migracje, opt-in ≤2 powiadomienia/dzień, Android/iOS, playtest | Kompilacji lub emulacji telefonu |
| Wydanie 1.0 — MVP | Odbiór powyższego zakresu, licencje, privacy/support, paczki nawozu 5/15/40, jeden kosmetyczny styl domu/szklarni, jedna oferta reklamy dająca nawóz (1–3/dzień) oraz darmowe źródła nawozu: Halina co kilka dni i garnuszek tęczy; restore zakupów. Cel 4–6 miesięcy (zał.) | Checklisty bez dowodu i gotowości sklepów |
| Aktualizacje po premierze | Pozostałe 44 gatunki, poziomy 26–100, rozdziały 7–14, dom L3–L4, parcele 3–4 i 40 gruntowych, szklarnia 6/8; pełne 6 minigier, Karnet, Klub, więcej stylów/zwierząt, chmura, wszystkie duże miejsca z r.5 | Aktywnego przycisku do niedokończonej funkcji |

Zamknięty katalog 1.0 (zał., decyzja zakresu D07/D24): gruntowe `daisy, radish, lettuce, pansy, carrot, sunflower, cucumber, marigold, chamomile, mint, chives, basil, tulip, daffodil, strawberry, tomato, lavender, wildstrawberry, rose, hydrangea`; szklarniowe `orchid, lemon`. 6 gatunków dostępnych na start według istniejących reguł, reszta odblokowywana. Dane wszystkich 66 gatunków i 100 poziomów pozostają w kanonie; w 1.0 aktywne poziomy 1–25. Nadwyżkę punktów zachować do przyszłego rozwoju. Gatunki spoza katalogu 22 pozostają w danych i grafikach, wyłączone flagą zawartości (nie usuwamy ich), i są odblokowywane w aktualizacjach po premierze. Import całej biblioteki nie oznacza aktywacji całej wizji. Każdy system, miejsce lub propozycja niewymieniona w zamkniętym zakresie 1.0 jest aktualizacją po premierze — w tym hybrydy, sad, sobotnia wymiana, pełny festyn i dodatkowe stroje NPC. Każdy zakres 1.0 lub po premierze ma osobny PR i odbiór pod tym samym numerem karty z sufiksem zakresu. Gatunek jest gotowy po zakup→sadzenie→pielęgnacja→zbiór→sprzedaż→zapis→reload.

## 11. Uczciwa monetyzacja

Monetyzacja nie wyprzedza dobrego wycinka gry. Preferencja planu: kosmetyki, dekoracje i dobrowolna wygoda. Płatne przyspieszenie jest jawne i ograniczone; darmowa pielęgnacja i ratunek pozostają pełnoprawne. Nie reklamować płatności jako sposobu ratowania roślin przed bezpowrotną stratą.

| Produkt / oferta | Projekt reguły | Warunek uruchomienia |
|---|---|---|
| Dekoracyjny zestaw | Stała lista rzeczy i podgląd; bez losowania | Zweryfikowana cena sklepu, manifest assetów i trwałe entitlement |
| Super nawóz | Jedna sztuka skraca wzrost jednej rabatki. Darmowo: Halina co kilka dni, garnuszek tęczy, 1–3 dobrowolne reklamy/dzień; płatne paczki **5/15/40**. Siła 20% pozostałego czasu, max raz/cykl to nadal (zał.), do O09/T24 | 1.0; atomowe zużycie 1 sztuki, jawny efekt, bez blokady fabuły |
| Reklama z nagrodą | Wyłącznie z inicjatywy graczki; konkretna nagroda przed startem; max 3/dzień (zał. dla pierwszego testu) | CMP/UMP, dopuszczalny stan prywatności, idempotentny completion |
| „Bez reklam” | Jeśli wprowadzimy, oznacza także równoważny sposób otrzymania ograniczonych nagród bez filmu; dokładny opis przed zakupem | O04; nie sprzedawać usunięcia reklam, których gra nie wyświetla |
| Klub Ogrodniczki — subskrypcja | Po premierze: codzienna paczuszka do ręcznego odbioru, dodatkowy slot ekspozycji bez wpływu na ocenę jury, wygodne ustawienia urlopu i ograniczone nagrody bez filmu. Roboczo okres miesięczny; stary kontrakt 7d/30d nie jest ceną produktu | O10/T36; walidacja, odnowienie, restore, wygaśnięcie/refund, 48 h łaski według zatwierdzonych reguł |
| Karnet sezonowy | Po premierze: realna pora roku, ścieżka darmowa i premium; jawne sezonowe rośliny, style i ozdoby. Rośliny i bonusy upraw dostępne również bez płatności; premium głównie kosmetyczne warianty | O10/T36/T48; progress i claimId, bez utraty zdobytej zawartości; 19,99–29,99 zł z koncepcji to przykład, cenę potwierdzi sklep |
| Style domu i szklarni | Spójne prowansalski, angielski, zimowy. W 1.0 styl podstawowy + jeden zestaw prowansalski (zał.); pozostałe po premierze. Warstwy i maski z Inbox | T22/T26/T49; bonusy `prestige/care/price` kupowane za monety, płatne style wyłącznie kosmetyczne |
| Koło Szczęścia | 1 darmowy obrót/dzień, opcjonalnie 1 reklamowy (zał.), nigdy zakup obrotu za pieniądze ani kupioną Rosę | Jawne szanse sumujące się do 100%, zapis wyniku przed animacją |

Proponowane szanse Koła `(zał.)`: 50% 20 monet, 30% 1 zwykłe nasiono, 15% 1 materiał, 5% 1 Rosa. Assety nagród już istnieją. Powtórne otwarcie aplikacji nie zmienia wyniku. Brak reklamy nie odbiera darmowego obrotu. Nie rozszerzać modelu na płatne losowe paczki.

Unity IAP 5.4.4 jest zainstalowany, lecz gotowej płatności nie stwierdzono. Wspólny C# adapter rozróżnia StoreKit i Google Play, produkty jednorazowe/zużywalne i trwałe. Cena pochodzi ze sklepu, a entitlement z weryfikacji, nie z flagi klienta. Osobne testy: zakup pending, anulowanie, duplikat callbacku, reinstalacja, refund, offline. Przywracanie trwałych zakupów nie jest magicznym odtworzeniem zużytych monet.

Wewnętrzny manifest pochodzenia AI jest wymagany przez projekt. Nie stwierdzono uniwersalnego obowiązku sklepów używania formularza o takiej nazwie. Brak Runtime Generative AI jest decyzją produktu; przed wysłaniem builda sprawdzić zależności i ruch sieciowy. Wymagania zewnętrzne i źródła: [rejestr](08_ZRODLA_I_WERYFIKACJA.md).

Pakiet startowy z koncepcji: jednorazowa oferta około D3, dostępna przez 72 h ze zniżką, następnie stale w sklepie bez zniżki; zawartość jawna, bez wyłącznych bonusów niedostępnych darmowo. Przykładowe 9,99–14,99 zł nie jest finalną ceną. W 1.0 nie dokładamy go do krytycznej ścieżki; wraca jako aktualizacja oferty. Klub nie nalicza dochodu ani automatycznie nie odbiera plonów. Podstawowy ratunek i tryb urlopowy pozostają dostępne wszystkim; Klub może dać wygodne presety i większą ekspozycję kosmetyczną. Paczuszka nie kumuluje zaległego zarobku za nieobecność. Zakończenie subskrypcji zatrzymuje przyszłe korzyści, zachowuje odebrane rzeczy. Karnet zapisuje osobno postęp darmowy/premium i archiwum odebranych/zdobytych nagród. Ceny, okresy i katalog nagród są jawne przed zakupem.

### 11.1 Wszystkie źródłowe placementy reklam

`ads.js` ma 10 kanonicznych placementów i dodatkowe aliasy zgodności. Alias nie jest nową ofertą ani osobnym limitem. Poniższe limity są danymi webowego `AD_CONFIG`, **nie zatwierdzoną konfiguracją wydania Unity**. Źródło ma łączny limit 12/dzień, odstęp globalny 90 s i pierwsze 10 minut bez ofert. [PROPOZYCJA ASTRY, S] Początkowy test Unity ogranicza łączną liczbę reklam do 3/dzień; niższy limit placementu nadal obowiązuje. Interstitial pozostaje wyłączony niezależnie od remote config. W 1.0 jedna oferta `fertilizer_reward` daje 1 super nawóz za film, maks. 3/dzień (zał. ilości); mapowanie limitu z dawnym `plant_rush` chroni przed podwójnym budżetem, a bezpośrednie pomijanie 4 h jest w 1.0 wyłączone. T37 zapisuje różnicę i sprawdza granice; T24 porównuje rozwój bez reklam i z tym limitem.

| Kanoniczne ID | Korzyść w źródle | Limit źródłowy / dzień | Warunek portu |
|---|---|---:|---|
| `trip_rush` | Pozostaje połowa czasu wyprawy | 2 | Co najmniej 600 s do końca; aktualizacja jednego aktywnego tripId |
| `trip_double` | Podwójne zwykłe towary i pospolite nasiona | 2 | Bez mnożenia monet, Rosy i rzadkich nasion; jednokrotny odbiór koszyka |
| `plant_rush` | Do 4 godzin wzrostu jednej rośliny | 6 | Co najmniej 600 s do końca; odstęp placementu 180 s; nigdy autozbiór |
| `harvest_double` | Dodatkowa wartość jednego zbioru | 3 | Zapis konkretnego cycleId i wyliczonej wartości przed ofertą |
| `weather_shift` | Słoneczna osłona na 90 min | 2 | Odstęp 1800 s; osobny efekt ogrodowy, bez fałszowania pomiaru pogody |
| `shop_daily` | 3 monety | 3 | Dzień ogrodu i claimId; nie resetować limitu po restarcie |
| `daily_bonus` | Dodatkowe 25 monet | 1 | Nie utożsamiać automatycznie ze spinem Koła; alias historyczny wymaga migracji |
| `market_refresh` | Nowa kolejka klientów | 2 | Odstęp 1200 s; już przyjęte zlecenie pozostaje spójne |
| `rescue` | Usunięcie określonych skutków szkody | 2 | Darmowa droga ratunku pozostaje zawsze dostępna |
| `free_seed` | Jedno dostępne rzadkie nasiono | 1 | Pula ograniczona odblokowaniem; zapis wyniku przed efektem |

Wybrana oferta pokazuje dokładny wynik przed filmem. Nie pokazujemy ofert dla nieistniejącego systemu. Cena produktu „Bez reklam” oraz ewentualny darmowy odpowiednik ograniczonych przyspieszeń wymagają O04; nie aktywować źródłowego aliasu `daily_spin` jako drugiej niezależnej wypłaty. Podstawowa pielęgnacja, ratunek, fabuła i odkrywanie miejsc muszą przejść test bez żadnej reklamy.

## 12. Pełna specyfikacja animacji

### 12.1 Konstrukcja i odpowiedzialność

Rozszerzać `CozyProceduralAnimator`, `CozyRigAndAnimationBuilder`, `CozyLayeredCharacter`, `GardenResidentActivity` i kontrolery faktycznej obsady. Nie zachowujemy wycofanej postaci jako źródła nowej produkcji; wspólny kod animacji służy istniejącym NPC. Warstwy: Root/ruch → Visuals → tułów, głowa, oczy, kończyny, ToolSocket i rekwizyt. BlobShadow niezależny. Właściwość Transform ma jednego właściciela: locomotion Root, procedura Visuals, Animator kończyny; wyjątek jawnie w bindingach.

Każda stacja ma `Back`, zarezerwowany slot aktora i `Front`. SortingGroup nie pozwala magicznie przeplatać dowolnych zewnętrznych sprite'ów: rękę wymagającą przejścia przed blatem należy umieścić we właściwej grupie albo kontrolowanym order, z testem dla obu stron. Y-sort korzysta z bottom pivotu, lecz importer nie zmienia wszystkich już zaakceptowanych grafik. Mierzyć faktyczne granice alfy i obrys, nie samą localScale.

### 12.2 Czasy i amplitudy startowe

Wszystkie liczby w poniższej tabeli są `(zał.)` do A/B przy istniejącej skali. Nie przesuwają chronionych kwiatów ani stołu. Czasy są w ms.

| Klip | Przygotowanie | Schylenie/podejście dłoni | Kontakt/praca | Powrót | Łącznie | Kryterium |
|---|---:|---:|---:|---:|---:|---|
| Basia układa bukiet | 180 | 280 | 900 | 440 | 1800 | Jeden obrys ręki, koniec zgodny z idle, łodyga trzymana w ToolSocket |
| Halina ogląda kwiat | 220 | 360 | 650 | 370 | 1600 | Dłoń nie przebija kwiatu, wzrok przed gestem |
| Jan poprawia karmnik | 200 | 300 | 1200 | 500 | 2200 | Podparcie jednej dłoni, ruch drugiej tylko przy narzędziu |
| Marek stawia paczkę | 180 | 350 | 300 | 370 | 1200 | Paczka pozostaje na stole po puszczeniu |
| Zdzisław notuje obserwację | 200 | 250 | 1000 | 350 | 1800 | Notes nieruchomy względem dłoni; brak zasłaniania twarzy |
| Pies: głaskanie i powrót do siad | 150 | 250 | 600 | 200 | 1200 | Autonomiczny kompan, bez zmiany zasobów i bez sterowania trasą |
| NPC podlewa dekoracyjnie | 200 | 400 | 1400 | 500 | 2500 | Strumień ze wylewki, żadnego zapisu wilgotności przez NPC |
| NPC sadzi dekoracyjnie | 200 | 350 | 600 | 450 | 1600 | Kontakt dłoni z podłożem; brak tworzenia plonu |
| NPC zbiera dekoracyjny rekwizyt | 180 | 360 | 700 | 460 | 1700 | Osobny rekwizyt; nie zrywa rośliny należącej do stanu gry |

Chód NPC: 0,65–0,85 u/s, krok 450–650 ms, hop 0,015–0,035 u, Waddle ±2°, squash maks. 1,03/0,97 (zał.). Stare 1,08/0,92 nie są automatycznie odpowiednie dla każdej istniejącej postaci. Oddech 0,5–1% skali w 3–5 s, mruganie 100–140 ms co 3–7 s (zał.), niezależne seedy, brak równoczesnego mrugania wszystkich. Root nie skacze razem z Visuals. Przy reduced motion wyłączyć hop, squash i długi lot kamery; zachować sensowny gest ręki.

Dla każdej czynności nagrać trzy pełne pętle i przerwania w przygotowaniu, kontakcie, powrocie. Testy: powrót transformów do bazowych, brak skoku rekwizytu, brak zmiany chronionej sceny, brak stale zajętego slotu po disable. Wersja Basi ma obowiązkowe porównanie końcowych klatek A/B; 144 czy 152 poprawnych odczytów nie zastępuje oceny obrazu.

**P12A [PROPOZYCJA ASTRY] Rezerwacja stacji, koszt M.** Maksymalnie 1 właściciel na slot; lease 10 s, odnowienie co 2 s (zał.); OnDisable i timeout zwalniają. Przykład: Basia i Jan nie wkładają rąk w ten sam stół. Asset: istniejące warstwy stołu; animacja oczekiwania 1–2 s bez produkcji. Nie przebudowywać NavMesh, jeśli obecny graf ścieżek wystarcza.

**P12B [PROPOZYCJA ASTRY] Małe reakcje zamiast powtarzania pracy, koszt S.** Po zakupie lub zbiorze NPC w promieniu 2 u (zał.) może raz skinąć głową; cooldown 8 s, kolejka maks. 1. Przykład: Basia zerka na nowy bukiet, ale nie przerywa kontaktu dłoni z łodygą. Assety istniejących twarzy; ruch głowy 250 ms + powrót 250 ms. Test: seria 24 zbiorów nie robi 24 gestów.

## 13. Efekty, światło i reakcje świata

Efekt ma potwierdzać już przyjętą czynność. Woda: istniejące bezimienne krople `weather-rain`, 8–12 na gest, życie 300–500 ms (zał.); nie dodawać oczu. Zbiór: jeden lot reprezentatywnej ikony do koszyka, pozostałe plony podsumowane liczbą. Nagroda: jedna kolejka toastów, nie zasłona konfetti. Wiatr: delikatna zmiana wierzchołków roślin wokół podstawy, nie skalowanie całej rabaty. Dom/ziemia pozostają czytelne w nocy, UI pozostaje kremowe.

Rozszerzyć `CozyVFXAndBubbleFactory`, `CozyVfxController`, `GardenActionMotes`, `WorldBubbleUI` i istniejące efekty pielęgnacji. Pooling 4 zestawów akcyjnych i limit 96 aktywnych cząstek w widocznym ogrodzie (zał.) jako początek testów; żadnych bezterminowych coroutine po zamknięciu panelu. Bąbelek nad obiektem ma raycast tylko na własnym obszarze, etykietę akcji i jeden odbiornik.

**P13A [PROPOZYCJA ASTRY] Reakcja rośliny bez twarzy, koszt S.** Po podlaniu 2° odchylenia łodygi przez 450 ms, 3 drobne rozbłyski kropli (zał.); bez zmiany bazowej transformacji. Przykład: widać, która rabata przyjęła wodę. Assety: istniejąca roślina i kropla, 0 generacji. Test: po 100 akcjach obrys i pozycja są identyczne z bazą.

**P13B [PROPOZYCJA ASTRY] Garnuszek tęczy, koszt M — zaktualizowane według koncepcji.** Po rzeczywistym przejściu deszcz→słońce w wybranym regionie zostaje źródłowa poprawa przyszłej jakości o jeden stopień. Dodatkowy garnuszek działa 20–40 min; roboczo 30 min (zał.). Przy odbiorze wybierz jawnie: 1 nawóz, 1 dostępne rzadkie nasiono albo 1 kroplę Rosy (zał. ilości); nie jest to płatne losowanie. Jeden weatherEventId daje jedną nagrodę, zapis przed animacją 900 ms. Fallback nie udaje realnego przejścia pogody; brak odbioru niczego nie odbiera ogrodowi. Powiadomienie wyłącznie opt-in i w globalnym limicie 2/dzień. Assety: istniejąca tęcza, garnuszek/pojemnik z Inbox, trzy ikony. Przykład: po deszczu graczka odbiera nawóz, a restart ani otwarcie wzgórza nie tworzy drugiego garnuszka.

## 14. Dźwięk, muzyka i haptyka

Punktem startowym są cztery MP3 w `Assets/Audio/Garden` i źródłowe 19 plików wykryte w `public/assets/audio` snapshotu. Historyczne „brakuje 15” wymaga porównania hashy i licencji; liczba plików nie jest liczbą unikalnych zdarzeń. Mapę zdarzeń wyciągnąć z `sfx.js`, nie podłączać każdego pliku do każdego kliknięcia.

| Zdarzenie | Materiał do ponownego użycia | Zasada miksu startowego (zał.) |
|---|---|---|
| Sadzenie/podlewanie/zbiór/odblokowanie | Obecne plant/water/harvest/unlock | Jedno zdarzenie logiczne, max 4 głosy razem, cooldown 80 ms |
| Otwarcie/zamknięcie/karta | open/close/page/tap | Krótko, ciszej od akcji, brak dźwięku na każdy frame ScrollRect |
| Sprzedaż/nagroda | coin/collect/chime | Jeden akcent na zbiorcze rozliczenie, nie po jednym na monetę |
| Budowa/naprawa | build i szelest istniejących źródeł | Synchronizacja z kontaktem narzędzia, nie z rozpoczęciem podejścia |
| Błąd/brak zasobu | error | Łagodny, opcjonalny; komunikat tekstowy wystarczy bez audio |
| Tło dnia/nocy | Istniejący ambient albo legalne CC0 | Dwie warstwy, crossfade 2 s, brak obowiązkowej muzyki |

Nie kopiować Web Audio jako rzekomego pliku muzycznego. Przenieść intencję warstw, a brak nagrania oznaczyć jako brak. Unity AI Sound Generator jest rezerwą dla potwierdzonych braków; cena do odczytu przed jobem, saldo po. Muzyka/SFX/haptyka mają niezależne przełączniki. Haptyka krótka przy zatwierdzeniu i ważnym odbiorze, nigdy ciągłe wibrowanie na każdej rabacie.

**P14A [PROPOZYCJA ASTRY] Tryb cichego wieczoru, koszt S.** Jednym przyciskiem SFX −6 dB, muzyka −10 dB, haptyka off (zał.), z zachowaniem poprzednich wartości do przywrócenia. Przykład: graczka bawi się obok śpiącej osoby. Asset: istniejący przycisk ustawień; animacja suwaka 150 ms. Nie opierać trybu wyłącznie na godzinie systemowej.

**P14B [PROPOZYCJA ASTRY] Oddech między akcentami, koszt S.** Ważny głos nagrody ścisza tło o 3 dB przez 400 ms (zał.), bez dokładania nowego dźwięku. Przykład: odblokowana altana ma czytelny jeden akcent. Zasób: istniejący chime. Test fizycznego głośnika i słuchawek; `AudioSource.isPlaying` nie dowodzi słyszalności. Akcent jest zsynchronizowany z istniejącym osiadaniem karty nagrody lub zakończeniem remontu; nie dodajemy osobnego długiego efektu wizualnego.

## 15. Architektura Unity i narzędzia edytora

Obecny silnik: Unity 6000.6.5f1, Built-in, legacy Input, uGUI. Nie planujemy migracji pipeline ani wejścia jako warunku dopracowania gry. `com.unity.2d.animation` już jest w wersji 16.0.1. `com.unity.purchasing` już jest w wersji 5.4.4. Nie instalować ich ponownie z promptu.

Zależności docelowe: dane → reguły C# → transakcja `NativeGarden` → zapis/zdarzenie → UI/animacja/audio. Reguły nie czytają klawiatury, Canvas ani SpriteRenderer; prezentacja nie zmienia bezpośrednio monet. Czas i RNG są wstrzykiwane do reguł. Wymagane adaptery: `IWeatherProvider`, `IPurchaseVerifier`, `ISaveStorage` — to kontrakty planowane, nie istniejące klasy. Nie tworzyć interfejsów dla każdej małej funkcji bez potrzeby.

| Istniejące narzędzie | Rozszerzenie | Dowód |
|---|---|---|
| `ProjectAuditorWindow` | Manifest źródeł, stan alpha/rozmiaru, brakujący asset i licencja jako osobne pola | Raport JSON/CSV i ręczna kwalifikacja, bez „AI oceniło 100%” |
| `SceneAutoFixer` | Tryb dry-run, allowlist, blokada 6/36/stołu, kopia wartości przed zmianą, test ponownego uruchomienia | 0 zmian chronionych obiektów; identyczny wynik drugiego Apply |
| `CozyAssetPostprocessor` | Profile importu per rodzina; bez globalnej zmiany pivotów i PPU | Diff importerów wyłącznie dla paczki |
| `CozyRigAndAnimationBuilder`, `CozyLayeredRigBuilder` | Właściciel bindingów, rezerwacje stacji, łączenia bez szwów, przerwania | A/B klatek + 3 pętle i test disable |
| `CozyStationLayerBuilder` | Rezerwacja i kanapkowa prezentacja stacji, bez przestawiania stołu | Ręce przed/za blatem według czynności |
| `CozyVFXAndBubbleFactory` | Bez twarzy, pooling, emisja z eventów, dostępność | Zero wypłat przez efekt i stabilny limit cząstek |
| `GardenSpriteAtlasPrebuild` | Grupy UI/NPC/dekoracje, wyłączenie zależnych od lokalnych UV kwiatów do czasu adaptacji shaderów | Atlas raport + Frame Debugger + porównanie wyglądu |
| `EmberLibraryWindow` | Menu „Ogrodek AI/Import Ember 2D do Inbox”: cały zatwierdzony katalog, manifest źródła i GUID, wznowienie/dry-run, identyczny hash bez kopii | T06: około 700 logicznych assetów, także gałęzie i PR #714; żadnych zmian chronionej sceny |
| T49 — importer masek / shader | Konwersja kolejki 762 pozycji .rgba/.mask do PNG według wymiarów i kanałów; tint-mask dla Built-in, osobne kolory dachu/ścian/roślin | Porównanie referencyjnych pikseli i maska nie zmienia konturu/alfy |
| `GardenLiveObserver` | Bounded próbka i jednoznaczne metadane nagrania | Rozdzielić metryki transformów, film i wynik urządzenia |
| Brakujące narzędzie UI | Najpierw wyszukać `CozyUIGenerator`; jeśli faktycznie brak, mały instalator istniejącej nawigacji | Nie przebudowuje wszystkich okien przy każdym uruchomieniu |

Sceny, prefaby, kontrolery i klipy zmieniać przez API edytora i C#, nigdy ręcznie jako YAML. Zmiana dokumentacji nie jest zgodą na uruchomienie wszystkich instalatorów ze starego promptu. Jeden wykonawca kontroluje otwarty Editor. Zadanie kończy się zapisem zmian poza Play Mode, z profilem QA i dowodami zgodnie z r.18.

## 16. Dane i port logiki z wersji webowej

Bank źródłowy to snapshot `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`, nie dowolny aktualny master. Główny lokalny webowy Git root to `C:/Users/kretowicz_k/Desktop/gra`, z aplikacją w `ember-isles`; odczyt wskazał branch `claude/jolly-euler-gogz3h` i HEAD `febcb7994340bce8cb25169780e2aa996a8fde57`. Pełniejszy klon ma root `C:/Users/kretowicz_k/.gemini/antigravity/scratch/ember-isles`, HEAD `9bfb993bac436ba34cd1c20e40f05d7a781e5464`. Żaden z nich nie jest aktualnym projektem Unity.

Kolejność portu: istniejąca uprawa i progresja — audyt braków, potem tutorial/sprzedaż, źródłowe materiały i koszty, pogoda, urządzanie/dom/szklarnia, zadania i dialogi, przetwórstwo, mapa i wydarzenia, nowe miejsca. Nie przenosić DOM, Three.js, starego RTS, modeli 3D, WebView, zakładek PWA ani automatycznie wszystkich 411 niescalonych branchy z raportu.

Grok Build (zapas: Cursor) portuje czystą logikę, a Codex 1 integruje w Editor. T50 przenosi około 200 źródłowych plików testowych do UTF; T51 korzysta z `src/core/garden/plural.js` i stringów PL. Każdy moduł otrzymuje tabelę: źródłowy commit i hash → publiczne operacje → wejścia → wynik → skutki uboczne → zapis → UI → przypadki błędne → test zgodności. Eksporter tworzy JSON; C# importuje do istniejących danych/ScriptableObject. Zewnętrzne ID są niezmienne i niezależne od polskiej nazwy. Zmiana nazwy róży nie może zerwać zapisów. Wcześniejsza implementacja `GardenCultivationRules` i Mądrości nie jest brakiem tylko dlatego, że starszy raport nazywa ją „niepodpiętą”.

Golden trace zawiera początkowy stan, listę akcji z UTC/seedem, stan końcowy i zdarzenia ekonomiczne. Porównanie JS↔C# sortuje mapy, normalizuje typy liczb i definiuje tolerancję wyłącznie dla rzeczywistych zmiennoprzecinkowych pól. Pieniądze, liczba przedmiotów, ID i nagrody muszą zgadzać się dokładnie. Każde celowe odejście (D09, brak kary za przerwę) ma test nowej reguły i notatkę różnicy, zamiast udawania 1:1.

W tej paczce wykonano eksport 66 roślin, 100 poziomów, sezonów, domów, parcel, szklarni, 6 minigier i konfiguracji reklam oraz porównanie liczby ID i pięciu kluczowych pól z `GardenRulesSource.json`: bez różnic. Nie jest to pełne 1476-testowe sprawdzenie portu. JSON podaje hashe źródeł, skrypt `narzedzia/eksport_danych.mjs` pozwala odtworzyć tabele.

## 17. Zapis, czas, chmura i backend

### 17.1 Lokalny zapis i przerywanie

Rozszerzyć `GardenSaveRepository`, który już ma schema 5, `.tmp`, `.bak`, walidację i odrzucanie przyszłej wersji. Kolejność zapisu: zablokuj ponowne wejście → utrwal niezmienny snapshot stanu → serializacja do `.tmp` → flush → odczyt/walidacja JSON i SHA256 → atomowa podmiana lub wspierany na platformie wariant → zachowaj poprawny backup. Hash służy wykrywaniu uszkodzeń, nie dowodzeniu uczciwości klienta. Nie nadpisywać ostatniej dobrej kopii backupem uszkodzonego pliku.

`OnApplicationPause(true)` już istnieje. Dodać deduplikowaną obsługę utraty fokusu, bez dwóch równoległych zapisów tej samej rewizji. W tle nie odtwarzać długiej historii czasu. Po każdej transakcji trwały stan zawiera cycleId/operationId/claimedId. Utrata procesu podczas lotu plonu nie oznacza ponownego zarobku. Nie opierać bezpieczeństwa wyłącznie na `OnApplicationQuit`, bo telefon może go nie wywołać.

Migracje są jednokierunkowe i testowane dla wszystkich rzeczywiście użytych starych wersji. Przyszły schema wyświetla informację o nowszej wersji gry, bez resetu. Nie usuwać roślin z profilu tylko dlatego, że bieżący katalog UI ich nie pokazuje. Zmiana v1 do 24 pól nie przycina profilu testowego/legacy z większą liczbą; mapuje pola do zachowanej dodatkowej strefy do decyzji migracyjnej.

### 17.2 Catch-up

Próg planowany: do 15 min wykorzystać istniejące kroki 5 s, lecz również z limitem czasu pracy na klatkę; powyżej 15 min segmentować historię po zmianie pogody, fazy, wilgotności, stresu i końcu procesu. Źródłowe 24 h to 17 280 kroków, a limit 72 h to 51 840 — nie wykonywać tego synchronicznie przy starcie.

Najpierw wdrożyć bezpieczny chunked wariant: budżet 2 ms pracy CPU/klatkę (zał.), snapshot wejściowy, zapis kursora i wersji reguł, niezmienny RNG. Dopiero segmenty bez progów/losowania można zastąpić analityczną całką, jeśli wynik odpowiada krokowemu oracle. Przy losowych zdarzeniach nie zastępować wielu prób jedną „średnią”. UI może pokazywać ogród w trybie „Ogród budzi się” z blokadą sprzecznych transakcji; anulowanie/wznowienie zachowuje cursor.

Po więcej niż 72 h przeliczyć źródłowo ograniczony wzrost, zapewnić darmowy ratunek i przesunąć bezpiecznie checkpoint czasu tak, aby restart nie naliczył okresu ponownie. Cofnięcie zegara daje delta 0 i nie cofa postępu; duży skok w przyszłość nie przyznaje dochodu. Premiowe uprawnienia używają podpisanego czasu serwera, lecz ogród offline nadal działa.

### 17.3 Odzyskiwanie i usługi

Chmura to rozszerzenie lokalnego zapisu, nie wymagane logowanie na wejściu. Adapter sprawdza istniejącą sesję platformy; natywne logowanie może wymagać interakcji i nie wolno obiecać zawsze „cichego” przebiegu. Game Center i Sign in with Apple są różnymi rozwiązaniami; wybór poprzedza integrację. Android korzysta z odpowiedniego adaptera Google Play Games. Odzyskanie między iOS a Androidem wymaga jawnego powiązania tożsamości, nie wynika automatycznie z dwóch platformowych kont.

Snapshot chmury: profileId, revision, parentRevision, schema, rulesVersion, payloadHash, serverReceivedAt. CAS po revision zapobiega nadpisaniu nowszego zapisu. Konflikt to wybór całego ogrodu z datą i podglądem, z kopią obu wersji; **nigdy suma monet**. Zakupy są odtwarzane z serwera sklepu niezależnie od wyboru zapisu. Operacje transferu/deletion mają idempotency key.

Docelowe trzy wąskie endpointy: pogoda według regionu/cache; weryfikacja zakupów; wersjonowana konfiguracja flag. Cloud save można dodać przez posiadane i skonfigurowane usługi; ich aktywacja, quota i koszty są do sprawdzenia, nie założeniem darmowego działania. Secret dostawcy wyłącznie po stronie serwera. KV z ewentualną spójnością nadaje się na cache pogody, nie na jedyny rejestr wydanych uprawnień. Dla zakupów wymagany atomowy zapis transakcji i unikalny purchaseToken/transactionId.

Timeout, rate limit, alert wydatków, backup konfiguracji i instrukcja awarii są obowiązkowe. „Serverless” oznacza mniejsze utrzymanie, a nie zerową odpowiedzialność. Pierwszy wycinek działa w całości bez backendu. Pogoda zastępcza i ostatnia poprawna konfiguracja pozwalają grać przy awarii usług.

## 18. Testy i bramki jakości

T50 dostarcza Unity Test Framework EditMode/PlayMode: manifest JS plik→test→przypadki→odpowiednik C#, fixtury i różnice zatwierdzone Aktualizacją 14.10. Około 200 oznacza pliki źródłowe z raportu, nie 200 dowolnych nowych asercji. Przed 1.0 portowane i uruchomione są wszystkie przypadki dotyczące jej zakresu; pozostałe przechodzą wraz z systemami po premierze. T51 dodaje odmianę PL i testy liczb, T49 maski i obraz.

Pełna instrukcja: [QA i odbiór](06_QA_I_ODBIOR.md). Statusy rozdzielić: `ZAPLANOWANE`, `ZAIMPLEMENTOWANE`, `SPRAWDZONE-EDITOR`, `SPRAWDZONE-URZADZENIE`, `ZAAKCEPTOWANE`. Wynik historyczny to osobne pole z datą i commit/hash, nigdy nowy PASS.

| Bramka | Wymagany wynik |
|---|---|
| G0 — bezpieczeństwo | Chroniona scena i normalny profil nienaruszone; znany punkt startowy i aktualne instrukcje |
| G1 — poprawność | Kompilacja, reguły, migracje, idempotencja, source parity dla zmienianego zakresu |
| G2 — obraz i ruch | Basia A/B, 3 pętle każdej zmienianej czynności, zero szwów/kolizji w kluczowych klatkach |
| G3 — dotyk i UI | 390×844 i 540×960 + szerokości 320/375 i tablet 4:3; duży tekst, reduced motion, safe area |
| G4 — urządzenie | Fizyczny Android, następnie iPhone: dotyk, audio, pauza/kill/restart, 20 min stabilnej sesji |
| G5 — produkt | 5 docelowych osób (zał.), 4/5 kończą pierwszą sprzedaż bez pomocy prowadzącego |
| G6 — wydanie | Zielone CI dla właściwego commita, licencje, sklepy, migracja, zgoda właściciela na konkretny build |

Na Linuxie bez GPU można kompilować, uruchamiać czystą logikę i wspierane testy batchmode. Nie można na tej podstawie odhaczyć wyglądu, słyszalności, animacji w finalnej klatce i telefonu. Kontrola obrazu ma maskę chronionych obiektów oraz dokładnie ustawiony czas/seed; zwykły globalny pixel-diff przy poruszającym się motylu daje fałszywe alarmy.

## 19. Wydajność, atlasowanie i urządzenia

Profilować aktualny Built-in przed zmianą architektury. `PaintedPlant` i `QuietGround` używają lokalnych UV; ślepe spakowanie do atlasu może zmienić kołysanie, maskę i teksturę. Pierwsze grupy atlasów: UI, NPC, dekoracje, osobno zwierzęta. Kwiaty dopiero po dodaniu rect UV/remapu i porównaniu faz; poprawność rysunku ważniejsza od mniejszej liczby draw call.

66×6 to 396 logicznych kombinacji stanu gatunku (nie liczba unikalnych plików). Wspólne seed/sprout i warianty tint mogą zmniejszyć pamięć, ale nie mogą zastąpić unikalnego zaakceptowanego kwiatu. Użyć spisu source ID → sprite/maska/pivot/atlas. ASTC testować dla świata na urządzeniach, a dla ikon/tekstu/obrysu zachować jakość; nie narzucać jednego bloku kompresji wszystkim obrazom. Mipmapy zależą od faktycznego oddalenia kamery; UI zwykle nie korzysta z nich tak samo jak świat.

Cele startowe `(zał.)`: reakcja na dotyk <100 ms P95, p95 klatki aktywnej ≤20 ms na wybranym telefonie przy 60 Hz, brak stałego GC z idle, brak rosnącej pamięci w 20-minutowym obiegu okien. Budżet pamięci ustalić po profilerze bazowym; wstępny cel <350 MB całego procesu jest hipotezą, nie obietnicą. Pakiety nieużywane audytować oddzielnie, bez hurtowego kasowania zależności.

Polityka FPS: 60 podczas dotyku, przewijania i pełnej czynności; po 5 s bezczynności 30, jeśli nie trwa animacja wymagająca płynności. Ruch ma używać deltaTime, nie liczby klatek. Telefony mogą wymuszać inny osiągalny dzielnik odświeżania; `targetFrameRate` jest celem, nie pomiarem. [Dokumentacja Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-targetFrameRate.html).

URP/SRP Batcher pozostają opcjonalnym eksperymentem L po pomiarze, z pełnym A/B shaderów i świateł. Nie planować migracji dla samej nazwy w starym prompcie.

## 20. Buildy, dystrybucja i wydanie

Ostatni opisany APK ARM64 0.1.0 z 13.10 nie zawiera późniejszych zmian. Nowy build musi mieć wersję, commit, hash pliku i listę testów. Lokalny Windows służy Editorowi/Androidowi. iOS wymaga właściwego środowiska macOS/Xcode i podpisania; wskazane w prompcie Codemagic/Unity Build Automation są opcjami do sprawdzenia dostępności i kosztu, nie potwierdzonym darmowym zasobem. Nie kupować abonamentu w ramach planowania.

Sekwencja: development APK na fizyczny Android → wewnętrzny podpisany AAB do Play Internal Testing → build iOS i TestFlight → beta z docelowymi odbiorczyniami → kandydat 1.0. Dla każdego kroku test świeżej instalacji, aktualizacji poprzedniego profilu, offline, tła, wymuszonego zamknięcia i odmowy uprawnień. Lista target SDK/Billing/Xcode wymaga odświeżenia z oficjalnych wymagań przed wydaniem; nie zamrażamy w dokumencie niezweryfikowanego numeru.

Materiały sklepu: prawdziwe kadry z aktualnego builda, opis rzeczywistych funkcji, jasne IAP i reklamy, dane kontaktowe, polityka prywatności, ocena wieku. Nie promować niedostępnej oranżerii filmem z makiety. Wersja do recenzji ma działające usługi i instrukcję dojścia do wszystkich sprawdzanych funkcji.

**P20A [PROPOZYCJA ASTRY] Pakiet odbioru jednego builda, koszt S.** Folder zawiera instalator/hash, 5-minutowe nagranie i checklistę 10 najważniejszych działań (zał.). Przykład: właściciel otwiera dokładnie tę wersję, którą ogląda reviewer. Assety: istniejące kadry; animacja w filmie pochodzi z gry, bez renderowania reklamowej fikcji. Korzyść: brak mylenia starego APK z aktualnym kodem.

**P20B [PROPOZYCJA ASTRY] Stopniowe udostępnienie, koszt M.** Po wewnętrznych testach: mała grupa, obserwacja 48 h, większa po kolejnych 72 h (zał.). Konkretne narzędzie rollout zależy od sklepu; nie obiecywać przywrócenia starszego binarium na iOS. Wyłączalne flagi nowej funkcji i zgodny zapis pozwalają ograniczyć problem. Materiały: istniejący ekran pomocy i log wersji, bez nowych grafik; potwierdzenie aktualizacji korzysta z krótkiego przejścia modala 180 ms (zał.) i respektuje reduced motion. Przykład: graczka z pierwszej grupy zgłasza błąd pasieki; rozszerzenie udostępniania czeka, a jej podstawowy ogród działa nadal. Weryfikacja: próbne wyłączenie funkcji i migracja poprzedniego profilu przed szerszą publikacją.

## 21. Aktualizacje i obsługa po wydaniu

Jedna paczka treści naraz: dane → test w poprzednim profilu → feature flag → aktywacja. Zmiany cen mają rulesVersion i nie modyfikują rozpoczętej transakcji; ważne procesy kończą się według swojej wersji reguł. Zadania okresowe mają fallback przy braku sieci i tolerują zmianę strefy czasowej bez dwukrotnego odbioru. Wyłączenie wydarzenia nie usuwa zdobytych rzeczy.

Obsługa: „Zgłoś problem / Kopiuj ID wsparcia” kopiuje pseudonimowy identyfikator, wersję aplikacji i platformę; nie pełny save, token zakupu ani GPS. Użytkowniczka świadomie wybiera wysłanie diagnostyki. Support ma procedurę utraty zapisu, nieodtworzonego zakupu, błędu grafiki i wycofania zgody. To plan procesu; w tym zadaniu nie wysłano żadnych wiadomości.

**P21A [PROPOZYCJA ASTRY] Sezonowa paczka z istniejących grafik, koszt M.** Co 4 tygodnie (zał.) jedna mała opowieść, 3 dekoracje i 1 kolekcja, wyłącznie jeśli mieszczą się w mocy produkcyjnej. Przykład: jesienny wianek i skrzynia zbiorów już istnieją w repo. Animacja montażu 600 ms; brak nowej waluty i deadline usuwającego dostęp na zawsze. Korzyść: regularność bez rozrastania zespołu.

**P21B [PROPOZYCJA ASTRY] Tryb ratunkowy funkcji, koszt M.** Konfiguracja może wyłączyć nowe wydarzenie lub zakup, ale nie zapis lokalny i podstawową pielęgnację. TTL konfiguracji 24 h (zał.), ostatnia poprawna wersja i bezpieczny default offline. Przykład: zepsute zadanie pasieki znika, miód graczki zostaje. Asset: istniejący toast, animacja 180 ms; test poprawności bez zdalnej sieci.

## 22. Dostępność i polska lokalizacja

Tekst prosty i krótki: „Podlej”, „Zbierz”, „Brakuje 2 desek”, „Roślina odpoczywa”. Bez „claim”, „inventory”, „craft”, „lvl”, „Goi!” i błędów z referencji. Liczby i odmiana: 1 deska, 2 deski, 5 desek; 12/22/112; format ceny z walutą dostawcy. Tabele stringów mają stabilne ID, parametry i kontekst ekranu. T51 wyciąga stringi do tabeli PL i przenosi `src/core/garden/plural.js` oraz `tests/plural.test.js`. Przed dołożeniem Unity Localization sprawdzić istniejącą tabelę/adapter; użyć darmowego pakietu, jeśli nie ma rozwiązania. Bez tworzenia angielskiej wersji w tej karcie.

Kontrast sprawdzić na realnym kremowym tle i w stanie disabled. Kolor nie jest jedyną informacją: wilgotność ma liczbę/etykietę, błąd tekst i ikonę, wybrany przycisk obrys. Duży tekst nie ucina nazw gatunków i nagród. Przy reduced motion znikają skoki, drgania i loty kamery, lecz pozostaje krótkie potwierdzenie działania. Dźwięk nie jest warunkiem zrozumienia minigry i brania ryby.

Dostępność ekranów natywnych/czytników w Unity trzeba sprawdzić na urządzeniu; samo istnienie pakietu `com.unity.modules.accessibility` nie oznacza działającego VoiceOver/TalkBack. Dla nieobsługiwanej części gry zapewnić przynajmniej pełne podpisy, alternatywę dużych przycisków i brak precyzyjnych gestów wymaganych do podstawowej pętli.

## 23. Pochodzenie zasobów, prywatność i formalności

Każdy użyty asset ma manifest: ID, oryginalna ścieżka/commit/hash, twórca lub generator i data, dowód uprawnienia/licencja, plik źródłowy referencji, modyfikacje, zastosowanie, status odbioru. Audyt obejmuje wszystkie aktualne 524 PNG w ImportedEmber/Art, audio, fonty i kolejne importy. Biblioteka 1316 kandydatów jest listą plików, nie licencją ani 1316 unikalnymi gotowymi rzeczami.

Nie wolno przypisać CC0 tylko dlatego, że poprzedni raport tak nazwał folder. Znaleźć konkretny tekst licencji i mapowanie do pliku. Brak pochodzenia = wykluczenie z wydania do wyjaśnienia, ale nie konieczność natychmiastowego wygenerowania zamiennika. Klip odrzucony przez filtr Kling nie jest sam w sobie dowodem naruszenia praw Basi. Utrzymujemy własną tożsamość postaci z referencji i kontrolujemy pochodzenie.

Gra nie generuje AI na telefonie. Narzędzia edytorowe i rejestr pochodzenia pozostają po stronie produkcji; sprawdzić, czy żaden pakiet narzędziowy nie wnosi niepotrzebnego runtime do builda. Użytkowniczka nie otrzymuje fałszywej obietnicy rozmowy z AI NPC, jeśli dialogi są napisane wcześniej.

Dane minimalne: region zamiast historii GPS, identyfikator profilu i transakcji, ustawienia zgód, dobrowolna diagnostyka. Konto jest opcjonalne dla lokalnej gry. Gdy powstaje konto, zapewnić usunięcie z aplikacji i właściwy kanał internetowy wymagany przez Google; oddzielić „Usuń lokalny ogród” od „Usuń konto i dane”. Dwa etapy potwierdzenia pokazują konsekwencje bez utrudniania rezygnacji. Usunięcie konta nie anuluje automatycznie subskrypcji sklepowej — potrzebne jasne odesłanie do jej zarządzania. [Apple](https://developer.apple.com/app-store/review/guidelines/), [Google](https://support.google.com/googleplay/android-developer/answer/13327111).

UMP uruchamia aktualizację statusu i wymagany formularz przed żądaniem reklam; udostępnić ponowną zmianę wyborów. ATT tylko jeśli aplikacja faktycznie prowadzi tracking wymagający tej zgody; odmowa nie blokuje ogrodu. Obecność reklam nie oznacza automatycznie, że każdy użytkownik zawsze musi zobaczyć ATT. [Google UMP](https://developers.google.com/admob/unity/privacy), [Apple privacy](https://developer.apple.com/app-store/user-privacy-and-data-use/).

## 24. Ryzyka i sposób ich ograniczenia

| Ryzyko | Wczesny sygnał | Działanie i właściciel |
|---|---|---|
| Sprzeczne prompty | Powrót avatar/buziek/cen 150 | T01, decyzje D01–D20, reviewer blokuje regresję |
| Zmiana zaakceptowanych kwiatów | Diff transformów/importerów poza paczką | T02, protected GUIDs, dry-run i rollback konkretnego narzędzia |
| Utrata niecommitowanej pracy | 390 dirty wpisów, scena otwarta przez inne zadanie | Snapshot i uzgodnienie jednego właściciela Editor; bez reset/clean |
| Fałszywe „gotowe” | PASS bez commita, filmu lub urządzenia | Oddzielne statusy i evidence.json |
| Koszt assetów bez potrzeby | Nowy obraz mimo istniejącego w planszy | Najpierw lookup source/hash; budżet importu 0 |
| Słabe animacje z dobrym JSON | Szew dłoni mimo poprawnej liczby klatek | Gemini ocenia realne wideo, właściciel A/B |
| Niejasna licencja | unknown/pending w manifeście | Wykluczenie z release, dokument pochodzenia |
| Nadmiar systemów | Nowa lokacja przed działającą sprzedażą | Limit WIP i bramka G5 przed rozszerzaniem |
| Wydajność przy powrocie | Długa klatka na settle/save | Chunked catch-up i test 72 h na telefonie |
| Backend/koszty | Założenie darmowego API i usług | Quota/alerty, fallback, odrębna decyzja przed komercjalizacją |
| Duplikacja nagród | Animacja/odtworzenie callbacku wypłaca drugi raz | OperationId i jeden commit stanu |
| Wersja danych | Branch ma inne ceny niż eksport | Przypięty commit/hash, jawna migracja |

## 25. Ludzie, modele, interfejsy i limity

Nie uruchamiać wszystkich posiadanych kont jednocześnie. Rdzeń pracy: właściciel produktu + jeden koordynator + jeden autor reguł + jeden autor sceny/UI + niezależny reviewer. Role mogą następować po sobie na tej samej maszynie. Konta zapasowe są ciągłością pracy przy legalnym dostępie, a nie sposobem obchodzenia blokad narzędzia. Nazwy modeli z promptu to profile planu; dostępność konkretnej usługi przed wykonaniem trzeba potwierdzić.

| Kod roli | Konkretne przypisanie | Moc | Własność i zamiennik |
|---|---|---|---|
| K | Grok Bot koordynator, Linux bez GPU; rzeczywisty model Bot wpisać z konfiguracji | średnia, jeśli wspierana | Kolejka, blokady, Git/LFS, CI i scalanie nowych PR-ów po odbiorze; nie operuje lokalnym Editor |
| C | Codex 1, `gpt-6.1-sol` przez Codex CLI lub potwierdzony kcode | średnia (`medium`) | **Jedyny operator Editor/Unity CLI**: sceny, import, UI, instalatory, build; Codex 2/3 tylko zapas przy limicie |
| H | Codex 1, `gpt-6.1-sol` | wysoka (`high`) / maksymalna (`max`) według karty | Trudny rig, shader/integracja, zapis i analiza; wspólna blokada Editor z C, bez równoległego drugiego operatora |
| V | Codex 1 w Editor; Grok Build (zapas: Cursor) przygotowuje kod w rozłącznych plikach | wysoka dla ruchu, średnia layout | Grok Build jest autorem kodu/krzywych i portu (Cursor tylko w zastępstwie); zastosowanie oraz podgląd w Editor wykonuje Codex 1 |
| G | Grok Build CLI — główny autor; Cursor Pro wyłącznie zastępczo/pomocniczo, gdy Grok Build niedostępny (wtedy `gpt-6.1-sol`, jeśli dostępny); model Grok z konfiguracji | średnia port/testy; wysoka/max trudny czas/zapis | JS→C#, dane, testy UTF i lokalizacja; brak sterowania Editor |
| R | Codex do czwartku 15.10 w osobnym kontekście; od piątku 16.10 Claude, faktyczny model z selektora | wysoka, jeśli wspierana | Review PR i polskich tekstów. Jeżeli Claude nadal niedostępny, ciągłość review przez Codex; konta 2/3 nie są stałymi autorami |
| M | Gemini: analiza filmu; opcjonalnie Gemini 4 Argon Canvas w przeglądarce, obsługiwany ręcznie przez właściciela | wysoka analiza, jeśli wspierana | Ocena prawdziwego nagrania i opcjonalne szkice/prototypy Canvas, bez sterowania Unity |
| A | Unity AI GPT Image 1.5 / generator 2D oraz Unity Sound Generator | generator bez effort | Potwierdzone braki po Inbox; natywne animacje NPC, testy, maski i kod = 0 kredytów |
| O | Właściciel | nie dotyczy | Odbiór, telefon, opcjonalne zadania Canvas, ceny i decyzje produktowe |

Każda karta zapisuje rzeczywisty model/interfejs/effort. Nie wymyślać nazwy modelu Grok/Claude/Gemini; odczytać ją w posiadanym narzędziu. Codex 2 lub 3 może przejąć rolę Codex 1 dopiero po zatrzymaniu poprzedniego operatora i przekazaniu blokady oraz stanu sceny. Terminy review wynikają z daty 14.10.2026; dostępność konta Claude sprawdzić 16.10.

Figma/Stitch do potrzebnych porównań układu, Antigravity jako istniejące IDE/klon; Jules tylko odizolowana czysta logika. Cursor jest zastępczym/pomocniczym narzędziem portu, używanym gdy Grok Build jest niedostępny. Jeżeli potrzebny szkic układu, interaktywny prototyp karnetu/Klubu albo tablica rozmieszczenia dekoracji, koordynator wystawia właścicielowi kartę Canvas: cel, lokalne referencje, paleta, lista stanów i wynik do eksportu (HTML/PNG/SVG + oryginał). Karta jest **opcjonalna**: właściciel realizuje ją ręcznie w Gemini 4 Argon w przeglądarce, gdy ma czas; brak wyniku Canvas nie blokuje żadnej karty T. Karta nie zastępuje istniejących assetów i nie dotyka Unity; wynik ocenia Gemini, kod integruje G, a Editor obsługuje Codex 1.

Budżet Unity AI według Aktualizacji 14.10: **1000 początkowo = 3 zużyte + 997 pozostałe**. Wszystkie pozycje to limity kredytów, nie ceny jednostkowe generatora i nie polecenie wydania. Saldo planu 997 jest wskazaniem właściciela; konto nie było odpytane podczas edycji. Liczbę prób i wycenę odczytać przed jobem. Najpierw import, potem wykaz braku. Kredyty niewykorzystanej pozycji zostają w rezerwie; bez dokupowania.

| ID | Pozycja | Kredyty | Etap |
|---|---|---:|---|
| A01 | Już zużyta ikona | 3 | rozliczone |
| A02 | Brakujące części rzeczywistych NPC i rekwizyty | 80 | 1.0 |
| A03 | Pies i inne zwierzęta: tylko wykazane luki części | 60 | 1.0/aktualizacje |
| A04 | Brakujące fazy roślin po importach | 90 | 1.0/aktualizacje |
| A05 | Sprite’y VFX i próbki pętli ambientowych; animacja natywna | 70 | 1.0/aktualizacje |
| A06 | Naprawdę brakujące ikony pogody/nowych akcji | 40 | 1.0 |
| A07 | Sezonowe kosmetyczne części stylów domu/szklarni | 120 | po premierze |
| A08 | Brakujące części nowych miejsc: młyn/herbaciarnia/polana | 140 | po premierze |
| A09 | Potrzebne SFX bez odpowiednika w istniejącym audio | 50 | 1.0 |
| A10 | Ambient dnia/nocy oraz krótkie podkłady | 80 | 1.0/aktualizacje |
| A11 | Kontrolowane poprawki i odrzucone próby powyższych pozycji | 70 | według potrzeby |
| A12 | Rezerwa niewydawana bez wykazanego braku | 197 | rezerwa |
| A13 | Natywne animacje NPC/UI/roślin, rig i krzywe | 0 | 1.0 |
| A14 | Import około 700 assetów, 762 maski, kod, testy i PL | 0 | 1.0/aktualizacje |
| Razem | Rozliczony pełny budżet | 1000 | 3 zużyte, 997 pozostałe |

Animacje ludzi i zwierząt powstają natywnie w Unity za 0 kredytów. A05 finansuje wyłącznie potrzebne obrazy/warstwy do efektów, które potem animuje kod lub Animator; nie finansuje Kling ani generowanego filmu postaci. Istniejących assetów nie odtwarzamy tylko po to, żeby wykorzystać pulę. Rezerwa 197 chroni odbiór i nieprzewidziane braki. [Rejestr budżetu](dane/budzet-unity-ai.csv).

Sugestie dodatkowe (opcjonalne): brak wymaganych płatnych narzędzi artystycznych. Ewentualne opłaty sklepów, podpisu i komercyjnej pogody są kosztami wydania, wymagają oddzielnej decyzji; nie chowamy ich pod hasłem „darmowy plan”.

## 26. Zadania wykonawcze i przekazywanie pracy

Pełne karty z plikami, modelem i odbiorem są w [planie wykonawczym](03_PLAN_WYKONAWCZY.md). Nie należy traktować rozdziałów biblii jako 30 równoległych zleceń. Jedna aktywna karta odpowiada jednemu branchowi i jednemu PR-owi. Koordynator nadaje zakres, autor realizuje i zapisuje dowód, reviewer ocenia, właściciel zatwierdza widoczny efekt oraz merge.

Pierwsza kolejka: T00 → T01 → T02 → **T06 masowy Inbox → T49 maski** → T03 → T04 → T05 → T07–T12 → T13–T15 → T50 dla zakresu 1.0 → T16 → T17. Następnie zakres F2, T51 lokalizacja i **T45 łowienie**, playtest T40, optymalizacja/usługi premiery i T42. T29/T33/T38 oraz T44/T46–T48 są aktualizacjami po premierze. Zapis T15 nie dzieli równoległego zapisu `NativeGarden.cs` z T03.

Gotowy prompt wejściowy, szablon zadania i raportu: [instrukcje](04_INSTRUKCJE_DLA_AGENTOW.md). Każde zadanie ma warunek „nie ruszaj” i rollback. Karta nie jest zakończona, dopóki nie ma pełnej integracji z zapisem i UI, jeśli funkcja jej wymaga.

## 27. Harmonogram i zależności

Harmonogram dotyczy wyłącznie zamkniętego zakresu 1.0 z r.10: cel **4–6 miesięcy, około 16–24 tygodnie (zał.)**, przy regularnej pracy około 5 dni tygodniowo, portowaniu przez Grok Build (zapas: Cursor) i jednym operatorze Editor. Przeliczyć po pierwszych trzech kartach i G4. Pełna wizja z 66 gatunkami, Klubem i wszystkimi miejscami nie jest objęta tą datą.

| Faza | Zakres | Orientacyjny wysiłek | Warunek wyjścia |
|---|---|---|---|
| F0 — zgodny punkt startowy | T00 repo/LFS/CI, T01–T06, T49: pełny Inbox i maski | 2–3 tygodnie (zał.) | Chroniona scena, brak awatara, manifest około 700 assetów |
| F1 — dopracowany ogród | T07–T17, zakres MVP T50 | 4–5 tygodni (zał.) | Działająca pierwsza pętla i G0–G4 |
| F2 — pełna alpha | T18–T28 w zakresie MVP, T45 łowienie i T51 PL | 5–7 tygodni (zał.) | 22 gatunki, 24/4 pola, dom L2, 6 rozdziałów i łowienie |
| F3 — beta i pierwsze rozszerzenie | T30–T32/T34 w zakresie MVP, T40; T29/T33 dopiero po premierze | 2–3 tygodnie (zał.) | G5, dostępność, pies, podstawowy rytm tygodnia |
| F4 — usługi i publikacja | T35–T37/T39/T41/T42 dla 1.0; T43 przygotowanie obsługi | 3–5 tygodni (zał.) | Zakupy nawozu/stylu, jedna reklama, privacy, Android/iOS, G6 |
| F5 — pozostałe lokacje i rozwój | T29/T33/T38, pozostałe zakresy T18–T37, T44/T46–T48 | Po premierze, wycena osobnych aktualizacji | 40 pól, Karnet, Klub, kolejne style i miejsca |

Nie sumować tych zakresów jako obietnicy: część prac może się pokrywać, artystyczne poprawki i konta sklepów mogą je wydłużyć. Pierwszy użyteczny efekt ma powstać w F0/F1, a nie po ukończeniu wszystkich nowych miejsc. WIP: maks. 2 zmiany kodu w rozłącznych plikach, 1 zmiana sceny, 1 kolejka review. Zależności i blokady są ważniejsze od kalendarza.

## 28. Playtesty i pomiary sukcesu

Pięć osób z grupy 30–65+ (zał.), w tym co najmniej dwie z małym doświadczeniem w grach na telefonie. Właściciel zaprasza i ustala zgodę na nagranie; agent nie wysyła zaproszeń bez polecenia. Zadania: posadź/podlej/zbierz/sprzedaj, znajdź zadanie Basi, rozbuduj o parę, wróć po przerwie, ustaw duży tekst, wycisz, odzyskaj zapis w kontrolowanym scenariuszu.

Mierzymy ukończenie bez podpowiedzi, pomyłki dotyku, czas odnalezienia przycisku, czytelność stanu roślin i subiektywne poczucie spokoju. Cel roboczy: 4/5 pierwszych sprzedaży bez pomocy; ≤1 przypadkowy zbiór na 50 interakcji; 4/5 rozumie różnicę wody i Rosy (zał.). Słowa użytkowniczek ważniejsze niż automatyczna ocena estetyki.

D1/D7 retencja, długość sesji i konwersja zakupów wymagają realnych danych oraz odpowiednich podstaw prywatności; nie wpisujemy fikcyjnego 40% jako osiągnięcia. Pierwsze testy mogą mieć ręczne anonimowe notatki. Sukces animacji: osoba rozpoznaje konkretną czynność NPC bez podpisu; nie tylko deklaruje „coś się rusza”.

## 29. Rejestr propozycji Astry

Propozycje są rozwinięte w swoich rozdziałach, z regułami, liczbami, przykładem i assetami. To indeks, nie drugi niespójny projekt.

| ID | Element | Priorytet / koszt | Sprawdzenie |
|---|---|---|---|
| P02A | Koszyk działań | F1 / M | 24 pola, deduplikacja i dostępność |
| P02B | Bezpieczne przerwanie | F0/F1 / S | Kill w 6 chwilach, brak podwójnej nagrody |
| P03A | Rezerwa na nasiona | F1 / S | Czytelność salda bez blokady |
| P03B | Mistrzostwo 66 gatunków | po premierze / M | D90, ujścia monet, bez przewagi |
| P04A | Kalendarz NPC | F1 / M | Maks. 2 czynności, brak chaosu |
| P04B | Jan i karmnik | F3 / M | Pełna prośba, rekwizyt, zapis |
| P05A | Zakładki parcel | F2 / S | Widoczność roślin i camera bounds |
| P05B | Trzystopniowy remont | F2 / M | Anulowanie filmu bez cofania zakupu |
| P06A | Pomoc kontekstowa | F1 / S | Mniej podpowiedzi po odmowie |
| P06B | List po przerwie | F2 / S | Bez kary i wymuszania reklamy |
| P07A | Skrzynka wymiany | F3 / M | Jawne oferty, jeden odbiór |
| P07B | Renowacje rynku | po premierze / M | Długoterminowe ujście monet |
| P08A | Karta akceptacji grafiki | F0 / S | 48/72/128 px i manifest |
| P08B | Stały zestaw porównawczy | F0/F1 / S | 6 obiektów, dwa kadry |
| P09A | Jeden cel w HUD | F1 / S | Duży tekst i zwinięcie |
| P09B | Duże akcje grupowe | F1 / M | Alternatywa dla swipe |
| P12A | Rezerwacja stacji | F1 / M | Timeout, disable, brak kolizji |
| P12B | Ograniczone reakcje NPC | F1 / S | Cooldown i brak przerwania kontaktu |
| P13A | Roślina odpowiada ruchem | F1 / S | 100 akcji bez dryfu |
| P13B | Spokojna tęcza | F2/F3 / M | Brak powtórnej wypłaty |
| P14A | Cichy wieczór | F1 / S | Powrót ustawień i audio telefonu |
| P14B | Oddech między akcentami | F1 / S | Miks i limiter głosów |
| P20A | Pakiet jednego builda | F1+ / S | Hash i zgodność nagrania |
| P20B | Stopniowe udostępnienie | F4 / M | Obserwacja i bezpieczne flagi |
| P21A | Mała paczka sezonowa | F5 / M | Gotowe assety i migracja |
| P21B | Wyłączanie wadliwej funkcji | F4 / M | Podstawowy ogród działa offline |

Przed premierą T45 zapewnia proste łowienie przy istniejącym strumieniu. Nowe pełne miejsca z rozdziału 5 są po premierze; ich priorytet: pasieka/łąka → herbaciarnia → polana → przystań → młyn → wzgórze → oranżeria, o ile testy potrzeb i bilansu nie wskażą zmiany kolejności. W każdym przypadku najpierw sprawdzić istniejący moduł i grafikę.

## 30. Kontrola spójności E7 i otwarte decyzje

| Kontrola | Kanon tego dokumentu | Wynik planu |
|---|---|---|
| Rola gracza | Bez sterowanej postaci, także bez pośredniego awatara | Ujęto w sterowaniu, animacjach, UI i zadaniach migracyjnych |
| Twarze | Ludzie/zwierzęta tak; rośliny/owoce/krople nie | Konflikty starych dokumentów i aktywnych VFX wskazane |
| Start/ochrona | 6 rabat, 36 kwiatów, stół Basi | T02 z manifestem i blokadą importera/auto-fix |
| Gatunki/Mądrość | Kanon 66/100; 1.0 aktywuje 22/25 | Pełne tabele zachowane; reszta po premierze |
| Rozbudowa | 1.0: 24 gruntowe + 4 szklarni; docelowo 40 + 8 | D09: bazowa pojemność i rozbudowane parcele to różne limity |
| Dom/parcele | 4 poziomy/4 parcele | Ceny źródłowe, nowe miejsca jako założenia |
| Czas | 5 s, catch-up >15 min w porcjach, limit źródłowy 72 h | Bez dochodu i zbioru offline |
| Pogoda | 2500 ms timeout, fallback, max 1 kryzys/72 h (zał.) | Koszt komercyjnego API nie jest ukryty |
| Pipeline | Unity 6000.6.5f1, Built-in, legacy Input, schema 5 | Brak wymaganej migracji do URP |
| Assety | Cały zatwierdzony katalog około 700 do Inbox | T06, wszystkie pominięte grupy; T49 maski i tint |
| Narzędzia | Grok Bot kolejka/merge, Codex 1 Editor, Grok Build (zapas: Cursor) logika, Gemini film | Codex 2/3 zapas; review Codex → Claude 16.10; Canvas ręcznie właściciel |
| Monetyzacja | Bez płatnej losowości, interstitiali i presji utraty | Płatności za flagą do zakończenia testów |
| Odbiór | Logika ≠ obraz ≠ fizyczny telefon ≠ akceptacja | Osobne G0–G6 i evidence |
| Zadania | Każde ma model, pliki, działania, wynik, zależności | Karty T00–T51 w osobnym pliku |

Otwarte decyzje O01–O10 i domyślne rozwiązania są w [rejestrze decyzji](01_DECYZJE_I_AKTUALIZACJE.md). Brakującą sekcję E7 zastępuje powyższa jawna kontrola. Pełna macierz wymagań znajduje się w `dane/pokrycie-wymagan.csv`.

Dokument nie zamienia historycznych raportów w bieżącą akceptację. Źródłowe pliki i konfigurację sprawdzono; runtime, telefon, podpisy, konta usług i licencje wymagają wskazanych zadań. Wszystkie parametry nowych propozycji są hipotezami oznaczonymi `(zał.)` i mają metodę sprawdzenia.

**KONIEC DOKUMENTU**
