using System.Collections.Generic;
using UnityEngine;

// A real navigation-driven introductory stroll. The game domain retains all
// resources, progress and actions; this routine grants nothing and saves nothing.
public sealed class CozyPlayerRoutine : MonoBehaviour
{
    public NativeGarden garden;
    public float walkSpeed=.55f;
    public bool strolling=true;
    public int ReachedStops{get;private set;}
    public bool Walking{get;private set;}
    GardenNavigation navigation;
    List<Vector3> path;
    int waypoint,nextBed;
    float pause=2;
    void Start(){if(!garden)garden=FindAnyObjectByType<NativeGarden>();navigation=garden?garden.GetComponent<GardenNavigation>():null;}
    void Update()
    {
        if(!strolling||!garden||!navigation||garden.IsWorking){Walking=false;return;}
        if(path==null){pause-=Time.deltaTime;if(pause>0)return;ChooseStop();}
        if(path==null||path.Count==0){Walking=false;pause=2;return;}
        Walking=true;transform.position=Vector3.MoveTowards(transform.position,path[waypoint],walkSpeed*Time.deltaTime);
        if(Vector3.SqrMagnitude(transform.position-path[waypoint])<.00001f){waypoint++;if(waypoint>=path.Count){path=null;Walking=false;ReachedStops++;pause=3.6f;}}
    }
    void ChooseStop()
    {
        var bed=garden.beds[nextBed%garden.beds.Length];nextBed+=2;
        Vector2 center=GardenNavigation.Ground(bed.root.position+(Vector3)navigation.groundCenterOffset);
        Vector3 target=GardenNavigation.World(center+new Vector2(0,-navigation.bedHalfSize.y-navigation.footClearance-.3f));
        path=navigation.IsWalkable(target)?navigation.FindPath(transform.position,target):null;waypoint=0;
        if(path==null)pause=2;
    }
    void OnDisable(){Walking=false;path=null;}
}
