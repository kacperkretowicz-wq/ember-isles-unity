# Spiżarnia, bukiety i wystawy — 2026-10-06

## Wdrożone

Kuchnia korzysta z pionowych papierowych kart przepisu: ilustracja i nazwa, stan dostępności, istniejący opis, osobne wiersze składników z liczbą dostępnych/wymaganych sztuk i słownym brakiem, cena sprzedaży, pełny przycisk Przygotuj. Reguły blokady i przygotowania pozostają w `canPrepareRecipe`/`g.cook`. Zablokowany przepis zachowuje widoczny próg Mądrości.

Piwniczka pokazuje zajętość półek. Istniejący długi opis wszystkich mnożników jest dostępny pod „Jak działa leżakowanie?”. Każdy słoik ma etykietę etapu, wiek, mnożnik i pasek do kolejnego istniejącego progu `AGING_TIERS`; ostatni etap pokazuje opis końcowy. Odłóż 1/Wyjmij korzystają z dotychczasowych akcji. Natywne progress mają papierowe tło i zielone wypełnienie w jasnym/ciemnym motywie.

Bukiety: gotowe kompozycje mają botaniczną wklejkę i trzy pełne akcje. Edytor jest osobną papierową sekcją, pokazuje 0–3 wybrane kwiaty oraz wartość w Spiżarni wyliczoną przez istniejące `bouquetValue` po wyborze co najmniej dwóch kwiatów. Wybór nie zużywa plonów; wcześniejsza logika ułożenia nadal pobiera je dopiero przy udanej akcji. Naczynie i kształt mają ilustracyjne ikony. Lista odbiorców podarunku używa istniejących portretów sąsiadów, w tym oryginalnej Haliny.

Kiermasz: stół pokazuje pojemność, pasek i listę faktycznych okazów. Okazy do dodania oraz wydarzenia mają pełne przyciski pod treścią. Wydarzenia pokazują stan gotowości lub poziom domu, liczbę gości, premię podstawową oraz faktyczną nagrodę Mądrości z `EXHIBITION_TIERS`. Mnożnik nazwany podstawowym, ponieważ cena końcowa zależy także od prestiżu/jakości/rzadkości/leżakowania. Nie dodano własnego szacunku zarobku ani nowej reguły sprzedaży.

Nowe SVG: kociołek, herbata, butelka soku, dżem, woreczek suszu, półki, stół, bukiet, wstążka. Syrop/okrągły bukiet/puchar korzystają z aliasów. Obrazy gatunków/odmian pozostają obrazami faktycznych modeli, bez twarzy. Bez nowych bitmap, fontów, materiałów świata i formatu zapisu.

## Podglądy i ograniczenia

Dziesięć kadrów przed/po: gotowy bukiet, edytor, kuchnia, piwniczka, kiermasz, wydarzenia, duży tekst kuchni/wystaw, ciemna piwniczka i bukiety w poziomie. Cztery dodatkowe kadry: leżakowanie, dwa wybrane kwiaty, wybór odbiorcy i kuchnia przy szerokości 320 px. Wszystkie kadry są z aplikacji.

To jednorazowa sesja fixture `?qa=store` z tymczasowo dodanymi plonami, słoikiem leżakującym 20 dni, gotowym bukietem i okazami na stole. Dane służą podglądowi; nie są zmianą zapisu użytkownika ani rozgrywką prowadzącą do zdobycia tych rzeczy. `capture.mjs`/`detail-capture.mjs` zapisują kadry i metadane bez asercji. Nie wykonywano zakupu, przygotowania, ułożenia, sprzedaży, podarunku, odłożenia/wyjęcia ani uruchomienia wystawy.

Brak błędów JS i poziomego przelewania dokumentu w raportach. Bazowa scena: 156 wywołań, 224724 trójkąty, 173 geometrie, 21 tekstur przed i po; to SwiftShader, nie pomiar FPS telefonu. Build PASS w `build.log`; końcowy wspólny build po następnej partii komunikatów w `../storybook-rewards-2026-10-06/build.log`.

Nie dodano ani nie uruchomiono testów. Kadry nie potwierdzają kompletnego działania akcji, czytnika ekranu ani zegara leżakowania przez kolejne dni. Kopie źródeł sprzed partii: `source-before/` (zawierają wcześniejsze lokalne zmiany).

Kontynuacja w tej sesji: komunikaty nagród (`../storybook-rewards-2026-10-06/`). Następnie Stragan/klienci oraz pozostałe karty rozbudowy domu; postacie świata i dalsze detale wciąż wymagają pracy.
