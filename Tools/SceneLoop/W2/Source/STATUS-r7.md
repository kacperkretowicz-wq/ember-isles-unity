# W2-PLAN — runda 7

**Tylko plan. Kontrole automatyczne: PASS. Wygląd r7: podgląd do oceny koordynatora.** Ocena wyglądu r6 „NIE” nie została przeniesiona jako akceptacja nowego wariantu. Zapis: 2026-10-16T14:49:00+02:00.

Baza: `PLAN-r6.json` i `rejestr-r6.json` w tym katalogu. Nie uruchamiano Unity, budowy ani binarnego walidatora C#.

## Zmiany względem r6

1. **Usunięto ósemkę.** Zachodni wjazd łączy się z drogą P01 i wejściem domu; stragan stoi w zachodniej zatoce poza osią domu. Teren obsługują cztery różnie prowadzone odnogi i 16 krótszych dojść do działek. Niezależna kontrola przecięć i wspólnych odcinków: **2269 węzłów, 2268 krawędzi, jedna składowa, zero cykli**. Nie ma żadnej pary lustrzanych pętli.
2. **Usunięto drabinkowy rysunek drogi.** Podgląd scala zachodzące moduły istniejącego `decorations_path_default.png` we wspólny zewnętrzny brzeg, bez powtarzanych ciemnych obrysów płytek. Odnogi terenowe mają szerokość 0,76–0,90 kafelka, wjazd 0,95; dojścia przy rabatach pozostają węższe. Antyaliasing: 2,5 px dla szerokich dróg, 0,6 px dla wąskich dojść. Graf, kolizje i render korzystają z tych samych osiowych punktów i szerokości. L4 nie zmieniono ani nie wyłączono. Brzegi obejrzano w wycinkach telefonu 100%: [kontrola dróg](drogi-zblizenie-r7.png).
3. **Ograniczono drzewa do 128 łącznie**, zamiast 395 drzew samych gajów r6. Pełne przeliczenie r6 obejmuje 477 drzew razem z sadami i drzewami rdzenia. R7: 111 drzew w 14 gajach po 5–10 drzew oraz 17 w zamkniętych sadach. Pozostały prześwity i większe obszary łąki; dodano zróżnicowane kwiaty, krzewy oraz kamienie. Bez regularnej ramy lasu.
4. **Rdzeń ma 22 rabaty, wcześniej 14 (+57%).** Dodano 6 rabat U7 i 2 rabaty V7 oraz cztery nowe odcinki dojść. Nowe rabaty są w odległości 0,710–1,007 D od domu. Zachowano dom, dotychczasowe budynki użytkowe, meble, NPC, 14 wcześniejszych rabat, 6 chronionych rabat i 36 ukrytych roślin. Dekoracje ustępujące nowym rabatom/dojściom usunięto; nadmiar drzew rdzenia wliczono w przebudowę zieleni.
5. **Działki są trawiaste i oznakowane:** 20 rezerwacji, 183 przęsła płotu i 20 rzeczywistych sprite’ów `lock-sign.png` z W4, z przerwami wejść i dojściami. Usunięto wszystkie sloty suchego gruntu otoczenia. Działka pod stodołę ma płot i tabliczkę, bez budynku lub sprite’a stodoły. Dwa istniejące stawy przesunięto na różne strony mapy: pozycje w telefonie (490, 520) i (725, 1775), z różnymi odległościami od domu.

Użyto dostarczonego [straganu W4 L1](/workspace/wt-w4-assets/Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png) oraz [lock-sign W4](/workspace/wt-w4-assets/Assets/ImportedEmber/Inbox/Props/lock-sign.png). Stragan jest widocznym sprite’em o szerokości 0,41 D, z podstawą 1,8×1,2 i klientem (5,6; 14,8), przy zachodniej drodze. Nie dodano beczek. Nie zmieniano źródłowych assetów ani ich `.meta`.

Zachowano systemy r6: 5 grup pól, 5 sadów, 2 warsztaty bukietów, 2 warsztaty materiałów, 4 rozszerzenia, targ i działkę pod stodołę. Wszystkie rezerwacje pozostają zamknięte i nieaktywne: bez produkcji, zbiorów i ruchu NPC przed odblokowaniem. Poziomy i ceny odziedziczone z r6 nadal są **propozycją ekonomii**, oznaczoną gwiazdką.

## Metryki końcowe

| Pomiar | R7 |
|---|---:|
| Pusta trawa w pełnym telefonie | **58.3993% — PASS 45–60%** |
| Piksele trawy / cały kadr | 1475867 / 2527200 |
| Telefon / zoom | 1080×2340 / 0,84375, jak r6 |
| Szerokość rzeczywistej alfy domu | 16.1111% ekranu |
| Maksymalna odległość pętli minutowej | **1.377388 D ≤ 1,4 D** |
| Drzewa, razem z sadami | **128 / limit około 150** |
| Gaje | 14, po 5–10 drzew |
| Rabaty rdzenia | 22, w tym 8 nowych |
| Kępy kwiatów łąkowych / krzewy / kamienie otoczenia | 218 / 167 / 51 |
| Stawy / działki / fizyczne tabliczki działek | 2 / 20 / 20 |
| Pokrycie dróg | 7.9354% kadru |
| Rekordy po sadzeniu / limit | 924 / 1300 |
| Widoczne obiekty / zapisane drogi | 868 / 43 |

