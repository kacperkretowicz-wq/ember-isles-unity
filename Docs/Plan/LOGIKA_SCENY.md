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

Implementacja wielokrotnego użytku: `Assets/Editor/SceneLayoutValidator.cs`, dane funkcji/kontaktu: `Assets/Scripts/SceneLayoutSubject.cs`. `T52LayoutValidator` dodaje reguły konkretnej karty. Testy wyłącznie batchmode w osobnym worktree. Dowody: kadr, A/B, compare (gra po lewej), checklista każdej iteracji i raport walidatora.
