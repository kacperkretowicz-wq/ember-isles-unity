# T49 Editor — konwersja masek i shader Built-in

14.10.2026, Codex 1; Unity 6000.6.5f1, Intel HD 530, Gamma. 0 kredytów, 0 pakietów, bez zapisu sceny.

503 pozycji T06: 442 PNG + 61 RGBA. Pierwszy import: **461 PNG, 42 duplikaty, 0 blokad**. Powtórzenie: **0 importów, 503 duplikaty, 0 blokad**; wszystkie 922 PNG/meta bez zmiany hash/GUID. Dane liniowe, sRGB off, bez kompresji/mipmap/NPOT; A jest wagą dachu, nie przezroczystością sprite’a. Dwie rozbieżności PNG/RGBA porch.tint i roof.tint zachowują oryginalne RGBA i wymagają odbioru.

Menu `Ogrodek AI/Konwertuj maski i sprawdź tint`: Dry-run, Apply (wznowienie po hashu), podgląd A/B poza sceną. Shader `Ember/Built-in/Tint Mask`, materiał `Assets/Materials/EmberTintMask.mat`; adapter odrzuca atlas bez mapowania oraz niezgodne rozmiary. Kanały domu R drewno/G ściany/B obramowanie/A dach; kwiaty R; szklarnia i stragan kopiują sprite.

26/26 lokalnych EditMode PASS (10 importer/GPU, 5 logika, 6 T02, 4 T06, 1 T01). GPU oracle: roślina/dom maks. 1 poziom RGB, szklarnia 0; alpha 0 różnic. Poprawiono wyłącznie prostokąt sprite’a w podglądzie (FullRect), aby blit nie używał przyciętego obszaru Tight. Podglądy rzeczywistego shadera: oryginał oraz 48/72/128 px, trzy rodziny. Obrazy są kandydatami do odbioru właściciela; nie podłączono materiałów do sceny. Telefon/Linear/wood ramp nie mają osobnego odbioru GPU.

![Roślina przed](plant-before.png) ![Roślina po](plant-after.png)
![Dom przed](house-before.png) ![Dom po](house-after.png)
![Szklarnia przed](greenhouse-before.png) ![Szklarnia po](greenhouse-after.png)

`guard.json`: 43 chronione korzenie bez zmian, dirty=false; scena SHA256 a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50.

Manifest i raporty zawierają pochodzenie, hash, GUID, metadane i status licencji. Licencje nadal wymagają kwalifikacji przed wydaniem. Lokalny Inbox/T06 pozostaje poza tym małym PR zgodnie ze zleceniem; maski i cache zabezpieczono w Library/T49-delivery.zip. Odtwarzanie: przywrócić zabezpieczenie T06, wykonać `python Tools/prepare_t49_masks.py --repo <read-only-web-repo>`, następnie Dry-run/Apply. Nie generuje nowych grafik ani nie zmienia repo źródłowego. Cofnięcie: revert kodu na osobnej gałęzi; scena nie wymaga cofania.
Smoke PlayMode 1/1 PASS na izolowanym zapisie. Po poprawie rect adaptera: importer/GPU 10/10 PASS, ponowne A/B i guard PASS.
