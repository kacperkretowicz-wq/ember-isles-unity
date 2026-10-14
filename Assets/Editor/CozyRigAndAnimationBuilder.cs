using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CozyRigAndAnimationBuilder
{
    const string Folder="Assets/Animations/CozyDirector";
    [MenuItem("Ogrodek AI/3. Zbuduj Rig Postaci, Stacje Warstwowe i Animacje Cats&Soup")]
    public static void Menu()
    {
        Debug.Log(Apply());
        if(UnityEngine.Object.FindAnyObjectByType<CozyPlayerRoutine>()){
            Debug.Log(CozyLayeredRigBuilder.Apply());
            Debug.Log(CozyWorkInstaller.Apply());
        }
        Debug.Log(CozyStationLayerBuilder.Apply());
    }
    public static string Apply()
    {
        var garden=SceneAutoFixer.Garden();var world=garden.GetComponent<CozyWorldLayout>()?.world??garden.halina.parent;
        EnsureFolder("Assets/Animations", "CozyDirector");
        Material shadow=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CozyBlobShadow.mat");
        if(!shadow){shadow=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(shadow,"Assets/Materials/CozyBlobShadow.mat");}
        var actors=world.GetComponentsInChildren<Animator>(true).Where(a=>a.GetComponent<GardenResidentActivity>()||a.transform==garden.halina||a.name=="Pan Zdzisław").Select(a=>a.transform).Concat(new[]{garden.visitor}).Concat(world.GetComponentsInChildren<CozyPlayerRoutine>(true).Select(p=>p.transform)).Distinct().ToArray();
        int built=0;
        foreach(var root in actors){if(!root)continue;
            var motion=root.GetComponent<CozyProceduralAnimator>();if(motion){Undo.RecordObject(motion,"Creature idle motion");motion.idleHop=root==garden.visitor;GroundShadow(root,motion.blobShadow.GetComponent<GardenContactShadow>());EditorUtility.SetDirty(motion);continue;}
            var oldChildren=root.Cast<Transform>().ToArray();
            var visuals=new GameObject("Visuals").transform;Undo.RegisterCreatedObjectUndo(visuals.gameObject,"Cozy Visuals");visuals.SetParent(root,false);
            foreach(var child in oldChildren){if(child.GetComponent<Collider2D>()&&child.GetComponent<SpriteRenderer>()==null)continue;Undo.SetTransformParent(child,visuals,"Cozy bone hierarchy");}
            var joints=root.GetComponent<Animator>();if(joints&&joints.runtimeAnimatorController)Retarget(root,joints);
            motion=Undo.AddComponent<CozyProceduralAnimator>(root.gameObject);motion.visuals=visuals;motion.joints=joints;
            var group=root.GetComponent<SortingGroup>();if(!group)group=Undo.AddComponent<SortingGroup>(root.gameObject);
            var depth=root.GetComponent<GardenResidentDepth>();if(!depth)depth=Undo.AddComponent<GardenResidentDepth>(root.gameObject);
            var shadowObject=new GameObject("BlobShadow",typeof(MeshFilter),typeof(MeshRenderer));Undo.RegisterCreatedObjectUndo(shadowObject,"Cozy contact shadow");shadowObject.transform.SetParent(root,false);
            var contact=Undo.AddComponent<GardenContactShadow>(shadowObject);contact.groundTarget=root;contact.sharedMaterial=shadow;contact.tint=new Color(.18f,.28f,.16f,.20f);contact.sortingOrder=-10;
            bool rabbit=root==garden.visitor;contact.size=rabbit?new Vector2(.32f,.085f):new Vector2(.58f,.14f);
            motion.hopHeight=rabbit?.045f:.075f;motion.idleHop=rabbit;motion.blobShadow=shadowObject.transform;
            GroundShadow(root,contact);
            foreach(var legacy in root.GetComponents<CozyResident>()){Undo.RecordObject(legacy,"Cozy motion ownership");legacy.enabled=false;}
            // Clothing slots are real transform sockets; sprite layers will be admitted
            // from the explicit reference-based art jobs, never guessed replacement art.
            foreach(string slot in new[]{"Outfit","Hair","Hat","ToolSocket"})if(!visuals.Find(slot)){var obj=new GameObject(slot);Undo.RegisterCreatedObjectUndo(obj,"Cozy wardrobe socket");obj.transform.SetParent(visuals,false);}
            EditorUtility.SetDirty(motion);EditorUtility.SetDirty(contact);built++;
        }
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);AssetDatabase.SaveAssets();
        return "Built "+built+" real actor Visuals/BlobShadow rigs; native joint clips retargeted to copies, movement-driven Hop/Waddle/Squash, idle breathing. Chibi artwork, skin weights and additional station work clips remain in the full goal.";
    }
    static void Retarget(Transform root,Animator animator)
    {
        string safe=root.name.Replace(" ","_").Replace("·","_");string path=Folder+"/"+safe+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!controller){if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),path))throw new InvalidOperationException("Controller copy failed.");controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);}
        foreach(var layer in controller.layers)RetargetStates(layer.stateMachine,safe);
        Undo.RecordObject(animator,"Cozy copied Animator");animator.runtimeAnimatorController=controller;EditorUtility.SetDirty(animator);
    }
    static void RetargetStates(AnimatorStateMachine machine,string prefix)
    {
        foreach(var entry in machine.states){var state=entry.state;if(!(state.motion is AnimationClip original))continue;
            string path=Folder+"/"+prefix+"_"+original.name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=UnityEngine.Object.Instantiate(original);clip.name=prefix+"_"+original.name;
                var floats=AnimationUtility.GetCurveBindings(clip).Select(b=>new{binding=b,curve=AnimationUtility.GetEditorCurve(clip,b)}).ToArray();
                foreach(var value in floats)AnimationUtility.SetEditorCurve(clip,value.binding,null);
                foreach(var value in floats){var binding=value.binding;binding.path="Visuals"+(binding.path.Length>0?"/"+binding.path:"");AnimationUtility.SetEditorCurve(clip,binding,value.curve);}
                var objects=AnimationUtility.GetObjectReferenceCurveBindings(clip).Select(b=>new{binding=b,keys=AnimationUtility.GetObjectReferenceCurve(clip,b)}).ToArray();
                foreach(var value in objects)AnimationUtility.SetObjectReferenceCurve(clip,value.binding,null);
                foreach(var value in objects){var binding=value.binding;binding.path="Visuals"+(binding.path.Length>0?"/"+binding.path:"");AnimationUtility.SetObjectReferenceCurve(clip,binding,value.keys);}
                AssetDatabase.CreateAsset(clip,path);
            }
            Undo.RecordObject(state,"Retarget Cozy clip");state.motion=clip;EditorUtility.SetDirty(state);
        }
        foreach(var child in machine.stateMachines)RetargetStates(child.stateMachine,prefix);
    }
    static void EnsureFolder(string parent,string child){if(!AssetDatabase.IsValidFolder(parent+"/"+child))AssetDatabase.CreateFolder(parent,child);}
    static void GroundShadow(Transform root,GardenContactShadow contact)
    {
        bool creature=root.name.StartsWith("Królik");var scale=root.lossyScale;Undo.RecordObject(contact,"World-sized contact shadow");contact.size=new Vector2((creature?.32f:.58f)/Mathf.Max(.001f,Mathf.Abs(scale.x)),(creature?.085f:.14f)/Mathf.Max(.001f,Mathf.Abs(scale.y)));
        float foot=float.PositiveInfinity;
        foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.enabled&&s.sprite)){
            string path=AssetDatabase.GetAssetPath(sr.sprite);if(!System.IO.File.Exists(path))continue;
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);try{
                if(!image.LoadImage(System.IO.File.ReadAllBytes(path)))continue;var pixels=image.GetPixels32();var rect=sr.sprite.rect;int yMin=Mathf.Max(0,(int)rect.yMin),yMax=Mathf.Min(image.height,(int)rect.yMax);
                for(int y=yMin;y<yMax;y++){bool found=false;for(int x=(int)rect.xMin;x<(int)rect.xMax;x++)if(pixels[y*image.width+x].a>32){var point=sr.transform.TransformPoint(new Vector3((x-rect.xMin-sr.sprite.pivot.x)/sr.sprite.pixelsPerUnit,(y-rect.yMin-sr.sprite.pivot.y)/sr.sprite.pixelsPerUnit,0));foot=Mathf.Min(foot,point.y);found=true;}if(found)break;}
            }finally{UnityEngine.Object.DestroyImmediate(image);}
        }
        if(float.IsInfinity(foot))return;Undo.RecordObject(contact,"Opaque foot contact");contact.offset=new Vector2(0,foot-root.position.y);EditorUtility.SetDirty(contact);
        var depth=root.GetComponent<GardenResidentDepth>();if(depth){Undo.RecordObject(depth,"Opaque foot depth");depth.footOffset=contact.offset.y;EditorUtility.SetDirty(depth);}
    }
}
