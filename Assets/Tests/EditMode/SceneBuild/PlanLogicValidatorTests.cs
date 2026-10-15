using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

// Every broken fixture must FAIL its rule; the approved plan must pass with zero FAIL.
public class PlanLogicValidatorTests
{
    static AssetRegistry Registry()=>AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
    static JObject Plan()=>JObject.Parse(File.ReadAllText(ScenePlan.DefaultPath));
    static JObject Obj(JObject plan,string id)=>(JObject)plan["layout_ogrodu"]["obiekty"].First(o=>(string)o["id"]==id);
    static JObject Path(JObject plan,string id)=>(JObject)plan["layout_ogrodu"]["sciezki"].First(o=>(string)o["id"]==id);
    static LogicReport Run(JObject plan)=>PlanLogicValidator.Validate(plan.ToString(),Registry());
    static void AssertFails(LogicReport r,string rule,string idPart)
    {
        Assert.That(r.Fails.Any(f=>f.Rule==rule&&f.Id.Contains(idPart)),Is.True,$"expected FAIL {rule} {idPart}\n"+r.ToText());
    }

    [Test] public void ApprovedPlanHasZeroLogicFails()
    {
        var r=Run(Plan());
        Assert.That(r.Pass,Is.True,r.ToText());
        Assert.That(r.Findings.Count(f=>f.Rule=="L8"&&f.State=="start"&&f.Id.StartsWith("A0")),Is.EqualTo(6),"each start bed has an access check");
    }
    [Test] public void DeadEndInGrassFails()
    {
        var p=Plan(); ((JArray)p["layout_ogrodu"]["sciezki"]).Add(JObject.Parse("{\"id\":\"PX\",\"typ\":\"sciezka\",\"szerokosc_kafelki\":1,\"punkty\":[[5.5,8],[7.5,8]],\"od_zakupu\":0}"));
        AssertFails(Run(p),"L4","koniec PX");
    }
    [Test] public void DisconnectedPathFails()
    {
        var p=Plan(); ((JArray)p["layout_ogrodu"]["sciezki"]).Add(JObject.Parse("{\"id\":\"PY\",\"typ\":\"sciezka\",\"szerokosc_kafelki\":1,\"punkty\":[[1,2],[1,6]],\"od_zakupu\":0}"));
        AssertFails(Run(p),"L4","graf");
    }
    [Test] public void GreenhousePathEndingShortOfEntryFails()
    {
        var p=Plan(); Path(p,"P03")["punkty"]=JArray.Parse("[[5.5,10.5],[5.5,5.5],[4,5.5]]");
        var r=Run(p); AssertFails(r,"L4","koniec P03");
    }
    [Test] public void BedWithoutAccessFails()
    {
        var p=Plan(); Obj(p,"A02")["podejscie"]=JArray.Parse("[17,12]");
        AssertFails(Run(p),"L8","A02");
    }
    [Test] public void PathUnderHouseFails()
    {
        var p=Plan(); ((JArray)p["layout_ogrodu"]["sciezki"]).Add(JObject.Parse("{\"id\":\"PZ\",\"typ\":\"sciezka\",\"szerokosc_kafelki\":1,\"punkty\":[[9.5,10.5],[9.5,6]],\"od_zakupu\":0}"));
        AssertFails(Run(p),"L4","kolizja PZ");
    }
    [Test] public void BasiaOnTableFails()
    {
        var p=Plan(); Obj(p,"G07")["stopy"]=JArray.Parse("[15,9.5]");
        var r=Run(p); AssertFails(r,"L1","G07");
    }
    [Test] public void BasiaOutOfReachFails()
    {
        var p=Plan(); Obj(p,"G07")["stopy"]=JArray.Parse("[17.5,9.6]");
        AssertFails(Run(p),"L1","Basia");
    }
    [Test] public void ChairFacingAwayFails()
    {
        var p=Plan(); var ch=Obj(p,"G06"); ch["x"]=15.6; ch["kierunek_siedziska"]="+x";
        AssertFails(Run(p),"L13","G06");
    }
    [Test] public void PlanSeatDirectionDifferentFromSpriteFails()
    {
        var p=Plan(); Obj(p,"G06")["kierunek_siedziska"]="-x";
        AssertFails(Run(p),"L13","G06");
    }
    [Test] public void GateOffFenceLineFails()
    {
        var p=Plan(); Obj(p,"G13")["prog"]=JArray.Parse("[19,8.5]");
        AssertFails(Run(p),"L5","G13");
    }
    [Test] public void GateSpriteAcrossFenceFails()
    {
        var p=Plan(); var g=Obj(p,"G11"); g.Remove("rejestr"); g["asset"]="Assets/ImportedEmber/Inbox/Props/fence-gate_2x-5f33a0c65405.png";
        AssertFails(Run(p),"L12","G11");
    }
    [Test] public void IconAssetInSceneFails()
    {
        var p=Plan(); Obj(p,"G03")["asset"]="Assets/ImportedEmber/Inbox/Icons/stall-world_2x-0294ad44c7da.png";
        AssertFails(Run(p),"L10","G03");
    }
    [Test] public void StallFarFromHouseFails()
    {
        var p=Plan(); var s=Obj(p,"G03"); s["x"]=1; s["y"]=6; s["wejscie"]=JArray.Parse("[2.5,8]"); s["klient"]=JArray.Parse("[2.5,8.5]");
        AssertFails(Run(p),"Stragan","G03");
    }
    [Test] public void OverlappingObjectsFail()
    {
        var p=Plan(); var s=Obj(p,"G05"); s["x"]=14.5; s["y"]=9.2;
        AssertFails(Run(p),"L3","G05");
    }
    [Test] public void UnevenBedGridFails()
    {
        var p=Plan(); Obj(p,"A06")["x"]=16.5;
        AssertFails(Run(p),"L6","blok A");
    }
    [Test] public void RouteUsingRemovedPathFails()
    {
        var p=Plan(); var basia=(JObject)p["layout_ogrodu"]["ruch_npc"]["trasy"].First(t=>(string)t["id"]=="Basia");
        basia["wejscie"]=JArray.Parse("[\"NE\",\"P09\",\"P01\",\"P10\",\"BAS\"]");
        AssertFails(Run(p),"L4","trasa Basia");
    }
    [Test] public void ParaOverlayDisappearsAfterPurchase()
    {
        var r=Run(Plan());
        Assert.That(r.Findings.Any(f=>f.Rule=="L3"&&f.Id.Contains("G09")),Is.False,"G09 is an overlay on B01/B02, not a second object");
    }
}
