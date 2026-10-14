using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Exact source-pixel partition. No repainting or style generation is performed.
public static class CozyReferenceLayerCutter
{
    public const string Folder="Assets/Art/Cozy/PlayerLayers";
    public static readonly string[] Names={"Face","Hair","Body","Outfit","UpperArmL","ForearmL","UpperArmR","ForearmR","LegL","LegR"};
    static readonly Vector2[] LeftArm={new Vector2(70,178),new Vector2(88,202),new Vector2(74,235),new Vector2(61,254),new Vector2(60,305),new Vector2(38,324),new Vector2(0,324),new Vector2(0,241),new Vector2(40,220)};
    static readonly Vector2[] Face={new Vector2(74,69),new Vector2(94,82),new Vector2(115,88),new Vector2(146,90),new Vector2(179,96),new Vector2(183,108),new Vector2(202,112),new Vector2(211,126),new Vector2(200,144),new Vector2(182,145),new Vector2(168,163),new Vector2(131,174),new Vector2(99,171),new Vector2(70,158),new Vector2(57,139),new Vector2(44,134),new Vector2(42,117),new Vector2(50,105),new Vector2(63,106),new Vector2(68,91)};
    static bool Inside(Vector2 point,Vector2[] polygon){bool yes=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){var a=polygon[i];var b=polygon[j];if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)yes=!yes;}return yes;}
    static int Owner(int x,int y,Color32 color)
    {
        if(y>=352)return x<124?8:9;
        if(Inside(new Vector2(x,y),LeftArm))return y<258?4:5;
        if(Inside(new Vector2(248-x,y),LeftArm))return y<258?6:7;
        if(y<178||(y<220&&(x<45||x>203)))return Inside(new Vector2(x,y),Face)?0:1;
        bool garment=y>=181&&y<352&&x>58&&x<191&&(color.g>color.r*1.03f&&color.b>color.r*1.02f||color.r<125&&color.g<100&&color.b<90);
        return garment?3:2;
    }
    public static string Build()
    {
        SceneAutoFixer.Garden();var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes(CozyAiAssetPipeline.ExactPlayerAsset));
        try{
            if(source.width!=248||source.height!=434)throw new InvalidOperationException("Use the verified248×434 wardrobe cutout.");
            Directory.CreateDirectory(Folder);var input=source.GetPixels32();var layers=Names.Select(n=>new Color32[input.Length]).ToArray();var counts=new int[Names.Length];
            for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++){int i=y*source.width+x;if(input[i].a==0)continue;int owner=Owner(x,source.height-1-y,input[i]);layers[owner][i]=input[i];counts[owner]++;}
            int mismatches=0;for(int i=0;i<input.Length;i++){Color32 reconstructed=default;int owners=0;foreach(var layer in layers)if(layer[i].a>0){reconstructed=layer[i];owners++;}if(owners>1||!reconstructed.Equals(input[i])&&input[i].a>0)mismatches++;}
            if(mismatches!=0||counts.Any(c=>c==0))throw new InvalidOperationException("Layer partition failed pixel ownership.");
            for(int n=0;n<Names.Length;n++){var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);try{texture.SetPixels32(layers[n]);texture.Apply();string path=Folder+"/"+Names[n]+".png";File.WriteAllBytes(path,texture.EncodeToPNG());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=512;importer.SaveAndReimport();}finally{UnityEngine.Object.DestroyImmediate(texture);}}
            File.WriteAllText("Docs/Evidence/cozy-layer-partition.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{source=CozyAiAssetPipeline.ExactPlayerAsset,width=source.width,height=source.height,parts=Names,ownedPixels=counts,mismatches,passed=true,note="Exact rest-pose source partition. Joint overlap/hidden artwork must be reviewed in movement; this does not prove final wardrobe variants."},Newtonsoft.Json.Formatting.Indented));
            return "Ten exact reference layers created; exclusive source-pixel ownership, zero reconstruction mismatches.";
        }finally{UnityEngine.Object.DestroyImmediate(source);}
    }
}
