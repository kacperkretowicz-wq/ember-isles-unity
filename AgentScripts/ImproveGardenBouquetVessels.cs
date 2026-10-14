using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;

/// <summary>
/// Reuses original transparent world artwork. No raster pixels, source textures,
/// existing garden plants, NPCs, or table transforms are edited.
/// </summary>
public static class ImproveGardenBouquetVessels
{
    const string ScenePath = "Assets/Scenes/MojOgrodekSprite.unity";
    const string Folder = "Assets/ImportedEmber/BouquetWorldParts";
    const string JarSource = "Assets/ImportedEmber/bouquets_jar-round_default.png";
    const string RibbonSource = "Assets/ImportedEmber/bouquets_ribbon-round_default.png";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("ImproveGardenBouquetVessels requires Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the existing sprite garden scene first.");
        var display = UnityEngine.Object.FindObjectsByType<GardenBouquetDisplay>(FindObjectsInactive.Include)
            .SingleOrDefault(d => d.gameObject.scene == scene);
        if (!display || !display.garden || !display.bouquets || display.slots == null || display.slots.Length != 2)
            throw new InvalidOperationException("Install the existing two-slot bouquet display before applying its vessels.");
        if (!AssetDatabase.LoadAssetAtPath<Sprite>(JarSource) || !AssetDatabase.LoadAssetAtPath<Sprite>(RibbonSource))
            throw new InvalidOperationException("Required original transparent world bouquet artwork is missing.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/ImportedEmber", "BouquetWorldParts");

