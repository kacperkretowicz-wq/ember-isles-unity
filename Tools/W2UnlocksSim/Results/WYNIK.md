# W2 — logika odblokowań, wynik 16.10.2026

**Zaimplementowano i sprawdzono czysty C#. Ostatni NUnit: 20:59:27–20:59:32 CEST, 140 PASS, 0 FAIL/SKIP/INCONCLUSIVE.** Termin 21:55 dotrzymany. Nie uruchamiano Unity; nie wykonano integracji runtime/UI/iOS ani commit/push.

Worktree `/workspace/wt-w2-logika`, gałąź `codex/w2-logika-odblokowan`, niezmieniony HEAD `c638387b8ca88e256e6b6b4fcde502ee89039f2b`: main `0af8ecd` + scalona gałąź #55. Model wykonawczy: Codex, GPT-6, bieżący kontekst sesji; bez agentów pomocniczych. Koszt: 0 kredytów, 0 instalacji pakietów.

## Co zrobione

- `Assets/Scripts/W2Unlocks/`: własny `Ember.W2Unlocks.asmdef`, `noEngineReferences: true`, zależność tylko od `Ember.Onboarding`. Dane, portfel/interfejs gotowości, tabliczki, zakup, proces przeszkody, zapis i walidacja. Bez UnityEngine/UnityEditor.
- `Docs/Plan/PLAN_PRODUKCJI/dane/w2/`: **49 zakupów i 50 przeszkód**, wyłącznie pola logiczne i ID obiektów; bez geometrii, skal, scen i assetów. SHA256 pięciu oryginałów r8 oraz eksportu w `source-hashes.json`. Powtarzalna ekstrakcja: `Tools/W2UnlocksSim/extract-r8.py --check`.
- Przeszkody: jawne przygotowanie → opłacenie → `Clearing` → `Ready` na zegarze UTC → jawny claim → `Claimed`. Offline tylko upływa timer, nie przybywa monet, XP ani materiałów. Ten sam obiekt nie może być opłacony/odebrany drugi raz.
- Zakup sprawdza poziom, rozdział, zależności katalogu i harmonogramu, dzień, wcześniejszą zapowiedź, aktywny odstęp, gotowość efektu, cel i środki. Dziewięć par dochodzi do 24 rabat i kosztuje razem 1800 monet. Rezerwy X7 zachowują łącznie 34000 z danych. Stodoła pozostaje rezerwą terenu; moduł niczego nie buduje.
- Tabliczki: `Hidden`, `Locked` („Od stopnia X”), `Soon` („Wkrótce”), `Buyable` z kosztem, `InProgress`, `Unlocked`. Saldo i przyczyna blokady są osobne. Dla gotowego procesu tekst „Gotowe do odbioru”. Nigdy „Na sprzedaż”.
- Rozszerzono **istniejący `OnboardingMachine`**, zamiast tworzyć drugi selektor. Wspólne są zegar aktywności, odstęp, budżet i rezerwacja celu. Samouczek ma pierwszeństwo także między krokami; opcjonalny zakup pierwszej pary jest tym samym celem co jego krok 11. Oczyszczanie zajmuje cel aż do odbioru. Nowa mechanika wymaga co najmniej 600 aktywnych sekund; kolejne przeszkody znanej mechaniki nie są nowymi systemami.
- Wersjonowany `W2StateDto` obejmuje samouczek, wspólny cel, zapowiedzi, zakupy, timery, intencję i paragony. Restore waliduje spójność i nie mutuje wejścia; uszkodzony/obcy/nowszy zapis jest odrzucany, bez tworzenia pustego ogrodu. Cofnięty UTC nie cofa postępu. Host nie może traktować offline jako czasu aktywnego.
- Dwufazowe `Prepare*` → trwały zapis intencji → `ApplyPending` → trwały zapis całej rewizji. `IW2Wallet` ma atomowy paragon ID+payload. Przerwanie po zmianie portfela pozwala ponowić ten sam ID bez drugiej opłaty/nagrody. Jednoznaczna odmowa bez skutków zwalnia nieopłacony cel; odmowa odbioru zachowuje gotową nagrodę. Wyjątek zachowuje intencję. Wszystkie kwoty W2 pochodzą z katalogu.

Default `IW2SystemReadiness` nie udostępnia przyszłych systemów. Po osiągnięciu poziomu pozostają „Wkrótce”, bez pobierania opłaty. Testowy adapter potwierdza, że po rzeczywistym udostępnieniu efektu działają również zakup rezerwy i koszt parceli z materiałami. Nieuzgodnione progi 0 pozostają zamknięte niezależnie od adaptera. W tej pracy nie udostępniono żadnego z tych systemów produkcyjnie.

## Testy i dowody

Uruchomienie: `bash Tools/W2UnlocksSim/run-offline.sh`. SDK **8.0.318** z podanej instalacji; core .NET Standard 2.1 / C# 9, runner .NET 8. Źródła NuGet są wyłączone; NUnit pochodzi z lokalnej instalacji Unity. Sam Editor nie był uruchamiany.

