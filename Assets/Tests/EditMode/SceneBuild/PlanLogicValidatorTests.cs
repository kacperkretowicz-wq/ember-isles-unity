using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;

// Every broken fixture must FAIL its rule; the approved plan must pass with zero FAIL.
public class PlanLogicValidatorTests
{
    static AssetRegistry Registry()=>AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
    static string Plan()=>File.ReadAllText(ScenePlan.DefaultPath);
    static LogicReport Run(string plan)=>PlanLogicValidator.Validate(plan,Registry());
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
    [Test] public void DeadEndInGrassFails()=>AssertFails(Run(PlanJsonEdit.AddPath(Plan(),"PX","[[5.5,8],[7.5,8]]")),"L4","koniec PX");
    [Test] public void DisconnectedPathFails()=>AssertFails(Run(PlanJsonEdit.AddPath(Plan(),"PY","[[1,2],[1,6]]")),"L4","graf");
    [Test] public void GreenhousePathEndingShortOfEntryFails()=>AssertFails(Run(PlanJsonEdit.SetPath(Plan(),"P03","[[5.5,10.5],[5.5,5.5],[4,5.5]]")),"L4","koniec P03");
    [Test] public void BedWithoutAccessFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"A02","podejscie","[17,12]")),"L8","A02");
    [Test] public void PathUnderHouseFails()=>AssertFails(Run(PlanJsonEdit.AddPath(Plan(),"PZ","[[9.5,10.5],[9.5,6]]")),"L4","kolizja PZ");
    [Test] public void BasiaOnTableFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G07","stopy","[15,9.5]")),"L1","G07");
    [Test] public void BasiaOutOfReachFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G07","stopy","[17.5,9.6]")),"L1","Basia");
    [Test] public void ChairFacingAwayFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G06","x","15.6")),"L13","G06");
    [Test] public void PlanSeatDirectionDifferentFromSpriteFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G06","kierunek_siedziska","\"-x\"")),"L13","G06");
    [Test] public void GateOffFenceLineFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G13","prog","[19,8.5]")),"L5","G13");
    [Test] public void GateSpriteAcrossFenceFails()
    {
        var p=PlanJsonEdit.RemoveObjectField(Plan(),"G11","rejestr");
        p=PlanJsonEdit.SetObject(p,"G11","asset","\"Assets/ImportedEmber/Inbox/Props/fence-gate_2x-5f33a0c65405.png\"");
        AssertFails(Run(p),"L12","G11");
    }
    [Test] public void IconAssetInSceneFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"G03","asset","\"Assets/ImportedEmber/Inbox/Icons/stall-world_2x-0294ad44c7da.png\"")),"L10","G03");
    [Test] public void StallFarFromHouseFails()
    {
        var p=Plan();
        foreach(var (k,v) in new[]{("x","1"),("y","6"),("wejscie","[2.5,8]"),("klient","[2.5,8.5]")}) p=PlanJsonEdit.SetObject(p,"G03",k,v);
        AssertFails(Run(p),"Stragan","G03");
    }
    [Test] public void OverlappingObjectsFail()=>AssertFails(Run(PlanJsonEdit.SetObject(PlanJsonEdit.SetObject(Plan(),"G05","x","14.5"),"G05","y","9.2")),"L3","G05");
    [Test] public void UnevenBedGridFails()=>AssertFails(Run(PlanJsonEdit.SetObject(Plan(),"A06","x","16.5")),"L6","blok A");
    [Test] public void RouteUsingRemovedPathFails()=>AssertFails(Run(PlanJsonEdit.SetRoute(Plan(),"Basia","wejscie","[\"NE\",\"P09\",\"P01\",\"P10\",\"BAS\"]")),"L4","trasa Basia");
    [Test] public void ParaOverlayDisappearsAfterPurchase()
    {
        var r=Run(Plan());
        Assert.That(r.Findings.Any(f=>f.Rule=="L3"&&f.Id.Contains("G09")),Is.False,"G09 is an overlay on B01/B02, not a second object");
    }
    [Test] public void FormatRoundTripKeepsPlanFileBytes()=>Assert.That(PlanJsonEdit.SetObject(Plan(),"G01","x","8"),Is.EqualTo(Plan()));
}
