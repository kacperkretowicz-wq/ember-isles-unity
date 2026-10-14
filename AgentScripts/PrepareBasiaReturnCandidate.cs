using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Reversible A/B candidate for the last 1.3 seconds of the already validated
/// bouquet activity. Prepare creates a new clip; it does not change the scene
/// or active controller. Activate/Restore must be called explicitly by root.
/// </summary>
public static class PrepareBasiaReturnCandidate
{
    const string Folder="Assets/Animations/ResidentActivities";
    const string OriginalClip=Folder+"/Basia_ArrangeBouquet.anim";
    const string CandidateClip=Folder+"/Basia_ArrangeBouquet_SingleOutlineCandidate.anim";
    const string ControllerPath=Folder+"/BasiaActivities.controller";
    const string Upper="SourceResidentCutout/UpperBody";
    const string Arm=Upper+"/BouquetActivityArm";
    const string Forearm=Arm+"/Forearm";
    const string OriginalArm=Upper+"/right-arm/art";
    const float SwapTime=4.70f;

    public static string Prepare()
    {
        var root=Resident();
        var source=AssetDatabase.LoadAssetAtPath<AnimationClip>(OriginalClip);
        if(!source) throw new InvalidOperationException("Validated return clip is missing.");
        var candidate=AssetDatabase.LoadAssetAtPath<AnimationClip>(CandidateClip);
        if(!candidate) { candidate=UnityEngine.Object.Instantiate(source); AssetDatabase.CreateAsset(candidate,CandidateClip); }
        else EditorUtility.CopySerialized(source,candidate);
        candidate.name="Basia_ArrangeBouquet_SingleOutlineCandidate";

        var joint=root.Find(Arm); var elbow=root.Find(Forearm); var finger=root.Find(Forearm+"/FingerPinchPoint");
        var original=root.Find(OriginalArm).GetComponent<SpriteRenderer>();
        var sprite=original.sprite;
        Vector2 AtPixel(float x,float y)
        {
            var point=new Vector3((x-sprite.pivot.x)/sprite.pixelsPerUnit,(sprite.rect.height-y-sprite.pivot.y)/sprite.pixelsPerUnit,0);
            return joint.parent.InverseTransformPoint(original.transform.TransformPoint(point))-joint.localPosition;
        }
        // Both branches meet the same inspected original palm point. The previous
        // branch minimized shoulder rotation but put the elbow far from the old
        // silhouette. This candidate minimizes its distance to the source elbow.
        Vector2 target=AtPixel(113,94), sourceElbow=AtPixel(107,81);
        Vector2 a=elbow.localPosition,b=finger.localPosition;
        float distance=target.magnitude;
        if(distance>a.magnitude+b.magnitude+.002f)
            throw new InvalidOperationException("Original palm target is unreachable without stretching; candidate refused.");
        float offset=Mathf.Acos(Mathf.Clamp((a.sqrMagnitude+target.sqrMagnitude-b.sqrMagnitude)/(2*a.magnitude*Mathf.Max(.001f,distance)),-1,1))*Mathf.Rad2Deg;
        float aim=Mathf.Atan2(target.y,target.x)*Mathf.Rad2Deg, baseline=Mathf.Atan2(a.y,a.x)*Mathf.Rad2Deg;
        float first=Mathf.DeltaAngle(baseline,aim-offset), second=Mathf.DeltaAngle(baseline,aim+offset);
        Vector2 End(float angle)=>(Vector2)(Quaternion.Euler(0,0,angle)*(Vector3)a);
        float shoulder=Vector2.Distance(End(first),sourceElbow)<=Vector2.Distance(End(second),sourceElbow)?first:second;
        Vector2 rest=target-End(shoulder);
        float lower=Mathf.DeltaAngle(Mathf.Atan2(b.y,b.x)*Mathf.Rad2Deg,Mathf.Atan2(rest.y,rest.x)*Mathf.Rad2Deg)-shoulder;
        SetFinalAngle(candidate,Arm,shoulder);
        SetFinalAngle(candidate,Forearm,lower);

        // Exactly one complete arm silhouette at any time. Work/contact through
        // 3.55s remains byte-for-byte curve-equivalent to the validated activity.
        var times=new[]{0f,.51f,.52f,SwapTime-.001f,SwapTime,5.8f};
        SetEnabled(candidate,Arm+"/art",times,new[]{0f,0f,1f,1f,0f,0f});
        SetEnabled(candidate,Forearm+"/art",times,new[]{0f,0f,1f,1f,0f,0f});
        SetEnabled(candidate,OriginalArm,times,new[]{1f,1f,0f,0f,1f,1f});
        foreach(string path in new[]{Arm+"/art",Forearm+"/art",OriginalArm})
            AnimationUtility.SetEditorCurve(candidate,EditorCurveBinding.FloatCurve(path,typeof(SpriteRenderer),"m_Color.a"),
                AnimationCurve.Constant(0,5.8f,1));
        var bindings=AnimationUtility.GetCurveBindings(candidate);
        AnimationCurve Enabled(string path)=>AnimationUtility.GetEditorCurve(candidate,bindings.Single(binding=>binding.path==path && binding.propertyName=="m_Enabled"));
        var oldCurve=Enabled(OriginalArm); var upperCurve=Enabled(Arm+"/art"); var lowerCurve=Enabled(Forearm+"/art");
        for(int frame=0;frame<=348;frame++)
        {
            float time=frame/60f;
            int oldArm=oldCurve.Evaluate(time)>=.5f?1:0, newArm=upperCurve.Evaluate(time)>=.5f?1:0;
            if(oldArm+newArm!=1 || (lowerCurve.Evaluate(time)>=.5f?1:0)!=newArm)
                throw new InvalidOperationException("Candidate visibility creates a double/missing arm at "+time);
        }
        EditorUtility.SetDirty(candidate); AssetDatabase.SaveAssets();
        return "Prepared separate no-overlap return candidate; production clip/controller/scene unchanged. " +
            "Final shoulder="+shoulder.ToString("F2")+", elbow="+lower.ToString("F2")+
            "; palm target unchanged; nearest-source elbow branch; atomic swap4.70s, no alpha overlap. " +
            "Actual visual A/B must decide whether remaining contour change is better than the validated0.18s blend. " +
            "Call Activate() only in Edit Mode for isolated QA; Restore() reinstates the152-frame validated motion.";
    }

