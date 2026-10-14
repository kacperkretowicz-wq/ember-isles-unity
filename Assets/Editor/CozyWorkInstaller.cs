using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CozyWorkInstaller
{
    public static string Apply()
    {
        var garden=SceneAutoFixer.Garden();var actor=UnityEngine.Object.FindAnyObjectByType<CozyPlayerRoutine>();var rig=actor.GetComponent<CozyLayeredCharacter>();if(!rig)throw new InvalidOperationException("Build the articulated reference rig first.");
        var work=actor.GetComponent<CozyPlayerWork>();if(!work)work=Undo.AddComponent<CozyPlayerWork>(actor.gameObject);Undo.RecordObject(work,"Player work presentation");work.garden=garden;work.routine=actor;work.character=rig;work.drop=garden.dropSprite;
        if(!rig.tool||!rig.tool.sprite)throw new InvalidOperationException("Watering tool must have an imported sprite before wiring gameplay.");
        Undo.RecordObject(rig.tool.transform,"Reference tool size");rig.tool.transform.localScale=Vector3.one*(.32f/(rig.tool.sprite.bounds.size.y*Mathf.Abs(rig.toolSocket.lossyScale.y)));EditorUtility.SetDirty(rig.tool.transform);
        Undo.RecordObject(garden,"Use reference player watering");garden.cozyPlayerWork=work;EditorUtility.SetDirty(garden);EditorUtility.SetDirty(work);EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);
        return "Actual WaterSelected now delegates travel/preparation/pour/return to the reference rig and commits care only after successful presentation.";
    }
}
