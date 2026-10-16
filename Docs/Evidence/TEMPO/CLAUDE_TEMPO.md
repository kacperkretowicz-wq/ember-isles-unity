# Raport tempo/ekonomia — 16.10.2026, dokończenie Codex

Kopia do przekazania do `/workspace/koordynacja/review/CLAUDE_TEMPO.md`. Oryginał jest poza obszarem zapisu sesji i **nie został zaktualizowany**. Ta wersja zastępuje nieaktualne wnioski raportu v1.

**Draft PR: nieutworzony — publikacja zablokowana.** Commit kodu i raportów: `2f360f7` w osobnym Git `/tmp/codex-tempo-git`; zwykły push wykonano i zakończył się kodem 128 (`Could not resolve host: github.com`). Oryginalny HEAD worktree pozostaje `7aed89e`. Pakiet odzyskania: `tempo-ekonomia-final.bundle` w katalogu głównym worktree. Baza do PR: `claude/testy-rdzenia`; head: `claude/tempo-ekonomia`. Fetch w worktree nie zapisuje metadanych poza sandboxem; fetch w prywatnym Git `/tmp/codex-tempo-git` kończy się błędem DNS `github.com`. Nie potwierdzono aktualnego origin; niczego nie nadpisano i nie wykonano force-push. Gotowy opis: `DRAFT_PR.md` obok.

**Wynik:** ukończona symulacja 3 dni i kontrola tygodnia, 15 wariantów z trzema profilami klientek (30/90/135 min). Nowe tabele, godzinowe CSV, źródła monet i ograniczenia: `Docs/Tests/SYMULACJA_TEMPO.md`. Kolejka jest wyłącznie wariantem badawczym, nie zmianą runtime gry. Brak pełnego odbioru T24 (100 seedów × 3 profile × 90 dni).

**Model (wcześniejsze commity):** D = √(minuty/2), 3,3 monety/D dopasowane do planu; 0,35 Mądrości/D, mnożnik odkryć ×4 i progi par 1/4/10… to założenia do odbioru. Tabela poziomów 1–10 w `Docs/Plan/MODEL_EKONOMII.md`. Notatka GDC/4Gamer jest odziedziczonym źródłem wtórnym, nie została ponownie sprawdzona online w tej sesji.

**Testy:** .NET 8: **51/51 PASS**, 0 FAIL, 0 pominiętych w kompilowanym podzbiorze (`offline-final.log`). To nie obejmuje klas Unity, m.in. parity i JsonUtility. Unity pełny EditMode uruchomiono wyłącznie przez `flock -n /workspace/koordynacja/unity-batch.lock`, z HOME=/home/box, DISPLAY=:3, -force-glcore -batchmode; available 10 GB. Lock uzyskany; proces zakończony kodem 1 przed testami, błędy licencji i X display, brak nowego XML. Historyczny `editmode-run2.xml`: 152/152 PASS dla poprzedniej wersji, **nie dla nowych zmian**. Polecenie, log, pamięć i manifest SHA256 są obok tego raportu.

## Pięć wniosków

1. Tempo modelu jest wyraźnie wolniejsze: przy 90 min/dzień poziom 5 wypada w D3 (180. minuta), a po tygodniu jest 10 rabat. Przed modelem: poziom 5 w D1, 24 rabaty w D3.
2. Kolejka zmniejsza saldo D3 z 1766 do 550 monet, lecz Halina wypłaca wtedy 921 zamiast 235 monet. Bez wspólnego strojenia próśb i nagród kolejka nie zamyka problemu.
3. Poprzednie „3–5× za dużo monet” porównywało 90 z 30 min/dzień. Dla 30 min model daje 702/3275 monet w D3/D7, klientki 243/189, a uproszczona tabela planu 288/576. To wciąż różne warunki upraw i zakupów, nie zaakceptowane cele salda.
4. Kolejka przy 90 min ma po tygodniu 519 niesprzedanych sztuk i 12 rabat zamiast maks. 10. Niższa gotówka nie oznacza wolniejszego postępu; wariant pozostaje do strojenia.
5. Nowe testy pokrywają kolejkę, jednorazową zapłatę, jakość, brak strat przy przepełnieniu i zgodność 3 dni z tygodniem. Brak nowego Unity XML uniemożliwia pełne potwierdzenie integracji, mimo zielonego podzbioru .NET.

Do decyzji: przyjęcie kursu i progów z modelu; docelowa częstotliwość próśb Haliny; docelowe saldo dla konkretnych sesji; pojemność spiżarni i powiązanie klientek z domem. Nie zmieniano mapy v3, nie rozpoczęto W2-plan r4, nie instalowano pakietów i nie czytano plików z danymi uwierzytelniającymi.
