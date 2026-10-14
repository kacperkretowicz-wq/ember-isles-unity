#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Opt-in actual action/Chronicle progression gate on the explicitly isolated Editor profile.</summary>
public sealed class GardenProgressionRuntimeEvidence:MonoBehaviour
{
    [Serializable] public sealed class Result{public bool passed;public int checks;public string[] evidence,errors;}
    public string outputDirectory;
    public bool Finished{get;private set;}
    public bool Passed{get;private set;}
    public string Failure{get;private set;}
    NativeGarden garden;string originalJson;bool restored;readonly List<string> evidence=new(),errors=new();readonly Dictionary<string,byte[]> normalFiles=new();Vector3[] positions,scales;
    void Check(bool ok,string text){evidence.Add((ok?"PASS ":"FAIL ")+text);if(!ok)throw new InvalidOperationException(text);}
    void Click(Button button){Check(button&&button.gameObject.activeInHierarchy&&button.interactable,"Actual action button is interactable: "+(button?button.name:"missing"));var data=new PointerEventData(EventSystem.current){position=garden.gardenCamera.WorldToScreenPoint(button.transform.position),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Native UI raycast reaches "+button.name);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);}
    static bool Same(byte[] a,byte[] b){if(a==null||b==null)return a==b;if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
    IEnumerator Start()
    {
        var flow=Run();while(true){bool next=false;object wait=null;Exception problem=null;try{next=flow.MoveNext();if(next)wait=flow.Current;}catch(Exception error){problem=error;}if(problem!=null){errors.Add(problem.GetType().Name+": "+problem.Message);break;}if(!next)break;yield return wait;}
        try{Restore();foreach(var item in normalFiles)Check(Same(item.Value,File.Exists(item.Key)?File.ReadAllBytes(item.Key):null),"Normal player profile-family bytes/existence were never modified: "+Path.GetFileName(item.Key));}catch(Exception error){errors.Add("Restore/isolation: "+error.Message);}
        Passed=errors.Count==0;Failure=Passed?null:string.Join("; ",errors);Finished=true;if(!string.IsNullOrEmpty(outputDirectory)){Directory.CreateDirectory(outputDirectory);File.WriteAllText(Path.Combine(outputDirectory,"progression-runtime.json"),JsonUtility.ToJson(new Result{passed=Passed,checks=evidence.Count,evidence=evidence.ToArray(),errors=errors.ToArray()},true));}Debug.Log((Passed?"GARDEN_PROGRESSION_RUNTIME_PASS ":"GARDEN_PROGRESSION_RUNTIME_FAIL ")+evidence.Count);
    }
    IEnumerator Run()
    {
        garden=FindAnyObjectByType<NativeGarden>();Check(garden&&garden.story&&garden.journal&&garden.speciesCatalog,"Real garden, Chronicle and retained catalog are installed.");
        string requested=UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,""),normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");Check(!string.IsNullOrWhiteSpace(requested)&&Path.IsPathRooted(requested)&&string.Equals(Path.GetFullPath(requested),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase)&&!string.Equals(Path.GetFullPath(normal),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase),"Actual runtime progression uses only the separately selected Editor fixture profile.");
        foreach(string suffix in new[]{"",".bak",".tmp"}){string path=normal+suffix;normalFiles[path]=File.Exists(path)?File.ReadAllBytes(path):null;}
        Check(!garden.IsWorking&&garden.ActiveRewardFlights==0,"No real action or currency flight is pending before fixture preparation.");originalJson=JsonUtility.ToJson(garden.state);garden.CloseSheet();garden.ResetState();garden.state.wisdom=28;garden.state.carePoints=0;garden.state.coins=0;garden.state.progression=new GardenProgressionState{initialized=true,celebrated=1};garden.state.plants[0].planted=false;garden.state.plants[0].growth=0;garden.AddSeeds("rose",1);garden.RefreshState();garden.SelectBed(0);
        positions=new Vector3[garden.beds.Length];scales=new Vector3[garden.beds.Length];for(int i=0;i<positions.Length;i++){positions[i]=garden.beds[i].root.position;scales[i]=garden.beds[i].flowers[0].transform.localScale;}
        Check(garden.TotalWisdomPoints==28&&garden.WisdomLevel==1&&garden.waterLabel.text=="1"&&!garden.IsSpeciesUnlocked("basil")&&garden.SupportedGroundSpecies().Length==30,"At 28 points the real star shows level one; basil remains locked and exactly thirty supported crops are exposed.");
        Click(garden.harvestButton);yield return new WaitForSeconds(1.2f);
        Check(garden.state.plants[0].planted&&garden.SeedCount("rose")==0&&garden.TotalWisdomPoints==30&&garden.WisdomLevel==2&&garden.waterLabel.text=="2"&&garden.WisdomTitle=="Cierpliwa Sadowniczka","Actual planting consumes the owned seed and adds two points, crossing the source level-two threshold.");
        Check(garden.state.coins==10&&garden.SeedCount("basil")==1&&garden.CanGrowSpecies("basil")&&garden.state.progression.celebrated==2&&garden.ActiveRewardFlights==0,"Source level-two award pays ten coins once, gives one owned basil seed and opens the real crop without adding beds.");
        garden.RefreshState();garden.CheckProgression();Check(garden.state.coins==10&&garden.SeedCount("basil")==1,"Repeated native refresh/check cannot duplicate the actual level award.");
        garden.state.plants[3].planted=false;garden.state.plants[3].growth=0;garden.state.coins=0;garden.SelectBed(3);garden.RefreshState();Check(garden.ChangeSelectedSpecies("basil"),"An actually unlocked basil can be bound to an empty existing bed and its retained growth sprites.");Click(garden.harvestButton);Check(garden.state.plants[3].species=="basil"&&garden.state.plants[3].planted&&garden.SeedCount("basil")==0&&garden.state.coins==0&&garden.TotalWisdomPoints==32,"Actual basil planting consumes the level gift before any coin payment and records only two more points.");
        Click(garden.waterButton);yield return new WaitForSeconds(1.8f);Check(!garden.IsWorking&&garden.state.plants[3].watered==1&&garden.TotalWisdomPoints==34,"Completed real basil care adds two points and persists actual watering.");
        garden.state.plants[3].growth=.99999f;garden.state.clock.lastSimAtMs=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-5000;garden.RefreshState();Check(garden.state.plants[3].growth==1,"Actual saved cultivation clock matures the prepared near-ready new crop.");Click(garden.harvestButton);yield return new WaitForSeconds(1.1f);Check(!garden.state.plants[3].planted&&garden.InventoryCount("basil")>0&&garden.TotalWisdomPoints==38&&Array.IndexOf(garden.state.progression.harvestedSpecies,"basil")>=0,"Actual common basil harvest adds four points and unique real harvested-species evidence, preserving its priced stock.");
        garden.WaterSelected();Check(garden.TotalWisdomPoints==38&&!garden.IsWorking,"An empty-bed failed care action cannot mint wisdom points.");garden.state.wellReadyAtMs=0;Check(garden.DrawWell()&&!garden.DrawWell()&&garden.TotalWisdomPoints==45,"Actual well action adds the complete source seven points once; its cooldown blocks duplicate care points.");
        garden.AddProducts("rose",2);garden.state.neighborOrders.current=new GardenNeighborOrder{id=garden.state.neighborOrders.seq,kind="plant",itemId="rose",count=2,reward=53,createdAt=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()};garden.RefreshState();Check(garden.neighborOrders.Fulfill()&&garden.TotalWisdomPoints==60&&garden.state.coins==53&&garden.InventoryCount("rose")==0,"Actual successful Halina fulfillment records fifteen points, pays the source53 and consumes its owned crop once.");yield return new WaitForSeconds(1.3f);
        for(int i=0;i<garden.state.story.progress.Length;i++)garden.state.story.progress[i]=garden.story.Current.tasks[i].count;garden.RefreshState();int before=garden.state.coins;Check(garden.story.Claim(),"The prepared actual Chronicle chapter can be claimed through its authoritative owner.");yield return new WaitForSeconds(1.3f);Check(garden.TotalWisdomPoints==80&&garden.WisdomLevel==3&&garden.state.coins==before+60+15&&garden.CanGrowSpecies("mint")&&garden.CanGrowSpecies("dill"),"Chronicle20 points cross the source75 threshold, award level-three15 coins in addition to chapter60 and discover mint/dill by level.");
        before=garden.state.coins;Check(!garden.story.Claim()&&garden.state.coins==before,"The next incomplete Chronicle chapter cannot replay either reward.");
        var repository=new GardenSaveRepository(garden.SaveProfilePath);var saved=repository.Load();Check(saved!=null&&saved.schema==GardenCultivationClock.SaveSchema&&saved.progression.celebrated==3&&GardenProgressionRules.TotalPoints(saved)==80&&Array.IndexOf(saved.unlockedSpecies,"basil")>=0&&Array.IndexOf(saved.progression.harvestedSpecies,"basil")>=0,"Actual schema-five file preserves both point ledgers, claimed level and real crop discovery/collection.");
        garden.state=saved;garden.RefreshState();garden.CheckProgression();Check(garden.state.coins==before&&garden.SeedCount("basil")==0&&garden.WisdomLevel==3,"Native reload/refresh neither duplicates coins nor recreates a consumed gift seed.");Check(garden.speciesCatalog.entries.Length==52&&!garden.CanGrowSpecies("orchid")&&!garden.CanGrowSpecies("fig")&&!garden.CanGrowSpecies("sun_rose"),"No greenhouse, missing graphic or story-only crop becomes falsely growable; all fifty-two existing assets remain.");
        for(int i=0;i<positions.Length;i++)Check(garden.beds[i].root.position==positions[i]&&garden.beds[i].flowers[0].transform.localScale==scales[i],"Accepted root/flower transform is preserved for bed "+i);
    }
    void Restore(){if(restored||garden==null||originalJson==null)return;garden.state=JsonUtility.FromJson<UnityGardenSave>(originalJson);garden.RefreshState();garden.CloseSheet();restored=true;}
    void OnDestroy(){if(!Finished)Restore();}
}
#endif
