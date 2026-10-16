// Executes the actual shared C# rules without the Unity Editor or a Python port.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Ember.SceneBuild;
using Ember.W2Farm;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

static class W2RulesTests
{
    static int Main(string[] args)
    {
        string path="Tools/SceneLoop/W2/Composition/";
        string text=File.ReadAllText(path+"w2.plan.json");
        var registry=AssetRegistry.Parse(File.ReadAllText(path+"w2.registry.json"));
        var cases=new List<object>();int fail=0;
        void Record(string name,bool ok,int findings)
        { cases.Add(new { name,pass=ok,findings });if(!ok)fail++;Console.WriteLine((ok?"PASS ":"FAIL ")+name); }
        var report=PlanLogicValidator.Validate(text,registry);
        Record("W2 rzeczywisty C# 0 FAIL",report.Pass,report.Findings.Count);
        var contract=W2PlanContract.Validate(text,registry);
        Record("W2 r12 kontrakt rzeczywisty C# 0 FAIL",contract.Pass,contract.Findings.Count);
        foreach(var f in contract.Fails)Console.WriteLine(f.Id+": "+f.Message);
        void ContractBroken(string name,Action<JObject> mutate,string expected)
        {
            var p=JObject.Parse(text);mutate(p);var result=W2PlanContract.Validate(p.ToString(),registry);
            Record(name,result.Fails.Any(f=>f.Id==expected),result.Findings.Count);
        }
        JToken[] Lots(JObject p)=>p["layout_ogrodu"]["obiekty"].Where(o=>(string)o["typ"]=="odblokowanie").ToArray();
        JToken Sign(JObject p)=>p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="X7-01-lock");
        const string lockFinding="klodki z dzialka i numerem";
        ContractBroken("r11 historyczny W7-drogowskaz odrzucony",p=> {
            var source=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/PLAN-r8.json"));
            var remnant=source["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="W7-drogowskaz").DeepClone();
            remnant["asset"]="Assets/ImportedEmber/Inbox/Props/lock-sign.png";
            ((JArray)p["layout_ogrodu"]["obiekty"]).Add(remnant);
        },lockFinding);
        ContractBroken("r11 brak roli odrzucony",p=>((JObject)Sign(p)).Remove("rola_slotu"),lockFinding);
        ContractBroken("r11 brak parenta odrzucony",p=>((JObject)Sign(p)).Remove("parent"),lockFinding);
        ContractBroken("r11 nieistniejaca dzialka odrzucona",p=>Sign(p)["parent"]="missing",lockFinding);
        ContractBroken("r11 duplikat powiazania odrzucony",p=>Sign(p)["parent"]="X7-02",lockFinding);
        ContractBroken("r11 brak numeru odrzucony",p=>Lots(p)[0]["tabliczka"]["poziom"]=0,lockFinding);
        ContractBroken("r11 brak sladu odrzucony",p=>Lots(p)[0]["wielokat"]=new JArray(),lockFinding);
        ContractBroken("r11 nieciagly obrys odrzucony",p=>Lots(p)[0]["w2_obrys"]["ciagly"]=false,lockFinding);
        ContractBroken("r11 brak plotu odrzucony",p=> {
            foreach(var fence in p["layout_ogrodu"]["obiekty"].Where(o=>(string)o["parent"]=="X7-01"&&(string)o["rola_slotu"]=="plot_dzialki").ToArray())fence.Remove();
        },lockFinding);
        ContractBroken("duplikat poziomu odrzucony",p=>Lots(p)[0]["poziom_propozycja_W7"]=Lots(p)[1]["poziom_propozycja_W7"].DeepClone(),"poziomy");
        ContractBroken("odwrotna kolejnosc poziomow odrzucona",p=> {
            var lots=Lots(p);var a=lots[0]["poziom_propozycja_W7"].DeepClone();lots[0]["poziom_propozycja_W7"]=lots[1]["poziom_propozycja_W7"].DeepClone();lots[1]["poziom_propozycja_W7"]=a;
        },"poziomy");
        ContractBroken("dawna kolejnosc rzutowana odrzucona",p=> {
            var lots=Lots(p).OrderBy(o=> {
                double x=(double)o["x"]+(double)o["w"]/2-10,y=(double)o["y"]+(double)o["h"]/2-10;
                return Math.Pow((x-y)/2,2)+Math.Pow((x+y)/4,2);
            }).ThenBy(o=>(string)o["id"],StringComparer.Ordinal).ToArray();
            var levels=lots.Select(o=>(int)o["poziom_propozycja_W7"]).OrderBy(v=>v).ToArray();
            for(int i=0;i<lots.Length;i++)lots[i]["poziom_propozycja_W7"]=levels[i];
        },"poziomy");
        ContractBroken("uciety obrys odrzucony",p=>Lots(p)[0]["wielokat"][0][0]=-1000,"X7-01 kadr");
        ContractBroken("ucieta tabliczka odrzucona",p=>p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="X7-01-lock")["x"]=-1000,"X7-01-lock kadr");
        ContractBroken("zmiana kosztu przeszkody odrzucona",p=>p["layout_ogrodu"]["obiekty"].First(o=>o["oczyszczanie"]!=null)["oczyszczanie"]["koszt"]["monety"]=0,"50 przeszkod r8");
        ContractBroken("przyspieszenie harmonogramu odrzucone",p=>p["harmonogram_odblokowan"]["wydarzenia"][3]["najwczesniej_minuta_konta"]=0,"harmonogram r8");
        ContractBroken("r12 brak placu odrzucony",p=>p.Remove("strefa_targu"),"plac targowy");
        ContractBroken("r12 targ dostepny od startu odrzucony",p=>p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="S")["zablokowany"]=false,"stragan wczesna blokada");
        ContractBroken("r12 pozny targ odrzucony",p=>p["strefa_targu"]["poziom"]=20,"plac targowy");
        ContractBroken("r12 brak dojscia targu odrzucony",p=>p["layout_ogrodu"]["sciezki"].Single(o=>(string)o["id"]=="P-stall").Remove(),"plac targowy");
        ContractBroken("r12 plot poza krawedzia odrzucony",p=> {
            var f=p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="X7-01-plot-00-0");f["y"]=(double)f["y"]+.3;
        },"X7-01-plot-00-0 krawedz");
        ContractBroken("r12 krzew na drodze odrzucony",p=> {
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="krzak");
            var q=p["layout_ogrodu"]["sciezki"].First()["punkty"][0];o["x"]=(double)q[0]-(double)o["w"]/2;o["y"]=(double)q[1]-(double)o["h"]/2;
        },((string)JObject.Parse(text)["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="krzak")["id"])+" poza droga");
        ContractBroken("r12 wspolna podstawa odrzucona",p=> {
            var shrubs=p["layout_ogrodu"]["obiekty"].Where(v=>(string)v["rola_slotu"]=="krzak").Take(2).ToArray();
            shrubs[1]["x"]=shrubs[0]["x"].DeepClone();shrubs[1]["y"]=shrubs[0]["y"].DeepClone();
        },"podstawy bez nakladania");
        ContractBroken("r13 brak stref odrzucony",p=>p.Remove("strefy_r13"),"strefy funkcjonalne");
        ContractBroken("r13 rozsyp kwiatow odrzucony",p=> {
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="laka_kwiatowa");o["x"]=10;o["y"]=40;
        },"kwiaty tylko na lakach");
        ContractBroken("r13 las na polanie odrzucony",p=> {
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="gaj");o["x"]=30;o["y"]=30;
        },"las tylko na skrajach");
        ContractBroken("r13 nieregularny sad odrzucony",p=> {
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="drzewo_sadu");o["x"]=(double)o["x"]+.4;
        },"sad w rzedach");
        ContractBroken("r13 gaszcz stawu odrzucony",p=> {
            var pond=p["layout_ogrodu"]["obiekty"].Single(v=>(string)v["id"]=="STAW-1");
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rola_slotu"]=="krzak");o["x"]=(double)pond["x"]+1;o["y"]=(double)pond["y"]+1;
        },"spokojne stawy");
        ContractBroken("r13 przypadkowe drzewo dzialki odrzucone",p=> {
            var o=p["layout_ogrodu"]["obiekty"].First(v=>(string)v["rodzaj_przeszkody"]=="drzewo");
            ((JObject)o).Remove("oczyszczanie");o["rola_slotu"]="gaj";
        },"drzewa na dzialkach usuwalne");
        ContractBroken("r13 brak sprzedawcy odrzucony",p=>p["layout_ogrodu"]["obiekty"].Single(v=>(string)v["id"]=="TARG-sprzedawca").Remove(),"duzy wyposazony targ");
        ContractBroken("r13 maly targ odrzucony",p=>p["strefa_targu"]["wielokat"]=JArray.Parse("[[0,0],[1,0],[1,1],[0,0]]"),"duzy wyposazony targ");
        ContractBroken("r13 targ poza kadrem odrzucony",p=>p["layout_ogrodu"]["obiekty"].Single(v=>(string)v["id"]=="TARG-nasiona")["x"]=-100,"caly targ w kadrze");
        ContractBroken("r13 sprzedawca w meblu odrzucony",p=> {
            var v=p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="TARG-sprzedawca");
            var t=p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="TARG-stol");v["x"]=t["x"].DeepClone();v["y"]=t["y"].DeepClone();
        },"sprzedawca bez przesloniec");
        var w1=PlanLogicValidator.Validate(File.ReadAllText("Tools/SceneLoop/Composition/w1-r6.plan.json"),AssetRegistry.Parse(File.ReadAllText("Tools/SceneLoop/Composition/w1-r6.registry.json")));
        Record("W1 r6 bez regresji",w1.Pass,w1.Findings.Count);
        void Broken(string name,string key,JToken value,string id)
        {
            var p=JObject.Parse(text);var stall=p["layout_ogrodu"]["obiekty"].Single(o=>(string)o["id"]=="S");
            stall[key]=value;
            var negative=PlanLogicValidator.Validate(p.ToString(),registry);
            Record(name,negative.Fails.Any(f=>f.Rule=="Stragan"&&f.Id==id),negative.Findings.Count);
        }
        Broken("wschodnia strona odrzucona","x",13.2,"W2 zachod i os domu");
        Broken("rog domu odrzucony","x",4.7,"W2 zachod i os domu");
        Broken("daleko od zachodniej drogi odrzucone","klient",new JArray(-40,1.6),"W2 zachodnia droga");
        Broken("klient za lada odrzucony","klient",new JArray(5.6,12.5),"W2 zachodnia droga");
        Broken("brak punktu klienta odrzucony","klient",null,"W2 zachodnia droga");
        Broken("zla podstawa W4 odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[3,1.2],\"front\":\"+y\"}"),"W2 rezerwacja W4");
        Broken("brama NE odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[1.8,1.2],\"front\":\"+y\",\"droga\":\"P01\",\"dojscie\":\"P-stall\",\"brama_klientow\":\"G-NE\"}"),"W2 zachodnia droga");
        Broken("nieistniejaca droga odrzucona","rezerwacja_W4",JObject.Parse("{\"footprint\":[1.8,1.2],\"front\":\"+y\",\"droga\":\"P404\",\"dojscie\":\"P-stall\",\"brama_klientow\":\"G-SW\"}"),"W2 zachodnia droga");
        File.WriteAllText(args[0],JsonConvert.SerializeObject(new { pass=fail==0,PASS=cases.Count-fail,FAIL=fail,cases },Formatting.Indented));
        Console.WriteLine($"Rzeczywisty C#: {cases.Count-fail} PASS / {fail} FAIL; bez Unity.");return fail==0?0:1;
    }
}
