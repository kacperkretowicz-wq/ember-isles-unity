# Reakcje czynności i atlas — 13.10.2026

`GardenActionReactions` słucha wyłącznie udanych zdarzeń `Planted`, `Watered`,
`Harvested`. Sześć ponownie używanych obiektów zawiera krąg LineRenderer,
ParticleSystem maksymalnie 12 cząsteczek i nieblokujący dotyku komunikat z ikoną.
Wynik zbioru zawiera rzeczywistą ilość i jakość. Nowsza czynność tej samej rabatki
ukrywa poprzedni komunikat; napis pozostaje obok istniejącego lotu plonów.
Prezentacja nie zmienia zapasu, monet, postępu ani zapisu.

Materiał `GardenActionMotes.mat` ma zapisaną referencję w scenie, aby własny
shader nie zależał wyłącznie od wyszukiwania nazwy w buildzie. System cząsteczek
jest zatrzymywany przed zmianą duration; shutdown sprawdza zniszczone referencje
HUD. Oba rzeczywiste błędy znaleziono w pełnej konsoli, poprawiono i powtórzono
czysty start oraz zatrzymanie. Wynik bieżącej konsoli: 0 błędów, 0 ostrzeżeń;
historyczny bufor CLI obejmuje także poprzednie nieudane próby.

Końcowe `GardenQualityRuntimeEvidence`: 46/46 PASS, faktyczne przyciski oraz
sadzenie/podlewanie/zbiór, dokładnie jeden sukces zdarzenia na czynność,
stała pula sześciu obiektów, aktywny efekt zbioru i zero aktywnych po 1,6 s.
Zrzuty `quality-final/Zbior_018.png` i `Zbior_050.png` pokazują odseparowany
napis od lecących plonów. Przygotowany profil był osobny od profilu gracza.

`GardenSpriteAtlasPrebuild` implementuje `IPreprocessBuildWithReport`.
Unity zaimportowało atlas V2 zawierający 40 sprite'ów UI i postaci, bez obrotu,
bez tight packing, z padding 4 i ASTC 4×4 dla Android/iPhone. Własne shadery
kwiatów i podłoża używają źródłowych UV, dlatego ich obrazy nie są pakowane.
To przygotowana i zaimportowana optymalizacja; nie zmierzono FPS ani kosztu
GPU na fizycznym urządzeniu. Wynik pełnego builda raportuje osobny dokument.
