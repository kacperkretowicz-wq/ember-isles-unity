# Klienci w ilustracyjnym świecie — 2026-10-06

Dziesięć istniejących modeli klientów Straganu ma zaokrągloną głowę, uszy, buty, krótkie nogi, dłonie, kołnierzyk i uproszczone ubrania. Kolory i detale siedmiu rozpoznawalnych sąsiadów nawiązują do ich istniejących portretów: kapelusz/kamizelka/wąsy Zdzisława, ogrodniczki i kucyk Basi, niebieska czapka/torba Marka, fartuch/loki Krysi, chusta Sołtysa, okulary/książka Ani oraz kaszkiet/broda Edwarda. Ola zachowuje skalę dziecka 0.78; Leon i turystka własne warianty stroju.

Nowy peopleModels.js zachowuje indeksy look 0–9 ze starych zapisów. estateModels.js eksportuje tę samą funkcję buildCustomer; kod kolejki, poruszanie/bujanie, hitboxy i reguły klienta pozostają. Bryła i detale są scalone w jeden mesh ze współdzielonym matowym materiałem storybookMesh, plus maksymalnie 72 odcinki ciepłego konturu. Cień kontaktowy pozostaje wspólny. Należący do instancji materiał niewidocznego hitboxu ma jawne ownership do zwalniania przez disposeObject. Bez bitmap, GLB, tekstur ubrania ani nowych mechanik/postaci grywalnej.

W tej grze nie ma poruszającego się modelu ogrodniczki ani Haliny w świecie; nie dodano ich pod pozorem zmiany wyglądu. Halina w UI nadal pochodzi z oryginalnego R01, bez nowego generowania. To partia istniejących klientów, nie kompletna realizacja wszystkich postaci z koncepcji.

## Podglądy

Dziewięć par przed/po: kolejka w pionie i poziomie, dwie galerie dziesięciu modeli, zbliżenia Zdzisława/Basi/Marka/Ani i Edwarda oraz nocna kolejka. [Pierwsza piątka](after-galeria-1.png), [druga piątka](after-galeria-2.png), [Ania i Edward](after-ania-edward.png), [kolejka w ogrodzie](after-kolejka.png).

capture.mjs używa przejściowego ?qa=store i czterech definicji istniejących klientów. Galerie to tymczasowe studio modeli w tej samej aplikacji, z osobnym podłożem oraz podpisami; nie są screenami rozgrywki ani populacją dziesięciu klientów naraz w normalnej grze. Źródła before były przywrócone na czas bazowych kadrów, następnie przywrócono implementację po zmianie. Kamera studia ma wyłączony refit; końcowe raporty zawierają jej rozmiar/pozycję. Przy końcowych kadrach odświeżono znaczniki po podmianie danych fixture, aby etykieta kolejki odpowiadała tymczasowej liczbie klientów. Nie wykonano sprzedaży, odprawienia ani zapisu użytkownika.

Build PASS, 3.63 s. Raporty: 9 kadrów po, zero błędów JS/poziomego przelewania. Kadr czterech klientów w pionie: 54→58 wywołań, 110514→119466 trójkątów (+8952), 760→996 linii, 195→199 geometrii, 23→23 tekstur. Jedno dodatkowe wywołanie konturu na klienta. Maksimum widocznych trójkątów w tej sesji 134846; kadry kolejki obejmują wycinek ogrodu, więc to nie limit całej maksymalnej posiadłości ani FPS telefonu. SwiftShader/DPR1, zatrzymana symulacja, stałe południe lub 22:00.

Nie dodano ani nie uruchomiono testów. Kadry nie potwierdzają działania pełnego cyklu kolejki, interakcji na telefonie ani zwalniania zasobów w długiej sesji. Pliki source-before zachowują wcześniejsze lokalne zmiany.

Następny zakres: materiały/bryły Straganu i szklarni w głównym kadrze, potem zwierzęta i sezonowe detale. Oryginały referencji i logika gry pozostają nadrzędne.
