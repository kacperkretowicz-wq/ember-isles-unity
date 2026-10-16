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
    Vector3 home;float aspect;int gardenBedCount=6;
    readonly GardenGestureState gesture=new GardenGestureState();
    readonly System.Collections.Generic.List<RaycastResult> uiHits=new();
    NativeGarden garden; GardenSelection selection;
    int pointer=int.MinValue, screenWidth, screenHeight;
    bool untilRelease;
    public bool WorldTapThisFrame {get;private set;}
    public Vector2 PointerPosition {get;private set;}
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
    bool OverUi(Vector2 point)
    {
        if(garden&&garden.sheet&&garden.sheet.activeInHierarchy)return true;
        if(!EventSystem.current)return false;
        uiHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},uiHits);
        return uiHits.Exists(hit=>hit.module is UnityEngine.UI.GraphicRaycaster);
    }
    void ResolveGarden()
    {
        if(garden)return;
        garden=FindAnyObjectByType<NativeGarden>();
        if(garden)selection=garden.GetComponent<GardenSelection>();
    }
    public void CancelGesture()
    {
        gesture.Cancel();selection?.CancelStroke();untilRelease=true;pointer=int.MinValue;
        WorldTapThisFrame=false;SuppressWorldTap=true;
    }
    void OnDisable()=>CancelGesture();
    void OnApplicationFocus(bool focused){if(!focused)CancelGesture();}
    void OnApplicationPause(bool paused){if(paused)CancelGesture();}
    void Update()
    {
        ResolveGarden();WorldTapThisFrame=false;SuppressWorldTap=true;
        if(screenWidth!=Screen.width||screenHeight!=Screen.height||previousSafe!=Screen.safeArea)
        {
            if(screenWidth!=0)CancelGesture();
            screenWidth=Screen.width;screenHeight=Screen.height;
        }
        if(!Mathf.Approximately(aspect,view.aspect)||previousSafe!=Screen.safeArea)Fit();
        if(Input.touchCount>1)
        {
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);
            Pinch(a.position,b.position,a.deltaPosition,b.deltaPosition);
            return;
        }
        bool down,held,up,cancelled=false;int id=-1;Vector2 point=Input.mousePosition;
        if(Input.touchCount==1)
        {
            var touch=Input.GetTouch(0);id=touch.fingerId;point=touch.position;
            down=touch.phase==TouchPhase.Began;up=touch.phase==TouchPhase.Ended;
            cancelled=touch.phase==TouchPhase.Canceled;held=!up&&!cancelled;
        }
        else {down=Input.GetMouseButtonDown(0);held=Input.GetMouseButton(0);up=Input.GetMouseButtonUp(0);}
        PointerPosition=point;
        if(!down&&!held&&!up&&pointer!=int.MinValue){CancelGesture();return;}
        if(cancelled){CancelGesture();return;}
        if(untilRelease)
        {
            if(Input.touchCount==0&&!Input.GetMouseButton(0)){untilRelease=false;pointer=int.MinValue;}
            return;
        }
        if(down){pointer=id;gesture.Begin(point,Time.unscaledTime,Screen.dpi,OverUi(point));}
        if((held||up)&&pointer==id)
        {
            var before=gesture.Current;
            gesture.Move(point,Time.unscaledTime,OverUi(point));
            if(gesture.Current==GardenGestureState.Phase.Selecting)
            {
                if(before!=GardenGestureState.Phase.Selecting)selection?.BeginStroke();
                selection?.Stroke(gesture.Last-gesture.Delta,point);
            }
            else if(gesture.Current==GardenGestureState.Phase.Pan)Pan(gesture.Delta);
            else if(gesture.Current==GardenGestureState.Phase.Cancelled)selection?.CancelStroke();
            if(up)
            {
                bool selecting=gesture.Current==GardenGestureState.Phase.Selecting;
                gesture.End(point,Time.unscaledTime,OverUi(point));
                if(selecting)selection?.FinishStroke();
                WorldTapThisFrame=gesture.Tap;SuppressWorldTap=!WorldTapThisFrame;pointer=int.MinValue;
            }
        }
        if(Input.touchCount==0&&!OverUi(point)&&Mathf.Abs(Input.mouseScrollDelta.y)>.01f)
            Zoom(Mathf.Exp(Input.mouseScrollDelta.y*.1f),point);
    }
    public void Pinch(Vector2 first,Vector2 second,Vector2 firstDelta,Vector2 secondDelta)
    {
        ResolveGarden();CancelGesture();
        if(OverUi(first)||OverUi(second))return;
        float previous=Vector2.Distance(first-firstDelta,second-secondDelta);
        if(previous>1)Zoom(Vector2.Distance(first,second)/previous,(first+second)*.5f);
    }
    public void Pan(Vector2 screenDelta){float unit=2*view.orthographicSize/Mathf.Max(1,Screen.height);transform.position-=new Vector3(screenDelta.x*unit,screenDelta.y*unit,0);Clamp();}
    public void Zoom(float ratio,Vector2 screenPivot){if(!float.IsFinite(ratio)||ratio<=0)return;Vector3 before=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));ZoomFactor=Mathf.Clamp(ZoomFactor*ratio,.85f,1.8f);Fit();Vector3 after=view.ScreenToWorldPoint(new Vector3(screenPivot.x,screenPivot.y,20));transform.position+=before-after;Clamp();}
    void Clamp(){Vector3 p=transform.position;p.x=Mathf.Clamp(p.x,home.x-4*worldScale,home.x+4*worldScale);p.y=Mathf.Clamp(p.y,home.y-3*worldScale,home.y+3*worldScale);transform.position=p;}
    public void FitGarden(int bedCount){gardenBedCount=bedCount;ResetView();}
    public void ResetView(){ZoomFactor=gardenBedCount>6?.85f:1;transform.position=home;Fit();}
}
