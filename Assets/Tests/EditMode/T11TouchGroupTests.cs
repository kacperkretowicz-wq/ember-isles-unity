using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class T11TouchGroupTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static Type T(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static object Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name,Any).Invoke(value,args);
    static object Get(object value,string name)=>value.GetType().GetField(name,Any).GetValue(value);
    static void Set(object value,string name,object data)=>value.GetType().GetField(name,Any).SetValue(value,data);
    static object Prop(object value,string name)=>value.GetType().GetProperty(name,Any).GetValue(value);
    object Gesture()=>Activator.CreateInstance(T("GardenGestureState"));
    void Begin(object g,float dpi=160,bool blocked=false)=>Call(g,"Begin",Vector2.zero,0f,dpi,blocked);
    string Phase(object g)=>Prop(g,"Current").ToString();

    [Test] public void TapAndPanUseDensityIndependentTwelveDp()
    {
        foreach(float dpi in new[]{0f,120f,160f,320f})
        {
            var g=Gesture();Begin(g,dpi);
            float threshold=dpi>0?12*dpi/160:12;
            Call(g,"End",new Vector2(threshold,0),.1f,false);
            Assert.That(Prop(g,"Tap"),Is.True);
            Begin(g,dpi);Call(g,"Move",new Vector2(threshold+.1f,0),.1f,false);
            Assert.That(Phase(g),Is.EqualTo("Pan"));
            Call(g,"End",Vector2.zero,.2f,false);
            Assert.That(Prop(g,"Tap"),Is.False,"Returning to origin cannot turn a drag into a tap");
        }
    }
    [Test] public void HoldAt350msStartsSelectionAndNeverTaps()
    {
        var g=Gesture();Begin(g);
        Call(g,"Move",Vector2.zero,.349f,false);Assert.That(Phase(g),Is.EqualTo("Pending"));
        Call(g,"Move",Vector2.zero,.350f,false);Assert.That(Phase(g),Is.EqualTo("Selecting"));
        Call(g,"Move",new Vector2(500,0),.4f,false);Assert.That(Phase(g),Is.EqualTo("Selecting"));
        Call(g,"End",new Vector2(500,0),.5f,false);Assert.That(Prop(g,"Tap"),Is.False);
    }
    [Test] public void UiCaptureAndCancelCannotLeakATap()
    {
        var g=Gesture();Begin(g,160,true);Call(g,"End",Vector2.zero,.1f,false);
        Assert.That(Prop(g,"Tap"),Is.False);
        Begin(g);Call(g,"Move",Vector2.zero,.1f,true);Call(g,"End",Vector2.zero,.2f,false);
        Assert.That(Prop(g,"Tap"),Is.False);
        Begin(g);Call(g,"Cancel");Call(g,"End",Vector2.zero,.1f,false);
        Assert.That(Prop(g,"Tap"),Is.False);
    }

    T03ActionCommitTests fixture;
    Component garden,selection;
    void GroupGarden(int count)
    {
        fixture=new T03ActionCommitTests();fixture.SetUp();
        garden=(Component)typeof(T03ActionCommitTests).GetMethod("NewGarden",Any).Invoke(null,null);
        var bed=((Array)Get(garden,"beds")).GetValue(0);
        var save=Get(garden,"state");var plant=((Array)Get(save,"plants")).GetValue(0);
        var beds=Array.CreateInstance(T("GardenBed"),count);
        var plants=Array.CreateInstance(T("GardenPlantState"),count);
        for(int i=0;i<count;i++)
        {
            beds.SetValue(bed,i);
            var p=JsonUtility.FromJson(JsonUtility.ToJson(plant),plant.GetType());
            Set(p,"cycleId",(long)i+1);plants.SetValue(p,i);
        }
        Set(garden,"beds",beds);Set(save,"plants",plants);Set(save,"nextPlantCycleId",(long)count+1);
        // Keep unrelated level reward coroutines out of this inactive logic fixture.
        Set(save,"coins",int.MaxValue);
        selection=garden.gameObject.AddComponent(T("GardenSelection"));
        Set(selection,"garden",garden);Set(garden,"selection",selection);
    }
    [TearDown] public void Cleanup(){if(fixture!=null){fixture.TearDown();fixture=null;}}
    [Test] public void TwentyFourTargetsCommitOnceAndSecondPressDoesNothing()
    {
        GroupGarden(24);
        Call(selection,"SelectAll");
        for(int i=0;i<24;i++)Assert.That(Call(selection,"Add",i),Is.False);
        Call(garden,"WaterSelected");
        foreach(var p in (Array)Get(Get(garden,"state"),"plants"))
        {Assert.That(Get(p,"watered"),Is.EqualTo(1));Assert.That(Get(p,"moisture"),Is.EqualTo(70f));}
        Assert.That(Prop(garden,"CompletedActions"),Is.EqualTo(24));
        Assert.That(Prop(selection,"Count"),Is.EqualTo(0));
        Call(garden,"ApplyGroup","water");Assert.That(Prop(garden,"CompletedActions"),Is.EqualTo(24));
        Call(selection,"SelectAll");Call(garden,"HarvestSelected");
        Assert.That(Get(Get(garden,"state"),"harvests"),Is.EqualTo(24));
    }
    [Test] public void CancelledStrokeRestoresPreviousSelection()
    {
        GroupGarden(24);Call(selection,"Add",3);Call(selection,"BeginStroke");
        Call(selection,"Add",7);Call(selection,"Add",7);Call(selection,"CancelStroke");
        Assert.That((int[])Prop(selection,"Targets"),Is.EqualTo(new[]{3}));
        Call(selection,"BeginStroke");
        for(int i=0;i<24;i++)Call(selection,"Add",i);
        Call(selection,"FinishStroke");Call(selection,"CancelStroke");
        Assert.That(Prop(selection,"Count"),Is.EqualTo(24));
    }
    [Test] public void ARejectedTargetDoesNotUndoOrDuplicateOtherCommits()
    {
        GroupGarden(24);var plants=(Array)Get(Get(garden,"state"),"plants");
        Set(plants.GetValue(12),"planted",false);Call(selection,"SelectAll");
        Call(garden,"WaterSelected");
        Assert.That(Prop(garden,"CompletedActions"),Is.EqualTo(23));
        Assert.That(Get(plants.GetValue(12),"watered"),Is.EqualTo(0));
        Assert.That(Prop(garden,"LastStatus").ToString(),Does.Contain("pominięto 1"));
    }

    [Test] public void SparseSwipeCrossesTwentyFourBedsWithoutSkippingOrRepeating()
    {
        GroupGarden(24);
        var camera=new GameObject("T11 camera").AddComponent<Camera>();
        camera.orthographic=true;camera.orthographicSize=50;camera.transform.position=new Vector3(34,0,-10);
        Set(garden,"gardenCamera",camera);
        var beds=Array.CreateInstance(T("GardenBed"),24);
        for(int i=0;i<24;i++)
        {
            var root=new GameObject("T11 bed "+i);root.transform.position=new Vector3(i*3,0,0);
            root.AddComponent<BoxCollider2D>().size=Vector2.one;
            var bed=Activator.CreateInstance(T("GardenBed"));Set(bed,"root",root.transform);beds.SetValue(bed,i);
        }
        Set(garden,"beds",beds);Physics2D.SyncTransforms();
        Vector2 a=camera.WorldToScreenPoint(new Vector3(-1,0,0)),b=camera.WorldToScreenPoint(new Vector3(70,0,0));
        Call(selection,"BeginStroke");Call(selection,"Stroke",a,b);Call(selection,"Stroke",b,a);
        Assert.That(Prop(selection,"Count"),Is.EqualTo(24));
        Call(selection,"CancelStroke");Assert.That(Prop(selection,"Count"),Is.EqualTo(0));
    }
    [Test] public void BasketFillingDuringBatchKeepsFirstHarvestAndRejectsRemaining()
    {
        GroupGarden(24);
        Action<int,int> fill=(bed,count)=>{
            var stock=((Array)Get(Get(garden,"state"),"stock")).GetValue(0);
            var lot=((Array)Get(stock,"lots")).GetValue(0);
            Set(lot,"count",int.MaxValue);Set(stock,"inventory",int.MaxValue);
        };
        garden.GetType().GetEvent("Harvested").AddEventHandler(garden,fill);
        Call(selection,"SelectAll");Call(garden,"HarvestSelected");
        Assert.That(Get(Get(garden,"state"),"harvests"),Is.EqualTo(1));
        var plants=(Array)Get(Get(garden,"state"),"plants");
        Assert.That(Get(plants.GetValue(0),"planted"),Is.False);
        Assert.That(Get(plants.GetValue(1),"planted"),Is.True);
        Assert.That(Prop(garden,"LastStatus").ToString(),Does.Contain("pominięto 23"));
    }
}
