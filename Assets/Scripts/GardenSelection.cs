using UnityEngine;

public class GardenSelection : MonoBehaviour
{
    public LineRenderer outline,ink;
    public int selectedIndex;
    NativeGarden garden;float reveal;
    void Awake(){garden=GetComponent<NativeGarden>();}
    public void Select(int index){selectedIndex=index;reveal=0;}
    void LateUpdate()
    {
        if(!garden||!outline||!ink||garden.beds==null||garden.beds.Length==0)return;
        var focus=garden.GetComponent<GardenHudFocus>();bool visible=!focus||focus.HasBedSelection;
        outline.enabled=ink.enabled=visible;if(!visible)return;
        selectedIndex=Mathf.Clamp(selectedIndex,0,garden.beds.Length-1);
        reveal=Mathf.MoveTowards(reveal,1,Time.unscaledDeltaTime/ .18f);
        var bed=garden.beds[selectedIndex];
        float scale=Mathf.Abs(bed.root.lossyScale.x);
        Vector2 center=GardenNavigation.Ground(bed.root.position+new Vector3(0,.25f*scale,0));
        Vector2 half=new Vector2(1.21f,1.15f)*scale;
        Vector2[] corners={center+new Vector2(-half.x,-half.y),center+new Vector2(half.x,-half.y),center+half,center+new Vector2(-half.x,half.y)};
        for(int i=0;i<4;i++){Vector3 p=GardenNavigation.World(corners[i]);outline.SetPosition(i,p);ink.SetPosition(i,p);}
        var group=bed.root.GetComponent<UnityEngine.Rendering.SortingGroup>();outline.sortingOrder=(group?group.sortingOrder:bed.soil.sortingOrder)+5;ink.sortingOrder=outline.sortingOrder-1;
        var cream=new Color(1,.93f,.69f,reveal*.9f);outline.startColor=outline.endColor=cream;
        var brown=new Color(.42f,.27f,.14f,reveal*.85f);ink.startColor=ink.endColor=brown;
    }
}
