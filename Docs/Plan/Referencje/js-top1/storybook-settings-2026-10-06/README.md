# Ustawienia — ilustrowane papierowe sekcje

Cztery grupy: Dźwięk i muzyka, Wygląd, Wygoda grania, Pomoc i zapis. Opcje mają pełne podpisy i istniejące wartości; logo zajmuje niewielką stopkę zamiast pierwszego ekranu. Przełączniki pokazują słownie Włączone/Wyłączone, rolę switch, aria-checked i osobny opis. Natywne suwaki zachowują zakres 0–100/5 oraz istniejące ustawienia głośności; etykieta jest powiązana z polem, aria-valuetext podaje procent. Wygląd ma trzy przyciski z aria-pressed i etykietą Wybrane, ilustracje zegara/słońca/księżyca. Duży tekst i wąski ekran układają wybory pionowo.

Tryb urlopowy zachowuje pozycję przewijania i przywraca fokus widoczny dla klawiatury po istniejącym ponownym renderze. Region, pomoc, pominięcie prowadzenia, zapis lokalny i potwierdzenie rozpoczęcia od nowa korzystają z dotychczasowych akcji. Nie wykonano resetu ani operacji na zapisie użytkownika.

Pięć ilustracji: muzyka, księżyc, ustawienia, książka pomocy i mapa regionu; region zastępuje wcześniejszą ilustrację pinezki. Bez nowych bitmap/tekstur/fontów. Rodzina SVG ma teraz 84 nazwane pliki, wliczając istniejące aliasy. Halina i kwiaty pozostają zgodne z decyzją właściciela.

## Podglądy

10 kadrów przed/po: dźwięk, wygląd, wygoda, zapis, ciemny motyw, duży tekst, 320 px i poziom. [Ustawienia](after-dzwiek.png), [wygoda](after-wygoda.png), [wygląd z dużym tekstem](after-wyglad-duzy-tekst.png), [ciemny motyw](after-wyglad-ciemny.png). source-before zachowuje poprzedni lokalny stan.

Chromium/SwiftShader, DPR1, tymczasowy ?qa=store, zatrzymana symulacja. Metadane nie pokazują błędów JS ani poziomego przelewania dokumentu/panelu. Build PASS (4.02 s, build.log); ostatni pełny build kolejnych partii również PASS (3.46 s, ../storybook-animal-assets-2026-10-06/build.log), obejmuje finalną ilustrację regionu. Kadr rabatek bez wzrostu kosztu: 156 wywołań, 224724 trójkąty, 173 geometrie, 21 tekstur. Podglądy nie wykonują przełączania ustawień przez klawiaturę, urlopu, resetu ani transakcji; nie są pełnym odbiorem dostępności, urządzenia dotykowego czy FPS. Bez dodanych i uruchomionych testów.
