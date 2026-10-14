# Mój Ogródek / Ember Isles — 14.10.2026

Kontynuacja czatu „Sprawdź projekt Ember Isles” z 13.10.2026. Aktualny projekt: `C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity`, scena `Assets/Scenes/MojOgrodekSprite.unity`, Unity 6000.6.5f1. Odrębny port Unity; repo Three.js nie było modyfikowane w tej sesji.

## Założenia

Zachować ogród 2D/2.5D, zaakceptowane kwiaty, źródłowe mechaniki i istniejące grafiki. Halina jest NPC. Rozwijać jakość obrazu i czynności mieszkańców według ArtDirection, z inspiracją Cats & Soup. Zwierzęta mają niższy priorytet. Bez dokupowania kredytów i płatnych API. Użytkownik autoryzował używanie istniejących 1000 kredytów Unity AI.

## Wykonane w tej sesji

- Odzyskano kontekst przerwanej wczorajszej pracy i rzeczywiste połączenie CLI/Pipeline z otwartym Unity. W projekcie zachowano istniejące niecommitowane zmiany Mądrości, dźwięków i pracowni.
- Naprawiono przycięcie pełnego tytułu i punktów Mądrości: większe pole, przesunięty pasek i początek listy nasion.
- Naprawiono instalator przewijania własnych bukietów: wyszukiwanie ScrollRect obejmuje nieaktywne rodzicielskie obiekty. Powiązanie zostało zapisane w scenie.
- Poprawiono powtarzalność helpera QA: istniejące wiersze prezentów są ponownie używane; sprawdzanie przycisków po przewinięciu czeka na wyrenderowanie maski. Dodano pełne stack trace do raportu błędu.
- Dodano `AgentScripts/GardenLiveObserver.cs`: jawne, ograniczone do 1–300 sekund odczyty wnętrza Unity do czterech razy na sekundę. Odczytuje stany/klipy Animatorów, części postaci, pozycje, przyciski i ich prostokąty, widoczność sprite'ów, stan gry i nowe ostrzeżenia/błędy. Nie steruje grą ani nie zapisuje profilu. W próbie Play Mode: 119 próbek, pięć Animatorów, klatki 325–2038, bez zarejestrowanych nowych ostrzeżeń/błędów. Ostatni obserwator został automatycznie zatrzymany.
- Wykonano test generatorów Unity AI przez API zainstalowanego Assistanta. Odczyt konta potwierdził aktywną subskrypcję, zgodę na generatory i 1000/1000 kredytów.
- Kling V3 I2V Standard wycenił próbę animacji Basi na 13 kredytów, ale serwis zablokował ją jako rozpoznawalną postać chronioną prawem autorskim. Nie powstała użyteczna animacja. Saldo po zablokowanej próbie nadal 1000. Puste placeholdery usunięto.
- GPT Image 1.5 przez Unity AI wygenerował ikonę nasion rzodkiewki z referencji `seed-packet-daisy.png`. Wycena 5; odczyt salda po próbie: 997. Faktyczny odczyt jest ważniejszy niż wstępna wycena. PNG ma przezroczyste narożniki; dodatkowe usuwanie tła zostało odrzucone lokalnie jako zbędne. Ikona została podłączona do katalogu, sklepu i sadzenia; import ograniczony do 256 px. Rzeczywisty widok sklepu 390×844 sprawdzono wizualnie.

## Weryfikacja

Końcowy scenariusz pracowni 390×844: 1293 sprawdzenia PASS, bez błędów; dotyk, przewijanie, jakość, bukiety i zachowanie profilu. Wcześniejsze próby 540×960 odsłaniały wyżej wymienione błędy; nie deklarujemy końcowego pełnego PASS 540×960 po wszystkich poprawkach. To testy widoku edytora, nie fizycznego telefonu.

Aktualny natywny klip Basi `Basia_ArrangeBouquet_SingleOutlineCandidate.anim`, wybrany już przez poprzednią sesję, przeszedł bieżącą próbę Play Mode: 144 zarejestrowane klatki, powrót/przerwania/kontakt, rootViolations=0, legViolations=0, runtimeErrors=0. Obraz powrotu został obejrzany. To dowód działania; jakość gestu nie dorównuje jeszcze dopracowanej produkcji mobilnej.

Zapisany projekt ma sześć oryginalnych rabat i 36 kwiatów. Osiem rabat w QA pochodziło z izolowanego profilu. Oba pliki normalnego profilu zachowały SHA256 sprzed pracy. Play Mode zatrzymano, override QA usunięto, brak komponentów Evidence w scenie. Scena zapisana. Nie wykonano nowego APK ani testu telefonu; wczorajszy APK nie zawiera dzisiejszych zmian. Nie wysyłano nowych zmian na GitHub.

## Co brakuje do efektu Cats & Soup

Grywalny podstawowy wycinek już istnieje. Największy brak to regularna, czytelna aktywność mieszkańców i spójność oprawy: więcej pełnych czynności z przygotowaniem, kontaktem dłoni z przedmiotem, pracą i powrotem; mruganie i reagowanie twarzy; dopracowanie skali/obrysu/rozdzielczości postaci względem otoczenia; mniej powierzchni zajętej przez stałe UI; dyskretne dźwięki i animacje połączone z konkretnymi czynnościami. Ruch samego root obiektu nie zastąpi animacji.

Następne priorytety: wizualny odbiór powrotu ręki Basi na końcowych klatkach, dodatkowa pełna czynność mieszkańca z istniejących części, poprawa kadru głównego ogrodu, ujednolicenie brakujących ikon wspólną referencją, następnie urządzenie/dekoracje i kolejne systemy źródłowe. Pełny port nadal obejmuje wiele domen: relacje, wystawy, sezony, remonty, wyprawy itd.

Robocze oszacowanie dla dopracowanego pojedynczego ogrodu: kilka większych iteracji artystycznych i animacyjnych; rząd 1–3 tygodni skupionej pracy małego zespołu, zależnie od jakości nowych assetów i poprawek po próbach na telefonie. To szacunek planistyczny, nie gwarancja terminu ani oszacowanie całej rozbudowanej gry. Całość wymaga osobnej wyceny pozostałych systemów.

## Obserwator

Wywołanie z katalogu projektu:

```powershell
unity command run_script --file AgentScripts/GardenLiveObserver.cs --entry GardenLiveObserver.Start --args '["C:/absolute/observation-directory",30]' --project-path . --caller plugin --skill unity-cli --result-only
```

Wynik: `samples.jsonl` i `latest.json`. Odczyty pokazują stan silnika w czasie; nie są ciągłym strumieniem wideo do modelu i nie dowodzą samodzielnie jakości obrazu. Obraz i rzeczywiste klatki nadal służą ocenie wyglądu, szwów, ruchu i zasłaniania postaci.

Źródła funkcji: [Unity Credits](https://docs.unity.com/en-us/ai/credits/credits-about), [OpenAI Computer use](https://developers.openai.com/api/docs/guides/tools-computer-use). Bieżące saldo i możliwości połączenia potwierdzono lokalnymi narzędziami, nie samą dokumentacją.
