using System;
using System.Collections.Generic;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;

namespace Ember.W2Farm
{
    // r16 geometry is independent of group labels and generator sampling.
    public static class W2LandscapeContract
    {
        static readonly string[] PhoneEquipmentRoles={"lawka_stawu","trzciny_stawu","kamien_stawu","soliter",
            "kwietnik_rozwidlenia","drogowskaz","drzewo_zagajnika","miedza","snop_zboza","skrzynia_zbiorow",
            "podszyt_laki","krzew_kwitnacy_laki","pasieka_rezerwa"};
        public static bool IsPhoneEquipment(JToken o)=>(string)o["strefa"]=="TARG-W2"||
            PhoneEquipmentRoles.Contains((string)o["rola_slotu"]);
        public static LogicReport ValidateJson(string json,AssetRegistry registry)=>Validate(JObject.Parse(json),registry);
        public static LogicReport Validate(JObject p,AssetRegistry registry)
        {
            var report=new LogicReport();var objects=p["layout_ogrodu"]["obiekty"].ToArray();
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding {
                Rule="W2-r16-krajobraz",Id=id,Pass=ok,Message=message,State="start" });
            if(!(p["strefa_targu"]?["wielokat"] is JArray)&&p["strefa_targu"]==null)
            {
                Check("komplet wejscia",false,"brak wielokąta targu r16");return report;
            }
            if(!(p["strefa_targu"]?["wielokat"] is JArray)||!(p["strefy_r13"] is JArray)||
                !new[]{"X7-09","X7-09-lock","STAW-1","STAW-2"}.All(id=>objects.Count(o=>(string)o["id"]==id)==1))
            {
                Check("komplet wejscia",false,"brak lub duplikat obiektu/geometrii r16");return report;
            }
            JToken Item(string id)=>objects.Single(o=>(string)o["id"]==id);
            double[] Center(JToken o)=>new[]{(double)o["x"]+(double)o["w"]/2,(double)o["y"]+(double)o["h"]/2};
            var frame=p["definicja_kadru"]["granice_rzutowane_XY_u"];double k=1080/((double)frame[2]-(double)frame[0]);
            // Mirror the scene's full-alpha margin before a Unity hierarchy exists.
            // Renderer presence/enabled state remains checked by LayoutValidator.
            foreach(var o in objects.Where(IsPhoneEquipment))
            {
                var entry=registry.Get((string)o["rejestr"]);double units=registry.UnitsPerPixel(entry);
                var q=o["stopy"] is JArray feet?feet:new JArray(Center(o));
                double x=((double)q[0]-(double)q[1])/2,y=-((double)q[0]+(double)q[1])/4;
                double left=(x+(entry.AlphaX0-entry.PivotX*entry.PixelW)*units-(double)frame[0])*k;
                double right=(x+(entry.AlphaX1+1-entry.PivotX*entry.PixelW)*units-(double)frame[0])*k;
                double top=(-y-(entry.PixelH-entry.AlphaY0-entry.PivotY*entry.PixelH)*units-(double)frame[1])*k;
                double bottom=(-y-(entry.PixelH-entry.AlphaY1-1-entry.PivotY*entry.PixelH)*units-(double)frame[1])*k;
                Check((string)o["id"]+" kadr wyposazenia",left>=24&&right<=1056&&top>=24&&bottom<=2316,
                    $"pełna alfa, margines ≥24 px: [{left:F3}, {top:F3}, {right:F3}, {bottom:F3}]");
            }
            double[] Pixel(JToken o) {var q=Center(o);return new[]{((q[0]-q[1])/2-(double)frame[0])*k,((q[0]+q[1])/4-(double)frame[1])*k};}
            double[][] Polygon(JToken o)=>o.Select(q=>new[]{(double)q[0],(double)q[1]}).ToArray();
            var poly=Polygon(p["strefa_targu"]["wielokat"]);var lot=Item("X7-09");var marker=Item("X7-09-lock");
            var e=registry.Get((string)marker["rejestr"]);double u=registry.UnitsPerPixel(e);var c=Center(marker);
            double ax=(c[0]-c[1])/2,ay=-(c[0]+c[1])/4;
            double x0=ax+(e.AlphaX0-e.PivotX*e.PixelW)*u,x1=ax+(e.AlphaX1+1-e.PivotX*e.PixelW)*u;
            double y0=ay+(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u,y1=ay+(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u;
            double[] Inverse(double x,double y)=>new[]{x-2*y,-2*y-x};
            var sign=new[]{Inverse(x0,y0),Inverse(x1,y0),Inverse(x1,y1),Inverse(x0,y1)};
            double gap=PolygonDistance(poly,Polygon(lot["wielokat"])),signGap=PolygonDistance(poly,sign);
            Check("targ odstep kratka",gap>=1&&signGap>=1,$"od działki {gap:F3}, pełnej alfy tabliczki {signGap:F3} kratki; każde ≥1");
            foreach(var zone in p["strefy_r13"].Where(z=>(string)z["typ"]=="laka"))
            {
                string id=(string)zone["id"];var local=objects.Where(o=>(string)o["strefa"]==id).ToArray();
                var points=local.Where(o=>(string)o["rola_slotu"]=="laka_kwiatowa").Select(Pixel).ToArray();
                var remaining=new HashSet<int>(Enumerable.Range(0,points.Length));var sizes=new List<int>();
                while(remaining.Count>0)
                {
                    var queue=new Queue<int>();int first=remaining.First();remaining.Remove(first);queue.Enqueue(first);int n=0;
                    while(queue.Count>0) {
                        int i=queue.Dequeue();n++;var near=remaining.Where(j=>Distance(points[i],points[j])<=40).ToArray();
                        foreach(int j in near){remaining.Remove(j);queue.Enqueue(j);}
                    }sizes.Add(n);
                }
                Check(id+" kepy 3-7",sizes.Count>=4&&sizes.All(n=>n>=3&&n<=7),"rzeczywiste grupy przy 40 px: "+string.Join(",",sizes));
                Check(id+" drobne i krzewy",local.Count(o=>(string)o["rola_slotu"]=="podszyt_laki")>=10&&
                    local.Count(o=>(string)o["rola_slotu"]=="krzew_kwitnacy_laki")>=2,"drobne kwiaty/trawa i ≥2 większe kwitnące krzewy");
            }
            foreach(string pond in new[]{"STAW-1","STAW-2"})
            {
                double x=Pixel(Item(pond))[0];var detail=objects.Where(o=>(string)o["strefa"]==pond).ToArray();
                Check(pond+" obie strony",new[]{true,false}.All(left=>new[]{"trzciny_stawu","kamien_stawu"}.All(role=>
                    detail.Any(o=>(string)o["rola_slotu"]==role&&(Pixel(o)[0]<x)==left))),"trzciny i kamienie po obu stronach wody");
                var path=p["layout_ogrodu"]["sciezki"].SingleOrDefault(o=>(string)o["id"]=="P-r14-"+pond.ToLowerInvariant());
                Check(pond+" kamienne dojscie",(string)path?["nawierzchnia_r16"]=="kamienie w trawie","kamienne dojście po połączonej osi do ławki");
            }
            var places=(p["miejsca_r16"] as JArray)?.ToArray()??Array.Empty<JToken>();
            Check("miejsca rezerwa",places.Length>=1&&places.Length<=2,"jedno–dwa miejsca przy istniejących kłódkach/poziomach wg odległości");
            foreach(var place in places)
            {
                var o=Item((string)place["id"]);var parent=Item((string)place["dzialka"]);
                Check((string)o["id"]+" blokada",(bool?)o["zablokowany"]==true&&(bool?)o["aktywny_w_starcie"]==false&&
                    (bool?)o["dostepny_w_starcie"]==false&&(string)o["parent"]==(string)parent["id"]&&
                    (string)place["tabliczka"]==(string)parent["znacznik"]&&(int?)o["od_poziomu"]==(int?)parent["poziom_propozycja_W7"]&&
                    (int?)place["poziom"]==(int?)o["od_poziomu"],"zamknięte, bez produkcji, istniejąca kłódka i zgodny poziom działki");
            }
            return report;
        }
        static double Distance(double[] a,double[] b)=>Math.Sqrt(Math.Pow(a[0]-b[0],2)+Math.Pow(a[1]-b[1],2));
        static double PointSegment(double[] p,double[] a,double[] b)
        {
            double x=b[0]-a[0],y=b[1]-a[1],n=x*x+y*y;
            double t=n==0?0:Math.Max(0,Math.Min(1,((p[0]-a[0])*x+(p[1]-a[1])*y)/n));
            return Distance(p,new[]{a[0]+t*x,a[1]+t*y});
        }
        static double PolygonDistance(double[][] a,double[][] b)
        {
            bool Inside(double[] q,double[][] poly) {
                bool inside=false;for(int i=0;i<poly.Length;i++) {
                    var u=poly[i];var v=poly[(i+1)%poly.Length];
                    if((u[1]>q[1])!=(v[1]>q[1])&&q[0]<(v[0]-u[0])*(q[1]-u[1])/(v[1]-u[1])+u[0])inside=!inside;
                }return inside;
            }
            double result=double.MaxValue;
            for(int i=0;i<a.Length;i++)for(int j=0;j<b.Length;j++) {
                var u=a[i];var v=a[(i+1)%a.Length];var s=b[j];var t=b[(j+1)%b.Length];
                double Cross(double[] q,double[] r,double[] w)=>(r[0]-q[0])*(w[1]-q[1])-(r[1]-q[1])*(w[0]-q[0]);
                if(Cross(u,v,s)*Cross(u,v,t)<0&&Cross(s,t,u)*Cross(s,t,v)<0)return 0;
                result=Math.Min(result,Math.Min(Math.Min(PointSegment(u,s,t),PointSegment(v,s,t)),Math.Min(PointSegment(s,u,v),PointSegment(t,u,v))));
            }
            return Inside(a[0],b)||Inside(b[0],a)?0:result;
        }
    }
}
