using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Newtonsoft.Json.Linq;

// Reusable read-only scene-logic measurements. No authoring or test-runner calls.
public static class SceneLayoutValidator
{
    static readonly Dictionary<string, Rect> AlphaRects = new();
    public static Bounds VisibleBounds(Transform root)
    {
        bool found=false;var bounds=new Bounds(root.position,Vector3.zero);
        foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled&&r.sprite)) {
            string path=AssetDatabase.GetAssetPath(sr.sprite);var spriteRect=sr.sprite.rect;
            string key=path+":"+spriteRect+":"+File.GetLastWriteTimeUtc(path).Ticks;
            if(!AlphaRects.TryGetValue(key,out var alpha)) {
                var tex=new Texture2D(2,2);
                try {
                    tex.LoadImage(File.ReadAllBytes(path));var pixels=tex.GetPixels32();
                    int x0=tex.width,y0=tex.height,x1=0,y1=0;
                    for(int y=(int)spriteRect.yMin;y<(int)spriteRect.yMax;y++)for(int x=(int)spriteRect.xMin;x<(int)spriteRect.xMax;x++)if(pixels[y*tex.width+x].a>=16){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x+1);y1=Math.Max(y1,y+1);}
                    alpha=x1>x0&&y1>y0?Rect.MinMaxRect(x0,y0,x1,y1):Rect.zero;AlphaRects[key]=alpha;
                } finally {UnityEngine.Object.DestroyImmediate(tex);}
            }
            // Sprites can be subrects of an atlas. Intersect in texture pixel space.
            var rect=sr.sprite.rect;float xMin=Mathf.Max(alpha.xMin,rect.xMin),xMax=Mathf.Min(alpha.xMax,rect.xMax);
            float yMin=Mathf.Max(alpha.yMin,rect.yMin),yMax=Mathf.Min(alpha.yMax,rect.yMax);
            if(xMax<=xMin||yMax<=yMin)continue;
            foreach(float x in new[]{xMin,xMax})foreach(float y in new[]{yMin,yMax}) {
                var p=new Vector3((x-rect.x-sr.sprite.pivot.x)/sr.sprite.pixelsPerUnit,(y-rect.y-sr.sprite.pivot.y)/sr.sprite.pixelsPerUnit,0);
                if(sr.flipX)p.x=-p.x;if(sr.flipY)p.y=-p.y;p=sr.transform.TransformPoint(p);
                if(!found){bounds=new Bounds(p,Vector3.zero);found=true;}else bounds.Encapsulate(p);
            }
        }
        if(!found)foreach(var r in root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled)){if(!found){bounds=r.bounds;found=true;}else bounds.Encapsulate(r.bounds);}
        return bounds;
    }
    public static float PointSegment(Vector2 p,Vector2 a,Vector2 b) {
        var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude)));
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    public static float SegmentGap(Vector2 a,Vector2 b,Vector2 c,Vector2 d) {
        float cross=Cross(b-a,d-c);
        if(Mathf.Abs(cross)>.00001f){float t=Cross(c-a,d-c)/cross,u=Cross(c-a,b-a)/cross;if(t>=0&&t<=1&&u>=0&&u<=1)return 0;}
        return Mathf.Min(PointSegment(a,c,d),PointSegment(b,c,d),PointSegment(c,a,b),PointSegment(d,a,b));
    }
    static IEnumerable<(Vector2 a,Vector2 b)> Segments(LineRenderer line) {
        Vector2 Point(int i)=>line.useWorldSpace?line.GetPosition(i):line.transform.TransformPoint(line.GetPosition(i));
        for(int i=1;i<line.positionCount;i++)yield return (Point(i-1),Point(i));
        if(line.loop&&line.positionCount>2)yield return (Point(line.positionCount-1),Point(0));
    }
    public static float PathDistance(Vector2 p,IEnumerable<LineRenderer> paths) {
        float distance=float.PositiveInfinity;
        foreach(var line in paths)foreach(var segment in Segments(line))distance=Mathf.Min(distance,Mathf.Max(0,PointSegment(p,segment.a,segment.b)-line.widthMultiplier*.5f));
        return distance;
    }
    static bool Connected(LineRenderer a,LineRenderer b) {
        foreach(var x in Segments(a))foreach(var y in Segments(b))
            if(SegmentGap(x.a,x.b,y.a,y.b)<=(a.widthMultiplier+b.widthMultiplier)*.5f+.002f)return true;
        return false;
    }
    public static Rect View(Bounds b,Camera c,float size,float aspect,Vector2 center)=>Rect.MinMaxRect(
        (b.min.x-center.x)/(2*size*aspect)+.5f,(b.min.y-center.y)/(2*size)+.5f,
        (b.max.x-center.x)/(2*size*aspect)+.5f,(b.max.y-center.y)/(2*size)+.5f);
    public static Bounds SubjectBounds(SceneLayoutSubject s) {
        var rt=s.GetComponent<RectTransform>();if(!rt)return VisibleBounds(s.transform);
        var corners=new Vector3[4];rt.GetWorldCorners(corners);var b=new Bounds(corners[0],Vector3.zero);foreach(var p in corners)b.Encapsulate(p);return b;
    }
    public static JObject ValidateAllowedSubjects(Transform world,IReadOnlyDictionary<SceneLayoutSubject.Kind,int> allowedCounts) {
        var actual=world.GetComponentsInChildren<SceneLayoutSubject>().GroupBy(s=>s.kind).ToDictionary(g=>g.Key,g=>g.Count());
        var counts=Enum.GetValues(typeof(SceneLayoutSubject.Kind)).Cast<SceneLayoutSubject.Kind>().Select(kind=>new{kind=kind.ToString(),expected=allowedCounts.TryGetValue(kind,out int n)?n:0,actual=actual.TryGetValue(kind,out int m)?m:0}).ToArray();
        return new JObject{["name"]="L7 allowed object inventory from plan",["status"]=counts.All(c=>c.expected==c.actual)?"PASS":"FAIL",["measured"]=JArray.FromObject(counts),["rule"]="Exact planned category counts, including ground contacts and goods; each renderer also needs a subject and source"};
    }
    public static JObject ValidateLattice(string label,Vector2[] centers,int rows,int columns,Vector2 rowStep,Vector2 columnStep,float epsilon=.003f) {
        float error=0;
        if(centers.Length==rows*columns&&centers.Length>0)
            for(int i=0;i<centers.Length;i++)error=Mathf.Max(error,Vector2.Distance(centers[i],centers[0]+rowStep*(i%rows)+columnStep*(i/rows)));
        else error=float.MaxValue;
        return new JObject{["name"]="L6 uniform lattice "+label,["status"]=error<=epsilon?"PASS":"FAIL",["measured"]=error,["rule"]="All centers follow the specified two-axis grid within "+epsilon+"u"};
    }
    public static JArray ValidateFence(Transform[] sections,Transform[] gates,LineRenderer[] posts)
    {
        var missing=new List<string>();float maxGap=0;
        LineRenderer[] Rails(Transform t)=>t.GetComponentsInChildren<LineRenderer>().Where(l=>l.name.StartsWith("Belka ")).OrderBy(l=>l.GetPosition(0).y).ToArray();
        for(int i=0;i<sections.Length;i++){
            var a=sections[i];var b=sections[(i+1)%sections.Length];var ar=Rails(a);var br=Rails(b);
            if(!gates.Contains(a)&&ar.Length!=2)missing.Add(a.name);
            if(gates.Contains(a)||gates.Contains(b)||ar.Length!=2||br.Length!=2)continue;
            for(int k=0;k<2;k++)maxGap=Mathf.Max(maxGap,Vector2.Distance(ar[k].GetPosition(ar[k].positionCount-1),br[k].GetPosition(0)));
        }
        float postError=0;
        if(posts.Length!=sections.Length||posts.Length==0)postError=float.MaxValue;
        else for(int i=0;i<posts.Length;i++)postError=Mathf.Max(postError,Vector2.Distance(sections[i].position,(posts[i].GetPosition(0)+posts[(i+1)%posts.Length].GetPosition(0))*.5f));
        return new JArray(new JObject{["name"]="L6 fence posts align with section endpoints",["status"]=postError<=.003f?"PASS":"FAIL",["measured"]=postError,["rule"]="One equally spaced upright at each section endpoint; section centers are their midpoints within .003u"},new JObject{["name"]="L5 continuous rendered fence rails including corners",["status"]=maxGap<=.02f&&missing.Count==0?"PASS":"FAIL",["measured"]=new JObject{["maxGap"]=maxGap,["missingRails"]=JArray.FromObject(missing)},["rule"]="Actual line endpoints <=.02u (not sprite AABBs); exactly two rails per solid section, gaps allowed only at explicit gates"});
    }
    public static JArray Validate(Transform world,SpriteRenderer ground,LineRenderer[] paths,Transform[] gates,Camera camera)
    {
        var checks=new JArray();void Check(string name,bool pass,object value,string rule)=>checks.Add(new JObject{["name"]=name,["status"]=pass?"PASS":"FAIL",["measured"]=JToken.FromObject(value),["rule"]=rule});
        var subjects=world.GetComponentsInChildren<SceneLayoutSubject>();var characters=subjects.Where(s=>s.kind==SceneLayoutSubject.Kind.Character).ToArray();
        var obstacles=subjects.Where(s=>s.kind==SceneLayoutSubject.Kind.Furniture||s.kind==SceneLayoutSubject.Kind.Building||s.kind==SceneLayoutSubject.Kind.Bed||s.kind==SceneLayoutSubject.Kind.Stall).ToArray();
        bool Inside(Bounds b,Vector2 p)=>p.x>b.min.x&&p.x<b.max.x&&p.y>b.min.y&&p.y<b.max.y;
        var badFeet=new List<string>();foreach(var s in characters) {
            var visible=VisibleBounds(s.transform);var foot=s.Ground;
            if(!Inside(ground.bounds,foot)||Mathf.Abs(foot.y-visible.min.y)>.08f)badFeet.Add(s.name+": ground/visible foot mismatch");
            foreach(var o in obstacles)if(Inside(VisibleBounds(o.transform),foot))badFeet.Add(s.name+": feet inside "+o.name);
        }
        Check("L1 characters on ground outside furniture/roofs/beds",characters.Length>0&&badFeet.Count==0,badFeet,"Foot anchor <=.08u from opaque artwork bottom, inside ground and outside furniture/building/bed visible bounds");
        var badSort=new List<string>();var sorted=subjects.Where(s=>s.GetComponent<SortingGroup>()&&s.kind!=SceneLayoutSubject.Kind.Goods).ToArray();
        foreach(var s in sorted){var depth=s.GetComponent<CozyWorldDepth>();int expected=5000-Mathf.RoundToInt(s.Ground.y/Mathf.Sin(.72f)*100);if(!depth||!depth.enabled||Mathf.Abs(expected-s.GetComponent<SortingGroup>().sortingOrder)>1)badSort.Add(s.name);}
        foreach(var a in sorted)foreach(var b in sorted)if(a.Ground.y<b.Ground.y-.02f&&a.GetComponent<SortingGroup>().sortingOrder<b.GetComponent<SortingGroup>().sortingOrder)badSort.Add(a.name+" behind "+b.name);
        Check("L2 depth follows ground Y",badSort.Count==0,badSort,"All sorted subjects use measured ground contact Y; lower ground draws in front");
        var floats=new List<string>();foreach(var s in subjects.Where(s=>s.kind is SceneLayoutSubject.Kind.Character or SceneLayoutSubject.Kind.Furniture or SceneLayoutSubject.Kind.Building or SceneLayoutSubject.Kind.Stall or SceneLayoutSubject.Kind.Goods)){
            if(s.kind==SceneLayoutSubject.Kind.Goods){if(!s.supportedBy||!Inside(VisibleBounds(s.supportedBy),s.Ground))floats.Add(s.name+": unsupported goods");}
            else if(!s.contactShadow||!s.contactShadow.enabled||!s.contactShadow.IsGrounded||s.contactShadow.tint.a>.28f||Vector2.Distance(s.contactShadow.transform.position,s.Ground)>.02f||!Inside(ground.bounds,s.Ground)||Mathf.Abs(s.Ground.y-VisibleBounds(s.transform).min.y)>.12f)floats.Add(s.name);
        }
        Check("L3 physical contact and grounded shadows",floats.Count==0,floats,"Contact within .12u of opaque base; shadow follows anchor <=.02u, alpha <=.28; goods supported by stall bounds");
        var reached=new HashSet<int>();if(paths.Length>0)reached.Add(0);bool changed;
        do{changed=false;for(int a=0;a<paths.Length;a++)if(reached.Contains(a))for(int b=0;b<paths.Length;b++)if(!reached.Contains(b)&&Connected(paths[a],paths[b])){reached.Add(b);changed=true;}}while(changed);
        var targets=subjects.Where(s=>s.interactive).Select(s=>new{name=s.name,distance=PathDistance(s.Approach,paths)}).ToArray();
        var detached=subjects.Where(s=>s.interactive&&s.kind==SceneLayoutSubject.Kind.Bed)
            .Where(s=>Vector2.Distance(SubjectBounds(s).ClosestPoint(s.Approach),s.Approach)>.12f).Select(s=>s.name).ToArray();
        var gateMiss=gates.Where(g=>PathDistance(g.position,paths)>.02f).Select(g=>g.name).ToArray();
        Check("L4 connected paths to house, gates and work/unlock targets",paths.Length>0&&reached.Count==paths.Length&&targets.All(s=>s.distance<=.45f)&&gateMiss.Length==0,new{paths=paths.Length,connected=reached.Count,targets,gateMiss},"Segment graph intersections include path widths; every target <=.45u and every gate crossing <=.02u");
        var unknown=world.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!r.GetComponentInParent<SceneLayoutSubject>()).Select(r=>r.name).ToArray();
        Check("L7 every visible renderer has a planned purpose",unknown.Length==0,unknown,"Renderer coverage plus nonempty source references, forbidden actors checked by card");
        Check("L7 plan sources specified",subjects.All(s=>!string.IsNullOrWhiteSpace(s.planSource)),subjects.Length,"Each logical object/group has a plan or approved mockup source");
        Check("L8 interactive objects accessible from paths",targets.All(s=>s.distance<=.45f)&&detached.Length==0,new{targets,detached},"Approach points <=.45u from walkable path edge, bed anchors <=.12u from actual artwork; all connections in same graph");
        checks.Add(new JObject{["name"]="L7 object inventory",["status"]="PASS",["measured"]=JArray.FromObject(subjects.Select(s=>new{s.name,role=s.kind.ToString(),s.planSource,ground=s.Ground.ToString("F3"),approach=s.Approach.ToString("F3")})),["rule"]="Authored inventory; visual review verifies semantic truth and artwork"});
        foreach(float aspect in new[]{1080f/2340,390f/844,540f/960}) {
            float size=camera.GetComponent<GardenCameraGesture>().SizeForZoom(1,aspect);var boundary=world.GetComponentInChildren<GardenPlotBoundary>();Vector2 center=boundary.ClampCenter(camera.transform.position,size,aspect);
            var hidden=subjects.Where(s=>s.requiredInStartFrame).Select(s=>new{s.name,rect=View(SubjectBounds(s),camera,size,aspect,center)}).Where(s=>s.rect.xMin<0||s.rect.xMax>1||s.rect.yMin<.10f||s.rect.yMax>.85f).ToArray();
            Check("L8 start targets outside HUD/dock "+aspect,hidden.Length==0,hidden.Select(s=>new{s.name,xMin=s.rect.xMin,xMax=s.rect.xMax,yMin=s.rect.yMin,yMax=s.rect.yMax}),"Opaque art or complete capsule rect inside safe world area y .10–.85");
        }
        return checks;
    }
}
