using UnityEngine;

// Animate the art around an anchored ground root; actual movement owns walking.
// Existing Animator clips retain their joint poses and gameplay events.
[DisallowMultipleComponent]
[DefaultExecutionOrder(150)]
public sealed class CozyProceduralAnimator : MonoBehaviour
{
    public Transform visuals,blobShadow;
    public Animator joints;
    public float hopHeight=.07f,walkFrequency=7f,waddleDegrees=3f;
    public float breathing=.008f;
    public bool idleHop;
    public bool reducedMotion;
    public void SetReducedMotion(bool value) => reducedMotion=value;
    public enum WorkLoop {None,Water,Berries,Feed,Fish}
    public WorkLoop work;
    public bool IsWalking{get;private set;}
    public float HopOffset{get;private set;}
    public float ShadowScale{get;private set;}=1;
    public int Landings{get;private set;}
    public event System.Action Landed;
    Vector3 restPosition,restScale,lastGround;
    Quaternion restRotation;
    float phase,speed,previousHop;
    bool initialized;
    void OnEnable(){Initialize();lastGround=transform.position;speed=0;phase=0;}
    void Initialize(){if(initialized||!visuals)return;initialized=true;restPosition=visuals.localPosition;restScale=visuals.localScale;restRotation=visuals.localRotation;}
    void LateUpdate()
    {
        Initialize();if(!initialized)return;
        float dt=Mathf.Max(.0001f,Time.deltaTime);
        float actualSpeed=Vector2.Distance(lastGround,transform.position)/dt;lastGround=transform.position;
        speed=Mathf.MoveTowards(speed,actualSpeed,dt*12);IsWalking=speed>.035f;
        float h=0,angle=0,sx=1,sy=1;
        if(IsWalking){phase+=dt*walkFrequency*Mathf.Clamp(speed,.6f,2f);h=Mathf.Abs(Mathf.Sin(phase))*hopHeight;angle=Mathf.Sin(phase)*waddleDegrees;
            float air=h/Mathf.Max(.001f,hopHeight);sx=Mathf.Lerp(1.08f,.95f,air);sy=Mathf.Lerp(.92f,1.06f,air);
            if(previousHop>.02f&&h<=.02f){Landings++;Landed?.Invoke();}}
        else{sy=1+Mathf.Sin(Time.time*1.8f+transform.GetSiblingIndex())*breathing;if(idleHop){float cycle=Time.time%2.8f;h=cycle<.65f?Mathf.Sin(cycle/.65f*Mathf.PI)*hopHeight:0;float air=h/Mathf.Max(.001f,hopHeight);sx=Mathf.Lerp(1.04f,.96f,air);sy=Mathf.Lerp(.96f,1.06f,air);}}
        // Station work can explicitly request a presentation loop without awarding resources.
        if(!IsWalking&&work!=WorkLoop.None){float beat=Mathf.Sin(Time.time*3.4f);angle=beat*(work==WorkLoop.Fish?1.4f:2.1f);sx=1+beat*.012f;sy+=Mathf.Abs(beat)*.012f;}
        if(reducedMotion){h=angle=0;sx=sy=1;}
        previousHop=h;HopOffset=h;ShadowScale=1-h/Mathf.Max(.001f,hopHeight)*.26f;
        visuals.localPosition=restPosition+Vector3.up*(h/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y)));visuals.localRotation=restRotation*Quaternion.Euler(0,0,angle);
        visuals.localScale=new Vector3(restScale.x*sx,restScale.y*sy,restScale.z);
        if(blobShadow)blobShadow.localScale=new Vector3(ShadowScale,ShadowScale,1);
    }
    void OnDisable(){if(initialized&&visuals){visuals.localPosition=restPosition;visuals.localScale=restScale;visuals.localRotation=restRotation;}if(blobShadow)blobShadow.localScale=Vector3.one;HopOffset=0;IsWalking=false;}
}
