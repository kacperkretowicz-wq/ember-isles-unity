# Start uszczuplony i samouczek D1–D3 — wynik Codexa

16.10.2026, Europe/Warsaw. Worktree `/workspace/wt-start-samouczek`, gałąź `codex/start-samouczek-3dni`, baza i bieżący HEAD `b2a15a2dfa8455bf4009d37ba2545ef85762cc11`. Nowy wynik tego zlecenia, nie historyczny raport Unity.

**Gotowe: specyfikacja, dane, czysta logika C#, testy i symulator offline. Parametry produktu są propozycją do odbioru.** Nie wykonywano integracji z grą ani testów Unity/iOS. Bez commitów i pushów.

## Co przygotowano

- [Specyfikacja 09](/workspace/wt-start-samouczek/Docs/Plan/PLAN_PRODUKCJI/09_START_I_SAMOUCZEK_3_DNI.md): liczby startowe z uzasadnieniem i statusem, sesja minuta po minucie, D1–D3, 16 kroków z celami/warunkami/podpowiedziami/nagrodami/odsłonięciami, pomijanie, zapis, wznowienie, przypadki brzegowe i jawny rejestr sprzeczności.
- `Docs/Plan/PLAN_PRODUKCJI/dane/samouczek-3-dni.json` i równoważny CSV; osobno `samouczek-konfiguracja.json` jako jedyny plik nowych parametrów monet. Istniejących cen/straganu nie zmieniono.
- `Assets/Scripts/Onboarding/`: maszyna stanów, serializowalny DTO, BCL JSON, walidacja. Własny asmdef z `noEngineReferences: true`, puste zależności i `overrideReferences: true`. Kompiluje się osobno jako .NET Standard 2.1 / C# 9.
- `Assets/Tests/EditMode/Onboarding/`: wspólne testy NUnit w osobnym asmdef. `Tools/OnboardingSim/` linkuje te same pliki testowe i referencjonuje core kompilowany z tych samych źródeł.
- Instrukcja i `run-offline.sh`; lokalny cel `dotnet test` uruchamia rzeczywisty `NUnitTestAssemblyRunner`, bez pobierania adaptera/NuGet i bez Unity. Symulator trzech dni dla 15/45/90 min/dzień, dodatkowo te same profile bez monet, zwykłych nasion i wody.

Stan początkowy do odbioru: **6 pustych grządek, 1 szybkie nasiono stokrotki + 5 zwykłych, 12 monet, dotychczasowe 24 wody, 0 Rosy i materiałów**. Po pierwszej sprzedaży jedno zwykłe nasiono zamiast zużytego prezentu. Uprawa i stragan dostępne od początku; stragan przy zachodniej drodze, bez beczek. Kolejny system to opcjonalna rozbudowa D2 po wcześniejszym zamkniętym obiekcie i odstępie aktywnego czasu. D3 utrwala pętlę. To łącznie trzy systemy w pierwszym tygodniu, wliczając startowe.

## Testy — nowe uruchomienie

Polecenie z worktree:

```bash
bash Tools/OnboardingSim/run-offline.sh
```

Wykorzystano istniejący SDK .NET **8.0.318**, MSBuild 17.10 i lokalny NUnit z instalacji Unity 6000.6.5f1. Uruchomiono wyłącznie `dotnet`, bez procesu Editor. Projekt ma puste źródła NuGet, lokalne targeting packs i referencję plikową do NUnit; **0 instalacji pakietów, 0 kredytów**.

**NUnit: 72 PASS, 0 FAIL, 0 SKIP, 0 INCONCLUSIVE** (64 wspólne przypadki EditMode uruchomione poza Unity + 8 dodatkowych przypadków modelu offline). Kompilacja obu projektów bez ostrzeżeń i błędów. XML końcowego przebiegu: 16.10.2026 **20:08:20–20:08:22 CEST**.

Zakres: każdy prefiks 0–16 i aktywny krok po serializacji, wcześniejszy zbiór przed wskazówką podlewania, prawdziwy zwykły cykl przed wskazówkami, jeden cel, zapowiedź przed odblokowaniem, przerwy aktywne/offline, wiek 24/48 h, cofnięty zegar, uszkodzony/future DTO, stabilne ID nagród po przerwaniu między zastosowaniem a potwierdzeniem, ukryta pomoc, odłożenie zakupu, JSON/CSV, odrzucanie czwartego systemu i niezgodnej polityki powiadomień. Model sprawdza granicę prezentu 25 s i zwykłego cyklu 900 s.

Dowody: [log testów](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/dotnet-test.log), [NUnit XML](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/nunit-results.xml), [log symulatora](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/simulator.log), [pełny raport](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/symulacja-3-dni.md), [JSON z hashami danych](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/symulacja-3-dni.json), [CSV zdarzeń](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/symulacja-zdarzenia.csv).

## Wnioski symulacji

