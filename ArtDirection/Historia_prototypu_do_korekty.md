# Mój Ogródek w Unity — działający fragment 2D/2.5D

Projekt: C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity
Scena: Assets/Scenes/MojOgrodekSprite.unity
Edytor: Unity 6000.6.5f1 (Unity 6.6)

Grafika pochodzi z repozytorium kacperkretowicz-wq/ember-isles, snapshot master ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff. 465 oryginalnych sprite’ów przekonwertowano z WebP do PNG bez zmiany zdekodowanych pikseli. Wszystkie 465 porównań pikseli przeszły. Dodatkowa konewka została wygenerowana wbudowanym ImageGen, z przezroczystością, w malowanym stylu. Zachowano oryginalną czcionkę nagłówków Baloo 2 (OFL dołączona).

## Uruchomienie

Windows2D/MojOgrodek.exe uruchamia gotowy fragment gry bez edytora. Dla pracy nad grą otwórz powyższy projekt w Unity Hub i scenę MojOgrodekSprite. Scena ma zapisane obiekty — jest widoczna także przed Play. Menu Garden > Play Original Sprite Garden otwiera ją i uruchamia. Garden > Original Ember Asset Library otwiera przeglądarkę 467 zasobów z nazwami i pochodzeniem.

W Game View dostępne są pozycje Android 540×960 oraz iPhone 390×844. To podgląd proporcji i interfejsu w edytorze. Nie jest to test na fizycznym Androidzie ani iPhonie; APK/IPA nie zostały zbudowane.

## Działające funkcje

- Malowany domek w siedmiu oryginalnych warstwach, sześć rabatek w pozycjach z content.js, oryginalna Halina, Basia i Zdzisław.
- Unity SpriteRenderer, prefaby domku/Haliny/królika/rabatki i Animator Haliny z Idle, Walk i Water. Halina idzie do wybranej rabatki, używa konewki, krople trafiają w rabatkę. W Idle oddycha i mruga.
- Sześć grywalnych gatunków: róża, stokrotka, słonecznik, lawenda, bratek, tulipan. Fazy i grafiki pochodzą z oryginalnego katalogu; grafiki wszystkich 52 gatunków są gotowe w bibliotece do dalszego portowania.
- Podlewanie, zbiór do koszyka, sprzedaż, ponowne sadzenie, deszcz, skaczący królik i nagroda, monety lecące do HUD z naliczaniem przy przylocie.
- Zapis prototypu w Application.persistentDataPath pod osobnym kluczem moj-ogrodek-unity-prototype-v1.json.
- Dotyk/mysz i responsywny HUD z oryginalnymi ikonami oraz Screen.safeArea.

## Sprawdzenie

78 sprawdzeń w realnym Play Mode przeszło: kamera 2D, sześć rabatek, EventSystem, zużycie jednej wody, +30 wilgotności, plon róży w koszyku, opróżnienie rabatki, cena 16×2, zakończenie lotów monet, zgodność licznika z walutą, deszcz/gość, brak podwójnego odbioru nagrody, panel Haliny, koszt nasion 35. Nagranie pochodzi z rzeczywistych klatek Unity, nie z makiety. Wyniki w validation.txt i mobile-harvest/validation.txt.

## Granice migracji

To działający wycinek istniejącej gry, z jej zasobami i układem, nie pełny port wszystkich mechanik. Dane całego katalogu są zachowane w Assets/ImportedEmber/SourceData.json. Nie przeniesiono jeszcze wszystkich zadań, ekonomii jakości plonów, RNG, chorób, sezonów, rozbudowy gospodarstwa, pełnego sklepu, bazaru ani migracji zapisu Three.js. Losowanie ilości plonu i część symulacji są uproszczone. Oryginalny zapis Three.js nie jest używany przez prototyp. Pozostałe systemy trzeba portować do C# z porównaniem wyników do istniejących testów JavaScript.

Źródłowy checkout Three.js nie został zmieniony. Nie scalano ani nie zamykano PR-ów. Nie kupiono assetów, nie uruchomiono płatnego API ani próby Unity AI. Wbudowane ImageGen użyto do konewki. Pakiety Unity AI Assistant/Inference usunięto z eksperymentalnego projektu, bo scena ich nie używała, a powodowały błędy uprawnień i setki ostrzeżeń shaderów.

