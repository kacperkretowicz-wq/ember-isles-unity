using Ember.Quality.DepthRule;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ember.SceneBuild
{
    public sealed class PlanBuildOptions
    {
        public AssetGate Gate=AssetGate.Final;
        // Preview builds only into an unsaved scene and never apply the plan to production scenes.
        public bool Preview;
        public double GateRoadTiles=3;
        public List<string> Warnings=new List<string>();
        public Dictionary<string,double> ShadowAlphaOverride=new Dictionary<string,double>();
        public Dictionary<string,Vector2> AnchorOverride=new Dictionary<string,Vector2>();
        public bool StallContactProfile;
        public bool ReviewArtwork;
    }

    // What the builder actually placed, in world units. RenderCheck and the loop read this instead of guessing from the plan.
    public sealed class BuiltObject
    {
        public string Id, Type, RegistryId, Name;
        public Vector2 Anchor, ShadowCenter, ShadowSize;
        public Bounds Visual;
        public float ShadowAlpha;
        public float? GroundY;
        public bool Important;
    }
    public sealed class BuildResult
    {
        public GameObject Root;
        public List<BuiltObject> Objects=new List<BuiltObject>();
        public List<Vector2[]> PathPolygons=new List<Vector2[]>();
        public List<Vector2> FencePosts=new List<Vector2>();
        public Bounds PlotBounds;
    }

    public static class PlanSceneBuilder
    {
        public const string Example=ScenePlan.DefaultPath;
        public const int GroundOrder=-5000, SpotOrder=-4600, PathEdgeOrder=-4010, PathOrder=-4000, ShadowOrder=-3990;

        [MenuItem("Tools/Ember/Plan Scene/Build")]
        public static void BuildMenu()
        {
            var settings=Selection.activeObject as PlanGridSettings;
            if(!settings) throw new InvalidOperationException("Select a calibrated PlanGridSettings asset");
            Build(ScenePlan.Parse(File.ReadAllText(Example)),settings);
        }
        [MenuItem("Tools/Ember/Plan Scene/Preview")]
        public static void Preview()
        {
            var p=ScenePlan.Parse(File.ReadAllText(Example));
            var registry=LoadRegistry();
            var problems=p.Objects.Where(o=>o.Draw).Select(o=>registry.Resolve(o,AssetGate.Final)).Where(r=>!r.Ok).Select(r=>r.Error);
            Debug.Log($"Plan: {p.Objects.Count(o=>o.Draw)} objects, {p.Paths.Count} edges, {p.Fence.Count} fence segments; Apply={p.ApplyAllowed}\n"+string.Join("\n",p.Diagnostics.Concat(problems)));
        }
        public static AssetRegistry LoadRegistry(string path=AssetRegistry.DefaultPath)=>AssetRegistry.Parse(File.ReadAllText(path));

        public static GameObject Build(ScenePlan plan,PlanGridSettings settings)=>Build(plan,settings,LoadRegistry(),new PlanBuildOptions()).Root;

        public static BuildResult Build(ScenePlan plan,PlanGridSettings settings,AssetRegistry registry,PlanBuildOptions options)
        {
            if(registry==null) throw new ArgumentNullException(nameof(registry));
            if(!settings.calibrated) throw new InvalidOperationException("Calibrated grid required");
            if(options.Preview)
            {
                if(!string.IsNullOrEmpty(SceneManager.GetActiveScene().path)) throw new InvalidOperationException("Podgląd buduje się tylko w niezapisanej scenie (nie w scenie produkcyjnej)");
            }
            else if(!plan.ApplyAllowed) throw new InvalidOperationException("Plan approval and calibrated grid required");
            if(Math.Abs(settings.tileWidth-registry.TileWidth)>.01*registry.TileWidth||Math.Abs(settings.tileHeight-registry.TileHeight)>.01*registry.TileHeight)
                throw new InvalidOperationException($"Siatka sceny {settings.tileWidth}x{settings.tileHeight} różni się od rejestru {registry.TileWidth}x{registry.TileHeight}");
            // Resolve everything first: an unapproved, icon or unknown asset refuses the whole build and changes nothing.
            var resolved=new Dictionary<PlanObject,RegistryEntry>();
            var errors=new List<string>();
            foreach(var o in plan.Objects.Where(o=>o.Draw))
            {
                var r=registry.Resolve(o,options.Gate);
                if(!r.Ok) { errors.Add(r.Error); continue; }
                if(r.Warning!=null) options.Warnings.Add(r.Warning);
                resolved[o]=r.Entry;
                if(!string.IsNullOrEmpty(o.Soil)||o.SoilRegistry!=null)
                {
                    var soil=new PlanObject { Id=o.Id+"/ziemia",Type="ziemia",Asset=o.Soil,Registry=o.SoilRegistry };
                    var rs=registry.Resolve(soil,options.Gate);
                    if(!rs.Ok) errors.Add(rs.Error); else if(rs.Warning!=null) options.Warnings.Add(rs.Warning);
                }
            }
            var fenceEntry=registry.Entries.FirstOrDefault(e=>e.Role=="proceduralny"&&e.Types.Contains("granica"));
            var pathEntry=registry.Entries.FirstOrDefault(e=>e.Role=="proceduralny"&&e.Types.Contains("sciezka"));
            var grassEntry=registry.Entries.FirstOrDefault(e=>e.Role=="teren");
            if(plan.Paths.Count>0&&pathEntry==null) errors.Add("Rejestr: brak wpisu proceduralnego dla ścieżek");
            if(plan.Fence.Count>0&&fenceEntry==null) errors.Add("Rejestr: brak wpisu proceduralnego dla płotu");
            var sprites=new Dictionary<RegistryEntry,Sprite>();
            foreach(var e in resolved.Values.Where(e=>e.IsSprite).Distinct())
            {
                var s=AssetDatabase.LoadAssetAtPath<Sprite>(e.Sprite);
                if(!s) { errors.Add("Brak sprite'a w projekcie: "+e.Id+" "+e.Sprite); continue; }
                double aspect=s.rect.width/s.rect.height,expected=e.PixelW/(double)e.PixelH;
                if(Math.Abs(aspect-expected)>.01*expected) errors.Add($"Sprite {e.Sprite} ma proporcje {aspect:0.###}, rejestr {expected:0.###} (inny plik?)");
                sprites[e]=s;
            }
            if(errors.Count>0) throw new InvalidOperationException("Budowa odmówiona:\n- "+string.Join("\n- ",errors));

            var grid=settings.ToGrid();
            PostShadowColor=registry.ShadowColor; PostShadowAlpha=(float)registry.ShadowAlpha; ReviewPostShadows=options.ReviewArtwork;
            var result=new BuildResult();
            Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Build plan scene");
            var stage=new GameObject("Ember Plan (generated)");
            Undo.RegisterCreatedObjectUndo(stage,"Build plan");
            stage.AddComponent<GeneratedPlanRoot>().source=Example;
            result.Root=stage;
            try
            {
                var boundary=plan.Objects.FirstOrDefault(o=>o.Type=="granica");
                if(grassEntry!=null) { Ground(stage.transform,grid,grassEntry,boundary,result); W1GroundSurface.Add(stage.transform,registry); }
                foreach(var o in plan.Objects.Where(o=>o.Draw&&resolved.ContainsKey(o)&&resolved[o].Role=="proceduralny"&&o.Type!="granica"&&o.Type!="brama"))
                    Spot(stage.transform,grid,registry,resolved[o],o,result);
                foreach(var o in plan.Objects.Where(o=>PlanSceneRules.ShowsClosedSpot(plan,o)))
                {
                    // Closed unlock places are shown as their marked spot, never as the future building.
                    var spot=registry.Entries.FirstOrDefault(e=>e.Role=="proceduralny"&&e.Types.Contains(o.Type));
                    if(spot!=null) Spot(stage.transform,grid,registry,spot,o,result);
                }
                if(pathEntry!=null) Paths(stage.transform,grid,plan,pathEntry,boundary,options,result);
                foreach(var o in plan.Objects.Where(o=>o.Draw&&resolved.ContainsKey(o)&&resolved[o].IsSprite))
                    Place(stage.transform,grid,registry,resolved[o],o,sprites[resolved[o]],options,result);
                if(fenceEntry!=null) Fence(stage.transform,grid,registry,plan,fenceEntry,result);
                var gateEntry=registry.Entries.FirstOrDefault(e=>e.Role=="proceduralny"&&e.Types.Contains("brama"));
                foreach(var o in plan.Objects.Where(o=>o.Draw&&o.Type=="brama"&&resolved.ContainsKey(o)&&resolved[o].Role=="proceduralny"))
                    GatePosts(stage.transform,grid,registry,resolved[o],o,boundary,result);
                foreach(var old in SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g!=stage&&g.GetComponent<GeneratedPlanRoot>()).ToArray()) Undo.DestroyObjectImmediate(old);
                Undo.CollapseUndoOperations(undo); return result;
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }

        public static Vector2 W(Grid grid,Point p) { var w=grid.World(p); return new Vector2((float)w.X,(float)w.Y); }
        public static Vector2 W(Grid grid,double x,double y)=>W(grid,new Point(x,y));
        public static int DepthOrder(float y)=>5000-Mathf.RoundToInt(y/Mathf.Sin(.72f)*100);

        static void Place(Transform parent,Grid grid,AssetRegistry registry,RegistryEntry e,PlanObject o,Sprite sprite,PlanBuildOptions options,BuildResult result)
        {
            Point anchorPoint=e.Anchor=="stopy"?o.Feet:o.BaseCenter;
            var anchor=W(grid,anchorPoint);
            if(options.AnchorOverride.TryGetValue(o.Id,out var reviewAnchor)) anchor=reviewAnchor;
            var root=new GameObject(o.Id); root.transform.SetParent(parent,false); root.transform.position=anchor;
            if(options.ReviewArtwork && o.Id=="G03") sprite=W1SpriteVariants.Stall(e);
            var visual=Visual(root.transform,"Visuals",registry,e,sprite,0);
            if(o.Soil!=null||o.SoilRegistry!=null)
            {
                var soilEntry=o.SoilRegistry!=null?registry.Get(o.SoilRegistry):registry.FindBySprite(o.Soil);
                var soilSprite=AssetDatabase.LoadAssetAtPath<Sprite>(soilEntry.Sprite);
                Visual(root.transform,"Soil",registry,soilEntry,soilSprite,-1);
            }
            // Existing depth system owns world-object order (Assembly-CSharp type, found through TypeCache).
            root.AddComponent<SortingGroup>();
            var depthType=TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t=>t.Name=="CozyWorldDepth");
            if(depthType==null) throw new InvalidOperationException("Existing CozyWorldDepth component missing");
            var depth=root.AddComponent(depthType);
            if(W1GroundContact.Enabled(e)) depthType.GetField("footOffset").SetValue(depth,W1GroundContact.FootOffset(registry,e));
            depthType.GetMethod("Refresh").Invoke(depth,null);
            // Visible bounds from the registry alpha box (SpriteRenderer.bounds includes transparent canvas margins).
            var visible=AlphaBounds(registry,e,anchor);
            var built=new BuiltObject { Id=o.Id,Type=o.Type,RegistryId=e.Id,Name=o.Name,Anchor=anchor,Visual=visible,Important=o.Important,GroundY=W1GroundContact.Enabled(e)?anchor.y+W1GroundContact.FootOffset(registry,e):(float?)null };
            if(e.Shadow!=null)
            {
                double alpha=options.ShadowAlphaOverride.TryGetValue(o.Id,out var a)?a:(options.ReviewArtwork?.265:e.Shadow.Alpha);
                alpha=Math.Max(registry.ShadowAlphaMin,Math.Min(registry.ShadowAlphaMax,alpha));
                Vector2 size,center;
                if(e.Shadow.Mode=="podstawa")
                {
                    double diag=(e.BaseW+e.BaseH)/2;
                    size=new Vector2((float)(e.Shadow.Width*diag*registry.TileWidth),(float)(e.Shadow.Height*diag*registry.TileHeight));
                    center=anchor+new Vector2((float)(e.Shadow.OffsetX*registry.TileWidth),(float)(-e.Shadow.OffsetY*registry.TileWidth));
                }
                else
                {
                    float w=visible.size.x;
                    size=new Vector2((float)(e.Shadow.Width*w),(float)(e.Shadow.Height*w));
                    center=new Vector2(anchor.x+(float)(e.Shadow.OffsetX*registry.TileWidth),anchor.y-(float)(e.Shadow.OffsetY*registry.TileWidth));
                }
                size.y=Mathf.Max(size.y,(float)registry.ShadowMinHeight);
                var shadow=new GameObject(o.Id+" ContactShadow"); shadow.transform.SetParent(parent,false); shadow.transform.position=center;
                var sr=shadow.AddComponent<SpriteRenderer>(); sr.sprite=ShadowSprite; SceneDepth.Ground(sr,ShadowOrder);
                var c=AssetRegistry.ParseColor(e.Shadow.Color); sr.color=new Color((float)c[0],(float)c[1],(float)c[2],(float)alpha);
                shadow.transform.localScale=new Vector3(size.x,size.y,1);
                if(W1GroundContact.Enabled(e))
                {
                    var bounds=W1GroundContact.Apply(sr,registry,e,anchor);size=bounds.size;center=bounds.center;alpha=sr.color.a;
                }
                else if(options.ReviewArtwork || o.Id=="G03"&&options.StallContactProfile)
                {
                    var bounds=W1StallShadow.Apply(sr,registry,e,anchor,options.ReviewArtwork);
                    size=bounds.size; center=bounds.center;
                }
                built.ShadowCenter=center; built.ShadowSize=size; built.ShadowAlpha=(float)alpha;
            }
            result.Objects.Add(built);
        }

        public static Bounds AlphaBounds(AssetRegistry registry,RegistryEntry e,Vector2 anchor)
        {
            double upp=registry.UnitsPerPixel(e);
            float left=(float)((e.AlphaX0-e.PivotX*e.PixelW)*upp), right=(float)((e.AlphaX1+1-e.PivotX*e.PixelW)*upp);
            float bottom=(float)((e.PixelH-(e.AlphaY1+1)-e.PivotY*e.PixelH)*upp), top=(float)((e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*upp);
            return new Bounds(new Vector3(anchor.x+(left+right)/2,anchor.y+(bottom+top)/2,0),new Vector3(right-left,top-bottom,0));
        }

        // Scale and pivot come only from the registry: canvas world width = units-per-pixel * PNG width.
        static SpriteRenderer Visual(Transform root,string name,AssetRegistry registry,RegistryEntry e,Sprite sprite,int order)
        {
            var go=new GameObject(name,typeof(SpriteRenderer)); go.transform.SetParent(root,false);
            var sr=go.GetComponent<SpriteRenderer>(); sr.sprite=sprite; SceneDepth.Local(sr,order);
            float ppu=sprite.pixelsPerUnit; Rect rect=sprite.rect;
            float scale=(float)(registry.CanvasWidth(e)/(rect.width/ppu));
            var pivotTexel=new Vector2((float)(e.PivotX*rect.width),(float)(e.PivotY*rect.height));
            var offset=(pivotTexel-sprite.pivot)/ppu*scale;
            go.transform.localScale=new Vector3(scale,scale,1);
            go.transform.localPosition=new Vector3(-offset.x,-offset.y,0);
            return sr;
        }

        static void Ground(Transform parent,Grid grid,RegistryEntry grass,PlanObject boundary,BuildResult result)
        {
            var c=AssetRegistry.ParseColor(grass.StyleText("kolor","#ACD276"));
            var outside=AssetRegistry.ParseColor(grass.StyleText("kolor_poza",grass.StyleText("kolor","#ACD276")));
            double x0=boundary?.X??0,y0=boundary?.Y??0,w=boundary?.W??20,h=boundary?.H??20;
            var plot=new[]{W(grid,x0,y0),W(grid,x0+w,y0),W(grid,x0+w,y0+h),W(grid,x0,y0+h)};
            var center=(plot[0]+plot[2])/2; float span=(float)(w+h)*2;
            Poly(parent,"Ground outside",new[]{center+new Vector2(-span,span),center+new Vector2(span,span),center+new Vector2(span,-span),center+new Vector2(-span,-span)},Col(outside),GroundOrder-1);
            Poly(parent,"Ground plot",plot,Col(c),GroundOrder);
            var b=new Bounds(plot[0],Vector3.zero); foreach(var p in plot) b.Encapsulate(p); result.PlotBounds=b;
        }

        static void Spot(Transform parent,Grid grid,AssetRegistry registry,RegistryEntry e,PlanObject o,BuildResult result)
        {
            var logicalCorners=new[]{W(grid,o.X,o.Y),W(grid,o.X+o.W,o.Y),W(grid,o.X+o.W,o.Y+o.H),W(grid,o.X,o.Y+o.H)};
            // Keep reservation bounds for diagnostics/unlocks, without drawing editor-like marks.
            if(e.StyleText("prezentacja","")=="niewidoczna")
            {
                result.Objects.Add(new BuiltObject { Id=o.Id,Type=o.Type,RegistryId=e.Id,Name=o.Name,Anchor=W(grid,o.BaseCenter),Visual=BoundsOf(logicalCorners),Important=false });
                return;
            }
            var fill=AssetRegistry.ParseColor(e.StyleText("kolor","#C4D696"));
            var dash=AssetRegistry.ParseColor(e.StyleText("kreska","#9C7A50"));
            var corners=new[]{new Point(o.X,o.Y),new Point(o.X+o.W,o.Y),new Point(o.X+o.W,o.Y+o.H),new Point(o.X,o.Y+o.H)};
            var go=new GameObject(o.Id+" Spot"); go.transform.SetParent(parent,false);
            if(o.Id=="G03" && o.State=="zamkniete") fill=AssetRegistry.ParseColor("#D6C99E");
            Poly(go.transform,"Fill",corners.Select(p=>W(grid,p)).ToArray(),Col(fill),SpotOrder);
            double len=e.StyleNumber("dlugosc_kreski_kafelki",.35),gap=e.StyleNumber("przerwa_kafelki",.25),thick=e.StyleNumber("grubosc_kafelki",.06);
            for(int i=0;i<4;i++)
            {
                Point a=corners[i],b=corners[(i+1)%4]; double length=a.Distance(b);
                for(double t=0;t<length-1e-6;t+=len+gap)
                {
                    double t1=Math.Min(length,t+len);
                    Ribbon(go.transform,"Dash",Point.Lerp(a,b,t/length),Point.Lerp(a,b,t1/length),thick,grid,Col(dash),SpotOrder+1,0,0);
                }
            }
            foreach(var p in corners) Post(go.transform,"Stake",W(grid,p),(float)(e.StyleNumber("wysokosc_kolka_dom",.06)*registry.HouseHeight),(float)(e.StyleNumber("szerokosc_kolka_kafelki",.06)*registry.TileWidth),e);
            result.Objects.Add(new BuiltObject { Id=o.Id,Type=o.Type,RegistryId=e.Id,Name=o.Name,Anchor=W(grid,o.BaseCenter),Visual=BoundsOf(corners.Select(p=>W(grid,p))),Important=false });
        }

        static void Paths(Transform parent,Grid grid,ScenePlan plan,RegistryEntry e,PlanObject boundary,PlanBuildOptions options,BuildResult result)
        {
            var fill=Col(AssetRegistry.ParseColor(e.StyleText("kolor","#EAD8AE")));
            var edge=Col(AssetRegistry.ParseColor(e.StyleText("brzeg","#CAAD7C")));
            double border=e.StyleNumber("grubosc_brzegu_kafelki",.07);
            var go=new GameObject("Paths"); go.transform.SetParent(parent,false);
            var segments=plan.Paths.Select(s=>(s.A,s.B,s.Width)).ToList();
            // Gate thresholds continue outside the fence as the road to the next place (same width both sides, ARCHITEKTURA §4).
            if(boundary!=null) foreach(var g in plan.Objects.Where(o=>o.Type=="brama"))
            {
                var p=g.Feet; Point outward;
                if(Math.Abs(p.Y-boundary.Y)<1e-6) outward=new Point(p.X,p.Y-options.GateRoadTiles);
                else if(Math.Abs(p.X-boundary.X)<1e-6) outward=new Point(p.X-options.GateRoadTiles,p.Y);
                else if(Math.Abs(p.X-(boundary.X+boundary.W))<1e-6) outward=new Point(p.X+options.GateRoadTiles,p.Y);
                else if(Math.Abs(p.Y-(boundary.Y+boundary.H))<1e-6) outward=new Point(p.X,p.Y+options.GateRoadTiles);
                else continue;
                segments.Add((p,outward,1));
            }
            // Corners and junctions get a shared square (extend by half width); dead ends stop at their goal (ARCHITEKTURA §4).
            var degree=new Dictionary<Point,int>();
            foreach(var s in segments) { degree[s.Item1]=degree.TryGetValue(s.Item1,out var a)?a+1:1; degree[s.Item2]=degree.TryGetValue(s.Item2,out var b)?b+1:1; }
            double Ext(Point p,double w)=>degree[p]>1?w/2:0;
            if(options.ReviewArtwork)
            {
                W1PathSurface.Draw(go.transform,grid,segments);
                foreach(var s in segments) result.PathPolygons.Add(PathOutline(s.Item1,s.Item2,s.Item3,grid,Ext(s.Item1,s.Item3),Ext(s.Item2,s.Item3)));
                return;
            }
            foreach(var s in segments) { double w=s.Item3+2*border; Ribbon(go.transform,"Edge",s.Item1,s.Item2,w,grid,edge,PathEdgeOrder,Ext(s.Item1,w),Ext(s.Item2,w)); }
            foreach(var s in segments) result.PathPolygons.Add(Ribbon(go.transform,"Path",s.Item1,s.Item2,s.Item3,grid,fill,PathOrder,Ext(s.Item1,s.Item3),Ext(s.Item2,s.Item3)));
        }

        static void Fence(Transform parent,Grid grid,AssetRegistry registry,ScenePlan plan,RegistryEntry e,BuildResult result)
        {
            var go=new GameObject("Fence"); go.transform.SetParent(parent,false);
            float postH=(float)(e.StyleNumber("wysokosc_slupka_dom",.08)*registry.HouseHeight),postW=(float)(e.StyleNumber("szerokosc_slupka_kafelki",.06)*registry.TileWidth);
            double thick=e.StyleNumber("grubosc_belki_kafelki",.035),spacing=e.StyleNumber("rozstaw_kafelki",1);
            var rails=(e.Style?["belki"] as Newtonsoft.Json.Linq.JArray)?.Select(x=>(double)x).ToArray()??new[]{.42,.78};
            var color=Col(AssetRegistry.ParseColor(e.StyleText("kolor","#AD7B4C")));
            var outline=Col(AssetRegistry.ParseColor(e.StyleText("kontur","#5C3D2E")));
            // PlanCore cuts the perimeter into short pieces with gaps at gates; join them into continuous runs,
            // then place posts at corners, run ends and every 'rozstaw' so the rail is one unbroken line (L5).
            var runs=new List<List<Point>>();
            foreach(var s in plan.Fence)
            {
                var last=runs.Count>0?runs[runs.Count-1]:null;
                if(last!=null&&last[last.Count-1].Equals(s.A)) last.Add(s.B); else runs.Add(new List<Point>{s.A,s.B});
            }
            // The perimeter starts at a corner; join the last run with the first when they meet there.
            if(runs.Count>1&&runs[runs.Count-1][runs[runs.Count-1].Count-1].Equals(runs[0][0])) { runs[runs.Count-1].AddRange(runs[0].Skip(1)); runs.RemoveAt(0); }
            foreach(var run in runs)
            {
                var corners=new List<Point>{run[0]};
                for(int i=1;i<run.Count-1;i++)
                {
                    double ax=run[i].X-run[i-1].X,ay=run[i].Y-run[i-1].Y,bx=run[i+1].X-run[i].X,by=run[i+1].Y-run[i].Y;
                    if(Math.Abs(ax*by-ay*bx)>1e-9) corners.Add(run[i]);
                }
                corners.Add(run[run.Count-1]);
                var posts=new List<Point>{corners[0]};
                for(int i=1;i<corners.Count;i++)
                {
                    double len=corners[i-1].Distance(corners[i]); int n=Math.Max(1,(int)Math.Round(len/spacing));
                    for(int k=1;k<=n;k++) posts.Add(Point.Lerp(corners[i-1],corners[i],(double)k/n));
                }
                for(int i=1;i<posts.Count;i++)
                {
                    Vector2 a=W(grid,posts[i-1]),b=W(grid,posts[i]); int order=DepthOrder(Mathf.Min(a.y,b.y))-1;
                    foreach(var h in rails)
                    {
                        var up=new Vector2(0,(float)(h*postH));
                        Strip(go.transform,"Rail outline",a+up,b+up,(float)(thick*registry.TileWidth)+.012f,outline,order-1);
                        Strip(go.transform,"Rail",a+up,b+up,(float)(thick*registry.TileWidth),color,order);
                    }
                }
                foreach(var p in posts) { var w=W(grid,p); Post(go.transform,"Post",w,postH,postW,e); result.FencePosts.Add(w); }
            }
        }

        static void GatePosts(Transform parent,Grid grid,AssetRegistry registry,RegistryEntry e,PlanObject gate,PlanObject boundary,BuildResult result)
        {
            var go=new GameObject(gate.Id+" Gate"); go.transform.SetParent(parent,false);
            double half=e.StyleNumber("szerokosc_otworu_kafelki",1)/2;
            var p=gate.Feet; Point a,b;
            bool alongX=boundary!=null&&(Math.Abs(p.Y-boundary.Y)<1e-6||Math.Abs(p.Y-(boundary.Y+boundary.H))<1e-6);
            if(alongX) { a=new Point(p.X-half,p.Y); b=new Point(p.X+half,p.Y); } else { a=new Point(p.X,p.Y-half); b=new Point(p.X,p.Y+half); }
            float h=(float)(e.StyleNumber("wysokosc_slupka_dom",.11)*registry.HouseHeight),w=(float)(e.StyleNumber("szerokosc_slupka_kafelki",.09)*registry.TileWidth);
            Post(go.transform,"Gate post",W(grid,a),h,w,e); Post(go.transform,"Gate post",W(grid,b),h,w,e);
            var anchor=W(grid,p);
            result.Objects.Add(new BuiltObject { Id=gate.Id,Type=gate.Type,RegistryId=e.Id,Name=gate.Name,Anchor=anchor,Visual=BoundsOf(new[]{W(grid,a),W(grid,b),W(grid,a)+Vector2.up*h,W(grid,b)+Vector2.up*h}),Important=true });
        }

        static void Post(Transform parent,string name,Vector2 foot,float height,float width,RegistryEntry e)
        {
            var color=Col(AssetRegistry.ParseColor(e.StyleText("kolor","#AD7B4C")));
            var outline=Col(AssetRegistry.ParseColor(e.StyleText("kontur","#5C3D2E")));
            int order=DepthOrder(foot.y);
            Box(parent,name+" outline",foot+new Vector2(0,height/2),new Vector2(width+.016f,height+.016f),outline,order);
            Box(parent,name,foot+new Vector2(0,height/2),new Vector2(width,height),color,order+1);
            // Every standing thing gets a contact shadow, posts and stakes too (L3, 'cienie pod wszystkim').
            var shadow=new GameObject(name+" ContactShadow"); shadow.transform.SetParent(parent,false); shadow.transform.position=foot+new Vector2(.035f,-.03f);
            var sr=shadow.AddComponent<SpriteRenderer>(); sr.sprite=ShadowSprite; SceneDepth.Ground(sr,ShadowOrder);
            var c=AssetRegistry.ParseColor(PostShadowColor); sr.color=new Color((float)c[0],(float)c[1],(float)c[2],PostShadowAlpha);
            shadow.transform.localScale=new Vector3(Mathf.Max(.22f,width*3.5f),Mathf.Max(.12f,width*1.6f),1);
            if(ReviewPostShadows)
            {
                sr.color=new Color(.105f,.145f,.068f,.265f);
                var second=UnityEngine.Object.Instantiate(shadow,shadow.transform.parent);
                second.name=name+" Cast ContactShadow";
            }
        }
        static string PostShadowColor="#4A4026"; static float PostShadowAlpha=.18f;
        static bool ReviewPostShadows;

        // Ground ribbon between two plan points: a parallelogram in screen space (iso), optionally extended past both ends.
        static Vector2[] Ribbon(Transform parent,string name,Point a,Point b,double width,Grid grid,Color color,int order,double extendA,double extendB)
        {
            double dx=b.X-a.X,dy=b.Y-a.Y,len=Math.Sqrt(dx*dx+dy*dy); if(len<1e-9) return Array.Empty<Vector2>();
            double ux=dx/len,uy=dy/len,nx=-uy,ny=ux,hw=width/2;
            var a2=new Point(a.X-ux*extendA,a.Y-uy*extendA); var b2=new Point(b.X+ux*extendB,b.Y+uy*extendB);
            var poly=new[]{W(grid,a2.X+nx*hw,a2.Y+ny*hw),W(grid,b2.X+nx*hw,b2.Y+ny*hw),W(grid,b2.X-nx*hw,b2.Y-ny*hw),W(grid,a2.X-nx*hw,a2.Y-ny*hw)};
            Poly(parent,name,poly,color,order); return poly;
        }
        static Vector2[] PathOutline(Point a,Point b,double width,Grid grid,double extendA=0,double extendB=0)
        {
            double dx=b.X-a.X,dy=b.Y-a.Y,len=Math.Sqrt(dx*dx+dy*dy); if(len<1e-9) return Array.Empty<Vector2>();
            double ux=dx/len,uy=dy/len,nx=-uy,ny=ux,hw=width/2;
            var a2=new Point(a.X-ux*extendA,a.Y-uy*extendA); var b2=new Point(b.X+ux*extendB,b.Y+uy*extendB);
            return new[]{W(grid,a2.X+nx*hw,a2.Y+ny*hw),W(grid,b2.X+nx*hw,b2.Y+ny*hw),W(grid,b2.X-nx*hw,b2.Y-ny*hw),W(grid,a2.X-nx*hw,a2.Y-ny*hw)};
        }
        static void Strip(Transform parent,string name,Vector2 a,Vector2 b,float thickness,Color color,int order)
        {
            var up=new Vector2(0,thickness/2);
            Poly(parent,name,new[]{a+up,b+up,b-up,a-up},color,order);
        }
        static void Box(Transform parent,string name,Vector2 center,Vector2 size,Color color,int order)
        {
            var go=new GameObject(name,typeof(SpriteRenderer)); go.transform.SetParent(parent,false); go.transform.position=center;
            go.transform.localScale=new Vector3(size.x,size.y,1);
            var r=go.GetComponent<SpriteRenderer>(); r.sprite=Square; r.color=color; if(order<0) SceneDepth.Ground(r,order); else SceneDepth.World(r,0,order-DepthOrder(0));
        }
        static void Poly(Transform parent,string name,Vector2[] pts,Color color,int order)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(parent,false);
            var mesh=new Mesh { name=name };
            mesh.vertices=pts.Select(p=>new Vector3(p.x,p.y,0)).ToArray();
            var tris=new List<int>(); for(int i=1;i<pts.Length-1;i++) { tris.Add(0); tris.Add(i); tris.Add(i+1); }
            // Both windings so orientation of the input never culls the polygon.
            int n=tris.Count; for(int i=0;i<n;i+=3) { tris.Add(tris[i]); tris.Add(tris[i+2]); tris.Add(tris[i+1]); }
            mesh.triangles=tris.ToArray(); mesh.colors=Enumerable.Repeat(color,pts.Length).ToArray();
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>(); r.sharedMaterial=VertexColorMaterial; if(order<0) SceneDepth.Ground(r,order); else SceneDepth.World(r,0,order-DepthOrder(0));
        }
        static Bounds BoundsOf(IEnumerable<Vector2> pts) { var list=pts.ToList(); var b=new Bounds(list[0],Vector3.zero); foreach(var p in list) b.Encapsulate(p); return b; }
        static Color Col(double[] c)=>new Color((float)c[0],(float)c[1],(float)c[2],(float)c[3]);

        static Sprite square,shadowSprite; static Material vertexMaterial;
        static Material VertexColorMaterial { get { if(!vertexMaterial) vertexMaterial=new Material(Shader.Find("Sprites/Default")) { name="Plan vertex color",mainTexture=Texture2D.whiteTexture }; return vertexMaterial; } }
        static Sprite Square { get { if(!square) square=Sprite.Create(Texture2D.whiteTexture,new UnityEngine.Rect(0,0,1,1),Vector2.one*.5f,1);return square; } }
        static Sprite ShadowSprite
        {
            get
            {
                if(shadowSprite) return shadowSprite;
                var t=new Texture2D(128,128,TextureFormat.RGBA32,false); t.wrapMode=TextureWrapMode.Clamp;
                // Soft-edged ellipse: full alpha inside 70% radius, smooth falloff to the rim (contact shadow, not a halo).
                for(int y=0;y<128;y++) for(int x=0;x<128;x++) { float r=new Vector2((x-63.5f)/63.5f,(y-63.5f)/63.5f).magnitude; t.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,r)))); }
                t.Apply(); shadowSprite=Sprite.Create(t,new UnityEngine.Rect(0,0,128,128),Vector2.one*.5f,128); return shadowSprite;
            }
        }
    }
}
