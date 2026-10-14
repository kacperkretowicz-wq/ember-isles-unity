using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

/// <summary>
/// Run through the existing live Editor eval_file command in Edit Mode.
/// Creates only new assets; preserves the source resident/controller/flower art.
/// </summary>
public static class InstallResidentActivity
{
    const string ScenePath = "Assets/Scenes/MojOgrodekSprite.unity";
    const string Folder = "Assets/Animations/ResidentActivities";
    const string Sheet = "Assets/Art/ResidentActivities/BasiaArmSegments.png";
    const string Rig = "SourceResidentCutout/UpperBody";
    const string NewArm = Rig + "/BouquetActivityArm";
    const string Forearm = NewArm + "/Forearm";
    const string OriginalArm = Rig + "/right-arm/art";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("InstallResidentActivity requires Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the original sprite garden scene.");
        var garden = UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include)
            .SingleOrDefault(g => g.gameObject.scene == scene);
        var display = UnityEngine.Object.FindObjectsByType<GardenBouquetDisplay>(FindObjectsInactive.Include)
            .SingleOrDefault(d => d.gameObject.scene == scene);
        if (!garden || !garden.halina || !display || !display.bouquets)
            throw new InvalidOperationException("Existing garden, resident world, and source table bouquet display are required.");
        var original = garden.halina.parent.GetComponentsInChildren<SpriteRenderer>(true)
            .SingleOrDefault(sr => AssetDatabase.GetAssetPath(sr.sprite) == "Assets/ImportedEmber/a5-basia-whole.png");
        if (!original) throw new InvalidOperationException("The original Basia root was not found.");
        var root = original.transform;
        var animator = root.GetComponent<Animator>();
        var upper = root.Find(Rig);
        var shoulder = root.Find(Rig + "/right-arm");
        var armRenderer = root.Find(OriginalArm)?.GetComponent<SpriteRenderer>();
        if (!animator || !upper || !shoulder || !armRenderer)
            throw new InvalidOperationException("Apply the existing source resident rig first.");
        string currentController = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
        if (currentController != "Assets/Animations/MainResidents/basia.controller" &&
            currentController != Folder + "/BasiaActivities.controller")
            throw new InvalidOperationException("Basia has an unknown controller; inspect it before changing this integration.");
        var sourceIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/MainResidents/basia_Idle.anim");
        var sourceGreeting = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/MainResidents/basia_Greeting.anim");
        if (!sourceIdle || !sourceGreeting) throw new InvalidOperationException("Existing Basia idle/greeting clips are missing.");
        var position = root.localPosition; var rotation = root.localRotation; var scale = root.localScale;
        var spritePair = ImportArmSprites();
        EnsureFolder(Folder);

        var activityArm = Child(upper, "BouquetActivityArm");
        Undo.RecordObject(activityArm, "Bark pracującej ręki Basi");
        activityArm.localPosition = shoulder.localPosition;
        activityArm.localRotation = Quaternion.identity;
        activityArm.localScale = Vector3.one;
        var upperArt = Child(activityArm, "art");
        float upperScale = .35f / spritePair[0].bounds.size.y;
        SetArt(upperArt, spritePair[0], upperScale, original, original.sortingOrder + 4);
        var forearm = Child(activityArm, "Forearm");
        Undo.RecordObject(forearm, "Łokieć pracującej ręki Basi");
        var upperSprite = spritePair[0];
        // Rounded joint centers were visually inspected in the generated sheet.
        // The shoulder uses the imported sprite pivot; the elbow is within its
        // rounded overlap patch, never attached to a transparent bounding corner.
        Vector3 elbow = new Vector3((upperSprite.rect.width * .79f - upperSprite.pivot.x) / upperSprite.pixelsPerUnit,
            (upperSprite.rect.height * .13f - upperSprite.pivot.y) / upperSprite.pixelsPerUnit, 0) * upperScale;
        forearm.localPosition = elbow;
        forearm.localRotation = Quaternion.Euler(0, 0, 115);
        forearm.localScale = Vector3.one;
        var forearmArt = Child(forearm, "art");
        float lowerScale = .31f / spritePair[1].bounds.size.x;
        SetArt(forearmArt, spritePair[1], lowerScale, original, original.sortingOrder + 8);
        var finger = Child(forearm, "FingerPinchPoint");
        Undo.RecordObject(finger, "Punkt dłoni Basi");
        var lowerSprite = spritePair[1];
        finger.localPosition = new Vector3((lowerSprite.rect.width * .08f - lowerSprite.pivot.x) / lowerSprite.pixelsPerUnit,
            (lowerSprite.rect.height * .34f - lowerSprite.pivot.y) / lowerSprite.pixelsPerUnit, 0) * lowerScale;
        finger.localRotation = Quaternion.identity; finger.localScale = Vector3.one;
        SetWorkingArmForeground(activityArm,display);

        var idle = CloneBaseline(sourceIdle, "Basia_ActivityIdle");
        var greeting = CloneBaseline(sourceGreeting, "Basia_ActivityGreeting");
        SetArmVisibility(idle, false, idle.length,root.gameObject);
        SetArmVisibility(greeting, false, greeting.length,root.gameObject);
        var arrange = BuildActivity(root.gameObject,RestAngles(root,activityArm,forearm,finger));
        ValidateNativeVisibility(root.gameObject,idle,greeting,arrange);
        var controller = BuildController(idle, greeting, arrange);
        Undo.RecordObject(animator, "Czynność Basi przy bukiecie");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Undo.RecordObject(armRenderer, "Spoczynkowa ręka Basi"); armRenderer.enabled = true;
        var activity = root.GetComponent<GardenResidentActivity>();
        if (!activity) activity = Undo.AddComponent<GardenResidentActivity>(root.gameObject);
        Undo.RecordObject(activity, "Połącz Basię z istniejącymi bukietami");
        activity.animator = animator; activity.display = display;
        activity.firstReactionDelay = 1.15f; activity.repeatDelay = 24f;
        EditorUtility.SetDirty(activity); EditorUtility.SetDirty(animator); EditorUtility.SetDirty(armRenderer);
        if (root.localPosition != position || root.localRotation != rotation || root.localScale != scale)
            throw new InvalidOperationException("The installer unexpectedly changed Basia's world transform.");
        foreach (var clip in new[] { idle, greeting, arrange })
            if (AnimationUtility.GetCurveBindings(clip).Any(binding => binding.path == "" || binding.path.Contains("leg")))
                throw new InvalidOperationException("The activity unexpectedly animates the root or feet.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save resident activity references.");
        AssetDatabase.SaveAssets();
        var savedRoot = root.localPosition;
        // A non-destructive local pose sample yields the real fingertip alignment
        // for visual review, then restores all scene transforms and renderer flags.
        var oldUpperRotation = activityArm.localRotation; var oldLowerRotation = forearm.localRotation;
        activityArm.localRotation = Quaternion.Euler(0, 0, -48);
        forearm.localRotation = Quaternion.Euler(0, 0, 53);
        Vector3 reach = finger.position;
        activityArm.localRotation = oldUpperRotation; forearm.localRotation = oldLowerRotation;
        if (root.localPosition != savedRoot) throw new InvalidOperationException("Alignment inspection moved the resident.");
        var nearest = (display.slots ?? Array.Empty<Transform>()).Where(slot => slot).OrderBy(slot => Vector2.Distance(slot.position, reach)).FirstOrDefault();
        Vector3 nearestPoint = nearest ? nearest.position + Vector3.up * display.stemHeight * .38f : reach;
        return "Basia: native 5.8-second anticipate/reach/three adjustments/check/return sequence; two source-style generated arm segments, original head/torso/feet and Greet preserved. " +
            "Only reacts to real rendered tabletop bouquets; presentation owns no inventory/rewards/save. Root remains " + root.position + ". " +
            "Strongest fingertip point " + reach + "; nearest tabletop stem point " + nearestPoint + "; distance " + Vector2.Distance(reach, nearestPoint).ToString("F3") + ". " +
            "Review 0.5-second arm swap, shoulder/elbow overlap, three adjustments, interrupted Greet, empty-table cancellation and physical tabletop reach. No user save was touched.";
    }

    /// <summary>
    /// Puts the first visible bouquet at the existing right tabletop point and
    /// aligns Basia beside that point. It preserves both source slot transforms,
    /// all flower transforms, the source table and the resident's anchored feet.
    /// Only the animated working arm is allowed in front of the tabletop.
    /// </summary>
    public static string AlignReadableStation()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Align the authored station in Edit Mode.");
        var scene=SceneManager.GetActiveScene();
        if(scene.path != ScenePath) throw new InvalidOperationException("Open the original sprite garden scene.");
        var resident=UnityEngine.Object.FindObjectsByType<GardenResidentActivity>(FindObjectsInactive.Include).SingleOrDefault(a=>a.gameObject.scene==scene);
        if(!resident || !resident.display || resident.display.slots==null || resident.display.slots.Length!=2 || resident.display.slots.Any(slot=>!slot))
            throw new InvalidOperationException("Two existing tabletop points and an installed resident are required.");
        var display=resident.display;
        if(display.slots[0].position.x < display.slots[1].position.x)
        {
            Undo.RecordObject(display,"Pierwszy bukiet po stronie Basi");
            var first=display.slots[0]; display.slots[0]=display.slots[1]; display.slots[1]=first;
            EditorUtility.SetDirty(display);
        }
        var arm=resident.transform.Find(NewArm);
        if(!arm) throw new InvalidOperationException("Installed working arm is missing.");
        SetWorkingArmForeground(arm,display);
        return AlignStation(0)+" First display entry uses the unchanged right tabletop point; only working arm sorts immediately above source table and below bouquets.";
    }

    static void SetWorkingArmForeground(Transform arm,GardenBouquetDisplay display)
    {
        var table=display.transform.GetComponentInParent<SpriteRenderer>();
        if(!table || AssetDatabase.GetAssetPath(table.sprite)!="Assets/ImportedEmber/table.png")
            throw new InvalidOperationException("Working-arm depth requires the actual source table ancestor.");
        var group=arm.GetComponent<SortingGroup>();
        if(!group) group=Undo.AddComponent<SortingGroup>(arm.gameObject);
        Undo.RecordObject(group,"Ręka nad blatem; ciało zachowuje głębię");
        group.sortAtRoot=true; group.sortingLayerName=table.sortingLayerName; group.sortingOrder=table.sortingOrder+1;
        if(display.sortingOrder!=0 && group.sortingOrder >= display.sortingOrder)
            throw new InvalidOperationException("Bouquet display must sort above the hand/tabletop.");
        EditorUtility.SetDirty(group);
    }

    /// <summary>
    /// Explicit optional authoring action. Places Basia at the near side of the
    /// existing table so the strongest reach meets one real display slot. Her
    /// root and both feet remain completely unanimated. Call after visual review.
    /// Repeating the same slot computes a zero translation instead of drifting.
    /// </summary>
    public static string AlignStation(int slotIndex = 0)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Align Basia's authored station in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the original sprite garden scene.");
        var resident = UnityEngine.Object.FindObjectsByType<GardenResidentActivity>(FindObjectsInactive.Include)
            .SingleOrDefault(a => a.gameObject.scene == scene);
        if (!resident || !resident.display || resident.display.slots == null || slotIndex < 0 ||
            slotIndex >= resident.display.slots.Length || !resident.display.slots[slotIndex])
            throw new InvalidOperationException("An installed activity and actual tabletop slot are required.");
        var root = resident.transform;
        var upperArm = root.Find(NewArm); var forearm = root.Find(Forearm);
        var finger = root.Find(Forearm + "/FingerPinchPoint");
        if (!upperArm || !forearm || !finger) throw new InvalidOperationException("Installed arm joints are missing.");
        var upperRotation = upperArm.localRotation; var forearmRotation = forearm.localRotation;
        Vector3 reach;
        try
        {
            upperArm.localRotation = Quaternion.Euler(0,0,-48);
            forearm.localRotation = Quaternion.Euler(0,0,53);
            reach = finger.position;
        }
        finally { upperArm.localRotation = upperRotation; forearm.localRotation = forearmRotation; }
        Vector3 target = resident.display.slots[slotIndex].position + Vector3.up * resident.display.stemHeight * .38f;
        Vector3 shift = target - reach; shift.z = 0;
        if (shift.magnitude > 2.5f)
            throw new InvalidOperationException("Table is over 2.5 units beyond the current resident station; review world placement first.");
        Vector3 before = root.position;
        Undo.RecordObject(root,"Ustaw Basię przy prawdziwym bukiecie");
        root.position = before + shift;
        var bob = root.GetComponent<CozyResident>();
        if (bob)
        {
            Undo.RecordObject(bob,"Zachowaj zakotwiczone stanowisko Basi");
            bob.home = root.position; bob.enabled = false; EditorUtility.SetDirty(bob);
        }
        EditorUtility.SetDirty(root); EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Basia's table station.");
        return "Basia static tabletop station aligned to actual bouquet slot " + slotIndex + "; root " + before + " -> " + root.position +
            "; shift " + shift + ". Her root and feet are not animated; original resident and table art retained. " +
            "Review that standing feet clear the tabletop/chair/flowerbeds and the working hand meets the visible stems.";
    }

    static Sprite[] ImportArmSprites()
    {
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        if (!importer) throw new InvalidOperationException("The new transparent arm sheet is missing.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 512;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.isReadable = true;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
        var pixels = texture.GetPixels32();
        var upper = AlphaBounds(pixels, texture.width, texture.height, 0, Mathf.RoundToInt(texture.width * .46f));
        var lower = AlphaBounds(pixels, texture.width, texture.height, Mathf.RoundToInt(texture.width * .46f), texture.width);
#pragma warning disable 0618
        importer.spritesheet = new[] {
            new SpriteMetaData { name = "Basia_UpperArm", rect = upper, alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.34f,.96f) },
            new SpriteMetaData { name = "Basia_ForearmHand", rect = lower, alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.89f,.63f) }
        };
