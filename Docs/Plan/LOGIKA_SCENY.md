# Logika sceny — obowiązkowa dla kart wizualnych

Decyzja właściciela 15.10.2026, 16:47. Repo jest źródłem prawdy. Każda iteracja samooceny obejmuje wszystkie widoczne obiekty i wyniki L1–L9.

Dla **każdego widocznego obiektu w kadrze** wypisz: co to jest, dlaczego stoi tutaj (źródło w planie/makiecie), czy ma sens fizycznie i w rozgrywce. Warstwy jednego obiektu można opisać razem; trzeba wskazać liczebność powtarzalnych elementów.

| Punkt | Wymaganie PASS |
|---|---|
| L1 | Postacie/NPC stoją na ziemi: stopy na podłożu (trawa/ścieżka/ganek), nigdy na meblach, stołach, ławkach, dachach, grządkach. |
| L2 | Sortowanie: obiekt niżej na ekranie (bliżej widza) rysuje się przed wyższym; meble przed postacią tylko gdy postać stoi za nimi. |
| L3 | Nic nie wisi w powietrzu: każdy obiekt ma kontakt z ziemią (cień kontaktowy/podstawa), nic nie unosi się ani nie wbija w inny obiekt. Towar ma podparcie na ladzie. |
| L4 | Ścieżki ciągłe (bez urwań i luk) i prowadzą do celu: ganek domu, brama działki, stragan, stół Basi, miejsca odblokowań. |
| L5 | Płot ciągły bez przerw między przęsłami (także przy oddaleniu), przerwy tylko w bramach. |
| L6 | Równe odstępy i wyrównanie w siatkach (grządki, przęsła, słupki). |
| L7 | Brak obiektów bez celu (każdy obiekt ma funkcję lub źródło w planie); brak psa/zwierząt, postaci gracza, buziek roślin, owoców i kropli. |
| L8 | Obiekty interaktywne (grządki, stragan, stół/Basia, znaczniki odblokowań, bramy) dostępne ze ścieżki i niezasłonięte przez HUD/dok ani inne obiekty. Kadr startowy pokazuje swoje cele; bramy poza kadrem są dostępne po przesunięciu kamery. |
| L9 | Skala spójna w kategoriach: postać, stół, dom i grządka według `Architektura_mapy_v3/skala-v3.md`. |

**Reguła: każde FAIL w L1–L9 = karta NIE ZALICZONA**, niezależnie od oceny punktowej. Raport zawiera listę obiektów i wynik L1–L9 z konkretem: co, gdzie, o ile. Maksymalnie cztery iteracje; po limicie trzeba jawnie wypisać pozostałe FAIL, bez deklaracji zaliczenia.

Walidator EditMode sprawdza mierzalne punkty L1–L6 i L8: stopy w obszarze podłoża i poza widocznymi bounds mebli/dachów, kolejność sortowania względem Y kontaktu z ziemią, kontakt/cień, ciągłość grafu ścieżek do bram/domu, przerwy rzeczywiście narysowanych belek ≤ epsilon, równe odstępy siatek, dostępność obiektów interaktywnych. L7 sprawdza pokrycie rendererów źródłami i zgodność liczby obiektów według kategorii z jawnym dozwolonym spisem karty; nadal wymaga oceny grafik i prawdziwości źródła; L9 pomiaru proporcji oraz porównania z wzorcem. Zielone testy nie zastępują oględzin obrazu.

## Pomiary rundy 3 (T52, 15.10.2026)

Te cztery reguły dopisano, bo walidator rundy 2 dawał PASS przy błędach widocznych na kadrze. Obowiązują każdą kolejną kartę, nie tylko T52. Implementacja: `Assets/Editor/SceneLayoutValidator.cs`.

1. **L3 — cień kontaktowy obejmuje podstawę.** Każda postać i każdy stojący mebel albo obiekt (postać, stół, ławka, krzesło, stragan, beczka, skrzynka, budynek) ma narysowany cień: elipsa, ciemna, alfa od 0,12 do 0,28, wysokość co najmniej 0,12 u. Bounds renderera cienia muszą zawierać środkowe 70% dolnej krawędzi nieprzezroczystego rysunku. Sam komponent cienia albo punkt kotwicy nie wystarcza — runda 2 miała cienie zmniejszone skalą działki i niewidoczne.
2. **L4 — graf osi ścieżek, bez ślepych kikutów.** Odcinki łączą się, gdy osie stykają się albo nachodzą w granicy 0,08 u. Szerokość kreski nie skleja luki w trawie. Wolny koniec odcinka musi kończyć się w odległości ≤ 0,18 u od celu: budynek/ganek, brama, stragan, postać, mebel, grządka, znacznik odblokowania, albo wychodzić poza działkę. Koniec w trawie to FAIL.
3. **L5 — jeden obwód, żaden osierocony fragment.** Przęsła i jawne bramy tworzą jeden komponent spójności. W kadrze (portret 1080×2340, 390×844 i szersze 540×960) skupisko jednego albo dwóch przęseł jest FAIL, gdy całe leży wewnątrz kadru (osobny fragment na trawie). Bieg, którego belka wychodzi poza kadr, to ten sam obwód przycięty ramką, także krótki odcinek za bramą, który ucieka za krawędź. Prawy skrawek rundy 2 znika z kadru startowego, bo brama stoi tak, że dalsze przęsło jest już poza obrazem. Przerwa belki jest dozwolona tylko w bramie.
4. **L8 — dojście i etykiety.** Stopy postaci, mebli i straganu są ≤ 0,30 u od krawędzi ścieżki. Bounds znacznika odblokowania też. Etykieta nie wchodzi w obrys sprite’a domu, dachu ani straganu; wymagany odstęp optyczny to 0,07 u. Punkt podejścia wpisany na ścieżce, daleko od stóp, nie zalicza dojścia.

Implementacja wielokrotnego użytku: `Assets/Editor/SceneLayoutValidator.cs`, dane funkcji/kontaktu: `Assets/Scripts/SceneLayoutSubject.cs`. `T52LayoutValidator` dodaje reguły konkretnej karty. Testy wyłącznie batchmode w osobnym worktree. Dowody: kadr, A/B, compare (gra po lewej), checklista każdej iteracji i raport walidatora.
