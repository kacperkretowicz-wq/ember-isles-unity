using UnityEngine;

// Each arrival restarts one short pulse, so overlapping rewards cannot stack scales.
public class GardenCounterPulse : MonoBehaviour
{
    Vector3 restingScale;float elapsed=1;
    public int ArrivalCount {get;private set;}
    void Awake(){restingScale=transform.localScale;}
    public void Arrive(){elapsed=0;ArrivalCount++;}
    void Update(){elapsed+=Time.unscaledDeltaTime;float k=Mathf.Clamp01(elapsed/.2f);float pulse=Mathf.Sin(k*Mathf.PI)*(1-k);transform.localScale=restingScale*(1+pulse*.12f);}
    void OnDisable(){if(restingScale!=Vector3.zero)transform.localScale=restingScale;}
}
