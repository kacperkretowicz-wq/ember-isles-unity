using System.Collections;
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class T08ZdzislawActivityTests
{
    [UnityTest]
    public IEnumerator ZdzislawCompletesNotesAndCancelsEveryPhaseWithCooldownAndReducedMotion()
    {
#if UNITY_EDITOR
        const string key="MojOgrodek.ValidationSavePath";
        string oldProfile=UnityEditor.SessionState.GetString(key,"");
        string directory=Path.Combine(Path.GetTempPath(),"Ogrodek-T08-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);UnityEditor.SessionState.SetString(key,Path.Combine(directory,"save.json"));
        var previous=SceneManager.GetActiveScene();
        var load=SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);yield return load;
        var scene=SceneManager.GetSceneByName("MojOgrodekSprite");SceneManager.SetActiveScene(scene);
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GardenZdzislawT08Evidence")).First(t=>t!=null);
        var go=new GameObject("T08 test only");SceneManager.MoveGameObjectToScene(go,scene);
        var runner=go.AddComponent(type);type.GetField("outputDirectory").SetValue(runner,directory);
        float deadline=Time.realtimeSinceStartup+180;
        try
        {
            while(!(bool)type.GetProperty("Finished").GetValue(runner)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That((bool)type.GetProperty("Finished").GetValue(runner),Is.True,"T08 timed out");
            Assert.That((bool)type.GetProperty("Passed").GetValue(runner),Is.True,type.GetProperty("Failure").GetValue(runner)?.ToString());
        }
        finally{UnityEngine.Object.DestroyImmediate(go);UnityEditor.SessionState.SetString(key,oldProfile);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        yield return SceneManager.UnloadSceneAsync(scene);
#else
        yield break;
#endif
    }
}
