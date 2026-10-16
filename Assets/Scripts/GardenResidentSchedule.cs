using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>P04A calendar around existing T07/T08 gestures, never a producer of garden resources.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class GardenResidentSchedule : MonoBehaviour
{
    public enum Phase { Idle, ChooseStation, Walk, Reserve, Anticipate, Work, Recover, Release, Rest }
    // Per-scene registry survives component disable but not scene unload/domain-reload-free play.
    static readonly Dictionary<UnityEngine.SceneManagement.Scene,GardenStationReservations> registries=new Dictionary<UnityEngine.SceneManagement.Scene,GardenStationReservations>();
    static int nextOwner;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistries() { registries.Clear(); nextOwner=0; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void TrackUnload() { UnityEngine.SceneManagement.SceneManager.sceneUnloaded-=Unloaded; UnityEngine.SceneManagement.SceneManager.sceneUnloaded+=Unloaded; }
    static void Unloaded(UnityEngine.SceneManagement.Scene scene) { registries.Remove(scene); }
    GardenStationReservations registry;
    GardenStationReservations.Lease lease;
    MonoBehaviour owner;
    Transform station;
    GardenNavigation navigation;
    Func<bool> available, busy, request, automaticReady;
    Action cancel;
    Vector3 footpoint;
    List<Vector3> path;
    int waypoint,seed,cycle,ownerId;
    float due,deadline,nextRenewal,startedAt;
    bool configured, suspended=true, held, seenWork;
    public Phase State {get;private set;}
    public int Changes {get;private set;}
    public int Completed {get;private set;}
    public int Aborted {get;private set;}
    public bool HasLease=>held && registry!=null && registry.Owns(lease,Time.time);
    public int ActiveLeases=>registry==null?0:registry.Count(Time.time);
    public string StationName=>station?station.name:"missing";
    public bool Autonomous {get;set;}=true;
    public void Configure(MonoBehaviour actor,Transform place,Func<bool> canWork,Func<bool> isBusy,Func<bool> start,Action stop,int identity,Func<bool> canStartAutomatically=null)
    {
        automaticReady=canStartAutomatically;owner=actor;station=place;available=canWork;busy=isBusy;request=start;cancel=stop;seed=identity;
        footpoint=transform.position;
        navigation=FindAnyObjectByType<GardenNavigation>();
        var scene=gameObject.scene; ownerId=++nextOwner;
        if(!registries.TryGetValue(scene,out registry))registries.Add(scene,registry=new GardenStationReservations());
        configured=station;
        // The legacy component moves the root independently of station/navigation ownership.
        var legacy=GetComponent<CozyResident>();if(legacy)legacy.enabled=false;
    }
    public void Resume(float initialDelay)
    {
        suspended=false;due=Time.time+Mathf.Max(20,initialDelay);Set(Phase.Idle);
    }
    public void Suspend()
    {
        suspended=true;if(held)registry.Release(lease);held=false;
        if(registry!=null)registry.ReleaseOwner(ownerId);Set(Phase.Idle);
    }
    void Set(Phase state) { if(State==state)return; State=state;Changes++; }
    bool Valid=>configured && !suspended && owner && owner.isActiveAndEnabled && station && station.gameObject.activeInHierarchy;
    bool Acquire()
    {
        if(HasLease)return true;
        held=registry.TryAcquire(ownerId,station.GetEntityId().ToString(),Time.time,out lease);
        nextRenewal=Time.time+2;return held;
    }
    /// <summary>Public gesture requests share the same cap and lease as autonomous work.</summary>
    public bool TryBeginRequest()
    {
        if(!Valid || !available() || (State==Phase.Work || State==Phase.Recover))return false;
        if(!Acquire())return false;
        seenWork=false;startedAt=Time.time;deadline=Time.time+12;Set(Phase.Work);return true;
    }
    public void CancelRequest() { if(held)Abort(); }
    void Rest()
    {
        if(held)registry.Release(lease);held=false;path=null;
        due=Mathf.Max(Time.time+1,startedAt+GardenStationReservations.RestSeconds(seed,cycle++));Set(Phase.Rest);
    }
    void Abort()
    {
        Aborted++;cancel?.Invoke();deadline=Time.time+1;Set(Phase.Recover);
        // Preserve the lease during the native gesture's smooth return, unless already expired.
    }
    void Update()
    {
        if(!Valid) { if(held){cancel?.Invoke();Suspend();}return; }
        if(held && (!HasLease || (Time.time>=nextRenewal && !registry.Renew(lease,Time.time))))
        { held=false;Abort(); }
        if(held && Time.time>=nextRenewal)nextRenewal=Time.time+2;
        switch(State)
        {
            case Phase.Idle: case Phase.Rest:
                if(Autonomous && Time.time>=due && available() && (automaticReady==null || automaticReady()))Set(Phase.ChooseStation);break;
            case Phase.ChooseStation:
                // Contact-calibrated actors only choose their existing compatible station.
                // No invented work at locked/missing places; no moves of station parents.
                path=navigation?navigation.FindPath(transform.position,footpoint):null;
                if(Vector3.Distance(transform.position,footpoint)<.015f){path=new List<Vector3>();}
                if(path==null){Aborted++;Rest();break;}
                waypoint=0;deadline=Time.time+8;Set(Phase.Walk);break;
            case Phase.Walk:
                if(Time.time>=deadline || !available()){Aborted++;Rest();break;}
                if(waypoint>=path.Count){Set(Phase.Reserve);break;}
                var target=path[waypoint];
                if(navigation && !navigation.IsClear(transform.position,target)){Aborted++;Rest();break;}
                transform.position=Vector3.MoveTowards(transform.position,target,Time.deltaTime*.6f);
                if(Vector3.Distance(transform.position,target)<.001f)waypoint++;
                break;
            case Phase.Reserve:
                if(!available() || !Acquire()){Rest();break;}
                due=Time.time+.2f;Set(Phase.Anticipate);break;
            case Phase.Anticipate:
                if(!available()){Abort();break;}
                if(Time.time>=due && !request()){Rest();}break;
            case Phase.Work:
                if(busy())seenWork=true;
                if(Time.time>=deadline){Abort();break;}
                if(!busy() && (seenWork || Time.time>=deadline-11))
                {if(seenWork)Completed++;else Aborted++;deadline=Time.time+.5f;Set(Phase.Recover);}break;
            case Phase.Recover:
                if(!busy() || Time.time>=deadline){Set(Phase.Release);}break;
            case Phase.Release:Rest();break;
        }
    }
    void OnDisable(){if(held)cancel?.Invoke();Suspend();}
    void OnDestroy(){Suspend();}
    void OnApplicationPause(bool paused){if(paused){cancel?.Invoke();Suspend();}else if(owner && owner.isActiveAndEnabled)Resume(20);}
}
