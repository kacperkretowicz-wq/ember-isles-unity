using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Ember.SceneBuild
{
    public readonly struct Point : IEquatable<Point>
    {
        public readonly double X, Y;
        public Point(double x, double y) { X=x; Y=y; }
        public bool Equals(Point p) => Math.Abs(X-p.X)<1e-7 && Math.Abs(Y-p.Y)<1e-7;
        public override bool Equals(object o) => o is Point p && Equals(p);
        public override int GetHashCode() => 0; // Tolerant equality; small editor graphs.
        public static Point Lerp(Point a, Point b, double t) => new Point(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);
        public double Distance(Point p) => Math.Sqrt((X-p.X)*(X-p.X)+(Y-p.Y)*(Y-p.Y));
    }
    public sealed class Grid
    {
        public double Width=1, Height=.5, OriginX, OriginY;
        public Point World(Point p) => new Point(OriginX+(p.X-p.Y)*Width/2, OriginY-(p.X+p.Y)*Height/2);
    }
    public sealed class PlanObject
    {
        public string Id, Asset, Soil, Type, Name, Registry, SoilRegistry, State;
        public double X,Y,W,H;
        public Point Feet;
        public bool Draw=true, Important=true;
        public JObject Raw;
        public Point BaseCenter => new Point(X+W/2,Y+H/2);
    }
    public sealed class Segment
    {
        public string Id;
        public Point A,B;
        public double Width;
    }
    public sealed class ScenePlan
    {
        public const string DefaultPath="Docs/Plan/PlanSceny/ogrod.plan.json";
        public bool ApplyAllowed;
        public List<PlanObject> Objects=new List<PlanObject>();
        public List<Segment> Paths=new List<Segment>(), Fence=new List<Segment>();
        public List<string> Diagnostics=new List<string>();
        public List<Point> Targets=new List<Point>();
        static Point P(JToken t) => new Point((double)t[0],(double)t[1]);
        static double N(JToken t,string k,double fallback=0)
        {
            double value=(double?)t[k]??fallback;
            if(double.IsNaN(value)||double.IsInfinity(value)) throw new FormatException("Non-finite coordinate: "+k);
            return value;
        }
        public static ScenePlan Parse(string json, int purchases=0)
        {
            var root=JObject.Parse(json);
            if ((int?)root["schema_version"]!=2) throw new FormatException("Expected schema_version 2");
            var garden=root["layout_ogrodu"] ?? throw new FormatException("Missing layout_ogrodu");
            var plan=new ScenePlan { ApplyAllowed=(bool?)root["zatwierdzenie"]?["apply_allowed"]??false };
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var o in garden["obiekty"] ?? throw new FormatException("Missing obiekty"))
            {
                string id=(string)o["id"];
                if(string.IsNullOrWhiteSpace(id)||!ids.Add(id)) throw new FormatException("Missing/duplicate object ID: "+id);
                double x=N(o,"x"),y=N(o,"y"),w=N(o,"w",1),h=N(o,"h",1);
                if(w<=0||h<=0) throw new FormatException("Invalid footprint: "+id);
                string type=(string)o["typ"],state=(string)o["stan"];
                foreach(string key in new[]{"stopy","prog","wejscie","podejscie"}) if(o[key]!=null) plan.Targets.Add(P(o[key]));
                plan.Objects.Add(new PlanObject { Id=id,Asset=(string)o["asset"],Soil=(string)o["ziemia"],Type=type,X=x,Y=y,W=w,H=h,
                    Name=(string)o["nazwa"],Registry=(string)o["rejestr"],SoilRegistry=(string)o["rejestr_ziemi"],State=state,Raw=(JObject)o,
                    Feet=o["stopy"]!=null?P(o["stopy"]):o["prog"]!=null?P(o["prog"]):new Point(x+w/2,y+h),
                    Draw=(bool?)o["rysuj"]!=false && (bool?)o["osobny_sprite"]!=false && type!="granica" && state!="zamkniete" && (state!="ukryta"||N(o,"zakup")<=purchases)
                         && (o["do_zakupu"]==null||purchases<N(o,"do_zakupu")) });
            }
            foreach(var path in garden["sciezki"]??new JArray())
            {
                if(N(path,"od_zakupu")>purchases) continue;
                var points=path["punkty"] as JArray;
                if(points==null||points.Count<2||N(path,"szerokosc_kafelki")<=0) throw new FormatException("Invalid path");
                for(int i=1;i<points.Count;i++) plan.Paths.Add(new Segment { Id=(string)path["id"]+"/"+i,A=P(points[i-1]),B=P(points[i]),Width=N(path,"szerokosc_kafelki") });
            }
            // Split at every known endpoint, including T junctions. Shared vertices form the graph.
            var vertices=plan.Paths.SelectMany(s=>new[]{s.A,s.B}).ToList();
            foreach(var a in plan.Paths) foreach(var b in plan.Paths)
            {
                double dx=a.B.X-a.A.X,dy=a.B.Y-a.A.Y,ex=b.B.X-b.A.X,ey=b.B.Y-b.A.Y;
                double cross=dx*ey-dy*ex;
                if(Math.Abs(cross)<1e-9) continue;
                double qx=b.A.X-a.A.X,qy=b.A.Y-a.A.Y;
                double t=(qx*ey-qy*ex)/cross,u=(qx*dy-qy*dx)/cross;
                if(t>=0&&t<=1&&u>=0&&u<=1) vertices.Add(Point.Lerp(a.A,a.B,t));
            }
            var ends=vertices.Distinct().ToArray();
            plan.Paths=plan.Paths.SelectMany(s=>Split(s,ends)).ToList();
            foreach(var p in ends)
                if(plan.Paths.Count(s=>s.A.Equals(p)||s.B.Equals(p))==1 && !plan.Targets.Any(t=>t.Distance(p)<.001))
                    plan.Diagnostics.Add("Dead end: "+p.X.ToString(CultureInfo.InvariantCulture)+","+p.Y.ToString(CultureInfo.InvariantCulture));
            var boundary=garden["obiekty"].FirstOrDefault(o=>(string)o["typ"]=="granica");
            if(boundary!=null)
            {
                var points=(JArray)boundary["wierzcholki"];
                if(points==null||points.Count<4||!P(points[0]).Equals(P(points[points.Count-1]))) throw new FormatException("Boundary must be closed");
                var gates=plan.Objects.Where(o=>o.Type=="brama").ToArray();
                for(int i=1;i<points.Count;i++)
                {
                    Point a=P(points[i-1]),b=P(points[i]); double length=a.Distance(b);
                    int count=(int)Math.Ceiling(length*4);
                    for(int j=0;j<count;j++)
                    {
                        Point u=Point.Lerp(a,b,(double)j/count),v=Point.Lerp(a,b,(double)(j+1)/count),m=Point.Lerp(u,v,.5);
                        if(gates.Any(g=>m.Distance(g.Feet)<Math.Max(g.W,g.H)/2+.001)) continue;
                        plan.Fence.Add(new Segment { Id="Fence/"+i+"/"+j,A=u,B=v,Width=.08 });
                    }
                }
            }
            plan.Objects=plan.Objects.OrderBy(o=>o.Id,StringComparer.Ordinal).ToList();
            return plan;
        }
        static IEnumerable<Segment> Split(Segment s,Point[] points)
        {
            double length=s.A.Distance(s.B);
            if(length<1e-7) throw new FormatException("Zero-length edge: "+s.Id);
            var cuts=points.Where(p=>Math.Abs(s.A.Distance(p)+p.Distance(s.B)-length)<1e-7).OrderBy(p=>s.A.Distance(p)).ToArray();
            for(int i=1;i<cuts.Length;i++) yield return new Segment { Id=s.Id+"/"+i,A=cuts[i-1],B=cuts[i],Width=s.Width };
        }
    }
}
