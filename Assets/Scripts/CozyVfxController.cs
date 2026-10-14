using UnityEngine;

// Presentation only: authored prefab systems never award items or change garden state.
public sealed class CozyVfxController : MonoBehaviour
{
    public ParticleSystem heartsPrefab;
    public int HeartBursts{get;private set;}
    ParticleSystem hearts;
    void Awake(){if(heartsPrefab)hearts=Instantiate(heartsPrefab,transform);}
    public void Celebrate(Vector3 point)
    {
        if(!hearts)return;hearts.transform.position=point;
        for(int i=0;i<3;i++)hearts.Emit(new ParticleSystem.EmitParams{position=point+new Vector3((i-1)*.11f,0,0),velocity=new Vector3((i-1)*.035f,.28f+i*.03f,0),startSize=.14f,startLifetime=1.5f,startColor=Color.white},1);
        HeartBursts++;
    }
    void OnDisable(){if(hearts)hearts.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
}
