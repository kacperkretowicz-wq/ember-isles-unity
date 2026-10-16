using UnityEngine;

// One reusable burst system. Presentation has no authority over resources or rewards.
public sealed class CozyVfxController : MonoBehaviour
{
    public ParticleSystem heartsPrefab;
    public int HeartBursts{get;private set;}
    public const float BurstCooldown=.12f;
    ParticleSystem hearts;
    float nextBurst;
    void Awake()=>Initialize();
    void Initialize(){if(hearts||!heartsPrefab)return;hearts=Instantiate(heartsPrefab,transform);hearts.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=hearts.main;main.playOnAwake=false;main.loop=false;main.maxParticles=24;var emission=hearts.emission;emission.enabled=false;}
    public void Celebrate(Vector3 point)
    {
        if(!isActiveAndEnabled||Time.unscaledTime<nextBurst)return;Initialize();if(!hearts)return;
        nextBurst=Time.unscaledTime+BurstCooldown;hearts.transform.position=point;
        for(int i=0;i<3;i++)hearts.Emit(new ParticleSystem.EmitParams{position=point+new Vector3((i-1)*.11f,0,0),velocity=new Vector3((i-1)*.035f,.28f+i*.03f,0),startSize=.14f,startLifetime=1.5f,startColor=Color.white},1);
        HeartBursts++;
    }
    void OnDisable(){if(hearts)hearts.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
}
