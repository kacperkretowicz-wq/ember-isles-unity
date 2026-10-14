using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;

// Explicit single-job pilot through the already-installed Unity generator facade.
public static class GardenUnityAiPilot
{
    const string Root="C:/Users/kretowicz_k/Documents/Codex/2026-10-14/s/work/unity-ai";
    const string Prompt="Animate only the supplied original Basia character from a cozy Polish garden game. Preserve exactly her face, hair, green apron, clothing, proportions, outline and watercolor colors. Locked camera, fixed scale and feet anchored at exactly the same position. A gentle idle loop: natural slow breathing, a subtle blink and a tiny attentive head inclination, then smoothly return to the identical starting pose. Restrained hand-drawn 2D cutout animation. No walking, no extra objects, no scenery, no camera motion, no text, no redesign. The entire character must remain inside the frame with generous margins. Plain background suitable for clean removal.";
    static Type Type(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Unity.AI.Generators.Tools."+name)).First(t=>t!=null);
    static object New(string name)=>Activator.CreateInstance(Type(name),true);
    static void Set(object target,string field,object value)=>target.GetType().GetField(field).SetValue(target,value);
    static async Task<object> Result(Task task){await task;return task.GetType().GetProperty("Result")?.GetValue(task);}
    static void Write(string name,object value){Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,name),JsonConvert.SerializeObject(value,Formatting.Indented));}
    public static string Models(){_=ModelsAsync();return "Reading installed Unity generator models asynchronously.";}
    public static string CleanIcon(){_=CleanIconAsync();return "Background cleanup of the generated icon; max5 quoted credits.";}
    static async Task CleanIconAsync(){try{var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UnityAiCandidates/RadishSeedPacketPilot.png");var check=new Func<string,long,Task>((path,cost)=>{if(cost<0||cost>5)throw new InvalidOperationException("Cleanup cost exceeds cap.");return Task.CompletedTask;});var handle=Type("AssetGenerators").GetMethod("RemoveSpriteBackgroundAsync").Invoke(null,new object[]{texture,check,CancellationToken.None});var asset=await Result((Task)handle.GetType().GetProperty("DownloadTask").GetValue(handle)) as UnityEngine.Object;Write("cleanup.json",new{status=asset?"returned-awaiting-visual-review":"failed",path=asset?AssetDatabase.GetAssetPath(asset):null,messages=handle.GetType().GetProperty("Messages").GetValue(handle),pointCost=handle.GetType().GetProperty("PointCost").GetValue(handle)});}catch(Exception e){Write("cleanup.json",new{status="failed",error=e.ToString()});}}
    public static string Recover(){_=RecoverAsync();return "Checking recovery of interrupted Unity downloads; no new generation.";}
    static async Task RecoverAsync(){try{var api=Type("AssetGenerators");int count=(int)api.GetMethod("GetInterruptedDownloadsCount").Invoke(null,null);Write("recovery.json",new{status="checking",count});if(count==0)return;var handles=(System.Collections.IEnumerable)api.GetMethod("ResumeInterruptedDownloads").Invoke(null,null);foreach(var h in handles){var asset=await Result((Task)h.GetType().GetProperty("DownloadTask").GetValue(h)) as UnityEngine.Object;Write("recovery.json",new{status="completed",count,path=asset?AssetDatabase.GetAssetPath(asset):null});}}catch(Exception e){Write("recovery.json",new{status="failed",error=e.ToString()});}}
    static async Task ModelsAsync(){try{var m=Type("AssetGenerators").GetMethod("GetAvailableModelsAsync");var value=await Result((Task)m.Invoke(null,new object[]{true,CancellationToken.None}));Write("models.json",value);}catch(Exception e){Write("models.json",new{error=e.ToString()});}}
    public static string Generate(string modelId)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Run generation in Edit Mode.");
        _=GenerateAsync(modelId,true);return "Single Basia spritesheet pilot started; hard cap 25 quoted credits.";
    }
    public static string Icon(string modelId){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Use Edit Mode.");_=GenerateAsync(modelId,false);return "Single original radish seed packet icon pilot; max25 quoted credits.";}
    static async Task GenerateAsync(string modelId,bool animation)
    {
        try {
            string prompt=animation?Prompt:"Create one original radish seed packet icon matching the supplied packet's exact shape, warm kraft-paper colors, brown outline and hand-painted cozy garden illustration. Replace only the daisy flower emblem with a small pink-red radish with two green leaves. Keep the same packet framing, clean silhouette, transparent background and generous margins. No words, no numbers, no faces, no extra objects. Output a single packet, not a sheet.";
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(animation?"Assets/ImportedEmber/a5-basia-whole.png":"Assets/ImportedEmber/seed-packet-daisy.png");
            if(!source)throw new InvalidOperationException("Original Basia reference missing.");
            var api=Type("AssetGenerators");var quoteType=api.GetNestedType("QuoteParameters");var quote=Activator.CreateInstance(quoteType);
            Set(quote,"Command",Enum.Parse(Type("GenerationCommands"),animation?"GenerateSpritesheet":"GenerateSprite"));Set(quote,"Prompt",prompt);Set(quote,"ModelId",modelId);
            Set(quote,"ReferenceImageInstanceId",unchecked((long)EntityId.ToULong(source.GetEntityId())));Set(quote,"Loop",true);Set(quote,"Width",512);Set(quote,"Height",512);
            object cost=await Result((Task)api.GetMethod("QuoteAsync").Invoke(null,new object[]{quote,CancellationToken.None}));
            Write("quote.json",new{modelId,cost,prompt});
            if(cost==null||Convert.ToInt64(cost)>25||Convert.ToInt64(cost)<0)throw new InvalidOperationException("Quote missing or above pilot limit; no generation submitted.");
            var settings=New("SpriteSettings");Set(settings,"Loop",true);Set(settings,"RemoveBackground",false);
            var reference=New("ObjectReference");Set(reference,"Image",source);var references=Array.CreateInstance(Type("ObjectReference"),1);references.SetValue(reference,0);Set(settings,"ImageReferences",references);
            var parametersType=Type("GenerationParameters`1").MakeGenericType(settings.GetType());var parameters=Activator.CreateInstance(parametersType,true);
            Set(parameters,"AssetType",typeof(Texture2D));Set(parameters,"Prompt",prompt);Set(parameters,"ModelId",modelId);Set(parameters,"Settings",settings);
            Set(parameters,"SavePath",animation?"Assets/Art/UnityAiCandidates/BasiaIdlePilot.png":"Assets/Art/UnityAiCandidates/RadishSeedPacketPilot.png");
            Set(parameters,"PermissionCheckAsync",new Func<string,long,Task>((path,points)=>{if(points<0||points>25)throw new InvalidOperationException("Resolved job cost exceeds pilot cap.");return Task.CompletedTask;}));
            var generate=api.GetMethod(animation?"GenerateSpritesheetAsync":"GenerateAsync").MakeGenericMethod(settings.GetType());
            var handle=generate.Invoke(null,animation?new object[]{parameters,settings,CancellationToken.None}:new object[]{parameters,CancellationToken.None});
            Write("result.json",new{status="submitted",modelId,quotedCost=cost});
            var asset=await Result((Task)handle.GetType().GetProperty("DownloadTask").GetValue(handle)) as UnityEngine.Object;
            Write("result.json",new{status=asset?"returned-awaiting-visual-review":"failed",modelId,quotedCost=cost,path=asset?AssetDatabase.GetAssetPath(asset):null,
                messages=handle.GetType().GetProperty("Messages").GetValue(handle),pointCost=handle.GetType().GetProperty("PointCost").GetValue(handle)});
        }catch(Exception e){Write("result.json",new{status="failed",error=e.ToString()});}
    }
}
