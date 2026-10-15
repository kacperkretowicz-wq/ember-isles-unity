# Decyzje i aktualizacje — obowiązujący kierunek

Data: 14.10.2026. Ten dokument rozstrzyga konflikty wejściowych promptów. Nie należy ponownie głosować nad decyzjami już podanymi przez właściciela.

## Hierarchia

1. Bieżąca prośba właściciela: „Aktualizacja 14.10” poniżej, następnie dopiski w `ZRODLO_prompt_dla_Astry.md` (dawniej `Prompt dla codexa.md`), wiersze 276–286 po dodaniu nagłówka.
2. Dostarczona `koncepcja-gry.md` oraz pozostałe ostateczne decyzje promptu, o ile nie są sprzeczne z aktualizacją. Liczby oznaczone w koncepcji jako przykłady nie stają się potwierdzonym balansem.
3. Aktualny kod, konfiguracja i rzeczywiste zasoby jako dowód stanu wdrożenia. Sam fakt istnienia kodu nie oznacza akceptacji jego zachowania.
4. Zamrożony bank reguł JS `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff` i zgodne testy. Nowszy branch nie zmienia automatycznie kanonu portu.
5. `przydatne-z-repo.md`, `brakujace-assety.md`, drugi prompt i stare handoffy jako listy do weryfikacji.
6. Nowe rozwiązania oznaczone `[PROPOZYCJA ASTRY]`, z kosztem i sposobem odbioru.

`[FAKT]` oznacza odczyt obecnych plików. `[ŹRÓDŁO]` oznacza zapis w materiale wejściowym, jeszcze niepotwierdzony bieżącym testem. `(zał.)` to parametr do sprawdzenia. `S/M/L` oznacza względny koszt: do 1 dnia / 2–4 dni / co najmniej 5 dni skupionej pracy, bez gwarancji czasu.

## Rejestr rozstrzygnięć

