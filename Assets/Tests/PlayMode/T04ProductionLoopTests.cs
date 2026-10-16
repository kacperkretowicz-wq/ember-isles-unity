using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class T04ProductionLoopTests {
static object Field(object o,string n)=>o.GetType().GetField(n).GetValue(o);
static void Set(object o,string n,object value)=>o.GetType().GetField(n).SetValue(o,value);
static string Hash(string p)=>File.Exists(p)?BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(p))):"absent";
[UnityTest] public IEnumerator AuthoredGardenWaterAndHarvestWithoutAvatarPreserveNormalSave(){
#if UNITY_EDITOR
 const string key="MojOgrodek.ValidationSavePath";var previous=UnityEditor.SessionState.GetString(key,"");
 var profile=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");var hash=Hash(profile);
 var directory=Path.Combine(Path.GetTempPath(),"Ogrodek-T04-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);UnityEditor.SessionState.SetString(key,Path.Combine(directory,"save.json"));
#endif
 var oldTime=Time.timeScale;Time.timeScale=0;yield return SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);
 var scene=SceneManager.GetSceneByName("MojOgrodekSprite");AsyncOperation unload=null;
 try{
 var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
 Assert.That(all.Any(t=>t.name.Contains("Dziewczynka")||t.GetComponents<MonoBehaviour>().Any(c=>c&&c.GetType().Name.StartsWith("CozyPlayer"))),Is.False);
 var scripts=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).ToArray();Assert.That(scripts.All(s=>s),Is.True);
 var g=scripts.Single(s=>s.GetType().Name=="NativeGarden");Assert.That(Field(g,"halina"),Is.Not.Null);
 foreach(var name in new[]{"GardenResidentActivity","GardenZdzislawObservation"})Assert.That(scripts.Any(s=>s.GetType().Name==name&&s.enabled),Is.True,name);
 var save=Field(g,"state");var plant=((Array)Field(save,"plants")).GetValue(0);Set(plant,"planted",true);Set(plant,"growth",1f);Set(plant,"moisture",40f);Set(plant,"watered",0);
 var method=g.GetType().GetMethod("ReceiveCareCallback");
 var water=method.Invoke(g,new object[]{null,"water",0,true});Assert.That(Field(water,"committed"),Is.True);Assert.That(Field(plant,"moisture"),Is.EqualTo(70f));
 var harvested=method.Invoke(g,new object[]{null,"harvest",0,true});Assert.That(Field(harvested,"committed"),Is.True);Assert.That((int)Field(harvested,"itemDelta"),Is.GreaterThan(0));
 Assert.That(g.GetType().GetProperty("IsWorking").GetValue(g),Is.False);
 }finally{Time.timeScale=oldTime;unload=SceneManager.UnloadSceneAsync(scene);}
 yield return unload;
#if UNITY_EDITOR
 UnityEditor.SessionState.SetString(key,previous);Assert.That(Hash(profile),Is.EqualTo(hash),"Normal profile unchanged");
#endif
 }
}
