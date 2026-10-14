using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;

// The installed Unity AI facade owns generation. This tool never purchases credits.
public static class CozyAiAssetPipeline
{
    public const string PlayerReference="Assets/Art/CozyReferences/Player-wardrobe-reference.png";
    public const string PlayerAsset="Assets/Art/Cozy/Player-Reference-Body.png";
    public const string ExactPlayerAsset="Assets/Art/Cozy/Player-Exact-Reference.png";
    public const string PlayerPrompt="Extract and reproduce the ORIGINAL full-body girl from the supplied wardrobe reference as one isolated game sprite. Match this image's exact silhouette, chestnut wavy hair, tiny dark oval eyes, rosy cheeks, white short-sleeve T-shirt, muted blue-green short overalls with two brass buttons and a front pocket, brown boots, warm uniform dark-brown outlines and flat soft pastel shading. Keep the large head and small body proportions of the reference. Identical relaxed standing pose, front three-quarter view, both arms slightly apart, feet at the same baseline. Transparent background. No paper panel, floor shadow, other objects, text, frame or UI. Do not add jewelry or change the clothing, face, hair or color palette. Entire character visible with a narrow clean margin. Crisp clean cutout edges suitable for later separate clothing and skeletal layers.";
    static bool running;
    static Type T(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Unity.AI.Generators.Tools."+name)).First(t=>t!=null);
    static void Set(object value,string field,object data)=>value.GetType().GetField(field).SetValue(value,data);
    static async Task<object> Await(Task task){await task;return task.GetType().GetProperty("Result")?.GetValue(task);}
    static void Report(object value){Directory.CreateDirectory("Docs/Evidence");File.WriteAllText("Docs/Evidence/cozy-player-generation.json",JsonConvert.SerializeObject(value,Formatting.Indented));}
    public static string BeginPlayer()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||running)throw new InvalidOperationException("Use idle Edit Mode; one job at a time.");
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(PlayerAsset))throw new InvalidOperationException("Player candidate already exists; review it before a new paid generation.");
        running=true;_=GeneratePlayer();return "Reference-based player sprite job started, per-job cap8 credits; no scene replacement yet.";
    }
    public static string ExtractExactPlayer()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||running)throw new InvalidOperationException("Use idle Edit Mode.");
        if(!AssetDatabase.LoadAssetAtPath<Texture2D>(ExactPlayerAsset)&&!AssetDatabase.CopyAsset(PlayerReference,ExactPlayerAsset))throw new InvalidOperationException("Reference copy failed.");
        running=true;_=CleanExactPlayer();return "Cleaning the exact reference cutout; no redrawing, cap5 credits.";
    }
    static async Task CleanExactPlayer()
    {
        const string output="Docs/Evidence/cozy-exact-player-cleanup.json";
        try{
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(ExactPlayerAsset);var permission=new Func<string,long,Task>((path,cost)=>{if(cost<0||cost>5)throw new InvalidOperationException("Cleanup quote exceeds5 credits.");return Task.CompletedTask;});
            var handle=T("AssetGenerators").GetMethod("RemoveSpriteBackgroundAsync").Invoke(null,new object[]{source,permission,CancellationToken.None});
            File.WriteAllText(output,"{\"status\":\"running\"}");
            var asset=await Await((Task)handle.GetType().GetProperty("DownloadTask").GetValue(handle)) as UnityEngine.Object;
            File.WriteAllText(output,JsonConvert.SerializeObject(new{status=asset?"candidate-needs-alpha-review":"failed",path=asset?AssetDatabase.GetAssetPath(asset):null,messages=handle.GetType().GetProperty("Messages").GetValue(handle),quotedCredits=handle.GetType().GetProperty("PointCost").GetValue(handle),finishedUtc=DateTime.UtcNow},Formatting.Indented));
        }catch(Exception error){File.WriteAllText(output,JsonConvert.SerializeObject(new{status="failed",error=error.ToString()}));}
        finally{running=false;}
    }
    static async Task GeneratePlayer()
    {
        const string model="gpt-image-1-5";
        try{
            var reference=AssetDatabase.LoadAssetAtPath<Texture2D>(PlayerReference);if(!reference)throw new InvalidOperationException("Wardrobe crop reference must be imported first.");
            var api=T("AssetGenerators");await Await((Task)api.GetMethod("GetAvailableModelsAsync").Invoke(null,new object[]{true,CancellationToken.None}));var quote=Activator.CreateInstance(api.GetNestedType("QuoteParameters"));
            Set(quote,"Command",Enum.Parse(T("GenerationCommands"),"GenerateSprite"));Set(quote,"Prompt",PlayerPrompt);Set(quote,"ModelId",model);Set(quote,"ReferenceImageInstanceId",unchecked((long)EntityId.ToULong(reference.GetEntityId())));
            var cost=await Await((Task)api.GetMethod("QuoteAsync").Invoke(null,new object[]{quote,CancellationToken.None}));
            if(cost==null||Convert.ToInt64(cost)<0||Convert.ToInt64(cost)>8)throw new InvalidOperationException("Missing quote or above the 8-credit job cap.");
            var settings=Activator.CreateInstance(T("SpriteSettings"),true);var referenceValue=Activator.CreateInstance(T("ObjectReference"));Set(referenceValue,"Image",reference);var references=Array.CreateInstance(T("ObjectReference"),1);references.SetValue(referenceValue,0);Set(settings,"ImageReferences",references);
            var parameters=Activator.CreateInstance(T("GenerationParameters`1").MakeGenericType(settings.GetType()),true);Set(parameters,"AssetType",typeof(Texture2D));Set(parameters,"Prompt",PlayerPrompt);Set(parameters,"ModelId",model);Set(parameters,"Settings",settings);Set(parameters,"SavePath",PlayerAsset);
            Set(parameters,"PermissionCheckAsync",new Func<string,long,Task>((path,points)=>{if(points<0||points>8)throw new InvalidOperationException("Resolved cost exceeds8-credit cap.");return Task.CompletedTask;}));
            var handle=api.GetMethod("GenerateAsync").MakeGenericMethod(settings.GetType()).Invoke(null,new object[]{parameters,CancellationToken.None});
            Report(new{status="generating",model,quotedCredits=cost,reference=PlayerReference,prompt=PlayerPrompt});
            var asset=await Await((Task)handle.GetType().GetProperty("DownloadTask").GetValue(handle)) as UnityEngine.Object;
            var messages=handle.GetType().GetProperty("Messages").GetValue(handle);
            string path=asset?AssetDatabase.GetAssetPath(asset):null;
            bool substantive=asset&&File.Exists(path)&&new FileInfo(path).Length>20000;
            Report(new{status=substantive?"candidate-needs-visual-review":"failed",model,quotedCredits=cost,reportedCredits=handle.GetType().GetProperty("PointCost").GetValue(handle),reference=PlayerReference,path,messages,prompt=PlayerPrompt,finishedUtc=DateTime.UtcNow});
        }catch(Exception error){Report(new{status="failed",error=error.ToString(),finishedUtc=DateTime.UtcNow});}
        finally{running=false;}
    }
}
