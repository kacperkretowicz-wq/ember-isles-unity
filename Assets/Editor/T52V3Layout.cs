using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Newtonsoft.Json.Linq;

// Explicit, opt-in authoring tool. Never runs on load or invokes SceneAutoFixer.Apply.
public static class T52V3Layout
{
    const string Backup="Library/T52/v3-before";
    static NativeGarden G => SceneAutoFixer.Garden();
    static Transform W => G.GetComponent<CozyWorldLayout>().world;
    static Bounds Box(Transform t) => SceneAutoFixer.BoundsOf(t);
    static void Move(Transform t, Vector2 p) { Undo.RecordObject(t,"T52 v3 position");t.position=new Vector3(p.x,p.y,t.position.z); }
    static void Center(Transform t,Vector2 p) => Move(t,(Vector2)t.position+p-(Vector2)Box(t).center);
    static void Width(Transform t,float width) {Undo.RecordObject(t,"T52 v3 width"); t.localScale*=width/Box(t).size.x;}
    static Sprite Sprite(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(path);
    static Transform Art(string name,string path,Transform parent,float width,Vector2 center,bool mirror=false)
    {
        var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"T52 v3 art");go.transform.SetParent(parent,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=Sprite(path);sr.flipX=mirror;sr.spriteSortPoint=SpriteSortPoint.Pivot;
        go.AddComponent<SortingGroup>();go.AddComponent<CozyWorldDepth>();
        Width(go.transform,width);Center(go.transform,center);go.GetComponent<CozyWorldDepth>().Refresh();return go.transform;
    }
    static Transform Group(string name,Transform parent) {var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"T52 v3 group");go.transform.SetParent(parent,false);return go.transform;}
    static void Retire(Transform t,Transform retired){Undo.RecordObject(t.gameObject,"T52 v3 archive");Undo.SetTransformParent(t,retired,"T52 v3 archive");t.gameObject.SetActive(false);}

