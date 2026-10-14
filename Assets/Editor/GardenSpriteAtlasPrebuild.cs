// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:PREBUILD]
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

// Built-in delivery: the garden UI and resident pieces are always needed together.
public sealed class GardenSpriteAtlasPrebuild : IPreprocessBuildWithReport
{
    public const string AtlasPath="Assets/Atlases/GardenUiResidents.spriteatlasv2";
    public int callbackOrder=>-20;
    public void OnPreprocessBuild(BuildReport report)=>Generate();

    public static string Generate()
    {
        EditorSettings.spritePackerMode=SpritePackerMode.SpriteAtlasV2;
        if(EditorSettings.spritePackerMode==SpritePackerMode.Disabled)throw new BuildFailedException("Sprite packing did not enable.");
        string[] roots={"Assets/ImportedEmber","Assets/Art/ResidentActivities"};
        var sprites=roots.Where(AssetDatabase.IsValidFolder).SelectMany(folder=>AssetDatabase.FindAssets("t:Texture2D",new[]{folder}))
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(IsCoreArt)
            .SelectMany(path=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()).Cast<UnityEngine.Object>().ToArray();
        if(sprites.Length==0)throw new BuildFailedException("No core garden sprites found.");
        if(!AssetDatabase.IsValidFolder("Assets/Atlases"))AssetDatabase.CreateFolder("Assets","Atlases");
        SpriteAtlasAsset authoring;
        if(File.Exists(AtlasPath)) {
            authoring=SpriteAtlasAsset.Load(AtlasPath);
            // V2 permits the runtime import only to read the existing packables.
            var imported=AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if(imported)authoring.Remove(imported.GetPackables());
        } else authoring=new SpriteAtlasAsset();
        authoring.Add(sprites);SpriteAtlasAsset.Save(authoring,AtlasPath);AssetDatabase.ImportAsset(AtlasPath,ImportAssetOptions.ForceSynchronousImport);
        var importer=AssetImporter.GetAtPath(AtlasPath) as SpriteAtlasImporter;
        if(!importer)throw new BuildFailedException("Could not import the garden atlas.");
        var texture=importer.textureSettings;texture.filterMode=FilterMode.Bilinear;texture.generateMipMaps=false;texture.readable=false;importer.textureSettings=texture;
        var packing=importer.packingSettings;packing.padding=4;packing.enableRotation=false;packing.enableTightPacking=false;packing.enableAlphaDilation=true;importer.packingSettings=packing;
        importer.SetPlatformSettings(new TextureImporterPlatformSettings{name="DefaultTexturePlatform",overridden=false,maxTextureSize=2048,format=TextureImporterFormat.RGBA32,textureCompression=TextureImporterCompression.Uncompressed});
        foreach(string platform in new[]{"Android","iPhone"})importer.SetPlatformSettings(new TextureImporterPlatformSettings{name=platform,overridden=true,maxTextureSize=2048,format=TextureImporterFormat.ASTC_4x4,compressionQuality=100});
        importer.includeInBuild=true;importer.SaveAndReimport();AssetDatabase.SaveAssets();
        return "Core UI/resident atlas: "+sprites.Length+" sprites; mode="+EditorSettings.spritePackerMode+"; built-in=true; no rotation or crop rescaling. Flower/ground custom shaders excluded.";
    }
    static bool IsCoreArt(string path)
    {
        if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return false;
        string name=Path.GetFileNameWithoutExtension(path);
        // PaintedPlant/QuietGround depend on source-local UVs, so they stay outside
        // this atlas. The accepted plant bitmap, geometry and wind remain intact.
        return name.StartsWith("original-ui-",StringComparison.Ordinal)||name.StartsWith("original-product-",StringComparison.Ordinal)||
            name.StartsWith("a5-halina-",StringComparison.Ordinal)||name.StartsWith("a5-basia-",StringComparison.Ordinal)||
            name.StartsWith("a5-zdzislaw-",StringComparison.Ordinal)||path.StartsWith("Assets/Art/ResidentActivities/",StringComparison.Ordinal);
    }
}
