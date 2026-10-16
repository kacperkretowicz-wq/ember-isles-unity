# Mój Ogródek: koncepcja rozgrywki (GDD)

> **Jak czytać ten dokument.** Koncepcja właściciela (Kacpra) określa **przebieg i logikę gry**, czyli jak gra ma płynąć i jak ma się „czuć”:
> - samouczek z mentorką;
> - grządki i sprzedaż;
> - rozbudowa, dom, poziomy;
> - wydarzenia tygodniowe, prawdziwa pogoda, pory roku;
> - minigierki, kompani;
> - powroty i zarobek.
>
> Konkretne szczegóły w opisie właściciela były **przykładami**. Tam, gdzie wersja webowa (`ember-isles`, `src/core/garden/*`, stan `master` 14.10.2026) ma już rozwiązanie, **obowiązuje rozwiązanie z repo**.
>
> Oznaczenia: **[K]** przebieg według właściciela · **[REPO]** obowiązujące szczegóły z repo · **[P]** propozycja do akceptacji (tego w repo nie ma) · **[DECYZJA]** otwarte pytanie do właściciela.
>
> Właściciel chce, żeby agenci **rozwijali jego pomysły i dodawali własne**. Każdy dodatek ma być oznaczony [P] i wymaga jego akceptacji.

---

## 1. Wizja i inspiracja

**[K]**
- Przytulna gra ogrodnicza na telefon dla kobiet 30–65+.
- Inspiracja: Cats & Soup, czyli stopniowe skalowanie miejsc pod nowe rośliny i spokojne tempo.
- Graczki wracają często i z przyjemnością i chętnie płacą za rzeczy, które cieszą.

**[REPO]**
- Etyczna monetyzacja: bez lootboxów, bez presji „kup albo zniknie”, bez pay-to-win (`01_Design/Prestige-and-Monetization.md`).
- Styl to malowane sprite'y 2.5D według Biblii stylu (`docs/art/BIBLIA_STYLU.md`): rośliny jako bohaterowie, większe niż w naturze.

**[DECYZJA ROZSTRZYGNIĘTA 14.10]** Rośliny, kwiaty i kropelki są **bez buziek**, zgodnie z Biblią stylu v1. Twarze mają tylko postacie i zwierzęta. Ten zapis jest ważniejszy niż „buźki kawaii” w zadaniu Codexa.

**[REPO] Assety już istnieją.** `art-source/REGISTRY.json` ma ok. 10,1 tys. wpisów assetów i ok. 300 referencji, prawie wszystkie z bramką artystyczną „pending”:
- `art-source/plants/` (ok. 4,6 tys. plików);
- `public/assets/` (ok. 4,4 tys.);
- `art-source/sprites/` (ok. 700);
- `art-source/icons/` (ok. 400).

Do tego złoty zestaw sprite25 (dom, drzewo, krzew, ławka), 37 gatunków roślin z zaliczonym potokiem i referencje R01, R02, R04–R07. Plan zaczyna się od inwentaryzacji i ponownego użycia, a generuje tylko brakujące rzeczy.

**[P]** Najpierw dopracować pierwsze 3 dni gry, a dopiero potem dokładać systemy. Repo ma 105 modułów logiki, a do pierwszego wydania trzeba wybrać rdzeń.

## 2. Pierwsza sesja i samouczek

**[K]** Przebieg:
1. Mały start.
2. Mentorka prowadzi przez sadzenie, podlewanie i zbiór.
3. Pierwsza roślina rośnie błyskawicznie, żeby nie czekać.
4. Pierwsza sprzedaż i pierwsze pieniądze.
5. Za pieniądze pierwsza rozbudowa.
6. Prowadzenie wygasa stopniowo, bez poczucia porzucenia.

**[REPO]** `onboarding.js`, `content.js`:
- 4 etapy samouczka: posadź → podlej → zbierz → sprzedaj na straganie.
- 6 rabatek na start (`PLOT_START`) — **puste** (decyzja właściciela 15.10.2026 11:12): graczka sadzi pierwsze nasiona w samouczku.
- Prezentowa stokrotka gotowa po ok. 25 s (`GIFT_GROW_MINUTES`).
- Pierwsza klientka to „Basia zza płotu”. Sprzedaż odbywa się przez panel straganu.
- Powitanie Pani Haliny. Podpowiedzi „pierwszego razu” czekają na działanie graczki, więc nie ma kaskady.

