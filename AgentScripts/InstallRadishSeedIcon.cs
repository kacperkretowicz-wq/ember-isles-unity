using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class InstallRadishSeedIcon
{
    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Install in Edit Mode.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity")throw new InvalidOperationException("Wrong scene.");
        const string path="Assets/Art/UnityAiCandidates/RadishSeedPacketPilot.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(!importer)throw new InvalidOperationException("Reviewed Unity AI packet missing.");
        importer.maxTextureSize=256;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite)throw new InvalidOperationException("Sprite import missing.");
        var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var layout=garden.GetComponent<GardenDrawerTouchLayout>();
        var entry=garden.speciesCatalog.Find("radish");Undo.RecordObject(garden.speciesCatalog,"Saszetka rzodkiewki");entry.seedPacket=sprite;EditorUtility.SetDirty(garden.speciesCatalog);
        var cards=new[]{layout.shop.cards[Array.IndexOf(layout.shop.speciesIds,"radish")],layout.workshop.plantCards[Array.IndexOf(layout.workshop.plantSpeciesIds,"radish")]};
        foreach(var card in cards){var icon=card.GetComponentsInChildren<Image>(true).Single(i=>i.name=="Oryginalna saszetka");Undo.RecordObject(icon,"Saszetka rzodkiewki");icon.sprite=sprite;icon.enabled=true;icon.preserveAspect=true;EditorUtility.SetDirty(icon);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Reviewed source-style radish seed packet installed in catalog, planting and shop; max256 texture. Crop phase sprites, flower objects and gameplay untouched.";
    }
}
