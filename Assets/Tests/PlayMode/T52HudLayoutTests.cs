using System;using System.Collections;using System.IO;using System.Linq;using System.Reflection;using NUnit.Framework;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.TestTools;
public class T52HudLayoutTests
{
    object Field(object owner,string field)=>owner.GetType().GetField(field).GetValue(owner);
    [UnityTest] public IEnumerator StatusMessageFitsReservedHudBandAndChronicleReturnsAfterFade()
    {
#if UNITY_EDITOR
        const string key="MojOgrodek.ValidationSavePath";
        var previous=UnityEditor.SessionState.GetString(key,"");
        string directory=Path.Combine(Path.GetTempPath(),"Ogrodek-T52-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
        UnityEditor.SessionState.SetString(key,Path.Combine(directory,"save.json"));
#endif
        var load=SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);yield return load;
        var scene=SceneManager.GetSceneByName("MojOgrodekSprite");
        try{
            var scripts=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m=>m).ToArray();
            var garden=scripts.Single(m=>m.GetType().Name=="NativeGarden");var focus=scripts.Single(m=>m.GetType().Name=="GardenHudFocus");
            var card=(RectTransform)Field(focus,"statusCard");var status=(CanvasGroup)Field(focus,"statusVisibility");var task=(CanvasGroup)Field(focus,"taskVisibility");
            garden.GetType().GetMethod("Status").Invoke(garden,new object[]{"Dotknij rabatki. Kronika prowadzi przez ogród."});
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(status.alpha,Is.GreaterThan(.99f));Assert.That(task.alpha,Is.LessThan(.01f),"One message in the shared HUD slot");
            Assert.That(card.anchoredPosition.y,Is.GreaterThanOrEqualTo(-81));Assert.That(card.rect.height,Is.LessThanOrEqualTo(64.01f));
            var label=(UnityEngine.UI.Text)Field(garden,"statusLabel");Assert.That(label.text,Does.Contain("Dotknij rabatki"));
            yield return new WaitForSecondsRealtime(4.2f);
            Assert.That(status.alpha,Is.LessThan(.01f));Assert.That(task.alpha,Is.GreaterThan(.99f),"Chronicle chip returns after normal message fade");
        }finally{
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(key,previous);
#endif
        }
        yield return SceneManager.UnloadSceneAsync(scene);
    }
    [UnityTest] public IEnumerator FiveDockEntrancesAndCarePanelWorkWithoutAnimals()
    {
#if UNITY_EDITOR
        const string key="MojOgrodek.ValidationSavePath";
        var previous=UnityEditor.SessionState.GetString(key,"");
        string directory=Path.Combine(Path.GetTempPath(),"Ogrodek-T52-r2-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
        UnityEditor.SessionState.SetString(key,Path.Combine(directory,"save.json"));
#endif
        var load=SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);yield return load;
        var scene=SceneManager.GetSceneByName("MojOgrodekSprite");
        try{
            var scripts=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m=>m).ToArray();
            var garden=scripts.Single(m=>m.GetType().Name=="NativeGarden");var focus=scripts.Single(m=>m.GetType().Name=="GardenHudFocus");
            var tabs=(UnityEngine.UI.Button[])Field(garden,"tabs");
            Assert.That(tabs.Select(t=>t.GetComponentInChildren<UnityEngine.UI.Text>().text),Is.EqualTo(new[]{"Sklep","Spiżarnia","Urządź","Okolica","Album"}));
            var selection=(CanvasGroup)Field(focus,"selectionVisibility");var water=(CanvasGroup)Field(focus,"waterVisibility");
            yield return null;Assert.That(selection.alpha,Is.Zero);Assert.That(water.blocksRaycasts,Is.False);
            garden.GetType().GetMethod("SelectBed").Invoke(garden,new object[]{0});yield return null;
            Assert.That(selection.alpha,Is.EqualTo(1f));Assert.That(water.blocksRaycasts,Is.True);
            var sheet=(GameObject)Field(garden,"sheet");
            for(int i=0;i<5;i++){tabs[i].onClick.Invoke();yield return null;Assert.That(sheet.activeSelf,Is.True,"Dock "+i);Assert.That(selection.alpha,Is.Zero);garden.GetType().GetMethod("CloseSheet").Invoke(garden,null);}
            garden.GetType().GetMethod("ToggleWeather").Invoke(garden,null);yield return null;
            var visitor=(Transform)Field(garden,"visitor");Assert.That(visitor.gameObject.activeInHierarchy,Is.False,"Rain must not reactivate archived rabbit");
            var butterfly=scripts.Single(m=>m.GetType().Name=="GardenButterfly");Assert.That(butterfly.gameObject.activeInHierarchy,Is.False);
            Assert.That(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>()).Count(t=>t.name.StartsWith("Królik")||t.name=="Butterfly"),Is.Zero);
        }finally{
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(key,previous);
#endif
        }
        yield return SceneManager.UnloadSceneAsync(scene);
    }
}
