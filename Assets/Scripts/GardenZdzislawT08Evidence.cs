#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public sealed class GardenZdzislawT08Evidence:MonoBehaviour
{
    public string outputDirectory;
    public bool recordFrames;
    public bool Finished{get;private set;}
    public bool Passed{get;private set;}
    public string Failure{get;private set;}
    GardenZdzislawObservation o;NativeGarden garden;GardenButterfly b;Animator a;
    bool faceClear=true;bool initialized,sampling,oldGarden,oldButterfly,oldReduced;float oldScale;int oldCapture,frame;
    Camera originalCamera;Camera camera;RenderTexture rt;Texture2D pixels;
    Vector3 root,feetL,feetR;Transform l,r;string save,normal,normalHash;
    float maxRoot,maxFoot,maxWritingContact;List<string> checks=new List<string>();
    IEnumerator Start(){var run=Run();while(true){bool more=false;try{more=run.MoveNext();}catch(Exception e){Failure=e.ToString();Finish();}if(Finished)yield break;if(!more)break;yield return run.Current;}}
    void Check(bool value,string label){checks.Add((value?"PASS ":"FAIL ")+label);if(!value)throw new Exception(label);}
    static string Hash(string path)=>File.Exists(path)?Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(path))):"absent";
    IEnumerator Run()
    {
        yield return null;
        if(string.IsNullOrEmpty(outputDirectory))outputDirectory=Path.GetFullPath("Library/T08/test");Directory.CreateDirectory(outputDirectory);
        garden=FindAnyObjectByType<NativeGarden>();o=FindAnyObjectByType<GardenZdzislawObservation>();b=o.butterfly;a=o.animator;
        normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");normalHash=Hash(normal);
        Check(Path.GetFullPath(garden.SaveProfilePath)!=Path.GetFullPath(normal),"isolated profile selected before Play Mode");
        oldGarden=garden.enabled;oldButterfly=b.enabled;oldScale=Time.timeScale;oldCapture=Time.captureFramerate;oldReduced=o.reducedMotion;
        garden.enabled=false;b.enabled=true;typeof(NativeGarden).GetProperty("IsRaining").SetValue(garden,false);save=JsonUtility.ToJson(garden.state);initialized=true;
        l=o.visualRig.Find("left-leg");r=o.visualRig.Find("right-leg");root=o.transform.position;feetL=l.position;feetR=r.position;
        var resident=o.GetComponent<CozyResident>();if(resident)resident.enabled=false;
        camera=new GameObject("T08 evidence camera").AddComponent<Camera>();camera.CopyFrom(o.observationCamera);camera.enabled=false;camera.orthographic=true;camera.aspect=1;camera.orthographicSize=1.65f;
        camera.transform.position=new Vector3(o.transform.position.x,o.transform.position.y+1.15f,o.observationCamera.transform.position.z);
        rt=new RenderTexture(640,640,24);pixels=new Texture2D(640,640,TextureFormat.RGB24,false);camera.targetTexture=rt;
        originalCamera=o.observationCamera;o.observationCamera=camera;
        Directory.CreateDirectory(Path.Combine(outputDirectory,"frames"));Time.captureFramerate=60;
        // Three complete cycles, alternating side; cooldown is checked through
        // public requests, including disable/enable, without private timer edits.
        for(int cycle=0;cycle<3;cycle++)
        {
            Perch(cycle%2==0?1:-1);yield return Ready();
            Check(o.IsObserving,"natural observation starts "+cycle);sampling=true;
            yield return new WaitForSeconds(.7f);
            Check(Mathf.Sign(a.GetFloat("ButterflySide"))==(cycle%2==0?1:-1),"left/right side preserved");
            if(o.IsT08)Check(Mathf.Abs(a.GetFloat("GazeSide"))>.2f,"separate gaze follows visible butterfly");
            if(o.IsT08){yield return Until(()=>o.IsNoting,6);Check(o.IsNoting,"notes after observing");yield return Until(()=>!o.IsNoting&&!a.IsInTransition(0),3);Check(o.CompletedNotes==cycle+1,"full note gesture returns to idle");}
            else yield return Until(()=>!o.IsObserving&&!a.IsInTransition(0),6);
            sampling=false;
            Check(!o.RequestObservation(),"public request respects 36 second cooldown");
            float remaining=o.CooldownRemaining;o.enabled=false;o.enabled=true;
            Check(o.CooldownRemaining>=remaining-.05f,"enable cannot reset cooldown");
        }
        if(o.IsT08)
        {
            // Disappearance in every note phase, plus observation start/contact/return.
            foreach(float phase in new[]{.1f,.32f,.9f,1.65f})
            {
                Perch(-1);yield return Ready();yield return Until(()=>o.IsNoting,6);sampling=true;yield return new WaitForSeconds(phase);Hide();
                yield return Until(()=>!o.IsNoting&&!o.IsObserving&&!a.IsInTransition(0),1.5f);Check(!o.IsNoting&&!o.IsObserving,"butterfly disappearance cancels note at "+phase);sampling=false;
            }
            foreach(float phase in new[]{.1f,1.3f,3.9f})
            {
                Perch(1);yield return Ready();sampling=true;yield return new WaitForSeconds(phase);Hide();yield return new WaitForSeconds(.8f);
                Check(!o.IsObserving&&!o.IsNoting,"butterfly disappearance cancels observation at "+phase);sampling=false;
            }
            o.SetReducedMotion(true);var p=o.GetComponent<CozyProceduralAnimator>();
            p.idleHop=true;Perch(1);yield return Ready();sampling=true;yield return new WaitForSeconds(.7f);
            Check(p.HopOffset==0 && p.visuals.localScale==Vector3.one,"reduced motion suppresses hop and squash");
            yield return Until(()=>o.IsNoting,6);Check(o.IsNoting,"reduced motion retains meaningful note gesture");yield return Until(()=>!o.IsNoting&&!a.IsInTransition(0),3);sampling=false;p.idleHop=false;
            Check(faceClear,"notebook stays below face in every sampled note frame");
            Check(maxWritingContact<.2f,"working hand remains on notebook (world distance < 0.2)");
            Check(o.Blinks>0,"independent 120 ms blinks occurred");
            Check(maxRoot<.0001f && maxFoot<.0001f,"root and both foot anchors fixed during all sampled frames");
        }
        Check(JsonUtility.ToJson(garden.state)==save,"presentation does not change full garden save JSON");Check(Hash(normal)==normalHash,"normal profile bytes unchanged");
        Passed=true;Finish();
    }
    IEnumerator Ready(){sampling=false;Time.timeScale=20;float deadline=Time.time+50;while(!o.IsObserving && Time.time<deadline)yield return null;Time.timeScale=1;Check(o.IsObserving,"cooldown permits next natural observation");}
    IEnumerator Until(Func<bool> test,float seconds){float deadline=Time.time+seconds;while(!test()&&Time.time<deadline)yield return null;}
    void Perch(float side){b.gameObject.SetActive(true);foreach(var part in b.parts){part.enabled=true;var c=part.color;c.a=1;part.color=c;}b.transform.position=o.gazeOrigin.position+o.visualRig.right*side*.68f+Vector3.up*.14f; foreach(var name in new[]{"target","start"})typeof(GardenButterfly).GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(b,b.transform.position);typeof(GardenButterfly).GetField("resting",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(b,true);typeof(GardenButterfly).GetField("elapsed",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(b,-1000f);}
    void Hide(){b.gameObject.SetActive(false);}
    void LateUpdate()
    {
        if(!sampling||Finished)return;
        if(o.IsNoting){float progress=a.GetCurrentAnimatorStateInfo(0).normalizedTime;if(!a.IsInTransition(0) && progress>=.27f && progress<=.80f)maxWritingContact=Mathf.Max(maxWritingContact,o.WritingContactDistance);faceClear &= o.NotebookBelowFace;}
        maxRoot=Mathf.Max(maxRoot,Vector3.Distance(root,o.transform.position));maxFoot=Mathf.Max(maxFoot,Vector3.Distance(feetL,l.position),Vector3.Distance(feetR,r.position));
        if(recordFrames && frame%2==0){var previous=RenderTexture.active;camera.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,640,640),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,"frames",(frame/2).ToString("D5")+".png"),pixels.EncodeToPNG());RenderTexture.active=previous;}frame++;
    }
    void Finish()
    {
        sampling=false;if(initialized){Time.timeScale=oldScale;Time.captureFramerate=oldCapture;o.SetReducedMotion(oldReduced);o.observationCamera=originalCamera;b.gameObject.SetActive(true);b.enabled=oldButterfly;garden.enabled=oldGarden;}
        Finished=true;if(!string.IsNullOrEmpty(outputDirectory)){Directory.CreateDirectory(outputDirectory);File.WriteAllLines(Path.Combine(outputDirectory,"validation.txt"),checks.Concat(new[]{"Passed="+Passed,"Failure="+Failure,"maxRoot="+maxRoot,"maxFoot="+maxFoot,"maxWritingContact="+maxWritingContact,"frames="+frame}));}
        if(camera)Destroy(camera.gameObject);if(rt){rt.Release();Destroy(rt);}if(pixels)Destroy(pixels);
    }
    void OnDestroy(){if(!Finished && initialized)Finish();}
}
#endif
