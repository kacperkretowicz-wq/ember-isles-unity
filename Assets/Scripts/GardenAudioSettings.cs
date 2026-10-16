using UnityEngine;
using UnityEngine.UI;

/// <summary>Runtime controls reuse the shop sound row; no scene or garden data mutation.</summary>
public sealed class GardenAudioSettings : MonoBehaviour
{
    GardenAudioFeedback audioFeedback;
    RectTransform row,entry;
    GameObject panel;
    Slider effects,ui;
    Text effectsLabel,uiLabel;
    public Slider EffectsSlider=>effects;
    public Slider InterfaceSlider=>ui;
    public void Configure(GardenAudioFeedback feedback)
    {
        if(audioFeedback||!feedback||!feedback.soundLabel)return;
        audioFeedback=feedback;row=feedback.soundLabel.transform.parent as RectTransform;
        var button=Button(row,"Głośność",()=>{panel.SetActive(true);panel.transform.SetAsLastSibling();Sync();audioFeedback.TryPlay("tap");});
        entry=button.transform as RectTransform;
        panel=new GameObject("Ustawienia dźwięku",typeof(RectTransform),typeof(Image));
        panel.transform.SetParent(row.parent,false);
        var rect=(RectTransform)panel.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        panel.GetComponent<Image>().color=new Color(.97f,.94f,.85f,1);
        var title=Label(rect,"Głośność",24);Position(title.rectTransform,0,150,280,48);
        effects=MakeSlider(rect,"Czynności",35,out effectsLabel,feedback.SetEffectsVolume);
        ui=MakeSlider(rect,"Interfejs",-65,out uiLabel,feedback.SetInterfaceVolume);
        var close=Button(rect,"Gotowe",()=>{panel.SetActive(false);audioFeedback.TryPlay("tap");});Position((RectTransform)close.transform,0,-160,240,64);
        panel.SetActive(false);Sync();
    }
    void LateUpdate(){
        if(!row||!entry)return;
        float width=row.rect.width;
        Position(entry,width*.32f,0,width*.34f,60);
        Position(audioFeedback.soundLabel.rectTransform,-width*.18f,0,width*.58f,56);
        if(panel.activeSelf)Sync();
    }
    void Sync(){effects.SetValueWithoutNotify(audioFeedback.EffectsVolume);ui.SetValueWithoutNotify(audioFeedback.InterfaceVolume);effectsLabel.text="Czynności: "+Mathf.RoundToInt(effects.value*100)+"%";uiLabel.text="Interfejs: "+Mathf.RoundToInt(ui.value*100)+"%";}
    Slider MakeSlider(RectTransform parent,string name,float y,out Text label,UnityEngine.Events.UnityAction<float> changed){
        label=Label(parent,name,20);Position(label.rectTransform,0,y+43,280,40);
        var go=new GameObject(name+" · suwak",typeof(RectTransform),typeof(Image),typeof(Slider));go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;Position(rect,0,y,280,56);go.GetComponent<Image>().color=Color.clear;
        var track=new GameObject("Tor",typeof(RectTransform),typeof(Image));track.transform.SetParent(go.transform,false);var tr=(RectTransform)track.transform;tr.anchorMin=new Vector2(0,.5f);tr.anchorMax=new Vector2(1,.5f);tr.sizeDelta=new Vector2(0,8);track.GetComponent<Image>().color=new Color(.80f,.75f,.62f);track.GetComponent<Image>().raycastTarget=false;
        var area=new GameObject("Pole uchwytu",typeof(RectTransform));area.transform.SetParent(go.transform,false);var ar=(RectTransform)area.transform;ar.anchorMin=new Vector2(0,.5f);ar.anchorMax=new Vector2(1,.5f);ar.sizeDelta=new Vector2(0,48);
        var handle=new GameObject("Uchwyt",typeof(RectTransform),typeof(Image));handle.transform.SetParent(area.transform,false);var h=(RectTransform)handle.transform;h.anchorMin=h.anchorMax=new Vector2(0,.5f);h.sizeDelta=new Vector2(28,0);handle.GetComponent<Image>().color=new Color(.36f,.45f,.29f);
        var slider=go.GetComponent<Slider>();slider.handleRect=h;slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=0;slider.maxValue=1;slider.onValueChanged.AddListener(changed);return slider;
    }
    Button Button(RectTransform parent,string text,UnityEngine.Events.UnityAction action){
        var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
        go.GetComponent<Image>().color=new Color(.86f,.81f,.68f);var b=go.GetComponent<Button>();b.targetGraphic=go.GetComponent<Image>();b.onClick.AddListener(action);
        var label=Label((RectTransform)go.transform,text,18);label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;return b;
    }
    Text Label(RectTransform parent,string text,int size){var go=new GameObject(text,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var t=go.GetComponent<Text>();t.font=audioFeedback.soundLabel.font;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(.36f,.24f,.18f);t.text=text;t.raycastTarget=false;return t;}
    static void Position(RectTransform r,float x,float y,float width,float height){r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,height);}
    void OnDestroy(){if(entry)Destroy(entry.gameObject);if(panel)Destroy(panel);}
}


