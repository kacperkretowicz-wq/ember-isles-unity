using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class InstallZdzislawObservation
{
    const string Folder="Assets/Animations/ZdzislawActivities";
    const string Upper="SourceResidentCutout/UpperBody";

    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install Zdzisław observation in Edit Mode.");
        var scene=SceneManager.GetActiveScene();
        if(scene.path != "Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Open the existing sprite garden.");
        var garden=UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include).SingleOrDefault(g=>g.gameObject.scene==scene);
        var butterfly=UnityEngine.Object.FindObjectsByType<GardenButterfly>(FindObjectsInactive.Include).SingleOrDefault(b=>b.gameObject.scene==scene);
        if(!garden || !garden.halina || !garden.gardenCamera || !butterfly || butterfly.parts==null ||
            !butterfly.parts.Any(p=>p && p.sprite)) throw new InvalidOperationException("Existing garden and real rendered butterfly are required; nothing was substituted.");
        var original=garden.halina.parent.GetComponentsInChildren<SpriteRenderer>(true)
            .SingleOrDefault(sr=>AssetDatabase.GetAssetPath(sr.sprite)=="Assets/ImportedEmber/a5-zdzislaw-whole.png");
        if(!original) throw new InvalidOperationException("Original Zdzisław source root is missing.");
        var root=original.transform; var animator=root.GetComponent<Animator>();
        var rig=root.Find("SourceResidentCutout"); var head=root.Find(Upper+"/head");
        if(!animator || !rig || !head || !root.Find(Upper+"/left-arm") || !root.Find(Upper+"/right-arm"))
            throw new InvalidOperationException("Existing source resident rig is required.");
        string existing=AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
        if(existing!="Assets/Animations/MainResidents/zdzislaw.controller" && existing!=Folder+"/ZdzislawObservation.controller")
            throw new InvalidOperationException("Zdzisław has an unknown controller; inspect its custom behavior before replacement.");
        var sourceIdle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/MainResidents/zdzislaw_Idle.anim");
        var sourceGreeting=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/MainResidents/zdzislaw_Greeting.anim");
        if(!sourceIdle || !sourceGreeting) throw new InvalidOperationException("Source idle/greeting clips are missing.");
        Vector3 position=root.localPosition, scale=root.localScale; Quaternion rotation=root.localRotation;
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Animations","ZdzislawActivities");
        var idle=Clone(sourceIdle,"Zdzislaw_ObservationIdle");
        var greeting=Clone(sourceGreeting,"Zdzislaw_ObservationGreeting");
        var left=ObserveClip("Zdzislaw_ObserveButterfly_Left",-1);
        var right=ObserveClip("Zdzislaw_ObserveButterfly_Right",1);
        var controller=Controller(idle,greeting,left,right);
        Undo.RecordObject(animator,"Obserwacja prawdziwego motyla przez Zdzisława");
        animator.runtimeAnimatorController=controller; animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var observation=root.GetComponent<GardenZdzislawObservation>();
        if(!observation) observation=Undo.AddComponent<GardenZdzislawObservation>(root.gameObject);
        Undo.RecordObject(observation,"Podłącz istniejącego motyla do mieszkańca");
        observation.animator=animator; observation.butterfly=butterfly; observation.observationCamera=garden.gardenCamera;
        observation.visualRig=rig; observation.gazeOrigin=head; observation.watchRadius=6.25f;
        observation.repeatDelay=36; observation.firstReactionDelay=.95f;
        foreach(var clip in new[]{idle,greeting,left,right})
            if(AnimationUtility.GetCurveBindings(clip).Any(binding=>binding.path=="" || binding.path.Contains("leg")))
                throw new InvalidOperationException("Observation unexpectedly animates resident root or feet.");
        if(root.localPosition!=position || root.localRotation!=rotation || root.localScale!=scale)
            throw new InvalidOperationException("Zdzisław's station unexpectedly moved.");
        EditorUtility.SetDirty(animator); EditorUtility.SetDirty(observation);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save source resident observation references.");
        AssetDatabase.SaveAssets();
        return "Zdzisław: 4.6s native directional ObserveButterfly BlendTree and AnyState Greet interrupt, separate cloned controller/clips. " +
            "Hooks actual " + butterfly.name + "; visible sprite, camera viewport, 6.25-unit radius; first opportunity0.95s, repeat36s. " +
            "Original station " + root.position + ", source head/hands/outfit/feet preserved; no new raster, cultivation/rewards/save logic. " +
            "Review small source arm gesture and neck seams in live frames; gaze is a head inclination, not new eye-direction art.";
    }

    static AnimationClip Clone(AnimationClip source,string name)
    {
        string path=Folder+"/"+name+".anim"; var target=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(!target){target=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(target,path);}
        else EditorUtility.CopySerialized(source,target);
        target.name=name; EditorUtility.SetDirty(target); return target;
    }

    static AnimationClip ObserveClip(string name,float side)
    {
        string path=Folder+"/"+name+".anim"; var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(!clip){clip=new AnimationClip{name=name,frameRate=60};AssetDatabase.CreateAsset(clip,path);}
        foreach(var binding in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip,binding,null);
        var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=false; settings.startTime=0; settings.stopTime=4.6f;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        var times=new[]{0f,.38f,.84f,1.25f,1.75f,2.20f,2.65f,3.05f,3.65f,4.05f,4.6f};
        Curve(clip,Upper+"/head","localEulerAnglesRaw.z",times,new[]{0f,-.8f*side,-2.4f*side,-2.4f*side,-2.9f*side,-2.1f*side,-1.7f*side,-2.3f*side,-1.1f*side,.35f*side,0f});
        Curve(clip,Upper,"localEulerAnglesRaw.z",times,new[]{0f,0f,-.15f*side,-.22f*side,-.35f*side,-.2f*side,-.1f*side,-.1f*side,0f,0f,0f});
        Curve(clip,Upper,"localScale.y",times,new[]{1f,1.001f,1.002f,1f,1f,1f,1.001f,1.002f,1f,1f,1f});
        bool right=side>0;
        Curve(clip,Upper+"/right-arm","localEulerAnglesRaw.z",times,right?new[]{0f,0f,.3f,.8f,2.8f,1.6f,.3f,.1f,0f,0f,0f}:new[]{0f,0f,.2f,.3f,.5f,.3f,0f,0f,0f,0f,0f});
        Curve(clip,Upper+"/left-arm","localEulerAnglesRaw.z",times,!right?new[]{0f,0f,-.3f,-.8f,-2.2f,-1.5f,-.3f,-.1f,0f,0f,0f}:new[]{0f,0f,-.2f,-.3f,-.5f,-.3f,0f,0f,0f,0f,0f});
        EditorUtility.SetDirty(clip); return clip;
    }

    static AnimatorController Controller(AnimationClip idle,AnimationClip greeting,AnimationClip left,AnimationClip right)
    {
        string path=Folder+"/ZdzislawObservation.controller"; var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!controller) controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.parameters=new[]{
            new AnimatorControllerParameter{name="Greet",type=AnimatorControllerParameterType.Trigger},
            new AnimatorControllerParameter{name="ObserveButterfly",type=AnimatorControllerParameterType.Trigger},
            new AnimatorControllerParameter{name="ButterflySide",type=AnimatorControllerParameterType.Float,defaultFloat=1}
        };
        var machine=controller.layers[0].stateMachine;
        foreach(var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        foreach(var transition in machine.entryTransitions) machine.RemoveEntryTransition(transition);
        foreach(var state in machine.states.ToArray()) machine.RemoveState(state.state);
        var a=machine.AddState("Idle"); a.motion=idle; a.writeDefaultValues=false;
        var b=machine.AddState("Greeting"); b.motion=greeting; b.writeDefaultValues=false;
        var c=machine.AddState("ObserveButterfly"); c.writeDefaultValues=false;
        // Reuse the one owned BlendTree on repeated installation; source motions
        // and the original MainResidents controller are never modified.
        var tree=AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>().FirstOrDefault(t=>t.name=="Zdzislaw_ButterflyDirection");
        if(!tree){tree=new BlendTree{name="Zdzislaw_ButterflyDirection"};AssetDatabase.AddObjectToAsset(tree,controller);}
        tree.blendType=BlendTreeType.Simple1D; tree.blendParameter="ButterflySide"; tree.useAutomaticThresholds=false;
        tree.children=new[]{new ChildMotion{motion=left,threshold=-1,timeScale=1},new ChildMotion{motion=right,threshold=1,timeScale=1}};
        c.motion=tree; machine.defaultState=a;
        var greet=machine.AddAnyStateTransition(b); greet.hasExitTime=false; greet.duration=.11f; greet.canTransitionToSelf=false;
        greet.AddCondition(AnimatorConditionMode.If,0,"Greet");
        var greetReturn=b.AddTransition(a); greetReturn.hasExitTime=true; greetReturn.exitTime=.96f; greetReturn.duration=.18f;
        var observe=a.AddTransition(c); observe.hasExitTime=false; observe.duration=.16f; observe.AddCondition(AnimatorConditionMode.If,0,"ObserveButterfly");
        var done=c.AddTransition(a); done.hasExitTime=true; done.exitTime=.97f; done.duration=.22f;
        EditorUtility.SetDirty(tree); EditorUtility.SetDirty(a); EditorUtility.SetDirty(b); EditorUtility.SetDirty(c);
        EditorUtility.SetDirty(machine); EditorUtility.SetDirty(controller); return controller;
    }

    static void Curve(AnimationClip clip,string path,string property,float[] times,float[] values)
    {
        var keys=new Keyframe[times.Length]; for(int i=0;i<keys.Length;i++) keys[i]=new Keyframe(times[i],values[i],0,0);
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),new AnimationCurve(keys));
    }
}
