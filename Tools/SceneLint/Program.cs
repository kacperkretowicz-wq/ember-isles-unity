using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;

// CLI: rejestr assetów + plan → odpowiedzi w sekundę, bez Unity.
static class Program
{
    static int Main(string[] args)
    {
        var pos=args.Where(a=>!a.StartsWith("--")).ToArray();
        string planPath=pos.Length>0?pos[0]:ScenePlan.DefaultPath, registryPath=pos.Length>1?pos[1]:AssetRegistry.DefaultPath;
        var registry=AssetRegistry.Parse(File.ReadAllText(registryPath));
        var plan=ScenePlan.Parse(File.ReadAllText(planPath));
        Console.WriteLine($"Rejestr: {registry.Entries.Count} wpisów; dom {registry.HouseWidth:0.##}x{registry.HouseHeight:0.##} u; siatka {registry.TileWidth}x{registry.TileHeight}");
        foreach(var e in registry.Entries.Where(e=>e.IsSprite&&e.Role=="swiat"&&e.InScene))
            Console.WriteLine($"  {e.Id,-14} {e.Status,-12} szer {registry.VisibleWidth(e):0.###} u ({registry.VisibleWidth(e)/registry.HouseWidth:0.###} domu)  wys {registry.VisibleHeight(e):0.###} u ({registry.VisibleHeight(e)/registry.HouseHeight:0.###} domu)");
        var report=PlanLogicValidator.Validate(File.ReadAllText(planPath),registry);
        bool all=args.Contains("--wszystko");
        Console.Write(report.ToText(all));
        var jsonOut=args.FirstOrDefault(a=>a.StartsWith("--json="));
        if(jsonOut!=null) File.WriteAllText(jsonOut.Substring(7),report.ToJson());
        return report.Pass?0:1;
    }
}
