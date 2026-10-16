using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation only. All signals share four reserved, reusable 2D voices.</summary>
[DisallowMultipleComponent]
public sealed class GardenAudioFeedback : MonoBehaviour
{
    public NativeGarden garden;
    public AudioClip plantClip, waterClip, harvestClip, unlockClip;
    public AudioClip overwaterClip, openClip, closeClip, tapClip;
    public AudioSource[] voices;
    public Text soundLabel;
    [Range(0,1)] public float volume=.5f;
    public bool SoundEnabled { get; private set; }=true;
    public float EffectsVolume {get;private set;}=1;
    public float InterfaceVolume {get;private set;}=1;
    public int PlayedEffects {get;private set;}
    public int SkippedEffects {get;private set;}
    public string LastEffect {get;private set;}
    public const int VoiceLimit=4;
    public const float Cooldown=.045f;
    public static string SoundPreferenceKey {
        get {
#if UNITY_EDITOR
            if(!string.IsNullOrEmpty(UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,"")))
                return "MojOgrodek.Validation.AudioEnabled";
#endif
            return "MojOgrodek.AudioEnabled";
        }
    }
    NativeGarden subscribed;
    string preferenceKey;
    public string PreferenceKey=>preferenceKey??=SoundPreferenceKey;
    readonly Dictionary<string,float> next=new Dictionary<string,float>();
    readonly Dictionary<AudioSource,float> reserved=new Dictionary<AudioSource,float>();
    readonly Dictionary<AudioSource,float> gains=new Dictionary<AudioSource,float>();
    readonly HashSet<AudioSource> interfaceVoices=new HashSet<AudioSource>();
    bool sheetWasOpen;

    public int ActiveVoiceCount {
        get {int count=0;foreach(var pair in reserved)if(pair.Key&&(pair.Value>Time.unscaledTime||pair.Key.isPlaying))count++;return count;}
    }
    void Awake() {
        if(!overwaterClip)overwaterClip=Resources.Load<AudioClip>("GardenAudio/overwater");
        if(!openClip)openClip=Resources.Load<AudioClip>("GardenAudio/open");
        if(!closeClip)closeClip=Resources.Load<AudioClip>("GardenAudio/close");
        if(!tapClip)tapClip=Resources.Load<AudioClip>("GardenAudio/tap");
        preferenceKey=SoundPreferenceKey;SoundEnabled=PlayerPrefs.GetInt(PreferenceKey,1)!=0;
        EffectsVolume=Clamp(PlayerPrefs.GetFloat(PreferenceKey+".Effects",1));
        InterfaceVolume=Clamp(PlayerPrefs.GetFloat(PreferenceKey+".Interface",1));RefreshLabel();
    }
    void OnEnable(){Subscribe();RefreshLabel();}
    void Start(){Subscribe();if(soundLabel){var ui=gameObject.AddComponent<GardenAudioSettings>();ui.Configure(this);}}
    void Subscribe(){
        if(garden==subscribed)return;Unsubscribe();subscribed=garden;
        if(!subscribed)return;
        subscribed.Planted+=Planted;subscribed.ActionCommitted+=Committed;subscribed.ProgressionChanged+=Progressed;
        sheetWasOpen=garden.sheet&&garden.sheet.activeSelf;
    }
    void Unsubscribe(){if(subscribed){subscribed.Planted-=Planted;subscribed.ActionCommitted-=Committed;subscribed.ProgressionChanged-=Progressed;}subscribed=null;}
    void OnDisable(){Unsubscribe();StopVoices();}
    void LateUpdate(){
        Subscribe();if(!garden||!garden.sheet)return;
        bool open=garden.sheet.activeSelf;
        if(open!=sheetWasOpen)TryPlay(open?"open":"close");

        sheetWasOpen=open;
    }
    public void ToggleSound()=>SetSoundEnabled(!SoundEnabled);
    public void SetSoundEnabled(bool enabled){SoundEnabled=enabled;PlayerPrefs.SetInt(PreferenceKey,enabled?1:0);PlayerPrefs.Save();if(!enabled)StopVoices();RefreshLabel();}
    public void SetEffectsVolume(float value){EffectsVolume=Clamp(value);PlayerPrefs.SetFloat(PreferenceKey+".Effects",EffectsVolume);PlayerPrefs.Save();RefreshVolumes();}
    public void SetInterfaceVolume(float value){InterfaceVolume=Clamp(value);PlayerPrefs.SetFloat(PreferenceKey+".Interface",InterfaceVolume);PlayerPrefs.Save();RefreshVolumes();}
    static float Clamp(float v)=>float.IsFinite(v)?Mathf.Clamp01(v):0;
    void RefreshLabel(){if(soundLabel)soundLabel.text="Dźwięk: "+(SoundEnabled?"wł.":"wył.");}
    void StopVoices(){if(voices!=null)foreach(var voice in voices)if(voice)voice.Stop();reserved.Clear();gains.Clear();interfaceVoices.Clear();}
    void RefreshVolumes(){foreach(var pair in gains)if(pair.Key){float v=Clamp(volume)*pair.Value*(interfaceVoices.Contains(pair.Key)?InterfaceVolume:EffectsVolume);pair.Key.volume=v;if(v<=0){pair.Key.Stop();reserved[pair.Key]=0;}}}
    void Planted(int bed)=>TryPlay("plant");
    void Committed(GardenActionResult result){
        if(!result.committed||result.duplicate)return;
        if(result.reason=="harvest")TryPlay("harvest");
        else if(result.reason=="water"){
            bool flooded=garden.state?.plants!=null&&result.bed>=0&&result.bed<garden.state.plants.Length&&GardenCultivationRules.IsFlooded(garden.state.plants[result.bed].moisture);
            TryPlay(flooded?"overwater":"water");
        }
    }
    void Progressed(GardenProgressionChange change){if(change!=null&&change.Changed)TryPlay("unlock");}
    public bool TryPlay(string kind){
        AudioClip clip;float gain;bool ui=false;
        switch(kind){
            case "plant":clip=plantClip;gain=.36f;break;
            case "water":clip=waterClip;gain=.55f;break;
            case "harvest":clip=harvestClip;gain=.4f;break;
            case "unlock":clip=unlockClip;gain=.4f;break;
            case "overwater":clip=overwaterClip;gain=.28f;break;
            case "open":clip=openClip;gain=.28f;ui=true;break;
            case "close":clip=closeClip;gain=.25f;ui=true;break;
            case "tap":clip=tapClip;gain=.2f;ui=true;break;
            default:SkippedEffects++;return false;
        }
        float now=Time.unscaledTime,v=Clamp(volume)*gain*(ui?InterfaceVolume:EffectsVolume);
        if(!SoundEnabled||!isActiveAndEnabled||!clip||v<=0||voices==null||(next.TryGetValue(kind,out float due)&&now<due)||ActiveVoiceCount>=VoiceLimit){SkippedEffects++;return false;}
        AudioSource selected=null;
        for(int i=0;i<Mathf.Min(VoiceLimit,voices.Length);i++){
            var voice=voices[i];
            if(voice&&voice.isActiveAndEnabled&&!voice.mute&&!voice.isPlaying&&(!reserved.TryGetValue(voice,out float until)||until<=now)){selected=voice;break;}
        }
        if(!selected){SkippedEffects++;return false;}
        // Reservation also bounds headless/no-device playback where isPlaying may be false.
        next[kind]=now+Cooldown;reserved[selected]=now+clip.length;gains[selected]=gain;
        if(ui)interfaceVoices.Add(selected);else interfaceVoices.Remove(selected);
        selected.clip=clip;selected.loop=false;selected.playOnAwake=false;selected.spatialBlend=0;selected.pitch=1;selected.volume=v;
        selected.Play();PlayedEffects++;LastEffect=kind;return true;
    }
}
