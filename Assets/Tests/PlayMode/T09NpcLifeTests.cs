using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class T09NpcLifeTests
{
    [UnityTest, Timeout(660000)] public IEnumerator AutonomousLifeCompletesOneHundredActivitiesWithoutProductionOrDeadlock()
    {
#if UNITY_EDITOR
        const string key="MojOgrodek.ValidationSavePath";
        string old=UnityEditor.SessionState.GetString(key,"");
        string directory=Path.Combine(Application.dataPath,"../Library/T09/PlayModeEvidence");Directory.CreateDirectory(directory);
        UnityEditor.SessionState.SetString(key,Path.Combine(directory,"fixture.json"));
        int previousFps=Application.targetFrameRate,previousVsync=QualitySettings.vSyncCount;
        var previous=SceneManager.GetActiveScene();
        yield return SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);
        var scene=SceneManager.GetSceneByName("MojOgrodekSprite");SceneManager.SetActiveScene(scene);
        // Fixed capture steps need throughput, not the garden's player FPS cap.
        if(Application.isBatchMode){Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;}
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GardenNpcT09Evidence")).First(t=>t!=null);
        var go=new GameObject("T09 test only");SceneManager.MoveGameObjectToScene(go,scene);
        var runner=go.AddComponent(type);type.GetField("outputDirectory").SetValue(runner,directory);
        float deadline=Time.realtimeSinceStartup+600;
        try
        {
            while(!(bool)type.GetProperty("Finished").GetValue(runner) && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That((bool)type.GetProperty("Finished").GetValue(runner),Is.True,"T09 real-time deadline");
            Assert.That((bool)type.GetProperty("Passed").GetValue(runner),Is.True,type.GetProperty("Failure").GetValue(runner)?.ToString());
        }
        finally {Application.targetFrameRate=previousFps;QualitySettings.vSyncCount=previousVsync;UnityEngine.Object.DestroyImmediate(go);UnityEditor.SessionState.SetString(key,old);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        yield return SceneManager.UnloadSceneAsync(scene);
#else
        yield break;
#endif
    }
}
