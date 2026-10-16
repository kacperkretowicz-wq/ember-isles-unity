using Ember.Quality.DepthRule;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.SceneBuild
{
    // One loop iteration in batchmode: plan + registry -> PlanSceneBuilder (preview scene) -> renders 1080x2340
    // -> pixel checks with positions on the image -> JSON for Tools/SceneLoop. Never saves a scene or touches production.
    // Unity: -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Out <dir> [-w1Plan p] [-w1Registry r] [-w1Fixes poprawki.json]
    public static class W1LoopRunner
    {
        public const int Width=1080, Height=2340;
        // Safe world band of the start frame (iPhone 390x844 pt, ARCHITEKTURA §16a): y 115..734 pt.
        public const float SafeTop=115f/844f, SafeBottom=(844f-734f)/844f;
        // Mockup v3 start: house ~778 px wide at 1080 px (review/makieta-v3-start.png).
        public const float MockupHouseWidthPx=778f;

        public sealed class Check
        {
            public string rule, id, message, kadr=""; public bool pass; public float x=-1, y=-1; public double value;
        }
        sealed class Frame { public string name; public Vector2 center; public float size; }

        public static void Run()
        {
            int code;
            try { code=Execute(Args()); }
            catch(Exception e) { Debug.LogError("W1Loop failed: "+e); code=2; }
            EditorApplication.Exit(code);
        }

        static Dictionary<string,string> Args()
        {
            var a=Environment.GetCommandLineArgs(); var d=new Dictionary<string,string>();
            for(int i=0;i<a.Length-1;i++) if(a[i].StartsWith("-w1")) d[a[i].Substring(3)]=a[i+1];
            return d;
        }

        public static int Execute(Dictionary<string,string> args,Action<BuildResult,ScenePlan,AssetRegistry,Camera,Texture2D,string> reviewCapture=null)
        {
            string outDir=args.TryGetValue("Out",out var o)?o:throw new ArgumentException("-w1Out required");
            string planPath=args.TryGetValue("Plan",out var p)?p:W1StartComposition.PlanPath, registryPath=args.TryGetValue("Registry",out var r)?r:W1StartComposition.RegistryPath;
            Directory.CreateDirectory(outDir);
            var fixes=args.TryGetValue("Fixes",out var f)&&File.Exists(f)?JObject.Parse(File.ReadAllText(f)):new JObject();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var registry=AssetRegistry.Parse(File.ReadAllText(registryPath));
            string planJson=File.ReadAllText(planPath);
            var lint=PlanLogicValidator.Validate(planJson,registry);
            var plan=ScenePlan.Parse(planJson);
            var settings=ScriptableObject.CreateInstance<PlanGridSettings>();
            settings.tileWidth=(float)registry.TileWidth; settings.tileHeight=(float)registry.TileHeight; settings.calibrated=true;
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1,Preview=true };
            bool legacy=args.TryGetValue("Legacy",out var legacyArg)&&legacyArg=="true";
            if(!legacy) W1StartComposition.Configure(options);
            foreach(var prop in (fixes["cien_alfa"] as JObject)?.Properties()??Enumerable.Empty<JProperty>()) options.ShadowAlphaOverride[prop.Name]=(double)prop.Value;
            var built=PlanSceneBuilder.Build(plan,settings,registry,options);
            var grid=settings.ToGrid();
            // Without a player loop tick the sorting-group data is stale; Camera.Render would ignore the feet order.
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();

            var cam=new GameObject("W1 Camera").AddComponent<Camera>();
            cam.orthographic=true; cam.clearFlags=CameraClearFlags.SolidColor; cam.nearClipPlane=.1f; cam.farClipPlane=100;
            var outside=AssetRegistry.ParseColor(registry.Entries.FirstOrDefault(e=>e.Role=="teren")?.StyleText("kolor_poza","#A2C970")??"#A2C970");
            cam.backgroundColor=new Color((float)outside[0],(float)outside[1],(float)outside[2],1);

            float margin=(float?)fixes["margines_kadru_u"]??.18f;
            var required=built.Objects.Where(b=>IsRequired(b)).ToList();
            var grassColors=GrassColors(registry);
            Frame start;
            if(legacy) start=OptimizeVertical(cam,FrameStart(required,margin),required,margin,grassColors);
            else
            {
                var frame=W1StartComposition.Frame(required,margin);
                start=new Frame { name="start",center=frame.center,size=frame.size };
            }
            var whole=FrameWhole(built,grid,plan);
            var checks=new List<Check>();

            // Final frames.
            var startShot=Render(cam,start);
            if(!legacy)
            {
                var visibility=W1StallVisibility.Measure(built,registry,cam,startShot,Path.Combine(outDir,"stragan-izolowany.png"),plan.Objects.Any(o=>o.Id=="G03"&&o.State=="zamkniete")?"R8-targ-klodka":"G03");
                checks.Add(new Check { rule="stragan-widocznosc",id="G03",kadr="start",pass=visibility.Pass,value=visibility.visibleFraction,
                    message=$"Stragan W4: {visibility.opaquePixels} pikseli kryjących, {visibility.obscuredPixels} zasłoniętych; cały w kadrze: {visibility.inFrame}" });
                File.WriteAllText(Path.Combine(outDir,"stragan-widocznosc.json"),JsonConvert.SerializeObject(visibility,Formatting.Indented));
            }
            reviewCapture?.Invoke(built,plan,registry,cam,startShot,outDir);
            checks.AddRange(AnalyzeDrawOrder(cam,built,startShot));
            var wholeShot=Render(cam,whole);
            File.WriteAllBytes(Path.Combine(outDir,"w1-start.png"),startShot.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(outDir,"w1-calosc.png"),wholeShot.EncodeToPNG());
            var plotBounds=built.PlotBounds;
            var plotFrame=new Frame { name="dzialka",center=plotBounds.center,size=Mathf.Max((plotBounds.size.x+3)/1.5f/2,(plotBounds.size.y+3)/2) };
            var plotShot=RenderSized(cam,plotFrame,1800,1200);
            File.WriteAllBytes(Path.Combine(outDir,"w1-dzialka.png"),plotShot.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(plotShot);

            // Diagnostic frame: standing visuals hidden, so shadows, paths and fence rails can be measured on the ground.
            var visuals=built.Root.GetComponentsInChildren<SpriteRenderer>(true).Where(sr=>sr.name=="Visuals"||sr.name=="Soil").ToList();
            foreach(var v in visuals) v.enabled=false;
            var diag=Render(cam,start);
            var plotDiag=RenderSized(cam,plotFrame,1800,1200);
            File.WriteAllBytes(Path.Combine(outDir,"diag-cienie-dzialka.png"),plotDiag.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(plotDiag);
            var shadows=built.Root.GetComponentsInChildren<SpriteRenderer>(true).Where(sr=>sr.name.EndsWith("ContactShadow")).ToList();
            foreach(var s in shadows) s.enabled=false;
            var bare=Render(cam,start);
            var plotBare=RenderSized(cam,plotFrame,1800,1200);
            File.WriteAllBytes(Path.Combine(outDir,"diag-grunt-dzialka.png"),plotBare.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(plotBare);
            var wholeBare=Render(cam,whole);
            // Paths-only frames: posts, stakes and rails standing next to a path are occlusion, not a gap.
            var standing=built.Root.GetComponentsInChildren<SpriteRenderer>(true).Where(sr=>sr.enabled&&(sr.name.IndexOf("post",StringComparison.OrdinalIgnoreCase)>=0||sr.name.IndexOf("stake",StringComparison.OrdinalIgnoreCase)>=0)).ToList();
            var rails=built.Root.GetComponentsInChildren<MeshRenderer>(true).Where(mr=>mr.enabled&&mr.name.StartsWith("Rail")).ToList();
            foreach(var x in standing) x.enabled=false; foreach(var x in rails) x.enabled=false;
            var pathsOnly=Render(cam,start);
            var wholePathsOnly=Render(cam,whole);
            foreach(var x in standing) x.enabled=true; foreach(var x in rails) x.enabled=true;
            foreach(var s in shadows) s.enabled=true;
            foreach(var v in visuals) v.enabled=true;
            File.WriteAllBytes(Path.Combine(outDir,"diag-bez-obiektow.png"),diag.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(outDir,"diag-sciezki.png"),pathsOnly.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(outDir,"diag-sciezki-calosc.png"),wholePathsOnly.EncodeToPNG());

            Framing(checks,cam,start,required,registry);
            Shadows(checks,cam,start,built,diag,bare,registry);
            Contact(checks,cam,start,built,registry,grid,plan);
            PathPixels(checks,cam,start,built,pathsOnly,registry,"start");
            PathPixels(checks,cam,whole,built,wholePathsOnly,registry,"calosc");
            FenceRails(checks,cam,whole,built,wholeBare,registry,plan,grid);
            Labels(checks,cam,start,built,plan,grid);
            EmptyGrass(checks,startShot,grassColors,start);

            var report=new JObject
            {
                ["plan"]=planPath, ["rejestr"]=registryPath, ["obraz"]="w1-start.png", ["calosc"]="w1-calosc.png",
                ["srodowisko"]=JObject.FromObject(new { unity=Application.unityVersion, grafika=SystemInfo.graphicsDeviceType.ToString(), batchmode=Application.isBatchMode, czas_utc=DateTime.UtcNow.ToString("O"), scena="niezapisany podgląd" }),
                ["wspolrzedne"]="piksele od lewego górnego rogu obrazu 1080x2340",
                ["safe_band_px"]=new JArray(Mathf.Round(SafeTop*Height),Mathf.Round((1-SafeBottom)*Height)),
                ["nakladki"]=(JToken)(JObject.Parse(planJson)["layout_ogrodu"]?["nakladki"])??new JArray(),
                ["kadr_start"]=JObject.FromObject(new { srodek=new[]{start.center.x,start.center.y}, ortho=start.size, skala_wzgledem_makiety=HouseScale(cam,start,built) }),
                ["kadr_calosc"]=JObject.FromObject(new { srodek=new[]{whole.center.x,whole.center.y}, ortho=whole.size }),
                ["kadr_dzialka"]=JObject.FromObject(new { srodek=new[]{plotFrame.center.x,plotFrame.center.y}, ortho=plotFrame.size, width=1800, height=1200 }),
                ["walidator"]=JObject.Parse(lint.ToJson()),
                ["ostrzezenia_budowy"]=JArray.FromObject(options.Warnings),
                ["kompozycja"]=new JObject { ["tryb"]=legacy?"W1 historyczny":"W1-r7 / W4 zachód",["mapa_v3_zmieniona"]=false,["sciezki_zmienione"]=true,["stragan_kotwica_override"]=legacy?null:JArray.FromObject(new[]{W1StartComposition.StallAnchor.x,W1StartComposition.StallAnchor.y}),["walidator_planu_zakres"]="pochodna kompozycja W1-r7 — identyczna dla budowy i lint; kanoniczne PlanSceny tylko odczyt",["znany_brak"]="Podgląd niescalony z produkcją; nowy stragan W4 podłączony, odbiór właściciela oczekuje." },
                ["kontrole"]=JArray.FromObject(checks),
                ["pass"]=checks.All(c=>c.pass)&&lint.Pass,
                ["fail"]=checks.Count(c=>!c.pass)+lint.Fails.Count(),
                ["obiekty"]=JArray.FromObject(built.Objects.Select(b=>new { b.Id,b.Type,b.RegistryId,b.Name,px=Px(cam,start,b.Anchor), bounds_px=PxRect(cam,start,b.Visual), b.ShadowAlpha, shadow_px=b.ShadowSize==Vector2.zero?null:PxRect(cam,start,new Bounds(b.ShadowCenter,b.ShadowSize)) }))
            };
            File.WriteAllText(Path.Combine(outDir,"renderchek.json"),report.ToString(Formatting.Indented));
            Debug.Log($"W1Loop: {checks.Count(c=>c.pass)} PASS, {checks.Count(c=>!c.pass)} FAIL render; walidator {lint.Fails.Count()} FAIL -> {outDir}");
            foreach(var tex in new[]{startShot,wholeShot,diag,bare,wholeBare,pathsOnly,wholePathsOnly}) UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(settings);
            return 0;
        }

        static bool IsRequired(BuiltObject b)=>b.Id=="R8-targ-klodka"||b.Type=="budynek"||b.Type=="grzadka"||b.Type=="mebel"||b.Type=="npc";

        // Start frame: mockup scale (house ~778 px) unless the required objects do not fit the safe band; then zoom out just enough.
        static Frame FrameStart(List<BuiltObject> required,float margin)
        {
            var b=required[0].Visual; foreach(var o in required.Skip(1)) b.Encapsulate(o.Visual);
            var house=required.FirstOrDefault(o=>o.Id=="G01");
            float aspect=Width/(float)Height, band=1-SafeTop-SafeBottom;
            float mockSize=house==null?b.size.y:house.Visual.size.x/(MockupHouseWidthPx/Width)/aspect/2;
            float needW=(b.size.x+2*margin)/aspect/2, needH=(b.size.y+2*margin)/band/2;
            float size=Mathf.Max(mockSize,needW,needH);
            // Centre horizontally on the content; vertically put the content in the middle of the safe band.
            float h=size*2, bandCenter=(SafeBottom+(1-SafeTop))/2;
            var center=new Vector2(b.center.x,b.center.y-(bandCenter-.5f)*h);
            return new Frame { name="start",center=center,size=size };
        }
        static Frame FrameWhole(BuildResult built,Grid grid,ScenePlan plan)
        {
            var b=built.PlotBounds; float aspect=Width/(float)Height;
            float size=Mathf.Max((b.size.x+3f)/aspect/2,(b.size.y+3f)/2);
            return new Frame { name="calosc",center=b.center,size=size };
        }

        static Texture2D Render(Camera cam,Frame frame,int downscale=1)
        {
            return RenderSized(cam,frame,Width/downscale,Height/downscale);
        }
        static Texture2D RenderSized(Camera cam,Frame frame,int w,int h)
        {
            cam.transform.position=new Vector3(frame.center.x,frame.center.y,-10); cam.orthographicSize=frame.size;
            var msaa=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32) { antiAliasing=4 };
            var plain=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            var prev=RenderTexture.active; var prevTarget=cam.targetTexture;
            try
            {
                cam.targetTexture=msaa; cam.aspect=w/(float)h; cam.Render();
                Graphics.Blit(msaa,plain); RenderTexture.active=plain;
                var tex=new Texture2D(w,h,TextureFormat.RGBA32,false); tex.ReadPixels(new Rect(0,0,w,h),0,0); tex.Apply();
                return tex;
            }
            finally
            {
                cam.targetTexture=prevTarget; RenderTexture.active=prev;
                msaa.Release(); plain.Release();
                UnityEngine.Object.DestroyImmediate(msaa); UnityEngine.Object.DestroyImmediate(plain);
            }
        }

        public static Texture2D Capture(Camera cam)=>Render(cam,new Frame { name="start",center=cam.transform.position,size=cam.orthographicSize });

        // World -> pixel with the frame's camera; returned as top-left origin for people and PIL.
        static Vector2 PxBL(Frame f,Vector2 w)
        {
            float h=f.size*2, wdt=h*Width/Height;
            return new Vector2((w.x-f.center.x)/wdt*Width+Width/2f,(w.y-f.center.y)/h*Height+Height/2f);
        }
        static float[] Px(Camera cam,Frame f,Vector2 w) { var p=PxBL(f,w); return new[]{Mathf.Round(p.x),Mathf.Round(Height-p.y)}; }
        static float[] PxRect(Camera cam,Frame f,Bounds b)
        {
            var a=PxBL(f,b.min); var c=PxBL(f,b.max);
            return new[]{Mathf.Round(a.x),Mathf.Round(Height-c.y),Mathf.Round(c.x-a.x),Mathf.Round(c.y-a.y)};
        }
        static double HouseScale(Camera cam,Frame f,BuildResult built)
        {
            var house=built.Objects.FirstOrDefault(o=>o.Id=="G01"); if(house==null) return 0;
            return Math.Round((PxBL(f,house.Visual.max).x-PxBL(f,house.Visual.min).x)/MockupHouseWidthPx,3);
        }
        static void Add(List<Check> list,string rule,string id,bool pass,string message,Frame f=null,Vector2? world=null,double value=0)
        {
            var c=new Check { rule=rule,id=id,pass=pass,message=message,value=value,kadr=f?.name??"" };
            if(f!=null&&world.HasValue) { var p=PxBL(f,world.Value); c.x=Mathf.Round(p.x); c.y=Mathf.Round(Height-p.y); }
            list.Add(c);
        }

        // L2: compare the captured scene with the same scene ordered by its measured ground anchors.
        // Keeping all objects in both frames preserves alpha blending at sprite edges and contact shadows.
        public static List<Check> AnalyzeDrawOrder(Camera cam,BuildResult built,Texture2D full)
        {
            var f=new Frame { name="start",center=cam.transform.position,size=cam.orthographicSize };
            var checks=new List<Check>();
            var groups=built.Root.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true).ToDictionary(g=>g.name,g=>g);
            var previous=groups.Values.ToDictionary(g=>g,g=>g.sortingOrder);
            Texture2D expected=null;
            try
            {
                foreach(var o in built.Objects.Where(b=>groups.ContainsKey(b.Id))) SceneDepth.Actor(groups[o.Id],o.GroundY??o.Anchor.y);
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                expected=Render(cam,f);
            }
            finally
            {
                foreach(var pair in previous) SceneDepth.Restore(pair.Key,pair.Value);
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            }
            try
            {
                foreach(var o in built.Objects.Where(b=>b.RegistryId!=null&&groups.ContainsKey(b.Id)))
                {
                    var a=PxBL(f,o.Visual.min); var b=PxBL(f,o.Visual.max);
                    if(b.x<0||a.x>Width||b.y<0||a.y>Height) continue;
                    int x0=Mathf.Clamp(Mathf.FloorToInt(a.x),0,Width-1),x1=Mathf.Clamp(Mathf.CeilToInt(b.x),0,Width-1),y0=Mathf.Clamp(Mathf.FloorToInt(a.y),0,Height-1),y1=Mathf.Clamp(Mathf.CeilToInt(b.y),0,Height-1);
                    int bad=0,mask=0; double sx=0,sy=0;
                    float Diff(Color p,Color q)=>Mathf.Max(Mathf.Abs(p.r-q.r),Mathf.Abs(p.g-q.g),Mathf.Abs(p.b-q.b));
                    for(int y=y0;y<=y1;y+=2) for(int x=x0;x<=x1;x+=2)
                    {
                        mask++;
                        if(Diff(expected.GetPixel(x,y),full.GetPixel(x,y))>.08f) { bad++; sx+=x; sy+=y; }
                    }
                    bool ok=bad<=6;
                    var c=new Check { rule="kolejnosc",id=o.Id,pass=ok,kadr=f.name,value=mask==0?0:bad/(double)mask,
                        message=ok?$"{o.Name}: obraz zgodny z kolejnością stóp":$"{o.Name}: obraz różni się od kolejności stóp ({bad} próbek) — błąd sortowania L2" };
                    if(!ok) { c.x=Mathf.Round((float)(sx/bad)); c.y=Mathf.Round(Height-(float)(sy/bad)); }
                    checks.Add(c);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(expected); }
            return checks;
        }

        static void Framing(List<Check> checks,Camera cam,Frame f,List<BuiltObject> required,AssetRegistry registry)
        {
            foreach(var o in required)
            {
                var a=PxBL(f,o.Visual.min); var b=PxBL(f,o.Visual.max);
                bool inside=a.x>=0&&b.x<=Width&&a.y>=SafeBottom*Height&&b.y<=(1-SafeTop)*Height;
                Add(checks,"kadr",o.Id,inside,inside?$"{o.Name} w całości w kadrze i poza HUD/dokiem":$"{o.Name} wychodzi poza kadr albo pod HUD/dok",f,o.Visual.center);
            }
            var house=required.FirstOrDefault(o=>o.Id=="G01");
            if(house!=null)
            {
                double s=(PxBL(f,house.Visual.max).x-PxBL(f,house.Visual.min).x)/MockupHouseWidthPx;
                Add(checks,"skala-kadru","G01",s>=.98&&s<=1.02,$"dom {s*MockupHouseWidthPx:0} px szerokości = {s:0.00}× makiety (778 px)",f,house.Visual.center,s);
            }
        }

        static float Luma(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b;
        static Color At(Texture2D t,Vector2 bl)=>t.GetPixel(Mathf.Clamp(Mathf.FloorToInt(bl.x),0,t.width-1),Mathf.Clamp(Mathf.FloorToInt(bl.y),0,t.height-1));
        static bool In(Vector2 p)=>p.x>=1&&p.y>=1&&p.x<Width-1&&p.y<Height-1;

        // L3: shadow visible on the ground (with objects hidden) and covering the middle 70% of the object's bottom.
        static void Shadows(List<Check> checks,Camera cam,Frame f,BuildResult built,Texture2D diag,Texture2D bare,AssetRegistry registry)
        {
            foreach(var o in built.Objects.Where(o=>o.ShadowSize!=Vector2.zero))
            {
                var c=PxBL(f,o.ShadowCenter); if(!In(c)) continue;
                var profile=registry.Get(o.RegistryId);
                if(profile!=null&&W1GroundContact.Enabled(profile))
                {
                    var p=profile.Metadata["kontakt_r8"]["probki"] as JArray;
                    float upp=(float)registry.UnitsPerPixel(profile);var values=new List<float>();
                    foreach(var sample in p.Where((v,i)=>i%8==0))
                    {
                        var w=o.Anchor+new Vector2((float)sample[0]-(float)profile.PivotX*profile.PixelW,(float)sample[1]-(float)profile.PivotY*profile.PixelH)*upp;
                        var at=PxBL(f,w);if(!In(at))continue;float l0=Luma(At(bare,at));
                        if(l0>.02f)values.Add((l0-Luma(At(diag,at)))/l0);
                    }
                    double median=values.Count==0?0:values.OrderBy(v=>v).ElementAt(values.Count/2);
                    Add(checks,"cien-widoczny",o.Id,median>=.08,$"cień kontaktowy: mediana przyciemnienia próbek podstawy {median:P1}",f,o.ShadowCenter,median);
                    continue;
                }
                // Mean luminance drop inside the inner 60% of the ellipse versus the same pixels without shadow.
                var drops=new List<float>(); var sz=o.ShadowSize;
                for(int i=-4;i<=4;i++) for(int j=-2;j<=2;j++)
                {
                    var w=o.ShadowCenter+new Vector2(sz.x*.3f*i/4f,sz.y*.3f*j/2f); var p=PxBL(f,w); if(!In(p)) continue;
                    float l0=Luma(At(bare,p)),l1=Luma(At(diag,p)); if(l0>.02f) drops.Add((l0-l1)/l0);
                }
                float drop=drops.Count==0?0:drops.OrderBy(x=>x).ElementAt(drops.Count/2);
                bool visible=drop>=.08f;
                Add(checks,"cien-widoczny",o.Id,visible,visible?$"cień {o.Name}: spadek jasności {drop:P0} (alfa {o.ShadowAlpha:0.00})":$"cień {o.Name} za słaby na trawie: spadek {drop:P0} < 8% (alfa {o.ShadowAlpha:0.00})",f,o.ShadowCenter,drop);
                bool tall=sz.y>=registry.ShadowMinHeight-1e-4;
                if(!tall) Add(checks,"cien-wysokosc",o.Id,false,$"cień {o.Name} niższy niż {registry.ShadowMinHeight} u",f,o.ShadowCenter,sz.y);
            }
        }

        // L3/L1: the lowest opaque pixel of each sprite touches its ground point (pivot from registry is right) and
        // the shadow ellipse covers the middle 70% of that bottom edge.
        static void Contact(List<Check> checks,Camera cam,Frame f,BuildResult built,AssetRegistry registry,Grid grid,ScenePlan plan)
        {
            var cache=new Dictionary<string,Texture2D>();
            foreach(var o in built.Objects.Where(b=>b.RegistryId!=null))
            {
                var e=registry.Get(o.RegistryId); if(e==null||!e.IsSprite) continue;
                if(!cache.TryGetValue(e.Sprite,out var tex)) { tex=new Texture2D(2,2); UnityEngine.Object.DestroyImmediate(tex); tex=W1SpriteVariants.Load(e,built.Root.GetComponentsInChildren<SpriteRenderer>().Any(sr=>sr.name=="Illustrated path surface")); cache[e.Sprite]=tex; }
                // Lowest opaque row and its horizontal extent (bottom band 6% of alpha height).
                int bottom=-1; for(int y=0;y<tex.height&&bottom<0;y++) for(int x=0;x<tex.width;x++) if(tex.GetPixel(x,y).a>.5f) { bottom=y; break; }
                int band=Mathf.Max(2,Mathf.RoundToInt(e.AlphaH*.06f)); int minX=tex.width,maxX=-1;
                for(int y=bottom;y<bottom+band&&y<tex.height;y++) for(int x=0;x<tex.width;x++) if(tex.GetPixel(x,y).a>.5f) { minX=Math.Min(minX,x); maxX=Math.Max(maxX,x); }
                float upp=(float)registry.UnitsPerPixel(e);
                // World position of canvas pixel (px,py): anchor + (px - pivot) * upp.
                Vector2 W(float px,float py)=>o.Anchor+new Vector2((px-(float)e.PivotX*tex.width)*upp*(e.PixelW/(float)tex.width),(py-(float)e.PivotY*tex.height)*upp*(e.PixelH/(float)tex.height));
                var low=W((minX+maxX)/2f,bottom);
                float expectedY=e.Anchor=="stopy"?o.Anchor.y:o.Anchor.y-(float)((e.BaseW+e.BaseH)/4*registry.TileHeight);
                float dy=low.y-expectedY;
                bool ok=e.Anchor=="stopy"?Mathf.Abs(dy)<=.08f:dy<=.12f&&dy>=-.2f;
                Add(checks,"kontakt",o.Id,ok,ok?$"{o.Name}: spód rysunku na ziemi (odchyłka {dy:+0.00;-0.00} u)":dy>0?$"{o.Name} WISI: spód rysunku {dy:0.00} u nad punktem podstawy":$"{o.Name} wbity: spód {-dy:0.00} u poniżej podstawy",f,low,dy);
                if(o.ShadowSize!=Vector2.zero)
                {
                    if(W1GroundContact.Enabled(e))
                    {
                        var shadow=built.Root.GetComponentsInChildren<SpriteRenderer>().Single(sr=>sr.name==o.Id+" ContactShadow");
                        float covered=W1GroundContact.Coverage(shadow,registry,e,o.Anchor);
                        Add(checks,"lewitacja-kontakt",o.Id,covered>=.98f,$"kontakt alfy cień–podstawa {covered:P1}",f,low,covered);
                        var depth=built.Root.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>().Single(g=>g.name==o.Id);
                        float foot=o.Anchor.y+W1GroundContact.FootOffset(registry,e);
                        Add(checks,"lewitacja-sortowanie",o.Id,depth.sortingOrder==PlanSceneBuilder.DepthOrder(foot),"sortingOrder według zmierzonej podstawy Y",f,low,depth.sortingOrder);
                        continue;
                    }
                    float w=(maxX-minX)*upp*(e.PixelW/(float)tex.width);
                    // Bottom edge of tall objects can be a single post; use the wider of bottom band and base diagonal.
                    float needed=Mathf.Max(w,(float)((e.BaseW+e.BaseH)/2*registry.TileWidth))*.7f;
                    float lowCenter=W((minX+maxX)/2f,bottom).x;
                    bool covers=o.ShadowSize.x>=needed&&Mathf.Abs(lowCenter-o.ShadowCenter.x)<=(o.ShadowSize.x-needed)/2+.05f;
                    Add(checks,"cien-pokrycie",o.Id,covers,covers?$"cień {o.Name} obejmuje środkowe 70% podstawy":$"cień {o.Name} za wąski/przesunięty: {o.ShadowSize.x:0.00} u, potrzeba {needed:0.00} u",f,o.ShadowCenter,o.ShadowSize.x/Math.Max(needed,1e-3));
                }
            }
        }

        // L4: every path edge is continuous in the rendered colour (objects hidden, so only the ground decides).
        public static List<Check> AnalyzePathPixels(Camera cam,BuildResult built,Texture2D ground,AssetRegistry registry)
        {
            var checks=new List<Check>();
            PathPixels(checks,cam,new Frame { name="start",center=cam.transform.position,size=cam.orthographicSize },built,ground,registry,"start");
            return checks;
        }
        static void PathPixels(List<Check> checks,Camera cam,Frame f,BuildResult built,Texture2D bare,AssetRegistry registry,string frameName)
        {
            var pathEntry=registry.Entries.First(e=>e.Role=="proceduralny"&&e.Types.Contains("sciezka"));
            var c=AssetRegistry.ParseColor(pathEntry.StyleText("kolor","#EAD8AE")); var target=new Color((float)c[0],(float)c[1],(float)c[2]);
            int index=0;
            foreach(var poly in built.PathPolygons)
            {
                index++; if(poly.Length!=4) continue;
                // Centre line of the ribbon between the midpoints of its two short sides.
                var a=(poly[0]+poly[3])/2; var b=(poly[1]+poly[2])/2;
                int samples=0,hits=0; Vector2 firstMiss=Vector2.zero; bool missed=false;
                int steps=Math.Max(1,Mathf.CeilToInt(Vector2.Distance(PxBL(f,a),PxBL(f,b))*2));
                bool Matches(Vector2 p)
                {
                    // One-pixel raster tolerance; graph validation still checks exact endpoints and junctions.
                    for(int dx=-1;dx<=1;dx++) for(int dy=-1;dy<=1;dy++)
                    {
                        var px=At(bare,p+new Vector2(dx,dy));
                        if(W1PathSurface.Matches(px)||Mathf.Max(Mathf.Abs(px.r-target.r),Mathf.Abs(px.g-target.g),Mathf.Abs(px.b-target.b))<=.06f) return true;
                    }
                    return false;
                }
                for(int i=0;i<steps;i++)
                {
                    var w=Vector2.Lerp(a,b,(i+.5f)/steps); var p=PxBL(f,w); if(!In(p)) continue; samples++;
                    if(Matches(p)) hits++;
                    else if(!missed) { missed=true; firstMiss=w; }
                }
                if(samples<5) continue;
                bool ok=hits==samples;
                Add(checks,"sciezka-ciagla",frameName+"/"+index,ok,ok?"ścieżka ciągła w kolorze":$"przerwa ścieżki: {samples-hits}/{samples} próbek poza kolorem drogi",f,ok?(Vector2?)Vector2.Lerp(a,b,.5f):firstMiss,hits/(double)samples);
                bool wide=true; int widthSamples=0;
                foreach(float t in new[]{.2f,.5f,.8f}) foreach(float side in new[]{.15f,.85f})
                {
                    var w=Vector2.Lerp(Vector2.Lerp(poly[0],poly[1],t),Vector2.Lerp(poly[3],poly[2],t),side);
                    var p=PxBL(f,w); if(!In(p)) continue;
                    widthSamples++; if(!Matches(p)) wide=false;
                }
                if(widthSamples>0) Add(checks,"sciezka-szeroka",frameName+"/"+index,wide,wide?"kolor wypełnia co najmniej środkowe 70% szerokości drogi z planu":"ścieżka zwężona względem obrysu z planu",f,Vector2.Lerp(a,b,.5f),widthSamples);
            }
        }

        // L5: rails are continuous along the fence except at gate openings (checked on the whole-plot frame).
        static void FenceRails(List<Check> checks,Camera cam,Frame f,BuildResult built,Texture2D bare,AssetRegistry registry,ScenePlan plan,Grid grid)
        {
            var fence=registry.Entries.First(e=>e.Role=="proceduralny"&&e.Types.Contains("granica"));
            var col=AssetRegistry.ParseColor(fence.StyleText("kolor","#AD7B4C")); var target=new Color((float)col[0],(float)col[1],(float)col[2]);
            var rails=(fence.Style?["belki"] as JArray)?.Select(x=>(float)x).ToArray()??new[]{.42f,.78f};
            float postH=(float)(fence.StyleNumber("wysokosc_slupka_dom",.08)*registry.HouseHeight);
            int bad=0,total=0; Vector2 firstBad=Vector2.zero;
            foreach(var s in plan.Fence)
            {
                Vector2 a=PlanSceneBuilder.W(grid,s.A),b=PlanSceneBuilder.W(grid,s.B);
                for(int i=1;i<4;i++)
                {
                    var w=Vector2.Lerp(a,b,i/4f)+new Vector2(0,rails[rails.Length-1]*postH); var p=PxBL(f,w); if(!In(p)) continue; total++;
                    // Rail or its outline within 2 px (rails are thin at the whole-plot zoom).
                    bool rail=false;
                    for(int dx=-2;dx<=2&&!rail;dx++) for(int dy=-2;dy<=2&&!rail;dy++)
                    {
                        var px=At(bare,p+new Vector2(dx,dy));
                        rail=Mathf.Abs(px.r-target.r)<.12f&&Mathf.Abs(px.g-target.g)<.12f&&Mathf.Abs(px.b-target.b)<.12f||Luma(px)<.3f;
                    }
                    if(!rail) { bad++; if(bad==1) firstBad=w; }
                }
            }
            Add(checks,"plot-ciagly","G10",bad==0&&total>0,bad==0?$"belki płotu ciągłe ({total} próbek, przerwy tylko w bramach)":$"przerwy w belkach płotu: {bad}/{total} próbek",bad==0?null:f,bad==0?(Vector2?)null:firstBad,total==0?0:1-bad/(double)total);
            foreach(var g in plan.Objects.Where(o=>o.Type=="brama"))
            {
                var p=PlanSceneBuilder.W(grid,g.Feet); var near=built.FencePosts.Count==0?99:built.FencePosts.Min(q=>Vector2.Distance(q,p));
                bool onLine=near<=registry.TileWidth*.75f;
                Add(checks,"brama-na-gruncie",g.Id,onLine,onLine?"brama w linii płotu, ścieżka przechodzi przez otwór":"brama odsunięta od płotu",f,p);
            }
        }

        // L8: label anchors stay out of building and stall sprites and out of HUD; they stay on screen.
        static void Labels(List<Check> checks,Camera cam,Frame f,BuildResult built,ScenePlan plan,Grid grid)
        {
            var root=plan.Objects.FirstOrDefault()?.Raw?.Root as JObject;
            foreach(var n in root?["layout_ogrodu"]?["nakladki"]??new JArray())
            {
                var k=n["kotwica"] as JArray; if(k==null) continue;
                var w=PlanSceneBuilder.W(grid,(double)k[0],(double)k[1]); var p=PxBL(f,w);
                bool onScreen=p.x>=0&&p.x<=Width&&p.y>=SafeBottom*Height&&p.y<=(1-SafeTop)*Height;
                var hit=built.Objects.FirstOrDefault(o=>(o.Type=="budynek")&&o.Visual.Contains(new Vector3(w.x,w.y,o.Visual.center.z)));
                bool ok=hit==null;
                Add(checks,"etykieta",(string)n["id"],ok,!ok?$"kotwica etykiety '{(string)n["tekst"]}' na rysunku {hit.Id}":onScreen?$"etykieta '{(string)n["tekst"]}' w kadrze startu":$"etykieta '{(string)n["tekst"]}' poza kadrem startu (widoczna po przesunięciu)",f,w);
            }
        }

        static Color[] GrassColors(AssetRegistry registry)
        {
            var g=registry.Entries.FirstOrDefault(e=>e.Role=="teren"); if(g==null) return Array.Empty<Color>();
            return new[]{g.StyleText("kolor","#ACD276"),g.StyleText("kolor_poza","#A2C970")}.Select(h=>{ var c=AssetRegistry.ParseColor(h); return new Color((float)c[0],(float)c[1],(float)c[2]); }).ToArray();
        }
        // Share of flat (empty) grass inside the safe band.
        static double GrassShare(Texture2D shot,Color[] grass,int step)
        {
            int y0=Mathf.RoundToInt(SafeBottom*shot.height),y1=Mathf.RoundToInt((1-SafeTop)*shot.height),hits=0,total=0;
            for(int y=y0;y<y1;y+=step) for(int x=0;x<shot.width;x+=step)
            {
                var c=shot.GetPixel(x,y); total++;
                foreach(var g in grass) if(Mathf.Abs(c.r-g.r)<.03f&&Mathf.Abs(c.g-g.g)<.03f&&Mathf.Abs(c.b-g.b)<.03f) { hits++; break; }
            }
            return hits/(double)Math.Max(total,1);
        }
        // Keep every required object in the safe band and choose the vertical position with the least empty grass.
        static Frame OptimizeVertical(Camera cam,Frame f,List<BuiltObject> required,float margin,Color[] grass)
        {
            if(grass.Length==0) return f;
            var b=required[0].Visual; foreach(var o in required.Skip(1)) b.Encapsulate(o.Visual);
            float size=f.size, lo=b.max.y+margin-size+2*size*SafeTop, hi=b.min.y-margin+size-2*size*SafeBottom;
            if(hi<lo) return f;
            Frame best=f; double bestShare=double.MaxValue;
            for(int i=0;i<=10;i++)
            {
                var c=new Frame { name=f.name,center=new Vector2(f.center.x,Mathf.Lerp(lo,hi,i/10f)),size=size };
                var low=Render(cam,c,4); double share=GrassShare(low,grass,1); UnityEngine.Object.DestroyImmediate(low);
                if(share<bestShare-1e-4) { bestShare=share; best=c; }
            }
            return best;
        }

        // Empty grass share in the start frame safe band (W0 r2 had ~55%, mockup v3 ~36-39%).
        static void EmptyGrass(List<Check> checks,Texture2D shot,Color[] grass,Frame f)
        {
            if(grass.Length==0) return;
            double share=GrassShare(shot,grass,4);
            Add(checks,"pusta-trawa","kadr",share<=.39,$"pusta trawa {share:P1} kadru startu (cel W1-r2 ≤39%)",null,null,share);
            checks[checks.Count-1].kadr=f.name;
        }
    }
}
