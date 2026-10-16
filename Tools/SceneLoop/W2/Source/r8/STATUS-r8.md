# W2-PLAN — runda 8

**Dane i plan gotowe. Walidacja: PASS, 0 FAIL. Trawa: 57,6406% pełnego telefonu.**

Baza: `../PLAN-r7.json`, `../rejestr-r7.json`, `../assety-r7.json`, `../graf-drog-r7.json` i pipeline Python z `../scripts/`. Wejścia: [30 reguł HAYDAY_POMIARY](../../HAYDAY_POMIARY.md), [CLAUDE_ODBLOKOWANIA](../../CLAUDE_ODBLOKOWANIA.md), [USTALENIA_KACPRA](../../../USTALENIA_KACPRA.md). Zakończono 16.10.2026 przed terminem 21:15 Europe/Warsaw.

## Zmiany r8

1. **Stragan S działa od startu, L1.** Usunięto blokadę L7 zarówno z obiektu, jak i indeksu odblokowań oraz flagę `placeholder_W4`. Zachowano zachodnią zatokę, dojście klienta `(5,6; 14,8)`, podstawę 1,8×1,2, skalę 0,41 D i położenie poza osią domu. Użyto wskazanego [sprite’a W4](/workspace/wt-w4-assets/Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png). Bez beczek. Późniejszy targ nadal ma osobne ID `X7-11`.
2. **Są 24 miejsca rabat: 6 aktywnych oraz 18 zablokowanych rezerw w 9 parach.** Katalog `para-24` wskazuje nowe `W8-23` i `W8-24`: stopień 23, 360 monet za parę, wymaganie `para-22`. Początki podstaw `(4,25; 4,25)` i `(4,25; 7,125)`, odległości od domu 0,570909 D i 0,522339 D. Dodano krótkie dojście i przedłużono istniejące. Ramy są fizycznymi sprite’ami rezerw; ziemia uprawna i sadzenie dopiero po zakupie. Geometria wcześniejszych 22 rabat, sześć chronionych rabat i 36 ukrytych roślin zostały zachowane. Po sortowaniu widać odpowiednio 79,3883% i 58,9096% alfy nowych ram.
3. **Dodano 50 przeszkód do oczyszczenia:** 10 drzew, 20 krzaków i 20 kamieni, w małych grupach przy wszystkich 20 zamkniętych działkach. Stoją poza wnętrzami rezerw, drogami, podstawami oraz przejściami do tabliczek. Mają istniejące sprite’y, cienie, koszt, czas, jednorazową nagrodę i stan po usunięciu. Oczyszczanie wprowadzane jest od dnia 8; do tego czasu przeszkody nie dają dochodu. Nie wymagają usunięcia w samouczku.
4. **Uspokojono tempo.** Tydzień 1 obejmuje tylko trzy osobno liczone nowości, łącznie ze startem: uprawę, wprowadzenie handlu i zakup pierwszej pary. Obowiązuje jeden cel naraz i minimum 10 minut po poprzedniej nowości. Poziom, termin, wymagania, działający system i środki to osobne warunki; nic nie kupuje się automatycznie. Niedziałające systemy i działki W2 mają „Wkrótce”, bez zakupu i produkcji.

Koszty oczyszczania poniżej są **własną propozycją ekonomii r8**, nie pomiarem cen Hay Day. Raport Hay Day uzasadnia konstrukcję przeszkód, a nie te liczby. Materiały odpowiadają istniejącym nazwom w katalogu.

| Przeszkoda | Koszt | Czas | Jednorazowa nagroda |
|---|---:|---:|---|
| Drzewo | 35 monet | 60 s | 5 XP + 1 deska |
| Krzak | 15 monet | 30 s | 3 XP + 1 sznurek |
| Kamień | 25 monet | 45 s | 4 XP + 1 kamień |

## Harmonogram

| Najwcześniej | Cel | Warunki |
|---|---|---|
| Dzień 1, minuta 0 | Uprawa | Sześć pustych rabat; stokrotka za 0 monet |
| Dzień 1, minuta 10 | Wprowadzenie handlu | Po uprawie; S jest dostępny już od startu, cel tutorialowy nie blokuje sprzedaży |
| Dzień 3 | Para 7–8 | L1, 40 monet, po wprowadzeniu handlu |
| Dzień 8 | Oczyszczanie przeszkód | Po pierwszej parze; dopiero wtedy nowa mechanika |
| Dni 10, 13, 16, 19, 22, 25, 28, 31 | Kolejne pary, do 23–24 | Odpowiedni próg i cena katalogu oraz poprzednia para |

Wszystkie progi, ceny i wymagania katalogu Claude pozostawiono bez zmian. Jedyna zmiana w lokalnej kopii katalogu to przypisanie `para-24` do nowych miejsc. Dodatkowe terminy są bramką tempa planu r8. Ulepszenia domu, szklarnia, parcele, zagrody i 20 działek pozostają poza kolejką zakupu do czasu działającego efektu; nie obciążają gracza opłatą za niedziałający system.

[Harmonogram JSON](harmonogram-r8.json), [katalog JSON](katalog-odblokowan-r8.json), [wynik sześciu profili tempa](symulacja-tempa-r8.json). Testuje się graczy 15/30/45/60/90/135 minut dziennie, także wariant L99 i nieograniczonych monet oraz bezpośrednie próby obejścia terminów i cooldownu. Każdy profil: 3 nowości, maksymalnie 1 cel, odstęp minimum 10 minut. To test kontraktu danych, **nie symulacja przychodów ani wdrożenie mechaniki w grze**.

