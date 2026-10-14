using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

/// <summary>
/// Source A5 neighbour rigs: anchored feet, hierarchical upper body and deliberate
/// small greetings. Original disjoint masks cannot support large arm waves/work poses.
/// </summary>
public static class ImproveMainResidents
{
    const string RigName = "SourceResidentCutout";
    const string Folder = "Assets/Animations/MainResidents";
    static readonly string[] Parts = { "left-leg", "right-leg", "torso", "left-arm", "right-arm", "head", "eyelids" };

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Apply resident rigs in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Open the existing sprite garden first.");
        var garden = UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SingleOrDefault(g => g.gameObject.scene == scene);
        if (!garden || !garden.halina) throw new InvalidOperationException("Existing garden and Halina world parent are required.");
        var halinaAnimator = garden.halinaAnimator ? garden.halinaAnimator : garden.halina.GetComponent<Animator>();
        var halinaClips = halinaAnimator && halinaAnimator.runtimeAnimatorController ? halinaAnimator.runtimeAnimatorController.animationClips : Array.Empty<AnimationClip>();
        var halinaIdle = halinaClips.FirstOrDefault(clip => clip.name == "Halina_NPC_Idle");
        var halinaGreeting = halinaClips.FirstOrDefault(clip => clip.name == "Halina_NPC_Greeting");
        if (!halinaIdle || !halinaGreeting || !garden.halina.Find("eyelids/art"))
            throw new InvalidOperationException("The existing Halina NPC clips/eyelid node are required for the quality correction.");
        var world = garden.halina.parent;
        var basia = FindOriginal(world, "basia");
        var zdzislaw = FindOriginal(world, "zdzislaw");
        // Preflight all source frames before changing either resident.
        foreach (string id in new[] { "basia", "zdzislaw" })
        {
            var frames = Parts.Select(part => Load(id, part)).ToArray();
            if (frames.Any(sprite => !sprite) || frames.Any(sprite => sprite.rect.width != 160 || sprite.rect.height != 160 ||
                Mathf.Abs(sprite.pixelsPerUnit - frames[0].pixelsPerUnit) > .0001f || sprite.pivot != frames[0].pivot))
                throw new InvalidOperationException("Source resident parts have missing or inconsistent canvas/pivot/PPU: " + id);
        }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Animations", "MainResidents");
        Build(basia, "basia", new[] { new Vector2(36,56), new Vector2(44,56), new Vector2(40,50),
            new Vector2(33,34), new Vector2(47,34), new Vector2(40,29), new Vector2(40,24) });
        Build(zdzislaw, "zdzislaw", new[] { new Vector2(36,54), new Vector2(44,54), new Vector2(40,46),
            new Vector2(32,32), new Vector2(48,32), new Vector2(40,28), new Vector2(40,23) });
        CorrectHalina(garden, halinaIdle, halinaGreeting);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save original neighbour rigs.");
        AssetDatabase.SaveAssets();
        return "Basia and Zdzisław source A5 hierarchies, distinct Idle/Greeting controllers saved; Halina's incorrect eyelid bar disabled and 38-degree arm turn replaced by a 6-degree welcome gesture. Original root positions/scales, identity and roles preserved; " +
            "feet stay anchored, whole-poster bob disabled. Generic eyelid bars hidden. Review shoulder/neck seams and actual greeting footage; " +
            "large waves, closed-eye art, elbow/hand poses still require proper original-style patches. Greet trigger needs source dialogue/tap integration.";
    }

    static void CorrectHalina(NativeGarden garden, AnimationClip idle, AnimationClip greeting)
    {
        var root = garden.halina;
        var position = root.localPosition; var rotation = root.localRotation; var scale = root.localScale;
        foreach (var clip in new[] { idle, greeting })
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (binding.path == "eyelids/art" && binding.propertyName == "m_IsActive") AnimationUtility.SetEditorCurve(clip, binding, null);
            EditorUtility.SetDirty(clip);
        }
        var eyelids = root.Find("eyelids/art");
        var renderer = eyelids.GetComponent<SpriteRenderer>();
        if (renderer) { Undo.RecordObject(renderer, "Ukryj nieprawidłowy pasek powiek Haliny"); renderer.enabled = false; EditorUtility.SetDirty(renderer); }
        Undo.RecordObject(eyelids.gameObject, "Ukryj niezweryfikowane powieki Haliny");
        eyelids.gameObject.SetActive(false);
        Curve(greeting, "right-arm", "localEulerAnglesRaw.z", new[] { 0f,.20f,.48f,.84f,1.17f,1.50f,1.8f },
            new[] { 0f,-1f,-4.2f,-6f,-3.4f,-1f,0f });
        Curve(greeting, "head", "localEulerAnglesRaw.z", new[] { 0f,.24f,.58f,.90f,1.30f,1.8f },
            new[] { -.6f,-1.2f,-2.7f,-1.9f,-.7f,-.6f });
        EditorUtility.SetDirty(greeting);
        if (root.localPosition != position || root.localRotation != rotation || root.localScale != scale)
            throw new InvalidOperationException("Halina's transform changed during the correction.");
        // The shared clips are corrected above; save the same scene identity with its
        // hidden invalid eyelid renderer so new prefab instances cannot show the bar.
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, "Assets/Prefabs/Imported/Halina.prefab");
    }

    static SpriteRenderer FindOriginal(Transform world, string id)
    {
        var source = "Assets/ImportedEmber/a5-" + id + "-whole.png";
        var renderer = world.GetComponentsInChildren<SpriteRenderer>(true)
            .SingleOrDefault(sr => AssetDatabase.GetAssetPath(sr.sprite) == source);
        if (!renderer) throw new InvalidOperationException("Existing visible source NPC renderer is missing: " + id);
        return renderer;
    }

    static Sprite Load(string id, string part) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/a5-" + id + "-" + part + ".png");

    static void Build(SpriteRenderer original, string id, Vector2[] sourcePivots)
    {
        var root = original.transform;
        var position = root.localPosition; var rotation = root.localRotation; var scale = root.localScale;
        var previous = root.GetComponent<Animator>();
        if (previous && previous.runtimeAnimatorController && !AssetDatabase.GetAssetPath(previous.runtimeAnimatorController).StartsWith(Folder + "/", StringComparison.Ordinal))
            throw new InvalidOperationException("NPC has a different existing controller; refusing to replace it: " + id);
        var rig = root.Find(RigName);
        if (rig) Undo.DestroyObjectImmediate(rig.gameObject);
        rig = Node(RigName, root, Vector3.zero);
        rig.localScale = new Vector3(original.flipX ? -1 : 1, original.flipY ? -1 : 1, 1);
        var sprite = Load(id, "torso");
        Vector3 Point(Vector2 point) => new Vector3((point.x * 2 - sprite.pivot.x) / sprite.pixelsPerUnit,
            (sprite.rect.height - point.y * 2 - sprite.pivot.y) / sprite.pixelsPerUnit, 0);
        var pivots = sourcePivots.Select(Point).ToArray();
        var upper = Node("UpperBody", rig, pivots[2]);
        for (int i = 0; i < Parts.Length; i++)
        {
            Transform bone;
            if (i < 2) bone = Node(Parts[i], rig, pivots[i]);
            else if (i == 2) bone = upper;
            else if (i == 6) bone = upper.Find("head");
            else bone = Node(Parts[i], upper, pivots[i] - pivots[2]);
            var art = Node(i == 6 ? "UnverifiedEyelidArtHidden" : "art", bone, -(i == 6 ? pivots[5] : pivots[i]));
            var renderer = Undo.AddComponent<SpriteRenderer>(art.gameObject);
            renderer.sprite = Load(id, Parts[i]); renderer.sortingLayerName = original.sortingLayerName;
            renderer.sortingOrder = original.sortingOrder + i; renderer.sharedMaterial = original.sharedMaterial; renderer.color = original.color;
            // Source eyelids are a generic horizontal bar, not a verified closed eye.
            if (i == 6) renderer.enabled = false;
        }
        var group = root.GetComponent<SortingGroup>();
        if (!group) group = Undo.AddComponent<SortingGroup>(root.gameObject);
        Undo.RecordObject(group, "Sortuj części mieszkańca razem");
        group.sortingLayerName = original.sortingLayerName; group.sortingOrder = original.sortingOrder;
        if (!root.GetComponent<GardenResidentDepth>()) Undo.AddComponent<GardenResidentDepth>(root.gameObject);
        var bob = root.GetComponent<CozyResident>();
        if (bob) { Undo.RecordObject(bob, "Zakotwicz stopy mieszkańca"); bob.enabled = false; EditorUtility.SetDirty(bob); }
        var animator = root.GetComponent<Animator>();
        if (!animator) animator = Undo.AddComponent<Animator>(root.gameObject);
        Undo.RecordObject(animator, "Animator sąsiada");
        animator.runtimeAnimatorController = Controller(id, pivots[2]);
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Undo.RecordObject(original, "Zamień whole na oryginalne części"); original.enabled = false;
        var body = root.GetComponent<BoxCollider2D>();
        if (!body) body = Undo.AddComponent<BoxCollider2D>(root.gameObject);
        Undo.RecordObject(body, "Obszar powitania sąsiada");
        body.size = original.sprite.bounds.size;
        body.offset = original.sprite.bounds.center;
        EditorUtility.SetDirty(original); EditorUtility.SetDirty(animator); EditorUtility.SetDirty(group);
        if (root.localPosition != position || root.localRotation != rotation || root.localScale != scale)
            throw new InvalidOperationException("Resident root transform changed unexpectedly: " + id);
    }

    static Transform Node(string name, Transform parent, Vector3 position)
    {
        var node = new GameObject(name); Undo.RegisterCreatedObjectUndo(node, "Oryginalny rig mieszkańca");
        node.transform.SetParent(parent, false); node.transform.localPosition = position; return node.transform;
    }

    static AnimatorController Controller(string id, Vector3 upperPivot)
    {
        bool young = id == "basia";
        float duration = young ? 14.4f : 18.8f;
        float greetDuration = young ? 1.95f : 2.65f;
        string upper = RigName + "/UpperBody";
        var idle = Clip(id + "_Idle", duration, true);
        var greeting = Clip(id + "_Greeting", greetDuration, false);
        Curve(idle, upper, "localScale.y", new[] { 0f,duration*.125f,duration*.25f,duration*.375f,duration*.5f,duration*.625f,duration*.75f,duration*.875f,duration },
            new[] { 1f,young?1.004f:1.003f,1f,young?1.004f:1.003f,1f,young?1.004f:1.003f,1f,young?1.004f:1.003f,1f });
        Curve(idle, upper, "localEulerAnglesRaw.z", new[] { 0f,duration*.35f,duration*.5f,duration }, new[] { 0f,young?-.35f:.25f,0f,0f });
        Curve(idle, upper + "/head", "localEulerAnglesRaw.z", new[] { 0f,duration*.23f,duration*.28f,duration*.4f,duration*.47f,duration*.8f,duration*.88f,duration },
            new[] { 0f,0f,young?-1.8f:1.1f,young?-1.8f:1.1f,0f,0f,young?.7f:-.6f,0f });
        Curve(idle, upper + "/left-arm", "localEulerAnglesRaw.z", new[] { 0f,duration*.23f,duration*.31f,duration*.43f,duration*.5f,duration }, new[] { 0f,0f,young?-1.25f:.55f,young?-1.25f:.55f,0f,0f });
        Curve(idle, upper + "/right-arm", "localEulerAnglesRaw.z", new[] { 0f,duration*.25f,duration*.5f,duration*.75f,duration }, new[] { 0f,.4f,0f,-.4f,0f });
        var times = new[] { 0f,greetDuration*.12f,greetDuration*.3f,greetDuration*.53f,greetDuration*.77f,greetDuration };
        Curve(greeting, upper, "localScale.y", times, new[] { 1f,1.002f,young?1.006f:.997f,1.004f,1f,1f });
        Curve(greeting, upper, "localEulerAnglesRaw.z", times, new[] { 0f,young?-.35f:.35f,young?-.7f:.8f,young?-.4f:.35f,0f,0f });
        Curve(greeting, upper + "/head", "localEulerAnglesRaw.z", times, new[] { 0f,young?-.8f:1f,young?-3.1f:3.8f,young?-.9f:2.1f,young?.7f:0f,0f });
        Curve(greeting, upper + "/left-arm", "localEulerAnglesRaw.z", times, new[] { 0f,0f,young?-3.6f:-1.6f,young?-4.5f:-2.3f,young?-1.1f:-.6f,0f });
        Curve(greeting, upper + "/right-arm", "localEulerAnglesRaw.z", times, new[] { 0f,0f,young?.65f:2.5f,young?1.1f:3.4f,young?.3f:1f,0f });
        string path = Folder + "/" + id + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.parameters = new[] { new AnimatorControllerParameter { name = "Greet", type = AnimatorControllerParameterType.Trigger } };
        var machine = controller.layers[0].stateMachine;
        foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        foreach (var transition in machine.entryTransitions) machine.RemoveEntryTransition(transition);
        foreach (var state in machine.states.ToArray()) machine.RemoveState(state.state);
        var a = machine.AddState("Idle"); a.motion = idle; a.writeDefaultValues = false;
        var b = machine.AddState("Greeting"); b.motion = greeting; b.writeDefaultValues = false; machine.defaultState = a;
        var enter = a.AddTransition(b); enter.hasExitTime = false; enter.duration = .11f; enter.AddCondition(AnimatorConditionMode.If, 0, "Greet");
        var leave = b.AddTransition(a); leave.hasExitTime = true; leave.exitTime = .96f; leave.duration = .18f;
        EditorUtility.SetDirty(idle); EditorUtility.SetDirty(greeting); EditorUtility.SetDirty(a); EditorUtility.SetDirty(b);
        EditorUtility.SetDirty(machine); EditorUtility.SetDirty(controller);
        // Only the upper-body joint channels are animated: no entity/foot translation.
        foreach (var clip in new[] { idle,greeting })
            if (AnimationUtility.GetCurveBindings(clip).Any(binding => binding.path == "" || binding.path.Contains("leg")))
                throw new InvalidOperationException("NPC clip unexpectedly animates its root or feet.");
        return controller;
    }

    static AnimationClip Clip(string name, float duration, bool loop)
    {
        string path = Folder + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) { clip = new AnimationClip { name = name,frameRate = 60 }; AssetDatabase.CreateAsset(clip,path); }
        foreach (var binding in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip,binding,null);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop; settings.startTime = 0; settings.stopTime = duration;
        AnimationUtility.SetAnimationClipSettings(clip,settings); return clip;
    }

    static void Curve(AnimationClip clip,string path,string property,float[] times,float[] values)
    {
        var keys = new Keyframe[times.Length];
        for (int i = 0;i < keys.Length;i++) keys[i] = new Keyframe(times[i],values[i],0,0);
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),new AnimationCurve(keys));
    }
}
