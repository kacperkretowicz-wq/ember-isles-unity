# Pierwszy etap aktualnego celu — Mój Ogródek / Unity

Pełny cel użytkownika z 14.10.2026 zapisano bez skracania w `AGENTS.md` i `UNITY_RULES.md` właściwego projektu `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity`. Cel pozostaje aktywny. Poniższy etap nie jest odbiorem całej specyfikacji.

## Wdrożone i uruchomione

- Menu `Ogrodek AI`: audyt/planer (narzędzie1), pierwsza naprawa skali/sortowania (narzędzie2), pierwsza budowa hierarchii i proceduralnego ruchu (narzędzie3). Narzędzia2/3 nadal wymagają rozszerzeń opisanych niżej.
- `ProjectAuditorWindow.cs` skanuje Assets i scenę, pokazuje istniejące referencje i postacie, zapisuje raport i plan kredytów. Nie udaje automatycznej oceny zgodności stylu na podstawie samego istnienia pliku.
- `SceneAutoFixer.cs` zmierzył obiekty przez `SpriteRenderer.bounds`, ujednolicił import używanych ilustracji i faz upraw do PPU100/pivotu dolnego, skompensował pozycje renderowanych części, zmniejszył świat i skorygował jego projekcję/kamerę. Docelowe wysokości: dom3.8, drzewa2.4, starsze postacie1.45, stół/studnia1.1, drewniana część rabat.75, królik.45, latarnia.75, motyl.22. Wysokość całej rabaty z wysokim słonecznikiem jest większa od wysokości samej drewnianej części.
- Globalny CustomAxis Y oraz grupy sortowania świata/postaci. Latarnia odsunięta od ganku; Basia stoi obok stołu, poza krzesłem. Ścieżka z world-space LineRendererów została przeskalowana osobno. Obszar dotyku królika dopasowano do jego nowej grafiki. Kolejne rabatki powstają we właściwej przeskalowanej projekcji. Nawigacja i obrys rabaty uwzględniają nową skalę.
- Hierarchie pięciu aktorów: istniejący Root → Visuals + BlobShadow, ze slotami Outfit/Hair/Hat/ToolSocket. Istniejące klipy i kontrolery NPC skopiowano, a bindingi przepięto pod Visuals. Oryginalnych klipów nie nadpisano. Cienie uwzględniają faktycznie nieprzezroczyste stopy, nie puste marginesy obrazu.
- `CozyProceduralAnimator.cs` ma oddychanie, ruch zależny od faktycznego przemieszczenia Root, Hop/Waddle/Squash-Stretch i zmianę cienia podczas podskoku. Królik nie dostaje już równocześnie dawnego dużego skoku Root i nowego skoku Visuals.
- Dokładna dziewczynka z Garderoby znajduje się w scenie w wysokości1.45. To wycięcie oryginalnego obrazu, nie nowy rysunek. Ma własny rzeczywisty spacer po ścieżkach GardenNavigation, zatrzymania i prezentację ruchu. Spacer nie daje monet ani postępów i nie zapisuje stanu gry. Obecnie używa jednego sprite'a; pełny rig kończyn i garderoba pozostają do wykonania.

## Unity AI i zgodność referencji

Pierwszy image-to-image przez GPT Image1.5 został odrzucony: obcięty czubek głowy i zmienione szczegóły ubrania. Zamiast ponownie losować styl, wycięto dziewczynkę z planszy Garderoby, użyto natywnego usuwania tła Unity, usunięto pusty margines i zaimportowano bez kompresji stratnej.

Kontrola przed przycięciem: 65,666 pikseli z alpha≥250; **0 zmian RGB względem oryginalnego wycinka**. Czyszczenie zachowało300×535 pikseli; finalny crop ma248×434. Oryginalna pozycja cropu w planszy:1015,1765,300,535; finalne przycięcie oczyszczonego cropu:16,41,248,434. Referencja: `ArtDirection/References/Gemini_Generated_Image_v82arqv82arqv82a.jfif`.

Aktualny odczyt konta Unity AI: **993 z1000 kredytów**. Wyceny jobów nie były identyczne z rzeczywistą zmianą salda: saldo jest weryfikowane po operacji. Nie dokupiono kredytów. C# i przebudowy edytora nie korzystają z płatnych wiadomości Assistanta.

## Próba w rzeczywistym Play Mode

