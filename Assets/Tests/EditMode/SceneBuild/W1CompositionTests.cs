using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class W1CompositionTests
{
    [Test] public void LayoutValidator_W1R4_PorchContactAndEveryDecorationHasShadow()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var registry=AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath));
        var plan=ScenePlan.Parse(File.ReadAllText(W1StartComposition.PlanPath));
        var settings=ScriptableObject.CreateInstance<PlanGridSettings>();
        settings.tileWidth=(float)registry.TileWidth;settings.tileHeight=(float)registry.TileHeight;settings.calibrated=true;
        try
        {
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true };
            W1StartComposition.Configure(options);
            var built=PlanSceneBuilder.Build(plan,settings,registry,options);
            var house=built.Objects.Single(o=>o.Id=="G01");var entry=registry.House;
            var stall=built.Objects.Single(o=>o.Id=="G03");
            var stallPlan=plan.Objects.Single(o=>o.Id=="G03");
            // Anchor override and grid projection can differ by float rounding.
            Assert.That(Vector2.Distance(stall.Anchor,PlanSceneBuilder.W(settings.ToGrid(),stallPlan.BaseCenter)),Is.LessThanOrEqualTo(1e-3f),"rendered stall must occupy its validated W4 footprint");
            var r4Plan=ScenePlan.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r4.plan.json"));
            foreach(var id in new[]{"G01","G02","G04","G05","G06","G07","G08","G09","A01","A02","A03","A04","A05","A06"})
            {
                var current=plan.Objects.Single(o=>o.Id==id);var previous=r4Plan.Objects.Single(o=>o.Id==id);
                Assert.That(new[]{current.X,current.Y,current.W,current.H,current.Feet.X,current.Feet.Y},Is.EqualTo(new[]{previous.X,previous.Y,previous.W,previous.H,previous.Feet.X,previous.Feet.Y}),id+" transform unchanged since r4");
                Assert.That(new[]{current.Asset,current.Soil,current.Registry},Is.EqualTo(new[]{previous.Asset,previous.Soil,previous.Registry}),id+" artwork unchanged since r4");
            }
            // Contact on the porch boards just in front of the door, source PNG coordinates from top-left.
            var edge=house.Anchor+new Vector2((150-(float)entry.PivotX*entry.PixelW),(entry.PixelH-377-(float)entry.PivotY*entry.PixelH))*(float)registry.UnitsPerPixel(entry);
            var pathEnd=plan.Paths.Where(s=>s.Id.StartsWith("P02/")).Last().B;
            var end=settings.ToGrid().World(pathEnd);
            Assert.That(Vector2.Distance(edge,new Vector2((float)end.X,(float)end.Y)),Is.LessThan(.04f),"path reaches the real illustrated porch");
            var decorations=built.Objects.Where(o=>o.Type=="dekoracja").ToArray();
            Assert.That(decorations.Length,Is.GreaterThanOrEqualTo(20));
            foreach(var o in decorations)
            {
                Assert.That(o.ShadowSize.x,Is.GreaterThan(0),o.Id);
                Assert.That(registry.Get(o.RegistryId).Role,Is.EqualTo("swiat"),o.Id);
                Assert.That(registry.IsIconPath(registry.Get(o.RegistryId).Sprite),Is.False,o.Id);
            }
            Assert.That(plan.Objects.Count(o=>o.Draw&&o.Type=="grzadka"),Is.EqualTo(6));
            Assert.That(plan.ApplyAllowed,Is.False);
        }
        finally
        {
            Object.DestroyImmediate(settings);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
    [Test] public void LayoutValidator_W1R7_FitsAllInteractiveObjectsAtMockupScale()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var registry=AssetRegistry.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.registry.json"));
        var canonical=File.ReadAllText(ScenePlan.DefaultPath);
        var source=File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.plan.json");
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
            Assert.That(house.Visual.size.x*W1LoopRunner.Height/(2*frame.size),Is.InRange(778*.98,778*1.02),"existing mockup-scale gate with complete house and stall in frame");
            float halfWidth=frame.size*W1LoopRunner.Width/W1LoopRunner.Height;
            Assert.That(Mathf.Min(house.Visual.min.x,stall.Visual.min.x)-frame.center.x+halfWidth,Is.GreaterThanOrEqualTo(.059f),"left breathing space");
            Assert.That(frame.center.x+halfWidth-Mathf.Max(house.Visual.max.x,stall.Visual.max.x),Is.GreaterThanOrEqualTo(.059f),"right breathing space");
            foreach(var item in required)
            {
                Assert.That(item.Visual.min.x,Is.GreaterThanOrEqualTo(frame.center.x-halfWidth+.059f),item.Id+" left");
                Assert.That(item.Visual.max.x,Is.LessThanOrEqualTo(frame.center.x+halfWidth-.059f),item.Id+" right");
                Assert.That(item.Visual.min.y,Is.GreaterThanOrEqualTo(frame.center.y-frame.size+2*frame.size*W1LoopRunner.SafeBottom),item.Id+" above dock");
                Assert.That(item.Visual.max.y,Is.LessThanOrEqualTo(frame.center.y+frame.size-2*frame.size*W1LoopRunner.SafeTop),item.Id+" below HUD");
            }
            Assert.That(stall.Visual.size.x/house.Visual.size.x,Is.EqualTo(.41).Within(.001));
            Assert.That(stall.ShadowAlpha,Is.EqualTo(W1StartComposition.StallOpacity).Within(.0001));
            Assert.That(stall.Anchor,Is.EqualTo(W1StartComposition.StallAnchor));
            foreach(var id in new[]{"G01","G04","G05","G06","G07","A01","A02","A03","A04","A05","A06"})
                Assert.That(after.Objects.Single(o=>o.Id==id).Visual,Is.EqualTo(before.Objects.Single(o=>o.Id==id).Visual),id);
            Assert.That(after.PathPolygons.Count,Is.EqualTo(before.PathPolygons.Count));
            for(int i=0;i<before.PathPolygons.Count;i++) CollectionAssert.AreEqual(before.PathPolygons[i],after.PathPolygons[i]);
            Assert.That(File.ReadAllText(ScenePlan.DefaultPath),Is.EqualTo(canonical));
            Assert.That(plan.ApplyAllowed,Is.False);
        }
        finally
        {
            Object.DestroyImmediate(settings);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
}
