using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class VerifyCozyReferenceMotion
{
    public static object Run()
    {
        var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var navigation=garden.GetComponent<GardenNavigation>();
        string file="C:/Users/kretowicz_k/Documents/Codex/2026-10-14/s/work/goal/reference-girl-motion/samples.jsonl";
        int count=0,walking=0,blocked=0;float maxHop=0,minShadow=1;
        foreach(string line in File.ReadLines(file)){var frame=JObject.Parse(line);foreach(var actor in frame["cozyActors"].Where(a=>a["name"].Value<string>().StartsWith("Dziewczynka"))){count++;if(actor["walking"].Value<bool>())walking++;var p=actor["ground"];if(!navigation.IsWalkable(new Vector3(p["x"].Value<float>(),p["y"].Value<float>(),0)))blocked++;maxHop=Mathf.Max(maxHop,actor["hop"].Value<float>());minShadow=Mathf.Min(minShadow,actor["shadow"].Value<float>());}}
        var result=new{samples=count,walking,blocked,maxHop,minShadow,passed=count>0&&walking>0&&blocked==0&&maxHop>.05f&&minShadow<.85f};
        File.WriteAllText("Docs/Evidence/cozy-reference-motion-check.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
    }
}
