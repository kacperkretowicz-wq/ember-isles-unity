using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

// Explicit review-round authoring. Originals are archived; no bitmap/importer edits.
public static class T52V3Round2
{
    static NativeGarden G=>SceneAutoFixer.Garden();
    static Transform W=>G.GetComponent<CozyWorldLayout>().world;
    static Material Material=>W.Find("table").GetComponentInChildren<SpriteRenderer>().sharedMaterial;
    static readonly Color Ink=new(.36f,.24f,.18f),Wood=new(.66f,.43f,.25f),Sand=new(.91f,.83f,.66f);
    static Transform Group(string name,Transform parent){var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"T52 round 2");go.transform.SetParent(parent,false);return go.transform;}
    static void MoveCenter(Transform t,Vector2 p){Undo.RecordObject(t,"T52 round 2 position");t.position+=(Vector3)(p-(Vector2)SceneAutoFixer.BoundsOf(t).center);}
    static void Archive(Transform t){Undo.SetTransformParent(t,W.Find("_Odlozone"),"T52 archive");t.gameObject.SetActive(false);}
    static LineRenderer Line(string name,Transform parent,Vector2[] points,float width,Color color,int order,bool loop=false){
        var t=Group(name,parent);var l=t.gameObject.AddComponent<LineRenderer>();l.useWorldSpace=true;l.alignment=LineAlignment.TransformZ;l.sharedMaterial=Material;l.positionCount=points.Length;
        l.SetPositions(points.Select(p=>new Vector3(p.x,p.y,.1f)).ToArray());l.widthMultiplier=width;l.numCapVertices=6;l.numCornerVertices=6;l.loop=loop;l.startColor=l.endColor=color;l.sortingOrder=order;return l;
    }
    static SceneLayoutSubject Subject(Transform t,SceneLayoutSubject.Kind kind,string source,Vector2 ground,Vector2 approach,bool interactive=false,bool inFrame=false){
        var s=t.GetComponent<SceneLayoutSubject>()??t.gameObject.AddComponent<SceneLayoutSubject>();s.kind=kind;s.planSource=source;s.groundLocal=t.InverseTransformPoint(ground);s.approachLocal=t.InverseTransformPoint(approach);s.interactive=interactive;s.requiredInStartFrame=inFrame;return s;
    }
    static void Grounded(Transform t,SceneLayoutSubject.Kind kind,string source,Vector2 approach,bool interactive=true){
        var b=SceneLayoutValidator.VisibleBounds(t);Vector2 foot=new(b.center.x,b.min.y+.015f);var s=Subject(t,kind,source,foot,approach,interactive,true);
        var depth=t.GetComponent<CozyWorldDepth>()??t.gameObject.AddComponent<CozyWorldDepth>();depth.enabled=true;depth.footOffset=foot.y-t.position.y;depth.Refresh();
        var shadow=Group("Kontakt · "+t.name,W.Find("T52 v3 Działka 20x20")).gameObject.AddComponent<GardenContactShadow>();
        shadow.groundTarget=t;shadow.offset=foot-(Vector2)t.position;shadow.size=new Vector2(b.size.x*.65f,.15f);shadow.sharedMaterial=Material;shadow.sortingOrder=-3990;shadow.Rebuild();s.contactShadow=shadow;
        // Shadows belong to the same logical subject without changing protected parents.
        Subject(shadow.transform,SceneLayoutSubject.Kind.Ground,source,foot,foot);
    }
    static Transform Art(string name,string path,Transform parent,float width,Vector2 center,int order=0){
        var t=Group(name,parent);var sr=t.gameObject.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);sr.sortingOrder=order;
        t.localScale*=width/sr.bounds.size.x;MoveCenter(t,center);return t;
    }
    public static void Apply(){
        var parcel=W.Find("T52 v3 Działka 20x20");if(parcel.Find("Granice odblokowań"))throw new InvalidOperationException("Round 2 already authored");
        var b=parcel.GetComponent<GardenPlotBoundary>();b.center=new Vector2(-4,1);EditorUtility.SetDirty(b);
        Archive(parcel.Find("Płot obwodowy"));Archive(parcel.Find("Ścieżki do czterech bram"));Archive(parcel.Find("T52 v3 Fundament szklarni · 420 · poziom 5"));
        BuildFence(parcel,b);BuildPaths(parcel,b);BuildUnlocks(parcel);
        MoveCenter(W.Find("Basia"),new Vector2(2.30f,-.75f));MoveCenter(W.Find("chair"),new Vector2(2.45f,.25f));MoveCenter(W.Find("T52 Ławka przy stole"),new Vector2(1.65f,.50f));
        StockStall(parcel);
        Grounded(b.house,SceneLayoutSubject.Kind.Building,"MAPA-v3; skala-v3 §2: dom 4×4",new Vector2(0,.29f));
        Grounded(W.Find("table"),SceneLayoutSubject.Kind.Furniture,"T02/T07; MAPA-v3: stół Basi",new Vector2(1.5f,-.55f));
        Grounded(W.Find("Basia"),SceneLayoutSubject.Kind.Character,"T07; MAPA-v3: Basia obok stołu na ziemi",new Vector2(2.5f,-.55f));
        Grounded(W.Find("chair"),SceneLayoutSubject.Kind.Furniture,"MAPA-v3: krzesło stanowiska Basi",new Vector2(2.7f,-.55f),false);
        Grounded(W.Find("T52 Ławka przy stole"),SceneLayoutSubject.Kind.Furniture,"MAPA-v3: ławka przy stole",new Vector2(1.5f,-.55f),false);
        Grounded(parcel.Find("T52 v3 Stragan"),SceneLayoutSubject.Kind.Stall,"T14; MAPA-v3: stragan z towarem",new Vector2(-1.9f,-.35f));
        foreach(var bed in G.beds){var f=bed.root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.sprite&&s.sprite.name=="bed-frame").bounds;
            Vector2 foot=new(f.center.x,f.min.y+.03f);Subject(bed.root,SceneLayoutSubject.Kind.Bed,"T02/T52; MAPA-v3: 6 pustych rabat 2×3",foot,ClosestPath(f.center),true,true);
            var d=bed.root.GetComponent<CozyWorldDepth>();d.footOffset=foot.y-bed.root.position.y;d.Refresh();
        }
        Subject(W.Find("Malowana trawa"),SceneLayoutSubject.Kind.Ground,"MAPA-v3: podłoże działki",Vector2.zero,Vector2.zero);
        Subject(W.Cast<Transform>().Single(t=>t.name.StartsWith("Pielęgnacja")),SceneLayoutSubject.Kind.Goods,"T03: niewidoczne narzędzie pielęgnacji (bez dekoracji)",Vector2.zero,Vector2.zero);
        G.gardenCamera.orthographicSize=G.gardenCamera.GetComponent<GardenCameraGesture>().SizeForZoom(1,1080f/2340);
        Save();
    }
    static Vector2 ClosestPath(Vector2 p){
        var paths=W.Find("T52 v3 Działka 20x20/Ścieżki do czterech bram").GetComponentsInChildren<LineRenderer>();Vector2 best=p;float distance=float.PositiveInfinity;
        foreach(var l in paths)for(int i=1;i<l.positionCount;i++){Vector2 a=l.GetPosition(i-1),d=(Vector2)l.GetPosition(i)-a;var q=a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);if(Vector2.Distance(q,p)<distance){best=q;distance=Vector2.Distance(q,p);}}
        return best;
    }
    static void BuildFence(Transform parcel,GardenPlotBoundary b){
        var fence=Group("Płot obwodowy",parcel);Subject(fence,SceneLayoutSubject.Kind.Fence,"MAPA-v3: 20×20, drewniane słupki i ciągłe belki, cztery wyloty",b.center,b.center);
        var corners=new[]{b.Project(10,10),b.Project(-10,10),b.Project(-10,-10),b.Project(10,-10)};string[] names={"NW","SW","SE","NE"};b.gates=new Transform[4];
        for(int e=0;e<4;e++){
            for(int j=0;j<20;j++){
                Vector2 a=Vector2.Lerp(corners[e],corners[(e+1)%4],j/20f),z=Vector2.Lerp(corners[e],corners[(e+1)%4],(j+1)/20f);
                bool gate=j==(e==3?12:10);var section=Group(gate?"Brama "+names[e]:"Przęsło "+names[e]+" "+j.ToString("D2"),fence);section.position=(a+z)*.5f;
                if(gate){b.gates[e]=section;Subject(section,SceneLayoutSubject.Kind.Fence,"MAPA-v3: brama "+names[e],section.position,section.position,true);continue;}
                int order=5000-Mathf.RoundToInt(section.position.y/Mathf.Sin(.72f)*100);
                foreach(float y in new[]{.12f,.27f}){
                    var points=new[]{a+Vector2.up*y,z+Vector2.up*y};Line("Obrys belki "+y,section,points,.065f,Ink,order);Line("Belka "+y,section,points,.037f,Wood,order+1);
                }
            }
            for(int j=0;j<20;j++){
                Vector2 p=Vector2.Lerp(corners[e],corners[(e+1)%4],j/20f);int order=5002-Mathf.RoundToInt(p.y/Mathf.Sin(.72f)*100);
                Line("Słupek "+names[e]+" "+j,fence,new[]{p,p+Vector2.up*.38f},.077f,Ink,order);
                Line("Drewno słupka "+names[e]+" "+j,fence,new[]{p+Vector2.up*.015f,p+Vector2.up*.365f},.047f,new Color(.75f,.52f,.30f),order+1);
            }
        }
    }
    static void BuildPaths(Transform parcel,GardenPlotBoundary b){
        var paths=Group("Ścieżki do czterech bram",parcel);Subject(paths,SceneLayoutSubject.Kind.Path,"MAPA-v3: pętla rabat, ganek, stanowiska i cztery bramy",Vector2.zero,Vector2.zero);
        void Path(string name,params Vector2[] points)=>Line(name,paths,points,.48f,Sand,-4000);
        var top=new Vector2(-.15f,-.55f);var left=new Vector2(-2.30f,-2.45f);var bottom=new Vector2(1.15f,-5);var right=new Vector2(3.30f,-3.10f);
        Path("Obejście rabat",top,right,bottom,left,top);
        Path("Dojście do ganku",new Vector2(0,.34f),new Vector2(0,-.45f),top);
        Path("Dojście do straganu",top,new Vector2(-1.9f,-.35f),new Vector2(-2.6f,-.65f),left);
        Path("Miejsce kolejnej pary",left,new Vector2(-2.4f,-3.4f),new Vector2(-2.15f,-4.4f),new Vector2(-1.0f,-4.0f));
        Path("Szklarnia",new Vector2(-2.6f,-.65f),new Vector2(-3.1f,1.0f),new Vector2(-3.1f,2.5f),new Vector2(-2.5f,3.0f));
        Path("Dojście do Basi",top,new Vector2(1.2f,-.55f),new Vector2(2.7f,-.55f),new Vector2(3.8f,0));
        Vector2[] starts={new(-3.1f,2.5f),left,bottom,new(3.8f,0)};
        string[] names={"NW Zagajnik","SW Leśna Polana","SE Łowisko","NE Okolica"};
        for(int i=0;i<4;i++){
            Vector2 end=b.gates[i].position,outside=end+(end-b.center).normalized*1.0f;
            if(i==3)Path(names[i],starts[i],new Vector2(4.1f,1.4f),new Vector2(3.4f,3.3f),end,outside);
            else Path(names[i],starts[i],Vector2.Lerp(starts[i],end,.45f)+Vector2.right*.25f,end,outside);
        }
    }
    static void BuildUnlocks(Transform parcel){
        var unlocks=Group("Granice odblokowań",parcel);
        Outline("Fundament szklarni 4×4",unlocks,new Vector2(-3.5f,4.0f),new Vector2(2.0263f,1.5587f));
        Outline("Miejsce kolejnej pary",unlocks,new Vector2(-2.35f,-4.25f),new Vector2(1.2f,.70f));
        Marker("Szklarnia · Poziom 5 · 420",unlocks,new Vector2(-1.04f,4.48f),3.72f,true,new Vector2(-2.5f,3));
        Marker("Para · 40",unlocks,new Vector2(-1.99f,-4.30f),1.48f,false,new Vector2(-2.15f,-4.4f));
    }
    static void Outline(string name,Transform parent,Vector2 center,Vector2 radius){
        var t=Group(name,parent);Subject(t,SceneLayoutSubject.Kind.Unlock,"MAPA-v3; biblia r.3.3/r.2.2: miejsce odblokowania (nie aktywny budynek)",center,center);
        var corners=new[]{center+Vector2.up*radius.y,center+Vector2.right*radius.x,center-Vector2.up*radius.y,center-Vector2.right*radius.x};
        for(int e=0;e<4;e++){
            for(int j=0;j<8;j++){var a=Vector2.Lerp(corners[e],corners[(e+1)%4],j/8f);var b=Vector2.Lerp(corners[e],corners[(e+1)%4],(j+.56f)/8);Line("Przerywana granica "+e+"/"+j,t,new[]{a,b},.028f,Wood,-3995);}
            var p=corners[e];Line("Palik "+e,t,new[]{p,p+Vector2.up*.14f},.055f,Ink,-3994);Line("Drewno "+e,t,new[]{p,p+Vector2.up*.14f},.029f,Wood,-3993);
        }
    }
    static void Marker(string text,Transform parent,Vector2 position,float width,bool locked,Vector2 approach){
        var go=new GameObject(text,typeof(RectTransform),typeof(Canvas),typeof(RoundedGardenPanel));Undo.RegisterCreatedObjectUndo(go,"T52 unlock marker");go.transform.SetParent(parent,false);go.transform.position=position;
        go.transform.localScale=Vector3.one*.006f;var rt=go.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(width/.006f,62);var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.sortingOrder=9000;
        var panel=go.GetComponent<RoundedGardenPanel>();panel.color=new Color(1,.96f,.86f);panel.radius=31;panel.border=2;panel.raycastTarget=false;
        var label=new GameObject("Tekst PL",typeof(RectTransform),typeof(Text));label.transform.SetParent(go.transform,false);var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(52,0);lr.offsetMax=new Vector2(-12,0);
        var ui=label.GetComponent<Text>();ui.font=G.hud.GetComponentsInChildren<Text>(true).First(t=>t.font).font;ui.text=text;ui.fontSize=33;ui.fontStyle=FontStyle.Bold;ui.color=Ink;ui.alignment=TextAnchor.MiddleCenter;ui.raycastTarget=false;
        // HUD-native coin; a simple UI lock, no icon atlas cropping or bitmap edits.
        var icon=new GameObject(locked?"Kłódka":"Moneta",typeof(RectTransform),typeof(Image));icon.transform.SetParent(go.transform,false);var ir=icon.GetComponent<RectTransform>();ir.anchorMin=ir.anchorMax=new Vector2(0,.5f);ir.anchoredPosition=new Vector2(28,locked?-5:0);ir.sizeDelta=new Vector2(30,30);
        var im=icon.GetComponent<Image>();im.raycastTarget=false;
        if(!locked){im.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/coin.png");im.preserveAspect=true;}
        else {im.color=Wood;var edge=icon.AddComponent<Outline>();edge.effectColor=Ink;edge.effectDistance=Vector2.one*2;var loop=new GameObject("Pałąk",typeof(RectTransform),typeof(RoundedGardenPanel));loop.transform.SetParent(icon.transform,false);var rect=loop.GetComponent<RectTransform>();rect.anchoredPosition=new Vector2(0,17);rect.sizeDelta=new Vector2(23,25);var p=loop.GetComponent<RoundedGardenPanel>();p.color=new Color(1,.96f,.86f);p.radius=10;p.border=4;p.raycastTarget=false;loop.transform.SetAsFirstSibling();}
        Subject(go.transform,SceneLayoutSubject.Kind.Unlock,locked?"Biblia r.3.3: szklarnia L1 poziom 5, koszt 420":"Biblia r.2.2: pierwsza dodatkowa para = 40",position,approach,true,true);
    }
    static void StockStall(Transform parcel){
        var stall=parcel.Find("T52 v3 Stragan");
        var group=stall.gameObject.AddComponent<SortingGroup>();
        // Small original flower bunches and harvested produce rest on the counter.
        string[] names={"ready_2x-03ec388082f2.png","ready_2x-092aee9ddf80.png","ready_2x-25424239bbcb.png"};
        Vector2[] centers={new(-2.46f,.42f),new(-2.13f,.48f),new(-1.82f,.63f)};
        for(int i=0;i<3;i++){
            var art=Art("Towar · kwiaty "+i,"Assets/ImportedEmber/Inbox/Plants/"+names[i],stall,.31f,centers[i],2);
            var b=SceneLayoutValidator.VisibleBounds(art);var s=Subject(art,SceneLayoutSubject.Kind.Goods,"T14; makieta-v3-start: kwiaty na straganie, oryginał Inbox",new Vector2(b.center.x,b.min.y),b.center);s.supportedBy=stall;
        }
        var basket=Art("Towar · koszyk owoców","Assets/ImportedEmber/Inbox/Props/rosehip_2x-3fca0140415a.png",stall,.37f,new Vector2(-2.00f,.25f),3);var bb=SceneLayoutValidator.VisibleBounds(basket);var bs=Subject(basket,SceneLayoutSubject.Kind.Goods,"T14; makieta-v3-start: towar na ladzie, oryginał Inbox",new Vector2(bb.center.x,bb.min.y),bb.center);bs.supportedBy=stall;
    }
    public static void Save(){T52V3Layout.SaveBaseline();}
    public static void CorrectSecondIteration(){
        var parcel=W.Find("T52 v3 Działka 20x20");var b=parcel.GetComponent<GardenPlotBoundary>();
        Archive(parcel.Find("Płot obwodowy"));Archive(parcel.Find("Ścieżki do czterech bram"));
        b.center=new Vector2(-1.4f,-.9f);BuildFence(parcel,b);BuildPaths(parcel,b);
        W.Cast<Transform>().Single(t=>t.name.StartsWith("Pielęgnacja")).GetComponent<SceneLayoutSubject>().kind=SceneLayoutSubject.Kind.Tool;
        var unlocks=parcel.Find("Granice odblokowań");
        foreach(var canvas in unlocks.GetComponentsInChildren<Canvas>()){
            canvas.transform.localScale=Vector3.one*(.006f/canvas.transform.parent.lossyScale.x);
            var rect=canvas.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(rect.sizeDelta.x,76);
            var label=canvas.GetComponentInChildren<Text>();label.fontSize=43;
            canvas.GetComponent<RoundedGardenPanel>().radius=38;
            if(canvas.name.StartsWith("Szklarnia"))canvas.transform.position=new Vector2(-1.04f,4.70f);
        }
        // Destination stops at the boundary, rather than cutting across the future beds.
        var spur=parcel.Find("Ścieżki do czterech bram/Miejsce kolejnej pary").GetComponent<LineRenderer>();
        spur.SetPositions(new[]{new Vector3(-2.3f,-2.45f,.1f),new Vector3(-2.7f,-3.0f,.1f),new Vector3(-2,-3.4f,.1f),new Vector3(-1.6f,-3.8f,.1f)});
        var pair=unlocks.Cast<Transform>().Single(t=>t.name=="Para · 40").GetComponent<SceneLayoutSubject>();pair.approachLocal=pair.transform.InverseTransformPoint(new Vector2(-1.6f,-3.8f));
        Save();
    }
    public static void CorrectThirdIteration(){
        var parcel=W.Find("T52 v3 Działka 20x20");var boundary=parcel.GetComponent<GardenPlotBoundary>();
        // Replace only the previous round's boundary, retaining it in the inactive archive.
        Archive(parcel.Find("Płot obwodowy"));Archive(parcel.Find("Ścieżki do czterech bram"));
        BuildFence(parcel,boundary);BuildPaths(parcel,boundary);
        var spur=parcel.Find("Ścieżki do czterech bram/Miejsce kolejnej pary").GetComponent<LineRenderer>();
        spur.SetPositions(new[]{new Vector3(-2.3f,-2.45f,.1f),new Vector3(-2.7f,-3.0f,.1f),new Vector3(-2,-3.4f,.1f),new Vector3(-1.6f,-3.8f,.1f)});
        var oldShadows=W.Find("Kontakt z ziemią · ciepłe cienie");if(oldShadows)Archive(oldShadows);
        // Reach is measured from each actual outside bed edge, never from an unrelated path point.
        Vector2[] approaches={new(-.15f,-.63f),new(1.95f,-2.21f),new(2.99f,-3.01f),new(-2.24f,-2.21f),new(-1.20f,-3.01f),new(.90f,-4.60f)};
        for(int i=0;i<G.beds.Length;i++){
            var subject=G.beds[i].root.GetComponent<SceneLayoutSubject>();subject.approachLocal=subject.transform.InverseTransformPoint(approaches[i]);EditorUtility.SetDirty(subject);
        }
        var greenhouse=parcel.Find("Granice odblokowań/Szklarnia · Poziom 5 · 420").GetComponent<SceneLayoutSubject>();
        greenhouse.approachLocal=greenhouse.transform.InverseTransformPoint(new Vector2(-2.5f,3));EditorUtility.SetDirty(greenhouse);
        Save();
    }
    public static void Capture(int iteration){
        Save();Ember.EditorTools.AgentAutomation.AgentAutomation.OpenSceneNoPrompt(ProtectedGarden.ScenePath);
        T52V3Layout.Render("Library/SelfCheck/v3r2-iter"+iteration+".png");
    }
}
