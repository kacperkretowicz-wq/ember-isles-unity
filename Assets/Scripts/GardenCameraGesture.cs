using UnityEngine;
using UnityEngine.EventSystems;

// Source contract: tap selects, drag pans, pinch zooms. There is no player character.
[DefaultExecutionOrder(-50)]
public class GardenCameraGesture : MonoBehaviour
{
    public Camera view;
    public float worldScale=1;
    public GardenPlotBoundary parcel;
    public bool SuppressWorldTap {get;private set;}
    public float ZoomFactor {get;private set;}=1;
    Vector2 start,last;Vector3 home;bool dragging,blocked;float aspect,safeOffset;int gardenBedCount=6;
    void Awake(){view=GetComponent<Camera>();home=transform.position;Fit();}
    public float SizeForZoom(float zoom,float viewAspect){float fitAspect=parcel?Mathf.Min(viewAspect,1080f/2340):viewAspect;float requested=5.9f*Mathf.Max(.01f,worldScale)/Mathf.Max(.1f,fitAspect)/zoom;return parcel&&zoom>=.45f?parcel.LimitSize(requested,viewAspect):requested;}
    void Fit(){aspect=view.aspect;view.orthographicSize=SizeForZoom(ZoomFactor,aspect);
        float next=(Screen.height-Screen.safeArea.yMax)*2*view.orthographicSize/Mathf.Max(1,Screen.height);
        transform.position+=Vector3.up*(next-safeOffset);safeOffset=next;Clamp();
    }
    bool OverUi(int finger=-1)=>EventSystem.current&&EventSystem.current.IsPointerOverGameObject(finger);
    void Update()
    {
        if(!Mathf.Approximately(aspect,view.aspect))Fit();
        if(Input.touchCount>1){var a=Input.GetTouch(0);var b=Input.GetTouch(1);if(!OverUi(a.fingerId)&&!OverUi(b.fingerId)){float previous=Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition);float current=Vector2.Distance(a.position,b.position);if(previous>1)Zoom(current/previous,(a.position+b.position)*.5f);}SuppressWorldTap=true;dragging=true;return;}
        if(Input.GetMouseButtonDown(0)){start=last=Input.mousePosition;blocked=OverUi(Input.touchCount>0?Input.GetTouch(0).fingerId:-1);dragging=false;SuppressWorldTap=false;}
        if(Input.GetMouseButton(0)&&!blocked){Vector2 point=Input.mousePosition;if(Vector2.Distance(point,start)>12)dragging=true;if(dragging){Pan(point-last);SuppressWorldTap=true;}last=point;}
        if(Input.GetMouseButtonUp(0))SuppressWorldTap=dragging||blocked;
        if(!OverUi()&&Mathf.Abs(Input.mouseScrollDelta.y)>.01f)Zoom(Mathf.Exp(Input.mouseScrollDelta.y*.1f),Input.mousePosition);
    }
    public void Pan(Vector2 screenDelta){float unit=2*view.orthographicSize/Mathf.Max(1,Screen.height);transform.position-=new Vector3(screenDelta.x*unit,screenDelta.y*unit,0);Clamp();}
    public void Zoom(float ratio,Vector2 screenPivot){if(!float.IsFinite(ratio)||ratio<=0)return;Vector3 before=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));ZoomFactor=Mathf.Clamp(ZoomFactor*ratio,.85f,1.8f);Fit();Vector3 after=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));transform.position+=before-after;Clamp();}
    void Clamp(){if(parcel&&ZoomFactor>=.45f){view.orthographicSize=parcel.LimitSize(view.orthographicSize,view.aspect);transform.position=parcel.ClampCenter(transform.position,view.orthographicSize,view.aspect);return;}Vector3 p=transform.position;p.x=Mathf.Clamp(p.x,home.x-4*worldScale,home.x+4*worldScale);p.y=Mathf.Clamp(p.y,home.y-3*worldScale,home.y+3*worldScale);transform.position=p;}
    public void FitGarden(int bedCount){gardenBedCount=bedCount;ResetView();}
    public void ResetView(){ZoomFactor=gardenBedCount>6?.85f:1;transform.position=home;safeOffset=0;Fit();}
}
