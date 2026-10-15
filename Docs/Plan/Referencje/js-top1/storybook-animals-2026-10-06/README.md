# Zwierzęta, zagrody i schronienia — R04/R05

Owca ma własną zaokrągloną sylwetkę z płatami wełny, ciepłą twarzą/uszkami, oczami i krótkimi nogami. 2236 trójkątów + 24 odcinki konturu na model, trzy dotychczasowe kolory sierści. Proceduralne kury/króliki mają wspólny matowy papier; zgodne szablony importowane mogą dostać matowy materiał i jeden kontur na grupę body/head. Zachowano API buildAnimalModel, pivota, head/body, hitboxy, AnimalActor i reguły produktów/karmienia/więzi. Nie dodano psa ani nowej aktywności z R05.

Kurnik, króliczarnia i wiata są teraz własnymi bryłami w palecie domku: krem/drewno, proste rzędy dachówek i ciepły ograniczony kontur. Ich dotychczasowe miejsca oraz punkty produktu pozostają; wiata zachowuje szerszą pozycję w tylnym rogu. Płotek z importowanych segmentów zachowuje wspólną geometrię, ale ma jeden scalony kontur na zagrodę (do 128 odcinków), zamiast osobnego wywołania na segment. Podłoże/miska do 64, schronienie do 120. Kwiaty i oryginalna Halina bez zmiany.

## Zasoby i renderowanie

storybookFinish potrafi scalać krawędzie w lokalnym układzie całej grupy. WeakMap pamięta odczyt krawędzi geometrii bez zatrzymywania samej geometrii; nie przebudowuje się tego w RAF. Prywatne materiały są ponownie używane, wspólne kopiowane raz na źródło w grupie. Geometry GLB pozostaje wspólna. Małe polygonOffset bryły stabilizuje rysowanie linii na powierzchni; jest też stosowane do pozostałych istniejących brył storybook. Kontury nie przechwytują raycast. Materiały indywidualnych hitboxów mają ownership dla disposeObject.

Cztery nieużywane w nowym wariancie pliki nie są już eager-preload: animal_sheep/shelter_coop/hutch/shed, razem 53272 B. Historyczne pliki/licencje pozostają w bibliotece. Raport po nie pokazuje ich pobrania. Trzy istniejące ikony WebP zastąpiono renderami aktualnych budowniczek w studiu Three.js (256×256, przezroczyste tło, ciepły kontur); powstają z modeli, nie z generowanej alternatywnej planszy. Ścieżki/rejestr pozostają, łączny wzrost ikon 2512 B. Studio zwalnia własne materiały/kontury/hitboxy przez disposeObject i chroni współdzielone geometrie.

## Podglądy i ograniczenia

10 par kadrów + trzy dodatkowe pozy po: jedzenie owcy/królika i reakcja królika na głaskanie. [Kurnik](after-kury.png), [króliczarnia](after-kroliki.png), [owce](after-owce.png), [warianty owcy](after-owce-warianty.png), [ikona owcy](animal-sheep.png). Galerie są osobnym studiem podglądu, nie gameplayem. Przed/po odtworzono z source-before przy poprawionej lokalnej etykiecie kamerowej; po przywrócono bieżący kod. Chromium/SwiftShader, DPR1, transient store z trzema zagrodami/sześcioma zwierzętami, bez adopcji/transakcji i bez zapisu użytkownika.

Build PASS (3.73 s), raporty bez błędów JS i poziomego przelewania. Widok trzech zagród: 153→168 wywołań (+15), 146426→150078 trójkątów (+3652), 203→220 geometrii, tekstury 21→21. Poziom: 187→202 wywołania, 173400→177052 trójkąty. To koszt nowych brył/konturów; nie deklaracja poprawy FPS telefonu ani maksymalnej posiadłości. Galerie kury/królika w tych raportach używają budowniczek proceduralnych (source zapisane w JSON); nie potwierdzają każdej ścieżki importowanego GLB. Pozy są pojedynczym podglądem istniejącego AnimalActor, nie pełnym odbiorem cyklu/gestów/ruchu. Bez nowych ani uruchomionych testów.

Następny zakres: Pomoc/pogoda i pozostałe panele, potem sezonowe detale. Przy dalszym odbiorze adapterów sprawdzić wielomateriałowe węzły head w istniejących GLB kury/królika; nie przypisywać im weryfikacji wykonanej na fallbacku.

Dalszy odbiór: następna partia ../storybook-animal-assets-2026-10-06/ naprawia role head_1/head_2 i potwierdza właściwe GLB kury/królika. Jej after-poses-report pokazuje reakcję po przejściu z Mniej ruchu; w tej starszej partii pierwszy kadr pet pozostaje przy blend=0.
