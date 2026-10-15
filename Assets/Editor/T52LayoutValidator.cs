using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;

// Read-only checks on the saved v3 scene. Reference geometry supersedes OWN/07.
public static class T52LayoutValidator
{
    public static JObject Validate()
    {
        var g=SceneAutoFixer.Garden();var w=g.GetComponent<CozyWorldLayout>().world;var c=g.gardenCamera;
        var parcel=w.Find("T52 v3 Działka 20x20").GetComponent<GardenPlotBoundary>();
        var checks=new JArray();var measurements=new JObject();
        void Check(string name,bool pass,object measured,string rule)=>checks.Add(new JObject{["name"]=name,["status"]=pass?"PASS":"FAIL",["measured"]=JToken.FromObject(measured),["rule"]=rule});
        Bounds Box(Transform t)=>SceneAutoFixer.BoundsOf(t);
        float Gap(Bounds a,Bounds b)=>new Vector2(Mathf.Max(0,Mathf.Max(a.min.x-b.max.x,b.min.x-a.max.x)),Mathf.Max(0,Mathf.Max(a.min.y-b.max.y,b.min.y-a.max.y))).magnitude;
        Check("Saved authored scene",!g.gameObject.scene.isDirty,g.gameObject.scene.isDirty,"No unsaved scene changes");
        ProtectedGarden.ValidateBaseline(g);
        Check("T02 baseline and identities",ProtectedGarden.Roots(g).Length==43,ProtectedGarden.Roots(g).Length,"6 original beds + 36 original flowers + original table; exact manifest/importer match");
        var frames=g.beds.Select(b=>b.root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.sprite&&s.sprite.name=="bed-frame").bounds).ToArray();
        float bw=frames[0].size.x,by=g.beds[0].soil.bounds.size.y;
        Check("Six beds, each 2x2 cells",g.beds.Length==6&&parcel.bedCells==new Vector2Int(2,2)&&Mathf.Abs(bw-4*parcel.cellAxis.x)<.001f&&Mathf.Abs(by-4*parcel.cellAxis.y)<.001f,new{count=g.beds.Length,width=bw,soilHeight=by},"2x2 projected ground cells measured from original renderers");
        float gridError=0;for(int i=0;i<6;i++)gridError=Mathf.Max(gridError,Vector2.Distance(frames[i].center-frames[0].center,new Vector2((i%3-i/3)*bw*.5f*1.035f,-(i%3+i/3)*by*.5f*1.035f)));
        Check("V3 two by three lattice",parcel.bedGrid==new Vector2Int(2,3)&&gridError<.003f,gridError,"Two down-left columns and three down-right rows; original bed scale, 3.5% post clearance");
        Check("Uniform bed scale",g.beds.All(b=>Vector3.Distance(b.root.lossyScale,g.beds[0].root.lossyScale)<.0001f),g.beds[0].root.lossyScale.ToString(),"Same protected frame scale for all six beds");
        var flowers=g.beds.SelectMany(b=>b.flowers).ToArray();
        Check("Empty authored start retains 36 flowers",flowers.Length==36&&flowers.All(f=>f&&f.gameObject.activeInHierarchy&&!f.enabled)&&g.state.plants.Take(6).All(p=>!p.planted),flowers.Length,"Original objects and sprites retained; renderers hidden, empty serialized plant states");
        Check("Uniform flower scale",flowers.All(f=>Vector3.Distance(f.transform.lossyScale,flowers[0].transform.lossyScale)<.0001f),flowers[0].transform.lossyScale.ToString(),"Original common scale");
        var house=Box(parcel.house);float houseRatio=house.size.x/bw;
        Check("House footprint 4x4",parcel.houseCells==new Vector2Int(4,4)&&Mathf.Abs(houseRatio-2.2f)<.03f,new{cells=parcel.houseCells.ToString(),artWidthToBed=houseRatio,groundWidth=8*parcel.cellAxis.x},"4x4 ground cells; eaves and porch give artwork approximately 2.2 bed widths");
        Check("Parcel 20x20",parcel.cells==20,parcel.cells,"400 ground cells; projected four-edge fence, not a small decorative bed enclosure");
        var fence=parcel.transform.Find("Płot obwodowy");var panels=fence.Cast<Transform>().ToArray();var gates=panels.Where(t=>t.name.StartsWith("Brama ")).ToArray();
        var names=new[]{"NE","NW","SE","SW"};
        Check("Four directional gates",gates.Length==4&&names.All(n=>gates.Any(t=>t.name=="Brama "+n))&&parcel.gates.Length==4&&parcel.gates.All(t=>gates.Contains(t)),gates.Select(t=>t.name),"Exactly NE/NW/SE/SW, with retained references");
        Check("Fence count",panels.Length==80,panels.Length,"20 segments per edge including one gate each");
        var corners=new[]{parcel.Project(10,10),parcel.Project(-10,10),parcel.Project(-10,-10),parcel.Project(10,-10)};
        float fenceError=0;for(int e=0;e<4;e++)for(int j=0;j<20;j++)fenceError=Mathf.Max(fenceError,Vector2.Distance((Vector2)Box(panels[e*20+j]).center-Vector2.up*.19f,Vector2.Lerp(corners[e],corners[(e+1)%4],(j+.5f)/20)));
        Check("Fence follows 20x20 ground grid",fenceError<.003f,fenceError,"Each section center lies on measured parcel edge within .003u, after upright-art height offset");
        float fenceGap=0;for(int i=0;i<panels.Length;i++)fenceGap=Mathf.Max(fenceGap,Gap(Box(panels[i]),Box(panels[(i+1)%panels.Length])));
        Check("Continuous fence including corners",fenceGap<=.02f,fenceGap,"Consecutive rendered bounds have gap <= .02u, including gate joins and four corners");
        var paths=parcel.transform.Find("Ścieżki do czterech bram");
        var directions=new[]{"NW Zagajnik","SW Leśna Polana","SE Łowisko","NE Okolica"};
        Check("Four named path exits",directions.All(n=>paths.Find(n)&&paths.Find(n).GetComponent<LineRenderer>().positionCount>=2),directions,"Path geometry retained for the four v3 routes; destinations/unlocks belong to T21");
        var misses=new List<string>();foreach(var gate in gates){var line=paths.Cast<Transform>().First(t=>t.name.StartsWith(gate.name.Substring(6))).GetComponent<LineRenderer>();var points=new Vector3[line.positionCount];line.GetPositions(points);if(!points.Any(p=>Vector2.Distance(p,Box(gate).center)<.65f))misses.Add(gate.name);}
        Check("Paths cross their gates",misses.Count==0,misses,"A sampled path point within .65u of every gate");
        var retired=w.Find("_Odlozone");
        Check("Retained inactive archive",retired&&!retired.gameObject.activeSelf&&retired.childCount>=20,retired.childCount,"No original object deleted; surplus remains under _Odlozone");
        var clutter=w.Cast<Transform>().Where(t=>t.gameObject.activeInHierarchy&&(t.name.StartsWith("Studnia")||t.name.StartsWith("Latarnia")||t.name.StartsWith("bush-")||t.name.StartsWith("tree-")||t.name.StartsWith("T52 Kamienie")||t.name.StartsWith("T52 Łata"))).Select(t=>t.name).ToArray();
        Check("No random plot clutter",clutter.Length==0,clutter,"Well, lanterns, loose stones/shrubs and old decorative tree archived");
        var forbidden=w.GetComponentsInChildren<Transform>().Where(t=>t.GetComponent<GardenButterfly>()||System.Text.RegularExpressions.Regex.IsMatch(t.name,@"(?i)^(Dziewczynka|Królik|Pies|Ptak|Motyl|Butterfly|Rabbit|Dog|Bird|Animal)($|[ ·_-])")).Select(t=>t.name).ToArray();
        Check("No player or active animals",forbidden.Length==0,forbidden,"No player, dog, rabbit or ambient animals; T31 later");
        Check("Custom Y sorting",c.transparencySortMode==TransparencySortMode.CustomAxis&&c.transparencySortAxis==Vector3.up,c.transparencySortAxis.ToString(),"CustomAxis (0,1,0), original pivots unchanged");
        var focus=g.GetComponent<GardenHudFocus>();
        Check("Five Polish dock entries",g.tabs.Length==5&&g.tabs.Select(b=>b.GetComponentInChildren<UnityEngine.UI.Text>().text).SequenceEqual(new[]{"Sklep","Spiżarnia","Urządź","Okolica","Album"}),g.tabs.Length,"Owner order retained");
        Check("Idle care UI closed",!focus.HasBedSelection&&focus.selectionVisibility.alpha==0&&focus.waterVisibility.alpha==0&&focus.harvestVisibility.alpha==0,focus.HasBedSelection,"No care panel until a bed is selected");
        Check("Idle selection lines hidden",!g.GetComponent<GardenSelection>().outline.enabled&&!g.GetComponent<GardenSelection>().ink.enabled,false,"No uninitialized white marker over the path");
        var table=Box(w.Find("table"));var basia=Box(w.Find("Basia"));
        Check("Basia beside her table",Gap(table,basia)<.2f,Gap(table,basia),"Original workstation neighborhood, intentional character/table overlap");
        Check("Work corner right of beds",table.center.x>frames[0].center.x&&g.beds.Min(b=>Gap(table,Box(b.root)))<1.0f,g.beds.Min(b=>Gap(table,Box(b.root))),"Right of the top bed, within 1u as in v3 (old touching-block .3 rule superseded)");
        var subjects=new List<(string name,Bounds bounds)>{("house",house),("table",table),("Basia",basia),("chair",Box(w.Find("chair"))),("stall",Box(parcel.transform.Find("T52 v3 Stragan"))),("bench",Box(w.Find("T52 Ławka przy stole")))};
        subjects.AddRange(frames.Select((b,i)=>("bed "+(i+1),b)));
        // Saved HUD rectangles projected from its reference canvas; no runtime or UI mutation.
        foreach(var resolution in new[]{new Vector2Int(1080,2340),new Vector2Int(390,844),new Vector2Int(540,960)}) {
            float aspect=(float)resolution.x/resolution.y;float size=c.GetComponent<GardenCameraGesture>().SizeForZoom(1,aspect);
            var pos=parcel.ClampCenter(c.transform.position,size,aspect);float fw=2*size*aspect,fh=2*size;
            Rect View(Bounds b)=>Rect.MinMaxRect((b.min.x-pos.x)/fw+.5f,(b.min.y-pos.y)/fh+.5f,(b.max.x-pos.x)/fw+.5f,(b.max.y-pos.y)/fh+.5f);
            // HUD top <=15%; dock <=10% at the shortest supported evidence ratio.
            var hits=subjects.Select(s=>new{s.name,rect=View(s.bounds)}).Where(s=>s.rect.xMin<0||s.rect.xMax>1||s.rect.yMin<.10f||s.rect.yMax>.85f).Select(s=>s.name).ToArray();
            Check("Key art clear of camera/HUD "+resolution,hits.Length==0,hits,"All key renderer bounds inside frame; above bottom 10%, below top 15%");
        }
        var samples=new JArray();bool contained=true;
        foreach(float zoom in new[]{.45f,.6f,.85f,1f,1.4f,1.8f})foreach(float aspect in new[]{1080f/2340,390f/844,540f/960})foreach(var requested in new[]{c.transform.position,c.transform.position+new Vector3(100,100,0),c.transform.position+new Vector3(-100,-100,0)}){
            float size=c.GetComponent<GardenCameraGesture>().SizeForZoom(zoom,aspect);var pos=parcel.ClampCenter(requested,size,aspect);
            bool pass=new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(1,1)}.All(v=>parcel.Contains((Vector2)pos+new Vector2(v.x*size*aspect,v.y*size),parcel.cameraMarginCells));contained&=pass;
            samples.Add(new JObject{["zoom"]=zoom,["aspect"]=aspect,["size"]=size,["center"]=pos.ToString(),["pass"]=pass});
        }
        Check("Camera inside parcel at zoom >= .45",contained,samples.Count,"All four frustum corners inside projected diamond +2 cells; low-zoom orthographic size capped before panning");
        measurements["cameraSamples"]=samples;measurements["housePixelsAt540x1170"]=house.size.x/6*540;measurements["housePixelsAt1080x2340"]=house.size.x/6*1080;measurements["cellAxis"]=parcel.cellAxis.ToString();
        return new JObject{["pass"]=checks.All(t=>(string)t["status"]=="PASS"),["checks"]=checks,["measurements"]=measurements,["scene"]=g.gameObject.scene.path,["sceneSha256"]=Hash(ProtectedGarden.ScenePath)};
    }
    public static string Hash(string path){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    public static JObject WriteReport(){var r=Validate();Directory.CreateDirectory("Docs/Evidence/T52");File.WriteAllText("Docs/Evidence/T52/layout-validator-v3.json",r.ToString());return r;}
}
