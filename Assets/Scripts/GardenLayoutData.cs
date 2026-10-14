using System;
using UnityEngine;

[Serializable]
public sealed class GardenPlotSlot
{
    public int index, c, r;
    public bool grid;
    public float x, z;
}

[Serializable]
public sealed class GardenLayoutSource
{
    public string sourcePath, sourceCommit, sourceSha256;
    public int plotStart, plotMax, plotStep;
    public GardenPlotSlot[] slots;
}

/// <summary>Source positions in the original garden ground plane, before sprite projection.</summary>
[CreateAssetMenu(menuName = "Mój Ogródek/Układ rabatek źródłowych", fileName = "GardenLayoutData")]
public sealed class GardenLayoutData : ScriptableObject
{
    public string sourcePath, sourceCommit, sourceSha256;
    public int plotStart = 6, plotMax = 24, plotStep = 2;
    public GardenPlotSlot[] slots;

    public bool IsValid
    {
        get
        {
            if (plotStart != 6 || plotMax != 24 || plotStep != 2 || slots == null || slots.Length != 40) return false;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.index != i || float.IsNaN(slot.x) || float.IsInfinity(slot.x) || float.IsNaN(slot.z) || float.IsInfinity(slot.z)) return false;
            }
            return true;
        }
    }
}
