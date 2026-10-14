#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>Opt-in presentation gate on a real Animator, butterfly and isolated Editor profile.</summary>
public sealed class GardenZdzislawObservationEvidence : MonoBehaviour
{
    [Serializable] public sealed class Result {public bool passed;public int checks,frames;public float naturalDelay,cycleSeconds,maxRootDrift,maxFootDrift;public string[] evidence,errors;}
    public string outputDirectory;
    public bool Finished {get;private set;}
    public bool Passed {get;private set;}
    public string Failure {get;private set;}
    NativeGarden garden;GardenZdzislawObservation observation;GardenButterfly butterfly;Animator animator;
    bool captured,sampling,nativeEnabled,observerEnabled,butterflyEnabled,raining,rainPlaying,rainPaused;
    ParticleSystem.Particle[] rainParticles;uint rainSeed;
    float rainTime,sideBefore,naturalDelay,cycleSeconds,maxRootDrift,maxFootDrift;int frames;
    string saveJson;UnityGardenSave originalSave;Vector3 rootPosition;Quaternion rootRotation;Vector3 rootScale;
    Transform[] feet,rigNodes;Vector3[] footPositions,nodePositions,nodeScales;Quaternion[] footRotations,nodeRotations;
    Vector3 butterflyPosition,butterflyScale;Quaternion butterflyRotation;Color[] colors;bool[] rendererEnabled;
    int animatorState;float animatorTime;bool butterflyFlying;
    Dictionary<FieldInfo,object> observationFields,butterflyFields;
    readonly Dictionary<string,byte[]> files=new(StringComparer.OrdinalIgnoreCase);
    readonly List<string> evidence=new(),errors=new();
    static readonly int Idle=Animator.StringToHash("Base Layer.Idle"),Greeting=Animator.StringToHash("Base Layer.Greeting");
    void Check(bool value,string text){evidence.Add((value?"PASS ":"FAIL ")+text);if(!value)throw new InvalidOperationException(text);}
    static Dictionary<FieldInfo,object> Fields(object value){var result=new Dictionary<FieldInfo,object>();foreach(var field in value.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))result[field]=field.GetValue(value);return result;}
    static void RestoreFields(object value,Dictionary<FieldInfo,object> fields){foreach(var item in fields)item.Key.SetValue(value,item.Value);}
    static void Set(object value,string name,object data){var field=value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);if(field==null)throw new MissingFieldException(value.GetType().Name,name);field.SetValue(value,data);}
    void Rain(bool on){typeof(NativeGarden).GetProperty(nameof(NativeGarden.IsRaining)).SetValue(garden,on);if(garden.rain){if(on)garden.rain.Play();else garden.rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}}
    void Perch(float side)
    {
        Rain(false);Set(butterfly,"<IsSheltered>k__BackingField",false);Set(butterfly,"retreating",false);Set(butterfly,"resting",true);Set(butterfly,"elapsed",-90f);Set(butterfly,"visibility",1f);
        Vector3 point=observation.gazeOrigin.position+observation.visualRig.right*(side*.68f)+Vector3.up*.14f;
        Set(butterfly,"target",point);Set(butterfly,"start",point);butterfly.transform.position=point;butterfly.animator.SetBool("Flying",false);
        foreach(var part in butterfly.parts){part.enabled=true;var color=part.color;color.a=1;part.color=color;}
    }
    IEnumerator Start()
    {
        var flow=Run();while(true){bool next=false;object wait=null;Exception problem=null;try{next=flow.MoveNext();if(next)wait=flow.Current;}catch(Exception error){problem=error;}
            if(problem!=null){errors.Add(problem.GetType().Name+": "+problem.Message);break;}if(errors.Count>0||!next)break;yield return wait;}
        sampling=false;try{if(captured)CheckUnchanged("final presentation state");}catch(Exception error){errors.Add(error.Message);}
        try{Restore();}catch(Exception error){errors.Add("Restore: "+error.Message);}
        Passed=errors.Count==0;Failure=Passed?null:string.Join("; ",errors);Finished=true;
        if(!string.IsNullOrWhiteSpace(outputDirectory)){Directory.CreateDirectory(outputDirectory);File.WriteAllText(Path.Combine(outputDirectory,"zdzislaw-observation.json"),JsonUtility.ToJson(new Result{passed=Passed,checks=evidence.Count,frames=frames,naturalDelay=naturalDelay,cycleSeconds=cycleSeconds,maxRootDrift=maxRootDrift,maxFootDrift=maxFootDrift,evidence=evidence.ToArray(),errors=errors.ToArray()},true));}
        Debug.Log((Passed?"ZDZISLAW_OBSERVATION_PASS ":"ZDZISLAW_OBSERVATION_FAIL ")+evidence.Count+" checks, "+frames+" sampled frames");
    }
    IEnumerator Run()
    {
        garden=FindAnyObjectByType<NativeGarden>();observation=FindAnyObjectByType<GardenZdzislawObservation>();
        Check(garden&&observation&&observation.animator&&observation.butterfly&&observation.visualRig&&observation.gazeOrigin&&observation.observationCamera&&observation.butterfly.animator&&observation.butterfly.parts!=null,"Real installed Zdzisław observer, Animator and garden butterfly exist.");
        string requested=UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,"");string normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");
        Check(!string.IsNullOrWhiteSpace(requested)&&Path.IsPathRooted(requested)&&string.Equals(Path.GetFullPath(requested),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase)&&
            !string.Equals(Path.GetFullPath(normal),Path.GetFullPath(garden.SaveProfilePath),StringComparison.OrdinalIgnoreCase),"Only the explicitly isolated Editor profile is used; normal AppData family is read-only.");
        Check(!garden.IsWorking&&garden.ActiveRewardFlights==0,"No cultivation action or currency flight is pending before presentation freeze.");
        butterfly=observation.butterfly;animator=observation.animator;nativeEnabled=garden.enabled;
        observerEnabled=observation.enabled;butterflyEnabled=butterfly.enabled;raining=garden.IsRaining;rainPlaying=garden.rain&&garden.rain.isPlaying;rainPaused=garden.rain&&garden.rain.isPaused;rainTime=garden.rain?garden.rain.time:0;
        if(garden.rain){rainSeed=garden.rain.randomSeed;rainParticles=new ParticleSystem.Particle[garden.rain.particleCount];garden.rain.GetParticles(rainParticles);}
        originalSave=garden.state;saveJson=JsonUtility.ToJson(garden.state);foreach(string basePath in new[]{normal,garden.SaveProfilePath})foreach(string suffix in new[]{"",".bak",".tmp"}){string path=basePath+suffix;files[path]=File.Exists(path)?File.ReadAllBytes(path):null;}
        observationFields=Fields(observation);butterflyFields=Fields(butterfly);sideBefore=animator.GetFloat("ButterflySide");var state=animator.GetCurrentAnimatorStateInfo(0);animatorState=state.fullPathHash;animatorTime=state.normalizedTime;
        butterflyPosition=butterfly.transform.position;butterflyRotation=butterfly.transform.rotation;butterflyScale=butterfly.transform.localScale;butterflyFlying=butterfly.animator.GetBool("Flying");
        colors=new Color[butterfly.parts.Length];rendererEnabled=new bool[colors.Length];for(int i=0;i<colors.Length;i++){colors[i]=butterfly.parts[i].color;rendererEnabled[i]=butterfly.parts[i].enabled;}
        rigNodes=animator.GetComponentsInChildren<Transform>(true);nodePositions=new Vector3[rigNodes.Length];nodeRotations=new Quaternion[rigNodes.Length];nodeScales=new Vector3[rigNodes.Length];var legs=new List<Transform>();
        for(int i=0;i<rigNodes.Length;i++){nodePositions[i]=rigNodes[i].localPosition;nodeRotations[i]=rigNodes[i].localRotation;nodeScales[i]=rigNodes[i].localScale;if(rigNodes[i].name=="left-leg"||rigNodes[i].name=="right-leg")legs.Add(rigNodes[i]);}
        feet=legs.ToArray();Check(feet.Length==2,"Both real leg anchors are present for per-frame invariance checks.");footPositions=new Vector3[2];footRotations=new Quaternion[2];for(int i=0;i<2;i++){footPositions[i]=feet[i].position;footRotations[i]=feet[i].rotation;}
        rootPosition=animator.transform.position;rootRotation=animator.transform.rotation;rootScale=animator.transform.localScale;captured=sampling=true;garden.enabled=false;butterfly.enabled=true;
        observation.enabled=false;animator.ResetTrigger("Greet");animator.ResetTrigger("ObserveButterfly");animator.Play(Idle,0,0);animator.Update(0);Perch(1);yield return null;
        int starts=observation.StartedObservations,completed=observation.CompletedObservations;float enabledAt=Time.time;observation.enabled=true;
        float deadline=Time.time+Mathf.Max(4,observation.firstReactionDelay+2);while(!observation.IsObserving&&Time.time<deadline)yield return null;
        naturalDelay=Time.time-enabledAt;yield return null;Check(observation.IsObserving&&observation.StartedObservations==starts+1,"The real observer starts naturally without invoking RequestObservation.");
        Check(naturalDelay>=observation.firstReactionDelay-.15f&&naturalDelay<=observation.firstReactionDelay+1.5f,"Natural first reaction respects its configured delay and native transition time.");
        float begun=Time.time;foreach(float progress in new[]{.15f,.5f,.82f}){
            deadline=Time.time+8;while(observation.IsObserving&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime<progress&&Time.time<deadline)yield return null;
            Check(observation.IsObserving,"The real observation animation reaches normalized progress "+progress);
            CheckDirection();Capture("Zdzislaw_"+Mathf.RoundToInt(progress*100)+".png");}
        deadline=Time.time+8;while((observation.IsObserving||animator.IsInTransition(0))&&Time.time<deadline)yield return null;cycleSeconds=Time.time-begun;yield return null;
        Check(animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Idle&&observation.CompletedObservations==completed+1,"Natural observation completes once and returns to the real Idle state.");CheckUnchanged("completed natural cycle");
        Perch(-1);starts=observation.StartedObservations;int interruptions=observation.InterruptedObservations;
        // Preserve the actual repeatDelay rather than forcing an artificial second trigger.
        deadline=Time.time+observation.repeatDelay+5;while(!observation.IsObserving&&Time.time<deadline)yield return null;
        yield return null;Check(observation.IsObserving&&observation.StartedObservations==starts+1,"A second observation starts through the real repeat cooldown.");
        deadline=Time.time+5;while(observation.IsObserving&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime<.45f&&Time.time<deadline)yield return null;CheckDirection();animator.SetTrigger("Greet");
        deadline=Time.time+2;while(animator.GetCurrentAnimatorStateInfo(0).fullPathHash!=Greeting&&Time.time<deadline)yield return null;yield return null;
        Check(animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Greeting&&observation.InterruptedObservations==interruptions+1,"Greet interrupts the actual observation halfway through and records one interruption.");
        deadline=Time.time+8;while((animator.GetCurrentAnimatorStateInfo(0).fullPathHash!=Idle||animator.IsInTransition(0))&&Time.time<deadline)yield return null;
        Check(animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Idle,"Greeting finishes and returns to the real Idle state.");CheckUnchanged("greeting interruption");
        observation.enabled=false;foreach(var part in butterfly.parts)part.enabled=false;starts=observation.StartedObservations;observation.enabled=true;
        yield return new WaitForSeconds(observation.firstReactionDelay+1);
        Check(!observation.IsObserving&&!observation.HasVisibleButterfly&&observation.StartedObservations==starts&&!observation.RequestObservation(),"An actually hidden butterfly prevents both natural and requested observation starts.");
        observation.enabled=false;foreach(var part in butterfly.parts)part.enabled=true;Rain(true);deadline=Time.time+3;while(!butterfly.IsSheltered&&Time.time<deadline)yield return null;
        Check(butterfly.IsSheltered,"Real rain drives the actual butterfly into its sheltered state.");starts=observation.StartedObservations;observation.enabled=true;yield return new WaitForSeconds(observation.firstReactionDelay+1);
        Check(!observation.IsObserving&&!observation.HasVisibleButterfly&&observation.StartedObservations==starts&&!observation.RequestObservation(),"The real rain-sheltered butterfly prevents a new observation start.");
        CheckUnchanged("hidden and rain cases");Check(frames>30&&maxRootDrift<.0001f&&maxFootDrift<.0001f,"Root and both leg anchors remained fixed in every sampled real Animator frame.");
    }
    void CheckDirection(){float dx=observation.visualRig.InverseTransformPoint(butterfly.transform.position).x-observation.visualRig.InverseTransformPoint(observation.gazeOrigin.position).x;float side=animator.GetFloat("ButterflySide");Check(Mathf.Abs(dx)>.2f&&side*dx>0&&Mathf.Abs(side)>.25f,"ButterflySide matches the actual butterfly side in the visual rig.");}
    void LateUpdate()
    {
        if(!sampling||Finished)return;frames++;float root=Vector3.Distance(animator.transform.position,rootPosition);maxRootDrift=Mathf.Max(maxRootDrift,root);float foot=0;for(int i=0;i<feet.Length;i++)foot=Mathf.Max(foot,Vector3.Distance(feet[i].position,footPositions[i]));maxFootDrift=Mathf.Max(maxFootDrift,foot);
        if(root>.0001f||foot>.0001f||Quaternion.Angle(animator.transform.rotation,rootRotation)>.001f||Vector3.Distance(animator.transform.localScale,rootScale)>.0001f){if(errors.Count==0)errors.Add("Root/leg anchor changed in sampled frame "+frames);}
        for(int i=0;i<feet.Length;i++)if(Quaternion.Angle(feet[i].rotation,footRotations[i])>.001f&&errors.Count==0)errors.Add("Leg anchor rotation changed in sampled frame "+frames);
        if(JsonUtility.ToJson(garden.state)!=saveJson&&errors.Count==0)errors.Add("Full garden save JSON changed during presentation.");
    }
    static bool Equal(byte[] a,byte[] b){if(a==null||b==null)return a==b;if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
    void CheckUnchanged(string stage){Check(JsonUtility.ToJson(garden.state)==saveJson,"Full garden save JSON is unchanged after "+stage);foreach(var item in files){var now=File.Exists(item.Key)?File.ReadAllBytes(item.Key):null;Check(Equal(item.Value,now),"Profile-family bytes/existence remain unchanged: "+Path.GetFileName(item.Key)+" after "+stage);}}
    void Capture(string name)
    {
        if(string.IsNullOrWhiteSpace(outputDirectory))return;Directory.CreateDirectory(outputDirectory);var obj=new GameObject("Temporary Zdzislaw evidence camera");var camera=obj.AddComponent<Camera>();camera.CopyFrom(observation.observationCamera);camera.enabled=false;camera.orthographic=true;camera.aspect=1;
        var bounds=new Bounds(animator.transform.position,Vector3.zero);bool found=false;foreach(var part in observation.visualRig.GetComponentsInChildren<SpriteRenderer>(true))if(part.enabled&&part.sprite){if(!found){bounds=part.bounds;found=true;}else bounds.Encapsulate(part.bounds);}
        camera.orthographicSize=Mathf.Max(1.4f,bounds.extents.y*1.35f);camera.transform.rotation=observation.observationCamera.transform.rotation;camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,observation.observationCamera.transform.position.z);
        var target=new RenderTexture(900,900,24);var pixels=new Texture2D(900,900,TextureFormat.RGBA32,false);var active=RenderTexture.active;
        try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,900,900),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,name),pixels.EncodeToPNG());}
        finally{RenderTexture.active=active;camera.targetTexture=null;target.Release();Destroy(target);Destroy(pixels);Destroy(obj);}
    }
    void Restore()
    {
        if(!captured)return;observation.enabled=false;typeof(NativeGarden).GetProperty(nameof(NativeGarden.IsRaining)).SetValue(garden,raining);
        if(garden.rain){garden.rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);garden.rain.randomSeed=rainSeed;garden.rain.time=rainTime;if(rainPlaying||rainPaused)garden.rain.Play();if(rainPaused)garden.rain.Pause();if(rainParticles!=null)garden.rain.SetParticles(rainParticles,rainParticles.Length);}
        RestoreFields(butterfly,butterflyFields);butterfly.enabled=butterflyEnabled;butterfly.transform.position=butterflyPosition;butterfly.transform.rotation=butterflyRotation;butterfly.transform.localScale=butterflyScale;butterfly.animator.SetBool("Flying",butterflyFlying);
        for(int i=0;i<colors.Length;i++){butterfly.parts[i].color=colors[i];butterfly.parts[i].enabled=rendererEnabled[i];}
        observation.enabled=observerEnabled;RestoreFields(observation,observationFields);animator.ResetTrigger("Greet");animator.ResetTrigger("ObserveButterfly");animator.SetFloat("ButterflySide",sideBefore);animator.Play(animatorState,0,animatorTime);animator.Update(0);
        for(int i=0;i<rigNodes.Length;i++){rigNodes[i].localPosition=nodePositions[i];rigNodes[i].localRotation=nodeRotations[i];rigNodes[i].localScale=nodeScales[i];}
        garden.state=originalSave;garden.enabled=nativeEnabled;captured=false;
    }
    void OnDestroy(){if(captured){sampling=false;Restore();}}
}
#endif