| Zestaw | PASS |
|---|---:|
| Dotychczasowe wspólne testy Onboarding | 64 |
| Nowe wspólne testy W2 w `Assets/Tests/EditMode/W2Unlocks` | 60 |
| Dotychczasowy model samouczka | 8 |
| Nowy model tygodnia W2 | 8 |
| **Razem** | **140** |

To wykonanie NUnit offline tych samych plików testów, bez deklaracji uruchomienia Unity EditMode. Kompilacja bez nowych ostrzeżeń/błędów. Testy obejmują granice timerów 30/45/60 s, wszystkie fazy zapisu/reload, D3/D8 i kolejne pary do D31, materiały, brak monet, jawny odbiór, requestId collision, powtórzenie operacji oraz awarię po zmianie portfela dla zakupu/startu/claimu. Obejmuje także nowszy/uszkodzony zapis, zmienione kwoty, zgubione/zdublowane paragony, cofnięty zegar, granicę zakresu UTC, priorytet samouczka i wspólny limit nowości.

- `nunit-results.xml`, `dotnet-test.log`: dokładny końcowy wynik.
- `symulacja-7-dni.json`, `symulacja-7-dni.md`, `zdarzenia.csv`: osiem przebiegów i chronologia.
- `r8-consistency.json`: **61 PASS** — zgodne dwie kopie harmonogramu, ceny/poziomy/ID/zależności dziewięciu par oraz ID/koszty/czasy/nagrody 50 przeszkód.
- `protected-files-audit.json`: **3882/3882 pliki zgodne z HEAD**, w tym 2 sceny, 15 prefabów, 1641 plików grafiki/audio, oryginalne C#, metadane i ustawienia. LFS porównano po SHA256 albo identycznym pointerze. Bez zmian cen straganu, narzędzi scen, mapy v3 i chronionych obiektów. Poza nowymi katalogami zmieniono wyłącznie dwa pliki Onboarding, metodę rozszerzenia modelu upraw i `Docs/STAN_PROJEKTU.md`.
- `run-metadata.json`: SHA256 kodu, testów, danych i końcowych wyników. Nie odczytywano profilu ani plików z danymi uwierzytelniającymi.

Otworzono wzorce T13 z repo: R01 i jego kopię, trzy wskazane obrazy Haliny oraz R07. W tym zadaniu nie powstaje nowy widok; render, compare PNG i LayoutValidator należą do przyszłej integracji wizualnej, której zlecenie zabraniało. Mapy v3 nie edytowano.

## Symulacja D1–D7

| Min/dzień | Pierwsza para — zwykły start | Monety D7 | Pierwsza para — zero zasobów | Monety D7 zero |
|---:|---|---:|---|---:|
| 15 | D4, +3 min 30 s sesji | 46 | D5, +3 min 30 s sesji | 34 |
| 45 | D3, +1 min sesji | 214 | D3, +1 min sesji | 202 |
| 90 | D3, +1 min sesji | 478 | D3, +1 min sesji | 464 |
| 135 | D3, +1 min sesji | 750 | D3, +1 min sesji | 738 |

W każdym przebiegu: ukończony samouczek, brak utknięcia, **maks. 1 cel, 3 nowości r8, min. odstęp 600 aktywnych sekund, maks. 1 nowość w przesuwanym oknie 600 s**. Wszystkie kupują tylko `para-08`; reszta nie przechodzi bramek r8. **Oczyszczono 0 przeszkód, dochód offline 0**. Oczyszczanie jest od D8; jego pełny cykl i brak podwójnej nagrody sprawdzono oddzielnie dla trzech typów przeszkód w testach. Próby wywołania API oczyszczania i przyszłego targu w każdym kroku tygodnia nie pozwalają obejść warunków.

Profil 15 min nie ma 40 monet w D3: start kończy D3 z 38. Opcja „Później” i darmowa stokrotka pozwalają kontynuować; para jest kupowana po osiągnięciu środków, bez zastrzyku monet. To wynik modelu, nie dowód, że trzeba zmieniać cenę pary lub zwiększać nagrody.

Symulator używa niezmienionych wejść #55: 12 monet na starcie, minimalny plon 1, wycena stokrotki i odstęp sprzedaży z `samouczek-konfiguracja.json`, darmowa studnia, bez stresu i limitu magazynu. Profile 45/90/135 mają trzy sesje po 15/30/45 min, co 6 h; 15 ma jedną sesję. Poziom pozostaje L1, wystarczający dla pierwszej pary; nie wymyślano przelicznika XP z aktywności. Wariant zero zachowuje jedyny pierwszy prezent, a zeruje monety, zwykłe nasiona i wodę. Model ogrodu i portfela pozostaje w pamięci, stan W2/samouczka jest serializowany/odtwarzany. To nie jest test awarii dysku/iOS ani pełny bilans straganu z PR #48/gałęzi Claude.