#pragma warning restore 0618
        importer.isReadable = false;
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();
        var result = new[] { sprites.SingleOrDefault(s => s.name == "Basia_UpperArm"), sprites.SingleOrDefault(s => s.name == "Basia_ForearmHand") };
        if (result.Any(s => !s)) throw new InvalidOperationException("Both alpha-separated arm segments must import correctly.");
        return result;
    }

    static Rect AlphaBounds(Color32[] pixels, int width, int height, int fromX, int toX)
    {
        int minX = toX, maxX = fromX, minY = height, maxY = -1;
        for (int y = 0; y < height; y++) for (int x = fromX; x < toX; x++)
            if (pixels[y * width + x].a > 12)
            { minX = Mathf.Min(minX,x); maxX = Mathf.Max(maxX,x); minY = Mathf.Min(minY,y); maxY = Mathf.Max(maxY,y); }
        if (maxY < 0) throw new InvalidOperationException("Generated arm segment contains no actual alpha pixels.");
        int pad = 3;
        minX = Mathf.Max(fromX,minX-pad); maxX = Mathf.Min(toX-1,maxX+pad);
        minY = Mathf.Max(0,minY-pad); maxY = Mathf.Min(height-1,maxY+pad);
        return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
    }

    static Transform Child(Transform parent, string name)
    {
        var node = parent.Find(name);
        if (node) return node;
        var created = new GameObject(name); Undo.RegisterCreatedObjectUndo(created, "Ręka do układania bukietu");
        created.transform.SetParent(parent,false); return created.transform;
    }

    static void SetArt(Transform node, Sprite sprite, float scale, SpriteRenderer source, int order)
    {
        Undo.RecordObject(node,"Dopasuj nową część ręki Basi");
        node.localPosition = Vector3.zero; node.localRotation = Quaternion.identity; node.localScale = Vector3.one * scale;
        var renderer = node.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = Undo.AddComponent<SpriteRenderer>(node.gameObject);
        Undo.RecordObject(renderer,"Rysunek ręki Basi");
        renderer.sprite = sprite; renderer.sharedMaterial = source.sharedMaterial; renderer.color = source.color;
        renderer.sortingLayerName = source.sortingLayerName; renderer.sortingOrder = order; renderer.enabled = false;
        EditorUtility.SetDirty(renderer); EditorUtility.SetDirty(node);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/'); string parent = path.Substring(0,slash);
        EnsureFolder(parent); AssetDatabase.CreateFolder(parent,path.Substring(slash+1));
    }

    static AnimationClip CloneBaseline(AnimationClip source, string name)
    {
        string path = Folder + "/" + name + ".anim";
        var target = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!target) { target = UnityEngine.Object.Instantiate(source); AssetDatabase.CreateAsset(target,path); }
        else EditorUtility.CopySerialized(source,target);
        target.name = name; EditorUtility.SetDirty(target); return target;
    }

    static void SetArmVisibility(AnimationClip clip, bool active, float duration,GameObject animationRoot)
    {
        float value = active ? 1 : 0;
        BoolCurve(clip,NewArm + "/art",new[] {0f,duration},new[] {value,value},animationRoot);
        BoolCurve(clip,Forearm + "/art",new[] {0f,duration},new[] {value,value},animationRoot);
        BoolCurve(clip,OriginalArm,new[] {0f,duration},new[] {1-value,1-value},animationRoot);
        foreach(string path in new[]{OriginalArm,NewArm+"/art",Forearm+"/art"}) AlphaCurve(clip,path,new[]{0f,duration},new[]{1f,1f});
        Curve(clip,NewArm,"localEulerAnglesRaw.z",new[] {0f,duration},new[] {0f,0f});
        Curve(clip,Forearm,"localEulerAnglesRaw.z",new[] {0f,duration},new[] {115f,115f});
        EditorUtility.SetDirty(clip);
    }

    static Vector2 RestAngles(Transform root,Transform arm,Transform forearm,Transform finger)
    {
        var art=root.Find(OriginalArm).GetComponent<SpriteRenderer>(); var sprite=art.sprite;
        // The original outer palm point, solved without changing either arm length.
        var point=new Vector3((113-sprite.pivot.x)/sprite.pixelsPerUnit,(sprite.rect.height-94-sprite.pivot.y)/sprite.pixelsPerUnit,0);
        Vector2 target=arm.parent.InverseTransformPoint(art.transform.TransformPoint(point))-arm.localPosition;
        Vector2 upper=forearm.localPosition, lower=finger.localPosition;
        float a=upper.magnitude,b=lower.magnitude,d=target.magnitude;
        float offset=Mathf.Acos(Mathf.Clamp((a*a+d*d-b*b)/(2*a*Mathf.Max(.001f,d)),-1,1))*Mathf.Rad2Deg;
        float direction=Mathf.Atan2(target.y,target.x)*Mathf.Rad2Deg, original=Mathf.Atan2(upper.y,upper.x)*Mathf.Rad2Deg;
        float one=Mathf.DeltaAngle(original,direction-offset),two=Mathf.DeltaAngle(original,direction+offset);
        float shoulder=Mathf.Abs(one)<Mathf.Abs(two)?one:two;
        Vector2 remainder=target-(Vector2)(Quaternion.Euler(0,0,shoulder)*(Vector3)upper);
        float elbow=Mathf.DeltaAngle(Mathf.Atan2(lower.y,lower.x)*Mathf.Rad2Deg,Mathf.Atan2(remainder.y,remainder.x)*Mathf.Rad2Deg)-shoulder;
        return new Vector2(shoulder,elbow);
    }

    static AnimationClip BuildActivity(GameObject animationRoot,Vector2 rest)
    {
        string path = Folder + "/Basia_ArrangeBouquet.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) { clip = new AnimationClip { name = "Basia_ArrangeBouquet", frameRate = 60 }; AssetDatabase.CreateAsset(clip,path); }
        foreach (var binding in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip,binding,null);
        const float end = 5.8f;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false; settings.startTime = 0; settings.stopTime = end;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        var times = new[] {0f,.28f,.52f,.90f,1.35f,1.70f,2.15f,2.65f,3.10f,3.55f,4.10f,4.48f,4.72f,5.15f,end};
        Curve(clip,NewArm,"localEulerAnglesRaw.z",times,new[] {0f,0f,0f,-18f,-48f,-49f,-46f,-49f,-47f,-48f,-18f,rest.x,rest.x,0f,0f});
        // Elbow rotates independently; the hand traces three small adjustments
        // across the work surface instead of rotating a straight cutout as a wave.
        Curve(clip,Forearm,"localEulerAnglesRaw.z",times,new[] {115f,115f,115f,95f,53f,53f,38f,55f,43f,53f,95f,rest.y,rest.y,115f,115f});
        Curve(clip,Rig,"localEulerAnglesRaw.z",times,new[] {0f,.15f,.25f,.4f,.65f,.65f,.7f,.65f,.6f,.4f,.2f,0f,0f,0f,0f});
        Curve(clip,Rig,"localScale.y",times,new[] {1f,1.003f,1.003f,1f,1f,1f,1f,1f,1f,1.003f,1.003f,1f,1f,1.002f,1f});
        Curve(clip,Rig + "/head","localEulerAnglesRaw.z",times,new[] {0f,1.1f,2.5f,3.2f,3.2f,2.6f,2.8f,2.4f,2.7f,1.5f,1.4f,.3f,-.8f,-1.4f,0f});
        Curve(clip,Rig + "/right-arm","localEulerAnglesRaw.z",new[] {0f,end},new[] {0f,0f});
        Curve(clip,Rig + "/left-arm","localEulerAnglesRaw.z",new[] {0f,end},new[] {0f,0f});
        var switchTimes = new[] {0f,.51f,.52f,4.55f,4.56f,4.74f,4.75f,end};
        BoolCurve(clip,NewArm + "/art",switchTimes,new[] {0f,0f,1f,1f,1f,1f,0f,0f},animationRoot);
        BoolCurve(clip,Forearm + "/art",switchTimes,new[] {0f,0f,1f,1f,1f,1f,0f,0f},animationRoot);
        BoolCurve(clip,OriginalArm,switchTimes,new[] {1f,1f,0f,0f,1f,1f,1f,1f},animationRoot);
        var fadeTimes=new[]{0f,4.56f,4.74f,end};
        AlphaCurve(clip,NewArm+"/art",fadeTimes,new[]{1f,1f,0f,0f});
        AlphaCurve(clip,Forearm+"/art",fadeTimes,new[]{1f,1f,0f,0f});
        AlphaCurve(clip,OriginalArm,new[]{0f,.51f,.52f,4.56f,4.74f,end},new[]{1f,1f,0f,0f,1f,1f});
        EditorUtility.SetDirty(clip); return clip;
    }

    static AnimatorController BuildController(AnimationClip idle, AnimationClip greeting, AnimationClip arrange)
    {
        string path = Folder + "/BasiaActivities.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.parameters = new[] {
            new AnimatorControllerParameter {name="Greet",type=AnimatorControllerParameterType.Trigger},
            new AnimatorControllerParameter {name="ArrangeBouquet",type=AnimatorControllerParameterType.Trigger}
        };
        var machine = controller.layers[0].stateMachine;
        foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        foreach (var transition in machine.entryTransitions) machine.RemoveEntryTransition(transition);
        foreach (var state in machine.states.ToArray()) machine.RemoveState(state.state);
        var a = machine.AddState("Idle"); a.motion = idle; a.writeDefaultValues = false;
        var b = machine.AddState("Greeting"); b.motion = greeting; b.writeDefaultValues = false;
        var c = machine.AddState("ArrangeBouquet"); c.motion = arrange; c.writeDefaultValues = false;
        machine.defaultState = a;
        var greet = machine.AddAnyStateTransition(b); greet.hasExitTime = false; greet.duration = .11f;
        greet.canTransitionToSelf = false; greet.AddCondition(AnimatorConditionMode.If,0,"Greet");
        var returnFromGreeting = b.AddTransition(a); returnFromGreeting.hasExitTime = true; returnFromGreeting.exitTime = .96f; returnFromGreeting.duration = .18f;
        var work = a.AddTransition(c); work.hasExitTime = false; work.duration = .14f; work.AddCondition(AnimatorConditionMode.If,0,"ArrangeBouquet");
        var returnFromWork = c.AddTransition(a); returnFromWork.hasExitTime = true; returnFromWork.exitTime = .97f; returnFromWork.duration = .22f;
        EditorUtility.SetDirty(a); EditorUtility.SetDirty(b); EditorUtility.SetDirty(c);
        EditorUtility.SetDirty(machine); EditorUtility.SetDirty(controller); return controller;
    }

    static void AlphaCurve(AnimationClip clip,string path,float[] times,float[] values)
    {
        var keys=new Keyframe[times.Length]; for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(times[i],values[i],0,0);
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(SpriteRenderer),"m_Color.a"),new AnimationCurve(keys));
    }

    static void BoolCurve(AnimationClip clip, string path, float[] times, float[] values,GameObject animationRoot)
    {
        var keys = new Keyframe[times.Length];
        for (int i=0;i<keys.Length;i++) keys[i] = new Keyframe(times[i],values[i],float.PositiveInfinity,float.PositiveInfinity);
        var target=animationRoot.transform.Find(path);
        if(!target) throw new InvalidOperationException("Missing renderer animation target: "+path);
        // Query Unity's actual renderer binding rather than guessing its inherited
        // component type. A synthetic DiscreteCurve<SpriteRenderer> produced
        // Editor curves but no effective runtime visibility in the first QA run.
        var candidates=AnimationUtility.GetAnimatableBindings(target.gameObject,animationRoot);
        var enabled=candidates.FirstOrDefault(b=>b.propertyName=="m_Enabled" && typeof(Renderer).IsAssignableFrom(b.type));
        if(enabled.type==null)
            throw new InvalidOperationException("Unity exposes no enabled renderer binding at "+path+"; bindings: "+
                string.Join(",",candidates.Select(b=>b.type.Name+"."+b.propertyName)));
        var binding=EditorCurveBinding.FloatCurve(enabled.path,enabled.type,enabled.propertyName);
        AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(keys));
    }

    static void ValidateNativeVisibility(GameObject root,AnimationClip idle,AnimationClip greeting,AnimationClip arrange)
    {
        var transforms=root.GetComponentsInChildren<Transform>(true);
        var positions=transforms.Select(t=>t.localPosition).ToArray();
        var rotations=transforms.Select(t=>t.localRotation).ToArray();
        var scales=transforms.Select(t=>t.localScale).ToArray();
        var renderers=root.GetComponentsInChildren<SpriteRenderer>(true);
        var flags=renderers.Select(r=>r.enabled).ToArray();
        var colours=renderers.Select(r=>r.color).ToArray();
        var original=root.transform.Find(OriginalArm).GetComponent<SpriteRenderer>();
        var upper=root.transform.Find(NewArm+"/art").GetComponent<SpriteRenderer>();
        var forearm=root.transform.Find(Forearm+"/art").GetComponent<SpriteRenderer>();
        try
        {
            arrange.SampleAnimation(root,5.8f*.24f);
            if(original.enabled || !upper.enabled || !forearm.enabled)
                throw new InvalidOperationException("Native clip sample at .24 does not switch real renderer visibility: original="+original.enabled+",upper="+upper.enabled+",forearm="+forearm.enabled);
            foreach(var clip in new[]{idle,greeting})
            {
                clip.SampleAnimation(root,.35f);
                if(!original.enabled || upper.enabled || forearm.enabled)
                    throw new InvalidOperationException("Native idle/greeting does not restore real renderer visibility: "+clip.name);
            }
        }
        finally
        {
            for(int i=0;i<transforms.Length;i++) { transforms[i].localPosition=positions[i]; transforms[i].localRotation=rotations[i]; transforms[i].localScale=scales[i]; }
            for(int i=0;i<renderers.Length;i++) { renderers[i].enabled=flags[i]; renderers[i].color=colours[i]; }
        }
    }

    static void Curve(AnimationClip clip, string path, string property, float[] times, float[] values)
    {
        var keys = new Keyframe[times.Length];
        for (int i=0;i<keys.Length;i++) keys[i] = new Keyframe(times[i],values[i],0,0);
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),new AnimationCurve(keys));
    }
}
