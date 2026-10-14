using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Adds the workshop pages to the existing sheet; retains original garden and journal UI.</summary>
public static class InstallGardenWorkshop
{
    static readonly Color Ink = new Color(.28f, .17f, .09f);
    static readonly Color Paper = new Color(.98f, .94f, .84f);
    static readonly Color Sage = new Color(.70f, .82f, .46f);
    static readonly Color Clay = new Color(.96f, .79f, .63f);
    static readonly string[] Species = { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" };
    static Font font;

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }
    static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color, float border = 1)
    {
        var rect = Rect(name, parent, position, size);
        var image = rect.gameObject.AddComponent<RoundedGardenPanel>();
        image.color = color; image.radius = 14; image.border = border; image.raycastTarget = false;
        return rect;
    }
    static UnityEngine.UI.Text Label(string name, string value, Transform parent, Vector2 position, Vector2 size, int sizeFont = 19)
    {
        var rect = Rect(name, parent, position, size);
        var label = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
        label.text = value; label.font = font; label.fontSize = sizeFont; label.color = Ink;
        label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }
    static UnityEngine.UI.Image Icon(string name, Sprite sprite, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = Rect(name, parent, position, size);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite; image.color = Color.white; image.preserveAspect = true; image.raycastTarget = false;
        return image;
    }
    static UnityEngine.UI.Button Button(string name, string value, Transform parent, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action = null, int textSize = 20)
    {
        var rect = Panel(name, parent, position, size, color, 2);
        var graphic = rect.GetComponent<UnityEngine.UI.Image>(); graphic.raycastTarget = true;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = graphic;
        var colors = button.colors; colors.pressedColor = new Color(.84f, .89f, .75f); colors.disabledColor = new Color(.84f, .84f, .76f); button.colors = colors;
        rect.gameObject.AddComponent<GardenButtonPress>();
        Label(name + " · opis", value, rect, Vector2.zero, new Vector2(size.x - 6, size.y - 4), textSize);
        if (action != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }
    static UnityEngine.UI.Button CardButton(RectTransform card)
    {
        var graphic = card.GetComponent<UnityEngine.UI.Image>(); graphic.raycastTarget = true;
        var button = card.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = graphic;
        card.gameObject.AddComponent<GardenButtonPress>();
        return button;
    }
    static RectTransform Page(string name, Transform parent, string heading, string hint)
    {
        var page = Rect(name, parent, Vector2.zero, new Vector2(500, 500));
        var header = Panel(name + " · nagłówek", page, new Vector2(0, 220), new Vector2(362, 60), new Color(1, .92f, .74f), 2);
        Label(name + " · tytuł", heading, header, Vector2.zero, new Vector2(350, 56), 26);
        if (!string.IsNullOrEmpty(hint)) Label(name + " · wskazówka", hint, page, new Vector2(0, 171), new Vector2(450, 36), 19);
        return page;
    }
    static Sprite RequiredSprite(string file)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/" + file + ".png");
        if (sprite == null) throw new InvalidOperationException("Missing original Sprite: " + file);
        return sprite;
    }

    public static string Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Install workshop in Edit Mode so the saved scene owns all new UI.");
        var active = SceneManager.GetActiveScene();
        var gardens = UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(g => g.gameObject.scene == active).ToArray();
        if (gardens.Length != 1) throw new InvalidOperationException("Expected exactly one NativeGarden in the active scene.");
        var garden = gardens[0];
        if (garden.sheet == null || garden.dialogue == null || garden.dialogue.font == null || garden.bedLabel == null || garden.sellButton == null)
            throw new InvalidOperationException("Existing sheet, font, selection label and sale control must be bound before installation.");
        var existing = garden.sheet.GetComponent<GardenWorkshopView>();
        if (existing != null)
        {
            if (existing.basketPage == null || existing.plantingPage == null || existing.composePage == null || existing.ownedPage == null)
                throw new InvalidOperationException("Workshop exists with incomplete page references. Repair its fields; do not rebuild its hierarchy.");
            return "Workshop already installed; existing pages and references retained.";
        }
        var layout = AssetDatabase.LoadAssetAtPath<GardenLayoutData>("Assets/Data/GardenLayoutData.asset");
        var catalog = AssetDatabase.LoadAssetAtPath<GardenSpeciesCatalog>("Assets/Data/GardenSpeciesCatalog.asset");
        if (layout == null || !layout.IsValid || catalog == null || catalog.entries?.Length != 52)
            throw new InvalidOperationException("Import GardenLayoutData and the 52-species catalog before installing the workshop.");
        var close = garden.sheet.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(button => button.GetComponentInChildren<UnityEngine.UI.Text>(true)?.text == "×");
        if (close == null) throw new InvalidOperationException("Existing close × control was not found; no hierarchy was changed.");
        var products = Species.Select(id => RequiredSprite("original-product-" + id)).ToArray();
        var seeds = Species.Select(id => catalog.Find(id)?.seedPacket ?? RequiredSprite("seed-packet-" + id)).ToArray();
        var bouquets = new[] { "original-bouquet-ribbon-wild", "original-bouquet-ribbon-round", "original-bouquet-jar-wild", "original-bouquet-jar-round" }.Select(RequiredSprite).ToArray();
        var seedShop = garden.sheet.GetComponent<GardenSeedShop>();
        if (seedShop == null || seedShop.content == null || seedShop.message == null) throw new InvalidOperationException("Existing seed shop is required for the expansion offer.");
        font = garden.dialogue.font;

        Undo.RecordObject(garden, "Connect garden workshop");
        garden.speciesCatalog = catalog;
        garden.expansion = garden.GetComponent<GardenExpansion>() ?? Undo.AddComponent<GardenExpansion>(garden.gameObject);
        Undo.RecordObject(garden.expansion, "Connect original plot layout"); garden.expansion.garden = garden; garden.expansion.sourceSlots = layout;
        garden.bouquetService = garden.GetComponent<GardenBouquets>() ?? Undo.AddComponent<GardenBouquets>(garden.gameObject);
        Undo.RecordObject(garden.bouquetService, "Connect bouquet stock"); garden.bouquetService.garden = garden;
        var view = Undo.AddComponent<GardenWorkshopView>(garden.sheet); garden.workshop = view; view.garden = garden;
        view.speciesIds = (string[])Species.Clone(); view.bouquetIcons = bouquets;
        var pages = Rect("Pracownia ogrodu · nowe strony", garden.sheet.transform, Vector2.zero, new Vector2(500, 500));
        Undo.RegisterCreatedObjectUndo(pages.gameObject, "Create garden workshop pages");

        var basket = Page("Koszyk · globalne zasoby", pages, "Koszyk ogrodu", "Zebrane kwiaty i nasiona należą do gatunku.");
        view.basketPage = basket.gameObject; view.stockNames = new UnityEngine.UI.Text[6]; view.stockTexts = new UnityEngine.UI.Text[6];
        for (int i = 0; i < 6; i++)
        {
            var card = Panel("Zasoby · " + Species[i], basket, new Vector2(i % 2 == 0 ? -115 : 115, 106 - (i / 2) * 96), new Vector2(220, 86), Paper, 0);
            Icon("Oryginalny plon", products[i], card, new Vector2(-76, 0), new Vector2(64, 66));
            view.stockNames[i] = Label("Gatunek", "Kwiat", card, new Vector2(25, 22), new Vector2(158, 26));
            view.stockTexts[i] = Label("Ilość zasobów", "Plony: 0 · Nasiona: 0", card, new Vector2(25, -13), new Vector2(158, 44));
        }
        Button("Otwórz układanie", "Ułóż bukiet", basket, new Vector2(-115, -154), new Vector2(220, 40), Sage, view.OpenCompose);
        Button("Otwórz bukiety", "Moje bukiety", basket, new Vector2(115, -154), new Vector2(220, 40), Clay, view.OpenOwned);
        var sale = (RectTransform)garden.sellButton.transform;
        Undo.RecordObject(sale, "Place existing crop sale in basket"); sale.SetParent(basket, false);
        sale.anchorMin = sale.anchorMax = sale.pivot = new Vector2(.5f, .5f); sale.anchoredPosition = new Vector2(-112, -205); sale.sizeDelta = new Vector2(220, 50);
        var saleText = garden.sellButton.GetComponentInChildren<UnityEngine.UI.Text>(true);
        if (saleText != null) { saleText.text = "Sprzedaj plony"; saleText.fontSize = 20; saleText.rectTransform.sizeDelta = new Vector2(214, 46); saleText.rectTransform.anchoredPosition = Vector2.zero; }
        Button("Z koszyka do ogrodu", "Do ogrodu", basket, new Vector2(115, -205), new Vector2(220, 50), Paper, garden.CloseSheet);

        var planting = Page("Sadzenie · wybór gatunku", pages, "Co tutaj posadzisz?", "Wybierz gatunek. Potem dotknij „Posadź”.");
        view.plantingPage = planting.gameObject; view.plantCards = new UnityEngine.UI.Button[6]; view.plantNames = new UnityEngine.UI.Text[6];
        for (int i = 0; i < 6; i++)
        {
            var card = Panel("Wybierz · " + Species[i], planting, new Vector2((i % 3 - 1) * 153, i < 3 ? 76 : -77), new Vector2(144, 142), Paper);
            view.plantCards[i] = CardButton(card);
            Icon("Oryginalna saszetka", seeds[i], card, new Vector2(0, 15), new Vector2(90, 84));
            view.plantNames[i] = Label("Gatunek i nasiona", "Kwiat\nNasiona", card, new Vector2(0, -50), new Vector2(136, 44));
        }
        Button("Z sadzenia do ogrodu", "Do ogrodu", planting, new Vector2(0, -218), new Vector2(300, 52), Paper, garden.CloseSheet);

        var compose = Page("Układanie · wybór łodyg", pages, "Ułóż swój bukiet", null);
        view.composePage = compose.gameObject;
        view.draftText = Label("Wskazówka układania", "Wybierz 2–3 łodygi z koszyka.", compose, new Vector2(0, 171), new Vector2(450, 36));
        view.draftFlowers = new UnityEngine.UI.Image[3];
        for (int i = 0; i < 3; i++) { view.draftFlowers[i] = Icon("Wybrana łodyga " + (i + 1), null, compose, new Vector2((i - 1) * 74, 116), new Vector2(60, 66)); view.draftFlowers[i].enabled = false; }
        view.priceText = Label("Wartość bukietu", "Cena przy sprzedaży: 0 monet", compose, new Vector2(0, 68), new Vector2(450, 30));
        view.composeCards = new UnityEngine.UI.Button[6]; view.composeNames = new UnityEngine.UI.Text[6];
        for (int i = 0; i < 6; i++)
        {
            var card = Panel("Łodyga · " + Species[i], compose, new Vector2((i % 3 - 1) * 153, i < 3 ? 5 : -91), new Vector2(144, 90), Paper, 0);
            view.composeCards[i] = CardButton(card);
            Icon("Plon z koszyka", products[i], card, new Vector2(0, 19), new Vector2(42, 42));
            view.composeNames[i] = Label("Gatunek i dostępne łodygi", "Kwiat\n0 w koszyku", card, new Vector2(0, -20), new Vector2(136, 42));
        }
        var vessel = Button("Naczynie bukietu", "Wstążka", compose, new Vector2(-156, -164), new Vector2(150, 40), Clay, view.ToggleVessel, 19);
        view.vesselText = vessel.GetComponentInChildren<UnityEngine.UI.Text>();
        Button("Cofnij łodygę", "Cofnij", compose, new Vector2(0, -164), new Vector2(100, 40), Paper, view.UndoStem, 19);
        var shape = Button("Kształt bukietu", "Swobodny", compose, new Vector2(156, -164), new Vector2(150, 40), Clay, view.ToggleShape, 19);
        view.shapeText = shape.GetComponentInChildren<UnityEngine.UI.Text>();
        view.composeButton = Button("Ułóż wybrane łodygi", "Ułóż bukiet", compose, new Vector2(0, -218), new Vector2(350, 52), Sage, view.Compose);

        var owned = Page("Bukiety · własne dzieła", pages, "Moje bukiety", "Podaruj Halinie lub postaw na stole.");
        view.ownedPage = owned.gameObject;
        var scrollRoot = Rect("Bukiety · przewijana lista", owned, new Vector2(0, -27), new Vector2(450, 340));
        var scroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped; scroll.inertia = true; scroll.scrollSensitivity = 38;
        var viewport = Rect("Viewport", scrollRoot, Vector2.zero, new Vector2(450, 340));
        viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one; viewport.sizeDelta = Vector2.zero; viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var viewportImage = viewport.gameObject.AddComponent<UnityEngine.UI.Image>(); viewportImage.color = Color.white; viewportImage.raycastTarget = true;
        var mask = viewport.gameObject.AddComponent<UnityEngine.UI.Mask>(); mask.showMaskGraphic = false;
        var content = Rect("Content · 24 miejsca bukietów", viewport, Vector2.zero, new Vector2(0, 280));
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero;
        var grid = content.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>(); grid.cellSize = new Vector2(219, 149); grid.spacing = new Vector2(10, 8);
        grid.padding = new RectOffset(1, 1, 0, 0); grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2; grid.childAlignment = TextAnchor.UpperCenter;
        var minimum = content.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); minimum.minHeight = 280;
        var fit = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>(); fit.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained; fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content; view.ownedContent = content;
        view.ownedCards = new GameObject[26]; view.ownedNames = new UnityEngine.UI.Text[26]; view.ownedValues = new UnityEngine.UI.Text[26]; view.ownedIcons = new UnityEngine.UI.Image[26];
        view.sellBouquetButtons = new UnityEngine.UI.Button[26]; view.giftBouquetButtons = new UnityEngine.UI.Button[26]; view.displayBouquetButtons = new UnityEngine.UI.Button[26];
        for (int i = 0; i < 26; i++)
        {
            var card = Panel("Własny bukiet " + (i + 1), content, Vector2.zero, new Vector2(219, 149), Paper, 0);
            view.ownedCards[i] = card.gameObject;
            view.ownedNames[i] = Label("Nazwa bukietu", "Bukiet mieszany", card, new Vector2(0, 54), new Vector2(208, 28));
            view.ownedIcons[i] = Icon("Oryginalny wygląd bukietu", bouquets[0], card, new Vector2(-52, 0), new Vector2(98, 94));
            view.ownedValues[i] = Label("Wartość", "0 monet", card, new Vector2(53, 8), new Vector2(110, 28));
            // Runtime Awake binds these 26 rows by index. Persistent listeners would double-charge actions.
            view.sellBouquetButtons[i] = Button("Sprzedaj bukiet", "Sprzedaj", card, new Vector2(-72, -49), new Vector2(68, 42), Sage, null, 19);
            view.giftBouquetButtons[i] = Button("Podaruj Halinie", "Daj\nHalinie", card, new Vector2(0, -49), new Vector2(68, 42), Clay, null, 19);
            view.displayBouquetButtons[i] = Button("Postaw na stole", "Postaw", card, new Vector2(72, -49), new Vector2(68, 42), Paper, null, 19);
            card.gameObject.SetActive(false);
        }
        view.ownedEmpty = Label("Pusty koszyk bukietów", "Jeszcze nie masz bukietu.\nUłóż go z 2–3 zebranych kwiatów.", viewport, new Vector2(0, 30), new Vector2(420, 100), 21);
        Button("Z bukietów do koszyka", "Koszyk", owned, new Vector2(-115, -225), new Vector2(220, 44), Paper, view.OpenBasket);
        Button("Zabierz wystawione bukiety", "Zabierz ze stołu", owned, new Vector2(115, -225), new Vector2(220, 44), Clay, view.TakeFromTable);

        seedShop.message.gameObject.SetActive(false);
        view.expandButton = Button("Rozbudowa · dwie rabatki", "+2 rabatki · 40 monet", seedShop.content.transform, new Vector2(0, -220), new Vector2(450, 54), Sage, view.Expand);
        view.expansionText = view.expandButton.GetComponentInChildren<UnityEngine.UI.Text>();
        var selectionPanel = garden.bedLabel.transform.parent;
        garden.changeSpeciesButton = Button("Wybór gatunku w rabatce", "Zmień", selectionPanel, new Vector2(206, 14), new Vector2(72, 34), Paper, null, 19);
        garden.changeSpeciesButton.interactable = false;
        Undo.RecordObject(garden.bedLabel.rectTransform, "Reserve space for bed species choice");
        garden.bedLabel.rectTransform.anchorMin = garden.bedLabel.rectTransform.anchorMax = garden.bedLabel.rectTransform.pivot = new Vector2(.5f, .5f);
        garden.bedLabel.rectTransform.sizeDelta = new Vector2(380, 32); garden.bedLabel.rectTransform.anchoredPosition = new Vector2(-40, 14);
        view.basketPage.SetActive(false); view.plantingPage.SetActive(false); view.composePage.SetActive(false); view.ownedPage.SetActive(false);
        garden.sheet.SetActive(false); close.transform.SetAsLastSibling();

        EditorUtility.SetDirty(view); EditorUtility.SetDirty(garden); EditorUtility.SetDirty(garden.expansion); EditorUtility.SetDirty(garden.bouquetService);
        Directory.CreateDirectory("Assets/Prefabs/UI"); AssetDatabase.Refresh();
        // This scene-bound sheet prefab retains all internal page/button references. Its NativeGarden
        // and world display still need explicit binding when instantiated in another scene.
        PrefabUtility.SaveAsPrefabAsset(garden.sheet, "Assets/Prefabs/UI/GardenWorkshopSheet.prefab");
        EditorSceneManager.MarkSceneDirty(active); EditorSceneManager.SaveScene(active); AssetDatabase.SaveAssets();
        return "Installed four targeted workshop pages: six global-stock cards, six species choices, 2–3-stem composition, 26 precreated scrollable bouquet cards; original icons, expansion offer and scene models bound. Six existing flower beds and journal untouched. World display must be bound separately.";
    }
}
