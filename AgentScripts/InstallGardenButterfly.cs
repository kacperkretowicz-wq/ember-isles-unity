using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class InstallGardenButterfly
{
 public static string Apply(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);string path="Assets/ImportedEmber/golden-butterfly.png";
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=1536;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
  var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
  var capability=provider.GetDataProvider<ISpriteFrameEditCapability>();if(capability==null||!capability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite)||!capability.GetEditCapability().HasCapability(EEditCapability.EditPivot))throw new Exception("Required sprite capabilities missing");
  SpriteRect Part(string name,Rect rect,Vector2 pivot)=>new SpriteRect{name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=GUID.Generate()};
  var rectangles=new[]{Part("butterfly-full",new Rect(0,0,1536,1024),new Vector2(.5f,.5f)),Part("butterfly-left",new Rect(0,0,690,1024),new Vector2(1,.5f)),Part("butterfly-body",new Rect(690,0,156,1024),new Vector2(.5f,.5f)),Part("butterfly-right",new Rect(846,0,690,1024),new Vector2(0,.5f))};
  provider.SetSpriteRects(rectangles);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rectangles.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
  var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
  var library=AssetDatabase.LoadAssetAtPath<EmberSpriteLibrary>("Assets/ImportedEmber/EmberLibrary.asset");if(library){var records=library.entries.ToList();records.RemoveAll(r=>r.id=="generated-butterfly");records.Add(new ImportedSpriteRecord{id="generated-butterfly",source="Built-in ImageGen: hand-painted butterfly",sprite=sprites["butterfly-full"]});library.entries=records.ToArray();EditorUtility.SetDirty(library);}
  string folder="Assets/Animations/Imported/";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(folder+"Butterfly.controller");
  if(!controller){controller=AnimatorController.CreateAnimatorControllerAtPath(folder+"Butterfly.controller");controller.AddParameter("Flying",AnimatorControllerParameterType.Bool);
   AnimationClip Clip(string name,float duration,float closed){var clip=new AnimationClip{name=name,frameRate=60};var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);foreach(string part in new[]{"left-wing","right-wing"})clip.SetCurve(part,typeof(Transform),"localScale.x",AnimationCurve.EaseInOut(0,closed,duration*.5f,1));foreach(string part in new[]{"left-wing","right-wing"}){var curve=new AnimationCurve(new Keyframe(0,closed),new Keyframe(duration*.5f,1),new Keyframe(duration,closed));clip.SetCurve(part,typeof(Transform),"localScale.x",curve);}AssetDatabase.CreateAsset(clip,folder+name+".anim");return clip;}
   var flight=Clip("Butterfly_Flight",.22f,.25f);var hover=Clip("Butterfly_Hover",1.2f,.72f);var machine=controller.layers[0].stateMachine;var f=machine.AddState("Flight");f.motion=flight;var h=machine.AddState("Hover");h.motion=hover;machine.defaultState=f;var fh=f.AddTransition(h);fh.hasExitTime=false;fh.duration=.15f;fh.AddCondition(AnimatorConditionMode.IfNot,0,"Flying");var hf=h.AddTransition(f);hf.hasExitTime=false;hf.duration=.15f;hf.AddCondition(AnimatorConditionMode.If,0,"Flying");}
  var root=new GameObject("Motyl · malowana wycinanka");var behavior=root.AddComponent<GardenButterfly>();behavior.animator=root.AddComponent<Animator>();behavior.animator.runtimeAnimatorController=controller;
  SpriteRenderer Wing(string name,string sprite,Vector3 pos,int order){var child=new GameObject(name);child.transform.SetParent(root.transform,false);child.transform.localPosition=pos;var render=child.AddComponent<SpriteRenderer>();render.sprite=sprites[sprite];render.sortingOrder=order;return render;}
  var left=Wing("left-wing","butterfly-left",new Vector3(-78f/1536,0,0),10010);var right=Wing("right-wing","butterfly-right",new Vector3(78f/1536,0,0),10010);var body=Wing("body","butterfly-body",Vector3.zero,10011);behavior.parts=new[]{left,right,body};
  var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Imported/Butterfly.prefab");UnityEngine.Object.DestroyImmediate(root);
  var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);instance.transform.SetParent(garden.transform,false);instance.transform.position=garden.beds[0].root.position+Vector3.up*1.4f;instance.GetComponent<GardenButterfly>().garden=garden;
  EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Butterfly imported, rigged and saved with Flight/Hover Animator";
 }
}
