# Mój Ogródek — kierunek całej oprawy, 2026-10-06

## Decyzja i zakres

Właściciel wskazał ilustracyjne referencje z Panią Haliną oraz planszę świata/urządzania/podlewania/sklepu jako **wspólny wzorzec dla całej gry**. Zbliżamy do nich świat, postacie, ikony, materiały, czcionki, panele, zakładki, komunikaty, zadania i mikrodetale. Zmiana samej palety nie realizuje tego polecenia.

[Rejestr referencji i stan oryginalnych plików](references/garden-storybook-2026-10-06/README.md). R01/R04 wyznaczają styl; R02/R03 układ i ergonomię. Referencje są materiałem projektowym, nie specyfikacją nowych mechanik.

Zachowujemy koncepcję i reguły gry: kwiaty i ich uprawa, odmiany, kolekcje, wystawy/bukiety, urządzanie, sąsiedzi, zadania i opowieść. Zachowujemy Three.js, kamerę ortograficzną, format zapisu oraz dotychczasową logikę kosztów/nagród. Ilustracyjny wygląd można uzyskiwać przez modele, materiały, ikony i osobne ilustracje interfejsu; ta decyzja nie zleca migracji silnika. Rozszerzenia projektować wokół istniejących filarów, z osobnymi regułami i odbiorem. Łowienie ryb i inne przykładowe aktywności z konceptów nie są wymaganiem.

## Jeden język wizualny

| Warstwa | Docelowy charakter | Wskazówki wykonawcze |
|---|---|---|
| Świat | Ilustracyjny, przytulny ogród z czytelną głębią | Uproszczone pełne bryły, spokojne duże powierzchnie, miękkie cienie i ciepły brązowy kontur. Unikać połysku plastiku i szumu od nadmiaru mikrodetali. |
| Domek, płoty, rabatki, ozdoby | Jedna rodzina drewna, ceramiki, kamienia i dachówki | Łagodne krawędzie, krótkie czytelne linie materiału, ciepła terakota, spójna skala detalu. Ławka, latarnia i donica mają tę samą kreskę co ikony tych przedmiotów. |
| Rośliny | Naturalne, rozpoznawalne gatunki i odmiany | Zachować aktualne cechy kwiatów oraz stany wzrostu/stresu. **Bez buzi.** Styl otoczenia nie może pogarszać rozróżniania gatunków i kolorów. |
| Sąsiedzi i ogrodniczka | Ciepłe postacie w ilustracyjnym świecie | Spójne proporcje, łagodne rysy i obrys. Halina identyczna z R01; pozostali sąsiedzi z własnymi rozpoznawalnymi avatarami. Generowane alternatywne portrety Haliny nie są zaakceptowane. |
| Ikony | Czytelne ilustracje przedmiotu w ciepłym konturze | Wspólna grubość kreski, kąt, miękki cień i paleta. Nawigacja, narzędzia, nasiona, zadania i ozdoby mają wyglądać jak elementy jednej gry. Bez emoji i mieszania przypadkowych rodzin. Przedmiot w ikonie odpowiada temu w świecie. |
| Panele i karty | Kremowy papier, obrys, miękkie narożniki | Delikatna krawędź i niewielki cień, bez ciężkich neonowych gradientów. Przykładowe detale: narożniki portretu, wstążka tytułu, pieczęć nagrody, schludny dymek. Detal pomaga rozumieć treść. |
| Nagłówki i zakładki | Przyjazne, zaokrąglone, czytelne | Ciepły ciemny tekst, spokojne odstępy, jedna mocna hierarchia. Wstążki przy Kronice/zadaniach i innych odpowiednich sekcjach; nie otaczać każdego tekstu dekoracją. |
| Album | Duże obrazy okazów i proste botaniczne karty | Dwukolumnowy układ R02 w palecie/kresce R01. Czytelne nazwy, odmiany i osobne próbki; przy dużym tekście dopuszczalna jedna kolumna. |
| Sklep i urządzanie | Przedmioty w kartach, ogród podczas wyboru widoczny | Inspiracja R04: wspólne ilustracje narzędzi/dekoracji, ceny z faktycznego katalogu, podgląd w ogrodzie, posiadane/brakujące, obrót/anulowanie/cofanie. |
| Zadania i komunikaty | Sąsiad mówi, zadanie jasno pokazuje następny krok | Portret, krótkie powitanie/prośba, rzeczywisty postęp i nagroda; pełna opowieść pozostaje dostępna. Nie wstawiać fikcyjnych zadań ani powtarzanych komunikatów wyłącznie dla dekoracji. |
| Czynności przy roślinie | Swoboda i bezpośredniość R03 | Skróty dostępnych działań, bez przypadkowego zużycia płatnego zasobu. Koszty/warunki, przyczyna blokady i istniejący wybór nawozu. Czytelne zamknięcie i alternatywa w zwykłej karcie. |

