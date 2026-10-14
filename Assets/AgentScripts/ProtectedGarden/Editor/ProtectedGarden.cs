using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only: no scene rollback, automatic baseline replacement or runtime hooks.
public static class ProtectedGarden
{
    public const string ManifestPath = "Assets/AgentScripts/ProtectedGarden/protected-objects.json";
    public const string EvidencePath = "Docs/Evidence/T02";
    public const string ScenePath = "Assets/Scenes/MojOgrodekSprite.unity";

    public static Transform[] Roots(NativeGarden garden)
    {
        if (garden.beds == null || garden.beds.Length != 6 || garden.beds.Any(b => !b.root || !b.soil || b.flowers == null || b.flowers.Length != 6 || b.flowers.Any(f => !f)))
            throw new InvalidOperationException("T02: expected 6 beds and 36 flowers; fail closed.");
        var world = garden.GetComponent<CozyWorldLayout>()?.world ?? garden.halina.parent;
        var table = world.Find("table");
        if (!table) throw new InvalidOperationException("T02: table missing; fail closed.");
        var roots = garden.beds.Select(b => b.root).Concat(garden.beds.SelectMany(b => b.flowers.Select(f => f.transform))).Append(table).ToArray();
        if (roots.Distinct().Count() != 43) throw new InvalidOperationException("T02: protected references are not unique.");
        return roots;
    }

    public static string PathOf(Transform t) => t ? PathOf(t.parent) + "/" + t.name + "[" + t.GetSiblingIndex() + "]" : "";
    public static string Id(UnityEngine.Object obj) => obj ? GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString() : "";

    // Changes to an ancestor affect world transforms; children contain the authored art.
    public static bool BlocksTransform(Transform candidate, NativeGarden garden)
    {
        if (!candidate) return true;
        return Roots(garden).Any(root => candidate == root || candidate.IsChildOf(root) || root.IsChildOf(candidate));
    }

    public static HashSet<string> AssetPaths(NativeGarden garden)
    {
        var sprites = Roots(garden).SelectMany(t => t.GetComponentsInChildren<SpriteRenderer>(true)).Select(s => s.sprite)
            .Concat(garden.beds.Select(b => b.soil.sprite))
            .Concat(garden.beds.SelectMany(b => b.phases ?? Array.Empty<Sprite>()))
            .Concat(new[] { garden.normalSoil, garden.drySoil, garden.wetSoil });
        // Catalog phases can become protected flower sprites after load / species changes.
        if (garden.speciesCatalog) sprites = sprites.Concat(garden.speciesCatalog.entries.SelectMany(e => e.phases ?? Array.Empty<Sprite>()));
        return new HashSet<string>(sprites.Where(s => s).Select(AssetDatabase.GetAssetPath), StringComparer.Ordinal);
    }