**[P]** Samouczek nie dłuższy niż 3 min do pierwszej monety. Na koniec dnia 1 prezent od Haliny, np. nawóz, który zapowiada ekonomię nawozów (§14).

## 3. Pętla główna

**[K]** Opieka nad roślinami → sprzedaż → zadania dla sąsiadów i Haliny → rozbudowa przestrzeni i domu. Później zwierzęta i kompani. W tle minigierki, zadania okresowe i pory roku.

**[REPO]**
- Pętla Posadź → Podlej → Zbierz → Sprzedaj → Ugotuj → Urządź.
- Stragan z klientami (`stall.js`) i ceny z nasyceniem popytu (`market.js`).
- Zamówienia i prośby sąsiadów (`orders.js`, `requestBoard.js`, `neighbourAsk.js`, `neighborChains.js`) oraz dostawy (`deliveryBoard.js`).
- Kuchnia i piwniczka (`kitchen.js`, `cellar.js`).

## 4. Mapa i odkrywanie

**[K]** Świat odkrywa się stopniowo, a nowe miejsce odsłania się w satysfakcjonujący sposób.

**[REPO]**
- `villageMap.js`: mapa wsi jako osobny ekran z 7 punktami. Dróżki pozostają zamglone do odblokowania.
- `places.js`: 10 miejsc z prawdziwym czasem wyprawy i łupem zależnym od pory roku. Targ w miasteczku ma towar zmieniany raz na dobę.

**[P]** Krótka animacja odsłonięcia dróżki na mapie (2–4 s, dźwięk). Wcześniej Halina zapowiada nowe miejsce.

## 5. Postacie

**[K]** Mentorka, z którą graczka przyjaźnie współpracuje. Z poziomami przybywają nowi sąsiedzi i nowe formy współpracy. Czasem odwiedza ktoś z zewnątrz.

**[REPO]**
- Pani Halina to sąsiadka, mentorka i narratorka: listy w 14 rozdziałach, Kronika, zamówienia (`story.js`, `quests.js`, `residents.js`, `neighbours.js`). Jej wygląd jest ustalony w R01.
- Pozostali: Marek (dostawy), Basia, mieszkańcy z reakcjami, wędrowny handlarz nasion (`surprises.js`), koneserzy na wystawach.

**[P]** Każdy nowy sąsiad ma jedną potrzebę, jedną ulubioną roślinę i jeden prezent. Wędkarz znad strumienia mógłby wprowadzać łowienie (§12).

## 6. Personalizacja domku

**[K]** Mocna personalizacja (kolor, kształt, dodatki), a dodatki dają bonusy.

**[REPO]** `house.js`:
- 4 poziomy domu z mnożnikiem prestiżu.
- Elewacja, dach, ganek, drzwi, okiennice, płot i dróżka.
- Rozbudowy (weranda, poddasze, skrzydło, wieżyczka) z bonusami: `stall_slots`, `prestige`, `care_bonus`, `guest_appeal`, `price_boost`, `rare_interest`.
- Meble i akcesoria (Kajtek, zraszacz). Wszystko za monety.

**[P]** Bonusy zostają za monety. Za prawdziwe pieniądze tylko **zestawy kosmetyczne** (§16), żeby nie było pay-to-win.

## 7. Grządki i miejsce

**[K]** Grządki potrzebują miejsca, które się dokupuje. Kolejne miejsca otwierają nowe możliwości.

**[REPO]**
- `content.js`: cena kolejnych rabatek to 40 + 40·k, do 24 gruntowych.
- `land.js`: 4 parcele za 900 / 2600 / 5500 monet + materiały.
- `greenhouse.js`: szklarnia za monety, z 4 → 6 → 8 miejscami.

**[P]** W kadrze zawsze widać 1–2 niekupione miejsca z tabliczką „Na sprzedaż”.

## 8. Rozwój, poziomy i odblokowania

**[K]** Poziomy odblokowują rośliny, sąsiadów i współpracę.

**[REPO]**
- `progression.js`: „Mądrość Ogrodniczki”, 100 stopni w 4 epokach. Odblokowania w `levelUnlocks.js`.
- 64 gatunki w 4 rzadkościach.