    public static string Activate()=>SetMotion(CandidateClip,"single-outline candidate");
    public static string Restore()=>SetMotion(OriginalClip,"152-frame validated return");

    static string SetMotion(string clipPath,string description)
    {
        var root=Resident();
        var animator=root.GetComponent<Animator>();
        if(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)!=ControllerPath)
            throw new InvalidOperationException("The expected owned Basia controller is not active.");
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        var state=controller.layers[0].stateMachine.states.SingleOrDefault(s=>s.state.name=="ArrangeBouquet").state;
        if(!motion || !state) throw new InvalidOperationException("Prepare the candidate and retain the existing activity state first.");
        Undo.RecordObject(state,"Basia return A/B"); state.motion=motion;
        EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        return "Owned ArrangeBouquet state now uses "+description+". Scene transforms, root/legs, table, flowers, gameplay and original MainResidents assets unchanged.";
    }

    static Transform Resident()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Prepare or select return A/B in Edit Mode only.");
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Open the existing sprite garden.");
        var resident=UnityEngine.Object.FindObjectsByType<GardenResidentActivity>(FindObjectsInactive.Include).SingleOrDefault(r=>r.gameObject.scene==scene);
        if(!resident || !resident.transform.Find(Arm) || !resident.transform.Find(Forearm+"/FingerPinchPoint") || !resident.transform.Find(OriginalArm))
            throw new InvalidOperationException("The existing Basia rig and validated activity are required.");
        return resident.transform;
    }

    static void SetFinalAngle(AnimationClip clip,string path,float angle)
    {
        var binding=AnimationUtility.GetCurveBindings(clip).Single(b=>b.path==path && b.propertyName=="localEulerAnglesRaw.z");
        var curve=AnimationUtility.GetEditorCurve(clip,binding); var keys=curve.keys;
        bool found=false;
        for(int i=0;i<keys.Length;i++) if(keys[i].time>=4.48f && keys[i].time<=4.72f)
        { keys[i].value=angle; keys[i].inTangent=keys[i].outTangent=0; found=true; }
        if(!found) throw new InvalidOperationException("Validated return key times are missing: "+path);
        curve.keys=keys; AnimationUtility.SetEditorCurve(clip,binding,curve);
    }

    static void SetEnabled(AnimationClip clip,string path,float[] times,float[] values)
    {
        var binding=AnimationUtility.GetCurveBindings(clip).Single(b=>b.path==path && b.propertyName=="m_Enabled");
        var keys=new Keyframe[times.Length];
        for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(times[i],values[i],float.PositiveInfinity,float.PositiveInfinity);
        AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(keys));
    }
}
