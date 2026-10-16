# T10 — kompaktowy HUD i kadr

WYMAGA AKCEPTACJI WŁAŚCICIELA. Stos od T09 / PR #19; base PR: main.

Cztery istniejące wejścia: Ogród, Kronika, Okolica, Sklep; koszyk pozostaje w górnym pasku. Środkowa kapsuła Kroniki niewidoczna i bez raycastów. Rosa ma własny podpis i rzeczywisty licznik dew; podlewanie i wilgotność rabaty są osobnymi kontrolkami, bez wymyślonego zapasu wody. Kamera obejmuje chronione rabaty/stół oraz oryginalne warstwy domu z dachem, z marginesem na HUD. Żadnego skalowania świata, kwiatów, pivotów ani importerów.

| Game View | Stałe UI / Safe Area | Dach |
|---|---:|---|
| 390x844 | 16.04% | widoczny |
| 540x960 | 19.53% | widoczny |
| 320x640 | 17.36% | widoczny |
| 768x1024 | 12.87% | widoczny |

PNG i JSON: cztery formaty standard oraz warianty -large (+25% fontSize); rzeczywisty Unity Editor 6000.6.5f1, izolowany profil Library/T10/fixture.json. Pomiar jest konserwatywną sumą prostokątów wiersza liczników, nawigacji, opisu rabaty i trzech przycisków (z uwzględnieniem skali); wyklucza chwilowy status i otwarte szuflady. Nie jest pomiarem telefonu. Dach: granice viewportu w JSON. Dodatkowy HUD inset test 540×960: 8 px po bokach / 40 px u góry / 24 px u dołu, Safe Area 524×896, stałe UI 19,45% (-safe.png/json). To symulacja prostokąta UI; Screen.safeArea kamery pozostaje rzeczywistym obszarem Game View, więc ten zrzut nie dowodzi działania sprzętowego notcha.

Chronione: protected-before.json i protected-after.json identyczne; ProtectedGarden.ValidateBaseline wykonane przed instalacją. Kopia sceny i źródeł sprzed zmian: Library/T10/Backup. Manifest synchronizacji kopii testowej: local-validation.json; Inbox nie synchronizowany ani modyfikowany.

Końcowe testy dokładnych źródeł: **EditMode 27/27 PASS (39.47 s), PlayMode 5/5 PASS (115.84 s)**; failed=0/skipped=0. XML z bieżącego przebiegu; nowy test T10 obejmuje cztery wejścia, niewidoczną centralną Kronikę oraz niezmienione monety/Rosę. T09 ponownie kończy 100 zajęć; log i hashe profilu w t09-regression-validation.txt. Pierwsza próba PlayMode niezaliczona: istniejący T09 przekroczył domyślny limit Unity Test Framework 180 s; zachowana w Library/T10/First-tests. Jawny Timeout 660 s respektuje istniejący deadline 600 s, bez zmiany wymogu 100 zajęć; tylko batchmode zdejmuje limit FPS, a finally odtwarza ustawienia.

Zakres nie obejmuje wstrzymanego T04/T52. Historyczna dziewczynka i dawny układ widoczne w bazie T09 nie są przywróceniem obsady ani akceptacją tych pozostałości. Obejrzano osiem końcowych PNG oraz osobną próbę insetów: podpisy akcji i Rosy czytelne, dach widoczny, przyciski bez kolizji. Brak odbioru fizycznego telefonu, dotyku i właściciela. 0 kredytów, brak pakietów, bez Unity AI/URP, merge i PlayMode CI.

Rollback: osobny revert commita T10 po przeglądzie; nie resetować całego checkoutu.