| ID | Konflikt | Obowiązująca decyzja | Konsekwencja wykonawcza |
|---|---|---|---|
| D01 | Stare prompty wymagają sterowanego awatara | Gracz działa wyłącznie dotykiem ogrodu i UI | T03 usuwa zależność akcji od ruchu awatara; żaden NPC nie jest zastępczym awatarem. |
| D02 | Dziewczynka pozostawała potencjalną mieszkanką | Usunięta całkowicie z obsady, animacji, assetów produkcyjnych i budżetu, bez powrotu jako NPC | T04 usuwa ją oraz jej bindingi z produkcji i builda. Historia Git pozostaje dowodem poprzedniej pracy, nie aktywną biblioteką do ponownego użycia. |
| D03 | AGENTS/UNITY_RULES i część obrazków pokazują buźki | Rośliny, owoce i krople bez twarzy; ludzie i zwierzęta mogą mieć twarze | Usunąć sprzeczne reguły z dokumentów Unity w T01. Wymienić aktywne uśmiechnięte krople na istniejący `weather-rain`. |
| D04 | Stare narzędzie skaluje wszystkie rabaty i stół | Sześć oryginalnych rabat, 36 kwiatów i stół Basi są chronione | `SceneAutoFixer` wymaga jawnej listy chronionych obiektów, trybu raportu i testu idempotencji. Nie uruchamiać jego obecnej masowej naprawy. |
| D05 | Opis podaje 72 C#, ok. 505 PNG, brak pełnego rigu | Odczyt: 83 C# pod Assets, 498 PNG ImportedEmber + 26 Art = 524; pakiet 2D Animation 16.0.1 i kod rigu już istnieją | Rozszerzać istniejące narzędzia. Audyt licencji obejmuje aktualny spis, nie historyczne 505. |
| D06 | Prompt zakłada URP 2D | Konfiguracja wskazuje Built-in, bez pakietu URP i bez aktywnego RenderPipelineAsset | Optymalizacja obecnego pipeline. URP tylko jako osobna propozycja z A/B, koszt L; SRP Batcher nie jest bieżącą bramką. |
| D07 | Różne liczby gatunków: 52/64/66 | Kanon danych zachowuje 66 rekordów; wersja 1.0 aktywuje 22 gatunki, pozostałe w aktualizacjach | Nie usuwać ID z danych i zapisów. Zakres 20 gruntowych + 2 szklarniowe określa rozdział 10; wszystkie istniejące grafiki trafiają do Inbox. |
| D08 | Raport importu mówi 30 poziomów | Źródłowy `WISDOM_LEVELS` zawiera 100 poziomów, 4 epoki | 30 oznacza również zakres obsługiwanych upraw gruntowych w obecnym C#, nie liczbę stopni Mądrości. |
| D09 | `content.js` daje 24 gruntowe, `land.js` powiększa pojemność do 40 | Wersja 1.0: 6→24 gruntowe i 4 szklarniowe. Po premierze: pojemność 24+8+8=40 na kolejnych parcelach, szklarnia 4→6→8 osobno | 24 to limit premiery i bazowej parceli, 40 to docelowy limit po rozbudowie. Dodatkowe 16 miejsc wymaga osobnego cennika i testu balansu; starego zapisu z >24 nie przycinać. |
| D10 | Materiał nazywa `weak` szóstą fazą wzrostu, starszy mówi cztery fazy | Sześć stanów ilustracji: seed/sprout/growing/bud/ready/weak; weak to stan osłabienia | Nie redukować istniejących grafik ani logiki do czterech faz. |
| D11 | UI z obrazka ma przykładowe 17/10000/2, ceny 150/300 i buźki | Obrazki są wzorcem kształtów, palety i układu; liczby i teksty wynikają z reguł gry | Nie wprowadzać cen z mockupów ani generowanych błędów językowych. Błękitna premium kropla to Rosa; woda do podlewania ma osobne wskazanie. |
| D12 | Import obejmował tylko wybrane aktualnie używane grafiki | Właściciel zatwierdził import wszystkich około 700 assetów 2D z raportu, również z PR #714 i wskazanych niescalonych gałęzi | T06: masowy import narzędziem „Ogrodek AI” do `Assets/ImportedEmber/Inbox`, z manifestem. Kwalifikacja do gry i licencja wydania są odrębnymi polami; nie pytać ponownie o zgodę na sam import. |
| D13 | Nieujednolicone saldo i niepełny przydział budżetu | Obowiązujący stan planu wskazany przez właściciela: 1000 początkowo, 3 zużyte, 997 pozostałe | Całe 1000 rozliczono w r.25, z rezerwą. To limity wydatków, a nie obowiązek zużycia; rzeczywistą wycenę joba odczytać przed wykonaniem. |
| D14 | Stare dokumenty zakładają interstitiale i płatne Koło | Bez reklam przerywających, bez płatnej losowości, bez presji utraty | Opcjonalne reklamy z nagrodą; Koło: darmowe i opcjonalna reklama, jawne szanse. |
| D15 | Rozwój bierny podobny do idle games | Nie ma automatycznego zbioru ani dochodu offline | Offline dojrzewają rośliny i wcześniej rozpoczęte procesy; wynik czeka na jawny odbiór. NPC dekoracyjnie pracują bez dopisywania zasobów. |
| D16 | „Bezobsługowy backend” i darmowa pogoda komercyjna | Serverless ogranicza utrzymanie, nie usuwa go. Open-Meteo free służy niekomercyjnym zastosowaniom | Prototyp może używać dozwolonego API; wydanie komercyjne musi mieć dozwolony dostęp albo jawnie oznaczoną pogodę ogrodową. Cache nie zmienia licencji. |
| D17 | Wymóg sklepu „AI Provenance Manifest” podany bez źródła | Manifest pochodzenia to obowiązkowa wewnętrzna bramka projektu; nie przedstawiamy go jako potwierdzonego uniwersalnego nakazu obu sklepów | Rejestr obejmuje wszystkie użyte assety. Blokada generatora nie dowodzi sama w sobie naruszenia praw. |
| D18 | Niepełny spis treści | W dostarczonym pliku D kończy się na początku rozdziału 4; brak E7 | Rozdziały 5–30 i kontrolę E7 zrekonstruowano z wymagań B/C. Są opisane jako autorska organizacja, nie odnaleziony tekst. |
| D19 | Stan portu i banku web pomieszany | Unity jest miejscem implementacji; web jest bankiem reguł i oryginałów | T06 pobiera również zatwierdzone pliki z zamkniętego PR i gałęzi, bez scalania całych starych PR-ów do Unity. Grok Bot scala nowe PR-y portu według CI i odbioru. |
| D20 | Garderoba zakłada awatara | Garderoba gracza i jej assety wypadają z produkcji; personalizacja domu zostaje | Stroje rzeczywistych NPC mogą wrócić po premierze jako odrębna kolekcja. |
| D21 | Brak nowych produktów z koncepcji | Plan obejmuje karnet sezonowy, Klub Ogrodniczki, style domu/szklarni i pakiety nawozu 5/15/40 | R.11 określa produkty i uprawnienia; nawozy oraz pierwszy styl w 1.0, karnet i Klub po premierze. Super nawóz ma też darmowe źródła z koncepcji: Halina co kilka dni, garnuszek tęczy i 1–3 dobrowolne reklamy dziennie. |
| D22 | Tęcza miała 24 h i stałą wypłatę Rosy | Efekt jakości z repo zostaje; garnuszek dostępny 20–40 min po rzeczywistym deszcz→słońce, roboczo 30 min | Jeden claim na weatherEventId; jawny wybór nawozu, rzadkiego nasiona lub kropli. Nie ma drugiej wypłaty na wzgórzu ani obowiązku otwarcia gry. |
| D23 | Powiadomienia miały inny limit | Maksymalnie 2 dziennie, opt-in, wspólna kolejka wszystkich powodów | Bazar, zbiór, wystawa i tęcza dzielą limit; cisza 22–9 (zał.), bez odtwarzania zaległych powiadomień. |
| D24 | Pełna wizja była zbyt szeroką premierą | Wersja 1.0 ma zamknięty zakres MVP i cel 4–6 miesięcy przy regularnej pracy (zał.) | R.10 i 27 wskazują zakres; T45 łowienie przed premierą, nowe duże miejsca oraz pełny katalog po niej. Gatunki spoza katalogu 22 zostają w danych i grafikach, wyłączone flagą zawartości (nie usuwamy ich), odblokowywane w aktualizacjach. |
| D25 | Role i zapasowe konta były pomieszane | Grok Bot koordynuje i scala; Codex 1 jako jedyny steruje Editor; Codex 2/3 są zapasem; Grok Build portuje logikę JS→C#, pisze testy i lokalizację PL (Cursor wyłącznie zastępczo, gdy Grok Build niedostępny) | Review Codex do 15.10, Claude od piątku 16.10; Gemini ocenia film. Właściciel może opcjonalnie realizować zadania Gemini 4 Argon Canvas w przeglądarce; nic od nich nie zależy. |
| D26 | Brak osobnych kart maski/testy/PL | T49: maski i shader; T50: port około 200 źródłowych plików testowych; T51: lokalizacja z plural.js | Mierzyć liczbę plików i przypadków oddzielnie; 762 masek z raportu to liczba do sprawdzenia, nie potwierdzona liczba samych .rgba. |
| D27 | Dwie definicje konturu | Docelowy kolor nowych konturów: `#5c3d2e` | Zakres `#5b3a22`–`#6a4126` pozostaje tolerancją istniejących zaakceptowanych grafik; bez ich masowego przemalowania. |
| D28 | Rola psa nie była ustalona | Autonomiczny kompan ogrodowy z czerwoną obrożą: powitanie, siad, węszenie i głaskanie dotykiem | Bez sterowania, zbioru, pieniędzy i kar za brak karmienia; w 1.0 jeden wariant, kosmetyczne umaszczenia po premierze. |

