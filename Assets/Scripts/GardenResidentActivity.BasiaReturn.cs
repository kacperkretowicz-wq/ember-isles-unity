using UnityEngine;

public sealed partial class GardenResidentActivity
{
    public bool useT07 = true;
    AnimatorOverrideController t07Controller;
    Transform returnArm, returnForearm, pinchPoint;
    SpriteRenderer sourceArmArt, returnArmArt, returnForearmArt;
    Vector3 shoulderPosition, previousPalm, interruptedPalm;
    bool t07, previousWorking, returningArm;
    float armReturnElapsed, previousActivityProgress;
    public bool IsReturningArm => returningArm;

    // Two bone solve, selecting the elbow closest to the original illustration.
    // Shared by the Editor baker and the interruption path; no stretching/scaling.
    public static Vector2 SolveBasiaArm(Vector2 a, Vector2 b, Vector2 target, Vector2 referenceElbow)
    {
        float distance=Mathf.Max(.00001f,target.magnitude);
        float offset=Mathf.Acos(Mathf.Clamp((a.sqrMagnitude+target.sqrMagnitude-b.sqrMagnitude)/(2*a.magnitude*distance),-1,1))*Mathf.Rad2Deg;
        float aim=Mathf.Atan2(target.y,target.x)*Mathf.Rad2Deg, baseline=Mathf.Atan2(a.y,a.x)*Mathf.Rad2Deg;
        float first=Mathf.DeltaAngle(baseline,aim-offset),second=Mathf.DeltaAngle(baseline,aim+offset);
        Vector2 End(float angle)=>(Vector2)(Quaternion.Euler(0,0,angle)*(Vector3)a);
        float shoulder=Vector2.Distance(End(first),referenceElbow)<=Vector2.Distance(End(second),referenceElbow)?first:second;
        Vector2 rest=target-End(shoulder);
        return new Vector2(shoulder,Mathf.DeltaAngle(Mathf.Atan2(b.y,b.x)*Mathf.Rad2Deg,Mathf.Atan2(rest.y,rest.x)*Mathf.Rad2Deg)-shoulder);
    }

    void InitializeBasiaReturn()
    {
        if(!useT07)return;
        string prefix=transform.Find("Visuals/SourceResidentCutout")?"Visuals/":"";
        var motion=Resources.Load<AnimationClip>("Basia/Basia_ArrangeBouquet_T07"+(prefix.Length>0?"_Visuals":""));
        if(!motion)return;
        t07Controller=new AnimatorOverrideController(animator.runtimeAnimatorController);
        var overrides=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>>();
        foreach(var clip in animator.runtimeAnimatorController.animationClips)
            if(clip.name.Contains("ArrangeBouquet"))overrides.Add(new System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>(clip,motion));
        if(overrides.Count==0){Destroy(t07Controller);t07Controller=null;return;}
        t07Controller.ApplyOverrides(overrides);animator.runtimeAnimatorController=t07Controller;t07=true;
        string upper=prefix+"SourceResidentCutout/UpperBody";
        returnArm=transform.Find(upper+"/BouquetActivityArm");
        returnForearm=returnArm?returnArm.Find("Forearm"):null;
        var finger=returnForearm?returnForearm.Find("FingerPinchPoint"):null;
        var original=transform.Find(upper+"/right-arm/art");
        if(!finger || !original){t07=false;return;}
        sourceArmArt=original.GetComponent<SpriteRenderer>();
        returnArmArt=returnArm.Find("art").GetComponent<SpriteRenderer>();
        returnForearmArt=returnForearm.Find("art").GetComponent<SpriteRenderer>();
        pinchPoint=finger;shoulderPosition=returnArm.localPosition;
        FitBasiaCutout(returnArmArt,new Vector2(.28f,.94f),new Vector2(.79f,.13f),returnForearm.localPosition);
        FitBasiaCutout(returnForearmArt,new Vector2(.89f,.55f),new Vector2(.08f,.34f),pinchPoint.localPosition);
        // Use the existing tabletop point nearest Basia. This changes presentation
        // order only, before GardenBouquetDisplay builds its visuals; no transforms.
        if(display.slots!=null && display.slots.Length==2 && display.slots[0] && display.slots[1] &&
            Vector2.Distance(returnArm.position,display.slots[1].position)<Vector2.Distance(returnArm.position,display.slots[0].position))
        {var first=display.slots[0];display.slots[0]=display.slots[1];display.slots[1]=first;}
    }

