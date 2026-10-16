using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class W1CompositionTests
{
    [Test] public void LayoutValidator_W1R2_FitsActualObjectsAtMockupScaleWithoutMovingPaths()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var registry=AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
        var source=File.ReadAllText(ScenePlan.DefaultPath);
        var plan=ScenePlan.Parse(source);
        var settings=ScriptableObject.CreateInstance<PlanGridSettings>();
        settings.tileWidth=(float)registry.TileWidth; settings.tileHeight=(float)registry.TileHeight; settings.calibrated=true;
        try
        {
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true };
            var before=PlanSceneBuilder.Build(plan,settings,registry,options);
            W1StartComposition.Configure(options);
            var after=PlanSceneBuilder.Build(plan,settings,registry,options);
            var required=after.Objects.Where(o=>new[]{"budynek","grzadka","mebel","npc"}.Contains(o.Type)).ToList();
            var frame=W1StartComposition.Frame(required,.18f);
            var house=after.Objects.Single(o=>o.Id=="G01");
            var stall=after.Objects.Single(o=>o.Id=="G03");
            Assert.That(house.Visual.size.x*W1LoopRunner.Height/(2*frame.size),Is.EqualTo(778).Within(.01));
            Assert.That(stall.Visual.size.x/house.Visual.size.x,Is.EqualTo(.41).Within(.001));
            Assert.That(stall.ShadowAlpha,Is.EqualTo(W1StartComposition.StallOpacity).Within(.0001));
            Assert.That(stall.Anchor,Is.EqualTo(W1StartComposition.StallAnchor));
            foreach(var id in new[]{"G01","G04","G05","G06","G07","A01","A02","A03","A04","A05","A06"})
                Assert.That(after.Objects.Single(o=>o.Id==id).Visual,Is.EqualTo(before.Objects.Single(o=>o.Id==id).Visual),id);
            Assert.That(after.PathPolygons.Count,Is.EqualTo(before.PathPolygons.Count));
            for(int i=0;i<before.PathPolygons.Count;i++) CollectionAssert.AreEqual(before.PathPolygons[i],after.PathPolygons[i]);
            Assert.That(File.ReadAllText(ScenePlan.DefaultPath),Is.EqualTo(source));
            Assert.That(plan.ApplyAllowed,Is.False);
        }
        finally
        {
            Object.DestroyImmediate(settings);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
}
