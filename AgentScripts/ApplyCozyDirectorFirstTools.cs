using System;
using System.IO;
using UnityEditor;

public static class ApplyCozyDirectorFirstTools
{
    const string Report="C:/Users/kretowicz_k/Documents/Codex/2026-10-14/s/work/goal/first-tools-result.json";
    public static string Start()
    {
        File.WriteAllText(Report,"{\"status\":\"scheduled\"}");
        EditorApplication.delayCall+=()=>{
            File.WriteAllText(Report,"{\"status\":\"running\"}");
            try{var result=SceneAutoFixer.Apply();File.WriteAllText(Report,Newtonsoft.Json.JsonConvert.SerializeObject(new{status="completed",result,finishedUtc=DateTime.UtcNow}));}
            catch(Exception error){File.WriteAllText(Report,Newtonsoft.Json.JsonConvert.SerializeObject(new{status="failed",error=error.ToString()}));UnityEngine.Debug.LogException(error);}
        };
        return "First tools scheduled on the Editor main thread; inspect first-tools-result.json. Do not schedule twice while it runs.";
    }
}