**[P]** Każdy poziom daje coś widocznego, nigdy samą liczbę. Do pierwszego wydania ewentualnie mniejszy podzbiór roślin, a reszta w aktualizacjach sezonowych.

## 9. Wydarzenia tygodniowe

**[K]** Stały rytm tygodnia: dzień targowy i dzień wystawy, goście, limitowane rzeczy.

**[REPO]**
- `bazaar.js`: niedzielny bazar przy furtce z wyższym popytem i napiwkami w Kroplach Rosy.
- `exhibitions.js`: wystawy co 7 dni (liczone od założenia ogrodu), konkurs z jury i medalami, co 4. wydarzenie to festiwal sezonowy, koneserzy płacą 1,8–3,5× ceny.
- `festyn.js`: tygodniowe wyzwanie ulicy.
- `surprises.js`: wędrowny handlarz.

**[P]**
- **Sobotnia wymiana sadzonek** między mieszkańcami. W repo jej nie ma.
- 1 limitowany przedmiot tygodnia, który wraca w rotacji, z jawną informacją „wróci za ok. X tygodni”.

## 10. Pogoda

**[K]** Pogoda odpowiada prawdziwej pogodzie u graczki, więc trzeba dopasowywać uprawy. Do tego losowe zdarzenia, w tym zalanie po długim deszczu, oraz ochrona roślin. Od czasu do czasu tęcza.

**[REPO]**
- `weather.js` z Open-Meteo, serwerem cache i wyborem regionu.
- `crises.js`: susza, przymrozek, burza i zalanie z darmowym odsączaniem.
- `threats.js`: szkodniki z zapowiedzią i darmową obroną.
- Cechy roślin („Lubi wilgoć”, „Pije w upał”). Szklarnia za monety.
- `surprises.js`: tęcza po deszczu sprawia, że rosnące rośliny dojrzeją piękniejsze o jeden stopień.

**[P]**
- **Tęcza do zebrania:** dodatkowy „garnuszek” przez 20–40 min po realnym przejściu deszczu w słońce. Obecny efekt tęczy zostaje.
- Ikona „pasuje do dzisiejszej pogody” na karcie nasion.

## 11. Pory roku

**[REPO]**
- `seasons.js`: tryb realny albo dynamiczny 14-dniowy cykl. Mnożniki wzrostu: ulubiona pora +30%, zima ×0,5.
- Paleta doliny według pory roku. Festiwale sezonowe w `exhibitions.js`.

**[P]** Każda pora ma swoje rośliny, festiwal i Karnet sezonowy (§16).

## 12. Minigierki

**[K]** Minigierki na czas, gdy rośliny rosną. W referencjach właściciela są koncepty łowienia ryb i sąsiad sprzedający na targu; ta wizualizacja targu jest dobra.

**[REPO]**
- `minigames.js`: 6 minigier ASMR, w tym Przegoń ślimaki i Koło Szczęścia.
- `riddles.js`: rebusy.
- Miejsce „Strumień pod olchami”.

**[P]** **Łowienie przy strumieniu**: spokojne, bez przegranej. W przejrzanych modułach go nie znalazłem.

**[DECYZJA]** Koło Szczęścia: zostaje tylko jako darmowe czy także płatne? Płatna wersja działałaby jak lootbox, którego dokumenty projektowe zakazują.

## 13. Zwierzęta i kompani

**[K]** Później zwierzęta i kompani.

**[REPO]**
- `animals.js`: kura, królik, owca.
- `threats.js`: kot stróż, który przychodzi po pierwszym zagrożeniu.
- `apiary.js`: pszczoły. `pollinators.js`: motyle i trzmiele. `helper.js`: skrzat Kajtek.

**[P]** Płatne warianty kompanów wyłącznie kosmetyczne, np. umaszczenie kota.

## 14. Monetyzacja

**[K]** Płatne przyspieszenia (np. nawóz), wygoda, reklamy z nagrodą skracające wzrost. Graczki płacą chętnie, bez presji.

**[REPO]**
- StoreKit 2 z produktami 7d/30d, serwer weryfikacji, offline'owe bilety uprawnień, 48 h łaski (`storekit.js`, `purchases.js`, `entitlements.js`).
- Krople Rosy jako waluta premium.
- `ads.js`, `adProvider.js` (Mock): 10 placementów z nagrodą, w tym `plant_rush`, oraz opcja „Bez reklam”.
- `bundles.js`: pakiety.
- Ochronki do kupienia (`threats.js`). Nawozy (`soils.js`).

