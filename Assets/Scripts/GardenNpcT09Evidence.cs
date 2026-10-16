#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Isolated deterministic observation. Never installed in authored scenes.</summary>
[DefaultExecutionOrder(1100)]
public sealed class GardenNpcT09Evidence:MonoBehaviour
{
    public string outputDirectory;
    public bool recordFrames;
    public bool baseline;
    public bool Finished{get;private set;}
    public bool Passed{get;private set;}
    public string Failure{get;private set;}
    NativeGarden garden;GardenResidentActivity basia;GardenZdzislawObservation zdzislaw;
    GardenResidentSchedule a,b;GardenButterfly butterfly;Camera camera,oldCamera;
    float started,oldTimeScale;int oldCapture,frame,maxLeases;bool setup;
    string json,disk,normal,normalHash;Vector3 footA,footB;
    readonly List<string> rows=new List<string>();readonly List<string> checks=new List<string>();
    RenderTexture rt;Texture2D pixels;
    int previousA=-1,previousB=-1;
    static string Hash(string path){if(!File.Exists(path))return "absent";using(var sha=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
    void Check(bool valid,string label){if(!valid)throw new Exception(label);checks.Add("PASS "+label);}
    IEnumerator Start(){var routine=Run();while(true){bool more=false;try{more=routine.MoveNext();}catch(Exception e){Failure=e.ToString();Finish();}if(Finished)yield break;if(!more)break;yield return routine.Current;}}
    IEnumerator Run()
    {
        yield return null;
        Directory.CreateDirectory(outputDirectory);
        garden=FindAnyObjectByType<NativeGarden>();basia=FindAnyObjectByType<GardenResidentActivity>();zdzislaw=FindAnyObjectByType<GardenZdzislawObservation>();
        normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");normalHash=Hash(normal);
        Check(Path.GetFullPath(garden.SaveProfilePath)!=Path.GetFullPath(normal),"profile isolated before Play Mode");
        oldTimeScale=Time.timeScale;oldCapture=Time.captureFramerate;setup=true;
        garden.enabled=false;garden.CloseSheet();typeof(NativeGarden).GetProperty("IsRaining").SetValue(garden,false);
        // Explicit fixture actions before the observation, using the existing player service.
        basia.enabled=false;
        garden.state.bouquets=new GardenBouquetState();garden.RefreshState();garden.AddProducts("rose",2);
        var bouquet=garden.bouquetService.Create(new[]{"rose","rose"},"jar","round");
        Check(bouquet.ok && garden.bouquetService.AddToExhibition(bouquet.bouquet.id).ok,"fixture player creates and displays real bouquet");
        basia.firstReactionDelay=20;basia.enabled=true;zdzislaw.firstReactionDelay=20;
        a=basia.Schedule;b=zdzislaw.Schedule;Check(a && b,"both existing actors use shared calendar");
        b.Resume(20);a.Autonomous=b.Autonomous=!baseline;
        footA=basia.transform.position;footB=zdzislaw.transform.position;
        butterfly=zdzislaw.butterfly;butterfly.gameObject.SetActive(true);butterfly.enabled=true;
        foreach(var part in butterfly.parts){part.enabled=true;var color=part.color;color.a=1;part.color=color;}
        var perch=zdzislaw.gazeOrigin.position+zdzislaw.visualRig.right*.68f+Vector3.up*.14f;butterfly.transform.position=perch;
        foreach(var field in new[]{"target","start"})typeof(GardenButterfly).GetField(field,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(butterfly,perch);
        typeof(GardenButterfly).GetField("resting",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(butterfly,true);
        typeof(GardenButterfly).GetField("elapsed",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(butterfly,-10000f);
        oldCamera=zdzislaw.observationCamera;camera=new GameObject("T09 evidence camera").AddComponent<Camera>();camera.CopyFrom(oldCamera);camera.enabled=false;camera.orthographic=true;camera.aspect=1.5f;
        var center=(footA+footB)*.5f+Vector3.up*.7f;center.z=oldCamera.transform.position.z;camera.transform.position=center;
        camera.orthographicSize=Mathf.Max(2.5f,Mathf.Abs(footA.x-footB.x)/2.3f+1.1f,Mathf.Abs(footA.y-footB.y)*.5f+1.5f);zdzislaw.observationCamera=camera;
        rt=new RenderTexture(960,640,24);pixels=new Texture2D(960,640,TextureFormat.RGB24,false);camera.targetTexture=rt;
        if(recordFrames)Directory.CreateDirectory(Path.Combine(outputDirectory,"frames"));
        json=JsonUtility.ToJson(garden.state);disk=Hash(garden.SaveProfilePath);
        Time.timeScale=1;Time.captureFramerate=20;started=Time.time;
        rows.Add("seconds,basia,zdzislaw,leases,basiaCompleted,zdzislawCompleted");
        // Baseline A is only a calendar-off comparison, keeping identical T07/T08 art.
        float duration=baseline?60:2400;
        while(Time.time-started<duration)
        {
            int count=a.ActiveLeases;maxLeases=Mathf.Max(maxLeases,count);
            if(count>2)throw new Exception("strong activity cap exceeded");
            if(basia.IsArranging && !a.HasLease)throw new Exception("Basia works without lease");
            if((zdzislaw.IsObserving || zdzislaw.IsNoting) && !b.HasLease)throw new Exception("Zdzislaw works without lease");
            if(Vector3.Distance(footA,basia.transform.position)>.001f || Vector3.Distance(footB,zdzislaw.transform.position)>.001f)throw new Exception("station root drift");
            if(a.Changes!=previousA || b.Changes!=previousB)
            {
                rows.Add(string.Join(",",(Time.time-started).ToString("F2",System.Globalization.CultureInfo.InvariantCulture),a.State,b.State,count,a.Completed,b.Completed));previousA=a.Changes;previousB=b.Changes;
            }
            if(recordFrames && Time.time-started<60 && frame%2==0)Capture();
            frame++;
            if(!baseline && Time.time-started>=600 && a.Completed+b.Completed>=100)break;
            yield return null;
        }
        Check(baseline || Time.time-started>=600,"at least ten simulated minutes observed");
        Check(baseline || a.Completed+b.Completed>=100,"one hundred autonomous completed activities");
        Check(baseline || (a.Completed>0 && b.Completed>0),"both residents make progress");
        Check(a.Aborted+b.Aborted==0,"no timeouts or aborted calendar cycles");
        Check(JsonUtility.ToJson(garden.state)==json && Hash(garden.SaveProfilePath)==disk,"full garden JSON and fixture save unchanged after setup");
        Check(Hash(normal)==normalHash,"normal player profile unchanged");
        // Disable releases immediately, independent of update order.
        basia.enabled=false;zdzislaw.enabled=false;
        Check(a.ActiveLeases==0,"disable releases all station leases");
        Passed=true;Finish();
    }
    void Capture(){var previous=RenderTexture.active;camera.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,960,640),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,"frames",(frame/2).ToString("D5")+".png"),pixels.EncodeToPNG());RenderTexture.active=previous;}
    void Finish()
    {
        Finished=true;
        if(!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);File.WriteAllLines(Path.Combine(outputDirectory,"telemetry.csv"),rows);
            File.WriteAllLines(Path.Combine(outputDirectory,"validation.txt"),new[]{"Passed="+Passed,"Failure="+Failure,"simulatedSeconds="+(Time.time-started),"frames="+frame,"maxLeases="+maxLeases,"completed="+((a?a.Completed:0)+(b?b.Completed:0)),"basiaCompleted="+(a?a.Completed:0),"zdzislawCompleted="+(b?b.Completed:0),"changes="+((a?a.Changes:0)+(b?b.Changes:0)),"aborted="+((a?a.Aborted:0)+(b?b.Aborted:0)),"normalProfileHashBefore="+normalHash,"normalProfileHashAfter="+(normal==null?"not checked":Hash(normal)),"fixtureHash="+disk});
            File.WriteAllLines(Path.Combine(outputDirectory,"checks.txt"),checks);
        }
        if(setup){Time.timeScale=oldTimeScale;Time.captureFramerate=oldCapture;if(zdzislaw)zdzislaw.observationCamera=oldCamera;}
        if(camera)Destroy(camera.gameObject);if(rt){rt.Release();Destroy(rt);}if(pixels)Destroy(pixels);
    }
    void OnDestroy(){if(!Finished && setup)Finish();}
}
#endif
