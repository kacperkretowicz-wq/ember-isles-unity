using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CozyReferencePlayerInstaller
{
    public static string Apply()
    {
        var garden=SceneAutoFixer.Garden();var world=garden.GetComponent<CozyWorldLayout>().world;
        var importer=AssetImporter.GetAtPath(CozyAiAssetPipeline.ExactPlayerAsset) as TextureImporter;if(!importer)throw new InvalidOperationException("Reviewed exact reference sprite missing.");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CozyAiAssetPipeline.ExactPlayerAsset);if(!sprite)throw new InvalidOperationException("Sprite was not imported.");
        var root=world.Find("Dziewczynka · referencja Garderoby");
        if(!root){root=new GameObject("Dziewczynka · referencja Garderoby").transform;Undo.RegisterCreatedObjectUndo(root.gameObject,"Exact reference character");root.SetParent(world,false);root.position=new Vector3(0,-1.55f,0);
            var body=new GameObject("Body").transform;Undo.RegisterCreatedObjectUndo(body.gameObject,"Reference master body");body.SetParent(root,false);var sr=Undo.AddComponent<SpriteRenderer>(body.gameObject);sr.sprite=sprite;sr.spriteSortPoint=SpriteSortPoint.Pivot;
            var agent=Undo.AddComponent<CozyPlayerRoutine>(root.gameObject);agent.garden=garden;EditorUtility.SetDirty(agent);
        }
        Undo.RecordObject(root,"Reference character world height");root.localScale*=1.45f/SceneAutoFixer.BoundsOf(root).size.y;
        CozyRigAndAnimationBuilder.Apply();
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);AssetDatabase.SaveAssets();
        return "Exact wardrobe girl installed at measured1.45 world units with Visuals, grounded shadow and real garden navigation. Source-color pixels preserved. Separate garment/bone layers and work poses remain required.";
    }
}
