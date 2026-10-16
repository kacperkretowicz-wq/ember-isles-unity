Model tempa sprzed zmian dawał poziom 5 w pierwszym dniu i komplet rabat w ciągu pierwszych dni. Ten stos dodaje model czasu → wartości D → monet/Mądrości oraz testy, a dokończenie porównuje go z wariantem kolejki klientek straganu. Dla 90 min/dzień model koszyka daje poziom 5 w D3 i 10 rabat po tygodniu. Kolejka jest wyłącznie w symulatorze.

Baza: `claude/testy-rdzenia` (PR #43, 2138092), head `claude/tempo-ekonomia`. Stos zachowuje wcześniejsze commity autora; bez merge.

- Wcześniejsze zmiany: warstwa `GardenEconomyModel`, korekty plonów/nasion, Mądrość ze zbiorów/próśb, progi odkryć i par; tabela poziomów 1–10 w `MODEL_EKONOMII.md`. Część parametrów to propozycje do odbioru.
- Dokończenie: 15 wariantów, godzinowe CSV 3/7 dni, jawne źródła monet i testy kolejki. Kolejka obniża saldo D3 przy 90 min z 1766 do 550, ale zwiększa wpływy od Haliny do 921 i daje 12 rabat w D7. Raport ujawnia to naruszenie.
- Korekta raportowania: osobno zdarzenia i chwile z nowością; profil 30 min zamiast porównywania 90 min do planistycznych 30 min. Wyraźnie opisane założenia klientek i brak pełnego portu JS.

Walidacja: `bash Tools/Tempo/run-offline.sh` — 51 PASS, 0 FAIL w podzbiorze .NET. Unity EditMode próbował wystartować przez wymagany flock przy 10 GB available, HOME=/home/box, DISPLAY=:3, -force-glcore -batchmode; błąd licencji/X display, brak nowego XML. Historyczne 152/152 nie obejmuje dokończenia. Szczegóły i dowody: `Docs/Tests/SYMULACJA_TEMPO.md`, `Docs/Evidence/TEMPO/`.

To wycinek 3/7 dni z jednym seedem; pełne 100×3×90 dni T24 pozostaje do wykonania. Przed odbiorem potrzebny nowy Unity XML.

Do decyzji (tak/nie): przyjąć kurs i progi modelu? Strojenie kolejki łącznie z odstępem próśb Haliny i pojemnością spiżarni? Oddzielne cele salda dla 30/90/135 min dziennie?
