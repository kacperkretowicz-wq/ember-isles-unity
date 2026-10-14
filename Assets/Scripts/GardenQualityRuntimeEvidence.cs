#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Opt-in native action/UI integration on the Editor's explicitly isolated profile only.</summary>
public sealed class GardenQualityRuntimeEvidence : MonoBehaviour
{
    [Serializable] public sealed class Result { public bool passed; public int checks; public string[] evidence, errors; }
    public string outputDirectory;
    public bool Finished {get;private set;}
    NativeGarden garden; string backup; bool restored;
    readonly List<string> evidence=new();readonly List<string> errors=new();
    Vector3[] positions,scales;int plantedEvents,wateredEvents,harvestedEvents;
    void Check(bool ok,string text){evidence.Add((ok?"PASS ":"FAIL ")+text);if(!ok)throw new InvalidOperationException(text);}
    void Click(Button button)
    {
        Check(button&&button.gameObject.activeInHierarchy&&button.interactable,"The actual UI button is available: "+(button?button.name:"missing"));
        Reveal(button);
        var data=new PointerEventData(EventSystem.current){position=garden.gardenCamera.WorldToScreenPoint(button.transform.position),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"UI raycast reaches the actual button: "+button.name);
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static void Reveal(Button button)
    {
        Canvas.ForceUpdateCanvases();var scroll=button.GetComponentInParent<ScrollRect>();if(!scroll||!scroll.viewport||!scroll.content)return;
        var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,button.transform);var position=scroll.content.anchoredPosition;
        position.y=Mathf.Clamp(position.y+scroll.viewport.rect.center.y-bounds.center.y,0,Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height));scroll.StopMovement();scroll.content.anchoredPosition=position;Canvas.ForceUpdateCanvases();
    }
    IEnumerator Start()
    {
        var flow=Run();
        while(true){bool next=false;object wait=null;Exception failure=null;try{next=flow.MoveNext();if(next)wait=flow.Current;}catch(Exception error){failure=error;}
            if(failure!=null){errors.Add(failure.GetType().Name+": "+failure.Message);break;}if(!next)break;yield return wait;}
        try{Restore();}catch(Exception error){errors.Add("Restore: "+error.Message);}
        if(!string.IsNullOrEmpty(outputDirectory)){
            Directory.CreateDirectory(outputDirectory);File.WriteAllText(Path.Combine(outputDirectory,"quality-runtime.json"),JsonUtility.ToJson(new Result{passed=errors.Count==0,checks=evidence.Count,evidence=evidence.ToArray(),errors=errors.ToArray()},true));
        }
        Finished=true;Debug.Log((errors.Count==0?"GARDEN_QUALITY_RUNTIME_PASS ":"GARDEN_QUALITY_RUNTIME_FAIL ")+evidence.Count);
    }
    IEnumerator Run()
    {
        garden=FindAnyObjectByType<NativeGarden>();if(!garden)throw new InvalidOperationException("No running native garden.");
#if UNITY_EDITOR
        string requested=UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,"");
        string normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");
        if(string.IsNullOrWhiteSpace(requested)||!Path.IsPathRooted(requested)||
            !string.Equals(Path.GetFullPath(requested),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase)||
            string.Equals(Path.GetFullPath(normal),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Native quality evidence requires a separate Editor SessionState profile.");
#else
        throw new InvalidOperationException("Native quality evidence runs only in the Editor.");
#endif
        Check(true,"The running garden uses the explicitly isolated Editor profile, never the user's AppData profile.");
        backup=JsonUtility.ToJson(garden.state);garden.Planted+=OnPlanted;garden.Watered+=OnWatered;garden.Harvested+=OnHarvested;
        var reaction=garden.GetComponent<GardenActionReactions>();
        Check(reaction&&reaction.Capacity==6,"Native action feedback is connected with a fixed six-effect pool.");
        int feedbackBefore=reaction.PlayedCount;yield return null;int pooledRoots=ReactionRoots();
        Check(pooledRoots==6,"All six reusable native feedback objects exist before actions.");
        positions=new Vector3[garden.beds.Length];scales=new Vector3[garden.beds.Length];for(int i=0;i<positions.Length;i++){positions[i]=garden.beds[i].root.position;scales[i]=garden.beds[i].flowers[0].transform.localScale;}
        garden.CloseSheet();if(garden.IsRaining)garden.ToggleWeather();garden.ResetState();garden.state.seed=31;
        garden.state.plants[0].planted=false;garden.state.plants[0].growth=0;garden.state.coins=0;garden.AddSeeds("rose",1);garden.RefreshState();garden.SelectBed(0);
        Click(garden.harvestButton);
        Check(garden.state.plants[0].planted&&garden.state.plants[0].careTracked&&garden.state.plants[0].cycleId==7&&garden.SeedCount("rose")==0&&garden.state.coins==0&&plantedEvents==1,
            "The actual plant action consumes an owned seed at zero coins and begins the persisted source RNG cycle 7.");
        Check(reaction.PlayedCount==feedbackBefore+1,"Successful native planting plays one feedback response.");
        Click(garden.waterButton);yield return new WaitForSeconds(1.8f);
        Check(!garden.IsWorking&&garden.state.plants[0].watered==1&&garden.state.plants[0].moisture>49&&wateredEvents==1,
            "The actual watering action records care, raises moisture and emits success after its animation.");
        Check(reaction.PlayedCount==feedbackBefore+2,"Completed native watering plays one additional feedback response.");
        // Prepare only the fixture's near-mature crop and elapsed anchor. NativeGarden's
        // real clock/presentation still perform the actual final growth and harvest.
        garden.state.plants[0].growth=.9998f;garden.state.clock.lastSimAtMs=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-5000;garden.RefreshState();
        Check(garden.state.plants[0].growth==1&&garden.state.plants[0].stressTotal<1&&garden.harvestButton.interactable,
            "An actual saved-clock cultivation step matures a cared-for fixture crop and enables the real harvest button.");
        Click(garden.harvestButton);yield return new WaitForSeconds(.18f);
        Check(reaction.PlayedCount==feedbackBefore+3&&reaction.ActiveCount>0,"Successful native harvest shows an active feedback response in its first frames.");
        Capture("Zbior_018.png");yield return new WaitForSeconds(.32f);Capture("Zbior_050.png");yield return new WaitForSeconds(1.1f);
        Check(reaction.ActiveCount==0&&reaction.Capacity==6&&ReactionRoots()==pooledRoots,"Native feedback cleans up after 1.6 seconds and reuses its fixed pool without extra objects.");
        // Independent actual JS vector: seed31/cycle7/rose/stress<1 -> count3,grand,27 per unit.
        Check(garden.LastHarvest.count==3&&garden.LastHarvestQuality=="grand"&&garden.InventoryCount("rose")==3&&garden.InventoryValue("rose")==81&&harvestedEvents==1,
            "Actual native harvest matches the independent JS vector: three grand roses, worth 81, with one success event.");
        garden.AddProducts("rose",1);garden.workshop.OpenBasket();yield return new WaitForSeconds(.3f);
        int roseStock=Array.IndexOf(garden.workshop.stockSpeciesIds??garden.workshop.speciesIds,"rose");
        Check(roseStock>=0&&garden.workshop.stockTexts[roseStock].text.Contains("Okazałe ×3")&&garden.workshop.stockTexts[roseStock].text.Contains("97 monet"),
            "The real basket row presents plain/grand ownership and the actual combined value of 97.");
        garden.workshop.OpenCompose();yield return new WaitForSeconds(.3f);
        int roseCompose=Array.IndexOf(garden.workshop.composeSpeciesIds??garden.workshop.speciesIds,"rose");var quality=garden.workshop.QualityButtons[roseCompose];Click(quality);
        Check(garden.workshop.PreferredQuality(roseCompose)=="grand"&&quality.GetComponentInChildren<Text>().text.IndexOf("okazały",StringComparison.OrdinalIgnoreCase)>=0,"The real quality selector chooses grand crops on the composition card.");
        Click(garden.workshop.composeCards[roseCompose]);Click(garden.workshop.composeCards[roseCompose]);garden.workshop.ToggleVessel();garden.workshop.ToggleShape();
        Check(garden.workshop.priceText.text.Contains("89 monet"),"The real preview prices two selected grand roses in a round jar at the source value 89.");
        Click(garden.workshop.composeButton);yield return new WaitForSeconds(.4f);
        var bouquet=garden.bouquetService.Owned[0];
        Check(bouquet.value==89&&bouquet.stems.Length==2&&bouquet.stems[0].quality=="grand"&&bouquet.stems[1].quality=="grand"&&garden.InventoryCount("rose")==2,
            "Actual composition consumes exactly the previewed grand stems and preserves the plain and remaining grand crop.");
        var repository=new GardenSaveRepository(garden.SaveProfilePath);var saved=repository.Load();
        Check(saved!=null&&saved.bouquets.owned[0].value==89&&saved.bouquets.owned[0].stems[0].quality=="grand"&&saved.plants[0].cycleId==7&&saved.stock[0].inventory==2,
            "The actual native profile persists source crop identity, lot quantities and the quality-bearing bouquet.");
        garden.AddProducts("rose",1);garden.state.neighborOrders.current=new GardenNeighborOrder{id=garden.state.neighborOrders.seq,kind="plant",itemId="rose",count=2,reward=53,createdAt=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()};
        garden.RefreshState();garden.ShowTab(4);yield return new WaitForSeconds(.3f);int coins=garden.state.coins;Click(garden.journal.fulfillButton);
        Check(garden.state.coins==coins+53&&garden.InventoryCount("rose")==1&&garden.ProductCount(new GardenCropSelection("rose","grand",null))==1,
            "The real Halina fulfillment consumes the two cheaper plain roses, preserves grand ownership and pays exactly 53 once.");
        yield return new WaitForSeconds(1.3f);garden.workshop.OpenBasket();yield return new WaitForSeconds(.3f);coins=garden.state.coins;Click(garden.sellButton);
        Check(garden.state.coins==coins+27&&garden.InventoryCount("rose")==0&&garden.SeedCount("rose")==0,
            "The actual basket sale pays the remaining grand unit price 27, consumes it once and leaves seeds unchanged.");
        yield return new WaitForSeconds(1.3f);coins=garden.state.coins;Click(garden.sellButton);
        Check(garden.state.coins==coins&&garden.ActiveRewardFlights==0,"Selling the empty real basket cannot duplicate income or leave pending reward flights.");
        saved=repository.Load();Check(saved!=null&&saved.stock[0].inventory==0&&saved.stock[0].lots.Length==0&&saved.bouquets.owned[0].stems[0].quality=="grand",
            "The final actual save has no sold crops and retains the independently owned quality-bearing bouquet.");
        for(int i=0;i<positions.Length;i++)Check(garden.beds[i].root.position==positions[i]&&garden.beds[i].flowers[0].transform.localScale==scales[i],
            "Accepted flower position and scale remain intact for bed "+i);
    }
    void OnPlanted(int _) => plantedEvents++;
    void OnWatered(int _) => wateredEvents++;
    void OnHarvested(int _,int __) => harvestedEvents++;
    int ReactionRoots(){int count=0;foreach(Transform child in garden.transform)if(child.name.StartsWith("Odpowiedź rabatki",StringComparison.Ordinal))count++;return count;}
    void Capture(string name)
    {
        if(string.IsNullOrEmpty(outputDirectory))return;Directory.CreateDirectory(outputDirectory);
        var camera=garden.gardenCamera;var previous=camera.targetTexture;var previousActive=RenderTexture.active;
        var target=new RenderTexture(540,960,24);var pixels=new Texture2D(540,960,TextureFormat.RGBA32,false);
        try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,540,960),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,name),pixels.EncodeToPNG());}
        finally{camera.targetTexture=previous;RenderTexture.active=previousActive;target.Release();Destroy(target);Destroy(pixels);}
    }
    void Restore()
    {
        if(restored||garden==null||backup==null)return;
        garden.Planted-=OnPlanted;garden.Watered-=OnWatered;garden.Harvested-=OnHarvested;
        garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.RefreshState();garden.CloseSheet();restored=true;
    }
    void OnDestroy(){if(!Finished)Restore();}
}
#endif
