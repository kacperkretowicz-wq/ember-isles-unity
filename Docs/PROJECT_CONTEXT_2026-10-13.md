# Mój Ogródek — kontekst pracy

## Dokładny projekt

- Unity 6000.6.5f1, `Assets/Scenes/MojOgrodekSprite.unity`.
- Lokalnie: `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity`.
- Osobna gałąź `unity/port-2026-10-13` w prywatnym `kacperkretowicz-wq/ember-isles`.
- Oryginalny checkout Three.js na pulpicie pozostaje oddzielny. Nie scalono PR
  ani nie zmieniono `master`; snapshot źródła to `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff`.
- Referencje użytkownika: pulpit `ogrod/referencje.zip`, kopie w ArtDirection.

## Zasady i stan

Halina jest mentorką/sąsiadką, nie sterowaną postacią. Zachować oryginalne 36
kwiatów, ich obrazy, skalę i rozmieszczenie; brak twarzy na roślinach. Katalog
ma 52 wpisy z grafikami, 6 gatunków jest odblokowanych na starcie. Nie deklarować
pełnej migracji Three.js ani gotowej jakości Cats & Soup.

Schema 4: zegar UTC stałych kroków 5 s, historia obserwowanej pogody, pielęgnacja
cyklu i stosy jakości. `lotsInitialized` rozróżnia dawny agregat od pustego nowego
stocku. Brak `schema` w starym JSON wykrywa VersionProbe. Plony mają jednego
właściciela; `inventory` jest dokładnym lustrem stosów. Jakość/RNG/ceny,
bukiety i zamówienia używają rzeczywistych reguł źródła. Nie dopisywać
automatycznego zbioru lub dochodu podczas nieobecności.

Basia poprawia faktyczny bukiet na prawym istniejącym miejscu stołu; dwa nowe
segmenty ręki zachowują źródłową głowę/strój/nogi. Nogi i root nie są animowane.
Tylko pracująca ręka sortuje się nad blatem. Powrót używa krótkiego crossfade;
różnica obrysu starej i nowej ręki nadal wymaga przyszłej poprawki artystycznej.
Zdzisław krótko obserwuje rzeczywistego widocznego motyla, z cooldownem 36 s.

HUD zachowuje cztery wejścia; komunikaty zwykłe znikają, ostrzeżenia pozostają.
Nawigacja/koszyk sortują się nad osłoną listów. Reakcje czynności są ograniczoną
pulą prezentacji, bez zapisu lub nagród. Atlas V2 pakuje 40 sprite'ów UI/NPC;
kwiaty/podłoże z lokalnymi UV pozostają poza atlasem.

## Dowody tej iteracji

- Zegar 23/23, jakość 24/24, zapis 22/22 PASS w rzeczywistym Editorze.
- 1476 wyników rzeczywistego JS zgodnych z C#; pełne czynności/jakości 46/46 PASS.
- UI 540×960 i 390×844: po 195/195 PASS, 8 prawdziwych grządek, dotyk,
  zachowane kwiaty oraz nienaruszona rodzina normalnego profilu.
- Basia: końcowe 152 zarejestrowane klatki, kontakt/przerwania/kotwice PASS.
- Zdzisław: 49/49 PASS, zerowy dryf i brak zmian zapisów.
- Czysty start/stop po poprawkach efektów: 0 błędów i 0 ostrzeżeń.
- Android ARM64, API 26+, APK 0.1.0: Succeeded, 0 błędów, 2 ostrzeżenia.
  Ostrzeżenia dotyczą nieużywanych zakupów Google Play i wyłączonego
  Runtime Pipeline; kod helpera jakości jest wyłącznie dla Edytora.
- Podpis APK v2 zweryfikowany. Nie testowano na fizycznym urządzeniu.

## Kontrola dalszej pracy

Oficjalny CLI jest połączony z otwartym Edytorem; zawsze podawać `--project-path`.
Sceny/klipy/assetów nie edytować ręcznie jako YAML. Instalatory są w AgentScripts,
stan wejściowy w README, szczegóły i rzeczywiste FAIL/PASS w Docs/Evidence.

QA wymaga osobnego absolutnego profilu w SessionState pod
`GardenSaveRepository.ValidationSavePathKey`, ustawionego przed Play.
Po próbie zatrzymać Play, usunąć override, sprawdzić brak komponentów Evidence
w zapisanej scenie i hash normalnego profilu. Nie przenosić postępu fixture do
AppData. Obecny normalny profil został zachowany bez zmiany bajtów.

Unity Cloud jest powiązany z istniejącym „Mój ogrodek”. Raw SDK potwierdził 0
kredytów, brak CanSpendPoints i darmowego grantu. Nie uruchomiono generatora,
triala, grantu, płatności ani akceptacji warunków. Darmowy CLI/Pipeline i lokalne
narzędzia pozostają dostępne.

Pozostają większe domeny: poziomy Mądrości/odblokowania, pełna pielęgnacja i
podłoże/sezony, odmiany, relacje i zadania, pełne wystawy/dekoracje, zwierzęta,
wyprawy/mapa. Wewnętrzne małe kontrolki pracowni wymagają osobnego przeglądu
dotyku na telefonie; wynik głównego HUD tego nie zastępuje. Szerszy cel rozwoju
nie jest zamknięty samym przejściem bieżących gate'ów.
