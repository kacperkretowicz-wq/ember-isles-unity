using UnityEngine;

// A short presentation on newly built ground. Existing beds and flowers never use this effect.
public class GardenPlotArrival : MonoBehaviour
{
    Vector3 scale;float elapsed;
    void OnEnable(){scale=transform.localScale;elapsed=0;transform.localScale=scale*.92f;}
    void Update(){elapsed+=Time.deltaTime;float k=Mathf.Clamp01(elapsed/.32f);transform.localScale=scale*Mathf.Lerp(.92f,1,1-(1-k)*(1-k));if(k>=1){transform.localScale=scale;Destroy(this);}}
}
