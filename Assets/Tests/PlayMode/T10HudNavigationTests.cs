using System;using System.Collections;using System.IO;using System.Linq;using NUnit.Framework;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.TestTools;
public class T10HudNavigationTests {
 [UnityTest] public IEnumerator FourEntrancesKeepCentralChronicleHiddenAndDoNotChangeResources(){
#if UNITY_EDITOR
 const string key="MojOgrodek.ValidationSavePath";var previous=UnityEditor.SessionState.GetString(key,"");UnityEditor.SessionState.SetString(key,Path.Combine(Application.temporaryCachePath,"T10-"+Guid.NewGuid().ToString("N")+".json"));
#endif
 yield return SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);var scene=SceneManager.GetSceneByName("MojOgrodekSprite");
 try{yield return null;var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();var g=all.Single(b=>b&&b.GetType().Name=="NativeGarden");var t=g.GetType();var f=all.Single(b=>b&&b.GetType().Name=="GardenHudFocus");var ft=f.GetType();var task=(CanvasGroup)ft.GetField("taskVisibility").GetValue(f);var state=t.GetField("state").GetValue(g);var coins=state.GetType().GetField("coins").GetValue(state);var dew=state.GetType().GetField("dew").GetValue(state);for(int i=0;i<4;i++){t.GetMethod("ShowPage").Invoke(g,new object[]{i});yield return null;yield return null;Assert.That(task.alpha,Is.Zero);Assert.That(task.blocksRaycasts,Is.False);var nav=(RectTransform)ft.GetField("navigationRow").GetValue(f);Assert.That(nav.gameObject.activeInHierarchy,Is.True);}t.GetMethod("CloseSheet").Invoke(g,null);yield return null;Assert.That(state.GetType().GetField("coins").GetValue(state),Is.EqualTo(coins));Assert.That(state.GetType().GetField("dew").GetValue(state),Is.EqualTo(dew));var camera=(Camera)t.GetField("gardenCamera").GetValue(g);Assert.That(float.IsFinite(camera.orthographicSize)&&camera.orthographicSize>0,Is.True);}
 finally{
#if UNITY_EDITOR
 UnityEditor.SessionState.SetString(key,previous);
#endif
 }
 yield return SceneManager.UnloadSceneAsync(scene);
 }
}