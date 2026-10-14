using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>Upgrade existing source UI in Edit Mode. No gameplay, save, original art or flower changes.</summary>
public static class InstallGardenDrawerTouch
{
    static T Component<T>(GameObject owner) where T:Component=>owner.GetComponent<T>()??Undo.AddComponent<T>(owner);
    static RectTransform Node(string name,Transform parent)
    {var existing=parent.Find(name) as RectTransform;if(existing)return existing;var obj=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(obj,"Czytelna pracownia");obj.transform.SetParent(parent,false);return obj.transform as RectTransform;}
    static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static ScrollRect Scroll(string name,Transform page,bool stock=false)
    {
        var root=Node(name,page);root.SetAsFirstSibling();var scroll=Component<ScrollRect>(root.gameObject);
        scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.inertia=true;scroll.scrollSensitivity=38;
        var viewport=Node("Viewport",root);Stretch(viewport);var image=Component<Image>(viewport.gameObject);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
        Component<RectMask2D>(viewport.gameObject);
        var content=Node("Content",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(0,100);
        var fit=Component<ContentSizeFitter>(content.gameObject);fit.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        if(stock){var group=Component<VerticalLayoutGroup>(content.gameObject);group.spacing=8;group.childControlWidth=group.childControlHeight=true;group.childForceExpandHeight=false;group.childForceExpandWidth=true;group.padding=new RectOffset(0,0,0,0);}
        else{var group=Component<GridLayoutGroup>(content.gameObject);group.spacing=new Vector2(12,12);group.constraint=GridLayoutGroup.Constraint.FixedColumnCount;group.constraintCount=2;group.childAlignment=TextAnchor.UpperCenter;group.cellSize=new Vector2(222,184);}
        scroll.viewport=viewport;scroll.content=content;return scroll;
    }
    static RectTransform Find(Transform parent,string name)=>parent.GetComponentsInChildren<RectTransform>(true).Single(r=>r.name==name);
    static Text CloneText(GameObject card,Text template)=>card.GetComponentsInChildren<Text>(true).Single(t=>t.name==template.name);
    static GameObject Clone(GameObject template,Transform parent,string name){var obj=UnityEngine.Object.Instantiate(template,parent,false);obj.name=name;Undo.RegisterCreatedObjectUndo(obj,"Źródłowa karta gatunku");return obj;}
    static void SourceIcon(GameObject card,Sprite sprite){foreach(var image in card.GetComponentsInChildren<Image>(true))if(image.sprite){image.sprite=sprite;image.enabled=sprite;}}
    static void Caption(Text text,int font=19){text.fontSize=font;text.resizeTextForBestFit=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;text.raycastTarget=false;}
    static Dictionary<string,int> Indices(string[] ids){var map=new Dictionary<string,int>();for(int i=0;i<ids.Length;i++)map[ids[i]]=i;return map;}
    static void Parent(Transform child,Transform parent){Undo.SetTransformParent(child,parent,"Układ kart pracowni");child.localRotation=Quaternion.identity;child.localScale=Vector3.one;}

    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before upgrading workshop UI.");
        var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity")throw new InvalidOperationException("Open the existing sprite garden.");
        var garden=UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include).Single(g=>g.gameObject.scene==scene);
        var view=garden.workshop;var shop=garden.sheet.GetComponent<GardenSeedShop>();
        if(!view||!shop||!garden.safeArea)throw new InvalidOperationException("Existing workshop, shop and safe area are required.");
        var flowers=garden.beds.SelectMany(b=>b.flowers).Select(f=>new{f,f.sprite,f.enabled,p=f.transform.localPosition,s=f.transform.localScale,r=f.transform.localRotation}).ToArray();
        var originalButtons=garden.hud.GetComponentsInChildren<Button>(true);var callbacks=originalButtons.Select(b=>b.onClick.GetPersistentEventCount()).ToArray();
        var ground=garden.SupportedGroundSpecies();if(ground.Length!=30)throw new InvalidOperationException("Install the exact30 source ground catalog first.");
        var composition=garden.speciesCatalog.entries.Where(e=>e?.rule!=null&&garden.IsBouquetSpecies(e.rule.id)).ToArray();if(composition.Length==0)throw new InvalidOperationException("Source bouquet groups are missing.");
        var audio=garden.GetComponent<GardenAudioFeedback>();if(!audio)throw new InvalidOperationException("Install the source audio component before binding its shop switch.");
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.RecordObjects(garden.hud.GetComponentsInChildren<RectTransform>(true),"Przewijana pracownia");
        Undo.RecordObject(view,"Powiązania źródłowych kart");Undo.RecordObject(shop,"Źródłowy katalog sklepu");
        var layout=Component<GardenDrawerTouchLayout>(garden.gameObject);Undo.RecordObject(layout,"Responsywna pracownia");layout.garden=garden;layout.workshop=view;layout.shop=shop;layout.sheet=garden.sheet.transform as RectTransform;view.touchLayout=layout;
        Stretch(view.basketPage.transform.parent as RectTransform);
        foreach(var page in new[]{view.basketPage,view.plantingPage,view.composePage,view.ownedPage})Stretch(page.transform as RectTransform);
        layout.basketScroll=Scroll("Koszyk · przewijane zasoby",view.basketPage.transform,true);
        layout.plantingScroll=Scroll("Sadzenie · przewijane gatunki",view.plantingPage.transform);
        layout.composeScroll=Scroll("Układanie · przewijane łodygi",view.composePage.transform);
        layout.shopScroll=Scroll("Sklep · przewijane nasiona",shop.content.transform);
        // This drawer is inactive in Edit Mode; its existing scroll must still be found.
        layout.ownedScroll=view.ownedContent.GetComponentInParent<ScrollRect>(true);
        if(!layout.ownedScroll)throw new InvalidOperationException("Existing owned bouquet scroll is missing.");
        view.stockSpeciesIds=view.stockSpeciesIds!=null&&view.stockSpeciesIds.Length>0?view.stockSpeciesIds:(string[])view.speciesIds.Clone();
        for(int i=0;i<view.stockNames.Length;i++){var row=view.stockNames[i].transform.parent;Parent(row,layout.basketScroll.content);Component<LayoutElement>(row.gameObject);Caption(view.stockNames[i],20);Caption(view.stockTexts[i],18);view.stockTexts[i].verticalOverflow=VerticalWrapMode.Overflow;}
        layout.stockTemplate=view.stockNames[0].transform.parent as RectTransform;

