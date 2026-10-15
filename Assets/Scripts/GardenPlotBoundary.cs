using UnityEngine;

// T52 establishes the first parcel only. T21 owns the full map and zoom navigation.
public sealed class GardenPlotBoundary : MonoBehaviour
{
    public int cells = 20;
    public int cameraMarginCells = 2;
    public Vector2 cellAxis = new(.5f, .39f);
    public Vector2 center;
    public Transform house;
    public Vector2Int houseCells = new(4, 4);
    public Vector2Int bedCells = new(2, 2);
    public Vector2Int bedGrid = new(2, 3);
    public Transform[] gates;

    public Vector2 Project(float u, float v) => center + new Vector2((u-v)*cellAxis.x, (u+v)*cellAxis.y);
    public bool Contains(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.x-center.x)/((cells+2*margin)*cellAxis.x) +
        Mathf.Abs(p.y-center.y)/((cells+2*margin)*cellAxis.y) <= 1.00001f;

    // Only the usable world viewport is constrained. The opaque HUD occupies
    // y>.85 and the dock y<.10; counting their hidden corners excluded the fence
    // required by the approved start mockup. Margin remains two ground cells.
    public const float WorldViewportBottom=.10f, WorldViewportTop=.85f;
    public float LimitSize(float requested, float aspect) => Mathf.Min(requested,
        1f / (aspect / ((cells+2*cameraMarginCells)*cellAxis.x) +
              (WorldViewportTop-WorldViewportBottom) / ((cells+2*cameraMarginCells)*cellAxis.y)));

    public Vector3 ClampCenter(Vector3 position, float size, float aspect)
    {
        float xRadius=(cells+2*cameraMarginCells)*cellAxis.x;
        float yRadius=(cells+2*cameraMarginCells)*cellAxis.y;
        float worldHeight=WorldViewportTop-WorldViewportBottom;
        float verticalBias=(WorldViewportBottom+WorldViewportTop-1)*size;
        float room=Mathf.Max(0,1-size*aspect/xRadius-size*worldHeight/yRadius);
        Vector2 delta=(Vector2)position+Vector2.up*verticalBias-center;
        float used=Mathf.Abs(delta.x)/xRadius+Mathf.Abs(delta.y)/yRadius;
        if(used>room && used>0) delta*=room/used;
        return new Vector3(center.x+delta.x,center.y+delta.y-verticalBias,position.z);
    }
}
