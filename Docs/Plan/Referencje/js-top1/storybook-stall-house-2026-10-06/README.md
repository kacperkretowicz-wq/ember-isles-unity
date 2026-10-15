# Stragan, dom i Sad — 2026-10-06

## Wdrożone

Stragan ma papierowy nagłówek z liczbą gotowych zamówień. Karty klientów pokazują istniejący portret sąsiada, wypowiedź, osobny blok zamówienia, posiadane/wymagane sztuki oraz słowny brak. Ania i Edward korzystają z atlasu przez mapowanie identyfikatorów nauczycielka/dziadek. Klienci bez portretu mieszkańca mają neutralną ilustrację. Dwie pełne akcje pozostają w g.serve/g.dismiss; zbiorowe odprawienie klientów bez towaru jest w rozwijanej sekcji, a informacje o rozwoju Straganu pod zamówieniami. Pusta kolejka ma krótką informację o powrocie do rabatek.

Pokazana kwota zachowuje wcześniejszy szacunek z ceny bazowej i premii klienta, ale jest jawnie opisana „Zapłaci ok.”. Rzeczywista sprzedaż nadal wybiera dostępny towar według istniejących reguł; jakość może zmienić końcowy zarobek. Licznik gotowości korzysta z dotychczasowego stallSummary/canServe, bez rezerwowania plonów przez interfejs.

Dom, dobudówki, meble, akcesoria, parcele i drzewa korzystają z pionowych papierowych kart. Stan „Już stoi/Już masz” jest oddzielony od opisu. Nieposiadane rzeczy pokazują rzeczywiste brakujące monety, stopień Mądrości i wymagany poziom domu; parcele zachowują kolejność, a Sad limit miejsc. Przyciski i ich dotychczasowe blokady/komunikaty pozostają. Powtórzone etykiety posiadanych mebli i dobudówek usunięto.

Wybór wyglądu domu ma osobne ilustracje ścian, pokryć dachu, ganków, drzwi, okiennic, płotów i ścieżek. Materiały mają także różne rysunki: gont/łupek/miedź, balustrada rzeźbiona, żwir/płyty/cegła. Próbki ścian/dachów korzystają z housePalette współdzielonego z bryłą domu i dobudówkami; przeniesione kolory i wartości awaryjne pozostają identyczne z poprzednią partią. Drzwi/okiennice używają koloru z katalogu HOUSE_STYLES. Są to ilustracyjne próbki materiału/detalu, nie rendery całego domu.

Warianty rozróżniają „Wybrane”, „Posiadane — wybierz”, cenę i brak monet; aktualny wariant ma aria-pressed. Duży tekst układa próbki i akcje Straganu w jedną kolumnę. Istniejące ścieżki zakupu/wyboru stylu pozostają.

Dodano 20 autorskich kształtów SVG: neutralny klient, cztery dobudówki, fotel/szafka/piec/skrzynka kwiatów, krasnal/zraszacz/pergola, siedem owoców/liści i drzewo Sadu. Półka używa istniejącej ilustracji Piwniczki, a miedziana konewka wariantu barwnego istniejącej konewki. Ciepły obrys i uproszczone powierzchnie odpowiadają R01/R04. Bez nowych bitmap, fontów ani materiałów/tekstur Three.js; kwiaty nadal bez twarzy, Halina nadal z oryginalnego R01. Logika, format zapisu i usprawnienia cache nie były zmieniane w tej partii.

## Kadry i zakres przeglądu

13 par przed/po: Stragan, obsługiwalne zamówienie, brak towaru, dom, ściany, dach, dobudówki, akcesoria, ziemia, Sad, duży tekst Straganu, ciemny dom i poziom. 13 dodatkowych kadrów po: ganek, drzwi, okiennice, płot, ścieżka, meble, katalog Sadu, ciemny Stragan, klient przy 320 px, duży tekst próbek, brak monet, brak Mądrości/poziomu domu i pusta kolejka.

Wybrane podglądy: [Stragan](after-stragan.png), [materiały ścian](after-style.png), [ścieżki](after-drozka.png), [dobudówki](after-dobudowki.png), [brak środków](after-style-brak-monet.png), [brak warunków rozbudowy](after-dobudowki-blokady.png), [ciemny dom](after-dom-ciemny.png).

Kadry pochodzą z działającej aplikacji, Chromium/SwiftShader, DPR1, przy zatrzymanej symulacji i stałym południu. Fixture ?qa=store otrzymuje tymczasowy zapas trzech stokrotek i trzech klientów (jedno dostępne zamówienie oraz dwa bez towaru). Dwa dodatkowe kadry zmieniają wyłącznie dane podglądu UI na 5 monet, 1 poziom domu i 1 stopień Mądrości, zachowując wcześniejsze posiadane style; ostatni opróżnia kolejkę. Świat 3D nie jest przebudowywany dla tych dwóch wariantów wymagań. Nowy kontekst przeglądarki nie korzysta z zapisu użytkownika. Nie wykonano sprzedaży, odprawienia, zakupu, rozbudowy, wyboru nowego stylu, sadzenia ani zbioru.

capture.mjs zapisuje obrazy/metadane bez asercji. before-report.json i after-report.json: zero błędów JS oraz zero poziomego przelewania dokumentu; raport po obejmuje także szerokość wnętrza panelu i nie wykazuje przelewania. Bazowy kadr Straganu przed/po: 156 wywołań, 224724 trójkąty, 2692 linie, 173 geometrie i 21 tekstur. To koszt sceny podglądowej, nie pomiar FPS telefonu ani kompletnego cyklu gry.

Istniejący atlas sąsiadów ma ten sam adres i 2 000 841 B. W końcowym raporcie sesji: pierwsze pobranie transfer 2 001 141 B, dwa późniejsze wpisy po 300 B (bez ponownego transferu treści atlasu w tej sesji Vite). Nie dodano własnego trwałego cache ani blobów obrazów.

npm run build: PASS, 3.73 s, zapis w build.log. Pozostają wcześniejsze ostrzeżenia dużych paczek oraz braku WebP dla atlasu sąsiadów. Początkową próbę kadrów przerwał nieaktywny serwer Vite; po ponownym uruchomieniu podgląd i finalny zapis zakończyły się poprawnie. git diff --check: PASS.

Nie dodano ani nie uruchomiono testów. Podglądy nie potwierdzają działania wszystkich transakcji, klawiatury/czytnika ekranu czy telefonu/FPS. source-before/ zawiera pięć kopii źródeł sprzed partii, z wcześniejszymi lokalnymi zmianami.

## Następny krok

Postacie świata: obejrzeć istniejące modele ogrodniczki i sąsiadów w głównym kadrze, dopasować proporcje, materiały, ubrania i ograniczony ciepły kontur do R04 i portretów. Haliny z R01 nie generować ponownie. Potem spójność zwierząt i sezonowych detali. Cała oprawa nadal częściowa; zachować budżet sceny, współdzielone zasoby, near/far i usprawnienia cache.
