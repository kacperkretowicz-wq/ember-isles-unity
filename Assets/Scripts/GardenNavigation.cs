using System.Collections.Generic;
using UnityEngine;

// Navigation uses the same ground projection as the imported Three.js layout.
// Obstacles describe the ground footprint, not the tall flowers' touch colliders.
public class GardenNavigation : MonoBehaviour
{
    public Vector2 bedHalfSize=new Vector2(1.1f,1.05f);
    public float footClearance=.16f;
    public Vector2 groundCenterOffset=new Vector2(0,.25f);
    NativeGarden Garden => GetComponent<NativeGarden>();
    public static Vector2 Ground(Vector3 world)
    {
        float depth=-world.y/Mathf.Sin(.72f),c=Mathf.Cos(.76f),s=Mathf.Sin(.76f);
        return new Vector2(c*world.x+s*depth,-s*world.x+c*depth);
    }
    public static Vector3 World(Vector2 ground)
    {
        float c=Mathf.Cos(.76f),s=Mathf.Sin(.76f);
        return new Vector3(c*ground.x-s*ground.y,-Mathf.Sin(.72f)*(s*ground.x+c*ground.y),0);
    }
    List<Rect> Obstacles()
    {
        var result=new List<Rect>();if(!Garden||Garden.beds==null)return result;
        var half=bedHalfSize+Vector2.one*footClearance;
        foreach(var bed in Garden.beds){Vector2 center=Ground(bed.root.position+(Vector3)groundCenterOffset);result.Add(new Rect(center-half,half*2));}
        return result;
    }
    static bool InteriorIntersection(Vector2 start,Vector2 end,Rect rectangle)
    {
        // Open rectangle: touching a boundary is allowed; crossing the interior is not.
        float enter=0,exit=1;Vector2 direction=end-start;
        for(int axis=0;axis<2;axis++){
            float p=start[axis],d=direction[axis],min=axis==0?rectangle.xMin:rectangle.yMin,max=axis==0?rectangle.xMax:rectangle.yMax;
            min+=.0001f;max-=.0001f;
            if(Mathf.Abs(d)<.00001f){if(p<=min||p>=max)return false;continue;}
            float first=(min-p)/d,last=(max-p)/d;if(first>last){float temp=first;first=last;last=temp;}
            enter=Mathf.Max(enter,first);exit=Mathf.Min(exit,last);if(enter>=exit)return false;
        }
        return enter<exit;
    }
    static bool Clear(Vector2 from,Vector2 to,List<Rect> obstacles){foreach(var rectangle in obstacles)if(InteriorIntersection(from,to,rectangle))return false;return true;}
    public bool IsClear(Vector3 from,Vector3 to)=>Clear(Ground(from),Ground(to),Obstacles());
    public bool IsWalkable(Vector3 point)=>IsClear(point,point);
    public List<Vector3> FindPath(Vector3 from,Vector3 to)
    {
        var rectangles=Obstacles();var nodes=new List<Vector2>{Ground(from),Ground(to)};
        foreach(var r in rectangles){const float gap=.012f;nodes.Add(new Vector2(r.xMin-gap,r.yMin-gap));nodes.Add(new Vector2(r.xMax+gap,r.yMin-gap));nodes.Add(new Vector2(r.xMax+gap,r.yMax+gap));nodes.Add(new Vector2(r.xMin-gap,r.yMax+gap));}
        int count=nodes.Count;var distance=new float[count];var previous=new int[count];var visited=new bool[count];
        for(int i=0;i<count;i++){distance[i]=float.PositiveInfinity;previous[i]=-1;}distance[0]=0;
        for(int step=0;step<count;step++){
            int current=-1;for(int i=0;i<count;i++)if(!visited[i]&&(current<0||distance[i]<distance[current]))current=i;
            if(current<0||float.IsPositiveInfinity(distance[current]))break;if(current==1)break;visited[current]=true;
            for(int next=0;next<count;next++)if(!visited[next]&&Clear(nodes[current],nodes[next],rectangles)){
                float candidate=distance[current]+Vector3.Distance(World(nodes[current]),World(nodes[next]));
                if(candidate<distance[next]){distance[next]=candidate;previous[next]=current;}
            }
        }
        if(previous[1]<0)return null;
        var path=new List<Vector3>();for(int at=1;at!=0;at=previous[at])path.Add(World(nodes[at]));path.Reverse();return path;
    }
    void OnDrawGizmosSelected(){Gizmos.color=new Color(.85f,.65f,.2f,1);foreach(var r in Obstacles()){Vector3 a=World(new Vector2(r.xMin,r.yMin)),b=World(new Vector2(r.xMax,r.yMin)),c=World(new Vector2(r.xMax,r.yMax)),d=World(new Vector2(r.xMin,r.yMax));Gizmos.DrawLine(a,b);Gizmos.DrawLine(b,c);Gizmos.DrawLine(c,d);Gizmos.DrawLine(d,a);}}
}