- Nowe skrypty kompilują się. Bieżący odczyt konsoli: zero błędów i ostrzeżeń w aktualnej próbie.
-20-sekundowy odczyt ruchu:80 próbek dziewczynki,46 w ruchu,0 pozycji w przeszkodach rabatek, maksymalny podskok.0745 world units, minimum skali cienia.7416. Są to odczyty prawdziwych transformów/komponentów; nie dowodzą jeszcze jakości docelowych animacji kończyn.
- Nagranie:118 rzeczywistych klatek Game View, zakładana częstotliwość12/s. To emulacja390×844 w edytorze, nie test FPS ani fizycznego telefonu.
- Oba pliki prawdziwego profilu gracza zachowały wcześniejsze SHA256. Play zatrzymano, override QA usunięto, scena zapisana.

## Plan nr1 — wykorzystanie pozostałych993 kredytów

Preferować wycinanie referencji i oczyszczanie tła, gdy element już istnieje. Generować tylko brakującą część albo zasłonięte piksele, podając dokładny crop jako Image Reference. Każdy rezultat wymaga oceny twarzy, obrysu, palety, geometrii, alpha i rozmiaru w grze. Nie zastępować zaakceptowanego obrazu samą odpowiedzią generatora.

| Obszar | Limit planistyczny |
|---|---:|
| Postacie i warstwy do rigów/Garderoby |270|
| Rośliny i4 fazy wzrostu |160|
| Warstwowe stacje i detale przy rabatach |140|
| Zwierzęta/ryby |70|
| Dźwięki i atmosfera |120|
| Rezerwa na poprawki po ocenie |233|

Pierwsze następne assety: warstwy dziewczynki (głowa/twarz, włosy, tułów/ubranie, ramiona, nogi), Halina z pełnej referencji przy domu i Pan Jan na podstawie jego referencyjnego portretu. Dalej front/back stacji i kępki trawy oraz pojedyncze rośliny z twarzami. Na C# nie przeznaczać kredytów. Podział to limity, nie obietnica cen dostawcy.

Przykładowy prompt dla brakującej warstwy (do automatycznego jobu):

> Use the supplied exact wardrobe character crop as Image Reference. Produce ONLY her left arm from the same relaxed standing pose, including the original short white sleeve and hand. Keep identical skin colors, brown outline thickness, proportions and pose. Restore only the hidden shoulder attachment needed for a 2D cutout rig. Transparent background; no torso, face, other arm, scenery or text. Do not redesign the character.

## Pełny cel — wymagania nadal otwarte

1. Wszystkie postacie i fauna w referencyjnym stylu Chibi; stare Halina/Zdzisław/Basia są nadal wcześniejszym artem, a użytkownik wymaga Pana Jana. Obecne cienie i wysokości nie zastępują tej zmiany.
2. Pełne warstwy garderoby, kości i skin weights2D Animation. Sloty Transform i jeden master sprite nie są gotową garderobą ani pełnym riggingiem.
3. Pełne, czytelne czynności: podlewanie, zbieranie jagód, karmienie i łowienie; kontakt dłoni/narzędzia, przygotowanie, praca, powrót, przerwania. Istniejące stare klipy pracy wymagają ponownego dopasowania po zmianie pivota/układu.
4. Kanapkowe stacje Back_Layer(-1)/Character_Slot(0)/Front_Layer(+1); cienie/rabaty i kępki trawy z referencji. Sama grupa sortowania nie kończy tego wymagania.
5. Narzędzie4: gotowe prefaby Watering, FootstepDust, CozyAmbiance i WorldBubbleUI; twarze kropli/roślin, serca, liście, pyłek, błyski stawu i akcje.
6. Narzędzie5: docelowy HUD4 kapsuł/5 dolnych wejść, licznik wody, wilgotność, kamera i modale. Obecne4 wejścia HUD oraz stary pasek Kroniki nie są końcowym układem.
7. Wszystkie wskazane okna/lokacje: Sklep3×3, Urządź, Garderoba, Przepisy, Warsztat, Staw/Fish, Las/Mapa, Kronika/zadania codzienne, Sąsiedzi, Kolekcje/Album; także referencyjna oprawa Festiwalu Kwiatów.
8. Udźwiękowienie ASMR i faktyczne połączenie animacji/efektów z mechanikami. Zachować jednego właściciela zasobów i zapisów.
9. Ocena porównawcza całej sceny i każdej nowej warstwy z właściwą referencją oraz końcowa walidacja wszystkich ekranów/mechanik i platformy mobilnej. Nie deklarować jakości Cats&Soup na podstawie jednego sprite'a, dobrego JSON-a czy tego pierwszego filmu.

Kolejny etap: warstwowy rig dokładnej dziewczynki i pełna czynność przy warstwowej stacji, potem referencyjne NPC i pozostałe narzędzia/UI. Pełny cel pozostaje aktywny.
