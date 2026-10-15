using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// The approved plan builds in a preview scene with scale, anchors and shadows from the registry only.
public class PlanBuildW1Tests
{
    PlanGridSettings settings;
    BuildResult built;
    AssetRegistry registry;

    [SetUp] public void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        registry=AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
        settings=ScriptableObject.CreateInstance<PlanGridSettings>();
        settings.tileWidth=(float)registry.TileWidth; settings.tileHeight=(float)registry.TileHeight; settings.calibrated=true;
        built=PlanSceneBuilder.Build(ScenePlan.Parse(File.ReadAllText(ScenePlan.DefaultPath)),settings,registry,new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true });
    }
    [TearDown] public void Clean()
    {
        Object.DestroyImmediate(settings);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
    BuiltObject Get(string id)=>built.Objects.Single(o=>o.Id==id);

    [Test] public void StartContentIsComplete()
    {
        Assert.That(built.Objects.Count(o=>o.Type=="grzadka"),Is.EqualTo(6));
        foreach(var id in new[]{"G01","G03","G04","G05","G06","G07","G08","G09","G11","G12","G13","G14"}) Assert.That(built.Objects.Any(o=>o.Id==id),id);
        Assert.That(built.FencePosts.Count,Is.GreaterThan(60));
        Assert.That(built.PathPolygons.Count,Is.GreaterThan(20));
    }
    [Test] public void RegistryProportionsHoldInTheBuiltScene()
    {
        var house=Get("G01");
        Assert.That(Get("G03").Visual.size.x/house.Visual.size.x,Is.EqualTo(.41).Within(.01),"stall 0.41 of house width");
        Assert.That(Get("G07").Visual.size.y/house.Visual.size.y,Is.EqualTo(.38).Within(.01),"Basia 0.38 of house height");
        Assert.That(house.Visual.size.x/Get("A01").Visual.size.x,Is.EqualTo(2.2).Within(.06),"house = 2.2 beds");
    }
    [Test] public void EveryStandingObjectHasAVisibleContactShadow()
    {
        foreach(var o in built.Objects.Where(o=>o.Type=="budynek"||o.Type=="mebel"||o.Type=="npc"||o.Type=="grzadka"))
        {
            Assert.That(o.ShadowSize.y,Is.GreaterThanOrEqualTo((float)registry.ShadowMinHeight),o.Id);
            Assert.That(o.ShadowAlpha,Is.InRange((float)registry.ShadowAlphaMin,(float)registry.ShadowAlphaMax),o.Id);
        }
    }
    [Test] public void BasiaIsDrawnInFrontOfHerTableBecauseSheStandsInFrontOfItsEnd()
    {
        var all=built.Root.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>();
        int basia=all.Single(g=>g.name=="G07").sortingOrder, table=all.Single(g=>g.name=="G04").sortingOrder, bench=all.Single(g=>g.name=="G05").sortingOrder;
        Assert.That(basia,Is.GreaterThan(table)); Assert.That(table,Is.GreaterThan(bench));
    }
}
