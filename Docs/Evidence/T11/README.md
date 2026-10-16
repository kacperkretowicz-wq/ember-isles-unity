# T11 — dotyk i działania grupowe

Nowa implementacja z 15.10.2026, Codex 2, branch `grok/t11-dotyk-grupowy`.
Punkt startowy: `d2d2408813fa033a2be998885b6a8ea0d2a0b158` (T10 #20 + T03).

- Tap wybiera pojedynczą rabatę, ruch ponad 12 dp przed hold przesuwa kamerę.
  DPI nieznane: 1 px/dp; prawidłowe DPI: dpi/160.
- Hold 350 ms rozpoczyna zaznaczanie. Przesunięcie po hold zbiera rabaty przecięte
  całym odcinkiem, również pomiędzy próbkami wejścia. Powroty nie dodają duplikatów.
- Karta wybranej rabaty z podpisem „Grupa” jest dużym przyciskiem wyboru wszystkich
  rabat (także 24). Ponowny dotyk czyści grupę. Kontury wskazują rzeczywiste cele.
- Jeden „Podlej grupę” / „Zbierz grupę” zatwierdza całą grupę przez T03.
  Zaznaczanie nie wykonuje akcji. Grupa nie sadzi automatycznie pustych rabat.
  Każdy cel jest ponownie sprawdzany przy zatwierdzaniu; częściowe wykonanie ma
  podsumowanie wykonano/pominięto. Nie ma 24 osobnych potwierdzeń.
- Drugie dotknięcie anuluje bieżący gest przed zoomem; reszta tego kontaktu
  nie staje się tapem. Pointer-cancel, utrata wskaźnika, focus/pause, disable,
  zmiana rozmiaru/Safe Area anulują gest i odtwarzają poprzedni wybór.
- uGUI sprawdzane przez aktualny GraphicRaycaster (bez opóźnionego stanu
  IsPointerOverGameObject), a otwarty drawer blokuje cały świat.
- Woda zachowuje regułę T03 (dawka 30, bez nowego kosztu). Zapełnienie koszyka
  w trakcie grupy odrzuca kolejne zbiory i zachowuje wcześniejszy commit.
- Batch używa istniejącego trybu ograniczonej prezentacji na wynikach T03:
  nie czeka na 24 animacje konewki ani nie blokuje logiki na awatarze.

## Walidacja

Końcowe lokalne EditMode: **44/44 PASS**, 40,61 s. PlayMode: **8/8 PASS**, 120,12 s. Zero failed/skipped. Obejmuje 8 testów EditMode T11 i 3 integracyjne PlayMode T11 oraz regresje T01–T10.
XML: `editmode.xml`, `playmode.xml`.
Wyłącznie Unity 6000.6.5f1, batchmode -nographics, ten worktree.
Testy logiki korzystają z izolowanego fixture T03; testy sceny z unikalnych
profili QA przez `MojOgrodek.ValidationSavePath`.
Nie jest to potwierdzenie fizycznego telefonu ani odbiór obrazu przez właściciela.

Scena, prefaby, animacje, oryginalne grafiki, Inbox, manifest pakietów i lock
nie są objęte zmianą T11. Żywy Editor nie jest używany. Zero kredytów,
zero nowych pakietów, bez merge, restartów CI i etykiety playmode.

Szczegóły: validation.json, source-hashes.json, profile-before.json.
Finalne logi zachowane lokalnie w Library/T11/*-final.log.
Preliminary/ to wcześniejsze PASS (44/44 + 8/8), sprzed końcowego dopracowania
zwalniania identyfikatora wskaźnika; nie zastępują finalnych XML powyżej.
Końcowe hashe wszystkich źródeł zgodne, normalny profil SHA256 identyczny.
Trzy pliki GDKEditionAutoGen automatycznie usuwane przez zainstalowany GDK
odtworzono dokładnie z HEAD po runnerach; nie są częścią zmiany.
CODEX_HOME potwierdzone: C:/Users/kretowicz_k/.codex2. Autor planowy: Grok Build;
wykonanie handoff: Codex 2, bieżący model/effort bez przełączania konfiguracji.
Cofnięcie: revert commita T11, bez resetu danych gracza (wybór grupowy jest ulotny).
Odbiór palcem na fizycznym telefonie i wizualny odbiór właściciela pozostają do wykonania.