## Metryki i walidacja

| Kontrola | Wynik |
|---|---|
| Pusta trawa / cały telefon | **1 456 693 / 2 527 200 px = 57,6406%; PASS 45–60%** |
| Telefon, kamera i skala domu | 1080×2340, zoom 0,84375 jak r7; alfa domu 16,1111% szerokości |
| Maksymalna odległość obiektu rdzenia | 1,377388 D ≤ 1,4 D |
| Rabaty / drzewa / przeszkody do oczyszczenia | 24 miejsca / 138 drzew łącznie / 50 nowych przeszkód |
| Widoczne obiekty / rekordy po sadzeniu | 920 / 976 z limitu 1300 |
| Reguły C# L1–L13, port Python i parser | **0 FAIL**, 4786 dodatkowych PASS |
| SceneLogicLint etap 0 | **0 FAIL**, 920 WARN |
| SceneLogicLint etap 1 | **0 FAIL**, 0 WARN |
| Korpus | **14/14 OK, 0 FAIL** |
| Testy upstream lintu / korpusu | **56/56 / 9/9 OK** |
| Testy harmonogramu | **11/11 OK** |
| Kontrole planu i geometrii | **216 PASS / 0 FAIL** |
| Graf dróg | 2271 węzłów, 2270 krawędzi, 1 składowa, 0 cykli |
| Kolizje podstaw / dróg o rzeczywistej szerokości | **0 / 0** |
| Ochrona wcześniejszych rund, v3, źródeł, korpusu, wejść, assetów i `.meta` | **526 hashy bez zmian** |

Pomiar zachowuje **dokładnie metodę r7**: pełny stały kadr 1080×2340, unia rzeczywistych alf sprite’ów i ścieżek przy progu 16/255. Zgodność funkcji projekcji, tekstur, renderowania i maski z r7 sprawdzono przez porównanie AST, z pominięciem samych nazw plików wynikowych. Cienie, tinty, tekstura trawy, tekst adnotacji i ukryte rośliny nie zmniejszają trawy. Fizyczne ramy, płoty, lock-sign, przeszkody i stragan uczestniczą w masce. Biały oznacza zajęcie, czarny trawę. Bez cropu kadru pomiarowego i bez zmiany zoomu.

WARN etapu 0 wynikają z warunkowego statusu assetów; nie zmieniano ich na zatwierdzone. Port i oryginalne walidatory/korpus pozostały nietknięte. Źródła C# są przypięte do `6b3c8bbc1c00b2b3ed2ecd0d7f5f4ff66cd36fef`; **nie uruchamiano C# ani Unity**. Automatyczny PASS dotyczy danych i sprawdzonej geometrii. Wygląd jest podglądem do oceny, nie deklaracją odbioru sceny lub działającej gry.

## Pliki i odtworzenie

- [Telefon bez adnotacji](telefon-r8.png) — `/workspace/koordynacja/review/w2-plan/r8/telefon-r8.png`
- [Telefon z tabliczkami](telefon-z-tabliczkami-r8.png) — `/workspace/koordynacja/review/w2-plan/r8/telefon-z-tabliczkami-r8.png`
- [Maska pokrycia](pokrycie-telefon-r8.png) — `/workspace/koordynacja/review/w2-plan/r8/pokrycie-telefon-r8.png`
- [Arkusz planu](plan-r8.png), [zbliżenie rdzenia](rdzen-zblizenie-r8.png), [brzegi dróg 100%](drogi-zblizenie-r8.png)
- [PLAN-r8.json](PLAN-r8.json), [rejestr-r8.json](rejestr-r8.json), [metryki](metryki-r8.json), [assety i hashe](assety-r8.json), [graf dróg](graf-drog-r8.json)
- [walidacja-r8.json](walidacja-r8.json), [szczegółowe kontrole](kontrola-r8.json), [ochrona hashy](ochrona-r8.json), [widoczność nowych rabat](widocznosc-rabat-r8.json)
- Logi: [generowanie](generowanie-r8.log), [wykonanie pipeline](weryfikacja-r8.log), [reguły C#](reguly-cs-r8.log), [lint planu](testy-lint-planu-r8.log), [korpus 14](testy-korpus-r8.log), [testy lintu](testy-lintu-r8.log), [testy korpusu](testy-korpusu-r8.log), [testy tempa](testy-tempa-r8.log), [geometria](testy-geometrii-r8.log).

```bash
cd /workspace/koordynacja/review/w2-plan
bash r8/run-r8.sh
```

Runner r8 odtwarza generowanie i walidację Python r7 na nowym wariancie; dawny `run-r7.sh` jest launcherem starego zadania, więc nie był uruchamiany. Generator używa stałego ziarna 82026. Kopia funkcji renderera jest lokalna w `r8/scripts/`; narzędzia upstream są uruchamiane z niezmienionych plików bazowych. Wszystkie nowe zapisy trafiają do `r8/`.

Mapa v3, pliki r1–r7, źródłowe assety i `.meta` pozostały nietknięte. Nie pracowano w `/workspace/wt-w2-budowa`, nie czytano sekretów, nie użyto `porownanie-przed-po/po.png`, nie uruchamiano Unity, nie tworzono nowych sprite’ów, nie commitowano ani nie wysyłano zmian.