## Typografia i kolory

- Referencja ma przyjazny zaokrąglony krój i dobrze czytelne komunikaty. Font dobierać przez porównanie pełnych ekranów, nie jednego napisu; polskie znaki, lokalne pliki, poprawna grubość i czytelność mają pierwszeństwo. Obecne Paytone/Atkinson są punktem wyjścia, nie deklaracją identyczności z obrazem.
- Papier kremowy, tusz ciepły brązowy, roślinność w spokojnej zieleni, terakota/drewno jako materiał, lawenda i brzoskwinia jako akcenty. Złoto oznacza nagrodę/wartość, błękit wodę, czerwień zamknięcie lub ważną decyzję. Dokładne tokeny dopracować po porównaniu oryginałów; nie deklarować próbkowania kolorów z pliku, którego jeszcze nie zapisano.
- Tekst informacyjny co najmniej 16 px, duże cele dotykowe, podpisy ikon. Duży tekst, poziom i ciemny motyw pozostają częścią wdrożenia. Stan rozpoznawalny także bez koloru.

## Kolejność wdrażania w istniejącym planie

1. **Wspólny kadr wzorcowy:** domek, trzy reprezentatywne rabatki, dekoracja, HUD i dolna nawigacja. Dopasować bryły, materiały, kontury, światło oraz rodzinę ikon razem; pokazać ten sam rzeczywisty stan przed/po.
2. **Jedna kompletna rodzina interfejsu:** HUD/nawigacja, zakładki, karta rośliny i narzędzia. Po zatwierdzeniu języka przenieść go na pozostałe ikony i panele, utrzymując rzeczywiste dane i zachowania.
3. **Album, sklep i urządzanie:** spójność ikon z modelem w świecie, karty, ceny, odmiany, podgląd i cofanie. Wystawy/bukiety mają ten sam język kart i informacji.
4. **Sąsiedzi i opowieść:** portret Haliny z R01, rodzina avatarów sąsiadów, ich wiadomości/zadania/nagrody i postacie świata. Najpierw najważniejsze elementy świata/interfejsu, zgodnie z doprecyzowaniem właściciela.
5. **Pozostałe szczegóły:** etapy rozbudowy, sezony, zwierzęta, mikroanimacje i komunikaty. Zachować cache, współdzielone zasoby, near/far i ograniczenia sceny.

To porządek rozwijania istniejącej gry i T9, nie nowy projekt ani usunięcie pozostałych zadań. Rozszerzenia rozgrywki mają rozwijać kwiaty, wystawy i relacje sąsiedzkie; sam obraz referencyjny nie upoważnia do dodania nowej waluty, kosztów czy czynności.

## Odbiór każdej partii

- Porównywać cały ekran: model i ikonę obok siebie, panel i świat, czcionkę i stan informacji. Sama zmiana kolorów nie wystarcza.
- Rozdzielać referencję, wygenerowany koncept, wdrożony asset i działającą funkcję. Nie przedstawiać wygenerowanej planszy jako screenshotu gry.
- Sprawdzać czytelność i kadrowanie bez usuwania upraw/akcji. Zachować układy telefonu, duży tekst, poziom, ciemny motyw i Mniej ruchu.
- Przy zmianie zasobów ocenić wielkość/cache/dispose i koszt sceny; laboratoryjny SwiftShader nie potwierdza FPS iPhone'a.
- Dokumentować faktycznie wykonane buildy/podglądy/pomiary. Testy uruchamiać zgodnie z bieżącym zleceniem i nadrzędnymi instrukcjami; nie przypisywać nowych zmianom historycznych wyników.

## Stan na zapisanie tej decyzji

Pastelowa partia `top1/pastel-ui-2026-10-06/` jest początkiem oprawy interfejsu: banery, karty, skrót listu i menu czynności. **Cały świat, rodzina ikon i portrety nie są jeszcze dostosowane do referencji.** Tymczasowy avatar Haliny nie realizuje wymogu identyczności. Pierwsze trzy wygenerowane kierunki stylu oraz odrzucony portret są materiałami historycznymi.

Otrzymano ZIP i zapisano wszystkie sześć oryginałów w `references/garden-storybook-2026-10-06/originals/`, z nazwami źródłowymi, wymiarami i SHA-256 w manifestach. R01 (Halina) i R04 (świat/panele) są nadrzędnymi wzorcami; R02 zawiera pełną planszę z Albumem. R05–R07 uzupełniają sceny, sklep, zadania, sąsiadów i kolekcje. Osobnej wcześniejszej referencji R03 (radialne menu róży) nie ma w ZIP; jej wskazówki pozostają opisane. Nie kopiować przykładowych aktywności/cen/błędnych tekstów z ilustracji jako reguł gry.
