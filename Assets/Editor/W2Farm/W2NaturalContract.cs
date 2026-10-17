using System;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;

namespace Ember.W2Farm
{
    // Shared by offline C#, Build and scene LayoutValidator. The statistical
    // checks measure actual positions and source art; changing IDs cannot pass.
    public static class W2NaturalContract
    {
        public static LogicReport ValidateJson(string json,AssetRegistry registry)=>Validate(JObject.Parse(json),registry);
        public static LogicReport Validate(JObject plan,AssetRegistry registry)
        {
            var report=new LogicReport();
            void Check(string id,bool ok,string detail)=>report.Findings.Add(new LogicFinding {
                Rule="W2-r14-naturalnosc",Id=id,Pass=ok,Message=detail,State="start" });
            var objects=plan["layout_ogrodu"]["obiekty"].ToArray();
            var zones=(plan["strefy_r13"] as JArray)?.ToArray()??Array.Empty<JToken>();
            var frame=plan["definicja_kadru"]["granice_rzutowane_XY_u"];
            double k=1080/((double)frame[2]-(double)frame[0]);
            double[] Pixel(double x,double y)=>new[]{((x-y)/2-(double)frame[0])*k,((x+y)/4-(double)frame[1])*k};
            double[] Point(JToken o)=>Pixel((double)o["x"]+(double)o["w"]/2,(double)o["y"]+(double)o["h"]/2);
            RegistryEntry Entry(JToken o)=>registry.Get((string)o["rejestr"]);
            string Source(JToken o)=>(string)Entry(o).Metadata["oryginal_r14"]??Entry(o).Sprite;
            double Distance(double[] a,double[] b)=>Math.Sqrt(Math.Pow(a[0]-b[0],2)+Math.Pow(a[1]-b[1],2));
            double Std(double[] a)=>a.Length==0?0:Math.Sqrt(a.Average(v=>Math.Pow(v-a.Average(),2)));
            foreach(var zone in zones.Where(z=>(string)z["typ"]=="laka"))
            {
                string id=(string)zone["id"];
                var flowers=objects.Where(o=>(string)o["strefa"]==id&&(string)o["rola_slotu"]=="laka_kwiatowa").ToArray();
                var points=flowers.Select(Point).ToArray();
                var nearest=points.Select((p,i)=>Enumerable.Range(0,points.Length).Where(j=>j!=i)
                    .OrderBy(j=>Distance(p,points[j])).DefaultIfEmpty(-1).First()).ToArray();
                var spacing=points.Select((p,i)=>nearest[i]<0?0:Distance(p,points[nearest[i]])).ToArray();
                double cv=spacing.Length==0||spacing.Average()==0?0:Std(spacing)/spacing.Average();
                Check(id+" odstepy",flowers.Length>=20&&flowers.Length<=45&&cv>=.24,$"20–45 kęp; odstępy CV {cv:F3} ≥0,24; bez siatki");
                Check(id+" sasiedzi",flowers.Select((o,i)=>nearest[i]<0||spacing[i]>25||Source(o)!=Source(flowers[nearest[i]])).All(v=>v),
                    "zero najbliższych sąsiadów do 25 px z tym samym źródłowym rysunkiem, także przy różnych rozmiarach");
                int inner=points.Count(p=>Math.Pow((p[0]-(double)zone["center_px"][0])/(double)zone["radius_px"][0],2)+
                    Math.Pow((p[1]-(double)zone["center_px"][1])/(double)zone["radius_px"][1],2)<=.55*.55);
                double density=(inner/(.55*.55))/(Math.Max(1,flowers.Length-inner)/(1-.55*.55));
                Check(id+" gestosc",density>=1.5,$"gęstość środka / brzegu {density:F3} ≥1,5");
                var species=flowers.GroupBy(Source).ToArray();
                Check(id+" gatunki",species.Length>=5&&species.All(g=>g.Count()<=flowers.Length*.45),"≥5 źródłowych gatunków/kolorów, żaden >45%");
                var widths=flowers.Select(o=>Entry(o).ScaleRelativeToHouse*4.4*k).ToArray();
                var ordered=widths.OrderBy(v=>v).ToArray();
                double median=ordered.Length==0?0:(ordered[(ordered.Length-1)/2]+ordered[ordered.Length/2])/2;
                Check(id+" skala",widths.Length>0&&widths.Min()>=20&&median>=26&&widths.Max()<=70&&widths.Select(v=>Math.Round(v,2)).Distinct().Count()>=4,
                    "czytelne kępy 20–70 px, mediana ≥26 px, ≥4 rozmiary; bez konfetti");
            }
            foreach(string side in new[]{"LAS-W","LAS-E"})
            {
                var trees=objects.Where(o=>(string)o["strefa"]==side&&(string)o["rola_slotu"]=="gaj").ToArray();
                var species=trees.GroupBy(o=>(string)Entry(o).Metadata["gatunek_r14"]??Source(o)).ToArray();
                var sizes=trees.Select(o=>Entry(o).ScaleRelativeToHouse).Distinct().ToArray();
                Check(side+" gatunki",species.Length>=4&&species.All(g=>g.Count()>=trees.Length*.04),"mieszane liściaste, iglaste i dwa dzikie owocowe; każdy ≥4%");
                Check(side+" rozmiary",sizes.Length>=3&&sizes.Max()>=1.45*sizes.Min(),"≥3 rozmiary, największy ≥1,45 najmniejszego");
                var points=trees.Select(Point).ToArray();
                double Edge(double[] p)=>side=="LAS-W"?p[0]:1080-p[0];
                var edge=Enumerable.Range(0,23).Select(i=>points.Where(p=>p[1]>=i*100&&p[1]<(i+1)*100).Select(Edge).DefaultIfEmpty(0).Max()).ToArray();
                Check(side+" krawedz",Std(edge)>=22&&points.Count(p=>Edge(p)>220)>=3,"zatoki skraju: odchylenie ≥22 px; pojedyncze drzewa wychodzą na polanę");
                Check(side+" podszyt",objects.Count(o=>(string)o["strefa"]==side&&(string)o["rola_slotu"]=="krzak"&&Edge(Point(o))>100&&Edge(Point(o))<295)>=12,
                    "≥12 krzewów przy wewnętrznej krawędzi lasu");
            }
            double[][] Alpha(JToken o,double pad=0)
            {
                var e=Entry(o);double u=registry.UnitsPerPixel(e)*k;var q=Point(o);
                double a=q[0]+(e.AlphaX0-e.PivotX*e.PixelW)*u-pad,c=q[0]+(e.AlphaX1+1-e.PivotX*e.PixelW)*u+pad;
                double b=q[1]-(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u-pad,d=q[1]-(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u+pad;
                return new[]{new[]{a,b},new[]{c,b},new[]{c,d},new[]{a,d}};
            }
            var market=plan["strefa_targu"];var poly=(market?["wielokat"] as JArray)?.Select(q=>Pixel((double)q[0],(double)q[1])).ToArray()??Array.Empty<double[]>();
            bool Fits(double[] q)=>q[0]>=36&&q[0]<=1044&&q[1]>=36&&q[1]<=2304;
            Check("targ calosc kadr",poly.Length>=4&&poly.All(Fits),"cały bruk ≥36 px od krawędzi telefonu");
            foreach(var lot in objects.Where(o=>(string)o["typ"]=="odblokowanie"))
            {
                var outline=lot["wielokat"].Select(q=>Pixel((double)q[0],(double)q[1])).ToArray();
                Check((string)lot["id"]+" poza targiem",!Intersects(poly,outline),"bruk poza działką");
                var sign=objects.SingleOrDefault(o=>(string)o["id"]==(string)lot["id"]+"-lock");
                if(sign!=null)Check((string)sign["id"]+" poza targiem",!Intersects(poly,Alpha(sign,24)),"bruk poza pełną alfą tabliczki +24 px");
            }
            var stall=objects.Single(o=>(string)o["id"]=="S");var s=Point(stall);
            var equipment=objects.Where(o=>(string)o["strefa"]=="TARG-W2").ToArray();
            var goods=equipment.Where(o=>(string)o["rola_slotu"]=="towar_targu").Select(Point).ToArray();
            Check("targ uklad",poly.Length>=4&&Math.Abs(s[0]-(poly.Min(q=>q[0])+poly.Max(q=>q[0]))/2)<.2*(poly.Max(q=>q[0])-poly.Min(q=>q[0]))&&
                s[1]<=poly.Min(q=>q[1])+.48*(poly.Max(q=>q[1])-poly.Min(q=>q[1]))&&goods.Length>=2&&goods.Min(q=>q[0])<s[0]-50&&goods.Max(q=>q[0])>s[0]+50,
                "stoisko pośrodku tylnej części placu, towar po obu stronach");
            var marker=objects.Single(o=>(string)o["id"]=="TARG-lock");
            var ten=objects.Single(o=>(string)o["id"]=="X7-09-lock");
            var entry=(market?["wejscie_px"] as JArray)?.Select(v=>(double)v).ToArray();
            Check("targ 2 wejscie",entry!=null&&Distance(Point(marker),entry)<=65&&!Intersects(Alpha(marker,8),Alpha(ten,8)),"2 przy wejściu, osobno od 10");
            Check("targ tabliczka stoisko",!Intersects(Alpha(marker),Alpha(stall)),"tabliczka wejścia nie przesłania stoiska");
            foreach(var o in equipment)
            {
                Check((string)o["id"]+" kadr r14",Alpha(o).All(Fits),"pełna alfa wyposażenia ≥36 px od krawędzi");
                foreach(var sign in objects.Where(v=>(string)v["rola_slotu"]=="tabliczka_lock_sign"))
                    Check((string)o["id"]+" / "+(string)sign["id"],!Intersects(Alpha(o,4),Alpha(sign,4)),"wyposażenie nie nachodzi na tabliczkę działki");
            }
            var accentIds=(plan["akcenty_r14"] as JArray)?.Select(v=>(string)v).ToArray()??Array.Empty<string>();
            var accents=objects.Where(o=>accentIds.Contains((string)o["id"])).ToArray();
            Check("polany akcenty",accents.Length>=6&&accents.Length<=8&&accents.Count(o=>(string)o["rola_slotu"]=="soliter")==2&&
                accents.Count(o=>(string)o["rola_slotu"]=="drogowskaz")==1&&accents.Count(o=>(string)o["rola_slotu"]=="kwietnik_rozwidlenia")==2,
                "oszczędne solitery, kamienie, dwa kwietniki przy rozwidleniach i drogowskaz");
            foreach(string pond in new[]{"STAW-1","STAW-2"})
            {
                var bench=objects.Single(o=>(string)o["id"]==pond+"-oprawa-0");
                var path=plan["layout_ogrodu"]["sciezki"].SingleOrDefault(o=>(string)o["id"]=="P-r14-"+pond.ToLowerInvariant());
                var target=bench["podejscie"]?.Select(v=>(double)v).ToArray();
                Check(pond+" dojscie",path!=null&&target!=null&&Distance(path["punkty"].Last.Select(v=>(double)v).ToArray(),target)<.01,"połączona ścieżka do ławki stawu");
            }
            var groups=(plan["grupy_r15"] as JArray)?.ToArray()??Array.Empty<JToken>();
            var groupIds=groups.SelectMany(g=>g["obiekty"].Select(v=>(string)v)).ToArray();
            var interior=objects.Where(o=>groupIds.Contains((string)o["id"])).ToArray();
            var grove=interior.Where(o=>(string)o["rola_slotu"]=="drzewo_zagajnika").ToArray();
            Check("srodek strefy",groups.Length>=8&&groupIds.All(id=>objects.Any(o=>(string)o["id"]==id))&&grove.Length>=15&&
                grove.Count(o=>Point(o)[1]>1450)>=10&&grove.Any(o=>Point(o)[1]<700),"grupy wnętrza, zagajnik północny i południowy");
            Check("srodek zbiory",interior.Count(o=>(string)o["rola_slotu"]=="miedza")>=6&&
                interior.Count(o=>(string)o["rola_slotu"]=="snop_zboza")>=3&&interior.Count(o=>(string)o["rola_slotu"]=="skrzynia_zbiorow")>=3,
                "miedze, snopy i skrzynie w trzech miejscach odkładania zbiorów");
            Check("srodek kadr",interior.All(o=>Alpha(o).All(q=>q[0]>=24&&q[0]<=1056&&q[1]>=24&&q[1]<=2316)),"pełna alfa akcentów w telefonie");
            var reserve=objects.SingleOrDefault(o=>(string)o["id"]=="TARG-rezerwa");
            Check("targ rezerwa",reserve!=null&&(bool?)reserve["zablokowany"]==true&&(string)reserve["stan_odblokowania"]=="Locked"&&
                (bool?)reserve["aktywny_w_starcie"]==false,"drugie stoisko zamknięte na później");
            var pots=equipment.Where(o=>(string)o["rola_slotu"]=="kwiaty_targu").Select(Point).ToArray();
            Check("targ zycie",equipment.Count(o=>(string)o["rejestr"]=="r15-basket")>=2&&goods.Length>=4&&pots.Length>=3&&
                entry!=null&&pots.Any(q=>q[0]<entry[0])&&pots.Any(q=>q[0]>entry[0]),"kosze, warzywa, donice po obu stronach wejścia");
            return report;
        }
        static bool Intersects(double[][] a,double[][] b)
        {
            if(a.Length<3||b.Length<3)return true;
            double Cross(double[] p,double[] q,double[] r)=>(q[0]-p[0])*(r[1]-p[1])-(q[1]-p[1])*(r[0]-p[0]);
            bool On(double[] p,double[] q,double[] r)=>Math.Abs(Cross(p,q,r))<1e-6&&r[0]>=Math.Min(p[0],q[0])-1e-6&&r[0]<=Math.Max(p[0],q[0])+1e-6&&r[1]>=Math.Min(p[1],q[1])-1e-6&&r[1]<=Math.Max(p[1],q[1])+1e-6;
            bool Inside(double[] p,double[][] poly) {
                bool inside=false;for(int i=0;i<poly.Length;i++) {
                    var u=poly[i];var v=poly[(i+1)%poly.Length];if(On(u,v,p))return true;
                    if((u[1]>p[1])!=(v[1]>p[1])&&p[0]<(v[0]-u[0])*(p[1]-u[1])/(v[1]-u[1])+u[0])inside=!inside;
                }return inside;
            }
            for(int i=0;i<a.Length;i++)for(int j=0;j<b.Length;j++) {
                var u=a[i];var v=a[(i+1)%a.Length];var s=b[j];var t=b[(j+1)%b.Length];
                if(Cross(u,v,s)*Cross(u,v,t)<0&&Cross(s,t,u)*Cross(s,t,v)<0||On(u,v,s)||On(u,v,t)||On(s,t,u)||On(s,t,v))return true;
            }
            return Inside(a[0],b)||Inside(b[0],a);
        }
    }
}
