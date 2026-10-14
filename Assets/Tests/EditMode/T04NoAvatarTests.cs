using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public class T04NoAvatarTests {
const string ScenePath="Assets/Scenes/MojOgrodekSprite.unity";
Scene previous,opened;
[SetUp] public void Setup(){previous=SceneManager.GetActiveScene();opened=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);}
[TearDown] public void Cleanup(){if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);if(opened.IsValid())EditorSceneManager.CloseScene(opened,true);}
[Test] public void ProductionSceneHasNoRetiredActorOrBindingAndKeepsResidents(){
 var all=opened.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
 Assert.That(all.Any(t=>t.name.Contains("Dziewczynka")||t.name.Contains("Garderoby")),Is.False);
 var scripts=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).ToArray();Assert.That(scripts.All(s=>s),Is.True,"Missing runtime script");
 Assert.That(scripts.Any(s=>s.GetType().Name.StartsWith("CozyPlayer")||s.GetType().Name=="CozyLayeredCharacter"),Is.False);
 var g=scripts.Single(s=>s.GetType().Name=="NativeGarden");Assert.That(g.GetType().GetField("cozyPlayerWork"),Is.Null);
 Assert.That(all.Any(t=>t.name=="Basia"),Is.True);Assert.That(all.Any(t=>t.name=="Pan Zdzisław"),Is.True);
 Assert.That(g.GetType().GetField("halina").GetValue(g),Is.Not.Null);
 foreach(var name in new[]{"GardenResidentActivity","GardenZdzislawObservation"})Assert.That(scripts.Any(s=>s.GetType().Name==name),Is.True,name);
}
[Test] public void RemovedAssetsAreAbsentFromLibraryPrefabsAndEnabledBuildDependencies(){
 var retired=JArray.Parse(File.ReadAllText("Docs/Evidence/T04/retired-assets.json"));
 var inputs=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).Concat(AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath)).ToArray();
 Assert.That(inputs,Does.Contain(ScenePath));var deps=AssetDatabase.GetDependencies(inputs,true);
 foreach(var item in retired){var p=(string)item["path"];Assert.That(File.Exists(p),Is.False,p);Assert.That(AssetDatabase.LoadMainAssetAtPath(p),Is.Null,p);Assert.That(deps,Does.Not.Contain(p));foreach(var input in inputs)Assert.That(File.ReadAllText(input),Does.Not.Contain((string)item["guid"]),input);}
 foreach(var path in AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath)){
  var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);foreach(var t in root.GetComponentsInChildren<Transform>(true)){
   Assert.That(t.name,Does.Not.Contain("Dziewczynka"),path);
   Assert.That(t.GetComponents<MonoBehaviour>().All(s=>s),Is.True,path+": missing script");
  }
 }
}
}
