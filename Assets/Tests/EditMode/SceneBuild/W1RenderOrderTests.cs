using System.Linq;
using System.IO;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Regression: a visible bench in front of Basia must fail even when component orders look plausible.
// Transparent sprite edges must remain valid when the ground-anchor ordering is correct.
public class W1RenderOrderTests
{
    GameObject root, cameraObject;
    Camera camera;
    Texture2D texture, shot;
    Sprite sprite;
    BuildResult built;

    [SetUp] public void Setup()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject("Order fixture"); built=new BuildResult { Root=root };
        cameraObject=new GameObject("Camera"); camera=cameraObject.AddComponent<Camera>();
        camera.orthographic=true; camera.orthographicSize=2;
        camera.transform.position=new Vector3(0,0,-10);
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.white;
        texture=new Texture2D(8,8,TextureFormat.RGBA32,false);
        for(int y=0;y<8;y++) for(int x=0;x<8;x++)
            texture.SetPixel(x,y,new Color(1,1,1,x==0||y==0||x==7||y==7?.4f:1));
        texture.Apply(); sprite=Sprite.Create(texture,new Rect(0,0,8,8),new Vector2(.5f,.5f),4);
        Add("back",.2f,Color.blue); Add("front",-.2f,Color.red);
        SortingGroup.UpdateAllSortingGroups();
    }
    void Add(string id,float y,Color color)
    {
        var go=new GameObject(id); go.transform.SetParent(root.transform); go.transform.position=new Vector2(0,y);
        go.AddComponent<SortingGroup>().sortingOrder=PlanSceneBuilder.DepthOrder(y);
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.color=color;
        built.Objects.Add(new BuiltObject { Id=id,Name=id,RegistryId="fixture",Anchor=go.transform.position,Visual=sr.bounds });
    }
    [TearDown] public void Clean()
    {
        if(shot) Object.DestroyImmediate(shot);
        Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
    [Test] public void CorrectOrderWithTransparentEdgesPasses()
    {
        shot=W1LoopRunner.Capture(camera);
        var checks=W1LoopRunner.AnalyzeDrawOrder(camera,built,shot);
        Assert.That(checks.Count,Is.EqualTo(2));
        Assert.That(checks.All(c=>c.pass),Is.True);
    }
    [Test] public void ReversedVisibleOrderFailsAndOriginalOrdersAreRestored()
    {
        var front=root.transform.Find("front").GetComponent<SortingGroup>();
        front.sortingOrder=-100; SortingGroup.UpdateAllSortingGroups();
        shot=W1LoopRunner.Capture(camera);
        var checks=W1LoopRunner.AnalyzeDrawOrder(camera,built,shot);
        Assert.That(checks.Single(c=>c.id=="front").pass,Is.False);
        Assert.That(checks.Any(c=>!c.pass&&c.x>=0&&c.y>=0),Is.True);
        Assert.That(front.sortingOrder,Is.EqualTo(-100),"diagnostics must restore the captured scene");
    }
    [Test] public void CaptureRestoresActiveRenderTexture()
    {
        var previous=RenderTexture.active;
        var external=new RenderTexture(16,16,0); external.Create(); RenderTexture.active=external;
        try
        {
            shot=W1LoopRunner.Capture(camera);
            Assert.That(RenderTexture.active,Is.SameAs(external));
            Assert.That(camera.targetTexture,Is.Null);
        }
        finally { RenderTexture.active=previous; external.Release(); Object.DestroyImmediate(external); }
    }
    [TestCase(false)]
    [TestCase(true)]
    public void PathRasterToleranceStillRejectsAnEightPixelGap(bool broken)
    {
        var registry=AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
        var path=registry.Entries.First(e=>e.Role=="proceduralny"&&e.Types.Contains("sciezka"));
        var rgb=AssetRegistry.ParseColor(path.StyleText("kolor","#EAD8AE"));
        var color=new Color((float)rgb[0],(float)rgb[1],(float)rgb[2]);
        shot=new Texture2D(W1LoopRunner.Width,W1LoopRunner.Height);
        var pixels=Enumerable.Repeat(color,shot.width*shot.height).ToArray();
        if(broken) for(int y=0;y<shot.height;y++) for(int x=536;x<544;x++) pixels[y*shot.width+x]=Color.black;
        shot.SetPixels(pixels); shot.Apply();
        built.PathPolygons.Add(new[]{new Vector2(-.6f,.2f),new Vector2(.6f,.2f),new Vector2(.6f,-.2f),new Vector2(-.6f,-.2f)});
        var checks=W1LoopRunner.AnalyzePathPixels(camera,built,shot,registry);
        Assert.That(checks.Single(c=>c.rule=="sciezka-ciagla").pass,Is.EqualTo(!broken));
    }
}