Shader Painted Plant ugina górną część sprite'a rośliny. Deszcz zmienia kolory świata płynnie. Portret Haliny używa dokładnego wycinka 82 325 212 216 z oryginału R01, tak jak letterIllustrations.js.

Aktualizacja 13.10.2026: zbierane kwiaty lecą do koszyka jako osobne sprite’y; lawenda pozostaje posadzona i odrasta od 45% zgodnie z plants.js. Królik ma oddzielny stan odejścia, który nie konkuruje z bezczynnym skakaniem. Kolejna wizyta deszczowa ma własną pojedynczą nagrodę. Nagranie aktualizacji: Zbiory_i_krolik_Unity.mp4.

Cykl pracy Haliny: marsz ze zmianą kierunku postaci, podlewanie i powrót do zapisanego miejsca przy furtce. SortingGroup scala części wycinanki, a GardenResidentDepth wylicza kolejność rysowania z położenia stóp. Trasy omijają obrysy sześciu rabatek. Nawigacja nie obejmuje jeszcze wszystkich dekoracji ani przyszłych ruchomych przeszkód. Nagranie: Halina_pelny_cykl_Unity.mp4. Aktualne wyniki: halina-return/validation.txt.

Nawigacja 13.10.2026: GardenNavigation wyznacza trasy na podstawie projekcji oryginalnego układu. Obrysy rabatek i margines stóp są edytowalne w Inspectorze oraz widoczne jako Gizmos. Test sześciu rzeczywistych cykli podlewania sprawdził 1792 klatki ruchu bez wejścia w obrysy rabatek. Zrzuty stanowisk i wyniki: navigation-six-beds/.

Reakcje na dotyk: wybrana rabatka ma kremowy obrys z brązową linią. Zaznaczenie płynnie się pojawia i nie zmienia obrysu nawigacji. 10 przycisków ma krótki efekt naciśnięcia, który nie działa na nieaktywnych przyciskach. Przy nakładaniu pól dotyku wybierana jest najbliższa rabatka. Testy wskazania sześciu rabatek oraz zdarzeń PointerDown/PointerUp przeszły w Unity Play Mode; nie są testami dotyku na fizycznym telefonie. Aktualne wyniki: touch-feedback/validation.txt, nagranie: Interakcje_Unity.mp4. Instalacja w odtworzonej scenie: AgentScripts/InstallGardenFeedback.cs, metoda Apply.

Nagrody: monety najpierw rozpryskują się w miejscu interakcji, następnie lecą po łuku do licznika. Cel lotu jest aktualizowany z położenia HUD. Przylot uruchamia krótki puls liczby, bez nakładania skali. Zakup nasion podczas lotu nagrody nie powoduje ujemnego wyświetlanego salda ani przekroczenia salda zapisu. Testy równoległego deszczu i ruchu roślin przeszły. Aktualne wyniki: coin-feedback/validation.txt; nagranie: Nagrody_Unity.mp4. Nagranie ma 12 klatek na sekundę i nie jest pomiarem wydajności urządzenia mobilnego.

Kontakt wody z ziemią: prefab WaterImpact ma krąg i dwa drobne odpryski oparte na oryginalnym sprite kropli. Dziesięć kropli podlewania trafia w kilka miejsc rabatki. Deszcz uruchamia subtelne efekty ziemi, rysowane pod roślinami. Pula 12 efektów jest wykorzystywana ponownie. Testy potwierdziły 10 kontaktów podczas podlewania, wyłączenie efektów po pracy i stały rozmiar puli podczas deszczu. Aktualne wyniki: water-refined/validation.txt; nagranie: Woda_i_deszcz_Unity.mp4. Instalacja: AgentScripts/InstallGardenWater.cs, Apply.