Pomiar obejmuje pełne, stałe **1080×2340**, bez UI, przycinania do farmy i zmiany zoomu. Zajęcie to unia rzeczywistych alf sprite’ów i rysunku dróg przy progu 16/255. Fizyczne płoty, lock-sign i nowy stragan W4 są teraz widocznymi assetami i wchodzą do maski; tekst poziomu/ceny, cienie, tinty i tekstury trawy oraz ukryte rośliny nie zmniejszają pustej trawy. Zbliżenie na arkuszu jest wyłącznie pomocą do przeglądu, nie kadrem pomiarowym. Biały w masce oznacza zajęcie, czarny — trawę. Zakres 45–60% pochodzi z polecenia r7 i ma pierwszeństwo przed starszymi progami HAYDAY_ZASADY/POMIARY; pozostałe zasady zachowano.

## Weryfikacja

| Kontrola | Wynik |
|---|---|
| Reguły C# L1–L13 i parser, metodą r6 | **0 FAIL**, 4523 dodatkowych PASS |
| SceneLogicLint etap 0 | **0 FAIL**, 868 WARN |
| SceneLogicLint etap 1 | **0 FAIL**, 0 WARN |
| Korpus 14 pozycji | **14/14 OK, 0 FAIL** |
| Testy upstream lintu / korpusu | **56/56 / 9/9 OK** |
| Kontrole planu i geometrii | **189 PASS / 0 FAIL** |
| Topologia dróg / widoczna maska | Jedna sieć bez cykli / jedna składowa |
| Kolizje podstaw i rzeczywistych szerokości dróg | **0** |
| Ochrona r6, r5, mapy v3, korpusu i źródeł | **325 hashy bez zmian** |
| Nowe referencje assetów i ich `.meta` | Hashy zgodne, źródła nietknięte |

WARN etapu 0 wynikają z warunkowego statusu assetów. Nie zatwierdzano ich sztucznie w celu usunięcia ostrzeżeń. Kontrola C# to ten sam niezmieniony port Python i kontrole różnic/parsera co w r6, na źródłach commita `6b3c8bbc1c00b2b3ed2ecd0d7f5f4ff66cd36fef`. **Nie jest to raport kompilacji lub uruchomienia C#/Unity.** Narzędzia, korpus i progi pozostały niezmienione.

W przyszłej budowie należy odwzorować opisane zespolenie modułów ścieżki i tekst świata oraz sprawdzić kontakty, sortowanie, UI i wydajność w Unity. Statusy assetów Inbox i ekonomia pozostają jawnie warunkowe. Automatyczny PASS dotyczy sprawdzonych danych i geometrii; nie zastępuje oceny wyglądu przez koordynatora.

## Pliki i reprodukcja

Podglądy: [telefon z tabliczkami](telefon-z-tabliczkami-r7.png), [czysty telefon](telefon-r7.png), [arkusz planu](plan-r7.png), [brzegi dróg 100%](drogi-zblizenie-r7.png), [maska pokrycia](pokrycie-telefon-r7.png).

Dane: [PLAN-r7.json](PLAN-r7.json), [rejestr-r7.json](rejestr-r7.json), [metryki-r7.json](metryki-r7.json), [assety-r7.json](assety-r7.json), [graf-drog-r7.json](graf-drog-r7.json), [ochrona-r7.json](ochrona-r7.json).

Wyniki: [walidacja-r7.json](walidacja-r7.json), [kontrola-r7.json](kontrola-r7.json), [reguly-cs-r7.log](reguly-cs-r7.log), [testy-lint-planu-r7.log](testy-lint-planu-r7.log), [testy-korpus-r7.log](testy-korpus-r7.log), [testy-lintu-r7.log](testy-lintu-r7.log), [testy-korpusu-r7.log](testy-korpusu-r7.log), [testy-geometrii-r7.log](testy-geometrii-r7.log).

```bash
python3 scripts/plan_r7.py
python3 scripts/weryfikuj_r7.py
```

Generator ma stałe ziarno 72026. Zapisuje wyłącznie artefakty r7. Dwie robocze próby z wykrytymi błędami zachowano w `iteracje/r7-01/` i `iteracje/r7-02/`; obowiązuje wynik końcowy w katalogu głównym.

**Wyłącznie plan:** mapa v3, wcześniejsze wyniki, oryginalne assety i walidatory pozostają nietknięte. Nie czytano ani nie użyto `porownanie-przed-po/po.png`. Bez Unity, budowy, AutoFixLoop, generowania nowych assetów, commitów, push, merge i subagentów.