        // Visually inspected source artwork: open blue glass vase (190x200) and linen
        // bow (194x200). Sprite rects are bottom-left coordinates in original pixels.
        // Custom source silhouettes exclude the adjacent leaves at the crop's top
        // corners. A rectangular crop alone would leave visible clipped leaf fragments.
        var jarOutline = new[] {
            new Vector2(73,142), new Vector2(87,145), new Vector2(106,143), new Vector2(117,146),
            new Vector2(122,154), new Vector2(122,170), new Vector2(119,181), new Vector2(111,189),
            new Vector2(99,194), new Vector2(84,194), new Vector2(71,190), new Vector2(64,182),
            new Vector2(62,168), new Vector2(62,156), new Vector2(65,147)
        };
        var ribbonOutline = new[] {
            new Vector2(88,139), new Vector2(97,144), new Vector2(103,148), new Vector2(112,149),
            new Vector2(122,153), new Vector2(129,160), new Vector2(126,168), new Vector2(121,173),
            new Vector2(129,184), new Vector2(126,193), new Vector2(115,190), new Vector2(103,179),
            new Vector2(93,175), new Vector2(89,185), new Vector2(83,190), new Vector2(77,188),
            new Vector2(76,179), new Vector2(71,179), new Vector2(60,178), new Vector2(57,170),
            new Vector2(63,164), new Vector2(69,162), new Vector2(60,157), new Vector2(60,148),
            new Vector2(67,142), new Vector2(77,142), new Vector2(83,146)
        };
        var jar = ImportPart(JarSource, Folder + "/OriginalGlassVase.png", "original-world-glass-vase", new Rect(58, 4, 65, 54), jarOutline);
        var ribbon = ImportPart(RibbonSource, Folder + "/OriginalLinenBow.png", "original-world-linen-bow", new Rect(54, 4, 78, 59), ribbonOutline);
        Undo.RecordObject(display, "Dopasuj oryginalne naczynia bukietów");
        display.jarVessel = jar;
        display.ribbonVessel = ribbon;
        display.vesselHeight = .32f;
        display.ribbonHeight = .19f;
        display.stemHeight = .68f;
        // World placement, original table and six existing beds remain exactly as saved.
        EditorUtility.SetDirty(display);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save original bouquet vessel references.");
        AssetDatabase.SaveAssets();
        return "Original transparent glass vase and linen bow sliced on copied source textures, assigned to two-slot world display. " +
            "Stems converge in the neck/tie; jar remains upright and tied bunch leans slightly. Table/bed/NPC transforms untouched. " +
            "Review both styles in Play Mode; this helper does not create demo stock or exhibition progress.";
    }

    static Sprite ImportPart(string source, string copyPath, string partName, Rect rect, Vector2[] sourceOutline)
    {
        var sourceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(source);
        if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > sourceSprite.rect.width || rect.yMax > sourceSprite.rect.height)
            throw new InvalidOperationException("Source bouquet part rectangle is outside its original image.");
        // AssetDatabase.CopyAsset preserves the PNG bytes and generates a new asset GUID.
        // Never switch the source's import mode: its full sprite is already used in UI.
        if (!AssetDatabase.LoadAssetAtPath<Texture2D>(copyPath) && !AssetDatabase.CopyAsset(source, copyPath))
            throw new InvalidOperationException("Could not copy original bouquet source: " + source);
        var importer = AssetImporter.GetAtPath(copyPath) as TextureImporter;
        if (!importer) throw new InvalidOperationException("The copied texture has no TextureImporter.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = sourceSprite.pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        var importSettings = new TextureImporterSettings();importer.ReadTextureSettings(importSettings);
        importSettings.spriteMeshType = SpriteMeshType.Tight;importer.SetTextureSettings(importSettings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 256;
        importer.SaveAndReimport();

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new InvalidOperationException("Sprite data provider unavailable; part slicing aborted.");
        provider.InitSpriteEditorDataProvider();
        var frameCapability = provider.GetDataProvider<ISpriteFrameEditCapability>();
        if (frameCapability == null) throw new InvalidOperationException("Sprite frame edit capability unavailable; slicing aborted.");
        var capability = frameCapability.GetEditCapability();
        foreach (var required in new[] { EEditCapability.CreateAndDeleteSprite, EEditCapability.EditSpriteName,
            EEditCapability.EditSpriteRect, EEditCapability.EditPivot })
            if (!capability.HasCapability(required)) throw new InvalidOperationException("Required sprite slicing capability missing: " + required);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names == null) throw new InvalidOperationException("Sprite name/file ID provider unavailable; slicing aborted.");
        var outlines = provider.GetDataProvider<ISpriteOutlineDataProvider>();
        if (outlines == null) throw new InvalidOperationException("Sprite outline provider unavailable; silhouette isolation aborted.");
        var existing = provider.GetSpriteRects();
        SpriteRect Part(string name, Rect bounds, Vector2 pivot)
        {
            var prior = existing.FirstOrDefault(r => r.name == name);
            return new SpriteRect { name = name, rect = bounds, pivot = pivot, alignment = SpriteAlignment.Custom,
                spriteID = prior != null ? prior.spriteID : GUID.Generate() };
        }
        var rectangles = new[] {
            Part("original-full-unchanged", new Rect(0, 0, sourceSprite.rect.width, sourceSprite.rect.height), new Vector2(.5f, .5f)),
            Part(partName, rect, new Vector2(.5f, 0))
        };
        provider.SetSpriteRects(rectangles);
        names.SetNameFileIdPairs(rectangles.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        // Package SpriteOutlineModule uses pixel coordinates relative to rect.center.
        // Convert the inspected top-left PNG points to this provider coordinate space.
        var contour = sourceOutline.Select(point =>
            new Vector2(point.x, sourceSprite.rect.height - point.y) - rect.center).ToArray();
        outlines.SetOutlines(rectangles[1].spriteID, new List<Vector2[]> { contour });
        outlines.SetTessellationDetail(rectangles[1].spriteID, 1);
        provider.Apply();
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAllAssetsAtPath(copyPath).OfType<Sprite>().SingleOrDefault(s => s.name == partName);
        if (!sprite) throw new InvalidOperationException("The sliced original bouquet vessel was not imported.");
        return sprite;
    }
}
