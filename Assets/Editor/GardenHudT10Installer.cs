using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
public static class GardenHudT10Installer
{
    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required");
        var g=SceneAutoFixer.Garden();
        ProtectedGarden.ValidateBaseline(g);
        var before=ProtectedGarden.Snapshot(g).ToString();
        Directory.CreateDirectory("Library/T10/Backup");
        if(!File.Exists("Library/T10/Backup/MojOgrodekSprite.unity"))File.Copy(g.gameObject.scene.path,"Library/T10/Backup/MojOgrodekSprite.unity");
        Undo.RecordObjects(g.hud.GetComponentsInChildren<RectTransform>(true),"T10 compact HUD");
        Undo.RecordObjects(g.hud.GetComponentsInChildren<Text>(true),"T10 readable captions");
        var focus=g.GetComponent<GardenHudFocus>();
        if(!focus||g.tabs.Length!=4)throw new InvalidOperationException("Existing focus and four entrances required");
        g.actionLabel.fontSize=16;g.bedLabel.fontSize=20;g.bedLabel.resizeTextForBestFit=false;
        foreach(var button in new[]{g.waterButton,g.harvestButton})button.GetComponentInChildren<Text>(true).fontSize=22;
        focus.LayoutNow();
        focus.taskVisibility.alpha=0;focus.taskVisibility.interactable=false;focus.taskVisibility.blocksRaycasts=false;
        // Keep existing navigation labels and callbacks: tab mapping is gameplay-owned.
        foreach(var b in g.tabs){var t=b.GetComponentInChildren<Text>(true);if(t){Undo.RecordObject(t,"T10 caption");t.resizeTextForBestFit=false;t.fontSize=18;t.rectTransform.anchoredPosition=new Vector2(0,-16);}}
        if(g.dewLabel){var parent=g.dewLabel.transform.parent;var label=parent.Find("Rosa · podpis");if(!label){var o=new GameObject("Rosa · podpis",typeof(RectTransform),typeof(Text));Undo.RegisterCreatedObjectUndo(o,"T10 Rosa caption");o.transform.SetParent(parent,false);label=o.transform;}var text=label.GetComponent<Text>();text.font=g.dewLabel.font;text.fontSize=12;text.verticalOverflow=VerticalWrapMode.Overflow;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.text="Rosa";text.color=g.dewLabel.color;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;text.rectTransform.anchoredPosition=new Vector2(16,16);text.rectTransform.sizeDelta=new Vector2(60,22);g.dewLabel.fontSize=20;g.dewLabel.verticalOverflow=VerticalWrapMode.Overflow;g.dewLabel.horizontalOverflow=HorizontalWrapMode.Overflow;g.dewLabel.rectTransform.anchoredPosition=new Vector2(18,-7);g.dewLabel.rectTransform.sizeDelta=new Vector2(44,36);}
        var c=g.gardenCamera.GetComponent<GardenCameraGesture>();Undo.RecordObject(c,"T10 camera bounds");
        var bounds=SceneAutoFixer.BoundsOf(g.beds[0].root);
        foreach(var t in ProtectedGarden.Roots(g))bounds.Encapsulate(SceneAutoFixer.BoundsOf(t));
        foreach(var r in g.halina.parent.GetComponentsInChildren<SpriteRenderer>(true))if(r.sprite&&AssetDatabase.GetAssetPath(r.sprite).Contains("house-"))bounds.Encapsulate(r.bounds);
        c.frameMin=bounds.min;c.frameMax=bounds.max;c.frameGarden=true;
        if(ProtectedGarden.Snapshot(g).ToString()!=before)throw new InvalidOperationException("Protected garden changed");
        foreach(var r in g.hud.GetComponentsInChildren<RectTransform>(true))EditorUtility.SetDirty(r);
        EditorUtility.SetDirty(c);EditorUtility.SetDirty(focus);
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveScene(g.gameObject.scene);
        Directory.CreateDirectory("Docs/Evidence/T10");File.WriteAllText("Docs/Evidence/T10/protected-before.json",before);File.WriteAllText("Docs/Evidence/T10/protected-after.json",ProtectedGarden.Snapshot(g).ToString());
        return "T10 installed: existing four entrances, hidden central Chronicle, Rosa caption, camera bounds including roof; protected snapshot equal";
    }
}