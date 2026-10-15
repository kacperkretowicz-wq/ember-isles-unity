using System.Linq;
using Newtonsoft.Json.Linq;

namespace Ember.SceneBuild
{
    public static class PlanSceneRules
    {
        // A closed unlock place is drawn as its marked spot until its slots are bought (G09 'Para' is an overlay on B01/B02, ARCHITEKTURA §2).
        public static bool ShowsClosedSpot(ScenePlan plan,PlanObject o)
        {
            if(o.Draw||o.State!="zamkniete"||(o.Type!="odblokowanie"&&o.Type!="obrys")) return false;
            var slots=(o.Raw?["sloty"] as JArray)?.Select(x=>(string)x).ToArray();
            if(slots==null||slots.Length==0) return true;
            return !slots.All(id=>plan.Objects.Any(x=>x.Id==id&&x.Draw));
        }
    }
}
