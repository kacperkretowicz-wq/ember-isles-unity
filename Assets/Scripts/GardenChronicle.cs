using UnityEngine;

public class GardenChronicle : MonoBehaviour
{
    public NativeGarden garden;
    public GameObject decorations,backdrop;
    public CanvasGroup reveal;float opening;
    public UnityEngine.UI.Text taskStatus;
    public UnityEngine.UI.Button focusButton;
    public bool IsHalina {get;private set;}
    public void Apply(int tab)
    {
        IsHalina=tab==4;decorations.SetActive(IsHalina);focusButton.gameObject.SetActive(IsHalina);
        garden.sheetPortrait.enabled=IsHalina;
        var text= garden.dialogue;var rect=text.rectTransform;
        if(IsHalina){
            rect.anchoredPosition=new Vector2(80,60);rect.sizeDelta=new Vector2(250,162);text.fontSize=23;text.alignment=TextAnchor.MiddleCenter;
            text.text=garden.state.halinaRoseWatered?"Dziękuję, sąsiadzie!\nRóże już się napiły.\nOgród ma dziś dobre ręce.":"Dzień dobry, sąsiadzie!\nOgród kwitnie w oczach.\nCzy możesz podlać róże?";
            taskStatus.text=garden.state.halinaRoseWatered?"Róże podlane  ·  1/1":"Podlej róże  ·  0/1";
            taskStatus.color=garden.state.halinaRoseWatered?new Color(.29f,.43f,.20f):new Color(.28f,.17f,.09f);
            focusButton.GetComponentInChildren<UnityEngine.UI.Text>().text=garden.state.halinaRoseWatered?"Zajrzyj do róż":"Przejdź do róż";
        }
        else{rect.anchoredPosition=new Vector2(0,5);rect.sizeDelta=new Vector2(420,350);text.fontSize=24;}
    }
    public void FocusRoses(){for(int i=0;i<garden.beds.Length;i++)if(garden.beds[i].rule.id=="rose"){garden.SelectBed(i);break;}garden.CloseSheet();}
    void OnEnable(){if(backdrop)backdrop.SetActive(true);opening=0;if(reveal)reveal.alpha=0;transform.localScale=Vector3.one*.97f;}
    void Update(){opening=Mathf.MoveTowards(opening,1,Time.unscaledDeltaTime/.16f);float ease=1-(1-opening)*(1-opening);if(reveal)reveal.alpha=ease;transform.localScale=Vector3.one*Mathf.Lerp(.97f,1,ease);}
    void OnDisable(){if(backdrop)backdrop.SetActive(false);if(reveal)reveal.alpha=1;transform.localScale=Vector3.one;}
}
