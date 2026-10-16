using System;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;

namespace Ember.W2Farm
{
    // Functional layout checks shared by the scene validator and the offline
    // C# runner. Coordinates use the immutable phone projection, not a crop.
    public static class W2ZoneContract
    {
        public static LogicReport Validate(JObject p,AssetRegistry registry)
        {
            var report=new LogicReport();
            void Check(string id,bool ok,string detail)=>report.Findings.Add(new LogicFinding {
                Rule="W2-r13-strefy",Id=id,Pass=ok,Message=detail,State="start" });
            var objects=p["layout_ogrodu"]["obiekty"].ToArray();
            var zones=(p["strefy_r13"] as JArray)?.ToArray()??Array.Empty<JToken>();
            var frame=p["definicja_kadru"]["granice_rzutowane_XY_u"];double k=1080/((double)frame[2]-(double)frame[0]);
            double[] Pixel(JToken o) {
                double x=(double)o["x"]+(double)o["w"]/2,y=(double)o["y"]+(double)o["h"]/2;
                return new[]{((x-y)/2-(double)frame[0])*k,((x+y)/4-(double)frame[1])*k};
            }
            bool Core(JToken o)=>(double)o["x"]>=0&&(double)o["y"]>=0&&
                (double)o["x"]+(double)o["w"]<=20&&(double)o["y"]+(double)o["h"]<=20;
            bool Ellipse(JToken o,JToken z,string radius="radius_px") {
                var q=Pixel(o);return Math.Pow((q[0]-(double)z["center_px"][0])/(double)z[radius][0],2)+
                    Math.Pow((q[1]-(double)z["center_px"][1])/(double)z[radius][1],2)<=1.0001;
            }
            Check("strefy funkcjonalne",zones.Count(z=>(string)z["typ"]=="sad")==1&&
                zones.Count(z=>(string)z["typ"]=="laka")==2&&zones.Count(z=>(string)z["typ"]=="las")==2&&
                zones.Count(z=>(string)z["typ"]=="staw")==2&&zones.Count(z=>(string)z["typ"]=="polana")>=2,
                "jeden sad, dwie łąki, dwa skraje lasu, dwa stawy i spokojne polany");
            var orchard=zones.SingleOrDefault(z=>(string)z["typ"]=="sad");
            var fruit=objects.Where(o=>(string)o["rola_slotu"]=="drzewo_sadu").ToArray();
            Check("sad w rzedach",orchard!=null&&fruit.Length>=18&&fruit.All(o=>
                (string)o["strefa"]==(string)orchard["id"]&&o["parent"]==null&&o["w_rezerwacji"]==null&&
                (string)o["asset"]!=null&&((string)o["asset"]).Contains("summer")&&
                o["rzad"]!=null&&o["kolumna"]!=null&&
                Math.Abs((double)o["x"]+(double)o["w"]/2-(double)orchard["origin"][0]-(int)o["kolumna"]*(double)orchard["spacing"])<.001&&
                Math.Abs((double)o["y"]+(double)o["h"]/2-(double)orchard["origin"][1]-(int)o["rzad"]*(double)orchard["spacing"])<.001),
                "co najmniej 18 owocowych drzew w jednym sadzie; dokładne rzędy, bez przypadkowych przesunięć");
            var flowers=objects.Where(o=>!Core(o)&&((string)o["rola_slotu"]=="laka_kwiatowa"||(string)o["rola_slotu"]=="rabata_kwiatowa")).ToArray();
            Check("kwiaty tylko na lakach",flowers.Length>=30&&flowers.All(o=>zones.Any(z=>
                (string)z["typ"]=="laka"&&(string)z["id"]==(string)o["strefa"]&&Ellipse(o,z)))&&
                zones.Where(z=>(string)z["typ"]=="laka").All(z=>flowers.Count(o=>(string)o["strefa"]==(string)z["id"])>=12),
                "kwiaty poza chronionym rdzeniem skupione w dwóch łąkach, bez rozsypu pomiędzy nimi");
            var forest=objects.Where(o=>!Core(o)&&((string)o["rola_slotu"]=="gaj"||(string)o["rola_slotu"]=="krzak")).ToArray();
            Check("las tylko na skrajach",forest.Length>500&&forest.All(o=> {
                var q=Pixel(o);return ((string)o["strefa"]=="LAS-W"&&q[0]<=295)||((string)o["strefa"]=="LAS-E"&&q[0]>=785);
            }),"las i podszyt tylko na skrajach, bez drzew/krzewów rozsypanych na polanach");
            Check("las gestnieje ku krawedzi",new[]{"LAS-W","LAS-E"}.All(side=> {
                var trees=forest.Where(o=>(string)o["strefa"]==side&&(string)o["rola_slotu"]=="gaj").ToArray();
                double Edge(JToken o)=>side=="LAS-W"?Pixel(o)[0]:1080-Pixel(o)[0];
                return trees.Count(o=>Edge(o)>=0&&Edge(o)<100)>trees.Count(o=>Edge(o)>=160&&Edge(o)<260)*1.15&&
                    trees.Select(o=>(string)o["rejestr"]).Distinct().Count()>=2;
            }),"zewnętrzny pas 100 px gęstszy niż wewnętrzny; liściaste i iglaki");
            var nature=objects.Where(o=>!Core(o)&&new[]{"gaj","krzak","drzewo_sadu","laka_kwiatowa","rabata_kwiatowa"}.Contains((string)o["rola_slotu"])).ToArray();
            Check("otwarte polany",zones.Where(z=>(string)z["typ"]=="polana").All(z=>!nature.Any(o=>Ellipse(o,z))),
                "wyznaczone polany wolne od nasadzeń");
            Check("spokojne stawy",zones.Where(z=>(string)z["typ"]=="staw").All(z=>
                !nature.Any(o=>Ellipse(o,z,"polana_radius_px"))&&
                objects.Any(o=>(string)o["strefa"]==(string)z["id"]&&(string)o["rola_slotu"]=="lawka_stawu")&&
                objects.Count(o=>(string)o["strefa"]==(string)z["id"]&&(string)o["rola_slotu"]=="trzciny_stawu")>=2&&
                objects.Any(o=>(string)o["strefa"]==(string)z["id"]&&(string)o["rola_slotu"]=="kamien_stawu")),
                "wokół wody polana, ławka, rośliny brzegowe i kamień; zero gąszczu");
            var lots=objects.Where(o=>(string)o["typ"]=="odblokowanie").ToArray();
            var inLots=objects.Where(o=>lots.Any(l=> {
                var b=W2ContactGeometry.Base(o);var a=W2ContactGeometry.Base(l);
                return o!=l&&b[0]>=a[0]+.2&&b[2]<=a[2]-.2&&b[1]>=a[1]+.2&&b[3]<=a[3]-.2;
            })&&new[]{"gaj","krzak","drzewo_sadu","przeszkoda_do_oczyszczenia"}.Contains((string)o["rola_slotu"])).ToArray();
            Check("drzewa na dzialkach usuwalne",inLots.All(o=>o["oczyszczanie"]!=null&&
                (string)o["rola_slotu"]=="przeszkoda_do_oczyszczenia"&&lots.Any(l=>(string)l["id"]==(string)o["przy_dzialce"])),
                "drzewa/krzewy wewnątrz działek wyłącznie jako jawne przeszkody");
            var market=p["strefa_targu"];var polygon=(market?["wielokat"] as JArray)?.ToArray()??Array.Empty<JToken>();
            double area=0;for(int i=0;i<polygon.Length-1;i++)area+=(double)polygon[i][0]*(double)polygon[i+1][1]-(double)polygon[i+1][0]*(double)polygon[i][1];
            var equipment=objects.Where(o=>(string)o["strefa"]=="TARG-W2").ToArray();
            Check("duzy wyposazony targ",Math.Abs(area)/2>=110&&equipment.Any(o=>(string)o["rola_slotu"]=="sprzedawca_targu")&&
                equipment.Count(o=>(string)o["rola_slotu"]=="towar_targu")>=2&&equipment.Any(o=>(string)o["rola_slotu"]=="nasiona_targu")&&
                equipment.Count(o=>(string)o["rola_slotu"]=="kwiaty_targu")>=2&&equipment.Count(o=>(string)o["rola_slotu"]=="wyposazenie_targu")>=2,
                "duży plac ≥110 kratek², sprzedawca, dwa kosze/skrzynie towaru, nasiona, donice i meble");
            double[] Alpha(JToken o) {
                var e=registry.Get((string)o["rejestr"]);double u=registry.UnitsPerPixel(e);var q=Pixel(o);
                return new[]{q[0]+(e.AlphaX0-e.PivotX*e.PixelW)*u*k,
                    q[1]-(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u*k,
                    q[0]+(e.AlphaX1+1-e.PivotX*e.PixelW)*u*k,
                    q[1]-(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u*k};
            }
            var vendor=equipment.SingleOrDefault(o=>(string)o["rola_slotu"]=="sprzedawca_targu");
            Check("sprzedawca bez przesloniec",vendor!=null&&equipment.Where(o=>o!=vendor).All(o=>
                !W2ContactGeometry.Overlap(Alpha(vendor),Alpha(o))),"pełna sylwetka sprzedawcy wolna od wyposażenia i tabliczki");
            bool Fits(JToken o) {
                var e=registry.Get((string)o["rejestr"]);if(e==null)return false;
                double u=registry.UnitsPerPixel(e);var q=Pixel(o);
                double a=q[0]+(e.AlphaX0-e.PivotX*e.PixelW)*u*k,b=q[0]+(e.AlphaX1+1-e.PivotX*e.PixelW)*u*k;
                double c=q[1]-(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u*k,d=q[1]-(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u*k;
                return a>=24&&b<=1056&&c>=24&&d<=2316;
            }
            Check("caly targ w kadrze",equipment.All(Fits)&&polygon.All(q=> {
                double x=(((double)q[0]-(double)q[1])/2-(double)frame[0])*k,
                    y=(((double)q[0]+(double)q[1])/4-(double)frame[1])*k;
                return x>=24&&x<=1056&&y>=24&&y<=2316;
            }),"cały plac i alfa wyposażenia z marginesem 24 px w stałym telefonie");
            return report;
        }
    }
}