    public static bool BlocksImport(string path)
    {
        // Pure file read in preprocess callbacks: never search/load scenes during import.
        // Missing or malformed manifest blocks normalization rather than guessing.
        try
        {
            if (!File.Exists(ManifestPath)) return true;
            var manifest = JObject.Parse(File.ReadAllText(ManifestPath));
            if ((int?)manifest["schema"] != 1 || (string)manifest["scene"] != ScenePath || ((JArray)manifest["objects"]).Count != 43 || !((JArray)manifest["imports"]).Any()) return true;
            return ((JArray)manifest["imports"]).Any(i => (string)i["path"] == path || (string)i["guid"] == AssetDatabase.AssetPathToGUID(path));
        }
        catch { return true; }
    }

    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] Q(Quaternion q) => new[] { q.x, q.y, q.z, q.w };
    static object SpriteState(Sprite sprite) => sprite ? new { id = Id(sprite), path = AssetDatabase.GetAssetPath(sprite), guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprite)), ppu = sprite.pixelsPerUnit, pivotPixels = new[] { sprite.pivot.x, sprite.pivot.y }, rect = new[] { sprite.rect.x, sprite.rect.y, sprite.rect.width, sprite.rect.height } } : null;
    static object Node(Transform t) => new
    {
        id = Id(t), path = PathOf(t), parentId = Id(t.parent), parentPath = PathOf(t.parent),
        localPosition = V(t.localPosition), localRotation = Q(t.localRotation), localScale = V(t.localScale),
        worldPosition = V(t.position), worldRotation = Q(t.rotation), worldScale = V(t.lossyScale),
        activeSelf = t.gameObject.activeSelf,
        sprites = t.GetComponents<SpriteRenderer>().Select(s => new { id = Id(s), sprite = SpriteState(s.sprite), enabled = s.enabled, color = new[] { s.color.r, s.color.g, s.color.b, s.color.a }, sortingLayer = s.sortingLayerID, sortingOrder = s.sortingOrder, sortPoint = s.spriteSortPoint.ToString() }).ToArray()
    };

    public static JObject Snapshot(NativeGarden garden)
    {
        var roots = Roots(garden);
        var nodes = roots.SelectMany(t => t.GetComponentsInChildren<Transform>(true)).Concat(garden.beds.Select(b => b.soil.transform)).Distinct().ToArray();
        var ancestors = new HashSet<Transform>();
        foreach (var root in nodes) for (var p = root.parent; p; p = p.parent) ancestors.Add(p);
        // Canonical JSON round-trip gives baseline and live floats the same representation.
        return JObject.Parse(JsonConvert.SerializeObject(new
        {
            schema = 1, scene = ScenePath, sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath),
            ownerAcceptance = "PENDING: proposed current Edit Mode baseline; owner signature required",
            objects = roots.Select((t, i) => new { kind = i < 6 ? "bed" : i < 42 ? "flower" : "table", state = Node(t) }).ToArray(),
            nodes = nodes.OrderBy(PathOf).Select(Node).ToArray(),
            ancestors = ancestors.OrderBy(PathOf).Select(Node).ToArray(),
            imports = AssetPaths(garden).OrderBy(p => p).Select(p => new { path = p, guid = AssetDatabase.AssetPathToGUID(p), metaSha256 = Hash(p + ".meta") }).ToArray()
        }));
    }

    static string Hash(string path)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }

    public static void CreateBaseline()
    {
        var garden = SceneAutoFixer.Garden();
        if (garden.gameObject.scene.isDirty) throw new InvalidOperationException("T02: baseline requires saved scene; do not silently save unrelated changes.");
        if (File.Exists(ManifestPath)) throw new InvalidOperationException("T02: baseline exists; never replace it automatically.");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ManifestPath));
        File.WriteAllText(ManifestPath, Snapshot(garden).ToString(Formatting.Indented));
    }

    public static void ValidateBaseline(NativeGarden garden)
    {
        if (!File.Exists(ManifestPath)) throw new InvalidOperationException("T02: protected manifest missing.");
        var baseline = JObject.Parse(File.ReadAllText(ManifestPath));
        var current = Snapshot(garden);
        foreach (var key in new[] { "schema", "scene", "sceneGuid", "objects", "nodes", "ancestors", "imports" })
            if (!JToken.DeepEquals(baseline[key], current[key])) throw new InvalidOperationException("T02: baseline differs in " + key + "; no automatic rollback or acceptance.");
    }

    [MenuItem("Ogrodek AI/Ochrona ogrodu/dry-run")]
    public static void DryRunMenu() => Debug.Log(Run(true));
    [MenuItem("Ogrodek AI/Ochrona ogrodu/Apply")]
    public static void ApplyMenu() => Debug.Log(Run(false));

    public static string Run(bool dryRun)
    {
        var garden = SceneAutoFixer.Garden();
        ValidateBaseline(garden);
        var before = Snapshot(garden);
        var report = SceneAutoFixer.DryRun();
        report["mode"] = dryRun ? "dry-run" : "Apply";
        // Protection is an editor policy, not a scene-normalization installer.
        // Both entry points verify all protected fields; legacy mutation remains blocked.
        ValidateBaseline(garden);
        report["protectedFieldChanges"] = JToken.DeepEquals(before, Snapshot(garden)) ? 0 : 1;
        Directory.CreateDirectory(EvidencePath);
        var output = EvidencePath + (dryRun ? "/dry-run.json" : "/apply.json");
        File.WriteAllText(output, report.ToString(Formatting.Indented));
        return output + ": 43 protected roots; 0 scene writes; owner acceptance pending.";
    }
}
