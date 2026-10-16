using UnityEngine;

// A world-space uGUI button shares the existing EventSystem/touch route.
public sealed class WorldBubbleUI : MonoBehaviour
{
    public NativeGarden garden;
    public int bedIndex;
    public Canvas canvas;
    public RectTransform visual;
    public UnityEngine.UI.Button button;
    public UnityEngine.UI.Image icon;
    public float worldHeight=.40f;
    public int AcceptedClicks{get;private set;}
    bool shown;
    float age;
    void Awake(){if(button)button.onClick.AddListener(Activate);Hide();}
    void OnDestroy(){if(button)button.onClick.RemoveListener(Activate);}
    void Hide(){shown=false;age=0;if(canvas)canvas.enabled=false;if(button)button.interactable=false;}
    void OnDisable()=>Hide();
    void LateUpdate()
    {
        bool ready=garden&&garden.state?.plants!=null&&bedIndex>=0&&bedIndex<garden.state.plants.Length&&garden.beds!=null&&bedIndex<garden.beds.Length&&canvas&&button&&visual&&garden.sheet&&garden.SelectedBed==bedIndex&&!garden.IsWorking&&!garden.sheet.activeSelf&&garden.state.plants[bedIndex].planted&&garden.state.plants[bedIndex].growth>=1;
        if(ready!=shown){shown=ready;age=0;canvas.enabled=ready;button.interactable=ready;}
        if(!ready)return;age+=Time.deltaTime;float t=Mathf.Clamp01(age/.45f),pop=1-Mathf.Pow(1-t,3)*Mathf.Cos(t*Mathf.PI*2);
        visual.localScale=Vector3.one*pop;
        var bed=garden.beds[bedIndex];var bounds=bed.soil.bounds;transform.position=new Vector3(bounds.center.x,bounds.max.y+.20f+Mathf.Sin(Time.time*1.5f)*.035f,0);
        transform.localScale=Vector3.one*(worldHeight/110f);
    }
    public void Activate()
    {
        if(!shown||!garden||garden.IsWorking||garden.sheet.activeSelf)return;
        var plant=garden.state.plants[bedIndex];if(!plant.planted||plant.growth<1)return;
        int before=garden.CompletedActions;garden.SelectBed(bedIndex);garden.HarvestSelected();if(garden.CompletedActions>before)AcceptedClicks++;
    }
}
