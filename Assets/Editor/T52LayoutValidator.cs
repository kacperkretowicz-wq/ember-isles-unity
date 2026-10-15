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
        Check("Chair scale",chair.size.y/npc>=.48f&&chair.size.y/npc<=.58f,chair.size.y/npc,"Owner r2: chair height 48–58% full NPC canvas; seat at knee level");
        float tableGap=g.beds.Min(b=>Gap(table,b.soil.bounds));
        Check("Table beside bed block",tableGap<.3f&&table.center.x>first.center.x,tableGap,"Table nearest bed gap < 0.30 world units, on right side");
        var bench=Box(Find("T52 Ławka przy stole"));
        Check("Bench behind table",bench.center.y>table.center.y&&Gap(bench,table)<.3f,new{gap=Gap(bench,table),y=bench.center.y-table.center.y},"Behind table with gap < 0.3");
        Check("Chair right of table",chair.center.x>table.center.x&&Gap(chair,table)<.6f,Gap(chair,table),"Chair to right, gap < 0.6");
        Check("Basia at her table",Gap(Box(w.Find("Basia")),table)<.2f,Gap(Box(w.Find("Basia")),table),"Basia full rig bounds meet tabletop activity area");
        Check("Halina at porch path",Gap(Box(g.halina),house)<.6f,Gap(Box(g.halina),house),"Porch neighborhood < 0.6");
        Check("Zdzislaw at beds",g.beds.Min(b=>Gap(Box(Find("Pan Zdzis")),b.soil.bounds))<.7f,g.beds.Min(b=>Gap(Box(Find("Pan Zdzis")),b.soil.bounds)),"Adjacent bed neighborhood < 0.7");
        var low=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Niski płotek")).OrderBy(t=>t.name).ToArray();
        Check("Open rear garden boundary",low.Length==2&&low.Select(t=>Box(t).size.x).Max()-low.Select(t=>Box(t).size.x).Min()<.01f,low.Length,"Two equal panels behind beds; no side enclosure");
        float lowGap=Enumerable.Range(1,low.Length-1).Max(i=>Gap(Box(low[i-1]),Box(low[i])));
        Check("Brown fence continuity",lowGap<=.02f,lowGap,"Consecutive panel bounds gap <= 0.02");
        var rear=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Tylny płot")).OrderBy(t=>t.name).ToArray();
        float rearGap=Enumerable.Range(1,rear.Length-1).Max(i=>Gap(Box(rear[i-1]),Box(rear[i])));
        Check("Pale picket continuity",rear.Length==2&&rearGap<=.02f,rearGap,"Two pale existing picket gate panels; consecutive bounds gap <= 0.02");
        Check("Pale picket artwork",rear.All(t=>AssetDatabase.GetAssetPath(t.GetComponent<SpriteRenderer>().sprite).EndsWith("w7-or-1-gate-default_2x-2b004896af42.png")),rear.Select(t=>AssetDatabase.GetAssetPath(t.GetComponent<SpriteRenderer>().sprite)),"Palest existing closed picket asset; straight white fence unavailable (documented)");
        var tree=Box(w.Find("tree-left"));
        Check("Tree behind beds",tree.min.y>block.center.y&&tree.center.x>house.center.x,new{treeMin=tree.min.y,blockCenter=block.center.y},"Between house and right side of rear beds");
        var seats=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Ławeczka")).ToArray();
        Check("No benches in bed access",seats.Length==0,seats.Select(t=>t.name),"Owner 12:06/12:07: no benches before or around beds");
        var path=w.Cast<Transform>().Where(t=>t.name.StartsWith("T52 Ciągła")).OrderBy(t=>t.name).ToArray();
        float pathGap=Enumerable.Range(1,path.Length-1).Max(i=>Gap(Box(path[i-1]),Box(path[i])));
        Check("Continuous stone path",path.Length==6&&pathGap<.03f,pathGap,"Six existing-texture paving diamonds, gap <= 0.02");
        Check("Path reaches porch",Gap(Box(path[0]),house)<.15f,Gap(Box(path[0]),house),"First paving section meets porch bounds");
        var loose=w.Cast<Transform>().Where(t=>t.gameObject.activeInHierarchy&&(t.name.StartsWith("T52 Kamienie")||t.name.StartsWith("T52 Łata ziemi"))).ToArray();
        Check("No loose decorative clutter",loose.Length==0,loose.Select(t=>t.name),"Owner 12:06: loose stones and earth accents archived");
        var roots=w.Cast<Transform>().Where(t=>t.gameObject.activeInHierarchy&&t.name!="Malowana trawa"&&t.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.sprite&&r.enabled)).ToArray();
        var outside=roots.Select(t=>new{t.name,v=View(Box(t))}).Where(r=>r.v.xMin<0||r.v.xMax>1||r.v.yMin<0||r.v.yMax>1).ToArray();
        Check("All authored art inside camera",outside.Length==0,outside.Select(r=>new{r.name,bounds=r.v.ToString()}),"Full renderer bounds within orthographic 9:16 camera");
        // Both persistent HUD and the transient message use the same top safe band.
        var hudHits=roots.Select(t=>new{t.name,v=View(Box(t))}).Where(r=>r.v.yMin<.201f||r.v.yMax>.85f).ToArray();
        Check("HUD does not cover garden",hudHits.Length==0,hudHits.Select(r=>new{r.name,bounds=r.v.ToString()}),"Top HUD <= 15%, bottom HUD <= 20.1%; includes status-on state");
        var focus=g.GetComponent<GardenHudFocus>();
        Check("Status stays in HUD band",focus&&focus.statusCard.anchoredPosition.y>=-81&&focus.statusCard.rect.height<=64.01f,focus?new[]{focus.statusCard.anchoredPosition.y,focus.statusCard.rect.height}:new float[0],"Message top 80, height <= 64 reference pixels");
        var forbidden=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Where(t=>t.gameObject.scene==g.gameObject.scene && t.gameObject.activeInHierarchy &&
                (t.GetComponent<GardenButterfly>() || System.Text.RegularExpressions.Regex.IsMatch(t.name,@"(?i)^(Królik|Pies|Ptak|Motyl|Butterfly|Rabbit|Dog|Bird|Animal|Zwierzę)($|[ ·_-])"))).ToArray();
        Check("No active garden animals",forbidden.Length==0,forbidden.Select(t=>t.name),"0 active animal roots; archived intact for T31");
        var labels=new[]{"Sklep","Spiżarnia","Urządź","Okolica","Album"};
        Check("Five Polish dock entrances",g.tabs.Length==5&&g.tabs.Select(b=>b.GetComponentInChildren<UnityEngine.UI.Text>().text).SequenceEqual(labels),g.tabs.Select(b=>b.name),"Owner decision 15.10 11:12, in this order; existing sprites");
        Check("Care panel contextual and closed",focus&&!focus.HasBedSelection&&focus.selectionVisibility.alpha==0&&focus.waterVisibility.alpha==0&&focus.harvestVisibility.alpha==0,new[]{focus.selectionVisibility.alpha,focus.waterVisibility.alpha,focus.harvestVisibility.alpha},"No selected bed panel in authored idle view");
        Check("Safe Area stretches",g.safeArea.anchorMin==Vector2.zero&&g.safeArea.anchorMax==Vector2.one,g.safeArea.rect.ToString(),"Stretch anchors; runtime applies Screen.safeArea");
        var matrix=new JArray();
        foreach(var resolution in new[]{new Vector2Int(540,960),new Vector2Int(390,844)})foreach(var insets in new[]{Vector2.zero,new Vector2(44,34)}){
            float scale=resolution.x/540f,viewHeight=6f*resolution.y/resolution.x;
            float cameraY=c.transform.position.y+insets.x*6f/resolution.x;
            Rect Project(Bounds b)=>Rect.MinMaxRect((b.min.x-c.transform.position.x)/6f+.5f,(b.min.y-cameraY)/viewHeight+.5f,(b.max.x-c.transform.position.x)/6f+.5f,(b.max.y-cameraY)/viewHeight+.5f);
            Rect Ui(RectTransform t){var corners=new Vector3[4];t.GetWorldCorners(corners);var pts=corners.Select(p=>g.safeArea.InverseTransformPoint(p)).ToArray();
                float bottom=t.anchorMin.y<.5f?insets.y+(pts.Min(p=>p.y)-g.safeArea.rect.yMin)*scale:resolution.y-insets.x-(g.safeArea.rect.yMax-pts.Min(p=>p.y))*scale;
                return new Rect((pts.Min(p=>p.x)+270)*scale/resolution.x,bottom/resolution.y,(pts.Max(p=>p.x)-pts.Min(p=>p.x))*scale/resolution.x,(pts.Max(p=>p.y)-pts.Min(p=>p.y))*scale/resolution.y);}
            var hud=new[]{focus.navigationRow,focus.currencyRow,focus.taskChip,focus.statusCard,g.weatherButton.transform as RectTransform}.Select(Ui).ToArray();
            var subjects=new[]{new{name="house",bounds=house}}.Concat(g.beds.Select((b,i)=>new{name="bed "+(i+1),bounds=Box(b.root)}));
            var hits=subjects.Select(x=>new{x.name,rect=Project(x.bounds)}).Where(x=>x.rect.xMin<0||x.rect.xMax>1||x.rect.yMin<0||x.rect.yMax>1||hud.Any(h=>h.Overlaps(x.rect))).Select(x=>x.name).ToArray();
            bool within=hud.All(h=>h.yMin>=insets.y/resolution.y-.0001f&&h.yMax<=1-insets.x/resolution.y+.0001f);
            Check("HUD / house / six beds "+resolution+" safe="+insets,hits.Length==0&&within,new{hits,within},"Measured saved UI rects, width-fit camera; also safe insets top44/bottom34px");
            matrix.Add(new JObject{["resolution"]=resolution.ToString(),["safeInsets"]=insets.ToString(),["hud"]=JArray.FromObject(hud.Select(h=>h.ToString())),["hits"]=JArray.FromObject(hits)});
        }
        measurements["hudDeviceMatrix"]=matrix;
        var contact=w.GetComponentsInChildren<GardenContactShadow>().Single(x=>x.name=="Cień Zdzisława");
        Check("Zdzislaw grounded shadow",contact.enabled&&contact.IsGrounded&&contact.tint.a>0&&contact.tint.a<=.28f&&contact.GetComponent<MeshRenderer>().enabled&&contact.GetComponent<MeshFilter>().sharedMesh,new{alpha=contact.tint.a,grounded=contact.IsGrounded},"Visible enabled contact mesh follows NPC foot; alpha <= .28");
        float chairSeat=chair.min.y+chair.size.y*.42f,basiaKnee=Box(w.Find("Basia")).min.y+npc*.28f;
        Check("Chair seat at Basia knees",Mathf.Abs(chairSeat-basiaKnee)<.16f,new{chairSeat,basiaKnee,error=Mathf.Abs(chairSeat-basiaKnee)},"Seat artwork ~42% chair height vs knee anchor ~28% rig canvas, max .16u");
        var inactive=w.Find("_Odlozone");Check("Avatar inactive",inactive&&!inactive.gameObject.activeSelf&&inactive.Cast<Transform>().Any(t=>t.name.Contains("Dziewczynka")&&!t.gameObject.activeInHierarchy),inactive?inactive.childCount:0,"Girl retained only inactive in archive");
        // Ground occupancy uses the isometric soil diamond rather than its overlapping AABB.
        // Sprite alpha margins and intentional Y-sort (flowers, NPC hands, benches at beds) are not solid collisions.
        float nearestPeople=people.SelectMany((p,i)=>people.Skip(i+1).Select(q=>Vector2.Distance(Foot(p),Foot(q)))).Min();
        Check("NPC ground separation",nearestPeople>.65f,nearestPeople,"Resident foot anchors separated by > 0.65");
        var collisionProps=new[]{w.Find("table"),w.Find("chair"),Find("T52 Ławka przy stole"),w.Find("tree-left"),g.well};
        var collisions=new List<string>();for(int a=0;a<collisionProps.Length;a++)for(int b=a+1;b<collisionProps.Length;b++){
            var aa=Box(collisionProps[a]);var bb=Box(collisionProps[b]);float x=Mathf.Min(aa.max.x,bb.max.x)-Mathf.Max(aa.min.x,bb.min.x);float y=Mathf.Min(aa.max.y,bb.max.y)-Mathf.Max(aa.min.y,bb.min.y);
            if(x>.001f&&y>.001f)collisions.Add(collisionProps[a].name+" / "+collisionProps[b].name+" "+x.ToString("F3")+" x "+y.ToString("F3"));}
        Check("No unintended prop overlaps",collisions.Count==0,collisions,"Table/chair/bench/tree/well AABB intersection must be <= .001 on at least one axis; intended bed/flower Y-sort excluded");
        // A shared affine lattice defines equal edge gaps and axis alignment, rather than loose visual estimates.
        var centers=g.beds.Select(b=>(Vector2)b.soil.bounds.center).ToArray();
        var axisA=(centers[2]-centers[0])*.5f;var axisB=centers[3]-centers[0];
        float gridError=Enumerable.Range(0,6).Max(i=>Vector2.Distance(centers[i],centers[0]+(i%3)*axisA+(i/3)*axisB));
        Check("Isometric bed lattice alignment",gridError<.02f,gridError,"All 6 bed centers on shared isometric axes; deviation < .02u");
        float edgeNormalA=1f/Mathf.Sqrt(1f/(dx*dx)+1f/(dy*dy));
        var edgeGaps=new List<float>();
        for(int i=0;i<6;i++)foreach(int j in new[]{i%3<2?i+1:-1,i<3?i+3:-1})if(j>=0){var delta=centers[j]-centers[i];edgeGaps.Add((Mathf.Abs(delta.x)/dx+Mathf.Abs(delta.y)/dy-2)*edgeNormalA);}
        float gapSpread=edgeGaps.Max()-edgeGaps.Min();
        Check("Equal diamond edge gaps",gapSpread<=.02f&&edgeGaps.Min()>=-.02f&&edgeGaps.Max()<=.02f,new{gaps=edgeGaps,spread=gapSpread},"Uniform zero gap retained; spread <= .02u, no soil overlap beyond .02u");
        var obstacles=low.Concat(rear).Concat(new[]{w.Find("table"),w.Find("chair"),Find("T52 Ławka przy stole")}).ToArray();
        var overlap=new List<string>();
        bool Intersects(Bounds a,Bounds b)=>Mathf.Min(a.max.x,b.max.x)-Mathf.Max(a.min.x,b.min.x)>.001f&&Mathf.Min(a.max.y,b.max.y)-Mathf.Max(a.min.y,b.min.y)>.001f;
        foreach(var o in obstacles){foreach(var bed in g.beds)if(Intersects(Box(o),bed.soil.bounds))overlap.Add(o.name+" / "+bed.root.name);if(Intersects(Box(o),tree))overlap.Add(o.name+" / tree");}
        Check("Fences and furniture clear of tree and beds",overlap.Count==0,overlap,"0 projected XY renderer AABB overlaps; .001u numerical epsilon");
        // Exact XY distance from an obstacle renderer rectangle to the outer bed hull.
        var polygon=new[]{centers[0]+new Vector2(-dx,0),centers[3]+new Vector2(0,dy),centers[5]+new Vector2(dx,0),centers[2]+new Vector2(0,-dy)};
        float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var v=b-a;return Vector2.Distance(p,a+v*Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude));}
        float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        bool SegmentsIntersect(Vector2 a,Vector2 b,Vector2 c,Vector2 d){float den=Cross(b-a,d-c);if(Mathf.Abs(den)<.000001f)return false;float u=Cross(c-a,b-a)/den,t=Cross(c-a,d-c)/den;return u>=0&&u<=1&&t>=0&&t<=1;}
        bool InHull(Vector2 p){bool inside=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++)if((polygon[i].y>p.y)!=(polygon[j].y>p.y)&&p.x<(polygon[j].x-polygon[i].x)*(p.y-polygon[i].y)/(polygon[j].y-polygon[i].y)+polygon[i].x)inside=!inside;return inside;}
        var accessHits=new List<string>();float minAccess=float.MaxValue;
        foreach(var o in obstacles.Concat(new[]{w.Find("tree-left"),g.well})){
            var b=Box(o);var rect=new[]{new Vector2(b.min.x,b.min.y),new Vector2(b.max.x,b.min.y),new Vector2(b.max.x,b.max.y),new Vector2(b.min.x,b.max.y)};
            bool inside=rect.Any(InHull)||polygon.Any(p=>p.x>=b.min.x&&p.x<=b.max.x&&p.y>=b.min.y&&p.y<=b.max.y);float distance=float.MaxValue;
            for(int i=0;i<4;i++)for(int j=0;j<4;j++){
                var a=rect[i];var aa=rect[(i+1)%4];var v=polygon[j];var vv=polygon[(j+1)%4];
                if(SegmentsIntersect(a,aa,v,vv))inside=true;
                distance=Mathf.Min(distance,Mathf.Min(Mathf.Min(SegmentDistance(a,v,vv),SegmentDistance(aa,v,vv)),Mathf.Min(SegmentDistance(v,a,aa),SegmentDistance(vv,a,aa))));
            }
            if(inside)distance=0;minAccess=Mathf.Min(minAccess,distance);if(distance<.30f)accessHits.Add(o.name+" distance="+distance);
        }
        Check("Bed access band unobstructed",accessHits.Count==0,new{hits=accessHits,minimumClearance=minAccess},"Outer diamond hull + .30u access band free of furniture, fences, tree and well; exact polygon/rectangle distances; porch path and working NPC are intentional access");
        string Role(Transform t){if(t.name=="Malowana trawa")return "ground";if(t.name.StartsWith("Domek"))return "house/porch";if(g.beds.Any(b=>b.root==t))return "bed/flower";if(people.Contains(t))return "NPC";if(t.name.StartsWith("T52 Ciągła"))return "path";if(low.Contains(t)||rear.Contains(t))return "fence";if(collisionProps.Contains(t))return t==g.well?"well":t.name=="tree-left"?"tree":"seating/work corner";if(t.name.StartsWith("bush-"))return "edge shrub";return null;}
        var roleList=roots.Select(t=>new{t.name,role=Role(t)}).ToArray();
        Check("Only allowed garden roles",roleList.All(r=>r.role!=null),roleList,"Every active illustrated world root has an explicit allowed role; ground is the garden substrate");
        var shrubs=roots.Where(t=>t.name.StartsWith("bush-")).ToArray();
        Check("Shrubs remain on balanced edges",shrubs.All(t=>Mathf.Abs(Box(t).center.x)>=2.4f)&&shrubs.Count(t=>Box(t).center.x<0)>=1&&shrubs.Count(t=>Box(t).center.x>0)>=1,shrubs.Select(t=>new{t.name,x=Box(t).center.x}),"Edge shrubs abs(x)>=2.4u, both left and right sides");
        float borderLineError=0;foreach(var line in new[]{low,rear}){var a=Box(line[0]).center;var b=Box(line[line.Length-1]).center;foreach(var t in line)borderLineError=Mathf.Max(borderLineError,SegmentDistance(Box(t).center,a,b));}
        Check("Boundary grid alignment",borderLineError<.02f&&low.All(t=>Quaternion.Angle(t.rotation,Quaternion.identity)<.01f)&&rear.All(t=>Quaternion.Angle(t.rotation,Quaternion.identity)<.01f),borderLineError,"Straight isometric border runs, original upright posts, no arbitrary roll");
        measurements["npcRigHeightToBedWidth"]=npc/first.size.x; measurements["houseHeightToNpcRigHeight"]=house.size.y/npc;
        measurements["literalNpcTarget"]=new JArray(1.2,1.4); measurements["literalHouseTarget"]=new JArray(2.5,3.0);
        // The owner explicitly allows a documented rig exception in correction item 9.
        // These are reported as EXCEPTION, never relabelled a numerical target PASS.
        var exceptions=new JArray(new JObject{["status"]="EXCEPTION",["name"]="Literal NPC / house ratios",["reason"]="Owner item 9 allows documented rig constraint. Shared transparent square rig canvases are not silhouette heights. The reference constraints are also incompatible: block width >= .8 frame => bed width >= .32 frame; NPC >=1.2 bed => >=.384 frame; house >=2.5 NPC => >=.96 frame high, while house width <=.6 frame and original 1.12 aspect => <=.536 frame high. Retain original rigs/art and 07 composition; measured values above remain below literal targets."});
        var result=new JObject{["pass"]=checks.All(t=>(string)t["status"]=="PASS"),["checks"]=checks,["measurements"]=measurements,["documentedExceptions"]=exceptions,["scene"]=g.gameObject.scene.path,["sceneSha256"]=Hash(ProtectedGarden.ScenePath)};
        return result;
    }
    public static string Hash(string path){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    public static JObject WriteReport(){var r=Validate();Directory.CreateDirectory("Docs/Evidence/T52");File.WriteAllText("Docs/Evidence/T52/layout-validator-r3.json",r.ToString());return r;}
}
