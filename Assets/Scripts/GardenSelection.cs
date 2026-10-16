using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class GardenSelection : MonoBehaviour
{
    public LineRenderer outline,ink;
    public int selectedIndex;
    NativeGarden garden;float reveal;
    readonly SortedSet<int> targets=new();
    readonly SortedSet<int> beforeStroke=new();
    readonly List<LineRenderer> marks=new();
    bool stroking;
    Button allButton;
    public int Count=>targets.Count;
    public int[] Targets {get {var result=new int[targets.Count];targets.CopyTo(result);return result;}}
    public bool IsGroup=>targets.Count>0;
    public bool Add(int index)
    {
        if(!garden||garden.beds==null||index<0||index>=garden.beds.Length)return false;
        return targets.Add(index);
    }
    public void Clear(){targets.Clear();stroking=false;garden?.RefreshSelectionUi();}
    public void SelectAll()
    {
        if(IsGroup){Clear();return;}
        for(int i=0;i<garden.beds.Length;i++)Add(i);
    }
    public void BeginStroke()
    {
        beforeStroke.Clear();beforeStroke.UnionWith(targets);targets.Clear();stroking=true;garden?.RefreshSelectionUi();
    }
    public void FinishStroke(){stroking=false;beforeStroke.Clear();garden?.RefreshSelectionUi();}
    public void CancelStroke()
    {
        if(!stroking)return;
        targets.Clear();targets.UnionWith(beforeStroke);beforeStroke.Clear();stroking=false;garden?.RefreshSelectionUi();
    }
    public void Stroke(Vector2 from,Vector2 to)
    {
        if(!stroking||!garden||!garden.gardenCamera)return;
        var camera=garden.gardenCamera;
        Vector2 a=camera.ScreenToWorldPoint(from),b=camera.ScreenToWorldPoint(to);
        // Segment intersection catches every bed even between widely spaced input samples.
        var hits=Physics2D.OverlapPointAll(a);
        foreach(var hit in hits)AddHit(hit.transform);
        if((b-a).sqrMagnitude>0)
            foreach(var hit in Physics2D.LinecastAll(a,b))if(hit.collider)AddHit(hit.collider.transform);
        foreach(var hit in Physics2D.OverlapPointAll(b))AddHit(hit.transform);
    }
    void AddHit(Transform hit)
    {
        for(int i=0;i<garden.beds.Length;i++)
            if(garden.beds[i].root&&hit.IsChildOf(garden.beds[i].root))Add(i);
    }
    void Start()
    {
        // Existing 66 dp selection card doubles as a large alternative to holding/swiping.
        if(!garden||!garden.bedLabel)return;
        var card=garden.bedLabel.transform.parent as RectTransform;
        if(!card)return;
        allButton=card.GetComponent<Button>();
        if(!allButton)allButton=card.gameObject.AddComponent<Button>();
        var image=card.GetComponent<Image>();
        if(image){image.raycastTarget=true;allButton.targetGraphic=image;}
        else {image=card.gameObject.AddComponent<Image>();image.color=Color.clear;allButton.targetGraphic=image;}
        allButton.onClick.AddListener(SelectAll);
    }
    void OnDestroy(){if(allButton)allButton.onClick.RemoveListener(SelectAll);}
    void DrawGroup()
    {
        if(!garden||!outline)return;
        while(marks.Count<targets.Count)
        {
            var mark=Instantiate(outline,transform);mark.name="Zaznaczenie grupowe";
            marks.Add(mark);
        }
        int n=0;
        foreach(int index in targets)
        {
            var mark=marks[n++];mark.enabled=true;
            if(index>=garden.beds.Length||!garden.beds[index].root){mark.enabled=false;continue;}
            var bed=garden.beds[index];float scale=Mathf.Abs(bed.root.lossyScale.x);
            Vector2 center=GardenNavigation.Ground(bed.root.position+Vector3.up*.25f*scale);
            Vector2 half=new Vector2(1.21f,1.15f)*scale;
            Vector2[] corners={center-half,center+new Vector2(half.x,-half.y),center+half,center+new Vector2(-half.x,half.y)};
            for(int j=0;j<4;j++)mark.SetPosition(j,GardenNavigation.World(corners[j]));
            var group=bed.root.GetComponent<UnityEngine.Rendering.SortingGroup>();
            mark.sortingOrder=(group?group.sortingOrder:bed.soil.sortingOrder)+6;
            mark.startColor=mark.endColor=new Color(1,.93f,.69f,.9f);
        }
        for(;n<marks.Count;n++)marks[n].enabled=false;
        if(garden.sheet&&garden.sheet.activeInHierarchy)return;
        if(garden.bedLabel)garden.bedLabel.text=IsGroup?"Grupa: "+Count+" · Wyczyść":garden.bedLabel.text;
        if(IsGroup)
        {
            garden.actionLabel.text="Podlej lub zbierz zaznaczone rabatki";
            garden.waterButton.GetComponentInChildren<Text>().text="Podlej grupę";
            foreach(var image in garden.waterButton.GetComponentsInChildren<Image>())
                if(image.gameObject!=garden.waterButton.gameObject&&image.sprite&&garden.waterIcon)image.sprite=garden.waterIcon;
            garden.harvestButton.GetComponentInChildren<Text>().text="Zbierz grupę";
            garden.waterButton.interactable=!garden.IsWorking;
            garden.harvestButton.interactable=!garden.IsWorking;
        }
    }
    void Awake(){garden=GetComponent<NativeGarden>();}
    public void Select(int index){Clear();selectedIndex=index;reveal=0;}
    void LateUpdate()
    {
        DrawGroup();
        if(!garden||!outline||!ink||garden.beds==null||garden.beds.Length==0)return;
        outline.enabled=ink.enabled=!IsGroup;
        if(IsGroup)return;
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
