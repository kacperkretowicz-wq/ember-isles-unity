using UnityEngine;

/// <summary>
/// Source Zdzisław notices the existing, visible garden butterfly. Presentation
/// only: no cultivation, stock, coins, relationship progress or save mutation.
/// A native BlendTree gives the head/hand pose its actual left/right direction.
/// </summary>
[DisallowMultipleComponent]
public sealed partial class GardenZdzislawObservation : MonoBehaviour
{
    public Animator animator;
    public GardenButterfly butterfly;
    public Camera observationCamera;
    public Transform visualRig, gazeOrigin;
    [Min(.5f)] public float watchRadius = 6.25f;
    [Min(8f)] public float repeatDelay = 36f;
    [Min(.1f)] public float firstReactionDelay = .95f;

    static readonly int Observe = Animator.StringToHash("ObserveButterfly");
    static readonly int Side = Animator.StringToHash("ButterflySide");
    static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    static readonly int Observing = Animator.StringToHash("Base Layer.ObserveButterfly");
    bool valid, wasObserving, visible;
    float nextInspection, nextObservation, targetSide = 1, lastProgress;

    public GardenResidentSchedule Schedule { get; private set; }

    public int StartedObservations { get; private set; }
    public int CompletedObservations { get; private set; }
    public int InterruptedObservations { get; private set; }
    public bool IsObserving => animator && animator.isActiveAndEnabled && animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Observing;
    public bool HasVisibleButterfly => visible;

    void Awake()
    {
        valid = animator && animator.runtimeAnimatorController && butterfly && gazeOrigin && visualRig && observationCamera;
        if (!valid) return;
        InitializeT08();
        Schedule=gameObject.AddComponent<GardenResidentSchedule>();
        Schedule.Configure(this,transform,()=>CanSeeButterfly() && Time.time>=nextObservation,
            ()=>IsObserving || IsNoting || animator.IsInTransition(0),RequestObservation,CancelObservation,8);
        bool trigger=false, side=false;
        foreach(var parameter in animator.parameters)
        {
            if(parameter.nameHash == Observe && parameter.type == AnimatorControllerParameterType.Trigger) trigger=true;
            if(parameter.nameHash == Side && parameter.type == AnimatorControllerParameterType.Float) side=true;
        }
        valid = trigger && side;
        if (!valid) Debug.LogWarning("Zdzisław observation requires the installed native ObserveButterfly controller.",this);
    }

    void OnEnable()
    {
        if(Schedule)Schedule.Resume(firstReactionDelay);
        nextInspection=0; nextObservation=Mathf.Max(nextObservation,Time.time+firstReactionDelay);
        visible=wasObserving=false;
    }

    void OnDisable()
    {
        if(Schedule)Schedule.Suspend();
        visible=false;
        if(!valid || !animator || !animator.isActiveAndEnabled) return;
        animator.ResetTrigger(Observe);
        if(t08) animator.ResetTrigger(Note);
        HideT08Props();
        if(IsObserving || IsNoting) animator.CrossFadeInFixedTime(Idle,.22f,0);
        wasObserving=false;
    }

    void Update()
    {
        if(!valid || !animator.isActiveAndEnabled) return;
        UpdateT08();
        bool observing=IsObserving;
        if(observing && !wasObserving) StartedObservations++;
        if(observing) lastProgress=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if(t08 && observing && visible && lastProgress>=.94f && !animator.IsInTransition(0)) animator.SetTrigger(Note);
        if(!observing && wasObserving)
        {
            if(lastProgress >= .94f && visible) CompletedObservations++;
            else InterruptedObservations++;
        }
        wasObserving=observing;

        if(Time.time >= nextInspection || observing || IsNoting)
        {
            visible=CanSeeButterfly();
            if(visible) targetSide=Direction();
            else
            {
                animator.ResetTrigger(Observe);
                if(t08) animator.ResetTrigger(Note);
                if((observing || IsNoting) && (!animator.IsInTransition(0) || animator.GetNextAnimatorStateInfo(0).fullPathHash!=Idle)) animator.CrossFadeInFixedTime(Idle,.35f,0);
            }
            nextInspection=Time.time+.3f;
        }
        if(observing)
            animator.SetFloat(Side,targetSide,.28f,Time.deltaTime);
        else if(!Schedule && visible && Time.time >= nextObservation && !animator.IsInTransition(0) &&
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Idle)
            RequestObservation();
    }

    public bool RequestObservation()
    {
        if(!valid || Time.time < nextObservation || !animator.isActiveAndEnabled || animator.IsInTransition(0) ||
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash != Idle || !CanSeeButterfly()) return false;
        if(Schedule && !Schedule.TryBeginRequest())return false;
        targetSide=Direction(); animator.SetFloat(Side,targetSide); animator.SetTrigger(Observe);
        nextObservation=Time.time+Mathf.Max(36f,repeatDelay);
        return true;
    }

    void CancelObservation()
    {
        if(!animator || !animator.isActiveAndEnabled)return;
        animator.ResetTrigger(Observe);if(t08)animator.ResetTrigger(Note);
        if(IsObserving || IsNoting)animator.CrossFadeInFixedTime(Idle,.35f,0);
    }

    bool CanSeeButterfly()
    {
        if(!butterfly || !butterfly.isActiveAndEnabled || butterfly.IsSheltered || !gazeOrigin || !observationCamera) return false;
        if(Vector2.Distance(gazeOrigin.position,butterfly.transform.position) > watchRadius) return false;
        Vector3 viewport=observationCamera.WorldToViewportPoint(butterfly.transform.position);
        if(viewport.z <= 0 || viewport.x < -.02f || viewport.x > 1.02f || viewport.y < -.02f || viewport.y > 1.02f) return false;
        if(butterfly.parts == null) return false;
        foreach(var part in butterfly.parts)
            if(part && part.enabled && part.gameObject.activeInHierarchy && part.sprite && part.color.a > .25f) return true;
        return false;
    }

    float Direction()
    {
        var target=visualRig.InverseTransformPoint(butterfly.transform.position);
        var head=visualRig.InverseTransformPoint(gazeOrigin.position);
        return Mathf.Clamp((target.x-head.x)/.7f,-1,1);
    }
}
