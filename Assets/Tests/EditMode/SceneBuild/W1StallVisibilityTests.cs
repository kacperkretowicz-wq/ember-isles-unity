using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public class W1StallVisibilityTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void LayoutValidator_W4_StallIsFullyVisibleAndOldPositionIsRejected(bool restoreOldPosition)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var registry=AssetRegistry.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.registry.json"));
        var plan=ScenePlan.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.plan.json"));
        var settings=ScriptableObject.CreateInstance<PlanGridSettings>();
        settings.tileWidth=(float)registry.TileWidth;settings.tileHeight=(float)registry.TileHeight;settings.calibrated=true;
        Texture2D full=null;
        try
        {
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true };
            W1StartComposition.Configure(options);
            if(restoreOldPosition) options.AnchorOverride["G03"]=new Vector2(3.5f,-4.875f);
            var built=PlanSceneBuilder.Build(plan,settings,registry,options);
            SortingGroup.UpdateAllSortingGroups();
            var camera=new GameObject("W4 Visibility Camera").AddComponent<Camera>();
            camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.green;
            var required=built.Objects.Where(o=>new[]{"budynek","grzadka","mebel","npc"}.Contains(o.Type)).ToList();
            var frame=W1StartComposition.Frame(required,.18f);
            camera.transform.position=new Vector3(frame.center.x,frame.center.y,-10);camera.orthographicSize=frame.size;
            full=W1LoopRunner.Capture(camera);
            var measured=W1StallVisibility.Measure(built,registry,camera,full);
            Assert.That(measured.opaquePixels,Is.GreaterThan(10000),"real W4 sprite core must be measured");
            Assert.That(measured.inFrame,Is.True,"entire illustrated stall stays inside the start frame");
            if(restoreOldPosition)
            {
                Assert.That(measured.Pass,Is.False,"old position must fail even with correct depth sorting");
                Assert.That(measured.obscuredPixels,Is.GreaterThan(100),"house must actually hide the old position");
            }
            else
            {
                Assert.That(measured.obscuredPixels,Is.Zero,"roof, counter, posts and vegetables must all be visible");
                Assert.That(measured.Pass,Is.True);
                Assert.That(built.Root.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.name.StartsWith("G03")&&r.name.EndsWith("ContactShadow")),Is.EqualTo(1),"separate authored shadow is drawn once");
                Assert.That(PlanLogicValidator.Validate(File.ReadAllText("Tools/SceneLoop/Composition/w1-r7.plan.json"),registry).Pass,Is.True);
                Assert.That(plan.ApplyAllowed,Is.False);
            }
        }
        finally
        {
            if(full) Object.DestroyImmediate(full);
            Object.DestroyImmediate(settings);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
}
