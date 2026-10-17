using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class W1GroundingTests
{
    static string Plan=>File.ReadAllText(W1StartComposition.PlanPath);
    static AssetRegistry Registry=>AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath));
    [Test] public void R9_ReservationsAreLogicalAndBoundaryUsesOneFenceFamily()
    {
        var reg=Registry;var plan=ScenePlan.Parse(Plan);
        Assert.That(reg.Get("fundament").StyleText("prezentacja",""),Is.EqualTo("niewidoczna"));
        Assert.That(plan.Objects.Where(o=>o.Registry=="r7-plot").All(o=>!o.Draw),Is.True);
        Assert.That(plan.Objects.Count(o=>PlanSceneRules.ShowsClosedSpot(plan,o)),Is.EqualTo(3));
    }
    [Test] public void R9_MeadowHasSoftVariationAndSparseDarkerBlades()
    {
        var source=new Color32(176,202,131,255);int low=255,high=0,dark=0,total=0;
        for(int y=0;y<220;y++)for(int x=0;x<300;x++)
        {
            var c=W1GroundSurface.MeadowPixel(x*.03f-4.5f,y*.03f-9,source);
            low=System.Math.Min(low,c.r);high=System.Math.Max(high,c.r);
            if(c.r<source.r-9)dark++;total++;
            Assert.That(c.g,Is.GreaterThan(c.r));Assert.That(c.r,Is.GreaterThan(c.b));
        }
        Assert.That(high-low,Is.InRange(20,40));
        Assert.That(dark/(float)total,Is.InRange(.0005f,.02f));
    }
    [Test] public void R9_MeadowEdgesBlendIntoBaseGroundWithoutARectangularSeam()
    {
        var source=new Color32(168,193,126,255);
        foreach(var p in new[]{new Vector2(-15,-8.45f),new Vector2(15,-8.45f),
            new Vector2(0,2.55f),new Vector2(0,-19.45f),
            new Vector2(14.99f,-7),new Vector2(-14.99f,-10)})
            Assert.That(W1GroundSurface.MeadowPixel(p.x,p.y,source),Is.EqualTo(source),p.ToString());
    }
    [Test] public void R8_PlanHasGroundedDiversePlantingAndLockedMarket()
    {
        var report=PlanLogicValidator.Validate(Plan,Registry);
        Assert.That(report.Pass,Is.True,report.ToText());
        Assert.That(report.Findings.Any(f=>f.Rule=="Lewitacja"),Is.True);
        Assert.That(report.Findings.Any(f=>f.Rule=="Roznorodnosc"),Is.True);
        Assert.That(report.Findings.Any(f=>f.Rule=="Targ"),Is.True);
    }
    [TestCase("offset_u","[0.4,0]")]
    [TestCase("offset_u","[0,0.3]")]
    [TestCase("alfa","0")]
    [TestCase("probki","[]")]
    [TestCase("rzut_u","[0.7,-0.3]")]
    public void R8_DisconnectedOrMissingContactFails(string key,string json)
    {
        var registryJson=PlanJsonEdit.SetRegistryContact(File.ReadAllText(W1StartComposition.RegistryPath),"w4-kwietnik",key,json);
        var reg=AssetRegistry.Parse(registryJson);
        Assert.That(PlanLogicValidator.Validate(Plan,reg).Fails.Any(f=>f.Rule=="Lewitacja"),Is.True);
    }
    [Test] public void R8_RaisedPivotFails()
    {
        var reg=Registry;reg.Get("r8-laka-chlodna").PivotY-=.25;
        Assert.That(PlanLogicValidator.Validate(Plan,reg).Fails.Any(f=>f.Rule=="Lewitacja"),Is.True);
    }
    [Test] public void R8_NeighbourClonesFail()
    {
        var p=PlanJsonEdit.SetObject(Plan,"W407","rejestr","\"w4-kwietnik\"");
        Assert.That(PlanLogicValidator.Validate(p,Registry).Fails.Any(f=>f.Rule=="Roznorodnosc"),Is.True);
    }
    [Test] public void R8_SmallMarketAndMissingLockFail()
    {
        var p=PlanJsonEdit.SetObject(Plan,"G03","w","2");
        Assert.That(PlanLogicValidator.Validate(p,Registry).Fails.Any(f=>f.Rule=="Targ"),Is.True);
        p=PlanJsonEdit.SetObject(Plan,"R8-targ-klodka","rysuj","false");
        Assert.That(PlanLogicValidator.Validate(p,Registry).Fails.Any(f=>f.Rule=="Targ"),Is.True);
    }
    [Test] public void LayoutValidator_R8_ShadowTouchesActualAlphaAndDisplacementIsRejected()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var reg=Registry;var plan=ScenePlan.Parse(Plan);
        var settings=ScriptableObject.CreateInstance<PlanGridSettings>();settings.calibrated=true;
        settings.tileWidth=(float)reg.TileWidth;settings.tileHeight=(float)reg.TileHeight;
        try
        {
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true };W1StartComposition.Configure(options);
            var built=PlanSceneBuilder.Build(plan,settings,reg,options);
            Assert.That(built.Objects.Single(o=>o.Id=="G03").Type,Is.EqualTo("odblokowanie"));
            Assert.That(built.Root.GetComponentsInChildren<Transform>().Any(t=>t.name.EndsWith(" Spot")),Is.False,
                "r9 retains reservation bounds without drawing fill/dashes/stakes");
            foreach(var o in built.Objects.Where(o=>reg.Get(o.RegistryId)?.IsSprite==true))
            {
                var e=reg.Get(o.RegistryId);
                var shadow=built.Root.GetComponentsInChildren<SpriteRenderer>().Single(sr=>sr.name==o.Id+" ContactShadow");
                Assert.That(W1GroundContact.Coverage(shadow,reg,e,o.Anchor),Is.GreaterThanOrEqualTo(.98f),o.Id);
                var depth=built.Root.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>().Single(g=>g.name==o.Id);
                Assert.That(depth.sortingOrder,Is.EqualTo(PlanSceneBuilder.DepthOrder(o.Anchor.y+W1GroundContact.FootOffset(reg,e))),o.Id);
                var original=shadow.transform.position;
                shadow.transform.position+=new Vector3(0,-.3f,0);
                Assert.That(W1GroundContact.Coverage(shadow,reg,e,o.Anchor),Is.LessThan(.98f),o.Id+" displaced shadow must fail");
                shadow.transform.position=original;shadow.enabled=false;
                Assert.That(W1GroundContact.Coverage(shadow,reg,e,o.Anchor),Is.Zero,o.Id+" disabled shadow has no contact");
                shadow.enabled=true;
            }
        }
        finally { Object.DestroyImmediate(settings);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
}
