#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

// Validation only; never installed in the saved scene or a player build.
[DefaultExecutionOrder(1000)]
public sealed class GardenBasiaT07Evidence : MonoBehaviour
{
    public string outputDirectory;
    public bool recordFrames;
    public bool Finished {get;private set;}
    public bool Passed {get;private set;}
    public string Failure {get;private set;}
    GardenResidentActivity resident;NativeGarden garden;
    string backup,normalPath,normalHash;
    bool oldGardenEnabled,oldResidentEnabled,setup,recording;
    float oldDelay,oldRepeat;int oldCapture;
    Transform finger,original,arm,lower;
    Transform[] anchors;Vector3[] positions,scales;Quaternion[] rotations;
    List<string> checks=new List<string>();List<string> telemetry=new List<string>();
    RenderTexture rt;Texture2D texture;
    int frame,errors;float maxContact,maxStep;Vector3 lastPalm;bool hasLast;
    bool t07;
    IEnumerator Start()
    {
        var routine=Run();
        while(true)
        {
            bool more=false;
            try{more=routine.MoveNext();}
            catch(Exception e){Failure=e.ToString();Finished=true;recording=false;Restore();Write();}
            if(Failure!=null)yield break;
            if(!more)break;
            yield return routine.Current;
        }
    }
    IEnumerator Run()
    {
        yield return null;
        if(string.IsNullOrEmpty(outputDirectory))outputDirectory=Path.GetFullPath("Library/T07/test");
        Directory.CreateDirectory(outputDirectory);Directory.CreateDirectory(Path.Combine(outputDirectory,"frames"));
        garden=FindAnyObjectByType<NativeGarden>();resident=FindAnyObjectByType<GardenResidentActivity>();
        Check(garden && resident && resident.display,"authored garden and Basia display exist");
        normalPath=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");normalHash=Hash(normalPath);
        Check(Path.GetFullPath(garden.SaveProfilePath)!=Path.GetFullPath(normalPath),"isolated save selected before Play Mode");
        backup=JsonUtility.ToJson(garden.state);oldGardenEnabled=garden.enabled;oldResidentEnabled=resident.enabled;
        oldDelay=resident.firstReactionDelay;oldRepeat=resident.repeatDelay;oldCapture=Time.captureFramerate;setup=true;
        garden.enabled=false;resident.enabled=false;garden.CloseSheet();
        foreach(var clip in resident.animator.runtimeAnimatorController.animationClips)if(clip.name.StartsWith("Basia_ArrangeBouquet_T07"))t07=true;
        resident.animator.ResetTrigger("Greet");resident.animator.ResetTrigger("ArrangeBouquet");resident.animator.Play("Base Layer.Idle",0,0);resident.animator.Update(0);
        garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.state.bouquets=new GardenBouquetState();garden.RefreshState();
        garden.AddProducts("rose",2);var result=garden.bouquetService.Create(new[]{"rose","rose"},"jar","round");
        Check(result.ok && garden.bouquetService.AddToExhibition(result.bouquet.id).ok,"real source stems displayed by existing bouquet service");
        string state=JsonUtility.ToJson(garden.state);string disk=Hash(garden.SaveProfilePath);
        string upper=(resident.transform.Find("Visuals/SourceResidentCutout")?"Visuals/":"")+"SourceResidentCutout/UpperBody";
        arm=resident.transform.Find(upper+"/BouquetActivityArm");lower=arm.Find("Forearm");finger=lower.Find("FingerPinchPoint");original=resident.transform.Find(upper+"/right-arm/art");
        anchors=resident.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="left-leg"||t.name=="right-leg").Concat(new[]{resident.transform,resident.display.transform,resident.display.transform.parent}).ToArray();
        positions=anchors.Select(t=>t.localPosition).ToArray();rotations=anchors.Select(t=>t.localRotation).ToArray();scales=anchors.Select(t=>t.localScale).ToArray();
        resident.firstReactionDelay=1000;resident.repeatDelay=1000;resident.enabled=true;
        Time.captureFramerate=60;rt=new RenderTexture(640,640,24);texture=new Texture2D(640,640,TextureFormat.RGB24,false);
        Application.logMessageReceived+=Log;recording=true;telemetry.Add("frame,time,state,progress,palmX,palmY,step,contact,source,upper,lower,returning");
        yield return null;
        for(int loop=0;loop<3;loop++)
        {
            int completed=resident.CompletedActivities;
            Check(resident.RequestArrangement(),"loop "+(loop+1)+" request accepted");
            yield return WaitWorking();
            yield return WaitIdle();
            Check(resident.CompletedActivities==completed+1,"loop "+(loop+1)+" fully completed");
            yield return new WaitForSeconds(.2f);
        }
        // Interrupt anticipation, reach and sustained contact through real Greet.
        float length=t07?1.8f:5.8f;
        foreach(float phase in new[]{.09f,.32f,.95f})
        {
            int interrupted=resident.InterruptedActivities;
            Check(resident.RequestArrangement(),"interruption request "+phase);
            yield return WaitWorking();
            while(resident.IsArranging && resident.animator.GetCurrentAnimatorStateInfo(0).normalizedTime*length<phase)yield return null;
            resident.animator.SetTrigger("Greet");
            yield return WaitIdle();
            Check(resident.InterruptedActivities==interrupted+1,"Greet interruption counted at "+phase+"s");
            yield return new WaitForSeconds(.2f);
        }
        Check(JsonUtility.ToJson(garden.state)==state && Hash(garden.SaveProfilePath)==disk,"three loops and interruptions change no gameplay state or save bytes");
        Check(resident.RequestArrangement(),"empty-table cancellation request accepted");yield return WaitWorking();
        yield return new WaitForSeconds(.65f);
        Check(garden.bouquetService.CancelExhibition().ok,"real display cancellation accepted");
        yield return WaitIdle();yield return new WaitForSeconds(.6f);
        Check(!resident.RequestArrangement(),"empty table refuses another activity");
        Check(errors==0,"no runtime errors");
        if(t07){Check(maxContact<.025f,"work fingertip contact <= .025 world units, max="+maxContact);Check(maxStep<.09f,"visible palm frame step < .09 units, max="+maxStep);}
        Check(normalHash==Hash(normalPath),"normal player save unchanged");
        recording=false;Passed=true;Finished=true;Restore();Write();
    }
    IEnumerator WaitWorking(){float deadline=Time.time+3;while(!resident.IsArranging && Time.time<deadline)yield return null;Check(resident.IsArranging,"native work state entered");}
    IEnumerator WaitIdle(){float deadline=Time.time+10;while((!resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")||resident.animator.IsInTransition(0)||resident.IsReturningArm||resident.IsArranging)&&Time.time<deadline)yield return null;Check(resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&!resident.IsReturningArm,"returned Idle and hand settled");}
    void LateUpdate()
    {
        if(!recording)return;
        try
        {
            for(int i=0;i<anchors.Length;i++)Check(anchors[i].localPosition==positions[i] && anchors[i].localScale==scales[i] && Quaternion.Angle(anchors[i].localRotation,rotations[i])<.001f,"anchor "+i+" unchanged",false);
            bool source=original.GetComponent<SpriteRenderer>().enabled,upper=arm.Find("art").GetComponent<SpriteRenderer>().enabled,fore=lower.Find("art").GetComponent<SpriteRenderer>().enabled;
            if(t07)Check(source!=upper && upper==fore,"one complete arm outline",false);
            var sprite=original.GetComponent<SpriteRenderer>().sprite;
            Vector3 palm=source?original.TransformPoint(new Vector3((113-sprite.pivot.x)/sprite.pixelsPerUnit,(sprite.rect.height-94-sprite.pivot.y)/sprite.pixelsPerUnit)):finger.position;
            float step=hasLast?Vector2.Distance(palm,lastPalm):0;hasLast=true;lastPalm=palm;maxStep=Mathf.Max(maxStep,step);
            var info=resident.animator.GetCurrentAnimatorStateInfo(0);float progress=info.normalizedTime*(t07?1.8f:5.8f);
            float contact=Vector2.Distance(finger.position,resident.display.slots[0].position+Vector3.up*resident.display.stemHeight*.38f);
            if(t07 && resident.IsArranging && !resident.animator.IsInTransition(0) && progress>=.48f && progress<=1.34f)maxContact=Mathf.Max(maxContact,contact);
            telemetry.Add(string.Join(",",frame,Time.time.ToString("F4",System.Globalization.CultureInfo.InvariantCulture),info.shortNameHash,progress.ToString("F4",System.Globalization.CultureInfo.InvariantCulture),palm.x.ToString("F5",System.Globalization.CultureInfo.InvariantCulture),palm.y.ToString("F5",System.Globalization.CultureInfo.InvariantCulture),step.ToString("F5",System.Globalization.CultureInfo.InvariantCulture),contact.ToString("F5",System.Globalization.CultureInfo.InvariantCulture),source,upper,fore,resident.IsReturningArm));
            if(recordFrames && frame%2==0)Capture(frame/2);
            frame++;
        }
        catch(Exception e){Failure=e.ToString();Finished=true;recording=false;Restore();Write();}
    }
    void Capture(int index)
    {
        var camera=garden.gardenCamera;var target=camera.targetTexture;var active=RenderTexture.active;var position=camera.transform.position;float size=camera.orthographicSize,aspect=camera.aspect;bool hud=garden.hud.enabled;
        try{var center=(resident.transform.position+resident.display.transform.position)*.5f+Vector3.up*.65f;center.z=position.z;camera.transform.position=center;camera.orthographicSize=1.55f;camera.aspect=1;camera.targetTexture=rt;garden.hud.enabled=false;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,640,640),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(outputDirectory,"frames","frame_"+index.ToString("D4")+".png"),texture.EncodeToPNG());}
        finally{camera.targetTexture=target;RenderTexture.active=active;camera.transform.position=position;camera.orthographicSize=size;camera.aspect=aspect;garden.hud.enabled=hud;}
    }
    void Check(bool valid,string message,bool record=true){if(!valid)throw new InvalidOperationException(message);if(record)checks.Add(message);}
    void Log(string a,string b,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
    static string Hash(string path){if(!File.Exists(path))return "missing";using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));}
    void Write(){if(string.IsNullOrEmpty(outputDirectory))return;Directory.CreateDirectory(outputDirectory);File.WriteAllText(Path.Combine(outputDirectory,"validation.txt"),"Passed="+Passed+"\nFailure="+Failure+"\nmaxContact="+maxContact+"\nmaxPalmStep="+maxStep+"\nframes="+frame+"\n"+string.Join("\n",checks));File.WriteAllLines(Path.Combine(outputDirectory,"telemetry.csv"),telemetry);}
    void Restore(){Application.logMessageReceived-=Log;if(!setup)return;setup=false;Time.captureFramerate=oldCapture;if(resident){resident.enabled=false;resident.animator.ResetTrigger("Greet");resident.animator.ResetTrigger("ArrangeBouquet");resident.animator.Play("Base Layer.Idle",0,0);resident.animator.Update(0);resident.firstReactionDelay=oldDelay;resident.repeatDelay=oldRepeat;}if(garden){garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.RefreshState();garden.CloseSheet();garden.enabled=oldGardenEnabled;}if(resident)resident.enabled=oldResidentEnabled;if(rt){rt.Release();Destroy(rt);}if(texture)Destroy(texture);}
    void OnDestroy()=>Restore();
}
#endif