**[DECYZJA]** Reklamy przerywnikowe (`interstitialPolicy.js`) istnieją w repo, a dokument projektowy zakazuje reklam przerywających grę. Zostają czy wypadają?

## 15. Retencja

**[REPO]**
- `goals.js`: 3 cele dnia z serią.
- `dailySurprise.js`, `dailyLeaves.js`, `reminders.js`.
- `journal.js`: Dziennik.
- `schedule.js`: „Plan dnia”.
- Listy Haliny, bazar, wystawy, festyn i realna pogoda.

---

## 16. Moje pomysły na powroty i zarobek (wszystko to [P])

Zasady: nic nie karze za nieobecność, nic nie jest losowe za pieniądze, a każdy zakup jest widoczny w ogrodzie albo daje spokój ducha.

| # | Pomysł | Jak działa | Dlaczego się opłaca |
|---|---|---|---|
| 1 | **Tęcza do zebrania** (rozszerza tęczę z repo) | Po realnym deszczu w mieście graczki: 20–40 min na zebranie garnuszka (nawóz, rzadkie nasiono, kropla). Opcjonalne powiadomienie. | Magiczny moment powiązany z realnym światem to silny powód, żeby otworzyć grę o nietypowej porze. Mały koszt. |
| 2 | **Ekonomia super nawozu** | Źródła darmowe: Halina co kilka dni, tęcza, 1–3 reklamy dziennie. Płatne: paczki 5/15/40. Nawóz skraca wzrost jednej rabatki. | Zarobek „za czas”, zrozumiały od pierwszego dnia. Limit reklam chroni przed wypaleniem. |
| 3 | **Pakiet startowy** (jednorazowy, ok. 3. dnia) | Rabatki, nawozy, ekskluzywny kolor domu, za ok. 9,99–14,99 zł. Okno 72 h, potem w sklepie bez zniżki. | Pierwsza płatność to największy próg. Pakiety startowe zwykle mają najwyższą konwersję. |
| 4 | **Karnet sezonowy** (realna pora roku) | Ścieżka darmowa i premium: rośliny sezonowe, zestawy domu, ozdoby. Około 19,99–29,99 zł. | Powtarzalny przychód co kwartał, naturalnie zgrany z porami roku. |
| 5 | **Wystawa jako scena + pocztówka** | Goście komentują dom i ogród. Z wyniku wystawy powstaje pocztówka do wysłania rodzinie. | Kosmetyka sprzedaje się, gdy ktoś ją widzi. Pocztówka to darmowy marketing w tej grupie wiekowej. |
| 6 | **Zestawy kosmetyczne domu i szklarni** | Spójne „style” (prowansalski, angielski, zimowy) jako zakupy za złotówki. Bonusy zostają za monety. | Wysoka marża, zero pay-to-win. |
| 7 | **Klub Ogrodniczki** (subskrypcja, StoreKit już jest) | Codzienna paczuszka, dodatkowe miejsce na wystawie, tryb urlopowy, bez reklam. | Stały przychód, jak prenumerata czasopisma. |
| 8 | **Kalendarz porannego obchodu** | 7 dni nagród. Brak dnia wstrzymuje serię, nie zeruje jej. | Rytuał bez frustracji. |
| 9 | **Odcinki Haliny co tydzień** | Nowy rozdział (3–5 zadań) zakończony prezentem. | Powód, żeby wracać co tydzień. |
| 10 | **Sobotnia wymiana sadzonek** | Stoiska mieszkańców, wymiana nadwyżek na nowe odmiany. | Napędza kolekcję i album bez kosztu nowych treści. |
| 11 | **Album kolekcji z nagrodami** | Komplet rodziny roślin lub pory roku daje unikalne nasiono albo ozdobę. | Długi cel, który napędza powroty i wymiany. |
| 12 | **Powiadomienia opt-in, maks. 2 dziennie** | „Gotowe do zbioru”, „Bazar”, „Wyniki wystawy”, „Tęcza”. | Najtańsze narzędzie retencji. |

**Dla agentów:** rozwijajcie te pomysły i proponujcie lepsze. Każdy dodatek oznaczcie [P] z uzasadnieniem i dajcie do akceptacji właściciela.
