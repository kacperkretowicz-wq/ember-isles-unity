using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using System.Globalization;

// Ready-stall negative fixtures explicitly retain the r7 contract; current r8 is checked separately.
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

    [Test] public void CurrentW1PreviewHasZeroLogicFails()
    {
        var r=PlanLogicValidator.Validate(File.ReadAllText(W1StartComposition.PlanPath),AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath)));
        Assert.That(r.Pass,Is.True,r.ToText());
        Assert.That(r.Findings.Count(f=>f.Rule=="L8"&&f.State=="start"&&f.Id.StartsWith("A0")),Is.EqualTo(6),"each start bed has an access check");
    }
    [Test] public void HistoricalCanonicalRegistryExposesTheCorpusGaps()
    {
        var r=Run(Plan());
        AssertFails(r,"L9","G03 footprint");
        AssertFails(r,"L7","G03 rejestr-beczki");
    }
    [TestCase(1.7)] [TestCase(2.3)]
    public void FootprintMismatchFailsInBothDirections(double width)
    {
        var p=PlanJsonEdit.SetObject(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.plan.json"),"G03","w",width.ToString(CultureInfo.InvariantCulture));
        AssertFails(PlanLogicValidator.Validate(p,AssetRegistry.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.registry.json"))),"L9","G03 footprint");
    }
    [TestCase("Beczki obok lady")] [TestCase("BARREL accessory")]
    public void NestedRegistryMetadataCannotHideBarrels(string description)
    {
        var r=File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.registry.json").Replace("\"id\": \"stragan\",","\"id\": \"stragan\", \"dodatkowa_metadana\": { \"opis\": \""+description+"\" },");
        AssertFails(PlanLogicValidator.Validate(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.plan.json"),AssetRegistry.Parse(r)),"L7","G03 rejestr-beczki");
    }
    [Test] public void DecorationsReturnSlotsToTheBoughtPair()
    {
        var text=File.ReadAllText(W1StartComposition.PlanPath);
        foreach(var stage in Enumerable.Range(0,10))
        {
            var p=ScenePlan.Parse(text,stage);
            foreach(var pair in new[]{("W411",2),("W412",2),("W413",1),("W414",1),("W415",3),("W416",3),("W417",3)})
                Assert.That(p.Objects.Single(o=>o.Id==pair.Item1).Draw,Is.EqualTo(stage<pair.Item2),pair.Item1+" stage "+stage);
            Assert.That(p.Objects.Count(o=>o.Type=="grzadka"&&o.Draw),Is.EqualTo(6+2*stage));
        }
    }
    [Test] public void ReservationDoesNotAllowEscapingArtworkOrUnrelatedOverlap()
    {
        var text=File.ReadAllText(W1StartComposition.PlanPath);
        var registry=AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath));
        var outside=PlanJsonEdit.SetObject(text,"W407","x","1.8");
        AssertFails(PlanLogicValidator.Validate(outside,registry),"L3","W407 rezerwacja");
        var overlapping=PlanJsonEdit.SetObject(text,"W408","x","2.6");
        AssertFails(PlanLogicValidator.Validate(overlapping,registry),"L3","W407/W408");
        var wrong=PlanJsonEdit.SetObject(text,"W407","w_rezerwacji","\"G01\"");
        AssertFails(PlanLogicValidator.Validate(wrong,registry),"L3","W407 rezerwacja");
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
    [Test] public void PreviousPorchStallPositionFailsRoadsideRule()
    {
        var p=File.ReadAllText(W1StartComposition.PlanPath);
        foreach(var (k,v) in new[]{("x","8"),("y","10.6"),("wejscie","[9,11.8]"),("klient","[9,12.1]")}) p=PlanJsonEdit.SetObject(p,"G03",k,v);
        AssertFails(PlanLogicValidator.Validate(p,AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath))),"Stragan","G03 poza osia domu");
    }
    [TestCase("{\"footprint\":[3,1.2],\"front\":\"+y\"}","G03 rezerwacja W4")]
    [TestCase("{\"footprint\":[2,1.2],\"front\":\"+y\",\"droga\":\"P404\",\"dojscie\":\"P05\",\"brama_klientow\":\"NE\"}","G03 widoczny z drogi")]
    public void InvalidFutureStallReservationFails(string reservation,string id)
    {
        var p=PlanJsonEdit.SetObject(File.ReadAllText(W1StartComposition.PlanPath),"G03","rezerwacja_W4",reservation);
        AssertFails(PlanLogicValidator.Validate(p,AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath))),"Stragan",id);
    }
    [Test] public void WestStallRejectsPreviousEastReservation()
    {
        var p=PlanJsonEdit.SetObject(File.ReadAllText(W1StartComposition.PlanPath),"G03","rezerwacja_W4",
            "{\"footprint\":[2,1.2],\"front\":\"+y\",\"droga\":\"P09\",\"dojscie\":\"P05\",\"brama_klientow\":\"NE\"}");
        AssertFails(PlanLogicValidator.Validate(p,AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath))),"Stragan","G03 widoczny z drogi");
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
