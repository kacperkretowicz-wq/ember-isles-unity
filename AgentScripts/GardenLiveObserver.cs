using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Explicit bounded observation only. No scene changes, gameplay actions, saves or screenshots.
// Run through Pipeline run_script, entry GardenLiveObserver.Start, args [absoluteDirectory,seconds].
public static class GardenLiveObserver
{
    [Serializable] public sealed class Resident {
        public string name,clip; public int state; public float progress,speed;
        public bool enabled,transition; public Vector3 position;
        public string[] parts; public Vector3[] localPositions,localAngles;
    }
    [Serializable] public sealed class ButtonState { public string name; public bool interactable; public Rect screenBounds; }
    [Serializable] public sealed class CozyActor {public string name;public Vector3 ground,visualPosition,visualScale;public float hop,shadow;public bool walking;public int landings,reachedStops;}
    [Serializable] public sealed class Frame {
        public string utc,scene,status,validationProfile; public int sample,frame,width,height,bedCount,visibleSprites;
        public bool playing,paused,compiling,working; public float timeScale;
        public int wisdom,coins,activeRewards; public Resident[] residents; public ButtonState[] buttons;
        public string[] messages;public CozyActor[] cozyActors;
    }
    static double deadline,next;
    static string directory;
    static int samples;
    static bool active;
    static readonly Queue<string> messages=new Queue<string>();
    static readonly Vector3[] corners=new Vector3[4];
    public static string Start(string outputDirectory,int seconds)
    {
        if(active)throw new InvalidOperationException("Observer is already running.");
        if(!Path.IsPathRooted(outputDirectory)||seconds<1||seconds>300)throw new ArgumentException("Use an absolute output directory and 1..300 seconds.");
        directory=Path.GetFullPath(outputDirectory);
        string assets=Path.GetFullPath(Application.dataPath)+Path.DirectorySeparatorChar;
        string profile=Path.GetFullPath(Application.persistentDataPath)+Path.DirectorySeparatorChar;
        if((directory+Path.DirectorySeparatorChar).StartsWith(assets,StringComparison.OrdinalIgnoreCase)||(directory+Path.DirectorySeparatorChar).StartsWith(profile,StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Observation files must stay outside Assets and the player profile.");
        Directory.CreateDirectory(directory);
        samples=0;messages.Clear();next=0;deadline=EditorApplication.timeSinceStartup+seconds;active=true;
        File.WriteAllText(Path.Combine(directory,"samples.jsonl"),"");
        EditorApplication.update+=Tick;
        AssemblyReloadEvents.beforeAssemblyReload+=Stop;
        EditorApplication.quitting+=Stop;
        Application.logMessageReceived+=Log;
        Tick();
        return "Observer running at up to four samples/second for "+seconds+" seconds: "+directory;
    }
    static void Log(string message,string stack,LogType type)
    {
        if(type!=LogType.Error&&type!=LogType.Exception&&type!=LogType.Assert&&type!=LogType.Warning)return;
        messages.Enqueue(type+": "+(message.Length>500?message.Substring(0,500):message));
        while(messages.Count>32)messages.Dequeue();
    }
    static void Tick()
    {
        double now=EditorApplication.timeSinceStartup;
        if(now>=deadline){Stop();return;}
        if(now<next)return;next=now+.25;
        try{Write("running");}catch(Exception e){messages.Enqueue("Observer: "+e.Message);Stop();}
    }
    static void Write(string status)
    {
        var scene=SceneManager.GetActiveScene();
        var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();
        var residents=UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)
            .Where(a=>a.gameObject.scene==scene&&a.GetComponentInChildren<SpriteRenderer>(true))
            .Select(a=>{
                bool ready=a.isActiveAndEnabled&&a.runtimeAnimatorController&&a.layerCount>0;
                var state=ready?a.GetCurrentAnimatorStateInfo(0):default(AnimatorStateInfo);
                var clips=ready?a.GetCurrentAnimatorClipInfo(0):Array.Empty<AnimatorClipInfo>();
                var parts=a.GetComponentsInChildren<SpriteRenderer>(true);
                return new Resident{name=a.name,enabled=ready,position=a.transform.position,state=state.fullPathHash,
                    progress=state.normalizedTime,speed=a.speed,transition=ready&&a.IsInTransition(0),
                    clip=clips.Length>0&&clips[0].clip?clips[0].clip.name:"",parts=parts.Select(p=>p.name).ToArray(),
                    localPositions=parts.Select(p=>p.transform.localPosition).ToArray(),localAngles=parts.Select(p=>p.transform.localEulerAngles).ToArray()};
            }).ToArray();
        var buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude)
            .Where(b=>b.gameObject.scene==scene).Select(b=>{
                var canvas=b.GetComponentInParent<Canvas>();var camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
                ((RectTransform)b.transform).GetWorldCorners(corners);
                Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;
                foreach(var c in corners){var p=RectTransformUtility.WorldToScreenPoint(camera,c);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
                return new ButtonState{name=b.name,interactable=b.IsInteractable(),screenBounds=new Rect(min,max-min)};
            }).ToArray();
        var frame=new Frame{utc=DateTime.UtcNow.ToString("o"),scene=scene.path,status=status,sample=++samples,frame=Time.frameCount,
            width=Screen.width,height=Screen.height,playing=EditorApplication.isPlaying,paused=EditorApplication.isPaused,
            compiling=EditorApplication.isCompiling,timeScale=Time.timeScale,
            validationProfile=SessionState.GetString(GardenSaveRepository.ValidationSavePathKey,""),
            bedCount=garden?garden.beds.Length:0,working=garden&&garden.IsWorking,activeRewards=garden?garden.ActiveRewardFlights:0,
            wisdom=garden&&garden.state!=null?garden.TotalWisdomPoints:0,coins=garden&&garden.state!=null?garden.state.coins:0,
            visibleSprites=UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude).Count(s=>s.enabled&&s.isVisible),
            residents=residents,buttons=buttons,messages=messages.ToArray(),cozyActors=UnityEngine.Object.FindObjectsByType<CozyProceduralAnimator>(FindObjectsInactive.Include).Select(a=>new CozyActor{name=a.name,ground=a.transform.position,visualPosition=a.visuals?a.visuals.localPosition:Vector3.zero,visualScale=a.visuals?a.visuals.localScale:Vector3.one,hop=a.HopOffset,shadow=a.ShadowScale,walking=a.IsWalking,landings=a.Landings,reachedStops=a.GetComponent<CozyPlayerRoutine>()?a.GetComponent<CozyPlayerRoutine>().ReachedStops:0}).ToArray()};
        // Pipeline compiles this helper dynamically; Unity's native serializer omits
        // nested record arrays from that assembly. The existing Newtonsoft package
        // preserves them; Vector3/Rect need field-only converters to avoid recursion.
        var settings=new Newtonsoft.Json.JsonSerializerSettings();
        settings.Converters.Add(new GeometryConverter());
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(frame,settings);
        File.AppendAllText(Path.Combine(directory,"samples.jsonl"),json+Environment.NewLine);
        File.WriteAllText(Path.Combine(directory,"latest.json"),json);
    }
    sealed class GeometryConverter : Newtonsoft.Json.JsonConverter
    {
        public override bool CanConvert(Type type)=>type==typeof(Vector3)||type==typeof(Rect);
        public override bool CanRead=>false;
        public override object ReadJson(Newtonsoft.Json.JsonReader reader,Type type,object existing,Newtonsoft.Json.JsonSerializer serializer)=>throw new NotSupportedException();
        public override void WriteJson(Newtonsoft.Json.JsonWriter writer,object value,Newtonsoft.Json.JsonSerializer serializer)
        {
            writer.WriteStartObject();
            if(value is Vector3){var v=(Vector3)value;Property(writer,"x",v.x);Property(writer,"y",v.y);Property(writer,"z",v.z);}
            else{var r=(Rect)value;Property(writer,"x",r.x);Property(writer,"y",r.y);Property(writer,"width",r.width);Property(writer,"height",r.height);}
            writer.WriteEndObject();
        }
        static void Property(Newtonsoft.Json.JsonWriter writer,string name,float value){writer.WritePropertyName(name);writer.WriteValue(value);}
    }
    public static void Stop()
    {
        if(!active)return;
        active=false;EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Stop;
        EditorApplication.quitting-=Stop;Application.logMessageReceived-=Log;
        try{Write("stopped");}catch(Exception e){File.WriteAllText(Path.Combine(directory,"observer-error.txt"),e.ToString());}
    }
}