| Profil | Pierwsza sprzedaż | Zapowiedź rozbudowy | Udostępnienie rozbudowy | Zakup w modelu | Koniec prowadzenia | Utknął |
|---:|---|---|---|---|---|---|
| 15 min/dzień | D1 09:02 | D1 09:12:30 | D2 09:07:30 | Odłożony; nadal 6 grządek | D3 09:00:30 | Nie |
| 45 min/dzień | D1 09:02 | D1 09:12:30 | D2 09:00 | Odłożony; nadal 6 grządek | D3 09:00:30 | Nie |
| 90 min/dzień | D1 09:02 | D1 09:12:30 | D2 09:00 | Tak; 8 grządek | D3 09:00:30 | Nie |

Warianty zerowych zasobów również kończą prowadzenie: 3/3. Pierwsza sprzedaż przesuwa się do 09:02:30 przez osobny darmowy pobór wody. Profil 15 min widzi rozbudowę o 09:08 w D2. We wszystkich 6 przebiegach: **maks. 1 cel, 1 zapowiedź/nowy system naraz i w przesuwanym oknie 10 aktywnych minut, 3 systemy łącznie, 0 monet offline, 0 nieodebranych intencji nagród**. Początkowy rdzeń ma dwa dostępne systemy, a prowadzenie pokazuje ich czynności kolejno.

Najkrótsza pierwsza sesja kończy się przed zwykłym zbiorem: plon odbierany dopiero w D2. To prawidłowe oczekiwanie, nie utrata ani blokada. W niskim starcie nie można obiecywać zakupu pary w D2; „Później” jest istotną drogą ukończenia. Krótkie kroki D3 zaliczają wcześniejsze prawdziwe sprzedaże, nie wymuszają sztucznego powtarzania. Wolna gra nie otwiera wielu systemów po samym powrocie.

To **model prowadzenia**, nie pełny test ekonomii PR#48. Założenia: jedna akcja co 30 s, jedna sztuka plonu, brak stresu i limitu magazynu, umowne zużycie wody, gotowa darmowa studnia, modelowy klient co 120 s. Bez implementacji prawdziwej kolejki straganu i fizycznego kill/reload iOS. Kwoty modelowe są parametrami z jednego nowego pliku; nie stroją produkcji.

## Ochrona zakresu i dalsza integracja

Audyt **4180/4180 PASS** względem HEAD: wszystkie śledzone Assets, ProjectSettings, Packages, AgentScripts, Tools, mapa v3 i obrazy repo pozostały zgodne z bazą. Z tego 1860 plików LFS sprawdzono po SHA256 oryginalnych bajtów, pozostałe po identyfikatorze Git blob — bez filtra LFS. [Dowód](/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/protected-files-audit.json). Nowe pliki samouczka są poza bazą; jedyny zmieniony istniejący dokument to `Docs/STAN_PROJEKTU.md`.

Nie uruchamiano Unity, PlayMode/batchmode, nie zmieniono scen/prefabów/v3/grafik/narzędzi scen i istniejącej ekonomii. Nie czytano plików uwierzytelniających. Nie wykonano commit/push, instalacji pakietów ani generacji. Normalny profil gracza nie był otwierany.

Następna osobna integracja ma wykorzystać aktualne `NativeGarden`, zegar upraw, zapis, rejestr paragonów, ofertę Basi, wspólny selektor celu i katalog odblokowań. Nie wolno sumować/nadpisywać zasobów starego profilu na podstawie nowego startu. Trwała deduplikacja nagród musi być w tej samej kopercie zapisu co portfel. Dom L2 wizualnie/L1 ekonomicznie, czteroelementowy dok bez Albumu i lokalizacja straganu pozostają zadaniami odpowiednich autorów.

## Pytania tak/nie do Kacpra

1. Czy akceptujesz **12 monet, 1 szybkie + 5 zwykłych nasion stokrotki i dotychczasowe 24 wody**, bez Rosy, materiałów, nawozu i gotowych plonów?
2. Czy pierwszy tydzień ograniczamy do **uprawy, straganu i opcjonalnej rozbudowy**, a dzień 3 utrwala pętlę bez nowego systemu próśb/warsztatu?
3. Czy D2/D3 liczymy jako **24/48 h wieku ogrodu**, a odstęp jako **10 minut aktywnej gry**, z zachowaniem przerwy po powrocie offline?
4. Czy zakup pierwszej pary może nastąpić później niż D2, z **„Później” bez blokady samouczka**? W tej próbie profile 15 i 45 min wybierają tę drogę.

Sprzeczności są wypisane w sekcji 9 specyfikacji, bez edycji starszych decyzji. Szczególnie: 120→12 monet, rozbudowa 3–5 min/start M1→D2, Album i pies w starym planie, stragan L7→start oraz nierozstrzygnięte produkcyjne jednostki wody. Akceptacja tego wyniku logiki nie zastępuje decyzji o tych parametrach ani odbioru gry.

## Lokalizacja raportu — ograniczenie środowiska

Próba skopiowania tego raportu do zleconego `/workspace/koordynacja/noc/codex-c-etap/WYNIK.md` zwróciła `Read-only file system`. Sandbox zezwala na zapis w tym worktree i `/tmp`; katalog koordynacji jest tylko do odczytu. Nie obchodzono ograniczenia. Pełny wynik pozostaje tutaj: `/workspace/wt-start-samouczek/Tools/OnboardingSim/Results/WYNIK.md`. Koordynator może skopiować ten plik do docelowego katalogu ze swojego środowiska.
