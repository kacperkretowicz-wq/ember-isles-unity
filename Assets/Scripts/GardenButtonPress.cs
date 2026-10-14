using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pointer feedback is local to the button; it does not resize its layout slot.
public class GardenButtonPress : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
{
    Vector3 restingScale;bool pressed;Button button;
    void Awake(){restingScale=transform.localScale;button=GetComponent<Button>();}
    public void OnPointerDown(PointerEventData eventData){if(eventData.button==PointerEventData.InputButton.Left&&button&&button.IsInteractable())pressed=true;}
    public void OnPointerUp(PointerEventData eventData){pressed=false;}
    public void OnPointerExit(PointerEventData eventData){pressed=false;}
    void Update(){if(!button||!button.IsInteractable())pressed=false;transform.localScale=Vector3.MoveTowards(transform.localScale,restingScale*(pressed?.96f:1),Time.unscaledDeltaTime*.85f);}
    void OnDisable(){pressed=false;transform.localScale=restingScale;}
}
