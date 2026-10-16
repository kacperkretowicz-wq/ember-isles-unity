// Executes the actual shared C# rules without the Unity Editor or a Python port.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Ember.SceneBuild;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

static class W2RulesTests
{
    static int Main(string[] args)
    {
        string path="Tools/SceneLoop/W2/Composition/";
        string text=File.ReadAllText(path+"w2.plan.json");
        var registry=AssetRegistry.Parse(File.ReadAllText(path+"w2.registry.json"));
        var cases=new List<object>();int fail=0;
        void Record(string name,bool ok,int findings)
        { cases.Add(new { name,pass=ok,findings });if(!ok)fail++;Console.WriteLine((ok?"PASS ":"FAIL ")+name); }
        var report=PlanLogicValidator.Validate(text,registry);
        Record("W2 rzeczywisty C# 0 FAIL",report.Pass,report.Findings.Count);
        var w1=PlanLogicValidator.Validate(File.ReadAllText("Tools/SceneLoop/Composition/w1-r6.plan.json"),AssetRegistry.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r6.registry.json")));
        Record("W1 r6 bez regresji",w1.Pass,w1.Findings.Count);
        void Broken(string name,string key,JToken value,string id)
        {
            var p=JObject.Parse(text);var stall=p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="S");
            stall[key]=value;
            var negative=PlanLogicValidator.Validate(p.ToString(),registry);
            Record(name,negative.Fails.Any(f=>f.Rule=="Stragan"&&f.Id==id),negative.Findings.Count);
        }
        Broken("wschodnia strona odrzucona","x",13.2,"W2 zachod i os domu");
        Broken("klient za lada odrzucony","klient",new JArray(5.6,12.5),"W2 zachodnia droga");
        Broken("brak punktu klienta odrzucony","klient",null,"W2 zachodnia droga");
        Broken("zla podstawa W4 odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[3,1.2],\"front\":\"+y\"}"),"W2 rezerwacja W4");
        Broken("brama NE odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[1.8,1.2],\"front\":\"+y\",\"droga\":\"P01\",\"dojscie\":\"P-stall\",\"brama_klientow\":\"G-NE\"}"),"W2 zachodnia droga");
        Broken("nieistniejaca droga odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[1.8,1.2],\"front\":\"+y\",\"droga\":\"P404\",\"dojscie\":\"P-stall\",\"brama_klientow\":\"G-SW\"}"),"W2 zachodnia droga");
        File.WriteAllText(args[0],JsonConvert.SerializeObject(new { pass=fail==0,PASS=cases.Count-fail,FAIL=fail,cases },Formatting.Indented));
        Console.WriteLine($"Rzeczywisty C#: {cases.Count-fail} PASS / {fail} FAIL; bez Unity.");return fail==0?0:1;
    }
}