Życie ogrodu: nowy złoty motyl został wygenerowany wbudowanym ImageGen jako malowana ilustracja z przezroczystością. Ikony guest-butterfly i guest-bird z repozytorium zostały ocenione jako zbyt zbliżone do prostych modeli 3D i nie zostały użyte w świecie. Prefab Butterfly ma tułów i dwa skrzydła oraz natywny Animator Flight/Hover. Tułów nie zmienia skali podczas pracy skrzydeł. Motyl odwiedza posadzone rośliny w fazie pąków lub kwitnienia, odlatuje podczas deszczu i wraca po jego zakończeniu. To zwierzę ambientowe, bez nowej nagrody ani zmian ekonomii. Aktualne wyniki: butterfly-life/validation.txt; nagranie: Motyl_w_ogrodzie_Unity.mp4. W katalogu są 465 oryginalnych bitmap oraz dwie nowe bitmapy AI (konewka, motyl); portret R01 jest dodatkowym oryginalnym zasobem.

Otoczenie według nowych referencji: zmieniono materiał podłoża na Quiet Storybook Ground z mniejszym kontrastem trawy. Powstała ścieżka między furtką a domkiem. Drzewo po prawej przesunięto przy krawędź kadru, aby odsłonić oryginalną studnię A5-04. Kwiaty, ich liczba, skala i pozycje pozostały takie same — zgodnie z korektą użytkownika. Studnia jest dotykalna i daje 100 wody, odnawia się po 60 sekundach oraz zapisuje czas odnowienia, sumę pobranej wody i 5 punktów opieki, zgodnie z podstawowymi regułami core/garden/water.js. Pełny system beczek, celów i progresji opieki nie został jeszcze przeniesiony. W testach granicę 60 sekund sprawdzono z kontrolowanym czasem, bez udawania upływu minuty w nagraniu. Aktualne wyniki: surroundings-verified/validation.txt; nagranie: Otoczenie_i_studnia_Unity.mp4. Instalacja elementów otoczenia: AgentScripts/ApplyGardenSurroundings.cs, Apply.

Panel Haliny: przebudowano istniejącą kartę w uGUI, zachowując oryginalny portret R01 i dotychczasowe panele pozostałych zakładek. Karta ma nagłówek na wstędze, większy portret, pole rozmowy i prośbę „Podlej róże” z postępem 0/1–1/1. Przycisk wybiera istniejącą rabatkę róż i zamyka panel. Wykonane podlewanie zapisuje postęp oraz zmienia wypowiedź Haliny na podziękowanie. Prośba pochodzi z rozmowy prototypu i nie dodaje nowej nagrody; nie jest pełnym portem sezonowych zadań z quests.js. Otwarcie ma animację 0,16 s. Przycisk zamknięcia ma pole 64×64 jednostki UI. Tło panelu przechwytuje dotyk świata; zamknięcie zwalnia blokadę. Układ obejrzano w proporcjach 540×960 i 390×844 w edytorze, bez testu na fizycznym telefonie. Prefab UI: Assets/Prefabs/UI/HalinaChronicle.prefab, powiązany z NativeGarden w scenie. Aktualne wyniki: chronicle-final/validation.txt; nagranie: Kronika_i_prosba_Haliny_Unity.mp4.

Sklep z nasionami: sześć kart z oryginalnymi saszetkami rose/daisy/sunflower/lavender/pansy/tulip. Ceny pochodzą z reguł źródłowych (35/0/18/30/10/8); stokrotka zachowuje cenę zero. Zakup dodaje zapas nasion, nie zmienia istniejących kwiatów ani rabatek. Sadzenie zużywa najpierw posiadane nasiona, zgodnie z plants.js; bez zapasu pozostaje dotychczasowy zakup przy sadzeniu. Zapas jest zapisany w prototypie i widoczny w koszyku. Sprzedaż plonów nie sprzedaje nasion. Widok obejrzano w 540×960 i 390×844 w edytorze. Sklep obsługuje sześć gatunków obecnego wycinka; nie przeniesiono jeszcze pełnych odblokowań, wszystkich 52 gatunków ani rzadkich zakupów za Rosę. Aktualne wyniki: seed-shop/validation.txt; nagranie: Sklep_i_sadzenie_Unity.mp4. Ponowne porównanie wszystkich 465 oryginalnych bitmap RGBA przeszło: Piksele_zrodlowe.txt. W bibliotece są obecnie 467 bitmap (465 źródłowych, 2 wygenerowane), dodatkowo zachowano portret R01.
