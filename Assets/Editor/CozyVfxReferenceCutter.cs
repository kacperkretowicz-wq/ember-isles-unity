using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CozyVfxReferenceCutter
{
    public const string Folder="Assets/Art/Cozy/VFX";
    const string Garden="ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif";
    const string Forest="ArtDirection/References/Gemini_Generated_Image_fxcwytfxcwytfxcw.jfif";
    // Rectangles are measured in the1121px-wide review rendering, then mapped to the original.
    static void Cut(string sourcePath,string name,int left,int top,int width,int height)
    {
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try{
            source.LoadImage(File.ReadAllBytes(sourcePath));float ratio=source.width/1121f;
            int x=Mathf.RoundToInt(left*ratio),y=Mathf.RoundToInt(top*ratio),w=Mathf.RoundToInt(width*ratio),h=Mathf.RoundToInt(height*ratio);
            var pixels=source.GetPixels32();var cut=new Color32[w*h];var exterior=new bool[w*h];var queue=new Queue<int>();
            for(int cy=0;cy<h;cy++)for(int cx=0;cx<w;cx++)cut[cy*w+cx]=pixels[(source.height-1-y-cy)*source.width+x+cx];
            bool Background(Color32 c)=>c.g>65&&c.g>c.r*1.04f&&c.g>c.b*1.06f;
            void Visit(int i){if(i<0||i>=cut.Length||exterior[i]||!Background(cut[i]))return;exterior[i]=true;queue.Enqueue(i);}
            for(int cx=0;cx<w;cx++){Visit(cx);Visit((h-1)*w+cx);}for(int cy=0;cy<h;cy++){Visit(cy*w);Visit(cy*w+w-1);}
            while(queue.Count>0){int i=queue.Dequeue(),cx=i%w,cy=i/w;if(cx>0)Visit(i-1);if(cx<w-1)Visit(i+1);if(cy>0)Visit(i-w);if(cy<h-1)Visit(i+w);}
            // Disconnected JPEG flecks outside the closed outline are not part of the icon.
            var seen=new bool[cut.Length];var largest=new List<int>();
            for(int seed=0;seed<cut.Length;seed++){if(exterior[seed]||seen[seed])continue;var island=new List<int>();queue.Enqueue(seed);seen[seed]=true;
                while(queue.Count>0){int i=queue.Dequeue();island.Add(i);int cx=i%w,cy=i/w;void Join(int n){if(!exterior[n]&&!seen[n]){seen[n]=true;queue.Enqueue(n);}}if(cx>0)Join(i-1);if(cx<w-1)Join(i+1);if(cy>0)Join(i-w);if(cy<h-1)Join(i+w);}
                if(island.Count>largest.Count)largest=island;
            }
            Array.Fill(exterior,true);foreach(int i in largest)exterior[i]=false;
            int minX=w,minY=h,maxX=-1,maxY=-1;
            for(int i=0;i<cut.Length;i++){if(exterior[i]){cut[i]=default;continue;}int cx=i%w,cy=i/w;minX=Mathf.Min(minX,cx);maxX=Mathf.Max(maxX,cx);minY=Mathf.Min(minY,cy);maxY=Mathf.Max(maxY,cy);}
            if(maxX<minX)throw new InvalidOperationException("Empty reference extraction: "+name);
            int cw=maxX-minX+1,ch=maxY-minY+1;var output=new Color32[cw*ch];for(int cy=0;cy<ch;cy++)for(int cx=0;cx<cw;cx++)output[(ch-1-cy)*cw+cx]=cut[(cy+minY)*w+cx+minX];
            var image=new Texture2D(cw,ch,TextureFormat.RGBA32,false);try{image.SetPixels32(output);image.Apply();File.WriteAllBytes(Folder+"/"+name+".png",image.EncodeToPNG());}finally{UnityEngine.Object.DestroyImmediate(image);}
            AssetDatabase.ImportAsset(Folder+"/"+name+".png",ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+name+".png");importer.spriteImportMode=SpriteImportMode.Single;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            File.AppendAllText("Docs/Evidence/cozy-vfx-source-ledger.txt",name+": "+sourcePath+"; review rect "+new Rect(left,top,width,height)+"; exterior green flood only, retained colors unchanged\n");
        }finally{UnityEngine.Object.DestroyImmediate(source);}
    }
    public static string Build()
    {
        SceneAutoFixer.Garden();Directory.CreateDirectory(Folder);Directory.CreateDirectory("Docs/Evidence");
        // Smiling drop retired in T05. Reuse the original faceless drop; never extract it again.
        Cut(Garden,"Heart",344,1257,58,51);
        Cut(Forest,"BasketBubble",679,353,104,126);Cut(Forest,"BoneBubble",191,1461,92,95);
        return "Three exact reference cutouts prepared; inspect alpha and crop before installing.";
    }
}
