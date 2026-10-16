using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GardenWorkshopView : MonoBehaviour
{
    public NativeGarden garden;
    public GameObject basketPage,plantingPage,composePage,ownedPage;
    public Text[] stockTexts,stockNames,plantNames,composeNames;
    public Button[] plantCards,composeCards;
    public Image[] draftFlowers;
    public Text draftText,priceText,vesselText,shapeText,ownedEmpty;
    public Button composeButton,expandButton;
    public Text expansionText;
    public RectTransform ownedContent;
    public GameObject[] ownedCards;
    public Text[] ownedNames,ownedValues;
    public Image[] ownedIcons;
    public Button[] sellBouquetButtons,giftBouquetButtons,displayBouquetButtons;
    public Sprite[] bouquetIcons;
    public string[] speciesIds={"rose","daisy","sunflower","lavender","pansy","tulip"};
    public string[] stockSpeciesIds,plantSpeciesIds,composeSpeciesIds;
    public RectTransform[] qualitySlots;
    public GardenDrawerTouchLayout touchLayout;
    public GardenBouquetDisplay display;
    public int ActiveTab {get;private set;}=-1;
    readonly List<GardenCropSelection> draft=new();string vessel="ribbon",shape="wild";
    GardenCropSelection[] preferred;Button[] qualityButtons;
    Button[] boundPlantCards,boundComposeCards,boundOwnedSell,boundOwnedGift,boundOwnedDisplay;
    UnityEngine.Events.UnityAction[] plantHandlers,composeHandlers,sellHandlers,giftHandlers,displayHandlers;
    public Button[] QualityButtons=>qualityButtons;
    public int DraftCount=>draft.Count;
    public string SelectedVessel=>vessel;
    public string SelectedShape=>shape;
    public string PreferredQuality(int index)=>preferred!=null&&index>=0&&index<preferred.Length?preferred[index]?.quality:null;
    string[] StockIds=>stockSpeciesIds!=null&&stockSpeciesIds.Length>0?stockSpeciesIds:speciesIds;
    string[] PlantIds=>plantSpeciesIds!=null&&plantSpeciesIds.Length>0?plantSpeciesIds:speciesIds;
    string[] ComposeIds=>composeSpeciesIds!=null&&composeSpeciesIds.Length>0?composeSpeciesIds:speciesIds;
    static bool Same(GardenCropSelection a,GardenCropSelection b)=>a!=null&&b!=null&&a.species==b.species&&a.quality==b.quality&&GardenCropSelection.EmptyColor(a.color)==GardenCropSelection.EmptyColor(b.color);
    int Reserved(GardenCropSelection selection){int count=0;foreach(var item in draft)if(Same(item,selection))count++;return count;}
    void Awake()=>RebindCards();
    public void RebindCards()
    {
        Unbind(boundPlantCards,plantHandlers);Unbind(boundComposeCards,composeHandlers);
        Unbind(boundOwnedSell,sellHandlers);Unbind(boundOwnedGift,giftHandlers);Unbind(boundOwnedDisplay,displayHandlers);
        if(preferred==null||preferred.Length!=ComposeIds.Length)preferred=new GardenCropSelection[ComposeIds.Length];
        if(qualityButtons==null||qualityButtons.Length!=ComposeIds.Length)qualityButtons=new Button[ComposeIds.Length];
        Bind(plantCards,i=>()=>ChooseSpecies(i),out boundPlantCards,out plantHandlers);
        Bind(composeCards,i=>()=>AddStem(i),out boundComposeCards,out composeHandlers);
        Bind(sellBouquetButtons,i=>()=>Sell(i),out boundOwnedSell,out sellHandlers);
        Bind(giftBouquetButtons,i=>()=>Gift(i),out boundOwnedGift,out giftHandlers);
        Bind(displayBouquetButtons,i=>()=>ShowOnTable(i),out boundOwnedDisplay,out displayHandlers);
        for(int i=0;i<composeCards.Length;i++)CreateQualityButton(i);
    }
    static void Unbind(Button[] buttons,UnityEngine.Events.UnityAction[] actions){if(buttons==null||actions==null)return;for(int i=0;i<buttons.Length;i++)if(buttons[i])buttons[i].onClick.RemoveListener(actions[i]);}
    static void Bind(Button[] buttons,Func<int,UnityEngine.Events.UnityAction> action,out Button[] bound,out UnityEngine.Events.UnityAction[] handlers)
    {bound=buttons==null?Array.Empty<Button>():(Button[])buttons.Clone();handlers=new UnityEngine.Events.UnityAction[bound.Length];for(int i=0;i<bound.Length;i++){handlers[i]=action(i);if(bound[i])bound[i].onClick.AddListener(handlers[i]);}}
    void CreateQualityButton(int index)
    {
        var host=qualitySlots!=null&&index<qualitySlots.Length&&qualitySlots[index]?qualitySlots[index]:composeCards[index].transform as RectTransform;
        var existing=host.Find("Wybierz jakość");
        if(existing){qualityButtons[index]=existing.GetComponent<Button>();return;}
        var button=new GameObject("Wybierz jakość",typeof(RectTransform),typeof(RoundedGardenPanel),typeof(Button));button.transform.SetParent(host,false);
        var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(host.rect.width,64);
        var image=button.GetComponent<RoundedGardenPanel>();image.color=new Color(.90f,.84f,.70f,.98f);image.radius=12;image.border=1;image.raycastTarget=true;
        qualityButtons[index]=button.GetComponent<Button>();qualityButtons[index].targetGraphic=image;qualityButtons[index].onClick.AddListener(()=>CycleQuality(index));
        button.AddComponent<GardenButtonPress>();
        var label=new GameObject("Jakość",typeof(RectTransform),typeof(Text));label.transform.SetParent(button.transform,false);var text=label.GetComponent<Text>();text.font=composeNames[index].font;text.fontSize=19;text.color=new Color(.36f,.24f,.14f);text.alignment=TextAnchor.MiddleCenter;text.text="Jakość ›";text.raycastTarget=false;
        var labelRect=(RectTransform)label.transform;labelRect.anchorMin=Vector2.zero;labelRect.anchorMax=Vector2.one;labelRect.offsetMin=labelRect.offsetMax=Vector2.zero;
    }
    public void Apply(int tab){ActiveTab=tab;basketPage.SetActive(tab==1);plantingPage.SetActive(tab==5);composePage.SetActive(tab==6);ownedPage.SetActive(tab==7);if(tab==1||tab>=5){garden.dialogue.enabled=false;garden.sheetPortrait.enabled=false;}Refresh();}
    public void Refresh()
    {
        if(garden.state==null)return;
        if(expandButton){expandButton.interactable=garden.expansion&&garden.expansion.CanExpand;expansionText.text=garden.beds.Length>=24?"Działka pełna · 24 rabatki":garden.expansion&&garden.WisdomLevel<garden.expansion.RequiredLevel?"+2 rabatki · od stopnia "+garden.expansion.RequiredLevel:"+2 rabatki · "+(garden.expansion?garden.expansion.Price:40)+" monet";}
        touchLayout?.EnsureStockRows();
        for(int i=0;i<StockIds.Length;i++){
            string id=StockIds[i];int inventory=garden.InventoryCount(id),seeds=garden.SeedCount(id);
            stockNames[i].text=garden.SpeciesName(id);string summary=garden.InventoryQualitySummary(id);
            stockTexts[i].text="Plony: "+inventory+" · Nasiona: "+seeds+(inventory>0?"\n"+summary+(garden.RuleForSpecies(id)!=null?" · "+garden.InventoryValue(id)+" monet":""):"")+
                (!garden.CanGrowSpecies(id)&&seeds>0?"\n"+garden.SpeciesUnlockHint(id):"");
            stockNames[i].transform.parent.gameObject.SetActive(inventory>0||seeds>0||Array.IndexOf(speciesIds,id)>=0);
        }
        for(int i=0;i<PlantIds.Length;i++){
            string id=PlantIds[i];var rule=garden.RuleForSpecies(id);if(rule==null)continue;int seeds=garden.SeedCount(id);bool grow=garden.CanGrowSpecies(id);
            plantNames[i].text=rule.name+"\n"+(grow?(seeds>0?"Nasiona: "+seeds:rule.seedPrice==0?"Nasiona za darmo":"Nasiona: "+rule.seedPrice+" monet"):garden.SpeciesUnlockHint(id));
            plantCards[i].interactable=!garden.state.plants[garden.SelectedBed].planted&&grow;
        }
        for(int i=0;i<ComposeIds.Length;i++){
            string id=ComposeIds[i];var rule=garden.RuleForSpecies(id);if(rule==null)continue;var choices=garden.ProductChoices(id);
            if(preferred!=null&&(preferred[i]==null||!Array.Exists(choices,c=>Same(c,preferred[i]))))preferred[i]=choices.Length>0?choices[0]:null;
            var choice=preferred!=null?preferred[i]:null;int available=choice==null?0:Math.Max(0,garden.ProductCount(choice)-Reserved(choice));
            composeNames[i].text=rule.name+"\n"+(choice==null?"Brak plonów":available+" w koszyku");composeCards[i].interactable=available>0&&draft.Count<3;
            if(qualityButtons!=null&&qualityButtons[i]){qualityButtons[i].interactable=choices.Length>1;qualityButtons[i].GetComponentInChildren<Text>().text=choice==null?"Brak plonów":"Jakość: "+GardenCropInventory.QualityName(choice.quality)+(choices.Length>1?" ›":"");}
        }
        for(int i=0;i<draftFlowers.Length;i++){draftFlowers[i].enabled=i<draft.Count;if(i<draft.Count)draftFlowers[i].sprite=garden.speciesCatalog.Find(draft[i].species).phases[3];}
        var qualityNames=new List<string>();foreach(var stem in draft)qualityNames.Add(GardenCropInventory.QualityName(stem.quality));
        draftText.text=draft.Count==0?"Wybierz 2–3 łodygi. Jakość możesz zmienić na karcie.":draft.Count+"/3 łodygi · "+string.Join(", ",qualityNames);
        bool valid=garden.bouquetService.Preview(draft.ToArray(),out var stems);
        priceText.text="Cena przy sprzedaży: "+(!valid?0:GardenBouquets.Value(new GardenBouquet{stems=stems,vessel=vessel,shape=shape}))+" monet";
        vesselText.text=vessel=="ribbon"?"Wstążka":"Słoik";shapeText.text=shape=="wild"?"Swobodny":"Okrągły";composeButton.interactable=valid&&garden.bouquetService.Owned.Length<GardenBouquets.BasketCapacity;
        var owned=garden.bouquetService.Owned;ownedEmpty.gameObject.SetActive(owned.Length==0);
        for(int i=0;i<ownedCards.Length;i++){ownedCards[i].SetActive(i<owned.Length);if(i>=owned.Length)continue;var bouquet=owned[i];ownedNames[i].text=GardenBouquets.Name(bouquet);ownedValues[i].text=bouquet.value+" monet";ownedIcons[i].sprite=BouquetIcon(bouquet);displayBouquetButtons[i].interactable=garden.bouquetService.DisplayPending.Length<GardenBouquets.LocalTableSlots;}
        var grid=ownedContent.GetComponent<GridLayoutGroup>();int columns=grid?Mathf.Max(1,grid.constraintCount):1;float row=grid?grid.cellSize.y+grid.spacing.y:182;
        ownedContent.sizeDelta=new Vector2(ownedContent.sizeDelta.x,Mathf.Max(280,Mathf.CeilToInt(owned.Length/(float)columns)*row));
        touchLayout?.RefreshStockHeights();
    }
    public Sprite BouquetIcon(GardenBouquet b){int index=(b.vessel=="jar"?2:0)+(b.shape=="round"?1:0);return bouquetIcons[index];}
    public void OpenCompose(){draft.Clear();garden.ShowTab(6);}
    public void OpenOwned(){garden.ShowTab(7);}
    public void OpenBasket(){garden.ShowTab(1);}
    public void ChooseSpecies(int index){if(garden.ChangeSelectedSpecies(PlantIds[index]))garden.CloseSheet();}
    public void AddStem(int index){if(draft.Count>=3||preferred==null)return;var choice=preferred[index];if(choice==null||Reserved(choice)>=garden.ProductCount(choice))return;draft.Add(new GardenCropSelection(choice.species,choice.quality,choice.color));Refresh();}
    public void CycleQuality(int index){var choices=garden.ProductChoices(ComposeIds[index]);if(choices.Length<2)return;int current=Array.FindIndex(choices,c=>Same(c,preferred[index]));preferred[index]=choices[(current+1)%choices.Length];Refresh();}
    public void UndoStem(){if(draft.Count>0)draft.RemoveAt(draft.Count-1);Refresh();}
    public void ToggleVessel(){vessel=vessel=="ribbon"?"jar":"ribbon";Refresh();}
    public void ToggleShape(){shape=shape=="wild"?"round":"wild";Refresh();}
    public void Compose(){var result=garden.bouquetService.Create(draft.ToArray(),vessel,shape);if(!result.ok){garden.Status("Wybierz 2–3 dostępne łodygi z koszyka.");return;}draft.Clear();garden.Status("Ułożono bukiet. Możesz go sprzedać, podarować lub postawić.");garden.ShowTab(7);}
    public void Expand(){if(garden.expansion.Expand()){garden.Status(garden.expansion.LastResult);garden.CloseSheet();garden.SelectBed(garden.beds.Length-2);}else garden.Status(garden.expansion.LastResult);Refresh();}
    public void Sell(int index){var owned=garden.bouquetService.Owned;if(index>=owned.Length)return;var r=garden.bouquetService.Sell(owned[index].id);if(r.ok)garden.Status("Sprzedano bukiet za "+r.coins+" monet.");Refresh();}
    public void Gift(int index){var owned=garden.bouquetService.Owned;if(index>=owned.Length)return;Sprite icon=BouquetIcon(owned[index]);var r=garden.bouquetService.GiftHalina(owned[index].id);if(!r.ok)return;garden.CloseSheet();garden.Status("Bukiet dla Haliny. Dziękuje za pamięć.");garden.StartCoroutine(GiftFlight(icon));Refresh();}
    IEnumerator GiftFlight(Sprite icon){var o=new GameObject("Prezent dla sąsiadki",typeof(RectTransform),typeof(Image));o.transform.SetParent(garden.hud.transform,false);var img=o.GetComponent<Image>();img.sprite=icon;img.preserveAspect=true;img.raycastTarget=false;var r=(RectTransform)o.transform;r.sizeDelta=new Vector2(68,68);var canvas=(RectTransform)garden.hud.transform;Vector2 start=canvas.InverseTransformPoint(garden.journal.basketButton.transform.position);RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,garden.gardenCamera.WorldToScreenPoint(garden.halina.position+Vector3.up),garden.hud.worldCamera,out var end);for(float t=0;t<.8f;t+=Time.deltaTime){float k=t/.8f;r.anchoredPosition=Vector2.Lerp(start,end,k)+Vector2.up*Mathf.Sin(k*Mathf.PI)*85;r.localScale=Vector3.one*Mathf.Lerp(1,.65f,k);yield return null;}garden.halinaAnimator.SetTrigger("Greet");Destroy(o);}
    public void ShowOnTable(int index){var owned=garden.bouquetService.Owned;if(index>=owned.Length)return;var r=garden.bouquetService.AddToExhibition(owned[index].id);if(r.ok){display?.Refresh();garden.CloseSheet();garden.Status("Bukiet stoi na stole. Możesz go później zabrać.");}Refresh();}
    public void TakeFromTable(){var result=garden.bouquetService.CancelExhibition();if(result.ok){display?.Refresh();garden.Status("Bukiety wróciły ze stołu do koszyka.");}Refresh();}
}
