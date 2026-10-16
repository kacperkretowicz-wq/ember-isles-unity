using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class T11TouchIntegrationTests
{
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Get(object o,string n)=>o.GetType().GetField(n,Any).GetValue(o);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Any).Invoke(o,a);
    static object Prop(object o,string n)=>o.GetType().GetProperty(n,Any).GetValue(o);
    Scene scene;
    string previous;
    [UnitySetUp] public IEnumerator Setup()
    {
#if UNITY_EDITOR
        previous=UnityEditor.SessionState.GetString("MojOgrodek.ValidationSavePath","");
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath",Path.Combine(Application.temporaryCachePath,"T11-"+Guid.NewGuid().ToString("N")+".json"));
#endif
        yield return SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);
        scene=SceneManager.GetSceneByName("MojOgrodekSprite");yield return null;yield return null;
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath",previous);
#endif
    }
    Component Find(string n)=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c=>c&&c.GetType().Name==n);
    [UnityTest] public IEnumerator LargeCardSelectsAllAndOneButtonCommitsWholeGroup()
    {
        var garden=Find("NativeGarden");var selection=Find("GardenSelection");
        var state=Get(garden,"state");var plants=(Array)Get(state,"plants");string before=JsonUtility.ToJson(state);
        var label=(Text)Get(garden,"bedLabel");var button=label.transform.parent.GetComponent<Button>();
        Assert.That(button,Is.Not.Null);
        Assert.That(((RectTransform)button.transform).rect.height,Is.GreaterThanOrEqualTo(64));
        button.onClick.Invoke();yield return null;
        Assert.That(Prop(selection,"Count"),Is.EqualTo(plants.Length));
        Assert.That(JsonUtility.ToJson(state),Is.EqualTo(before),"Selecting never harvests or spends resources");
        Assert.That(((Text)((Button)Get(garden,"waterButton")).GetComponentInChildren<Text>()).text,Does.Contain("grupę"));
        int completed=(int)Prop(garden,"CompletedActions");
        ((Button)Get(garden,"waterButton")).onClick.Invoke();yield return null;
        Assert.That((int)Prop(garden,"CompletedActions")-completed,Is.EqualTo(plants.Length));
        Assert.That(Prop(selection,"Count"),Is.EqualTo(0));
        foreach(var plant in plants)Assert.That(Get(plant,"watered"),Is.EqualTo(1));
        Assert.That(label.text,Does.Not.Contain("Wyczyść"));
        button.onClick.Invoke();yield return null;button.onClick.Invoke();yield return null;
        Assert.That(Prop(selection,"Count"),Is.EqualTo(0));
    }
    [UnityTest] public IEnumerator ModalAndScrollUiCaptureBeforeWorldAndCancellationRestoresSelection()
    {
        var garden=Find("NativeGarden");var selection=Find("GardenSelection");var camera=Find("GardenCameraGesture");
        Call(selection,"Add",1);Call(selection,"BeginStroke");Call(selection,"Add",3);
        Call(camera,"CancelGesture");
        Assert.That((int[])Prop(selection,"Targets"),Is.EqualTo(new[]{1}));
        Assert.That(Prop(camera,"SuppressWorldTap"),Is.True);
        Assert.That(Prop(camera,"WorldTapThisFrame"),Is.False);
        Call(garden,"ShowTab",0);yield return null;yield return null;
        Assert.That(Call(camera,"OverUi",new Vector2(1,1)),Is.True,"Modal consumes even an uncovered world point");
        var sheet=(GameObject)Get(garden,"sheet");
        var scroll=sheet.GetComponentsInChildren<ScrollRect>(true).FirstOrDefault();
        Assert.That(scroll,Is.Not.Null);
        string before=JsonUtility.ToJson(Get(garden,"state"));
        for(int i=0;i<5;i++){scroll.normalizedPosition=new Vector2(0,i/4f);yield return null;}
        Assert.That(JsonUtility.ToJson(Get(garden,"state")),Is.EqualTo(before));
        Call(garden,"CloseSheet");yield return null;
    }

    [UnityTest] public IEnumerator SecondFingerPointerCancelAndLayoutChangeNeverCommitOrTap()
    {
        var garden=Find("NativeGarden");var selection=Find("GardenSelection");var camera=Find("GardenCameraGesture");
        string before=JsonUtility.ToJson(Get(garden,"state"));
        Call(selection,"Add",1);Call(selection,"BeginStroke");Call(selection,"Add",3);
        var a=new Vector2(Screen.width*.4f,Screen.height*.5f);
        var b=new Vector2(Screen.width*.6f,Screen.height*.5f);
        camera.GetType().GetField("pointer",Any).SetValue(camera,42);
        Call(camera,"Pinch",a,b,Vector2.zero,Vector2.zero);
        Assert.That(camera.GetType().GetField("pointer",Any).GetValue(camera),Is.EqualTo(int.MinValue));
        Assert.That((int[])Prop(selection,"Targets"),Is.EqualTo(new[]{1}));
        Assert.That(Prop(camera,"WorldTapThisFrame"),Is.False);
        Call(selection,"BeginStroke");Call(selection,"Add",3);Call(camera,"CancelGesture");
        Assert.That((int[])Prop(selection,"Targets"),Is.EqualTo(new[]{1}));
        Call(selection,"BeginStroke");Call(selection,"Add",3);
        camera.GetType().GetField("screenWidth",Any).SetValue(camera,-1);
        camera.GetType().GetField("pointer",Any).SetValue(camera,42);
        Call(camera,"Update");
        Assert.That(camera.GetType().GetField("pointer",Any).GetValue(camera),Is.EqualTo(int.MinValue));
        Assert.That(camera.GetType().GetField("untilRelease",Any).GetValue(camera),Is.False);
        Assert.That((int[])Prop(selection,"Targets"),Is.EqualTo(new[]{1}));
        Assert.That(Prop(camera,"WorldTapThisFrame"),Is.False);
        Assert.That(JsonUtility.ToJson(Get(garden,"state")),Is.EqualTo(before));
        yield return null;
    }
}
