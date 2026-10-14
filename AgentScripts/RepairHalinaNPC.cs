using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

// Run through Unity's editor pipeline. Halina is a neighbour, never a care-tool operator.
public static class RepairHalinaNPC
{
    const string Folder = "Assets/Animations/Imported/";

    public static string Apply()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("RepairHalinaNPC.Apply requires Edit mode.");
        var garden = UnityEngine.Object.FindAnyObjectByType<NativeGarden>();
        if (!garden || !garden.halina) throw new InvalidOperationException("Open the original sprite garden scene first.");
        foreach (string part in new[] { "torso", "head", "right-arm", "left-arm", "left-leg", "right-leg", "eyelids/art" })
            if (!garden.halina.Find(part)) throw new InvalidOperationException("Missing Halina cutout pivot: " + part);

        Directory.CreateDirectory(Folder);
        var idle = Clip("Halina_NPC_Idle", 4.4f, true);
        var greeting = Clip("Halina_NPC_Greeting", 1.8f, false);
        // Every animated channel is present in both clips, so a greeting leaves no stale pose.
        Curve(idle, "torso", "localScale.y", new[] { 0f, 2.2f, 4.4f }, new[] { 1f, 1.006f, 1f });
        Curve(idle, "torso", "localEulerAnglesRaw.z", new[] { 0f, 2.2f, 4.4f }, new[] { -.25f, .25f, -.25f });
        Curve(idle, "head", "localEulerAnglesRaw.z", new[] { 0f, 1.4f, 3f, 4.4f }, new[] { -.6f, .6f, -.2f, -.6f });
        Curve(idle, "right-arm", "localEulerAnglesRaw.z", new[] { 0f, 2.2f, 4.4f }, new[] { 0f, .7f, 0f });
        Curve(idle, "left-arm", "localEulerAnglesRaw.z", new[] { 0f, 2.2f, 4.4f }, new[] { 0f, -.5f, 0f });
        Curve(idle, "left-leg", "localEulerAnglesRaw.z", new[] { 0f, 4.4f }, new[] { 0f, 0f });
        Curve(idle, "right-leg", "localEulerAnglesRaw.z", new[] { 0f, 4.4f }, new[] { 0f, 0f });
        Blink(idle, new[] { 0f, 3.24f, 3.37f, 4.4f }, new[] { 0f, 1f, 0f, 0f });

        // Anticipation, two greeting beats, and a deliberate settle back to the idle pose.
        Curve(greeting, "torso", "localScale.y", new[] { 0f, .25f, .72f, 1.35f, 1.8f }, new[] { 1f, .995f, 1.007f, 1f, 1f });
        Curve(greeting, "torso", "localEulerAnglesRaw.z", new[] { 0f, .25f, .7f, 1.3f, 1.8f }, new[] { -.25f, 1f, -1.2f, -.5f, -.25f });
        Curve(greeting, "head", "localEulerAnglesRaw.z", new[] { 0f, .22f, .62f, 1.15f, 1.8f }, new[] { -.6f, -2.8f, 1.5f, -.8f, -.6f });
        Curve(greeting, "right-arm", "localEulerAnglesRaw.z", new[] { 0f, .24f, .52f, .76f, 1f, 1.35f, 1.8f }, new[] { 0f, -12f, -38f, -23f, -36f, -14f, 0f });
        Curve(greeting, "left-arm", "localEulerAnglesRaw.z", new[] { 0f, .35f, 1.15f, 1.8f }, new[] { 0f, 3f, 1.5f, 0f });
        Curve(greeting, "left-leg", "localEulerAnglesRaw.z", new[] { 0f, 1.8f }, new[] { 0f, 0f });
        Curve(greeting, "right-leg", "localEulerAnglesRaw.z", new[] { 0f, 1.8f }, new[] { 0f, 0f });
        Blink(greeting, new[] { 0f, .18f, .29f, 1.8f }, new[] { 0f, 1f, 0f, 0f });
        EditorUtility.SetDirty(idle); EditorUtility.SetDirty(greeting);

        var path = Folder + "HalinaNPC.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.parameters = new[] { new AnimatorControllerParameter { name = "Greet", type = AnimatorControllerParameterType.Trigger } };
        var machine = controller.layers[0].stateMachine;
        foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        foreach (var transition in machine.entryTransitions) machine.RemoveEntryTransition(transition);
        foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);
        var idleState = machine.AddState("Idle"); idleState.motion = idle; idleState.writeDefaultValues = false;
        var greetingState = machine.AddState("Greeting"); greetingState.motion = greeting; greetingState.writeDefaultValues = false;
        machine.defaultState = idleState;
        var enter = idleState.AddTransition(greetingState);
        enter.hasExitTime = false; enter.duration = .12f; enter.AddCondition(AnimatorConditionMode.If, 0, "Greet");
        var leave = greetingState.AddTransition(idleState);
        leave.hasExitTime = true; leave.exitTime = .98f; leave.duration = .16f;
        EditorUtility.SetDirty(idleState); EditorUtility.SetDirty(greetingState);
        EditorUtility.SetDirty(machine); EditorUtility.SetDirty(controller);

        var animator = garden.halina.GetComponent<Animator>();
        if (!animator) animator = garden.halina.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        garden.halinaAnimator = animator;
        var obsoleteCan = garden.halina.Find("right-arm/Konewka · nowy rekwizyt");
        if (obsoleteCan) UnityEngine.Object.DestroyImmediate(obsoleteCan.gameObject);
        garden.wateringCan = null; garden.wateringSpout = null;
        EditorUtility.SetDirty(animator); EditorUtility.SetDirty(garden);

        AssetDatabase.SaveAssets();
        AssertClip(idle, "torso"); AssertClip(greeting, "right-arm");
        var prefab = "Assets/Prefabs/Imported/Halina.prefab";
        PrefabUtility.SaveAsPrefabAsset(garden.halina.gameObject, prefab);
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);
        EditorSceneManager.SaveScene(garden.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "Halina NPC: saved Idle + Greeting Animator, " + AnimationUtility.GetCurveBindings(idle).Length + "/" + AnimationUtility.GetCurveBindings(greeting).Length + " native curve bindings; watering prop removed. Existing cutout pivots preserved.";
    }

    static AnimationClip Clip(string name, float duration, bool loop)
    {
        var path = Folder + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) { clip = new AnimationClip { name = name, frameRate = 60 }; AssetDatabase.CreateAsset(clip, path); }
        foreach (var binding in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip, binding, null);
        clip.frameRate = 60;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop; settings.startTime = 0; settings.stopTime = duration;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }
    static void Curve(AnimationClip clip, string path, string property, float[] time, float[] value)
    {
        var keys = new Keyframe[time.Length];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(time[i], value[i], 0, 0);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), new AnimationCurve(keys));
    }
    static void Blink(AnimationClip clip, float[] time, float[] value)
    {
        var keys = new Keyframe[time.Length];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(time[i], value[i], float.PositiveInfinity, float.PositiveInfinity);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("eyelids/art", typeof(GameObject), "m_IsActive"), new AnimationCurve(keys));
    }
    static void AssertClip(AnimationClip clip, string requiredPart)
    {
        var bindings = AnimationUtility.GetCurveBindings(clip);
        if (bindings.Length < 8 || !bindings.Any(binding => binding.path == requiredPart))
            throw new InvalidOperationException("Animation clip has missing saved curves: " + clip.name);
        foreach (var binding in bindings)
        {
            var curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null || curve.length < 2)
                throw new InvalidOperationException("Invalid saved animation curve: " + clip.name + "/" + binding.path);
        }
    }
}