        var oldPlantIds=view.plantSpeciesIds!=null&&view.plantSpeciesIds.Length>0?view.plantSpeciesIds:view.speciesIds;var plantMap=Indices(oldPlantIds);
        var oldPlantCards=view.plantCards;var oldPlantNames=view.plantNames;var plantCards=new List<Button>();var plantNames=new List<Text>();
        foreach(var visual in ground){string id=visual.rule.id;GameObject card;Text label;
            if(plantMap.TryGetValue(id,out int index)){card=oldPlantCards[index].gameObject;label=oldPlantNames[index];}
            else{card=Clone(oldPlantCards[0].gameObject,layout.plantingScroll.content,"Wybierz · "+id);label=CloneText(card,oldPlantNames[0]);SourceIcon(card,visual.seedPacket);}
            Parent(card.transform,layout.plantingScroll.content);Caption(label);plantCards.Add(card.GetComponent<Button>());plantNames.Add(label);
        }
        view.plantSpeciesIds=ground.Select(e=>e.rule.id).ToArray();view.plantCards=plantCards.ToArray();view.plantNames=plantNames.ToArray();

        var oldComposeIds=view.composeSpeciesIds!=null&&view.composeSpeciesIds.Length>0?view.composeSpeciesIds:view.speciesIds;var composeMap=Indices(oldComposeIds);
        var oldComposeCards=view.composeCards;var oldComposeNames=view.composeNames;var composeCards=new List<Button>();var composeNames=new List<Text>();var slots=new List<RectTransform>();var shells=new List<RectTransform>();
        foreach(var visual in composition){string id=visual.rule.id;GameObject card;Text label;
            if(composeMap.TryGetValue(id,out int index)){card=oldComposeCards[index].gameObject;label=oldComposeNames[index];}
            else{card=Clone(oldComposeCards[0].gameObject,layout.composeScroll.content,"Łodyga · "+id);label=CloneText(card,oldComposeNames[0]);SourceIcon(card,visual.phases[3]);}
            var shell=Node("Łodyga · pola dotyku · "+id,layout.composeScroll.content);Parent(card.transform,shell);card.transform.SetAsFirstSibling();Caption(label);
            var slot=Node("Pole jakości",shell);slot.sizeDelta=new Vector2(206,64);
            composeCards.Add(card.GetComponent<Button>());composeNames.Add(label);slots.Add(slot);shells.Add(shell);
        }
        view.composeSpeciesIds=composition.Select(e=>e.rule.id).ToArray();view.composeCards=composeCards.ToArray();view.composeNames=composeNames.ToArray();view.qualitySlots=slots.ToArray();layout.stemShells=shells.ToArray();