## Otwarte decyzje z domyślnym rozwiązaniem

| ID | Do czego potrzebna | Przyjęte teraz | Kiedy rozstrzygnąć |
|---|---|---|---|
| O01 | Referencyjna skala sprzed masowego skalowania | Zabezpieczyć obecny stan i porównać z dowodami zaakceptowanych kwiatów; bez samoczynnego cofania całego projektu | T02, przed jakąkolwiek zmianą świata |
| O02 | Komercyjna prawdziwa pogoda przy zakazie nowych opłat | Pogoda ogrodowa jako działający fallback; API jako niekomercyjny prototyp | Przed T35 i sprzedażą/reklamami; nie blokuje ogrodu |
| O03 | Dostępność konkretnego modelu w Cursor/Claude/Gemini/Grok | Profile i alternatywy z rozdziału 25; wpis rzeczywistego modelu w zadaniu przed wykonaniem | Przy uruchomieniu danego narzędzia |
| O04 | Ceny produktów, rodzaj „Bez reklam” i sklepowe konta | Oferty wyłączone flagą; bez zakupu i bez SDK reklam w pierwszym wycinku | Po playteście i przed T36–T39 |
| O05 | Docelowe telefony | Jeden fizyczny Android właściciela + słabszy Android i iPhone przed wydaniem | T17; zanotować modele, OS, pamięć i rozdzielczość |
| O06 | Tożsamość Pana Jana poza portretem | Sąsiad naprawiający przedmioty, nigdy grywalny; użycie posiadanego portretu | Odbiór rozszerzonej obsady, bez generacji na start |
| O07 | Niektóre źródłowe commity mogą być niedostępne | Zgoda na import już jest; brak źródła zapisać w manifeście jako blokadę odzyskania, bez wymyślania zastępstwa | T06; sprawdzić lokalne obiekty Git, następnie przypięte źródło |
| O08 | Wielkość, układ kanałów i metadane masek .rgba | Konwersja dopiero z wymiarami i kontraktem tintMaskMaterial.js; wadliwe pozycje raportować | T49; nie zgadywać formatu po samym rozszerzeniu |
| O09 | Dokładna siła super nawozu i ceny paczek | 20% pozostałego wzrostu, raz na cykl (zał.) pozostaje oznaczonym założeniem; darmowe źródła (Halina co kilka dni, garnuszek tęczy, 1–3 reklamy/dzień) są ustalone; paczki 5/15/40 są ustalone | T24 i T36, przed cennikiem sklepu |
| O10 | Cena Klubu/karnetu i nieodebrane nagrody sezonu | Klub miesięczny; karnet z realną porą roku, archiwum odbioru nagród; przykładowe kwoty z koncepcji nie są finalne | Przed aktualizacją wprowadzającą te produkty |

