using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;

// CLI: rejestr assetów + plan → odpowiedzi w sekundę, bez Unity.
static class Program
{
    static int Main(string[] args)
    {
        string planPath=args.Length>0?args[0]:PlanSceneBuilderPaths.Plan, registryPath=args.Length>1?args[1]:AssetRegistry.DefaultPath;
        var registry=AssetRegistry.Parse(File.ReadAllText(registryPath));
        var plan=ScenePlan.Parse(File.ReadAllText(planPath));
        Console.WriteLine($"Rejestr: {registry.Entries.Count} wpisów; dom {registry.HouseWidth:0.##}x{registry.HouseHeight:0.##} u; siatka {registry.TileWidth}x{registry.TileHeight}");
        foreach(var e in registry.Entries.Where(e=>e.IsSprite&&e.Role=="swiat"&&e.InScene))
            Console.WriteLine($"  {e.Id,-14} {e.Status,-12} szer {registry.VisibleWidth(e):0.###} u ({registry.VisibleWidth(e)/registry.HouseWidth:0.###} domu)  wys {registry.VisibleHeight(e):0.###} u ({registry.VisibleHeight(e)/registry.HouseHeight:0.###} domu)");
        int errors=0;
        foreach(var o in plan.Objects.Where(o=>o.Draw))
        {
            var r=registry.Resolve(o,AssetGate.GeometryW1);
            if(!r.Ok) { errors++; Console.WriteLine("BŁĄD  "+r.Error); }
            else if(r.Warning!=null) Console.WriteLine("UWAGA "+r.Warning);
        }
        return errors>0?1:0;
    }
}
static class PlanSceneBuilderPaths { public const string Plan="Docs/Plan/PlanSceny/ogrod.plan.json"; }
