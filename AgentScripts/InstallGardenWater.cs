using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallGardenWater
{
    public static string Apply()
    {
        var garden=Object.FindAnyObjectByType<NativeGarden>();
        var root=new GameObject("Kontakt wody z ziemią");var effect=root.AddComponent<GardenWaterSplash>();
        var circle=new GameObject("Krąg na ziemi");circle.transform.SetParent(root.transform,false);
        effect.ring=circle.AddComponent<LineRenderer>();effect.ring.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GardenSelection.mat");effect.ring.positionCount=16;effect.ring.loop=true;effect.ring.useWorldSpace=false;effect.ring.widthMultiplier=.018f;
        effect.droplets=new SpriteRenderer[2];for(int i=0;i<2;i++){var o=new GameObject("Odprysk "+i);o.transform.SetParent(root.transform,false);effect.droplets[i]=o.AddComponent<SpriteRenderer>();effect.droplets[i].sprite=garden.dropSprite;}
        root.SetActive(false);var saved=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Imported/WaterImpact.prefab");Object.DestroyImmediate(root);
        var system=garden.GetComponent<GardenWaterImpact>();if(!system)system=garden.gameObject.AddComponent<GardenWaterImpact>();system.prefab=saved.GetComponent<GardenWaterSplash>();
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "WaterImpact prefab and pool saved";
    }
}