`koncepcja-gry.md` dostarczono i przeczytano przy aktualizacji. Brak pełnego E7 nadal zastępuje jawna kontrola spójności. Zgoda na masowy import jest udzielona; pozostałe otwarte decyzje dotyczą konkretnych nieznanych danych i przyszłych produktów.

## Aktualizacja 14.10

Punktowa edycja na polecenie właściciela, z zachowaniem 30 rozdziałów i numerów T01–T48. Dopisano T49–T51; T45 przeniesiono do F2.

| Punkt właściciela | Zmienione miejsca |
|---|---|
| 1. Całkowite usunięcie postaci | D01–D02, D20; biblia r.2/4/8/12; T03–T05; instrukcje i QA. Pozostaje tylko techniczna karta usunięcia poprzedniej integracji. |
| 2. Wszystkie assety | D12/D19; biblia r.8/15; T06; plan assetów, wszystkie pominięte rodziny i Inbox/manifest. |
| 3. Koncepcja | D21–D23; biblia r.5/7/9/11/13/21; T20/T32/T36/T37/T45; tęcza, nawóz, produkty i powiadomienia. |
| 4. Premiera i aktualizacje | D07/D09/D24; biblia r.10/26/27/29; zakres każdej karty i wcześniej T45. |
| 5. Kredyty | D13; biblia r.25; dane budżetu i kontrola sumy 1000 = 3 + 997. |
| 6. Role | D25; biblia r.25; autorzy kart i instrukcje; ręczne zadania Canvas dla właściciela. |
| 7. Trzy brakujące karty | D26; biblia r.15/18/22; T49–T51 i QA. |
| 8. Grządki, kontur, pies | D09/D27/D28; biblia r.3/4/5/8/12/30; T21/T31. |

Otwarte pytania po edycji: O01–O10 powyżej. Do decyzji produktowej pozostają przede wszystkim siła/ceny nawozu, warunki i ceny Klubu/karnetu oraz dopuszczony komercyjny dostawca pogody. Wymiary masek i dostępność commitów sprawdza wykonawca z plików; nie trzeba prosić właściciela o odgadywanie tych danych.

## Aktualizacja 14.10 (Grok Bot)

