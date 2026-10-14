using System;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Newtonsoft.Json.Linq;

// Existing world textures opt in explicitly; unrelated/UI imports are not modified.
public sealed class CozyAssetPostprocessor : AssetPostprocessor
{
    public const float Ppu=100;
    void OnPreprocessTexture()
    {
        var importer=(TextureImporter)assetImporter;
        if(!importer.userData.Contains("CozyWorldV1")&&!assetPath.StartsWith("Assets/Art/Cozy/"))return;
        if(ProtectedGarden.BlocksImport(assetPath))return;
        importer.textureType=TextureImporterType.Sprite;importer.spritePixelsPerUnit=Ppu;importer.alphaIsTransparency=true;
        if(importer.spriteImportMode==SpriteImportMode.None)importer.spriteImportMode=SpriteImportMode.Single;
        if(importer.spriteImportMode==SpriteImportMode.Single){var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.BottomCenter;settings.spritePivot=new Vector2(.5f,0);importer.SetTextureSettings(settings);}
    }
    public static void NormalizeSceneSprites(NativeGarden garden)
    {
        ProtectedGarden.ValidateBaseline(garden);
        var world=garden.halina.parent;
        var renderers=world.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite&&s.name!="Malowana trawa"&&s.name!="Blask"&&!ProtectedGarden.BlocksTransform(s.transform,garden)).ToArray();
        var poses=renderers.Select(s=>new{renderer=s,center=s.bounds.center,scale=s.transform.lossyScale,ppu=s.sprite.pixelsPerUnit}).ToArray();
        var sprites=renderers.Select(s=>s.sprite).Concat(garden.speciesCatalog.entries.SelectMany(e=>e.phases??Array.Empty<Sprite>()))
            .Concat(new[]{garden.normalSoil,garden.drySoil,garden.wetSoil}).Where(s=>s!=null).ToArray();
        var protectedPaths=ProtectedGarden.AssetPaths(garden);
        var paths=sprites.Select(AssetDatabase.GetAssetPath).Distinct().Where(p=>!protectedPaths.Contains(p)&&!ProtectedGarden.BlocksImport(p)).ToArray();
        // No compensation for skipped/shared textures, including siblings of protected art.
        poses=poses.Where(p=>paths.Contains(AssetDatabase.GetAssetPath(p.renderer.sprite))).ToArray();
        var factories=new SpriteDataProviderFactories();factories.Init();
        // Preflight EVERY importer before the first write.
        foreach(string path in paths){var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)throw new InvalidOperationException("Sprite importer missing: "+path);
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);if(provider==null)throw new InvalidOperationException("Sprite provider missing: "+path);provider.InitSpriteEditorDataProvider();
            var edit=provider.GetDataProvider<ISpriteFrameEditCapability>();if(edit==null||!edit.GetEditCapability().HasCapability(EEditCapability.EditPivot))throw new InvalidOperationException("Importer cannot edit pivots: "+path);
        }
        foreach(string path in paths){var importer=(TextureImporter)AssetImporter.GetAtPath(path);var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var rects=provider.GetSpriteRects();foreach(var rect in rects){rect.pivot=new Vector2(.5f,0);rect.alignment=SpriteAlignment.BottomCenter;}provider.SetSpriteRects(rects);provider.Apply();
            importer.spritePixelsPerUnit=Ppu;if(!importer.userData.Contains("CozyWorldV1"))importer.userData+="|CozyWorldV1";importer.SaveAndReimport();
        }
        foreach(var pose in poses.OrderBy(p=>Depth(p.renderer.transform))){var s=pose.renderer;var parent=s.transform.parent?s.transform.parent.lossyScale:Vector3.one;var wanted=pose.scale*(Ppu/pose.ppu);
            Undo.RecordObject(s.transform,"Compensate imported pivot and PPU");s.transform.localScale=new Vector3(wanted.x/parent.x,wanted.y/parent.y,wanted.z/parent.z);s.transform.position+=pose.center-s.bounds.center;EditorUtility.SetDirty(s.transform);}
        Debug.Log("Cozy imports: "+paths.Length+" textures normalized to bottom pivot /100 PPU with source renderer compensation.");
        ProtectedGarden.ValidateBaseline(garden);
    }
    public static JArray NormalizeSceneSpritesDryRun(NativeGarden garden)
    {
        var world = garden.halina.parent;
        var protectedPaths = ProtectedGarden.AssetPaths(garden);
        var sprites = world.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite&&s.name!="Malowana trawa"&&s.name!="Blask").Select(s=>s.sprite)
            .Concat(garden.speciesCatalog.entries.SelectMany(e=>e.phases??Array.Empty<Sprite>()))
            .Concat(new[]{garden.normalSoil,garden.drySoil,garden.wetSoil}).Where(s=>s);
        var report = new JArray();
        foreach (var path in sprites.Select(AssetDatabase.GetAssetPath).Distinct().OrderBy(p=>p))
            foreach (var field in new[]{"spritePixelsPerUnit", "spritePivot (all sub-sprites)", "spriteAlignment (all sub-sprites)", "userData", "textureType", "alphaIsTransparency", "spriteImportMode (if None)"})
                report.Add(JObject.FromObject(new { path, field, proposed = field=="spritePixelsPerUnit" ? "100" : field.StartsWith("spritePivot") ? "0.5,0" : field.StartsWith("spriteAlignment") ? "BottomCenter" : field=="textureType" ? "Sprite" : field=="alphaIsTransparency" ? "true" : field.StartsWith("spriteImportMode") ? "Single" : "CozyWorldV1", status="skipped", reason=protectedPaths.Contains(path)||ProtectedGarden.BlocksImport(path) ? "protected shared importer" : "legacy normalization blocked pending owner T02 acceptance" }));
        foreach(var sr in world.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite&&s.name!="Malowana trawa"&&s.name!="Blask"))
            foreach(var field in new[]{"localScale", "position"})
                report.Add(JObject.FromObject(new { path=ProtectedGarden.PathOf(sr.transform), field, proposed="PPU/pivot compensation", status="skipped", reason=ProtectedGarden.BlocksTransform(sr.transform,garden)||protectedPaths.Contains(AssetDatabase.GetAssetPath(sr.sprite)) ? "protected transform/shared importer" : "legacy normalization blocked pending owner T02 acceptance" }));
        return report;
    }
    static int Depth(Transform t){int depth=0;while(t.parent){depth++;t=t.parent;}return depth;}
}
