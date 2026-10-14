# Basia — kandydat powrotu z jednym obrysem

Przygotowanie po zachowaniu kopii projektu o 18:32. Bieżąca zaakceptowana
funkcjonalnie wersja ma 152-frame PASS; jej końcowe przejście alpha nadal
pokazuje dwie różne sylwetki ręki przez około 0,18 s. To oceniono w realnych
klatkach `ResidentActivityFinal-2026-10-13/frame_0053..0056.png`.

Mała hipoteza poprawki: zachować ten sam punkt końcowy dłoni, ale wybrać
drugą gałąź dwustawowego IK, jeśli lokuje łokieć bliżej źródłowego rysunku,
a następnie podmienić rękę jednocześnie przy ustalonej pozie w 4,70 s.
Usuwa to mieszanie dwóch obrysów. Może jednak ujawnić ostrzejszą zmianę
rysunku, dlatego nie zastępuje automatycznie zweryfikowanej wersji.

Przygotowany plik: `AgentScripts/PrepareBasiaReturnCandidate.cs`.
Autor nie uruchamia edytora ani Play Mode.

Wywołania wyłącznie przez głównego agenta w Edit Mode:

```csharp
PrepareBasiaReturnCandidate.Prepare();
```

Tworzy nowy `Basia_ArrangeBouquet_SingleOutlineCandidate.anim` na podstawie
wdrożonego klipu, pozostawiając aktywny kontroler, scenę i produkcyjny klip
bez zmian. Koryguje wyłącznie końcowe kąty od 4,48 s, widoczność przy podmianie
i alpha segmentów. Klucze pracy/kontaktu do 3,55 s pozostają oryginalne.
Nie zmienia długości ręki, materiałów, root/nóg, stołu, slotów, kwiatów,
zapisu ani ekonomii. Krzywe są sprawdzane co 1/60 s: ma istnieć dokładnie
jedna sylwetka (stara lub para nowych segmentów), bez podwójnej ręki ani luki.

Jawne wybranie kandydata do osobnego QA:

```csharp
PrepareBasiaReturnCandidate.Activate();
```

Podmienia tylko motion istniejącego własnego stanu `ArrangeBouquet`.
Oryginalne assety `MainResidents` pozostają bez zmian.

Przywrócenie dotychczasowej 152-frame wersji:

```csharp
PrepareBasiaReturnCandidate.Restore();
```

Wymagana ocena A/B na osobnym profilu: istniejący
`GardenResidentActivityEvidence`, kadry powrotu około 4,35 / 4,48 / 4,69 /
4,71 / 4,85 s, powitanie i anulowanie. Porównać bark, łokieć, pozycję dłoni,
szew i natychmiastową zmianę obrysu w skali gry oraz zbliżeniu. Jeśli atomowa
podmiana wygląda gorzej, użyć `Restore()` i zachować opis ograniczenia.

Status: przygotowany kandydat; natywna kompilacja, zastosowanie oraz wizualne
A/B oczekują. Skalarna kontrola krzywych nie dowodzi jakości w żywej animacji.
