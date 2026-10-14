using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class ImportGardenLayout
{
    public static string Import()
    {
        const string sourcePath = "Assets/Data/LayoutSource.json";
        const string targetPath = "Assets/Data/GardenLayoutData.asset";
        var source = JsonUtility.FromJson<GardenLayoutSource>(File.ReadAllText(sourcePath));
        if (source == null || source.plotStart != 6 || source.plotMax != 24 || source.plotStep != 2 || source.slots?.Length != 40)
            throw new Exception("Expected the original six initial beds, limit 24, step two and 40 source positions.");
        for (int i = 0; i < source.slots.Length; i++)
        {
            var slot = source.slots[i];
            if (slot == null || slot.index != i || float.IsNaN(slot.x) || float.IsInfinity(slot.x) || float.IsNaN(slot.z) || float.IsInfinity(slot.z))
                throw new Exception("Invalid source slot " + i);
            for (int j = 0; j < i; j++)
                if (Mathf.Abs(source.slots[j].x - slot.x) < .0001f && Mathf.Abs(source.slots[j].z - slot.z) < .0001f)
                    throw new Exception("Duplicate source slot " + i);
        }
        // These slots immediately surround the accepted six; no existing bed is repositioned.
        if (Mathf.Abs(source.slots[6].x + 6.75f) > .0001f || Mathf.Abs(source.slots[6].z + 3.2f) > .0001f ||
            Mathf.Abs(source.slots[7].x - 4.05f) > .0001f || Mathf.Abs(source.slots[7].z + 3.2f) > .0001f)
            throw new Exception("First expansion positions differ from the original source.");
        var layout = AssetDatabase.LoadAssetAtPath<GardenLayoutData>(targetPath);
        if (!layout)
        {
            layout = ScriptableObject.CreateInstance<GardenLayoutData>();
            AssetDatabase.CreateAsset(layout, targetPath);
        }
        else Undo.RecordObject(layout, "Import original garden plot layout");
        layout.sourcePath = source.sourcePath;
        layout.sourceCommit = source.sourceCommit;
        layout.sourceSha256 = source.sourceSha256;
        layout.plotStart = source.plotStart;
        layout.plotMax = source.plotMax;
        layout.plotStep = source.plotStep;
        layout.slots = source.slots;
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        return "Imported 40 original plot positions. Initial 6, first parcel 24, pairs of 2. Next pair (-6.75,-3.2), (4.05,-3.2).";
    }

    public static string Apply() => Import();
}
