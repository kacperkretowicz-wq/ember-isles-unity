using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Ember.Quality.ShadowContact;
using Ember.Quality.ZoomSheet;
using Ember.Quality.DepthRule;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Staged only for review by prepare-review-quality.py. Original tool sources are unmodified git-show copies.
public static class W1ReviewQuality
{
    static string output;
    public static void Run()
    {
        try
        {
            var args=Environment.GetCommandLineArgs();
            output=args[Array.IndexOf(args,"-r2Out")+1];
            string stage=args[Array.IndexOf(args,"-r2Stage")+1];
            if(stage=="render") Render();
            else if(stage=="reports") Reports();
            else throw new ArgumentException("r2Stage: render or reports");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
    }

    static void Render()
    {
        W1LoopRunner.Execute(new Dictionary<string,string> { ["Out"]=Path.Combine(output,"after") },Capture);
    }

    static void Capture(BuildResult built,ScenePlan plan,AssetRegistry registry,Camera camera,Texture2D shot,string dir)
    {
        ExportShadow(built,registry,dir);
    }

    static void CheckSavedRender(JObject report,string dir)
    {
        // RenderCheck consumes the actual measured anchors, including the review-only G03 offset.
        // This analyzes the saved PNG; it does not render another candidate.
        var registry=PlanSceneBuilder.LoadRegistry((string)report["rejestr"]);
        var plan=ScenePlan.Parse(File.ReadAllText((string)report["plan"]));
        var center=(JArray)report["kadr_start"]["srodek"];
        float size=(float)report["kadr_start"]["ortho"],px=W1LoopRunner.Height/(2*size);
        float cx=(float)center[0],cy=(float)center[1];
        var map=new PixelMapping {
            origin=new Vector2(540-cx*px,1170-cy*px),
            axisX=new Vector2((float)registry.TileWidth*px/2,-(float)registry.TileHeight*px/2),
            axisY=new Vector2(-(float)registry.TileWidth*px/2,-(float)registry.TileHeight*px/2)
        };
        var rgb=AssetRegistry.ParseColor("#A2C970");
        var options=new RenderOptions { background=new Color((float)rgb[0],(float)rgb[1],(float)rgb[2]) };
        foreach(var b in report["obiekty"])
        {
            string id=(string)b["Id"];var rect=(JArray)b["bounds_px"];var anchor=(JArray)b["px"];
            options.bounds[id]=new Rect((float)rect[0],2340-(float)rect[1]-(float)rect[3],(float)rect[2],(float)rect[3]);
            var obj=plan.Objects.FirstOrDefault(o=>o.Id==id);
            if(obj==null) continue;
            float wx=cx+((float)anchor[0]-540)/px,wy=cy+(1170-(float)anchor[1])/px;
            obj.Feet=new Point(wx/registry.TileWidth-wy/registry.TileHeight,-wx/registry.TileWidth-wy/registry.TileHeight);
        }
        var shot=new Texture2D(2,2,TextureFormat.RGBA32,false);
        shot.LoadImage(File.ReadAllBytes(Path.Combine(dir,"w1-start.png")));
        var mockup=new Texture2D(2,2,TextureFormat.RGBA32,false);
        mockup.LoadImage(File.ReadAllBytes(Path.Combine(output,"reference-1080x2340.png")));
        RenderCheck.Write(shot,plan,map,options,mockup,Path.Combine(dir,"RenderCheck/rendercheck"));
        UnityEngine.Object.DestroyImmediate(mockup);UnityEngine.Object.DestroyImmediate(shot);
    }

    static void ExportShadow(BuildResult built,AssetRegistry registry,string dir)
    {
        Directory.CreateDirectory(dir);
        var b=built.Objects.Single(o=>o.Id=="G03");
        if(!registry.Get(b.RegistryId).IsSprite) b=built.Objects.Single(o=>o.Id=="R8-targ-klodka");
        var entry=registry.Get(b.RegistryId);
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        UnityEngine.Object.DestroyImmediate(source); source=W1SpriteVariants.Load(entry,true);
        int pad=W1StallShadow.Padding,w=source.width+2*pad,h=source.height+2*pad;
        var obj=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var shade=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var objectPixels=new Color[w*h];var shadowPixels=new Color[w*h];
        var sr=built.Root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.name==b.Id+" ContactShadow");
        var sprite=sr.sprite;var texture=sprite.texture;
        float upp=(float)registry.UnitsPerPixel(entry);
        for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            int sx=x-pad,sy=y-pad;
            if(sx>=0&&sx<source.width&&sy>=0&&sy<source.height) objectPixels[y*w+x]=source.GetPixel(sx,sy);
            var world=b.Anchor+new Vector2((sx+.5f-(float)entry.PivotX*source.width)*upp,(sy+.5f-(float)entry.PivotY*source.height)*upp);
            var local=sr.transform.InverseTransformPoint(world);
            float tx=local.x*sprite.pixelsPerUnit+sprite.pivot.x,ty=local.y*sprite.pixelsPerUnit+sprite.pivot.y;
            if(tx>=0&&tx<sprite.rect.width&&ty>=0&&ty<sprite.rect.height)
                shadowPixels[y*w+x]=texture.GetPixelBilinear((tx+sprite.rect.x)/texture.width,(ty+sprite.rect.y)/texture.height)*sr.color;
        }
        obj.SetPixels(objectPixels);obj.Apply();shade.SetPixels(shadowPixels);shade.Apply();
        string spritePath=Path.Combine(dir,"stragan.png"),shadowPath=Path.Combine(dir,"stragan_shadow.png");
        File.WriteAllBytes(spritePath,obj.EncodeToPNG());File.WriteAllBytes(shadowPath,shade.EncodeToPNG());
        var options=new ShadowContactOptions { hasPivot=true,pivot=new ShadowPixelPoint(pad+221,pad+245,"kotwica lady"), contactPoints=new[]{new ShadowPixelPoint(pad+95,pad+293,"lewa podpora lady"),new ShadowPixelPoint(pad+304,pad+372,"prawa podpora lady")} };
        if(W1GroundContact.Enabled(entry))
        {
            var points=(JArray)entry.Metadata["kontakt_r8"]["probki"];
            var low=points.OrderBy(v=>(float)v[1]).First();
            options=new ShadowContactOptions { hasPivot=true,pivot=new ShadowPixelPoint(pad+(int)low[0],pad+source.height-1-(int)low[1],"podstawa tabliczki"),
                contactPoints=points.Where((v,i)=>i%System.Math.Max(1,points.Count/4)==0).Select(v=>new ShadowPixelPoint(pad+(int)v[0],pad+source.height-1-(int)v[1],"zmierzona podstawa")).ToArray() };
        }
        ShadowContactBatch.Run(new[]{new ShadowContactPair("stragan",spritePath,shadowPath)},Path.Combine(dir,"ShadowContact"),options);
        File.WriteAllText(Path.Combine(dir,"shadow-transform.json"),JObject.FromObject(new {
            anchor=new[]{b.Anchor.x,b.Anchor.y},opacity=sr.color.a,shadowPosition=new[]{sr.transform.position.x,sr.transform.position.y},
            shadowScale=new[]{sr.transform.localScale.x,sr.transform.localScale.y},spritePivot=new[]{sprite.pivot.x,sprite.pivot.y},spriteCanvas=new[]{sprite.rect.width,sprite.rect.height},
            export="sprite i rzeczywisty SpriteRenderer cienia, próbka w tej samej siatce pikseli oryginału +24 px padding; bez zmiany alfy"
        }).ToString());
        foreach(var t in new[]{obj,shade,source}) UnityEngine.Object.DestroyImmediate(t);
    }

    static void Reports()
    {
        foreach(string frame in new[]{"after"})
        {
            string dir=Path.Combine(output,frame);
            var report=JObject.Parse(File.ReadAllText(Path.Combine(dir,"renderchek.json")));
            CheckSavedRender(report,dir);
            var regions=new List<ZoomSheetRegion>();
            foreach(var b in report["obiekty"].Where(o=>new[]{"budynek","grzadka","npc","mebel"}.Contains((string)o["Type"])))
            {
                var rect=(JArray)b["bounds_px"];
                regions.Add(new ZoomSheetRegion { id=(string)b["Id"],x=(int)rect[0],y=(int)rect[1],w=(int)rect[2],h=(int)rect[3] });
            }
            foreach(var label in report["kontrole"].Where(c=>(string)c["rule"]=="etykieta-uklad"))
            {
                var rect=label["bounds_px"] as JArray;
                // Historical reporter did not expose capsule bounds; reconstruct its documented 64 px height.
                if(rect==null)
                {
                    string id=(string)label["id"];
                    if(id!="LABEL_GH") continue;
                    rect=new JArray((int)((float)label["x"]-270),(int)((float)label["y"]-32),540,64);
                }
                regions.Add(new ZoomSheetRegion { id=(string)label["id"],x=(int)rect[0],y=(int)rect[1],w=(int)rect[2],h=(int)rect[3] });
            }
            File.WriteAllText(Path.Combine(dir,"regions.json"),JObject.FromObject(new { regions }).ToString());
            ZoomSheetBatch.Run(new[]{Path.Combine(dir,"w1-start-etykiety.png")},Path.Combine(dir,"ZoomSheet"),regions.ToArray(),ZoomSheetDeviceProfile.Defaults(),new ZoomSheetFocus(),new ZoomSheetOptions());
        }
        string baseline="Assets/Editor/Quality/DepthRule/depth-baseline.json";
        DepthAudit.Run(Directory.GetCurrentDirectory(),Path.Combine(output,"after/DepthRule"),baseline);

    }
}
