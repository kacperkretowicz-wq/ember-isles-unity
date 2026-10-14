using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CozyVFXAndBubbleFactory
{
    const string Folder="Assets/Prefabs/CozyVFX";
    static ParticleSystem Particle(string name,Sprite sprite)
    {
        string materialPath=CozyVfxReferenceCutter.Folder+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,materialPath);}material.mainTexture=sprite.texture;EditorUtility.SetDirty(material);
        var obj=new GameObject(name);var ps=obj.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.maxParticles=48;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=1.5f;main.startSize=.14f;main.startSpeed=0;
        var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
        var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.mode=ParticleSystemAnimationMode.Sprites;sheet.AddSprite(sprite);
        var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.55f),new GradientAlphaKey(0,1)});fade.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=obj.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=20000;
        var saved=PrefabUtility.SaveAsPrefabAsset(obj,Folder+"/"+name+".prefab");UnityEngine.Object.DestroyImmediate(obj);return saved.GetComponent<ParticleSystem>();
    }
    static GameObject Bubble(Sprite sprite)
    {
        var obj=new GameObject("WorldBubbleUI",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.GraphicRaycaster),typeof(WorldBubbleUI));var root=obj.GetComponent<RectTransform>();root.sizeDelta=new Vector2(100,110);
        var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.overrideSorting=true;canvas.sortingOrder=20000;canvas.enabled=false;
        var visual=new GameObject("Reference bubble",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));visual.transform.SetParent(root,false);var rect=visual.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var image=visual.GetComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.preserveAspect=true;var button=visual.GetComponent<UnityEngine.UI.Button>();button.targetGraphic=image;button.transition=UnityEngine.UI.Selectable.Transition.None;
        var bubble=obj.GetComponent<WorldBubbleUI>();bubble.canvas=canvas;bubble.visual=rect;bubble.icon=image;bubble.button=button;
        var saved=PrefabUtility.SaveAsPrefabAsset(obj,Folder+"/WorldBubbleUI.prefab");UnityEngine.Object.DestroyImmediate(obj);return saved;
    }
    [MenuItem("Ogrodek AI/4. Wygeneruj Particle Systems i Bąbelki Interakcji")]
    public static void Menu()=>Debug.Log(Apply());
    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");var garden=SceneAutoFixer.Garden();Directory.CreateDirectory(Folder);
        if(!AssetDatabase.LoadAssetAtPath<Sprite>(CozyVfxReferenceCutter.Folder+"/HappyDrop.png"))CozyVfxReferenceCutter.Build();
        var drop=AssetDatabase.LoadAssetAtPath<Sprite>(CozyVfxReferenceCutter.Folder+"/HappyDrop.png");var heart=AssetDatabase.LoadAssetAtPath<Sprite>(CozyVfxReferenceCutter.Folder+"/Heart.png");var basket=AssetDatabase.LoadAssetAtPath<Sprite>(CozyVfxReferenceCutter.Folder+"/BasketBubble.png");
        Particle("VFX_Watering",drop);var hearts=Particle("VFX_WateringHearts",heart);var bubblePrefab=Bubble(basket);
        var controller=garden.GetComponent<CozyVfxController>();if(!controller)controller=Undo.AddComponent<CozyVfxController>(garden.gameObject);Undo.RecordObject(controller,"Reference hearts");controller.heartsPrefab=hearts;EditorUtility.SetDirty(controller);
        var work=garden.cozyPlayerWork;if(work){Undo.RecordObject(work,"Reference smiling drops");work.drop=drop;work.feedback=controller;EditorUtility.SetDirty(work);}
        var container=garden.transform.Find("Cozy World Bubbles");if(!container){container=new GameObject("Cozy World Bubbles").transform;Undo.RegisterCreatedObjectUndo(container.gameObject,"Reference bubbles");container.SetParent(garden.transform,false);}
        for(int i=0;i<garden.beds.Length;i++){var node=container.Find("Bed "+i);if(!node){var instance=(GameObject)PrefabUtility.InstantiatePrefab(bubblePrefab,container);Undo.RegisterCreatedObjectUndo(instance,"Reference action bubble");instance.name="Bed "+i;node=instance.transform;}
            var bubble=node.GetComponent<WorldBubbleUI>();Undo.RecordObject(bubble,"Bind native harvest action");bubble.garden=garden;bubble.bedIndex=i;bubble.canvas.worldCamera=garden.gardenCamera;EditorUtility.SetDirty(bubble);EditorUtility.SetDirty(bubble.canvas);}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);
        return "Exact-reference smiling drops/hearts ParticleSystem prefabs and native-harvest world bubbles installed. Dust, pond sparkle, leaves/pollen and dog/forest action bindings still remain.";
    }
}
