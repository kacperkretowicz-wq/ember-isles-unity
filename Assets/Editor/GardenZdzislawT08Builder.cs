using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// New assets only. Never saves the scene or overwrites the accepted source clips.
public static class GardenZdzislawT08Builder
{
    const string Folder="Assets/Resources/Zdzislaw";
    public static string Build()
    {
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var observer=UnityEngine.Object.FindAnyObjectByType<GardenZdzislawObservation>();
        if(!observer || observer.gameObject.scene.isDirty)throw new InvalidOperationException("Clean authored observer required");
        if (!observer.transform.Find("Visuals/SourceResidentCutout")) throw new InvalidOperationException("T08 requires the authored Visuals rig; scene untouched");
        const string prefix="Visuals/";
        {
            const string suffix="_Visuals";
            string path=Folder+"/Zdzislaw_T08"+suffix+".controller";
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(path))throw new InvalidOperationException("Already built: preserve existing assets");
            var controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Greet",AnimatorControllerParameterType.Trigger);
            controller.AddParameter("ObserveButterfly",AnimatorControllerParameterType.Trigger);
            controller.AddParameter("NoteObservation",AnimatorControllerParameterType.Trigger);
            controller.AddParameter("ButterflySide",AnimatorControllerParameterType.Float);
            controller.AddParameter("GazeSide",AnimatorControllerParameterType.Float);
            var machine=controller.layers[0].stateMachine;
            string upper=prefix+"SourceResidentCutout/UpperBody";
            var idle=Clip("Idle",18.8f,true);Pose(idle,0,0,0,0);
            var greet=Clip("Greeting",2.65f,false);Pose(greet,0,0,0,0);
            Curve(greet,upper+"/right-arm","localEulerAnglesRaw.z",Keys(0,0,.4f,-8,1.9f,-8,2.65f,0));
            var left=Observe(-1);var right=Observe(1);
            var note=Clip("Note",1.8f,false);Pose(note,0,0,0,0);
            Curve(note,upper+"/left-arm","localEulerAnglesRaw.z",Keys(0,0,.2f,0,.45f,9,1.45f,9,1.8f,0));
            Curve(note,upper+"/right-arm","localEulerAnglesRaw.z",Keys(0,0,.2f,0,.45f,-35,.65f,-37,.85f,-35,1.05f,-37,1.25f,-35,1.45f,-35,1.8f,0));
            Curve(note,upper,"localEulerAnglesRaw.z",Keys(0,0,.45f,-1,1.45f,-1,1.8f,0));
            var idleState=State("Idle",idle);machine.defaultState=idleState;
            var observe=State("ObserveButterfly",Tree("Direction",left,right,"ButterflySide"));
            var noting=State("NoteObservation",note);var greeting=State("Greeting",greet);
            Trigger(idleState,observe,"ObserveButterfly",.16f);Trigger(idleState,noting,"NoteObservation",.1f);
            Trigger(observe,noting,"NoteObservation",.2f);
            var any=machine.AddAnyStateTransition(greeting);any.hasExitTime=false;any.duration=.18f;any.canTransitionToSelf=false;any.AddCondition(AnimatorConditionMode.If,0,"Greet");
            Exit(observe,idleState,.97f,.22f);Exit(noting,idleState,1,.01f);Exit(greeting,idleState,.97f,.18f);
            // Gaze is a separate Animator layer and owns only the head rotation.
            var gazeMachine=new AnimatorStateMachine{name="Gaze"};AssetDatabase.AddObjectToAsset(gazeMachine,controller);
            var gazeL=Clip("GazeLeft",1,true);var gazeR=Clip("GazeRight",1,true);
            Curve(gazeL,upper+"/head","localEulerAnglesRaw.z",AnimationCurve.Constant(0,1,4));
            Curve(gazeR,upper+"/head","localEulerAnglesRaw.z",AnimationCurve.Constant(0,1,-4));
            var gazeState=gazeMachine.AddState("Gaze");gazeState.motion=Tree("GazeDirection",gazeL,gazeR,"GazeSide");gazeMachine.defaultState=gazeState;
            controller.AddLayer(new AnimatorControllerLayer{name="Gaze",stateMachine=gazeMachine,defaultWeight=1,blendingMode=AnimatorLayerBlendingMode.Override});
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            AnimationClip Clip(string name,float length,bool loop){var c=new AnimationClip{name="Zdzislaw_T08_"+name+suffix,frameRate=60};var settings=AnimationUtility.GetAnimationClipSettings(c);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(c,settings);AssetDatabase.CreateAsset(c,Folder+"/"+c.name+".anim");return c;}
            void Curve(AnimationClip c,string p,string property,AnimationCurve curve)=>AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve(p,typeof(Transform),property),curve);
            void Pose(AnimationClip c,float torso,float scale,float l,float r){float length=c.name.Contains("Idle")?18.8f:c.name.Contains("Greeting")?2.65f:c.name.Contains("Note")?1.8f:4.6f;Curve(c,upper,"localEulerAnglesRaw.z",AnimationCurve.Constant(0,length,torso));Curve(c,upper,"localScale.y",AnimationCurve.Constant(0,length,1));Curve(c,upper+"/left-arm","localEulerAnglesRaw.z",AnimationCurve.Constant(0,length,l));Curve(c,upper+"/right-arm","localEulerAnglesRaw.z",AnimationCurve.Constant(0,length,r));}
            AnimationClip Observe(int side){var c=Clip(side<0?"ObserveLeft":"ObserveRight",4.6f,false);Pose(c,0,0,0,0);Curve(c,upper,"localEulerAnglesRaw.z",Keys(0,0,.84f,-side*.8f,3.5f,-side*.8f,4.6f,0));return c;}
            BlendTree Tree(string name,AnimationClip a,AnimationClip b,string parameter){var tree=new BlendTree{name=name,blendType=BlendTreeType.Simple1D,blendParameter=parameter,useAutomaticThresholds=false};tree.AddChild(a,-1);tree.AddChild(b,1);AssetDatabase.AddObjectToAsset(tree,controller);return tree;}
            AnimatorState State(string name,Motion motion){var s=machine.AddState(name);s.motion=motion;s.writeDefaultValues=false;return s;}
        }
        AssetDatabase.SaveAssets();return "T08 single Visuals controller and clips built; scene untouched";
    }
    static AnimationCurve Keys(params float[] values){var keys=new Keyframe[values.Length/2];for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(values[i*2],values[i*2+1]);return new AnimationCurve(keys);}
    static void Trigger(AnimatorState from,AnimatorState to,string trigger,float duration){var t=from.AddTransition(to);t.hasExitTime=false;t.duration=duration;t.hasFixedDuration=true;t.AddCondition(AnimatorConditionMode.If,0,trigger);}
    static void Exit(AnimatorState from,AnimatorState to,float time,float duration){var t=from.AddTransition(to);t.hasExitTime=true;t.exitTime=time;t.duration=duration;t.hasFixedDuration=true;}
}
