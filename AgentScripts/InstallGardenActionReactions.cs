using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class InstallGardenActionReactions
{
    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Install in Edit Mode.");
        var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity")throw new InvalidOperationException("Wrong scene.");
        var garden=UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include).Single(g=>g.gameObject.scene==scene);
        var feedback=garden.GetComponent<GardenActionReactions>();if(!feedback)feedback=Undo.AddComponent<GardenActionReactions>(garden.gameObject);Undo.RecordObject(feedback,"Reakcje udanych czynności w ogrodzie");
        var ids=new[]{"rose","daisy","sunflower","lavender","pansy","tulip"};
        var icons=ids.Select(id=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/original-product-"+id+".png")).ToArray();
        if(icons.Any(s=>!s))throw new InvalidOperationException("Source produce icon missing.");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/GardenActionMotes.shader");
        if(!shader)throw new InvalidOperationException("Action shader missing.");
        const string materialPath="Assets/Materials/GardenActionMotes.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material){material=new Material(shader){name="Garden Action Motes"};AssetDatabase.CreateAsset(material,materialPath);}
        else {material.shader=shader;EditorUtility.SetDirty(material);}
        feedback.Configure(garden,ids,icons,material);EditorUtility.SetDirty(feedback);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Native pooled action rings, particles and source-icon labels installed. Six reaction slots; gameplay success events own triggering; flower objects untouched.";
    }
}
