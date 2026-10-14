using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Run through the connected Editor. Does not mutate the active scene or ImportManifest.
public static class ImportGardenCatalog
{
    [Serializable] private sealed class Manifest { public string commit; public Entry[] entries; }
    [Serializable] private sealed class Entry { public string id, path; }
    public const string CatalogPath = "Assets/Data/GardenSpeciesCatalog.asset";

    public static string Import()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var source = JsonUtility.FromJson<GardenRuleSource>(File.ReadAllText("Assets/Data/GardenRulesSource.json"));
        var manifest = Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(File.ReadAllText("Assets/ImportedEmber/ImportManifest.json"));
        if(manifest?.entries==null)throw new InvalidOperationException("Missing original bitmap manifest entries.");
        if (source?.rules == null || source.rules.Length != 52) throw new InvalidOperationException("Expected 52 original imported rules.");
        if (source.sourceCommit != manifest.commit) throw new InvalidOperationException("Rules and bitmap manifest belong to different source commits.");
        if (source.sourceSha256 == null || source.sourceSha256.Length != 64) throw new InvalidOperationException("Missing original content.js SHA256.");
        var paths = manifest.entries.ToDictionary(entry => entry.id, entry => entry.path);
        var phases = new[] { "sprout", "growing", "bud", "ready" };
        var entries = new List<GardenSpeciesVisual>();
        foreach (var rule in source.rules)
        {
            var sprites = phases.Select(phase => RequiredSprite(paths, rule.id + "-" + phase)).ToArray();
            Sprite seed = null;
            if (paths.TryGetValue("seed-packet:" + rule.id, out var seedPath)) seed = AssetDatabase.LoadAssetAtPath<Sprite>(seedPath);
            if(!seed)seed=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/seed-packet-"+rule.id+".png");
            entries.Add(new GardenSpeciesVisual { rule = rule, phases = sprites, seedPacket = seed });
        }
        var catalog = AssetDatabase.LoadAssetAtPath<GardenSpeciesCatalog>(CatalogPath);
        if (!catalog)
        {
            catalog = ScriptableObject.CreateInstance<GardenSpeciesCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        catalog.sourceCommit = source.sourceCommit;
        catalog.sourceSha256 = source.sourceSha256;
        catalog.entries = entries.ToArray();
        EditorUtility.SetDirty(catalog);
        var iconCount = ImportOriginalIcons();
        AssetDatabase.SaveAssets();
        return "Saved " + CatalogPath + ": " + catalog.entries.Length + " species, " + catalog.entries.Sum(entry => entry.phases.Length) + " phase references, " + catalog.entries.Count(entry => entry.seedPacket) + " existing seed packets, " + iconCount + " original UI icons; source " + source.sourceCommit + "; SHA256 " + source.sourceSha256;
    }

    private static Sprite RequiredSprite(Dictionary<string, string> paths, string id)
    {
        if (!paths.TryGetValue(id, out var path)) throw new InvalidOperationException("Manifest does not contain " + id);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite) throw new InvalidOperationException("Missing imported Sprite " + id + " at " + path);
        return sprite;
    }

    private static int ImportOriginalIcons()
    {
        var names = new[] {
            "original-bouquet-ribbon-wild", "original-bouquet-ribbon-round", "original-bouquet-jar-wild", "original-bouquet-jar-round",
            "original-product-rose", "original-product-daisy", "original-product-sunflower", "original-product-lavender", "original-product-pansy", "original-product-tulip"
        };
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        foreach (var name in names)
        {
            var path = "Assets/ImportedEmber/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing converted source icon " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("Sprite metadata provider unavailable for " + path);
            provider.InitSpriteEditorDataProvider();
            var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (capability == null || !capability.GetEditCapability().HasCapability(EEditCapability.EditPivot))
                throw new InvalidOperationException("Sprite pivot editing is unsupported for " + path);
            var rectangles = provider.GetSpriteRects();
            foreach (var rectangle in rectangles)
            {
                rectangle.pivot = new Vector2(0.5f, 0.5f);
                rectangle.alignment = SpriteAlignment.Center;
            }
            provider.SetSpriteRects(rectangles);
            provider.Apply();
            importer.SaveAndReimport();
            if (!AssetDatabase.LoadAssetAtPath<Sprite>(path)) throw new InvalidOperationException("Icon did not import as Sprite: " + path);
        }
        return names.Length;
    }
}
