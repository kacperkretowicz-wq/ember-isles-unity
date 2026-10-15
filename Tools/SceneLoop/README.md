# Pętla sceny W1 (plan → render → lista błędów)

Jeden obrót bez ręcznego ustawiania obiektów:

1. `Tools/SceneLint/build.sh` — walidator logiki planu (L1–L13 na danych, ~1 s, bez Unity).
   FAIL zatrzymuje pętlę: najpierw poprawia się plan (`ogrod.plan.json`) albo rejestr (`assety.json`).
2. `Tools/SceneLoop/unity-batch.sh` — Unity batchmode przez `flock /workspace/koordynacja/unity-batch.lock`,
   tylko gdy nie działa inny batchmode i `free -g` > 4G, `DISPLAY=:3 -force-glcore`.
   `Ember.SceneBuild.W1LoopRunner.Run` buduje scenę podglądu (niezapisaną) przez `PlanSceneBuilder`
   ze skalą z rejestru, renderuje 1080×2340: `w1-start.png` (kadr startu, skala makiety albo mniejsza,
   jeśli wymagane obiekty nie mieszczą się w pasie bez HUD) i `w1-calosc.png` (cała działka).
3. Kontrole pikseli (`renderchek.json`, współrzędne od lewego górnego rogu): kadr i safe area, skala
   wobec makiety (dom 778 px), widoczność cienia na ziemi (kadr diagnostyczny bez obiektów), pokrycie
   70% spodu cieniem, kontakt spodu rysunku z podstawą (nic nie wisi), ciągłość ścieżek w kolorze,
   ciągłość belek płotu, bramy na linii płotu, etykiety poza dachem, udział pustej trawy.
4. `Tools/SceneLoop/raport.py` — `bledy.txt` (po polsku, numer + miejsce na obrazie),
   `w1-start-bledy.png` (zaznaczenia), `w1-start-etykiety.png` (kapsuły UI miejsc),
   `w1-vs-makieta.png` (gra po lewej, makieta po prawej) i `poprawki.json`.
5. Automatyczna poprawka tylko w granicach zasad: alfa cienia +0,04 (maks. 0,28) i margines kadru.
   Wszystko inne (pozycje, pivot, asset) poprawia model w planie/rejestrze i uruchamia pętlę ponownie.

Uruchomienie: `Tools/SceneLoop/petla.sh /workspace/koordynacja/noc/claude-w1/petla [maks_obrotów=3]`.
Wynik z 0 FAIL idzie do jednej oceny; FAIL logiki = NIE niezależnie od punktów.
