using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Ember.SceneBuild
{
    // Small, id-based edits of the plan JSON (tests, loop fixes). Keeps the file format: indent 2, UTF-8 without escaping.
    public static class PlanJsonEdit
    {
        static JObject Object(JObject plan,string id)=>(JObject)plan["layout_ogrodu"]?["obiekty"]?.FirstOrDefault(o=>(string)o["id"]==id)??throw new ArgumentException("Brak obiektu "+id);
        static JObject PathObj(JObject plan,string id)=>(JObject)plan["layout_ogrodu"]?["sciezki"]?.FirstOrDefault(o=>(string)o["id"]==id)??throw new ArgumentException("Brak ścieżki "+id);
        public static string Format(JObject plan)=>plan.ToString(Formatting.Indented)+"\n";
        public static string SetObject(string json,string id,string key,string valueJson) { var p=JObject.Parse(json); Object(p,id)[key]=JToken.Parse(valueJson); return Format(p); }
        public static string RemoveObjectField(string json,string id,string key) { var p=JObject.Parse(json); Object(p,id).Remove(key); return Format(p); }
        public static string SetRegistryContact(string json,string id,string key,string valueJson)
        {
            var p=JObject.Parse(json);
            var entry=p["assety"]?.FirstOrDefault(e=>(string)e["id"]==id)??throw new ArgumentException("Brak assetu "+id);
            var contact=entry["kontakt_r8"] as JObject??throw new ArgumentException("Brak kontakt_r8 dla "+id);
            contact[key]=JToken.Parse(valueJson); return Format(p);
        }
        public static string SetPath(string json,string id,string pointsJson) { var p=JObject.Parse(json); PathObj(p,id)["punkty"]=JArray.Parse(pointsJson); return Format(p); }
        public static string AddPath(string json,string id,string pointsJson,int fromPurchase=0)
        {
            var p=JObject.Parse(json);
            ((JArray)p["layout_ogrodu"]["sciezki"]).Add(new JObject { ["id"]=id,["typ"]="sciezka",["szerokosc_kafelki"]=1,["punkty"]=JArray.Parse(pointsJson),["od_zakupu"]=fromPurchase });
            return Format(p);
        }
        public static string SetRoute(string json,string routeId,string key,string arrayJson)
        {
            var p=JObject.Parse(json);
            var r=(JObject)p["layout_ogrodu"]?["ruch_npc"]?["trasy"]?.FirstOrDefault(t=>(string)t["id"]==routeId)??throw new ArgumentException("Brak trasy "+routeId);
            r[key]=JArray.Parse(arrayJson); return Format(p);
        }
    }
}