    public static void FitBasiaCutout(SpriteRenderer art,Vector2 start,Vector2 end,Vector2 bone)
    {
        var sprite=art.sprite;
        Vector2 Pixel(Vector2 uv)=>new Vector2((uv.x*sprite.rect.width-sprite.pivot.x)/sprite.pixelsPerUnit,(uv.y*sprite.rect.height-sprite.pivot.y)/sprite.pixelsPerUnit);
        Vector2 delta=Pixel(end)-Pixel(start);
        float scale=bone.magnitude/delta.magnitude;
        var rotation=Quaternion.Euler(0,0,Mathf.DeltaAngle(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,Mathf.Atan2(bone.y,bone.x)*Mathf.Rad2Deg));
        art.transform.localScale=Vector3.one*scale;art.transform.localRotation=rotation;
        art.transform.localPosition=-(rotation*(Vector3)(Pixel(start)*scale));
    }

    Vector3 SourcePalm(float x=113,float y=94)
    {
        var sprite=sourceArmArt.sprite;
        return sourceArmArt.transform.TransformPoint(new Vector3((x-sprite.pivot.x)/sprite.pixelsPerUnit,(sprite.rect.height-y-sprite.pivot.y)/sprite.pixelsPerUnit));
    }

    void PosePalm(Vector3 palm)
    {
        Vector3 shoulder=returnArm.parent.InverseTransformPoint(SourcePalm(97,61));
        returnArm.localPosition=shoulder;
        Vector2 target=returnArm.parent.InverseTransformPoint(palm)-shoulder;
        Vector2 a=returnForearm.localPosition,b=pinchPoint.localPosition;
        float reach=a.magnitude+b.magnitude-.0001f;
        // The old cutouts differ slightly in length. A small shoulder correction
        // closes that seam without scaling any source artwork or moving the feet.
        if(target.magnitude>reach)
            returnArm.localPosition=shoulder+(Vector3)(target.normalized*(target.magnitude-reach));
        var angles=SolveBasiaArm(a,b,returnArm.parent.InverseTransformPoint(palm)-returnArm.localPosition,
            returnArm.parent.InverseTransformPoint(SourcePalm(107,81))-returnArm.localPosition);
        returnArm.localRotation=Quaternion.Euler(0,0,angles.x);returnForearm.localRotation=Quaternion.Euler(0,0,angles.y);
    }

    void OnDestroy(){if(t07Controller)Destroy(t07Controller);}

    void ResetBasiaReturn(){returningArm=previousWorking=false;armReturnElapsed=0;if(returnArm)returnArm.localPosition=shoulderPosition;}

    // Runs after Animator evaluation. The presentation component itself is early
    // for slot selection; current world-space targets also follow idle breathing.
    void LateUpdate()
    {
        if(!t07 || !animator || !animator.isActiveAndEnabled)return;
        bool working=IsArranging;
        var info=animator.GetCurrentAnimatorStateInfo(0);
        bool interrupted=previousWorking && (!working || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).fullPathHash!=ActivityState));
        if(interrupted && !returningArm && previousActivityProgress<.94f)
        {returningArm=true;armReturnElapsed=0;interruptedPalm=previousPalm;}
        Vector3 palm=SourcePalm();bool segmented=false;
        if(returningArm)
        {
            palm=Vector3.Lerp(interruptedPalm,palm,Mathf.SmoothStep(0,1,armReturnElapsed/.44f));
            segmented=armReturnElapsed<.44f;
            if(!segmented)returningArm=false;
            armReturnElapsed+=Time.deltaTime;
        }
        else if(working)
        {
            float t=info.normalizedTime*1.8f;
            Vector3 contact=display.slots[0].position+Vector3.up*display.stemHeight*.38f;
            if(t>.18f && t<.46f)palm=Vector3.Lerp(palm,contact,Mathf.SmoothStep(0,1,(t-.18f)/.28f));
            else if(t>=.46f && t<=1.36f){float u=(t-.46f)/.9f;palm=contact+Vector3.up*(.012f*Mathf.Sin(u*Mathf.PI*4)*Mathf.Sin(u*Mathf.PI));}
            else if(t>1.36f)palm=Vector3.Lerp(contact,palm,Mathf.SmoothStep(0,1,(t-1.36f)/.44f));
            segmented=t>0 && t<1.8f;
        }
        if(segmented)PosePalm(palm);else returnArm.localPosition=shoulderPosition;
        sourceArmArt.enabled=!segmented;returnArmArt.enabled=returnForearmArt.enabled=segmented;
        previousPalm=palm;previousWorking=working && !returningArm;
        if(working)previousActivityProgress=info.normalizedTime;
    }
}
