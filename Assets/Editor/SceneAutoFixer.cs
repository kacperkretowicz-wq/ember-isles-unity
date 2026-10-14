using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Newtonsoft.Json.Linq;

public static class SceneAutoFixer
{
    [MenuItem("Ogrodek AI/2. Auto-Naprawa Sceny, Skali i Y-Sortingu")]
    public static void Menu()=>Debug.Log(Apply());
    public static NativeGarden Garden(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Use Edit Mode.");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity")throw new InvalidOperationException("Open the actual garden scene.");return UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include).Single(g=>g.gameObject.scene==scene);}
    public static Bounds BoundsOf(Transform root){var parts=root.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite&&s.enabled&&s.name!="Blask").ToArray();if(parts.Length==0)throw new InvalidOperationException("No authored sprite bounds: "+root.name);var bounds=parts[0].bounds;foreach(var sr in parts.Skip(1))bounds.Encapsulate(sr.bounds);return bounds;}
    static void Height(Transform root,float wanted){var bounds=BoundsOf(root);if(bounds.size.y<.001f)throw new InvalidOperationException("Empty bounds.");Undo.RecordObject(root,"Reference height in world units");root.localScale*=wanted/bounds.size.y;}
    static void RequireProtectedSceneAcceptance() => throw new InvalidOperationException("T01: masowy SceneAutoFixer zablokowany do odbioru ochrony T02. Nie modyfikowano sceny ani importerow.");
    [MenuItem("Ogrodek AI/Auto-Naprawa Sceny (dry-run)")]
    public static void DryRunMenu() => Debug.Log(DryRun().ToString());
    public static JObject DryRun()
    {
        var garden = Garden();
        var world = garden.GetComponent<CozyWorldLayout>()?.world ?? garden.halina.parent;
        var changes = new JArray();
        void Skip(Transform target, string field, object wanted)
        {
            changes.Add(JObject.FromObject(new { target = ProtectedGarden.PathOf(target), id = ProtectedGarden.Id(target), field, proposed = wanted, status = "skipped", reason = ProtectedGarden.BlocksTransform(target, garden) ? "protected object/descendant/ancestor" : "legacy Apply blocked pending owner T02 acceptance" }));
        }
        Skip(world, "localScale", "normalize projection to house height 3.8");
        Skip(garden.transform, "CozyWorldLayout", "world, normalized, sourceToWorldScale, bedVisualScale, pathsNormalized");
        Skip(garden.gardenCamera.transform, "position", "multiply x/y by projection factor");
        Skip(garden.gardenCamera.transform, "Camera.orthographicSize", "multiply by projection factor");
        Skip(garden.gardenCamera.transform, "GardenCameraGesture.worldScale", "projection factor");
        Skip(garden.gardenCamera.transform, "Camera.transparencySortMode", "CustomAxis");
        Skip(garden.gardenCamera.transform, "Camera.transparencySortAxis", "0,1,0");
        foreach (Transform root in world)
        {
            float height = root.name.StartsWith("Domek") ? 3.8f : root.name.StartsWith("tree") ? 2.4f : root.name == "table" || root == garden.well ? 1.1f : root.name == "chair" ? .85f : root.name.StartsWith("Latarnia") ? .75f : 0;
            if (height > 0) Skip(root, "localScale", "renderer height " + height);
            if (root.name.StartsWith("Latarnia")) Skip(root, "position", "house bounds min + porch clearance");
            if (root.name.StartsWith("Płot")) foreach (Transform section in root) Skip(section, "localScale", "renderer height 0.75");
            if (root.GetComponentsInChildren<SpriteRenderer>(true).Any(s => s.sprite && s.enabled) && !root.GetComponent<CozyProceduralAnimator>() && root.name != "Malowana trawa" && root.name != "Kontakt z ziemią · ciepłe cienie")
            {
                var targets = root.name.StartsWith("Płot") ? root.Cast<Transform>() : new[] { root };
                foreach (var target in targets) foreach (var field in new[] { "SortingGroup", "CozyWorldDepth.footOffset", "sortingOrder" }) Skip(target, field, "install measured foot sorting");
            }
        }
        foreach (var bed in garden.beds) Skip(bed.root, "localScale", "soil renderer height 0.75");
        foreach (var sr in world.GetComponentsInChildren<SpriteRenderer>(true)) Skip(sr.transform, "SpriteRenderer.spriteSortPoint", "Pivot");
        foreach (var actor in world.GetComponentsInChildren<Animator>(true).Where(a => a.transform == garden.halina || a.GetComponent<GardenResidentActivity>() || a.name == "Pan Zdzisław"))
        {
            Skip(actor.transform, "localScale", "renderer height 1.45");
            if (actor.GetComponent<GardenResidentActivity>()) Skip(actor.transform, "position", "table bounds min + standing clearance");
        }
        if (garden.visitor)
        {
            Skip(garden.visitor.Find("Visuals") ?? garden.visitor, "localScale", "rabbit renderer height 0.45");
            Skip(garden.visitor, "BoxCollider2D.size", "measured rabbit bounds");
            Skip(garden.visitor, "BoxCollider2D.offset", "measured rabbit center");
        }
        var butterfly = garden.GetComponentInChildren<GardenButterfly>(true);
        if (butterfly) Skip(butterfly.transform, "localScale", "renderer height 0.22");
        foreach (var line in world.GetComponentsInChildren<LineRenderer>(true).Where(l => l.useWorldSpace))
        {
            for (int i = 0; i < line.positionCount; i++) Skip(line.transform, "LineRenderer.positions[" + i + "]", "multiply x/y by sourceToWorldScale");
            Skip(line.transform, "LineRenderer.widthMultiplier", "multiply by sourceToWorldScale");
        }
        foreach (var field in new[] { "bedHalfSize", "groundCenterOffset", "footClearance" }) Skip(garden.transform, "GardenNavigation." + field, "measured garden scale");
        Skip(world, "CozyRigAndAnimationBuilder.Apply", "disabled opaque legacy rig installer; no invocation");
        var imports = CozyAssetPostprocessor.NormalizeSceneSpritesDryRun(garden);
        return new JObject { ["mode"] = "dry-run", ["legacyApplyEnabled"] = false, ["changes"] = changes, ["imports"] = imports, ["sceneWrites"] = 0 };
    }
    public static string Apply()
    {
        RequireProtectedSceneAcceptance();
        var garden=Garden();var world=garden.GetComponent<CozyWorldLayout>()?.world??garden.halina.parent;
        var marker=garden.GetComponent<CozyWorldLayout>();if(!marker)marker=Undo.AddComponent<CozyWorldLayout>(garden.gameObject);Undo.RecordObject(marker,"Measured world scale");marker.world=world;
        var before=world.Cast<Transform>().Where(t=>t.GetComponentsInChildren<SpriteRenderer>(true).Any(s=>s.sprite&&s.enabled)).Select(t=>new{name=t.name,height=BoundsOf(t).size.y}).ToArray();
        if(!marker.normalized){CozyAssetPostprocessor.NormalizeSceneSprites(garden);
            var house=world.Cast<Transform>().Single(t=>t.name.StartsWith("Domek"));float factor=3.8f/BoundsOf(house).size.y;
            Undo.RecordObject(world,"Normalize garden projection");world.localScale*=factor;marker.sourceToWorldScale=factor;marker.normalized=true;
            Undo.RecordObject(garden.gardenCamera.transform,"Measured camera frame");var cameraPosition=garden.gardenCamera.transform.position;cameraPosition.x*=factor;cameraPosition.y*=factor;garden.gardenCamera.transform.position=cameraPosition;
            var gesture=garden.gardenCamera.GetComponent<GardenCameraGesture>();if(gesture){Undo.RecordObject(gesture,"Source camera scale");gesture.worldScale=factor;EditorUtility.SetDirty(gesture);}
            Undo.RecordObject(garden.gardenCamera,"Measured camera size");garden.gardenCamera.orthographicSize*=factor;
        }
        foreach(var root in world.Cast<Transform>().ToArray()){
            if(root.name.StartsWith("Domek"))Height(root,3.8f);
            else if(root.name.StartsWith("tree"))Height(root,2.4f);
            else if(root.name=="table"||root==garden.well)Height(root,1.1f);
            else if(root.name=="chair")Height(root,.85f);
            else if(root.name.StartsWith("Latarnia"))Height(root,.75f);
        }
        foreach(var bed in garden.beds){float current=bed.soil.bounds.size.y;Undo.RecordObject(bed.root,"Reference bed height");bed.root.localScale*=.75f/current;}
        marker.bedVisualScale=garden.beds[0].root.lossyScale.x;
        var fence=world.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("Płot"));if(fence)foreach(Transform section in fence)Height(section,.75f);
        var actors=world.GetComponentsInChildren<Animator>(true).Where(a=>a.transform==garden.halina||a.GetComponent<GardenResidentActivity>()||a.name=="Pan Zdzisław").ToArray();foreach(var actor in actors)Height(actor.transform,1.45f);
        // NativeGarden owns rabbit root motion/activation; scale its art, which it never resets.
        var rabbitVisual=garden.visitor.Find("Visuals")??garden.visitor.Cast<Transform>().First(t=>t.GetComponent<SpriteRenderer>());Height(rabbitVisual,.45f);
        var rabbitBounds=BoundsOf(garden.visitor);var rabbitHit=garden.visitor.GetComponent<BoxCollider2D>();if(rabbitHit){Undo.RecordObject(rabbitHit,"Rabbit collider follows measured art");var scale=garden.visitor.lossyScale;rabbitHit.size=new Vector2(rabbitBounds.size.x/Mathf.Abs(scale.x),rabbitBounds.size.y/Mathf.Abs(scale.y));rabbitHit.offset=garden.visitor.InverseTransformPoint(rabbitBounds.center);EditorUtility.SetDirty(rabbitHit);}
        var butterfly=garden.GetComponentInChildren<GardenButterfly>(true);if(butterfly)Height(butterfly.transform,.22f);
        var lamp=world.Cast<Transform>().First(t=>t.name.StartsWith("Latarnia"));Undo.RecordObject(lamp,"Lantern porch clearance");var houseBounds=BoundsOf(world.Cast<Transform>().Single(t=>t.name.StartsWith("Domek")));lamp.position=new Vector3(houseBounds.min.x-.35f,houseBounds.min.y+.10f,0);
        var basia=actors.First(a=>a.GetComponent<GardenResidentActivity>());var table=world.Find("table");var tableBounds=BoundsOf(table);Undo.RecordObject(basia.transform,"Clear the table and chair footprint");basia.transform.position=new Vector3(tableBounds.min.x-.22f,tableBounds.min.y+.15f,0);
        if(!marker.pathsNormalized){foreach(var line in world.GetComponentsInChildren<LineRenderer>(true).Where(l=>l.useWorldSpace)){Undo.RecordObject(line,"Normalize world-space path");var points=new Vector3[line.positionCount];line.GetPositions(points);for(int i=0;i<points.Length;i++){points[i].x*=marker.sourceToWorldScale;points[i].y*=marker.sourceToWorldScale;}line.SetPositions(points);line.widthMultiplier*=marker.sourceToWorldScale;EditorUtility.SetDirty(line);}marker.pathsNormalized=true;}
        var navigation=garden.GetComponent<GardenNavigation>();if(navigation){Undo.RecordObject(navigation,"Measured bed navigation");navigation.bedHalfSize=new Vector2(1.1f,1.05f)*marker.bedVisualScale;navigation.groundCenterOffset=new Vector2(0,.25f)*marker.bedVisualScale;navigation.footClearance=Mathf.Max(.18f,.16f*marker.sourceToWorldScale);}
        garden.gardenCamera.transparencySortMode=TransparencySortMode.CustomAxis;garden.gardenCamera.transparencySortAxis=Vector3.up;
        foreach(var sr in world.GetComponentsInChildren<SpriteRenderer>(true)){Undo.RecordObject(sr,"Bottom pivot sort");sr.spriteSortPoint=SpriteSortPoint.Pivot;}
        EditorUtility.SetDirty(marker);EditorUtility.SetDirty(garden.gardenCamera);if(navigation)EditorUtility.SetDirty(navigation);
        string rigs=CozyRigAndAnimationBuilder.Apply();
        foreach(var root in world.Cast<Transform>().ToArray()){
            if(root.name=="Malowana trawa"||root.name=="Kontakt z ziemią · ciepłe cienie"||root.GetComponent<CozyProceduralAnimator>()||!root.GetComponentsInChildren<SpriteRenderer>(true).Any(s=>s.sprite&&s.enabled))continue;
            if(root==fence){foreach(Transform section in fence)InstallDepth(section);continue;}
            InstallDepth(root);
        }
        Directory.CreateDirectory("Docs/Evidence");File.WriteAllText("Docs/Evidence/cozy-scale-before.json",Newtonsoft.Json.JsonConvert.SerializeObject(before,Newtonsoft.Json.Formatting.Indented));
        var after=world.Cast<Transform>().Where(t=>t.GetComponentsInChildren<SpriteRenderer>(true).Any(s=>s.sprite&&s.enabled)).Select(t=>new{name=t.name,height=BoundsOf(t).size.y}).ToArray();File.WriteAllText("Docs/Evidence/cozy-scale-after.json",Newtonsoft.Json.JsonConvert.SerializeObject(after,Newtonsoft.Json.Formatting.Indented));
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);AssetDatabase.SaveAssets();
        return "Reference world heights applied from renderer.bounds, bottom-pivot PPU normalization, porch clearance, table standing position and CustomAxis Y sorting. "+rigs;
    }
    static void InstallDepth(Transform root){var group=root.GetComponent<SortingGroup>();if(!group)group=Undo.AddComponent<SortingGroup>(root.gameObject);var depth=root.GetComponent<CozyWorldDepth>();if(!depth)depth=Undo.AddComponent<CozyWorldDepth>(root.gameObject);Undo.RecordObject(depth,"Cozy foot sorting");depth.footOffset=BoundsOf(root).min.y-root.position.y;depth.Refresh();EditorUtility.SetDirty(group);EditorUtility.SetDirty(depth);}
}