Delikatne poprawki na polecenie właściciela, wykonane przez Grok Bot. Numeracja T01–T51 i D01–D28 bez zmian; dodano tylko T00. Kopia folderu sprzed poprawek: `_kopia_przed_poprawkami_14-10.zip` w tym folderze.

| # | Zmiana | Miejsca |
|---|---|---|
| 1 | `Prompt dla codexa.md` → `ZRODLO_prompt_dla_Astry.md` z nagłówkiem „Nieaktualne źródło planowania. Wykonawcy startują z PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md”. Treść poza nagłówkiem bez zmian; wiersze dopisków przesunięte o 2 (276–286). Nowy rozmiar i SHA256 wpisane do `materialy-wejsciowe.csv` | AGENTS, 00_ZACZNIJ_TUTAJ, 01 (hierarchia), 04 (krok 0), 08, dane/materialy-wejsciowe.csv |
| 2 | Nowa karta **T00** — prywatne repo GitHub dla `ember-unity`, `.gitignore` Unity, Git LFS dla grafiki i audio, push bieżącego stanu, GameCI (build + UTF) na PR, ochrona gałęzi. Autor Grok Bot; wymaga zgody właściciela na GitHub. T01 zależy od T00. Liczba kart: 52 (T00–T51) | 03, 02 r.27/30 (kolejka, F0, tabela), 00, STATE, dane/zaleznosci-zadan.json, dane/pokrycie-wymagan.csv, walidator |
| 3 | Gatunki spoza katalogu 22 zostają w danych i grafikach, wyłączone flagą zawartości (bez usuwania), odblokowywane w aktualizacjach | 02 r.10, D24 |
| 4 | Super nawóz: darmowe źródła z koncepcji (Halina co kilka dni, garnuszek tęczy, 1–3 dobrowolne reklamy/dzień) obok paczek 5/15/40; siła 20% raz/cykl nadal (zał.) w O09 | 02 r.10, D21, O09, T36 |
| 5 | Role: Grok Build = główny autor portu JS→C#, testów UTF i lokalizacji PL; Cursor wyłącznie zastępczo/pomocniczo, gdy Grok Build niedostępny. Zadania Gemini 4 Argon Canvas dla właściciela są opcjonalne i niczego nie blokują | D25, 02 r.25, 03 (wstęp i autorzy kart), 04, STATE, pokrycie-wymagan.csv |
| 6 | `waliduj_plan.py` działa na Windows i Linux: ścieżki z `\` normalizowane, katalogi Unity/źródeł JS można wskazać zmiennymi `OGRODEK_UNITY_ROOT` / `OGRODEK_SOURCE_DIR`. Walidacja na kopiach 16 plików kontrolnych z BOK-016: pełny PASS | narzedzia/waliduj_plan.py, WALIDACJA.md, dane/wynik-walidacji.json, AGENTS |
| 7 | Przegląd spójności: usunięto ostatnią wzmiankę o „dziewczynce” (00: „dawny komponent ruchu postaci”); start od T00–T06; kolejki i liczby kart zaktualizowane; saldo 1000 = 3 + 997 sprawdzone we wszystkich plikach — spójne. Tytuły poziomów „…Ogrodniczka” i słowo „graczka” (osoba grająca) pozostają celowo | 00, 02, 03, STATE |


## Decyzje wlasciciela 14.10.2026 (lista 19:30)
- **(14.10, lista 19:30)** Baseline T02 zaakceptowany wylacznie jako ochrona techniczna. Wlasciciel: scena wyglada jak rano - losowe ustawienie, rozne skale, zbedne obiekty. Porzadek ukladu = karta T52 (Codex 1, przed/po do akceptacji).
- **Podlewanie:** ziemia po podlaniu widocznie ciemnieje (mokra) i przesycha z czasem; **mozna przelac** rabate - widoczny efekt i konsekwencja dla rosliny (T03, Grok Build).
- **Reklamy:** tylko dobrowolne za nagrode, bez pelnoekranowych.
- **Pies z czerwona obroza zostaje** w wersji 1.0. *(15.10 11:12: zwierzęta, w tym pies, robimy dopiero w T31, w jej miejscu w planie; nie są wymagane w bieżących kartach — patrz decyzje 15.10 11:12.)*
- **Limit rabat w 1.0 = 24.**
- **Karnet sezonowy i Klub Ogrodniczki poza 1.0**, ukryte flaga do czasu testow.
- **1063 zaimportowane grafiki** commitujemy do repo przez Git LFS (osobny PR) i integrujemy w calej grze (T53). Wlasciciel ma licencje na wszystkie assety; Codex 1 moze tworzyc wlasne narzedzia edytora.
- Nowe karty: T52 porzadek ukladu ogrodu (Codex 1, wysoki priorytet), T53 integracja assetow z Inbox (Grok Build + Codex 1).


## Decyzje i ustalenia 15.10.2026

- **(09:32)** Pierwsza wersja T52 (#12) odrzucona przez właściciela: „układ jest zły”. Wzorzec docelowy układu: `Docs/Plan/Referencje/T52/07-owner-ref.jpg` (obraz właściciela) + R01/R04/JS. Karta T52 przebudowana (09:38).
- **(10:32)** Każda karta wizualna: pętla samokontroli (render ↔ wzorzec, checklista, maks. 4 iteracje) i walidator `LayoutValidator`; jedna końcowa ocena Gemini (≥ 8/10) robiona przez koordynatora.
- **(10:33)** Lokalny Unity MCP podłączony do Codex i Grok Build jako szybki podgląd sceny.
- **(10:45–10:47)** Folder „Mój ogródek” (plan GPT 6 Astra poprawiony przez Grok Bot + materiały) ma być w repo jako jedno źródło prawdy. Wzorce z planu muszą być przypięte do kart: każda karta wizualna ma sekcję „Wzorce (obowiązkowe)”, każda karta linię „Dokumenty”, mapa w `Docs/Plan/WZORCE_INDEX.md`, audyt w `Docs/Plan/AUDYT_MOJ_OGRODEK_15-10.md`. T53 wpisana do `03_PLAN_WYKONAWCZY.md` po T52 (kolejność bez zmian).
- **Rozstrzygnięcia techniczne koordynatora (do wglądu):** gdzie dokumenty podają dwie wartości, obowiązuje ostrzejsza: cel dotyku ≥ 52 px (STYLE_BIBLE_v1) zamiast 48, tekst roboczy 18 / minimalny 16. Kolor konturu bez zmian: `#5c3d2e` (D27; `#5c3a22` ze STYLE_BIBLE_v1 mieści się w tolerancji).
- **Do decyzji właściciela (lista 19:30)** — punkty (1)–(3) rozstrzygnięte 15.10 11:12 (niżej), otwarty zostaje (4): (1) dolny pasek 4 wejścia (biblia r.9.1) czy 5 jak na R01/07/JS; (2) start z pustym ogrodem czy 6 rabat (`PLOT_START`, F7); (3) źródło grafiki psa (brak sprite'a w repo Unity i w zwierzętach JS; generacja = kredyty); (4) propozycje [P] z koncepcji, np. 1–2 niekupione miejsca z tabliczką „Na sprzedaż” w kadrze.

## Decyzje właściciela 15.10.2026 11:12

- **Dok = 5 wejść**, w kolejności: **Sklep, Spiżarnia, Urządź, Okolica, Album** (jak R01, `07-owner-ref.jpg` i gra JS). Zastępuje „4 wejścia: Sklep, Pracownia, Sąsiedzi, Więcej” z biblii r.9.1 (r.9.1 poprawiona). Dotyczy T10 i każdej karty, która pokazuje dok.
- **Start = 6 PUSTYCH rabat.** Nowy profil zaczyna z sześcioma pustymi rabatami; graczka sadzi pierwsze nasiona w samouczku (T13, pytanie F7 zamknięte). Chronione obiekty T02 (6 rabat, 36 kwiatów, stół) zostają w scenie bez kasowania — nowy profil nie wypełnia rabat kwiatami (np. `PrepareEmptyStart`), a zasadzone rośliny pochodzą z akcji graczki.
- **Zwierzęta, w tym pies, na razie pomijamy** — zgodnie z planem robi je T31 (F3), która zostaje na swoim miejscu. Wymóg psa usunięty z bieżących kart (T04, T52) i z zadania F4 oceny koordynatora; brak psa w scenie nie jest błędem bieżących PR. Źródło grafiki psa ustalamy dopiero przy starcie T31. D28 (rola psa) pozostaje opisem T31.
