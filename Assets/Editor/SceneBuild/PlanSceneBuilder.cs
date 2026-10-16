using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ember.SceneBuild
{
    public static class PlanSceneBuilder
    {
        public const string Example="Docs/Plan/PlanSceny/ogrod.plan.json";
        [MenuItem("Tools/Ember/Plan Scene/Build")]
        public static void BuildMenu()
        {
            var settings=Selection.activeObject as PlanGridSettings;
            if(!settings) throw new InvalidOperationException("Select a calibrated PlanGridSettings asset");
            Build(ScenePlan.Parse(File.ReadAllText(Example)),settings);
        }
        [MenuItem("Tools/Ember/Plan Scene/Preview")]
        public static void Preview()
        {
            var p=ScenePlan.Parse(File.ReadAllText(Example));
            Debug.Log($"Plan: {p.Objects.Count(o=>o.Draw)} objects, {p.Paths.Count} edges, {p.Fence.Count} fence segments; Apply={p.ApplyAllowed}\n"+string.Join("\n",p.Diagnostics));
        }
        public static GameObject Build(ScenePlan plan,PlanGridSettings settings)
        {
            if(!plan.ApplyAllowed||!settings.calibrated) throw new InvalidOperationException("Plan approval and calibrated grid required");
            var grid=settings.ToGrid();
            Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Build plan scene");
            var stage=new GameObject("Ember Plan (generated)");
            Undo.RegisterCreatedObjectUndo(stage,"Build plan");
            stage.AddComponent<GeneratedPlanRoot>().source=Example;
            try
            {
                foreach(var o in plan.Objects.Where(o=>o.Draw))
                {
                    var root=new GameObject(o.Id); root.transform.SetParent(stage.transform,false); root.transform.position=V(grid.World(o.Feet));
                    var visual=new GameObject("Visuals"); visual.transform.SetParent(root.transform,false);
                    UnityEngine.Object asset=string.IsNullOrEmpty(o.Asset)?null:AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(o.Asset);
                    GameObject instance=null;
                    if(asset is GameObject prefab) { instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab); instance.transform.SetParent(visual.transform,false); }
                    else if(AssetDatabase.LoadAssetAtPath<Sprite>(o.Asset??"") is Sprite sprite) { instance=new GameObject("Sprite",typeof(SpriteRenderer)); instance.transform.SetParent(visual.transform,false); instance.GetComponent<SpriteRenderer>().sprite=sprite; }
                    if(!instance)
                    {
                        Debug.LogError("Missing prefab/sprite: "+o.Id+" "+o.Asset);
                        instance=new GameObject("MISSING ASSET",typeof(SpriteRenderer)); instance.transform.SetParent(visual.transform,false);
                        instance.GetComponent<SpriteRenderer>().sprite=Square; instance.GetComponent<SpriteRenderer>().color=Color.magenta;
                    }
                    var renderers=instance.GetComponentsInChildren<Renderer>();
                    if(renderers.Length>0)
                    {
                        Bounds bounds=renderers[0].bounds; foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                        visual.transform.position+=new Vector3(root.transform.position.x-bounds.center.x,root.transform.position.y-bounds.min.y,0);
                    }
                    if(!string.IsNullOrEmpty(o.Soil))
                    {
                        var soil=AssetDatabase.LoadAssetAtPath<Sprite>(o.Soil);
                        if(!soil) Debug.LogError("Missing soil sprite: "+o.Id+" "+o.Soil);
                        else
                        {
                            var soilObject=new GameObject("Soil",typeof(SpriteRenderer));soilObject.transform.SetParent(visual.transform,false);
                            var soilRenderer=soilObject.GetComponent<SpriteRenderer>();soilRenderer.sprite=soil;soilRenderer.sortingOrder=-1;
                            soilObject.transform.position=root.transform.position-new Vector3(soil.bounds.center.x,soil.bounds.min.y,0);
                        }
                    }
                    // Existing depth system owns world-object order; GroundAnchor stays at root.
                    root.AddComponent<SortingGroup>();
                    var depthType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CozyWorldDepth")).FirstOrDefault(t=>t!=null);
                    if(depthType==null) throw new InvalidOperationException("Existing CozyWorldDepth component missing");
                    var depth=root.AddComponent(depthType); depthType.GetMethod("Refresh").Invoke(depth,null);
                    var shadow=new GameObject(o.Id+" ContactShadow"); shadow.transform.SetParent(stage.transform,false); shadow.transform.position=root.transform.position;
                    var sr=shadow.AddComponent<SpriteRenderer>(); sr.sprite=Shadow; sr.color=new Color(74/255f,64/255f,38/255f,.18f); sr.sortingOrder=-3990;
                    float width=(float)((o.W+o.H)*grid.Width/2*1.08); shadow.transform.localScale=new Vector3(width,width*.375f,1);
                }
                foreach(var s in plan.Paths) Line(stage.transform,s,grid,new Color(.72f,.57f,.36f),-4000);
                foreach(var s in plan.Fence) Line(stage.transform,s,grid,new Color(.36f,.24f,.18f),-3900);
                foreach(var old in SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g!=stage&&g.GetComponent<GeneratedPlanRoot>()).ToArray()) Undo.DestroyObjectImmediate(old);
                Undo.CollapseUndoOperations(undo); return stage;
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }
        static void Line(Transform parent,Segment s,Grid grid,Color color,int order)
        {
            var a=V(grid.World(s.A)); var b=V(grid.World(s.B));
            var go=new GameObject(s.Id,typeof(SpriteRenderer)); go.transform.SetParent(parent,false); go.transform.position=(a+b)/2;
            go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
            go.transform.localScale=new Vector3(Vector3.Distance(a,b)+.002f,(float)(s.Width*grid.Height),1);
            var r=go.GetComponent<SpriteRenderer>(); r.sprite=Square;r.color=color;r.sortingOrder=order;
        }
        static Vector3 V(Point p)=>new Vector3((float)p.X,(float)p.Y,0);
        static Sprite square,shadowSprite;
        static Sprite Square { get { if(!square) square=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);return square; } }
        static Sprite Shadow
        {
            get
            {
                if(shadowSprite) return shadowSprite;
                var t=new Texture2D(64,64,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;
                for(int y=0;y<64;y++) for(int x=0;x<64;x++) { float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude; t.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,r)))); }
                t.Apply();shadowSprite=Sprite.Create(t,new Rect(0,0,64,64),Vector2.one*.5f,64);return shadowSprite;
            }
        }
    }
}
