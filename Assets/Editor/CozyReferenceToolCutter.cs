using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Mask the existing turquoise reference icon. No replacement drawing is generated.
public static class CozyReferenceToolCutter
{
    public const string Asset="Assets/Art/Cozy/Reference-Watering-Can.png";
    static readonly Vector2[] Outline={new Vector2(143,31),new Vector2(158,35),new Vector2(165,46),new Vector2(165,64),new Vector2(159,86),new Vector2(153,105),new Vector2(144,119),new Vector2(145,136),new Vector2(137,151),new Vector2(108,159),new Vector2(88,158),new Vector2(76,151),new Vector2(72,133),new Vector2(57,119),new Vector2(40,115),new Vector2(27,108),new Vector2(26,95),new Vector2(35,81),new Vector2(48,76),new Vector2(58,84),new Vector2(63,95),new Vector2(77,102),new Vector2(79,84),new Vector2(76,73),new Vector2(82,63),new Vector2(94,57),new Vector2(115,54),new Vector2(125,38)};
    static bool Inside(Vector2 p){bool yes=false;for(int i=0,j=Outline.Length-1;i<Outline.Length;j=i++){var a=Outline[i];var b=Outline[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)yes=!yes;}return yes;}
    public static string Build()
    {
        SceneAutoFixer.Garden();var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try{
            source.LoadImage(File.ReadAllBytes("Assets/ImportedEmber/original-watering-can.png"));var input=source.GetPixels32();var output=new Color32[142*134];
            for(int y=0;y<134;y++)for(int x=0;x<142;x++){int sx=x+24,top=29+y;var color=input[(source.height-1-top)*source.width+sx];
                bool handleHole=top>=46&&top<91&&sx>124&&sx<155&&color.r>160&&color.g>135&&color.b<color.g;
                if(Inside(new Vector2(sx,top))&&!handleHole)output[(133-y)*142+x]=color;
            }
            var image=new Texture2D(142,134,TextureFormat.RGBA32,false);try{image.SetPixels32(output);image.Apply();File.WriteAllBytes(Asset,image.EncodeToPNG());}finally{UnityEngine.Object.DestroyImmediate(image);}
            AssetDatabase.ImportAsset(Asset,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(Asset);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            if(!AssetDatabase.LoadAssetAtPath<Sprite>(Asset))throw new InvalidOperationException("Reference tool sprite import failed.");return "Reference icon cutout prepared; inspect the silhouette before installation.";
        }finally{UnityEngine.Object.DestroyImmediate(source);}
    }
}
