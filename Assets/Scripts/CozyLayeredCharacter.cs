using UnityEngine;

// Joint motion operates on the exact reference cutout layers, not the entire texture.
[DefaultExecutionOrder(140)]
public sealed class CozyLayeredCharacter : MonoBehaviour
{
    public Transform spine,head,upperL,foreL,upperR,foreR,legL,legR;
    public Transform toolSocket;
    public SpriteRenderer tool;
    public CozyProceduralAnimator presentation;
    public CozyPlayerRoutine routine;
    public float PoseTime{get;private set;}
    public bool Watering{get;private set;}
    public float PourAngle{get;private set;}
    public event System.Action PourStarted,PourStopped;
    bool pouring;
    float phase;
    public void BeginWater(){Watering=true;PoseTime=0;if(tool)tool.enabled=true;}
    public void EndWater(){Watering=false;PoseTime=0;if(tool)tool.enabled=false;ResetPose();SetPour(false);}
    void LateUpdate()
    {
        if(Watering){PoseTime+=Time.deltaTime;float reach=Mathf.SmoothStep(0,1,Mathf.Clamp01(PoseTime/.6f));float returnBlend=PoseTime>2.4f?1-Mathf.SmoothStep(0,1,(PoseTime-2.4f)/.6f):1;float work=reach*returnBlend;
            Rotate(upperL,-22*work);Rotate(foreL,-35*work);Rotate(upperR,25*work);Rotate(foreR,37*work);Rotate(spine,-3*work);Rotate(head,4*work);
            PourAngle=-28*work;if(toolSocket)toolSocket.localRotation=Quaternion.Euler(0,0,PourAngle);
            SetPour(PoseTime>=.8f&&PoseTime<2.4f);if(PoseTime>=3)EndWater();return;}
        bool walking=routine&&routine.Walking||presentation&&presentation.IsWalking;
        if(walking){phase+=Time.deltaTime*6;float swing=Mathf.Sin(phase);Rotate(upperL,4*swing);Rotate(upperR,-4*swing);Rotate(foreL,2*Mathf.Max(0,swing));Rotate(foreR,2*Mathf.Max(0,-swing));Rotate(legL,-2.8f*swing);Rotate(legR,2.8f*swing);Rotate(head,-swing*.8f);}
        else{ResetPose();Rotate(head,Mathf.Sin(Time.time*.85f)*.6f);}
    }
    void SetPour(bool value){if(value==pouring)return;pouring=value;if(value)PourStarted?.Invoke();else PourStopped?.Invoke();}
    static void Rotate(Transform bone,float angle){if(bone)bone.localRotation=Quaternion.Euler(0,0,angle);}
    public void ResetPose(){foreach(var bone in new[]{spine,head,upperL,foreL,upperR,foreR,legL,legR})Rotate(bone,0);if(toolSocket)toolSocket.localRotation=Quaternion.identity;}
    void OnDisable(){EndWater();}
}
