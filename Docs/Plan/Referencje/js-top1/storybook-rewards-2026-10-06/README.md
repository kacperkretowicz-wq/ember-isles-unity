# Komunikaty nagród — 2026-10-06

Kontynuacja po Spiżarni/wystawach. Karty nagród korzystają z kremowego papieru, cieńszej ciepłej ramki, mniejszego cienia i ilustracyjnego znaku. Kolor obrysu nadal rozróżnia rozbudowę, ziemię, kryzys i finał. Tytuły/kwoty są zaokrąglone, dłuższy opis ma spokojniejszą grubość, nagroda ma czytelny ciemny napis. Dymki i toasty używają tej samej rodziny. Oryginalna Halina, listy prawdziwych nagród i przycisk potwierdzenia pozostają w istniejącym kodzie.

W poziomie na szerokim ekranie karta ma do 680 px: portret obok tytułu/opisu, lista nagród w dwóch kolumnach. Wysokość nadal ograniczona viewportem; treść przewija się wewnątrz, istniejąca wskazówka przewijania i przypięte Dziękuję pozostają. Nie zmieniono kolejki, zamykania, przywrócenia fokusu, animacji licznika ani reguł nadawania nagród. Zmiany tej partii wyłącznie w CSS, bez nowych zasobów bitmapowych i tekstur świata.

## Materiały

Sześć kadrów przed i po: Pierwszy przetwór, rozwiązana sprawa Haliny, duży tekst, ciemny motyw, poziom i mały dymek. To podgląd istniejących komponentów w aplikacji z payloadem z rzeczywistych definicji `MILESTONES.first_cook` i `CASES.spring_herbarium`, nie ukończenie tych zdarzeń. W podglądzie żadnej nagrody nie przyznano; pamiątka pokazana nazwą, bez twierdzenia o umieszczeniu jej w świecie. Dymek używa tego samego przykładowego payloadu w krótkiej postaci.

`capture.mjs` zapisuje kadry i metadane bez asercji. Raporty nie zawierają błędów JS ani poziomego przelewania dokumentu. Bazowa scena zachowuje 156 wywołań, 224724 trójkąty, 173 geometrie i 21 tekstur. Chromium/SwiftShader, DPR1, pauza fixture; bez pomiaru FPS telefonu. Build PASS w `build.log`; pozostają wcześniejsze ostrzeżenia o wielkości bundli i atlasie sąsiadów PNG bez WebP. Kopia poprzedniego CSS w `source-before/`.

Nie dodano ani nie uruchomiono testów. Nie wykonano pełnego odbioru nadawania/odbioru nagród, kolejki, klawiatury, czytnika ekranu ani wszystkich rodzajów kart. W poziomie część listy może wymagać przewinięcia; tego nie przedstawiać jako braku zawartości. Cała oprawa gry nadal częściowa.
