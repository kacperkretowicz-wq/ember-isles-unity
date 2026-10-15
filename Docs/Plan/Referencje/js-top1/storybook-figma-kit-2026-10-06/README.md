# Lokalna biblioteka UI do pracy w Figmie

[Zestaw ZIP](storybook-ui-kit.zip) zawiera 84 samodzielne ikony SVG (64×64), planszę icon-board.svg, manifest SHA-256 oraz zapis 21 jasnych tokenów i typografii. [Podgląd planszy](icon-board.png) ma 1296×1881 px; jego tekst jest wyrenderowany z lokalnych fontów Baloo 2 i Atkinson. Fonty są wstrzyknięte tylko do podglądu przeglądarki, nie do ZIP. Ikony nie zawierają bitmap ani fontów.

Eksport pochodzi z aktualnego storybookIcons.js i pastelGarden.css przez scripts/export-storybook-ui.mjs. Nie jest osobną, rozjeżdżającą się rodziną grafik. Aliasy mogą mieć identyczny rysunek. tokens-and-icons.json jest opisem wartości CSS, nie natywnym formatem zmiennych Figmy/Tokens Studio. SVG można przeciągnąć do Figmy i złożyć w komponenty; tekst planszy wymaga właściwych fontów.

Właściciel wskazał Figmę i autoryzował użyteczne narzędzia. W tej sesji nie pojawiły się wywoływalne narzędzia Figmy; zgłoszenie aktywacji nie potwierdziło zakończonej instalacji. Nie utworzono ani nie zapisano zewnętrznego dokumentu Figmy. Gotowy lokalny zestaw służy importowi i dalszej pracy projektowej.

Oryginalne referencje i dokładny portret Haliny pozostają osobno; nie skopiowano ich do paczki ikon. Gatunki/odmiany w Albumie nadal korzystają z rendererów prawdziwych modeli. 85 plików SVG (84 ikony + plansza) odczytano parserem XML, podgląd bez błędów JS. ZIP 48593 B. To kontrola formatu i lokalny podgląd, nie odbiór importu do Figmy. Bez nowych testów.
