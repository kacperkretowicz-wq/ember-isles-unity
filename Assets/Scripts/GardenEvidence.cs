using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GardenEvidence : MonoBehaviour
{
 public string outputDirectory;
 readonly List<string> checks=new();
 NativeGarden garden; bool recording,sawWater;int previousCaptureRate;int frame;float nextFrame;RenderTexture rt;Texture2D tex;string backup,statusBackup;Vector3 halinaPosition;
 void Check(bool value,string name){if(!value)throw new System.Exception("Validation failed: "+name);checks.Add(name);}
 IEnumerator Start(){
  previousCaptureRate=Time.captureFramerate;Time.captureFramerate=30;garden=FindAnyObjectByType<NativeGarden>();backup=JsonUtility.ToJson(garden.state);statusBackup=garden.statusLabel.text;halinaPosition=garden.halina.position;
  Directory.CreateDirectory(outputDirectory);Directory.CreateDirectory(Path.Combine(outputDirectory,"frames"));
  garden.ResetState();garden.RefreshState();garden.CloseSheet();garden.SelectBed(0);
  rt=new RenderTexture(540,960,24);tex=new Texture2D(540,960,TextureFormat.RGB24,false);recording=true;nextFrame=Time.time;
  var chronicle=garden.sheet.GetComponent<GardenChronicle>();garden.ShowTab(4);yield return new WaitForSeconds(1.2f);
  Check(chronicle.reveal.alpha>.999f&&Vector3.Distance(chronicle.transform.localScale,Vector3.one)<.001f,"chronicle opening settles without accumulated scale");
  Check(chronicle.IsHalina&&garden.sheetPortrait.enabled&&chronicle.taskStatus.text.Contains("0/1"),"Halina chronicle starts with portrait and incomplete rose request");
  var worldPointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=garden.gardenCamera.WorldToScreenPoint(garden.beds[0].root.position)};
  var modalHits=new List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(worldPointer,modalHits);
  Check(modalHits.Count>0&&(modalHits[0].gameObject.transform.IsChildOf(garden.sheet.transform)||modalHits[0].gameObject==chronicle.backdrop),"open chronicle intercepts pointer over garden world");
  worldPointer.position=garden.gardenCamera.WorldToScreenPoint(chronicle.focusButton.transform.position);modalHits.Clear();UnityEngine.EventSystems.EventSystem.current.RaycastAll(worldPointer,modalHits);
  Check(modalHits.Count>0&&modalHits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==chronicle.focusButton,"rose focus button receives rendered pointer raycast");
  garden.SelectBed(5);chronicle.focusButton.onClick.Invoke();Check(garden.SelectedBed==0&&!garden.sheet.activeSelf&&!chronicle.backdrop.activeSelf,"rose focus selects existing bed and releases modal backdrop");
  var selection=garden.GetComponent<GardenSelection>();
  for(int index=0;index<garden.beds.Length;index++){
   garden.SelectBed(index);yield return new WaitForSeconds(.2f);
   Vector3 expected=GardenNavigation.World(GardenNavigation.Ground(garden.beds[index].root.position+Vector3.up*.25f)+new Vector2(-1.21f,-1.15f));
   Check(selection.selectedIndex==index&&Vector3.Distance(selection.outline.GetPosition(0),expected)<.001f,"selection outline follows bed "+index);
  }
  var press=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
  Vector3 originalScale=garden.waterButton.transform.localScale;
  UnityEngine.EventSystems.ExecuteEvents.Execute(garden.waterButton.gameObject,press,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
  yield return new WaitForSeconds(.15f);Check(garden.waterButton.transform.localScale.x<originalScale.x-.02f,"enabled button compresses on pointer down");
  UnityEngine.EventSystems.ExecuteEvents.Execute(garden.waterButton.gameObject,press,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
  yield return new WaitForSeconds(.15f);Check(Vector3.Distance(garden.waterButton.transform.localScale,originalScale)<.001f,"button returns to resting size on pointer up");
  garden.SelectBed(3);Vector3 disabledScale=garden.harvestButton.transform.localScale;
  UnityEngine.EventSystems.ExecuteEvents.Execute(garden.harvestButton.gameObject,press,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
  yield return new WaitForSeconds(.15f);Check(Vector3.Distance(garden.harvestButton.transform.localScale,disabledScale)<.001f,"disabled button ignores press feedback");
  garden.SelectBed(0);
  var butterfly=FindAnyObjectByType<GardenButterfly>();
  Check(butterfly!=null&&butterfly.animator.runtimeAnimatorController!=null,"butterfly prefab uses native Animator");
  float wingMin=1,wingMax=0;for(float t=0;t<.32f;t+=Time.deltaTime){float wing=butterfly.parts[0].transform.localScale.x;wingMin=Mathf.Min(wingMin,wing);wingMax=Mathf.Max(wingMax,wing);yield return null;}
  Check(wingMax-wingMin>.002f,"butterfly wing rig animates independently");
  Check(butterfly.parts[2].transform.localScale==Vector3.one,"butterfly body remains stable during wing motion");
  Check(System.Array.TrueForAll(garden.beds,b=>b.flowers.Length==6&&Mathf.Approximately(b.flowers[0].transform.localScale.x,.4f)),"flower density and sprite scale preserved after surroundings changes");
  Check(garden.well&&garden.well.GetComponent<Collider2D>().OverlapPoint(garden.well.position+Vector3.up*.9f),"original well has a working world touch collider");
  Check(garden.gardenCamera.orthographic,"2D orthographic camera");Check(garden.beds.Length==6,"six source layout beds");
  Check(UnityEngine.EventSystems.EventSystem.current!=null,"UI event system wired");
  var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=garden.gardenCamera.WorldToScreenPoint(garden.waterButton.transform.position)};
  var hits=new List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==garden.waterButton,"rendered water button receives pointer raycast");
  Check(garden.beds[0].flowers[0].sharedMaterial.shader.isSupported,"native plant shader supported on running GPU");
  var impacts=garden.GetComponent<GardenWaterImpact>();int beforeWaterImpacts=impacts.ImpactCount;
  yield return new WaitForSeconds(1);garden.waterButton.onClick.Invoke();
  float actionDeadline=Time.time+12;while(garden.IsWorking&&Time.time<actionDeadline)yield return null;Check(!garden.IsWorking,"watering action completes including return walk");Check(Vector3.Distance(garden.halina.position,halinaPosition)<.01f,"Halina returns to her original home after watering");Check(sawWater,"Water animator state and handheld prop run during watering");
  Check(garden.state.water==23,"water button consumes exactly one water");Check(garden.state.halinaRoseWatered,"watering rose completes chronicle request");Check(JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(garden.state)).halinaRoseWatered,"chronicle progress survives save serialization");Check(impacts.ImpactCount==beforeWaterImpacts+10,"each watering droplet triggers one soil impact");Check(impacts.ActiveCount==0,"watering impacts return to pool after work cycle");Check(Mathf.Abs(garden.state.plants[0].moisture-54)<.1f,"watering adds original 30 moisture");
  string rose=garden.state.plants[0].species;
  garden.harvestButton.onClick.Invoke();Check(GameObject.Find("Plon do koszyka")!=null,"harvest creates visible reward sprite after bed clears");Check(garden.InventoryCount(rose)==2,"original rose yield reaches the basket");Check(!garden.state.plants[0].planted,"harvest clears planted bed");
  // Stragan po strojeniu (Docs/Plan/MODEL_STRAGANU.md): „Sprzedaj” nie skupuje już całego koszyka. Bez placu targowego nie ma klientów;
  // plac kosztuje 10 monet, potem przy domu L1 czeka 2 klientów i każdy kupuje z koszyka jedną partię (do 10 szt. i 60 monet).
  // Oczekiwana sprzedaż = ta sama reguła na kopii zapisu (GardenStallDemand.ServeQueue: kolejka, partie, rezerwa na prośbę Haliny).
  yield return new WaitForSeconds(.5f);int coinsBeforeSale=garden.state.coins;garden.sellButton.onClick.Invoke();
  Check(garden.state.coins==coinsBeforeSale&&garden.InventoryCount(rose)==2&&garden.LastStatus.StartsWith("Stragan jest jeszcze zamknięty"),"closed market square sells nothing and keeps the basket");
  Check(garden.BuyMapUnlock(GardenMapUnlocks.StallId)&&garden.state.coins==coinsBeforeSale-GardenMapUnlocks.StallCoins,"market square opens for its 10 coin price");
  double saleAt=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();Check(GardenStallDemand.Buyers(garden.state,saleAt)==2&&GardenStallDemand.QueueText(garden.state,saleAt)=="W kolejce: 2","opened market square starts with a full queue of two customers");
  int coinsAfterMarket=garden.state.coins;var roseSale=QueueSale(saleAt);garden.sellButton.onClick.Invoke();
  Check(roseSale.lots<=1&&garden.state.coins==coinsAfterMarket+roseSale.coins&&garden.InventoryCount(rose)==2-roseSale.pieces&&GardenStallDemand.Buyers(garden.state,saleAt)==2-roseSale.lots,"one customer buys the roses as one lot at the catalog price; roses for Halina's request stay");
  yield return new WaitForSeconds(1.3f);Check(garden.ActiveRewardFlights==0,"all coin flights settle");Check(garden.coinsLabel.text==(coinsAfterMarket+roseSale.coins).ToString(),"counter settles to ledger");garden.weatherButton.onClick.Invoke();
  yield return new WaitForSeconds(1.2f);Check(garden.IsRaining&&garden.visitor.gameObject.activeSelf,"rain activates animated visitor");Check(butterfly.IsSheltered&&butterfly.parts[2].color.a<.01f,"butterfly retreats and fades during rain");Check(butterfly.VisitCount>0,"butterfly visited a flowering bed before rain");Check(impacts.ImpactCount>beforeWaterImpacts+10&&impacts.ActiveCount>0,"rain produces live soil impacts");Check(impacts.GetComponentsInChildren<GardenWaterSplash>(true).Length==12,"impact pool remains bounded at twelve effects");int coinsBeforeGuest=garden.state.coins;garden.ClaimGuest();garden.ClaimGuest();Check(garden.state.coins==coinsBeforeGuest+12,"visitor reward cannot be claimed twice");
  yield return new WaitForSeconds(1.4f);garden.tabs[4].onClick.Invoke();Check(garden.sheet.activeSelf,"neighbors button opens Halina dialogue");Check(chronicle.taskStatus.text.Contains("1/1")&&garden.dialogue.text.Contains("Dziękuję"),"Halina chronicle shows completion and thank you dialogue");
  yield return new WaitForSeconds(1.4f);garden.CloseSheet();int coinsBeforeReplant=garden.state.coins;garden.harvestButton.onClick.Invoke();Check(garden.state.coins==coinsBeforeReplant-35&&garden.state.plants[0].planted,"replant uses original 35 seed price");
  yield return new WaitForSeconds(1);
  garden.SelectBed(3);garden.state.plants[3].growth=1;garden.RefreshState();garden.HarvestSelected();
  Check(garden.state.plants[3].planted&&Mathf.Approximately(garden.state.plants[3].growth,.45f),"lavender regrows from original 45 percent without rebuying seeds");
  yield return new WaitForSeconds(1.2f);Check(GameObject.Find("Plon do koszyka")==null,"harvest sprites finish and clean up");
  garden.ToggleWeather();garden.ToggleWeather();yield return new WaitForSeconds(.2f);int before= garden.state.coins;
  garden.ClaimGuest();Check(garden.state.coins==before+12,"new rainy visit is claimable after previous visitor leaves");
  Vector3 guestStart=garden.visitor.position;yield return new WaitForSeconds(.3f);Check(garden.visitor.position.x>guestStart.x+.2f,"guest departure motion is not overwritten by idle hopping");
  yield return new WaitForSeconds(1);Check(!garden.visitor.gameObject.activeSelf,"rewarded guest leaves scene");
  var pulse=garden.coinsLabel.GetComponent<GardenCounterPulse>();int previousArrivals=pulse.ArrivalCount;
  garden.state.coins=0;garden.state.plants[0].planted=false;garden.RefreshState();garden.SelectBed(0);
  Quaternion windBefore=garden.beds[1].flowers[0].transform.localRotation;
  garden.Reward(garden.beds[0].root.position,100);garden.HarvestSelected();
  Check(garden.state.coins==65&&garden.state.plants[0].planted,"purchase during reward flight uses ledger and original seed price");
  bool bounded=true,windMoved=false;while(garden.ActiveRewardFlights>0){windMoved|=Quaternion.Angle(windBefore,garden.beds[1].flowers[0].transform.localRotation)>.01f;int number=int.Parse(garden.coinsLabel.text);bounded&=number>=0&&number<=garden.state.coins;yield return null;}
  Check(bounded&&garden.coinsLabel.text=="65","overlapping purchase never shows negative or excess coins and settles to ledger");
  Check(pulse.ArrivalCount==previousArrivals+8,"counter receives one pulse per arriving visual coin");
  Check(garden.rain.isPlaying&&windMoved,"rain and flower motion continue during coin reward");
  yield return new WaitForSeconds(.4f);Check(Vector3.Distance(garden.coinsLabel.transform.localScale,Vector3.one)<.001f,"counter pulse returns to resting size without accumulated scale");
  garden.ToggleWeather();yield return new WaitForSeconds(.8f);Check(!butterfly.IsSheltered&&butterfly.parts[2].color.a>.5f,"butterfly returns after rain ends");int beforeInvalid=garden.state.coins;garden.Reward(garden.halina.position,0);garden.Reward(garden.halina.position,-5);Check(garden.state.coins==beforeInvalid&&garden.ActiveRewardFlights==0,"nonpositive reward produces no currency or animation");garden.ShowTab(1);Check(!chronicle.IsHalina&&!chronicle.decorations.activeSelf&&!chronicle.focusButton.gameObject.activeSelf&&garden.dialogue.text.Contains("Koszyk"),"inventory sheet stays independent of Halina card");garden.CloseSheet();Check(!chronicle.backdrop.activeSelf,"closing generic sheet releases modal backdrop");int waterBeforeWell=garden.state.water;int careBefore=garden.state.carePoints;garden.state.wellReadyAtMs=0;garden.state.wellTotalDrawn=0;
  Check(garden.TryDrawWell(100000)&&garden.state.water==waterBeforeWell+100,"well uses original 100 water dose");
  Check(garden.state.wellReadyAtMs==160000&&garden.state.carePoints==careBefore+5,"well uses original sixty second cooldown and five care points");
  Check(!garden.TryDrawWell(100001)&&!garden.TryDrawWell(159999)&&garden.state.water==waterBeforeWell+100,"well cannot be collected during cooldown");
  Check(garden.TryDrawWell(160000)&&garden.state.water==waterBeforeWell+200&&garden.state.wellTotalDrawn==200,"well becomes available at exact cooldown boundary");
  var savedWell=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(garden.state));Check(savedWell.wellReadyAtMs==220000&&savedWell.wellTotalDrawn==200,"well timing and total survive save serialization");
  yield return new WaitForSeconds(1.3f);Check(GameObject.Find("Woda ze studni do licznika")==null&&garden.waterLabel.text==garden.state.water.ToString(),"well water flights clean up and resource HUD matches state");
  var shop=garden.sheet.GetComponent<GardenSeedShop>();garden.state.coins=35;garden.RefreshState();garden.ShowTab(0);yield return new WaitForSeconds(1);
  Check(shop.IsOpen&&shop.cards.Length==6&&shop.content.activeSelf&&!garden.dialogue.enabled,"shop renders six original seed cards instead of text sheet");
  var seedPointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=garden.gardenCamera.WorldToScreenPoint(shop.cards[0].transform.position),button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
  var seedHits=new List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(seedPointer,seedHits);
  Check(seedHits.Count>0&&seedHits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==shop.cards[0],"seed card receives rendered pointer raycast");
  // Nasiona i plony leżą w koszyku gatunków (GardenStock), nie na rabatach.
  string roseSeed=shop.SpeciesAt(0),daisySeed=shop.SpeciesAt(1);int roseSeeds=garden.SeedCount(roseSeed),daisySeeds=garden.SeedCount(daisySeed);
  bool plantedBefore=garden.state.plants[0].planted;UnityEngine.EventSystems.ExecuteEvents.Execute(shop.cards[0].gameObject,seedPointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
  Check(garden.state.coins==0&&garden.SeedCount(roseSeed)==roseSeeds+1&&garden.state.plants[0].planted==plantedBefore,"rose seed purchase charges original 35 without changing the crop");
  shop.Buy(0);Check(!shop.cards[0].interactable&&garden.state.coins==0&&garden.SeedCount(roseSeed)==roseSeeds+1,"unaffordable seed purchase cannot change balance or stock");
  UnityEngine.EventSystems.ExecuteEvents.Execute(shop.cards[1].gameObject,seedPointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);Check(garden.state.coins==0&&garden.SeedCount(daisySeed)==daisySeeds+1,"daisy seed preserves original free price");
  var seedSave=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(garden.state));Check(SavedSeeds(seedSave,roseSeed)==roseSeeds+1&&SavedSeeds(seedSave,daisySeed)==daisySeeds+1,"seed inventory survives save serialization");
  yield return new WaitForSeconds(.9f);garden.ShowTab(1);Check(garden.dialogue.enabled&&garden.dialogue.text.Contains("nasiona ×1")&&!shop.IsOpen,"basket lists bought seeds independently of harvested produce");
  yield return new WaitForSeconds(.7f);garden.CloseSheet();garden.SelectBed(0);garden.state.plants[0].planted=false;garden.RefreshState();int bedSeeds=garden.SeedCount(garden.state.plants[0].species);garden.harvestButton.onClick.Invoke();Check(garden.state.coins==0&&garden.SeedCount(garden.state.plants[0].species)==bedSeeds-1&&garden.state.plants[0].planted,"planting consumes one saved seed without charging coins again");
  // Kolejka klientów, nie cały koszyk: 30 stokrotek w koszyku, każdy czekający klient bierze najwyżej 10 sztuk, reszta zostaje.
  garden.AddProducts(daisySeed,30,"plain");int seedStock=garden.SeedCount(daisySeed);long basketValue=garden.InventoryValue();double queueAt=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();int waiting=GardenStallDemand.Buyers(garden.state,queueAt);var queueSale=QueueSale(queueAt);
  garden.SellInventory();
  Check(garden.SeedCount(daisySeed)==seedStock&&garden.state.coins==queueSale.coins&&queueSale.lots<=waiting&&queueSale.pieces<=waiting*GardenStallTuning.Default.lotSize&&garden.InventoryValue()==basketValue-queueSale.coins&&garden.InventoryValue()>0,"each waiting customer buys one lot from the basket; seeds and the rest of the basket stay");
  yield return new WaitForSeconds(1.3f);garden.ShowTab(4);Check(chronicle.IsHalina&&garden.dialogue.enabled&&!shop.content.activeSelf,"Halina card remains independent of seed shop");yield return new WaitForSeconds(.8f);garden.CloseSheet();recording=false;
  File.WriteAllText(Path.Combine(outputDirectory,"validation.txt"),string.Join("\n",checks)+"\nframes="+frame+"\nsize=540x960\nRecorded from live Unity Play Mode.");
  garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.RefreshState();if(garden.IsRaining)garden.ToggleWeather();garden.halina.position=halinaPosition;garden.statusLabel.text=statusBackup;
  Debug.Log("GARDEN_VALIDATION_PASS "+checks.Count+" checks, "+frame+" actual Unity frames");rt.Release();Destroy(tex);Destroy(this);
 }
 // Ta sama reguła co NativeGarden.SellInventory, na kopii zapisu: ile kupi kolejka klientów w tej chwili.
 GardenStallSale QueueSale(double nowMs)=>GardenStallDemand.ServeQueue(JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(garden.state)),garden.RuleForSpecies,nowMs);
 static int SavedSeeds(UnityGardenSave save,string species){foreach(var stock in save.stock??System.Array.Empty<GardenStock>())if(stock!=null&&stock.species==species)return stock.seeds;return 0;}
 void OnDestroy(){Time.captureFramerate=previousCaptureRate;}
 void LateUpdate(){if(garden&&garden.halinaAnimator.GetCurrentAnimatorStateInfo(0).IsName("Water")&&garden.wateringCan.gameObject.activeSelf)sawWater=true;if(!recording||Time.time<nextFrame)return;nextFrame+=1f/12;
  var camera=garden.gardenCamera;var old=camera.targetTexture;var active=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,540,960),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,"frames","frame_"+(frame++).ToString("D4")+".png"),tex.EncodeToPNG());camera.targetTexture=old;RenderTexture.active=active;
 }
}
