using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ember.SceneBuild
{
    [Serializable] public sealed class CheckFinding
    {
        public string rule,id; public bool pass; public double value;
    }
    [Serializable] public sealed class RenderReport
    {
        public string coordinateSystem="bottom-left pixels; normalized HUD rectangles";
        public List<CheckFinding> findings=new List<CheckFinding>();
        public bool pass;
    }
    public sealed class PixelMapping
    {
        public Vector2 origin, axisX, axisY;
        public Vector2 Pixel(Point p)=>origin+axisX*(float)p.X+axisY*(float)p.Y;
    }
    public sealed class DeviceProfile
    {
        public string name;
        public int width,height;
        public Rect safeArea;
        public Rect[] hud,cutouts;
        public static DeviceProfile[] Defaults()=>new[] {
            Make("iPhone SE",375,667,0,0,0),Make("Standard notch",390,844,47,34,30),
            Make("Pro Max",430,932,47,34,30),Make("Dynamic Island",393,852,59,34,37) };
        static DeviceProfile Make(string n,int w,int h,float top,float bottom,float notch)
        {
            return new DeviceProfile { name=n,width=w,height=h,safeArea=new Rect(0,bottom/h,1,1-(top+bottom)/h),
                hud=new[]{new Rect(0,.88f,1,.12f),new Rect(0,0,1,.12f)},
                cutouts=notch==0?Array.Empty<Rect>():new[]{new Rect(.33f,1-notch/h,.34f,notch/h)} };
        }
    }
    public sealed class RenderOptions
    {
        public Color background=Color.clear, pathColor=new Color(.72f,.57f,.36f);
        public float colorTolerance=.12f, minShadowDrop=.03f, maxMeanDifference=.08f;
        public int diffColumns=8,diffRows=8;
        public DeviceProfile[] devices=DeviceProfile.Defaults();
        // Optional measured per-object screen bounds, in screenshot pixels.
        public Dictionary<string,Rect> bounds=new Dictionary<string,Rect>();
    }
    public static class RenderCheck
    {
        static float Distance(Color a,Color b)=>Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b),Mathf.Abs(a.a-b.a));
        static float Luma(Color c) { c=c.linear;return .2126f*c.r+.7152f*c.g+.0722f*c.b; }
        static bool Inside(Texture2D t,Vector2 p)=>p.x>=0&&p.y>=0&&p.x<t.width&&p.y<t.height;
        static Color Sample(Texture2D t,Vector2 p)=>t.GetPixel(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y));
        public static RenderReport Analyze(Texture2D shot,ScenePlan plan,PixelMapping map,RenderOptions options,Texture2D mockup,out Texture2D difference)
        {
            if(!shot||!shot.isReadable) throw new ArgumentException("Readable screenshot required");
            if(Mathf.Abs(map.axisX.x*map.axisY.y-map.axisX.y*map.axisY.x)<.00001f) throw new ArgumentException("Degenerate pixel mapping");
            if(mockup&&(mockup.width!=shot.width||mockup.height!=shot.height||!mockup.isReadable)) throw new ArgumentException("Mockup dimensions/readability must match");
            var report=new RenderReport();difference=new Texture2D(shot.width,shot.height,TextureFormat.RGBA32,false);
            void Add(string rule,string id,bool pass,double value=0)=>report.findings.Add(new CheckFinding {rule=rule,id=id,pass=pass,value=value});
            foreach(var o in plan.Objects)
            {
                if(!o.Draw) continue;
                Vector2 p=map.Pixel(o.Feet),under=p+Vector2.down;
                bool supported=Inside(shot,under)&&Distance(Sample(shot,under),options.background)>options.colorTolerance;
                Add("ground",o.Id,supported);
                float rx=Mathf.Max(2,(map.axisX.magnitude*(float)o.W+map.axisY.magnitude*(float)o.H)*.27f),ry=Mathf.Max(1,rx*.375f);
                var drops=new List<float>();
                for(int i=-2;i<=2;i++)
                {
                    Vector2 inner=p+new Vector2(i*rx*.2f,-ry*.3f),outer=p+new Vector2(i*rx*.2f,-ry*1.4f);
                    if(Inside(shot,inner)&&Inside(shot,outer)) drops.Add((Luma(Sample(shot,outer))-Luma(Sample(shot,inner)))/Mathf.Max(.01f,Luma(Sample(shot,outer))));
                }
                drops.Sort();float drop=drops.Count==0?0:drops[drops.Count/2];
                Add("shadow",o.Id,drops.Count>=3&&drop>=options.minShadowDrop,drop);
                if(!o.Important) continue;
                Rect b=options.bounds.TryGetValue(o.Id,out var measured)?measured:new Rect(p.x-rx,p.y,rx*2,ry*2);
                var normalized=new Rect(b.x/shot.width,b.y/shot.height,b.width/shot.width,b.height/shot.height);
                foreach(var device in options.devices)
                {
                    bool safe=device.safeArea.Contains(normalized.min)&&device.safeArea.Contains(normalized.max);
                    foreach(var r in device.hud) if(r.Overlaps(normalized)) safe=false;
                    foreach(var r in device.cutouts) if(r.Overlaps(normalized)) safe=false;
                    Add("safe-area/"+device.name,o.Id,safe);
                }
            }
            foreach(var edge in plan.Paths)
            {
                Vector2 a=map.Pixel(edge.A),b=map.Pixel(edge.B); int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)*2));int hit=0;
                for(int i=0;i<=steps;i++) { var p=Vector2.Lerp(a,b,(float)i/steps);if(Inside(shot,p)&&Distance(Sample(shot,p),options.pathColor)<=options.colorTolerance) hit++; }
                Add("path",edge.Id,hit==steps+1,(double)hit/(steps+1));
            }
            if(mockup)
            {
                if(options.diffColumns<1||options.diffRows<1||options.diffColumns>shot.width||options.diffRows>shot.height) throw new ArgumentException("Invalid difference grid");
                var sums=new double[options.diffColumns*options.diffRows];var counts=new int[sums.Length];
                for(int y=0;y<shot.height;y++) for(int x=0;x<shot.width;x++)
                {
                    Color a=shot.GetPixel(x,y),b=mockup.GetPixel(x,y);float d=(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b))/3;
                    difference.SetPixel(x,y,new Color(d,0,0,1));int cell=(y*options.diffRows/shot.height)*options.diffColumns+x*options.diffColumns/shot.width;sums[cell]+=d;counts[cell]++;
                }
                for(int i=0;i<sums.Length;i++) Add("image-difference",i.ToString(),sums[i]/counts[i]<=options.maxMeanDifference,sums[i]/counts[i]);
            }
            else Add("image-difference","missing mockup",false);
            difference.Apply();report.pass=report.findings.TrueForAll(f=>f.pass);return report;
        }
        public static RenderReport Write(Texture2D shot,ScenePlan plan,PixelMapping map,RenderOptions options,Texture2D mockup,string outputStem)
        {
            var report=Analyze(shot,plan,map,options,mockup,out var difference);
            try { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputStem)));File.WriteAllText(outputStem+".json",JsonUtility.ToJson(report,true));File.WriteAllBytes(outputStem+".png",difference.EncodeToPNG()); }
            finally { UnityEngine.Object.DestroyImmediate(difference); }
            return report;
        }
    }
}
