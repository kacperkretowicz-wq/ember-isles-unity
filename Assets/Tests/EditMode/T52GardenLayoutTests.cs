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

    [Test] public void SixBedsFormAnEvenThreeByTwoGridWithOneFlowerScale()
    {
        Assert.That(beds.Length,Is.EqualTo(6));
        Vector3? scale=null;int count=0;
        for(int i=0;i<6;i++){
            var bed=beds.GetValue(i);var soil=(SpriteRenderer)Field(bed,"soil");
            Assert.That(soil.bounds.center.x,Is.EqualTo(-1.55f+(i%3)*1.4f).Within(.0001f));
            Assert.That(soil.bounds.center.y,Is.EqualTo(1.2f-(i/3)*1.25f).Within(.0001f));
            foreach(SpriteRenderer flower in (Array)Field(bed,"flowers")){
                Assert.That(flower.gameObject.activeInHierarchy,Is.True);Assert.That(flower.sprite.pixelsPerUnit,Is.EqualTo(100));
                if(!scale.HasValue)scale=flower.transform.lossyScale;Assert.That(Vector3.Distance(flower.transform.lossyScale,scale.Value),Is.LessThan(.0001f));count++;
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
        var retired=world.Find("_Odlozone");Assert.That(retired,Is.Not.Null);Assert.That(retired.gameObject.activeSelf,Is.False);Assert.That(retired.childCount,Is.EqualTo(20));
        foreach(Transform t in retired)Assert.That(t.gameObject.activeSelf,Is.False);
        foreach(var root in world.Cast<Transform>().Where(t=>t.name.StartsWith("bush-")||t.name.StartsWith("tree-")||t.name.StartsWith("Latarnia")||t.name.StartsWith("Furtka")))Assert.That(root.localScale,Is.EqualTo(Vector3.one));
        Assert.That(world.Find("table").localScale,Is.EqualTo(world.Find("chair").localScale));
        var house=world.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"));Assert.That(house.localScale,Is.EqualTo(((Transform)Field(garden,"well")).localScale));
        foreach(var sr in world.GetComponentsInChildren<SpriteRenderer>(false).Where(s=>s.sprite&&s.enabled&&s.name!="Blask"&&!AssetDatabase.GetAssetPath(s.sprite).EndsWith("/grass-a.png")))Assert.That(sr.sprite.pixelsPerUnit,Is.EqualTo(100));
    }
}