        var oldShopIds=shop.speciesIds!=null&&shop.speciesIds.Length==shop.cards.Length?shop.speciesIds:view.speciesIds;var shopMap=Indices(oldShopIds);
        var oldShopCards=shop.cards;var oldShopStocks=shop.stockLabels;var oldShopPrices=shop.priceLabels;var oldShopBadges=shop.priceBadges;
        var shopCards=new List<Button>();var shopStocks=new List<Text>();var shopPrices=new List<Text>();var shopBadges=new List<Image>();var titles=new List<Text>();
        foreach(var visual in ground){string id=visual.rule.id;GameObject card;Text stock,price;Image badge;
            if(shopMap.TryGetValue(id,out int index)){card=oldShopCards[index].gameObject;stock=oldShopStocks[index];price=oldShopPrices[index];badge=oldShopBadges[index];}
            else{card=Clone(oldShopCards[0].gameObject,layout.shopScroll.content,"Nasiona · "+id);stock=CloneText(card,oldShopStocks[0]);price=CloneText(card,oldShopPrices[0]);badge=price.transform.parent.GetComponent<Image>();SourceIcon(card,visual.seedPacket);}
            Parent(card.transform,layout.shopScroll.content);var title=card.GetComponentsInChildren<Text>(true).Single(t=>t.transform.parent==card.transform&&t!=stock);
            Caption(title,20);Caption(stock,18);Caption(price,19);shopCards.Add(card.GetComponent<Button>());shopStocks.Add(stock);shopPrices.Add(price);shopBadges.Add(badge);titles.Add(title);
        }
        shop.speciesIds=ground.Select(e=>e.rule.id).ToArray();shop.cards=shopCards.ToArray();shop.stockLabels=shopStocks.ToArray();shop.priceLabels=shopPrices.ToArray();shop.priceBadges=shopBadges.ToArray();shop.nameLabels=titles.ToArray();layout.shopTitles=titles.ToArray();
        layout.headers=new[]{Find(view.basketPage.transform,"Koszyk · globalne zasoby · nagłówek"),Find(view.plantingPage.transform,"Sadzenie · wybór gatunku · nagłówek"),Find(view.composePage.transform,"Układanie · wybór łodyg · nagłówek"),Find(view.ownedPage.transform,"Bukiety · własne dzieła · nagłówek"),Find(shop.content.transform,"Nagłówek sklepu")};
        layout.hints=new[]{Find(view.basketPage.transform,"Koszyk · globalne zasoby · wskazówka"),Find(view.plantingPage.transform,"Sadzenie · wybór gatunku · wskazówka"),Find(view.ownedPage.transform,"Bukiety · własne dzieła · wskazówka")};
        layout.basketCompose=Find(view.basketPage.transform,"Otwórz układanie");layout.basketOwned=Find(view.basketPage.transform,"Otwórz bukiety");layout.sale=garden.sellButton.transform as RectTransform;layout.basketBack=Find(view.basketPage.transform,"Z koszyka do ogrodu");layout.plantBack=Find(view.plantingPage.transform,"Z sadzenia do ogrodu");
        layout.vessel=view.vesselText.transform.parent as RectTransform;layout.shape=view.shapeText.transform.parent as RectTransform;layout.undo=Find(view.composePage.transform,"Cofnij łodygę");layout.compose=view.composeButton.transform as RectTransform;layout.ownedBack=Find(view.ownedPage.transform,"Z bukietów do koszyka");layout.takeBack=Find(view.ownedPage.transform,"Zabierz wystawione bukiety");
        layout.closeButton=garden.sheet.GetComponentsInChildren<Button>(true).Single(b=>b.GetComponentInChildren<Text>(true)?.text=="×").transform as RectTransform;
        var sound=Node("Dźwięk · ustawienie",shop.content.transform);var soundGraphic=Component<RoundedGardenPanel>(sound.gameObject);soundGraphic.color=new Color(.98f,.94f,.84f);soundGraphic.radius=12;soundGraphic.border=2;soundGraphic.raycastTarget=true;
        var soundControl=Component<Button>(sound.gameObject);soundControl.targetGraphic=soundGraphic;Component<GardenButtonPress>(sound.gameObject);
        if(soundControl.onClick.GetPersistentEventCount()==0)UnityEditor.Events.UnityEventTools.AddPersistentListener(soundControl.onClick,audio.ToggleSound);
        var soundCaption=Node("Podpis dźwięku",sound);Stretch(soundCaption);var soundText=Component<Text>(soundCaption.gameObject);soundText.font=garden.dialogue.font;soundText.fontSize=20;soundText.color=garden.dialogue.color;soundText.text="Dźwięk: włączony";soundText.alignment=TextAnchor.MiddleCenter;soundText.raycastTarget=false;
        Undo.RecordObject(audio,"Źródłowy przełącznik dźwięku");audio.soundLabel=soundText;layout.soundButton=sound;
        foreach(var label in view.ownedNames)Caption(label,20);foreach(var label in view.ownedValues)Caption(label,19);
        foreach(var button in view.sellBouquetButtons.Concat(view.giftBouquetButtons).Concat(view.displayBouquetButtons)){var label=button.GetComponentInChildren<Text>(true);Caption(label,19);}
        var wisdom=Node("Mądrość · stopień i postęp",shop.content.transform);var wisdomText=Component<Text>(wisdom.gameObject);wisdomText.font=garden.dialogue.font;wisdomText.fontSize=18;wisdomText.color=garden.dialogue.color;wisdomText.alignment=TextAnchor.MiddleCenter;wisdomText.raycastTarget=false;layout.wisdomLabel=wisdomText;
        var track=Node("Mądrość · pasek",shop.content.transform);var trackImage=Component<RoundedGardenPanel>(track.gameObject);trackImage.color=new Color(.90f,.84f,.70f);trackImage.radius=3;trackImage.border=0;trackImage.raycastTarget=false;var fill=Node("Postęp",track);var fillImage=Component<RoundedGardenPanel>(fill.gameObject);fillImage.color=new Color(.70f,.82f,.46f);fillImage.radius=3;fillImage.border=0;fillImage.raycastTarget=false;layout.wisdomTrack=track;layout.wisdomFill=fill;
        layout.LayoutNow();garden.GetComponent<GardenHudFocus>()?.KeepPersistentUiAboveDrawers();
        for(int i=0;i<flowers.Length;i++){var old=flowers[i];if(!old.f||old.f.sprite!=old.sprite||old.f.enabled!=old.enabled||old.f.transform.localPosition!=old.p||old.f.transform.localScale!=old.s||old.f.transform.localRotation!=old.r)throw new InvalidOperationException("Accepted flower changed during UI install.");}
        for(int i=0;i<originalButtons.Length;i++)if(originalButtons[i].onClick.GetPersistentEventCount()!=callbacks[i])throw new InvalidOperationException("Source button callback changed.");
        foreach(var value in garden.hud.GetComponentsInChildren<Component>(true))if(value is RectTransform||value is Text||value is ScrollRect||value is LayoutGroup||value is ContentSizeFitter)EditorUtility.SetDirty(value);
        EditorUtility.SetDirty(layout);EditorUtility.SetDirty(view);EditorUtility.SetDirty(shop);EditorUtility.SetDirty(audio);EditorUtility.SetDirty(soundControl);Undo.CollapseUndoOperations(undo);EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save source drawer UI.");
        return "Saved source drawer touch port:30 ground planting/store cards, "+composition.Length+" bouquet species, distinct quality64 rows, scroll + fixed64 actions, stock preserves gifts without artwork, Wisdom source title/progress. Flower instances and original callbacks preserved; actual540/390 inner-pointer QA still required.";
    }
}
