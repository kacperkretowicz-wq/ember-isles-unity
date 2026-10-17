using System;
using System.Collections.Generic;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;

namespace Ember.W2Farm
{
    // Geometry of the contact area, in logical tiles. An upright canopy may
    // meet another canopy; its trunk must never stand on a path or in a fence.
    public static class W2ContactGeometry
    {
        static readonly HashSet<string> Nature=new HashSet<string> {
            "gaj","krzak","laka_kwiatowa","rabata_kwiatowa","kamien","przeszkoda_do_oczyszczenia","drzewo_sadu","staw_ozdobny","kwiaty_targu","lawka_stawu","trzciny_stawu","kamien_stawu","wyposazenie_targu","sprzedawca_targu","towar_targu","nasiona_targu","soliter","kwietnik_rozwidlenia","drogowskaz","drzewo_zagajnika","miedza","snop_zboza","skrzynia_zbiorow","rezerwa_targu","podszyt_laki","krzew_kwitnacy_laki","pasieka_rezerwa" };
        public static double[] Base(JToken o)=>new[]{(double)o["x"],(double)o["y"],(double)o["x"]+(double)o["w"],(double)o["y"]+(double)o["h"]};
        public static bool Overlap(double[] a,double[] b,double pad=0)=>a[0]<b[2]+pad&&a[2]>b[0]-pad&&a[1]<b[3]+pad&&a[3]>b[1]-pad;
        public static double[] Contact(JToken o,AssetRegistry registry)
        {
            var e=registry.Get((string)o["rejestr"]);double u=registry.UnitsPerPixel(e);
            var q=Base(o);double x=(q[0]+q[2])/2,y=(q[1]+q[3])/2;
            if(o["stopy"] is JArray feet) {x=(double)feet[0];y=(double)feet[1];}
            if(e.Metadata["dolne_18_alfa_r14"] is JArray band)
                return new[]{x+(double)band[0],y+(double)band[1],x+(double)band[2],y+(double)band[3]};
            double ax=(x-y)/2,ay=-(x+y)/4;
            double left=ax+(e.AlphaX0-e.PivotX*e.PixelW)*u,right=ax+(e.AlphaX1+1-e.PivotX*e.PixelW)*u;
            double bottom=ay+(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u,top=ay+(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u;
            string role=(string)o["rola_slotu"];
            bool wide=role=="laka_kwiatowa"||role=="rabata_kwiatowa"||role=="staw_ozdobny"||role=="kwiaty_targu"||role=="kwietnik_rozwidlenia"||role=="krzew_kwitnacy_laki"||role=="podszyt_laki";
            bool tree=role=="gaj"||role=="drzewo_sadu"||role=="soliter"||role=="drzewo_zagajnika"||(string)o["rodzaj_przeszkody"]=="drzewo";
            double rx=(right-left)*(wide?.44:tree?.10:.22),ry=(top-bottom)*(wide?.20:.055);
            double cx=(left+right)/2,cy=bottom+ry;
            var points=new List<double[]>();
            foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1}) {
                double xx=cx+sx*rx,yy=cy+sy*ry;points.Add(new[]{xx-2*yy,-2*yy-xx});
            }
            return new[]{points.Min(p=>p[0]),points.Min(p=>p[1]),points.Max(p=>p[0]),points.Max(p=>p[1])};
        }
        public static LogicReport Validate(JObject plan,AssetRegistry registry)
        {
            var report=new LogicReport();var objects=plan["layout_ogrodu"]["obiekty"].ToArray();
            var ribbons=new List<double[]>();
            foreach(var path in plan["layout_ogrodu"]["sciezki"])
            {
                var pts=path["punkty"].ToArray();double m=(double)path["szerokosc_kafelki"]/2+.02;
                for(int i=1;i<pts.Length;i++)ribbons.Add(new[]{
                    Math.Min((double)pts[i-1][0],(double)pts[i][0])-m,Math.Min((double)pts[i-1][1],(double)pts[i][1])-m,
                    Math.Max((double)pts[i-1][0],(double)pts[i][0])+m,Math.Max((double)pts[i-1][1],(double)pts[i][1])+m});
            }
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding {Rule="W2-r12-kontakt",Id=id,Pass=ok,Message=message,State="start"});
            var fences=objects.Where(o=>(string)o["rola_slotu"]=="plot_dzialki").ToArray();
            foreach(var o in objects.Where(o=>Nature.Contains((string)o["rola_slotu"]??"")))
            {
                var contact=Contact(o,registry);var footprint=Base(o);
                Check((string)o["id"]+" poza droga",!ribbons.Any(b=>Overlap(contact,b)||Overlap(footprint,b)),"rzeczywisty kontakt i podstawa poza drogami");
                Check((string)o["id"]+" poza plotem",!fences.Any(f=>Overlap(contact,Base(f),.04)),"kontakt poza ogrodzeniami działek");
            }
            var planting=objects.Where(o=>Nature.Contains((string)o["rola_slotu"]??"")).ToArray();
            var contacts=planting.Select(o=>Contact(o,registry)).ToArray();var footprints=planting.Select(Base).ToArray();
            bool disjoint=true;
            for(int i=0;i<planting.Length&&disjoint;i++)for(int j=i+1;j<planting.Length;j++)
                if(Overlap(contacts[i],contacts[j])||Overlap(footprints[i],footprints[j])) {disjoint=false;break;}
            Check("podstawy bez nakladania",disjoint,"oddzielne kontakty i podstawy wszystkich nasadzeń/stawów");
            foreach(var fence in fences)
            {
                var lot=objects.Single(o=>(string)o["id"]==(string)fence["parent"]);var f=Base(fence);var l=Base(lot);
                double delta=(double)fence["w"]>(double)fence["h"]?
                    Math.Min(Math.Abs((f[1]+f[3])/2-l[1]),Math.Abs((f[1]+f[3])/2-l[3])):
                    Math.Min(Math.Abs((f[0]+f[2])/2-l[0]),Math.Abs((f[0]+f[2])/2-l[2]));
                Check((string)fence["id"]+" krawedz",delta<=.001,"oś przęsła dokładnie wzdłuż krawędzi działki");
            }
            return report;
        }
    }
}
