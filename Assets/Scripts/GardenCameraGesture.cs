using UnityEngine;
using UnityEngine.EventSystems;

// Source contract: tap selects, drag pans, pinch zooms. There is no player character.
[DefaultExecutionOrder(-50)]
public class GardenCameraGesture : MonoBehaviour
{
    public Camera view;
    public float worldScale=1;
    public bool frameGarden;
    public Vector2 frameMin, frameMax;
    public bool SuppressWorldTap {get;private set;}
    public float ZoomFactor {get;private set;}=1;
    Rect previousSafe;
    Vector2 start,last;Vector3 home;bool dragging,blocked;float aspect;int gardenBedCount=6;
    void Awake(){view=GetComponent<Camera>();home=transform.position;Fit();}
    void Fit(){
        aspect=view.aspect;previousSafe=Screen.safeArea;
        if(!frameGarden){view.orthographicSize=5.9f*Mathf.Max(.01f,worldScale)/Mathf.Max(.1f,aspect)/ZoomFactor;return;}
        Rect safe=Screen.safeArea;float reference=Screen.width/(float)Mathf.Max(1,Screen.height)>.65f?768:540;float scale=Screen.width/reference;
        float bottom=(safe.yMin+200*scale)/Mathf.Max(1,Screen.height);
        float top=(safe.yMax-115*scale)/Mathf.Max(1,Screen.height);
        float usableHeight=Mathf.Max(.15f,top-bottom);
        float usableWidth=Mathf.Max(.15f,(safe.width-24*scale)/Mathf.Max(1,Screen.width));
        Vector2 extent=(frameMax-frameMin)*.5f+Vector2.one*.12f;
        float size=Mathf.Max(extent.x/(Mathf.Max(.1f,aspect)*usableWidth),extent.y/usableHeight);
        Vector3 pan=transform.position-home;
        Vector2 center=(frameMax+frameMin)*.5f;
        home=new Vector3(center.x-(safe.center.x/Mathf.Max(1,Screen.width)-.5f)*2*size*aspect,center.y-((top+bottom)*.5f-.5f)*2*size,home.z);
        transform.position=home+pan;view.orthographicSize=size/ZoomFactor;
    }
    bool OverUi(int finger=-1)=>EventSystem.current&&EventSystem.current.IsPointerOverGameObject(finger);
    void Update()
    {
        if(!Mathf.Approximately(aspect,view.aspect)||previousSafe!=Screen.safeArea)Fit();
        if(Input.touchCount>1){var a=Input.GetTouch(0);var b=Input.GetTouch(1);if(!OverUi(a.fingerId)&&!OverUi(b.fingerId)){float previous=Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition);float current=Vector2.Distance(a.position,b.position);if(previous>1)Zoom(current/previous,(a.position+b.position)*.5f);}SuppressWorldTap=true;dragging=true;return;}
        if(Input.GetMouseButtonDown(0)){start=last=Input.mousePosition;blocked=OverUi(Input.touchCount>0?Input.GetTouch(0).fingerId:-1);dragging=false;SuppressWorldTap=false;}
        if(Input.GetMouseButton(0)&&!blocked){Vector2 point=Input.mousePosition;if(Vector2.Distance(point,start)>12)dragging=true;if(dragging){Pan(point-last);SuppressWorldTap=true;}last=point;}
        if(Input.GetMouseButtonUp(0))SuppressWorldTap=dragging||blocked;
        if(!OverUi()&&Mathf.Abs(Input.mouseScrollDelta.y)>.01f)Zoom(Mathf.Exp(Input.mouseScrollDelta.y*.1f),Input.mousePosition);
    }
    public void Pan(Vector2 screenDelta){float unit=2*view.orthographicSize/Mathf.Max(1,Screen.height);transform.position-=new Vector3(screenDelta.x*unit,screenDelta.y*unit,0);Clamp();}
    public void Zoom(float ratio,Vector2 screenPivot){if(!float.IsFinite(ratio)||ratio<=0)return;Vector3 before=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));ZoomFactor=Mathf.Clamp(ZoomFactor*ratio,.85f,1.8f);Fit();Vector3 after=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));transform.position+=before-after;Clamp();}
    void Clamp(){Vector3 p=transform.position;p.x=Mathf.Clamp(p.x,home.x-4*worldScale,home.x+4*worldScale);p.y=Mathf.Clamp(p.y,home.y-3*worldScale,home.y+3*worldScale);transform.position=p;}
    public void FitGarden(int bedCount){gardenBedCount=bedCount;ResetView();}
    public void ResetView(){ZoomFactor=gardenBedCount>6?.85f:1;transform.position=home;Fit();}
}
