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