## Sprzeczności i rozstrzygnięcia robocze

1. **09/#55: funkcja rozbudowy D2; harmonogram r8: zakup pierwszej pary D3.** Zachowano starszy program samouczka i „Później”, nałożono D3 w autorytatywnym zakupie W2. Raport odróżnia zapowiedź, udostępnienie funkcji i zakup. Nie przepisano specyfikacji 09 ani jej danych.
2. **Katalog/statyczne obiekty kontra harmonogram.** `para-08` ma poziom 1 i puste zależności katalogu; dopiero harmonogram dokłada handel i D3. Następna para dostaje dodatkowo oczyszczanie. Katalog jest źródłem cen/progów, harmonogram dodatkowych bramek. Statyczne „Locked”/„Buyable” nie jest stanem runtime. W sprawdzonych duplikatach cen, progów i danych przeszkód nie znaleziono rozjazdu liczbowego: 61/61 PASS.
3. **Minuty konta kontra aktywna przerwa.** `harmonogram-r8.json` opisuje jednostkę czasu konta, a zlecenie wymaga aktywnych 10 min. Terminy dni są ścienne, odstęp jest wyłącznie aktywny. Żadne 24 h offline nie zastępują 600 s gry. Źródłowa `symulacja-tempa-r8.json` ma L99 i nieskończone monety; nie jest modelem przychodów i nie stanowi prognozy zakupu D3.
4. **Klucze materiałów.** r8 używa `deski/kamienie/sznurki`; biblia r.5 wymienia `plank/stone/rope`. Zachowano ID r8; przyszły adapter wymaga jawnego mapowania. Nie tworzono drugich materiałów w produkcyjnym ekwipunku.
5. **Herbaciarnia.** Katalog r8 zawiera 6 desek, podczas gdy biblia r.5 podaje dodatkowo 3 zioła. Zachowano koszt r8 i domyślną blokadę systemu; nie dopisywano brakującego kosztu ani ceny.
6. **Nieuzgodnione przyszłe systemy.** Ceny/poziomy X7 mają w źródle status propozycji; trzy zagrody mają próg 0. Nie wolno utożsamiać tego z darmowym odblokowaniem. Domyślnie brak zakupu i produkcji; adapter gotowości nie omija progu 0.
7. **Hay Day.** Wcześniejszy zablokowany obiekt jest decyzją tego projektu. Dokładne 10 min i ceny oczyszczania są naszymi parametrami/propozycją r8, nie pomiarem Hay Day. Nie przeniesiono cen, XP ani dochodu offline z filmu.

## Granice i dalsze podłączenie

Gotowy jest zlecony moduł czystej logiki. Integracja wymaga istniejącego właściciela transakcji/portfela, mapowania materiałów i zapisu **całej rewizji** razem z `W2.ExportState()`. Instrukcja API i kolejności zapisu jest w `Tools/W2UnlocksSim/README.md`; moduł nie tworzy konkurencyjnego repozytorium profili.

Portfel musi trwale deduplikować ID+payload. Jeśli opłata zdążyła się zapisać, ale potwierdzenie stanu W2 zostało przerwane, odzyskanie zaczyna timer oczyszczania przy potwierdzeniu — może opóźnić zakończenie, nie daje wcześniejszej nagrody ani drugiej opłaty. Atomowy zapis całej rewizji przez hosta usuwa takie rozdzielenie. Gdy zegar cofnięto, aktywna delta niepasująca do UTC jest odrzucana; przy wznowieniu host przekazuje 0. To lokalne zabezpieczenia spójności, bez serwerowej weryfikacji czasu.

Nie wykonano migracji istniejącego ogrodu do W2, podłączenia UI/sceny, testu fizycznego iOS, zapisu na dysku ani strojenia ekonomii produkcyjnej. Dane i testy nie zatwierdzają odbioru wizualnego ani balansu.

## Pytania tak/nie do Kacpra — do późniejszego odbioru

1. Czy przesunąć także **udostępnienie funkcji w kroku 11 samouczka z D2 na D3**, żeby zrównać je z najwcześniejszym zakupem r8?
2. Czy akceptujemy robocze koszty/czasy oczyszczania r8: **drzewo 35/60 s, krzak 15/30 s, kamień 25/45 s**, z jednorazowym XP i materiałem, bez nagrody monet?
3. Czy w przyszłym adapterze obowiązuje mapowanie **deski→plank, kamienie→stone, sznurki→rope**, bez tworzenia nowych typów materiałów?
4. Czy koszt herbaciarni ma pozostać dokładnie jak w katalogu r8, **bez dodatkowych 3 ziół** z biblii r.5?

Te pytania nie blokują dostarczenia obecnego modułu; aktualne zachowanie i nierozstrzygnięte propozycje są powyżej jawne.
