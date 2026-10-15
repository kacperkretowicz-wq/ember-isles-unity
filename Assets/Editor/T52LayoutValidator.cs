using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Newtonsoft.Json.Linq;

// Read-only acceptance checks against the authored scene; no normalization or save.
public static class T52LayoutValidator
{
    public static JObject Validate()
    {
        var g=SceneAutoFixer.Garden();
        var w=g.GetComponent<CozyWorldLayout>().world;
        var c=g.gardenCamera;
        var checks=new JArray(); var measurements=new JObject();
        void Check(string name,bool pass,object measured,string rule){checks.Add(new JObject{["name"]=name,["status"]=pass?"PASS":"FAIL",["measured"]=JToken.FromObject(measured),["rule"]=rule});}
        Transform Find(string n)=>w.Cast<Transform>().Single(t=>t.name.StartsWith(n));
        Bounds Box(Transform t)=>SceneAutoFixer.BoundsOf(t);
        Vector2 Foot(Transform t){var b=Box(t);return new Vector2(b.center.x,b.min.y);}
        float Gap(Bounds a,Bounds b)=>Vector2.Distance(new Vector2(Mathf.Max(0,Mathf.Max(a.min.x-b.max.x,b.min.x-a.max.x)),Mathf.Max(0,Mathf.Max(a.min.y-b.max.y,b.min.y-a.max.y))),Vector2.zero);
        float fw=2*c.orthographicSize*540f/960,fh=2*c.orthographicSize;
        Rect View(Bounds b)=>Rect.MinMaxRect((b.min.x-c.transform.position.x)/fw+.5f,(b.min.y-c.transform.position.y)/fh+.5f,(b.max.x-c.transform.position.x)/fw+.5f,(b.max.y-c.transform.position.y)/fh+.5f);
        Check("Saved scene",!g.gameObject.scene.isDirty,g.gameObject.scene.isDirty,"Authored scene must be saved");
        ProtectedGarden.ValidateBaseline(g);
        Check("Protected identities",ProtectedGarden.Roots(g).Length==43,ProtectedGarden.Roots(g).Length,"6 beds + 36 flowers + Basia table; baseline validates imports and IDs");
        var first=g.beds[0].soil.bounds;float dx=first.size.x/2,dy=first.size.y/2,maxError=0;
        foreach(var item in g.beds.Select((bed,i)=>new{bed,i})){var b=item.bed.soil.bounds;maxError=Mathf.Max(maxError,Vector2.Distance(b.center-first.center,new Vector2((item.i%3+item.i/3)*dx,(item.i/3-item.i%3)*dy)));}
        Check("Six touching diamond beds",g.beds.Length==6&&maxError<.03f,maxError,"3x2 half-width/half-height edge lattice, maximum world-space error < 0.03");
        var frames=g.beds.Select(b=>b.root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.sprite&&s.sprite.name=="bed-frame").bounds).ToArray();
        var block=frames[0];foreach(var b in frames.Skip(1))block.Encapsulate(b);
        Check("Uniform category beds",frames.All(b=>Vector2.Distance(b.size,frames[0].size)<.001f),frames.Select(b=>new[]{b.size.x,b.size.y}),"Identical frame renderer bounds within 0.001");
        Check("Block portrait width",block.size.x/fw>=.8f&&block.size.x/fw<=.86f,block.size.x/fw,"80–86% of camera width");
        Check("Block portrait height",block.size.y/fh>=.32f&&block.size.y/fh<=.39f,block.size.y/fh,"32–39% of camera height");
        var flowers=g.beds.SelectMany(b=>b.flowers).ToArray();
        Check("36 original faceless flowers",flowers.Length==36&&flowers.All(f=>f&&f.gameObject.activeInHierarchy&&Vector3.Distance(f.transform.lossyScale,flowers[0].transform.lossyScale)<.0001f),flowers.Length,"36 originals, common scale; art identity validated against T02 manifest");
        var house=Box(Find("Domek"));var table=Box(w.Find("table"));var chair=Box(w.Find("chair"));
        var people=new[]{g.halina,w.Find("Basia"),Find("Pan Zdzis")};var heights=people.Select(t=>Box(t).size.y).ToArray();float npc=heights[0];
        Check("NPC category equality",heights.All(h=>Mathf.Abs(h-npc)<.001f),heights,"Equal full-canvas rig height within 0.001 world units");
        Check("House width",house.size.x/fw>=.45f&&house.size.x/fw<=.60f,house.size.x/fw,"Reference composition: 45–60% frame width");
        Check("Furniture waist scale",table.size.y/npc>=.40f&&table.size.y/npc<=.55f,table.size.y/npc,"Table renderer height 40–55% NPC full rig canvas height");
        Check("Chair scale",chair.size.y/npc>=.28f&&chair.size.y/npc<=.36f,chair.size.y/npc,"Chair height 28–36% NPC full rig canvas height");
        float tableGap=g.beds.Min(b=>Gap(table,b.soil.bounds));
        Check("Table beside bed block",tableGap<.45f&&table.center.x>first.center.x,tableGap,"Table nearest bed gap < 0.45 world units, on right side");
        var bench=Box(Find("T52 Ławka przy stole"));
        Check("Bench behind table",bench.center.y>table.center.y&&Gap(bench,table)<.3f,new{gap=Gap(bench,table),y=bench.center.y-table.center.y},"Behind table with gap < 0.3");
        Check("Chair right of table",chair.center.x>table.center.x&&Gap(chair,table)<.6f,Gap(chair,table),"Chair to right, gap < 0.6");
        Check("Basia at her table",Gap(Box(w.Find("Basia")),table)<.2f,Gap(Box(w.Find("Basia")),table),"Basia full rig bounds meet tabletop activity area");
        Check("Halina at porch path",Gap(Box(g.halina),house)<.6f,Gap(Box(g.halina),house),"Porch neighborhood < 0.6");
        Check("Zdzislaw at beds",g.beds.Min(b=>Gap(Box(Find("Pan Zdzis")),b.soil.bounds))<.7f,g.beds.Min(b=>Gap(Box(Find("Pan Zdzis")),b.soil.bounds)),"Adjacent bed neighborhood < 0.7");
        var low=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Niski płotek")).OrderBy(t=>t.name).ToArray();
        Check("Rear bed perimeter fence",low.Length==5&&low.Select(t=>Box(t).size.x).Max()-low.Select(t=>Box(t).size.x).Min()<.01f,low.Length,"Five equal panels span two rear-left and three rear-right edges");
        float lowGap=Enumerable.Range(1,low.Length-1).Max(i=>Gap(Box(low[i-1]),Box(low[i])));
        Check("Brown fence continuity",lowGap<.03f,lowGap,"Consecutive panel bounds gap < 0.03");
        var rear=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Tylny płot")).OrderBy(t=>t.name).ToArray();
        float rearGap=Enumerable.Range(1,rear.Length-1).Max(i=>Gap(Box(rear[i-1]),Box(rear[i])));
        Check("Pale picket continuity",rear.Length==4&&rearGap<.03f,rearGap,"Four pale existing picket gate panels; consecutive bounds gap < 0.03");
        Check("Pale picket artwork",rear.All(t=>AssetDatabase.GetAssetPath(t.GetComponent<SpriteRenderer>().sprite).EndsWith("w7-or-1-gate-default_2x-2b004896af42.png")),rear.Select(t=>AssetDatabase.GetAssetPath(t.GetComponent<SpriteRenderer>().sprite)),"Palest existing closed picket asset; straight white fence unavailable (documented)");
        var tree=Box(w.Find("tree-left"));
        Check("Tree behind beds",tree.min.y>block.center.y&&tree.center.x>house.center.x,new{treeMin=tree.min.y,blockCenter=block.center.y},"Between house and right side of rear beds");
        var seats=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Ławeczka")).ToArray();
        float seatGap=seats.Max(t=>frames.Min(b=>Gap(Box(t),b)));
        Check("Small benches touch bed edges",seats.Length==2&&seatGap<.03f,seatGap,"Two front-edge benches, renderer gap <= 0.03");
        var path=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Ciągła")).OrderBy(t=>t.name).ToArray();
        float pathGap=Enumerable.Range(1,path.Length-1).Max(i=>Gap(Box(path[i-1]),Box(path[i])));
        Check("Continuous stone path",path.Length==6&&pathGap<.03f,pathGap,"Six existing-texture paving diamonds, gap < 0.03");
        Check("Path reaches porch",Gap(Box(path[0]),house)<.15f,Gap(Box(path[0]),house),"First paving section meets porch bounds");
        Check("Sparse lawn accents",w.Cast<Transform>().Count(t=>t.name.StartsWith("T52 Łata ziemi"))==2&&w.Cast<Transform>().Count(t=>t.name.StartsWith("T52 Kamienie"))==4,new{earth=2,rockGroups=4},"2 earth patches and 4 existing three-rock groups");
        var roots=w.Cast<Transform>().Where(t=>t.gameObject.activeInHierarchy&&t.name!="Malowana trawa"&&t.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.sprite&&r.enabled)).ToArray();
        var outside=roots.Select(t=>new{t.name,v=View(Box(t))}).Where(r=>r.v.xMin<0||r.v.xMax>1||r.v.yMin<0||r.v.yMax>1).ToArray();
        Check("All authored art inside camera",outside.Length==0,outside.Select(r=>new{r.name,bounds=r.v.ToString()}),"Full renderer bounds within orthographic 9:16 camera");
        // Both persistent HUD and the transient message use the same top safe band.
        var hudHits=roots.Select(t=>new{t.name,v=View(Box(t))}).Where(r=>r.v.yMin<.201f||r.v.yMax>.85f).ToArray();
        Check("HUD does not cover garden",hudHits.Length==0,hudHits.Select(r=>new{r.name,bounds=r.v.ToString()}),"Top HUD <= 15%, bottom HUD <= 20.1%; includes status-on state");
        var focus=g.GetComponent<GardenHudFocus>();
        Check("Status stays in HUD band",focus&&focus.statusCard.anchoredPosition.y>=-81&&focus.statusCard.rect.height<=64.01f,focus?new[]{focus.statusCard.anchoredPosition.y,focus.statusCard.rect.height}:new float[0],"Message top 80, height <= 64 reference pixels");
        var inactive=w.Find("_Odlozone");Check("Avatar inactive",inactive&&!inactive.gameObject.activeSelf&&inactive.Cast<Transform>().Any(t=>t.name.Contains("Dziewczynka")&&!t.gameObject.activeInHierarchy),inactive?inactive.childCount:0,"Girl retained only inactive in archive");
        // Ground occupancy uses the isometric soil diamond rather than its overlapping AABB.
        // Sprite alpha margins and intentional Y-sort (flowers, NPC hands, benches at beds) are not solid collisions.
        float nearestPeople=people.SelectMany((p,i)=>people.Skip(i+1).Select(q=>Vector2.Distance(Foot(p),Foot(q)))).Min();
        Check("NPC ground separation",nearestPeople>.65f,nearestPeople,"Resident foot anchors separated by > 0.65");
        var collisionProps=new[]{w.Find("table"),w.Find("chair"),Find("T52 Ławka przy stole"),w.Find("tree-left"),g.well};
        var collisions=new List<string>();for(int a=0;a<collisionProps.Length;a++)for(int b=a+1;b<collisionProps.Length;b++){
            var aa=Box(collisionProps[a]);var bb=Box(collisionProps[b]);float x=Mathf.Min(aa.max.x,bb.max.x)-Mathf.Max(aa.min.x,bb.min.x);float y=Mathf.Min(aa.max.y,bb.max.y)-Mathf.Max(aa.min.y,bb.min.y);
            if(x>.1f&&y>.1f)collisions.Add(collisionProps[a].name+" / "+collisionProps[b].name+" "+x.ToString("F3")+" x "+y.ToString("F3"));}
        Check("No unintended prop overlaps",collisions.Count==0,collisions,"Table/chair/bench/tree/well AABB intersection must be <= 0.1 on at least one axis; intended bed/flower Y-sort excluded");
        measurements["npcRigHeightToBedWidth"]=npc/first.size.x; measurements["houseHeightToNpcRigHeight"]=house.size.y/npc;
        measurements["literalNpcTarget"]=new JArray(1.2,1.4); measurements["literalHouseTarget"]=new JArray(2.5,3.0);
        // The owner explicitly allows a documented rig exception in correction item 9.
        // These are reported as EXCEPTION, never relabelled a numerical target PASS.
        var exceptions=new JArray(new JObject{["status"]="EXCEPTION",["name"]="Literal NPC / house ratios",["reason"]="Owner item 9 allows documented rig constraint. Shared transparent square rig canvases are not silhouette heights. The reference constraints are also incompatible: block width >= .8 frame => bed width >= .32 frame; NPC >=1.2 bed => >=.384 frame; house >=2.5 NPC => >=.96 frame high, while house width <=.6 frame and original 1.12 aspect => <=.536 frame high. Retain original rigs/art and 07 composition; measured values above remain below literal targets."});
        var result=new JObject{["pass"]=checks.All(t=>(string)t["status"]=="PASS"),["checks"]=checks,["measurements"]=measurements,["documentedExceptions"]=exceptions,["scene"]=g.gameObject.scene.path,["sceneSha256"]=Hash(ProtectedGarden.ScenePath)};
        return result;
    }
    public static string Hash(string path){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    public static JObject WriteReport(){var r=Validate();Directory.CreateDirectory("Docs/Evidence/T52");File.WriteAllText("Docs/Evidence/T52/layout-validator-r1.json",r.ToString());return r;}
}