    public static string Inventory()
    {
        var a=new JArray();foreach(Transform t in W) a.Add(new JObject{["name"]=t.name,["active"]=t.gameObject.activeSelf,["position"]=t.position.ToString("F3"),["art"]=new JArray(t.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite).Select(s=>AssetDatabase.GetAssetPath(s.sprite)).Distinct())});
        return a.ToString();
    }
    public static string Validate() => T52LayoutValidator.WriteReport().ToString();
    public static void BackupBefore()
    {
        if(G.gameObject.scene.isDirty)throw new InvalidOperationException("Save or resolve dirty scene before backup.");
        Directory.CreateDirectory(Backup);
        foreach(var p in new[]{ProtectedGarden.ScenePath,ProtectedGarden.ManifestPath}) {var dest=Path.Combine(Backup,Path.GetFileName(p));if(!File.Exists(dest))File.Copy(p,dest);}
        File.WriteAllText(Backup+"/inventory.json",Inventory());
        Render(Backup+"/before.png");
    }
    public static void Apply()
    {
        if(W.Find("T52 v3 Działka 20x20"))throw new InvalidOperationException("V3 parcel already authored; do not apply twice.");
        BackupBefore();var g=G;var w=W;var retired=w.Find("_Odlozone");
        Undo.RegisterFullObjectHierarchyUndo(w.gameObject,"T52 map v3");
        var keep=g.beds.Select(b=>b.root).Concat(new[]{w.Find("Malowana trawa"),w.Find("table"),w.Find("chair"),w.Find("Basia"),retired,w.Cast<Transform>().Single(t=>t.name.StartsWith("Pielęgnacja")),w.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"))}).ToArray();
        foreach(var t in w.Cast<Transform>().ToArray()) if(!keep.Contains(t)&&t.GetComponentsInChildren<SpriteRenderer>(true).Any())Retire(t,retired);
        var house=keep.Last();float bedWidth=Box(g.beds[0].root).size.x;
        var frame=g.beds[0].root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.sprite&&s.sprite.name=="bed-frame");bedWidth=frame.bounds.size.x;
        float cellX=bedWidth/4,cellY=g.beds[0].soil.bounds.size.y/4;
        // Two columns along the down-left axis, three along the down-right axis.
        Vector2 first=new(-.15f,-1.65f);float gap=1.035f;
        for(int i=0;i<6;i++){
            int col=i/3,row=i%3;var bed=g.beds[i];
            Center(bed.root,first+new Vector2((row-col)*bedWidth*.5f*gap,-(row+col)*cellY*2*gap));
            foreach(var flower in bed.flowers){flower.enabled=false;EditorUtility.SetDirty(flower);}
            // Recenter on the frame after hiding the illustration canvases.
            var f=bed.root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.sprite&&s.sprite.name=="bed-frame");
            Move(bed.root,(Vector2)bed.root.position+first+new Vector2((row-col)*bedWidth*.5f*gap,-(row+col)*cellY*2*gap)-(Vector2)f.bounds.center);
            bed.root.GetComponent<CozyWorldDepth>()?.Refresh();
        }
        Width(house,bedWidth*2.2f);Center(house,new Vector2(0,2.45f));house.GetComponent<CozyWorldDepth>()?.Refresh();
        var table=w.Find("table");Center(table,new Vector2(1.57f,-.80f));table.GetComponent<CozyWorldDepth>()?.Refresh();
        var chair=w.Find("chair");Center(chair,new Vector2(2.25f,-.60f));chair.GetComponent<CozyWorldDepth>()?.Refresh();
        var basia=w.Find("Basia");Center(basia,new Vector2(1.78f,-.38f));basia.GetComponent<CozyWorldDepth>()?.Refresh();
        // Reuse the existing bench with original sprite.
        var bench=retired.Cast<Transform>().First(t=>t.name.StartsWith("T52 Ławka przy stole"));Undo.SetTransformParent(bench,w,"T52 Basia bench");bench.gameObject.SetActive(true);Center(bench,new Vector2(1.80f,.15f));bench.GetComponent<CozyWorldDepth>()?.Refresh();
        var parcel=Group("T52 v3 Działka 20x20",w);var boundary=parcel.gameObject.AddComponent<GardenPlotBoundary>();boundary.cellAxis=new Vector2(cellX,cellY);boundary.center=new Vector2(0,.5f);boundary.house=house;
        var stall=Art("T52 v3 Stragan","Assets/ImportedEmber/Inbox/Icons/stall-world_2x-0294ad44c7da.png",parcel,bedWidth*.9f,new Vector2(-2.10f,.65f));
        BuildFence(parcel,boundary);BuildPaths(parcel,boundary);
        // Greenhouse footprint: existing paving sprite, no new bitmap or fake active greenhouse.
        var foundation=Group("T52 v3 Fundament szklarni · 420 · poziom 5",parcel);
        Art("Fundament 4x4","Assets/ImportedEmber/Inbox/Props/w7-or-1-path-default_2x-e1e529d9052d.png",foundation,cellX*8,boundary.Project(-5,5));
        g.gardenCamera.orthographicSize=6.5f;g.gardenCamera.transform.position=new Vector3(0,.5f,-10.1f);
        var gesture=g.gardenCamera.GetComponent<GardenCameraGesture>();gesture.worldScale=3f/5.9f;gesture.parcel=boundary;
        g.gardenCamera.transparencySortMode=TransparencySortMode.CustomAxis;g.gardenCamera.transparencySortAxis=Vector3.up;
        foreach(var b in g.beds){g.state.plants[Array.IndexOf(g.beds,b)].planted=false;}
        EditorUtility.SetDirty(g);EditorUtility.SetDirty(gesture);EditorUtility.SetDirty(g.gardenCamera);
        SaveBaseline();
    }
    static void BuildFence(Transform parcel,GardenPlotBoundary b)
    {
        var fence=Group("Płot obwodowy",parcel);var gates=new Transform[4];
        var corners=new[]{b.Project(10,10),b.Project(-10,10),b.Project(-10,-10),b.Project(10,-10)};
        string[] names={"NW","SW","SE","NE"};
        const string panel="Assets/ImportedEmber/Inbox/Props/fence-straight_2x-c378933525cf.png";
        const string gate="Assets/ImportedEmber/Inbox/Props/fence-gate_2x-5f33a0c65405.png";
        for(int edge=0;edge<4;edge++){
            Vector2 a=corners[edge],z=corners[(edge+1)%4];bool mirror=(z.x-a.x)*(z.y-a.y)>0;
            for(int j=0;j<20;j++){
                Vector2 p=Vector2.Lerp(a,z,(j+.5f)/20);bool isGate=j==10;
                var t=Art(isGate?"Brama "+names[edge]:"Przęsło "+names[edge]+" "+j.ToString("D2"),isGate?gate:panel,fence,b.cellAxis.x*1.12f,p+Vector2.up*.19f,mirror);
                if(isGate)gates[edge]=t;
            }
        }
        b.gates=gates;
    }
    public static void CorrectRound2()
    {
        var w=W;var h=w.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"));
        h.GetComponent<SortingGroup>().sortingOrder=3800;
        foreach(var sr in h.GetComponentsInChildren<SpriteRenderer>()){sr.SetPropertyBlock(null);sr.enabled=false;sr.enabled=true;}
        var parcel=w.Find("T52 v3 Działka 20x20");var retired=w.Find("_Odlozone");
        Retire(parcel.Find("T52 v3 Stragan"),retired);
        Art("T52 v3 Stragan", "Assets/ImportedEmber/Inbox/Buildings/w7-stall-l2_2x-567b5be232a1.png",parcel,1.7f,new Vector2(-2.10f,.65f));
        Retire(parcel.Find("Ścieżki do czterech bram"),retired);
        BuildPaths(parcel,parcel.GetComponent<GardenPlotBoundary>());
        SaveBaseline();Render("Library/SelfCheck/iter2.png");
    }
    public static void CorrectRound3()
    {
        var w=W;var h=w.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"));Center(h,new Vector2(0,2.25f));
        h.GetComponent<CozyWorldDepth>().enabled=false;h.GetComponent<SortingGroup>().sortingOrder=3800;
        var basia=w.Find("Basia");var table=w.Find("table");
        // Standing in front of the table/chair; the original joint and tabletop layers stay intact.
        basia.GetComponent<SortingGroup>().sortingOrder=table.GetComponent<SortingGroup>().sortingOrder+2;
        var depth=basia.GetComponent<CozyWorldDepth>();if(depth){depth.footOffset=-.02f;depth.Refresh();}
        var selection=G.GetComponent<GardenSelection>();selection.ink.enabled=selection.outline.enabled=false;
        foreach(var bed in G.beds)Move(bed.root,(Vector2)bed.root.position+Vector2.up*.25f);
        SaveBaseline();
        Ember.EditorTools.AgentAutomation.AgentAutomation.OpenSceneNoPrompt(ProtectedGarden.ScenePath);
        Render("Library/SelfCheck/iter3.png");
    }
    public static void CorrectRound4()
    {
        var parcel=W.Find("T52 v3 Działka 20x20");var b=parcel.GetComponent<GardenPlotBoundary>();var paths=parcel.Find("Ścieżki do czterech bram");
        foreach(var gate in b.gates){
            var branch=paths.Cast<Transform>().First(t=>t.name.StartsWith(gate.name.Substring(6)));var line=branch.GetComponent<LineRenderer>();
            Vector2 start=line.GetPosition(0),end=(Vector2)Box(gate).center-Vector2.up*.19f;var outward=(end-b.center).normalized;
            Undo.RecordObject(line,"T52 exact gate path crossing");
            for(int n=0;n<32;n++){
                float t=Mathf.Min(1,n/27f);Vector2 p=Vector2.Lerp(start,end,t);p.x+=Mathf.Sin(t*Mathf.PI)*.45f;
                if(n>27)p=end+outward*(n-27)*.30f;
                line.SetPosition(n,new Vector3(p.x,p.y,.1f));
            }
        }
        SaveBaseline();Ember.EditorTools.AgentAutomation.AgentAutomation.OpenSceneNoPrompt(ProtectedGarden.ScenePath);
        Render("Library/SelfCheck/iter4.png");
    }
    public static void RenderPlot()
    {
        var c=G.gardenCamera;float size=c.orthographicSize;var canvas=G.hud;bool enabled=canvas.enabled;
        try{c.orthographicSize=24;canvas.enabled=false;Render("Docs/Evidence/T52/plot-v3.png");}
        finally{c.orthographicSize=size;canvas.enabled=enabled;}
    }
    static void BuildPaths(Transform parcel,GardenPlotBoundary b)
    {
        var paths=Group("Ścieżki do czterech bram",parcel);
        // Paths are scene geometry, as in the approved collage; no generated/edited bitmap.
        Vector2[] centers={b.Project(0,10),b.Project(-10,0),b.Project(0,-10),b.Project(10,0)};
        string[] dirs={"NW Zagajnik","SW Leśna Polana","SE Łowisko","NE Okolica"};
        for(int i=0;i<4;i++){
            var branch=Group(dirs[i],paths);Vector2 start=i<2?new Vector2(-1.8f,.0f):new Vector2(1.1f,.1f);
            var line=branch.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=true;line.alignment=LineAlignment.TransformZ;line.positionCount=32;line.widthMultiplier=.44f;line.numCapVertices=8;line.numCornerVertices=8;
            line.sharedMaterial=W.Find("table").GetComponentInChildren<SpriteRenderer>().sharedMaterial;line.startColor=line.endColor=new Color(.92f,.84f,.67f);line.sortingOrder=-4000;
            for(int n=0;n<32;n++){
                float t=n/31f;Vector2 p=Vector2.Lerp(start,centers[i]*1.14f,t);p.x+=Mathf.Sin(t*Mathf.PI*2)*.55f;
                line.SetPosition(n,new Vector3(p.x,p.y,.1f));
            }
        }
        var ring=Group("Obejście rabat",paths).gameObject.AddComponent<LineRenderer>();ring.useWorldSpace=true;ring.alignment=LineAlignment.TransformZ;ring.widthMultiplier=.40f;ring.numCapVertices=8;ring.numCornerVertices=8;ring.positionCount=5;
        ring.sharedMaterial=W.Find("table").GetComponentInChildren<SpriteRenderer>().sharedMaterial;ring.startColor=ring.endColor=new Color(.92f,.84f,.67f);ring.sortingOrder=-4000;
        var pts=new[]{new Vector3(-.15f,-.55f,.1f),new Vector3(3.30f,-3.10f,.1f),new Vector3(1.15f,-5.0f,.1f),new Vector3(-2.30f,-2.45f,.1f),new Vector3(-.15f,-.55f,.1f)};ring.SetPositions(pts);
        var porch=Group("Dojście do ganku",paths).gameObject.AddComponent<LineRenderer>();porch.useWorldSpace=true;porch.alignment=LineAlignment.TransformZ;porch.positionCount=2;porch.SetPositions(new[]{new Vector3(0,.9f,.1f),new Vector3(0,-.55f,.1f)});porch.widthMultiplier=.42f;porch.numCapVertices=8;porch.sharedMaterial=ring.sharedMaterial;porch.startColor=porch.endColor=ring.startColor;porch.sortingOrder=-4000;
    }
    public static void SaveBaseline()
    {
        EditorSceneManager.MarkSceneDirty(G.gameObject.scene);EditorSceneManager.SaveScene(G.gameObject.scene);
        File.WriteAllText(ProtectedGarden.ManifestPath,ProtectedGarden.Snapshot(G).ToString());ProtectedGarden.ValidateBaseline(G);
    }
    public static void Render(string path)
    {
        var g=G;var c=g.gardenCamera;var canvas=g.safeArea.GetComponentInParent<Canvas>();var mode=canvas.renderMode;var camera=canvas.worldCamera;var distance=canvas.planeDistance;
        var old=c.targetTexture;var active=RenderTexture.active;float aspect=c.aspect;var rt=new RenderTexture(1080,2340,24);var texture=new Texture2D(1080,2340,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=c;canvas.planeDistance=1;c.targetTexture=rt;c.aspect=1080f/2340;Canvas.ForceUpdateCanvases();c.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1080,2340),0,0);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,texture.EncodeToPNG());}
        finally{c.targetTexture=old;c.aspect=aspect;RenderTexture.active=active;canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=distance;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);Canvas.ForceUpdateCanvases();}
    }
}
