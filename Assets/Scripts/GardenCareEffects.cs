using System.Collections;
using UnityEngine;

// A touch tool, independent of every resident. The native clip owns its pose and pour window.
public class GardenCareEffects : MonoBehaviour
{
    public NativeGarden garden;
    public Animator animator;
    public Transform rig,spout;
    public SpriteRenderer tool;
    public ParticleSystem stream;
    public GardenWaterImpact impacts;
    public int WaterCycles {get;private set;}
    public int PourParticles {get;private set;}
    public bool IsPouring {get;private set;}
    public bool CanPresent => isActiveAndEnabled && rig && tool && animator && stream && garden;
    int bedIndex; float cadence; int emitted;bool activeCycle,presenting;
    string presentationId;
    void Awake(){tool.enabled=false;stream.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    void OnEnable(){if(!garden)garden=GetComponent<NativeGarden>();if(garden)garden.ActionCommitted+=OnCommitted;}
    void OnCommitted(GardenActionResult notice)
    {
        if(!notice.committed||notice.reason!="water"||notice.reducedMotion||presenting||!CanPresent)return;
        if(garden.cozyPlayerWork&&garden.cozyPlayerWork.CanPresent)return;
        presentationId=notice.operationId;presenting=true;StartCoroutine(Present(notice.bed));
    }
    IEnumerator Present(int index)
    {
        yield return Water(index);
        string id=presentationId;presenting=false;presentationId=null;
        if(garden)garden.NotifyPresentationFinished(id);
    }
    public void CancelPresentation()
    {
        presenting=false;presentationId=null;StopAllCoroutines();
        IsPouring=false;activeCycle=false;if(tool)tool.enabled=false;if(stream)stream.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    public IEnumerator Water(int index)
    {
        bedIndex=index;emitted=0;cadence=0;IsPouring=false;activeCycle=true;
        rig.position=garden.beds[index].root.position+new Vector3(-.75f,1.35f,0);
        tool.sortingOrder=garden.beds[index].soil.sortingOrder+60;
        stream.GetComponent<ParticleSystemRenderer>().sortingOrder=tool.sortingOrder-1;
        tool.enabled=true;animator.Play("Watering",0,0);animator.Update(0);
        float deadline=Time.time+2.5f;
        do{yield return null;}while(Time.time<deadline&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime<1);
        IsPouring=false;activeCycle=false;tool.enabled=false;WaterCycles++;
    }
    public void BeginPour(){if(!activeCycle)return;IsPouring=true;cadence=0;stream.Play();}
    public void EndPour(){IsPouring=false;}
    void Update()
    {
        if(!IsPouring||emitted>=10)return;
        cadence-=Time.deltaTime;
        while(cadence<=0&&emitted<10){EmitDrop(emitted++);cadence+=.055f;}
    }
    void EmitDrop(int index)
    {
        Vector3 to=GardenNavigation.World(GardenNavigation.Ground(garden.beds[bedIndex].root.position+Vector3.up*.25f)+new Vector2((index%3-1)*.37f,(index/3%3-1)*.26f));
        Vector3 from=spout.position;const float lifetime=.36f;
        Vector3 gravity=new Vector3(0,-6,0);
        var particle=new ParticleSystem.EmitParams{position=from,velocity=(to-from-gravity*.5f*lifetime*lifetime)/lifetime,startLifetime=lifetime,startSize=.07f,startColor=new Color(.68f,.87f,.94f,.92f)};
        stream.Emit(particle,1);PourParticles++;
        StartCoroutine(ImpactAfterFlight(to,garden.beds[bedIndex].soil.sortingOrder+7,lifetime));
    }
    IEnumerator ImpactAfterFlight(Vector3 point,int order,float delay){yield return new WaitForSeconds(delay);garden.RefreshBedVisual(bedIndex);impacts?.Emit(point,order);}
    void OnDisable()
    {
        bool was=presenting;string id=presentationId;
        if(garden)garden.ActionCommitted-=OnCommitted;
        CancelPresentation();
        if(was&&garden)garden.NotifyPresentationCancelled(id);
    }
}
