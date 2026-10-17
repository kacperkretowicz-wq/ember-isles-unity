using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Ember.SceneBuild
{
    // Which approval statuses a build accepts. Geometry layers W1/W2 may use conditional assets (ARCHITEKTURA §15).
    public enum AssetGate { Final, GeometryW1 }

    public sealed class RegistryShadow
    {
        public string Mode="podstawa", Color;
        public double Width=1, Height=1, OffsetX, OffsetY, Alpha;
    }

    public sealed class RegistryEntry
    {
        public string Id, Name, Sprite, Role, Status, StatusSource, Anchor, Layer, Notes, ScaleDimension, ScaleLike, FurnitureRole, SeatDirection, Orientation;
        public bool InScene, YSort;
        public double ScaleRelativeToHouse, PivotX, PivotY, BaseW, BaseH;
        public int PixelW, PixelH, AlphaX0, AlphaY0, AlphaX1, AlphaY1;
        public string[] Types=Array.Empty<string>();
        public RegistryShadow Shadow;
        public JObject Style;
        // Preserve all registry metadata: the barrel ban must also catch nested/unknown fields.
        public JObject Metadata;
        public bool IsSprite => !string.IsNullOrEmpty(Sprite);
        public int AlphaW => AlphaX1-AlphaX0+1;
        public int AlphaH => AlphaY1-AlphaY0+1;
        // Alpha box in normalized canvas coordinates, origin bottom-left (Unity sprite convention).
        public double AlphaLeft => AlphaX0/(double)PixelW;
        public double AlphaRight => (AlphaX1+1)/(double)PixelW;
        public double AlphaBottom => 1-(AlphaY1+1)/(double)PixelH;
        public double AlphaTop => 1-AlphaY0/(double)PixelH;
        public double StyleNumber(string key,double fallback) { var t=Style?[key]; return t==null?fallback:(double)t; }
        public string StyleText(string key,string fallback) => (string)Style?[key]??fallback;
    }

    public sealed class Resolution
    {
        public RegistryEntry Entry;
        public string Error, Warning;
        public bool Ok => Error==null;
    }

    public sealed class AssetRegistry
    {
        public const string DefaultPath="Docs/Plan/PlanSceny/assety.json";
        public double TileWidth=1, TileHeight=.65, ReferenceWidthTiles;
        public string ReferenceId;
        public string ShadowColor="#4A4026";
        public double ShadowAlpha=.18, ShadowAlphaMin=.12, ShadowAlphaMax=.28, ShadowMinHeight=.12, ShadowCoverage=.7;
        public List<string> IconPrefixes=new List<string>();
        public List<RegistryEntry> Entries=new List<RegistryEntry>();

        static double Num(JToken t,string key,double? fallback=null)
        {
            var v=t?[key];
            if(v==null) { if(fallback.HasValue) return fallback.Value; throw new FormatException("Rejestr: brak pola '"+key+"'"); }
            double d=(double)v;
            if(double.IsNaN(d)||double.IsInfinity(d)) throw new FormatException("Rejestr: wartość nieskończona '"+key+"'");
            return d;
        }
        static int[] Ints(JToken t,string key,int count)
        {
            var a=t?[key] as JArray;
            if(a==null||a.Count!=count) throw new FormatException("Rejestr: pole '"+key+"' wymaga "+count+" liczb ("+(string)t?["id"]+")");
            return a.Select(x=>(int)x).ToArray();
        }
        static double[] Doubles(JToken t,string key,int count)
        {
            var a=t?[key] as JArray;
            if(a==null||a.Count!=count) throw new FormatException("Rejestr: pole '"+key+"' wymaga "+count+" liczb ("+(string)t?["id"]+")");
            return a.Select(x=>(double)x).ToArray();
        }

        public static AssetRegistry Parse(string json)
        {
            var root=JObject.Parse(json);
            if((int?)root["schema_version"]!=1) throw new FormatException("Rejestr: oczekiwano schema_version 1");
            var r=new AssetRegistry();
            var grid=root["siatka"]??throw new FormatException("Rejestr: brak 'siatka'");
            r.TileWidth=Num(grid,"tile_width"); r.TileHeight=Num(grid,"tile_height");
            if(r.TileWidth<=0||r.TileHeight<=0) throw new FormatException("Rejestr: siatka musi mieć dodatnie wymiary");
            var reference=root["odniesienie"]??throw new FormatException("Rejestr: brak 'odniesienie'");
            r.ReferenceId=(string)reference["asset"]; r.ReferenceWidthTiles=Num(reference,"szerokosc_kafelki");
            var shadow=root["cien_standard"];
            if(shadow!=null)
            {
                r.ShadowColor=(string)shadow["kolor"]??r.ShadowColor; r.ShadowAlpha=Num(shadow,"alfa",r.ShadowAlpha);
                r.ShadowAlphaMin=Num(shadow,"alfa_min",r.ShadowAlphaMin); r.ShadowAlphaMax=Num(shadow,"alfa_max",r.ShadowAlphaMax);
                r.ShadowMinHeight=Num(shadow,"min_wysokosc_u",r.ShadowMinHeight); r.ShadowCoverage=Num(shadow,"pokrycie_dolnej_krawedzi",r.ShadowCoverage);
            }
            foreach(var p in root["wzorce_ikon"]??new JArray()) r.IconPrefixes.Add((string)p);
            var ids=new HashSet<string>(StringComparer.Ordinal); var sprites=new HashSet<string>(StringComparer.Ordinal);
            foreach(var a in root["assety"]??throw new FormatException("Rejestr: brak 'assety'"))
            {
                var e=new RegistryEntry
                {
                    Id=(string)a["id"], Name=(string)a["nazwa"], Sprite=(string)a["sprite"], Role=(string)a["rola"], Status=(string)a["status"],
                    StatusSource=(string)a["zrodlo_statusu"], Anchor=(string)a["kotwica"], Layer=(string)a["warstwa"]??"World", Notes=(string)a["uwagi"],
                    InScene=(bool?)a["do_sceny"]??false, YSort=(bool?)a["ysort"]??false, FurnitureRole=(string)a["rola_mebla"],
                    SeatDirection=(string)a["kierunek_siedziska"], Orientation=(string)a["orientacja"], Style=a["styl"] as JObject,
                    Types=(a["typy"] as JArray)?.Select(x=>(string)x).ToArray()??Array.Empty<string>(), Metadata=(JObject)a.DeepClone()
                };
                if(string.IsNullOrWhiteSpace(e.Id)||!ids.Add(e.Id)) throw new FormatException("Rejestr: brak lub powtórzone id: "+e.Id);
                if(e.Role!="swiat"&&e.Role!="ikona"&&e.Role!="ui"&&e.Role!="teren"&&e.Role!="proceduralny") throw new FormatException("Rejestr: nieznana rola '"+e.Role+"' ("+e.Id+")");
                if(e.Status!="zatwierdzony"&&e.Status!="warunkowy"&&e.Status!="odrzucony") throw new FormatException("Rejestr: nieznany status '"+e.Status+"' ("+e.Id+")");
                if(string.IsNullOrWhiteSpace(e.StatusSource)) throw new FormatException("Rejestr: status bez źródła ("+e.Id+")");
                if(e.Role=="ikona"&&e.InScene) throw new FormatException("Rejestr: ikona nie może mieć do_sceny=true ("+e.Id+")");
                if(e.IsSprite&&!sprites.Add(e.Sprite)) throw new FormatException("Rejestr: ten sam sprite w dwóch wpisach: "+e.Sprite);
                if(e.IsSprite&&e.Role=="swiat"&&e.InScene)
                {
                    var size=Ints(a,"rozmiar_px",2); e.PixelW=size[0]; e.PixelH=size[1];
                    var box=Ints(a,"alfa_px",4); e.AlphaX0=box[0]; e.AlphaY0=box[1]; e.AlphaX1=box[2]; e.AlphaY1=box[3];
                    if(e.PixelW<=0||e.PixelH<=0||e.AlphaX0<0||e.AlphaY0<0||e.AlphaX1>=e.PixelW||e.AlphaY1>=e.PixelH||e.AlphaW<=0||e.AlphaH<=0)
                        throw new FormatException("Rejestr: niepoprawne wymiary/alfa ("+e.Id+")");
                    var scale=a["skala"]??throw new FormatException("Rejestr: brak skali ("+e.Id+")");
                    e.ScaleLike=(string)scale["jak_asset"];
                    if(e.ScaleLike==null)
                    {
                        e.ScaleDimension=(string)scale["wymiar"]; e.ScaleRelativeToHouse=Num(scale,"wzgledem_domu");
                        if(e.ScaleDimension!="szerokosc"&&e.ScaleDimension!="wysokosc") throw new FormatException("Rejestr: wymiar skali musi być 'szerokosc' albo 'wysokosc' ("+e.Id+")");
                        if(e.ScaleRelativeToHouse<=0||e.ScaleRelativeToHouse>3) throw new FormatException("Rejestr: skala względem domu poza zakresem ("+e.Id+")");
                    }
                    var pivot=Doubles(a,"pivot",2); e.PivotX=pivot[0]; e.PivotY=pivot[1];
                    if(e.PivotX<0||e.PivotX>1||e.PivotY<0||e.PivotY>1) throw new FormatException("Rejestr: pivot poza płótnem ("+e.Id+")");
                    if(e.Anchor!="srodek_podstawy"&&e.Anchor!="stopy") throw new FormatException("Rejestr: kotwica musi być 'srodek_podstawy' albo 'stopy' ("+e.Id+")");
                    var basis=Doubles(a,"podstawa",2); e.BaseW=basis[0]; e.BaseH=basis[1];
                    if(e.BaseW<=0||e.BaseH<=0) throw new FormatException("Rejestr: podstawa musi być dodatnia ("+e.Id+")");
                    var s=a["cien"];
                    if(s!=null)
                    {
                        var off=s["przesuniecie"] as JArray;
                        e.Shadow=new RegistryShadow { Mode=(string)s["tryb"]??"podstawa", Width=Num(s,"szerokosc",1), Height=Num(s,"wysokosc",1),
                            OffsetX=off==null?0:(double)off[0], OffsetY=off==null?0:(double)off[1], Alpha=Num(s,"alfa",r.ShadowAlpha), Color=(string)s["kolor"]??r.ShadowColor };
                        if(e.Shadow.Mode!="podstawa"&&e.Shadow.Mode!="sylwetka") throw new FormatException("Rejestr: tryb cienia ("+e.Id+")");
                        if(e.Shadow.Alpha<r.ShadowAlphaMin-1e-9||e.Shadow.Alpha>r.ShadowAlphaMax+1e-9) throw new FormatException("Rejestr: alfa cienia poza 0,12-0,28 ("+e.Id+")");
                    }
                }
                r.Entries.Add(e);
            }
            var house=r.Get(r.ReferenceId);
            if(house==null||!house.IsSprite||house.ScaleLike!=null||house.ScaleDimension!="szerokosc"||Math.Abs(house.ScaleRelativeToHouse-1)>1e-9)
                throw new FormatException("Rejestr: odniesienie musi być sprite'em ze skalą szerokosc=1.0");
            foreach(var e in r.Entries.Where(x=>x.ScaleLike!=null))
            {
                var like=r.Get(e.ScaleLike);
                if(like==null||like.ScaleLike!=null) throw new FormatException("Rejestr: 'jak_asset' wskazuje nieznany lub pośredni wpis ("+e.Id+")");
                if(like.PixelW!=e.PixelW||like.PixelH!=e.PixelH) throw new FormatException("Rejestr: 'jak_asset' wymaga tego samego płótna ("+e.Id+")");
            }
            return r;
        }

        public RegistryEntry Get(string id) => id==null?null:Entries.FirstOrDefault(e=>e.Id==id);
        public RegistryEntry FindBySprite(string path) => string.IsNullOrEmpty(path)?null:Entries.FirstOrDefault(e=>string.Equals(e.Sprite,path,StringComparison.Ordinal));
        public bool IsIconPath(string path) => !string.IsNullOrEmpty(path)&&IconPrefixes.Any(p=>path.StartsWith(p,StringComparison.Ordinal));

        public RegistryEntry House => Get(ReferenceId);
        public double HouseWidth => ReferenceWidthTiles*TileWidth;
        public double HouseHeight => HouseWidth*House.AlphaH/House.AlphaW;

        // World units per source pixel. Scale comes only from here, never from the plan footprint.
        public double UnitsPerPixel(RegistryEntry e)
        {
            if(e==null||!e.IsSprite||e.PixelW==0) throw new ArgumentException("Wpis bez sprite'a nie ma skali");
            if(e.ScaleLike!=null) return UnitsPerPixel(Get(e.ScaleLike));
            return e.ScaleDimension=="wysokosc" ? e.ScaleRelativeToHouse*HouseHeight/e.AlphaH : e.ScaleRelativeToHouse*HouseWidth/e.AlphaW;
        }
        public double VisibleWidth(RegistryEntry e) => UnitsPerPixel(e)*e.AlphaW;
        public double VisibleHeight(RegistryEntry e) => UnitsPerPixel(e)*e.AlphaH;
        public double CanvasWidth(RegistryEntry e) => UnitsPerPixel(e)*e.PixelW;
        public double CanvasHeight(RegistryEntry e) => UnitsPerPixel(e)*e.PixelH;

        public Resolution Resolve(PlanObject o,AssetGate gate)
        {
            string label=o.Id+(string.IsNullOrEmpty(o.Name)?"":" ("+o.Name+")");
            if(!string.IsNullOrEmpty(o.Asset)&&IsIconPath(o.Asset)) return new Resolution { Error=label+": asset jest ikoną/UI ("+o.Asset+") — zakaz L10, nie do sceny" };
            RegistryEntry e=o.Registry!=null?Get(o.Registry):FindBySprite(o.Asset);
            if(e==null&&o.Registry==null&&string.IsNullOrEmpty(o.Asset))
                e=Entries.FirstOrDefault(x=>x.Role=="proceduralny"&&x.Types.Contains(o.Type));
            if(e==null) return new Resolution { Error=label+": brak wpisu w rejestrze assetów dla '"+(o.Registry??o.Asset??o.Type)+"' — budowa odmówiona" };
            if(e.Role=="ikona"||e.Role=="ui"||!e.InScene) return new Resolution { Entry=e, Error=label+": wpis '"+e.Id+"' ma rolę "+e.Role+(e.InScene?"":", do_sceny=false")+" — NIE do sceny (L10)" };
            if(e.Status=="odrzucony") return new Resolution { Entry=e, Error=label+": asset '"+e.Id+"' odrzucony ("+e.StatusSource+")" };
            if(e.Types.Length>0&&!e.Types.Contains(o.Type)) return new Resolution { Entry=e, Error=label+": asset '"+e.Id+"' nie służy do typu '"+o.Type+"'" };
            if(e.Status=="warunkowy")
            {
                if(gate==AssetGate.Final) return new Resolution { Entry=e, Error=label+": asset '"+e.Id+"' tylko warunkowy — brak odbioru do sceny finalnej ("+e.StatusSource+")" };
                return new Resolution { Entry=e, Warning=label+": asset '"+e.Id+"' warunkowy — dopuszczony wyłącznie w odbiorze geometrii W1 ("+e.StatusSource+")" };
            }
            return new Resolution { Entry=e };
        }

        public static string Hex(double v) => v.ToString("0.###",CultureInfo.InvariantCulture);
        public static double[] ParseColor(string hex)
        {
            if(string.IsNullOrEmpty(hex)||hex[0]!='#'||(hex.Length!=7&&hex.Length!=9)) throw new FormatException("Kolor musi mieć postać #RRGGBB: "+hex);
            var c=new double[4]; for(int i=0;i<3;i++) c[i]=Convert.ToInt32(hex.Substring(1+i*2,2),16)/255.0;
            c[3]=hex.Length==9?Convert.ToInt32(hex.Substring(7,2),16)/255.0:1; return c;
        }
    }

    // Pure metadata gate, also compiled by SceneLint without UnityEngine.
    public static class GroundContactContract
    {
        public static IEnumerable<string> Errors(RegistryEntry e)
        {
            var c=e.Metadata?["kontakt_r8"];
            if(c==null) { yield return "brak profilu kontaktowego";yield break; }
            var off=c["offset_u"] as JArray;
            if(off?.Count!=2||Math.Abs((double)off[0])>.015||Math.Abs((double)off[1])>.015) yield return "cień przesunięty względem podstawy";
            double alpha=(double?)c["alfa"]??0,radius=(double?)c["promien_u"]??0;
            if(alpha<.12||alpha>.28||radius<.02||radius>.06) yield return "brak kontaktu lub niepoprawna alfa/promień";
            var cast=c["rzut_u"] as JArray;
            if(cast?.Count!=2||Math.Abs((double)cast[0])>.08||Math.Abs((double)cast[1])>.06) yield return "rzut odłączony od podstawy";
            var samples=c["probki"] as JArray;
            if(samples==null||samples.Count==0) { yield return "brak próbek podstawy";yield break; }
            int bottom=(int?)c["dol_px"]??-1,band=(int?)c["pas_px"]??0;
            if(bottom<0||band<=0) yield return "brak dolnego obrysu";
            foreach(var p in samples)
                if(p is not JArray pair||pair.Count!=2||(double)pair[0]<0||(double)pair[0]>=e.PixelW||(double)pair[1]<bottom||(double)pair[1]>bottom+band)
                { yield return "próbka poza podstawą";break; }
        }
    }
}
