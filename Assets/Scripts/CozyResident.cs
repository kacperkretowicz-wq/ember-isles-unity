using UnityEngine;
public class CozyResident : MonoBehaviour
{
 public Vector3 home;
 Vector3 scale;
 void Awake(){scale=transform.localScale;}
 void Update(){float phase=Time.time*1.3f+home.x;transform.position=home+Vector3.up*Mathf.Sin(phase)*.014f;transform.localScale=scale+Vector3.up*(Mathf.Sin(phase)*.004f);}
}
