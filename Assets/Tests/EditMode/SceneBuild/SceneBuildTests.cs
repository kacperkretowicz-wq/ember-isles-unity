using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using UnityEditor;

public class SceneBuildTests
{
    const string Small="{\"schema_version\":2,\"zatwierdzenie\":{\"apply_allowed\":true},\"layout_ogrodu\":{\"obiekty\":[{\"id\":\"test\",\"x\":0,\"y\":0,\"w\":1,\"h\":1,\"asset\":\"Assets/missing-w0.prefab\"}],\"sciezki\":[{\"id\":\"p\",\"szerokosc_kafelki\":1,\"punkty\":[[0,0],[2,0]]},{\"id\":\"t\",\"szerokosc_kafelki\":1,\"punkty\":[[1,0],[1,1]]}]}}";
    [Test] public void ProjectionMatchesIsometricAxes()
    {
        var g=new Ember.SceneBuild.Grid();Assert.That(g.World(new Point(2,0)).X,Is.EqualTo(1));Assert.That(g.World(new Point(2,0)).Y,Is.EqualTo(-.5));Assert.That(g.World(new Point(0,2)).X,Is.EqualTo(-1));
    }
    [Test] public void GraphSplitsTJunctionAndReportsDeadEnds()
    {
        var p=ScenePlan.Parse(Small);Assert.That(p.Paths.Count,Is.EqualTo(3));Assert.That(p.Paths.Count(e=>e.A.Equals(new Point(1,0))||e.B.Equals(new Point(1,0))),Is.EqualTo(3));Assert.That(p.Diagnostics,Is.Not.Empty);
    }
    [Test] public void ExampleRetainsApprovalAndGateGaps()
    {
        var p=ScenePlan.Parse(File.ReadAllText(PlanSceneBuilder.Example));Assert.That(p.ApplyAllowed,Is.False);
        foreach(var gate in p.Objects.Where(o=>o.Type=="brama")) Assert.That(p.Fence.Any(s=>Point.Lerp(s.A,s.B,.5).Distance(gate.Feet)<.5),Is.False);
        Assert.That(p.Objects.Count(o=>o.Draw&&o.Type=="grzadka"),Is.EqualTo(6));
    }
    [Test] public void CrossingEdgesBecomeFourGraphEdges()
    {
        var p=ScenePlan.Parse(Small.Replace("[[1,0],[1,1]]","[[1,-1],[1,1]]"));
        Assert.That(p.Paths.Count,Is.EqualTo(4));
    }
    [Test] public void DuplicateIdAndZeroEdgeAreRejected()
    {
        Assert.Throws<FormatException>(()=>ScenePlan.Parse(Small.Replace("\"id\":\"test\"","\"id\":\"\"")));
        Assert.Throws<FormatException>(()=>ScenePlan.Parse(Small.Replace("[2,0]","[0,0]")));
    }
    [Test] public void BuildRegeneratesOnlyOwnedRootAndUndoRestoresPrevious()
    {
        // Replace the runner's untitled scene; additive creation rejects unsaved scenes.
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var settings=ScriptableObject.CreateInstance<PlanGridSettings>();settings.calibrated=true;settings.tileHeight=.65f;
        var registry=AssetRegistry.Parse(AssetRegistryTests.Mini);
        const string bed="{\"schema_version\":2,\"zatwierdzenie\":{\"apply_allowed\":true},\"layout_ogrodu\":{\"obiekty\":[{\"id\":\"test\",\"typ\":\"grzadka\",\"x\":0,\"y\":0,\"w\":2,\"h\":2,\"asset\":\"Assets/ImportedEmber/bed-frame.png\"}],\"sciezki\":[]}}";
        try
        {
            var untouched=new GameObject("Protected existing");var p=ScenePlan.Parse(bed);
            var first=PlanSceneBuilder.Build(p,settings,registry,new PlanBuildOptions()).Root;
            var pos=first.transform.Find("test").position;
            var second=PlanSceneBuilder.Build(p,settings,registry,new PlanBuildOptions()).Root;
            Assert.That(scene.GetRootGameObjects().Count(g=>g.GetComponent<GeneratedPlanRoot>()),Is.EqualTo(1));Assert.That(second.transform.Find("test").position,Is.EqualTo(pos));Assert.That(untouched,Is.Not.Null);
            Undo.PerformUndo();Assert.That(scene.GetRootGameObjects().Count(g=>g.GetComponent<GeneratedPlanRoot>()),Is.EqualTo(1));
            p.ApplyAllowed=false;Assert.Throws<InvalidOperationException>(()=>PlanSceneBuilder.Build(p,settings,registry,new PlanBuildOptions()));Assert.That(untouched,Is.Not.Null);
            // A missing registry entry refuses the build instead of drawing a magenta placeholder.
            Assert.Throws<InvalidOperationException>(()=>PlanSceneBuilder.Build(ScenePlan.Parse(Small),settings,registry,new PlanBuildOptions()));
        }
        finally { UnityEngine.Object.DestroyImmediate(settings);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
    Texture2D shot,mock,diff;
    RenderOptions options;
    ScenePlan plan;
    PixelMapping mapping;
    void SetupImage()
    {
        shot=new Texture2D(64,64);mock=new Texture2D(64,64);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){shot.SetPixel(x,y,Color.white);mock.SetPixel(x,y,Color.white);}
        shot.Apply();mock.Apply();options=new RenderOptions { devices=Array.Empty<DeviceProfile>(),diffColumns=2,diffRows=2 };
        plan=new ScenePlan();plan.Objects.Add(new PlanObject {Id="o",Feet=new Point(0,0),W=1,H=1});mapping=new PixelMapping {origin=new Vector2(32,32),axisX=new Vector2(10,-5),axisY=new Vector2(-10,-5)};
    }
    RenderReport Run()=>RenderCheck.Analyze(shot,plan,mapping,options,mock,out diff);
    [TearDown] public void Cleanup(){if(shot)UnityEngine.Object.DestroyImmediate(shot);if(mock)UnityEngine.Object.DestroyImmediate(mock);if(diff)UnityEngine.Object.DestroyImmediate(diff);}
    [Test] public void MissingShadowFailsAndDarkEllipsePasses()
    {
        SetupImage();Assert.That(Run().findings.Single(f=>f.rule=="shadow").pass,Is.False);UnityEngine.Object.DestroyImmediate(diff);
        for(int y=30;y<=32;y++)for(int x=28;x<=36;x++)shot.SetPixel(x,y,Color.gray);
        shot.Apply();Assert.That(Run().findings.Single(f=>f.rule=="shadow").pass,Is.True);
    }
    [Test] public void BackgroundUnderFeetFails()
    {
        SetupImage();shot.SetPixel(32,31,Color.clear);shot.Apply();Assert.That(Run().findings.Single(f=>f.rule=="ground").pass,Is.False);
    }
    [Test] public void BrokenPathFailsAndSolidPathPasses()
    {
        SetupImage();plan.Paths.Add(new Segment {Id="p",A=new Point(0,0),B=new Point(1,0),Width=1});Assert.That(Run().findings.Single(f=>f.rule=="path").pass,Is.False);UnityEngine.Object.DestroyImmediate(diff);
        for(int i=0;i<=100;i++){var p=Vector2.Lerp(mapping.Pixel(new Point(0,0)),mapping.Pixel(new Point(1,0)),i/100f);shot.SetPixel((int)p.x,(int)p.y,options.pathColor);}shot.Apply();Assert.That(Run().findings.Single(f=>f.rule=="path").pass,Is.True);
    }
    [Test] public void CenterBoundsFitAllProfiles()
    {
        SetupImage();options.devices=DeviceProfile.Defaults();options.bounds["o"]=new Rect(28,28,8,8);
        Assert.That(Run().findings.Where(f=>f.rule.StartsWith("safe-area")).All(f=>f.pass),Is.True);
    }
    [Test] public void DegenerateMappingIsRejected()
    {
        SetupImage();mapping.axisY=mapping.axisX;Assert.Throws<ArgumentException>(()=>Run());
    }
    [Test] public void HudAndNotchCollisionsFailOnAllProfiles()
    {
        SetupImage();options.devices=DeviceProfile.Defaults();options.bounds["o"]=new Rect(30,60,4,4);Assert.That(Run().findings.Where(f=>f.rule.StartsWith("safe-area")).All(f=>!f.pass),Is.True);
    }
    [Test] public void ImageGridDetectsChangedCellAndWritesArtifacts()
    {
        SetupImage();Assert.That(Run().findings.Where(f=>f.rule=="image-difference").All(f=>f.pass),Is.True);UnityEngine.Object.DestroyImmediate(diff);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)shot.SetPixel(x,y,Color.black);shot.Apply();
        string stem=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"check");
        try { var r=RenderCheck.Write(shot,plan,mapping,options,mock,stem);Assert.That(r.findings.Count(f=>f.rule=="image-difference"&&!f.pass),Is.EqualTo(1));Assert.That(File.Exists(stem+".json")&&File.Exists(stem+".png"),Is.True); }
        finally { Directory.Delete(Path.GetDirectoryName(stem),true); }
    }
}
