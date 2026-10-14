using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallGardenFeedback
{
    public static string Apply()
    {
        var garden=Object.FindAnyObjectByType<NativeGarden>();
        if(!garden.coinsLabel.GetComponent<GardenCounterPulse>())garden.coinsLabel.gameObject.AddComponent<GardenCounterPulse>();
        var selection=garden.GetComponent<GardenSelection>();if(!selection)selection=garden.gameObject.AddComponent<GardenSelection>();
        const string path="Assets/Materials/GardenSelection.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,path);}
        LineRenderer Line(string name,float width){var child=new GameObject(name);child.transform.SetParent(garden.transform,false);var line=child.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=true;line.positionCount=4;line.loop=true;line.widthMultiplier=width;line.numCornerVertices=4;line.numCapVertices=4;return line;}
        if(!selection.ink)selection.ink=Line("Zaznaczenie rabatki · kontur",.065f);
        if(!selection.outline)selection.outline=Line("Zaznaczenie rabatki · kremowa linia",.032f);
        int buttons=0;foreach(var button in garden.hud.GetComponentsInChildren<Button>(true)){if(!button.GetComponent<GardenButtonPress>())button.gameObject.AddComponent<GardenButtonPress>();buttons++;}
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return buttons+" buttons, persistent garden selection";
    }
}

