# Zakładki i katalog — 2026-10-06

## Zmiany

Wspólny `src/ui/garden/sheetTabs.js` zastępuje trzy niezależne składania zakładek. Każda sekcja ma ilustracyjną ikonę i pełny podpis; aktualna sekcja ma zielony papier, mocniejszą dolną krawędź i `aria-current="page"`. To nawigacja przyciskami w nazwanym `nav`, bez wcześniejszego niepełnego wzorca ARIA tab/tabpanel. Przy wyborze klawiaturą fokus wraca na aktywną sekcję po wymianie DOM. Wszystkie przyciski pozostają w zwykłej kolejności Tab; aktywacja Enter/Spacja jest natywna.

Układ sześciu zakładek: 3×2; cztery zakładki: jeden rząd, na wąskim telefonie i przy dużym tekście dwie kolumny. Pięć zakładek urządzania: 3+2. Zastosowanie: Album, sklep, urządzanie, Spiżarnia, Kronika, dom/sad/kiermasz, okolica i zabawy. Zagnieżdżona nawigacja zabaw nadal pozostaje tam, gdzie była wcześniej.

Dziewięć nowych ręcznie rysowanych SVG: kwiat bez twarzy, gość-kot, odznaka, układ, dom, słoik, list, rabatka i szklarnia. Pozostałe zakładki korzystają z istniejącej rodziny ilustracyjnej. Bez nowego generatora, atlasów, fontów ani tekstur. Gatunki/odmiany nadal pokazują swój rzeczywisty model.

Katalog sklepu/ozdób ma cieńszą ciepłą ramkę, papier i spokojniejszy cień. Zakup ozdób pokazuje rzeczywiste liczniki „W ogrodzie” i „Schowek” lub „Jeszcze nie masz”. Liczniki powstają jednym przejściem po bieżących dekoracjach przy renderowaniu, bez nowego trwałego cache. Ceny, prezenty, zakup, przymierzanie, stawianie, cofanie i wszystkie dotychczasowe akcje pozostają delegowane do istniejącego kodu. Duży tekst ustawia katalog ozdób/nasion w jednej kolumnie.

## Materiały

`source-before/` zachowuje kod przed tą partią (zawiera też wcześniejsze lokalne zmiany). Dziewięć kadrów przed i po: Album, nasiona, zakup ozdób, pusty schowek, Spiżarnia, misje Kroniki, ciemny Album, ozdoby z dużym tekstem i sklep w poziomie. `capture.mjs` zapisuje podglądy bez asercji i bez zakupów/zmian zapisu użytkownika. Fixture `?qa=store`, 390×844 i 844×390, Chromium/SwiftShader, DPR1, południe, wstrzymana symulacja. Kadry są z aplikacji, nie wygenerowaną planszą.

W raportach obu faz brak błędów JS i poziomego przelewania dokumentu. Bazowy kadr: 156 wywołań renderowania, 224724 trójkąty, 173 geometrie, 21 tekstur przed i po; UI nie dodaje zasobów Three.js. Drobne cząstki świata mogą zmieniać statystyki kolejnych kadrów. `npm run build` PASS; pełny log w `build.log`. Zachowane wcześniejsze ostrzeżenia o rozmiarze bundli i atlasie sąsiadów PNG bez WebP.

Nie dodano ani nie uruchomiono testów. Nie wykonano pełnego odbioru klawiatury/czytnika ekranu, zakupów, przymierzania ani FPS na telefonie. Funkcje te nie są potwierdzone przez same kadry. Dom, okolica i podzakładki zabaw używają tego samego helpera, ale nie dostały osobnych kadrów w tej partii.

## Następny krok

Dalsza partia kart w Spiżarni: bukiety, kuchnia i piwniczka, następnie wystawy/kiermasz oraz komunikaty nagród/postępu. Uzupełniać ikony faktycznych produktów i treść pustych stanów, zachować reguły gry i brak twarzy kwiatów. Postacie 3D i pozostałe detale całej oprawy nadal otwarte.
