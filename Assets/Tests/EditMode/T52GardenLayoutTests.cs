using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Newtonsoft.Json.Linq;

public class T52GardenLayoutTests
{
    Scene previous, opened;
    MonoBehaviour garden;
    Type guard;
    Transform world;
    Array beds;
    object Field(object owner, string name) => owner.GetType().GetField(name).GetValue(owner);
    object Invoke(string method, params object[] args) => guard.GetMethod(method).Invoke(null, args);
    [SetUp] public void Setup()
    {
        previous=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/MojOgrodekSprite.unity");
        if(!scene.IsValid()||!scene.isLoaded) scene=opened=EditorSceneManager.OpenScene("Assets/Scenes/MojOgrodekSprite.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        garden=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(m=>m&&m.GetType().Name=="NativeGarden");
        var marker=garden.GetComponents<MonoBehaviour>().Single(m=>m.GetType().Name=="CozyWorldLayout");world=(Transform)Field(marker,"world");beds=(Array)Field(garden,"beds");
        guard=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ProtectedGarden")).First(t=>t!=null);
    }
    [TearDown] public void Cleanup(){if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);if(opened.IsValid())EditorSceneManager.CloseScene(opened,true);}

    [Test] public void SixEmptyBedsFormTheV3TwoByThreeGridWithOriginalFlowerIdentity()
    {
        Assert.That(beds.Length,Is.EqualTo(6));
        Vector3? scale=null;int count=0;
        for(int i=0;i<6;i++){
            var bed=beds.GetValue(i);var soil=((Transform)Field(bed,"root")).GetComponentsInChildren<SpriteRenderer>().Single(r=>r.sprite&&r.sprite.name=="bed-frame");
            var first=((Transform)Field(beds.GetValue(0),"root")).GetComponentsInChildren<SpriteRenderer>().Single(r=>r.sprite&&r.sprite.name=="bed-frame");
            float dx=first.bounds.size.x*.5f, dy=((SpriteRenderer)Field(beds.GetValue(0),"soil")).bounds.size.y*.5f;
            Assert.That(soil.bounds.center.x-first.bounds.center.x,Is.EqualTo(((i%3)-(i/3))*dx*1.035f).Within(.03f));
            Assert.That(soil.bounds.center.y-first.bounds.center.y,Is.EqualTo(-((i/3)+(i%3))*dy*1.035f).Within(.06f));
            foreach(SpriteRenderer flower in (Array)Field(bed,"flowers")){
                Assert.That(flower.gameObject.activeInHierarchy,Is.True);Assert.That(flower.sprite.pixelsPerUnit,Is.EqualTo(100));
                if(!scale.HasValue)scale=flower.transform.lossyScale;Assert.That(Vector3.Distance(flower.transform.lossyScale,scale.Value),Is.LessThan(.0001f));Assert.That(flower.enabled,Is.False,"Authored empty start keeps originals hidden");count++;
            }
        }
        Assert.That(count,Is.EqualTo(36));
    }
    [Test] public void ProtectedArtworkIdentityAndImporterMetadataSurviveTheExplicitLayoutChange()
    {
        Invoke("ValidateBaseline",garden);
        var old=JObject.Parse(File.ReadAllText("Docs/Evidence/T52/t02-baseline-before.json"));
        var current=JObject.Parse(Invoke("Snapshot",garden).ToString());
        Assert.That(JToken.DeepEquals(old["imports"],current["imports"]),Is.True,"No PPU, pivot, GUID or importer edits");
        var ids=old["objects"].Select(n=>(string)n["state"]["id"]).ToArray();
        Assert.That(current["objects"].Select(n=>(string)n["state"]["id"]).ToArray(),Is.EqualTo(ids));
        foreach(var node in old["nodes"]){
            var actual=current["nodes"].Single(n=>(string)n["id"]==(string)node["id"]);
            foreach(var sr in node["sprites"]){var live=actual["sprites"].Single(n=>(string)n["id"]==(string)sr["id"]);Assert.That(JToken.DeepEquals(sr["sprite"],live["sprite"]),Is.True);}
        }
    }
    [Test] public void SurplusPropsAreRetainedInactiveAndCategoryScalesAreConsistent()
    {
        var retired=world.Find("_Odlozone");Assert.That(retired,Is.Not.Null);Assert.That(retired.gameObject.activeSelf,Is.False);Assert.That(retired.childCount,Is.GreaterThanOrEqualTo(20));
        Assert.That(retired.Cast<Transform>().Any(t=>t.name.Contains("Dziewczynka")),Is.True);
        foreach(Transform t in retired)Assert.That(t.gameObject.activeSelf,Is.False);
        Assert.That(world.Cast<Transform>().Single(t=>t.name.StartsWith("Pielęgnacja")).gameObject.activeInHierarchy,Is.True,"The invisible touch watering tool is functional, not decorative clutter");
        Assert.That(world.Cast<Transform>().Count(t=>t.gameObject.activeInHierarchy&&(t.name.StartsWith("bush-")||t.name.StartsWith("tree-")||t.name.StartsWith("Studnia"))),Is.Zero);
        var camera=Camera.main;Assert.That(camera,Is.Not.Null);
        var house=world.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"));
        var renderers=house.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled&&r.sprite).ToArray();
        var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
        Assert.That(bounds.size.x/(camera.orthographicSize*2*.5625f),Is.GreaterThanOrEqualTo(.33f));
        foreach(var sr in world.GetComponentsInChildren<SpriteRenderer>(false).Where(s=>s.sprite&&s.enabled&&s.name!="Blask"&&!AssetDatabase.GetAssetPath(s.sprite).EndsWith("/grass-a.png")&&!s.name.StartsWith("T52 ")))Assert.That(sr.sprite.pixelsPerUnit,Is.EqualTo(100));
    }
    [Test] public void SavedLayoutPassesMeasuredValidatorIncludingHudAndNeighborContinuity()
    {
        var validator=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("T52LayoutValidator")).First(t=>t!=null);
        var report=JObject.Parse(validator.GetMethod("Validate").Invoke(null,null).ToString());
        Assert.That((bool)report["pass"],Is.True,report["checks"].ToString());
    }
    [Test] public void NewProfileStartsWithSixUnplantedBeds()
    {
        var field=garden.GetType().GetField("state");var previousState=field.GetValue(garden);
        try{
            garden.GetType().GetMethod("ResetState").Invoke(garden,null);
            var plants=(Array)Field(field.GetValue(garden),"plants");Assert.That(plants.Length,Is.EqualTo(6));
            foreach(var plant in plants){Assert.That((bool)Field(plant,"planted"),Is.False);Assert.That((float)Field(plant,"growth"),Is.Zero);}
        }finally{field.SetValue(garden,previousState);}
    }
    [Test] public void ActualCameraPanKeepsFrustumCornersWithinTwentyCellsPlusTwoMargin()
    {
        var boundary=world.Find("T52 v3 Działka 20x20").GetComponent<MonoBehaviour>();
        var cell=(Vector2)Field(boundary,"cellAxis");var center=(Vector2)Field(boundary,"center");
        var cameraObject=new GameObject("T52 isolated camera");
        try{
            var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;
            var gestureType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GardenCameraGesture")).First(t=>t!=null);
            var gesture=cameraObject.AddComponent(gestureType);
            gestureType.GetField("view").SetValue(gesture,camera);gestureType.GetField("parcel").SetValue(gesture,boundary);gestureType.GetField("worldScale").SetValue(gesture,3f/5.9f);
            foreach(float zoom in new[]{.45f,.6f,1f,1.4f})foreach(float aspect in new[]{9f/19.5f,9f/16f}){
                camera.aspect=aspect;camera.orthographicSize=(float)gestureType.GetMethod("SizeForZoom").Invoke(gesture,new object[]{zoom,aspect});
                gestureType.GetMethod("Pan").Invoke(gesture,new object[]{new Vector2(100000,-100000)});
                foreach(var corner in new[]{Vector2.zero,Vector2.one,Vector2.up,Vector2.right}){
                    var point=(Vector2)camera.ViewportToWorldPoint(new Vector3(corner.x,corner.y,camera.nearClipPlane))-center;
                    float u=(point.x/cell.x+point.y/cell.y)*.5f,v=(point.y/cell.y-point.x/cell.x)*.5f;
                    Assert.That(Mathf.Abs(u),Is.LessThanOrEqualTo(12.0001f));Assert.That(Mathf.Abs(v),Is.LessThanOrEqualTo(12.0001f));
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(cameraObject);}
    }
}
