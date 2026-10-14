using System;
using UnityEngine;

[Serializable] public sealed class GardenSpeciesVisual
{
    public PlantRule rule;
    public Sprite[] phases;
    public Sprite seedPacket;
}
[Serializable] public sealed class GardenRuleSource {public string sourceCommit,sourceSha256;public PlantRule[] rules;}
[CreateAssetMenu(menuName="Mój Ogródek/Gatunki źródłowe")]
public sealed class GardenSpeciesCatalog : ScriptableObject
{
    public string sourceCommit,sourceSha256;
    public GardenSpeciesVisual[] entries;
    public GardenSpeciesVisual Find(string species){if(entries!=null)foreach(var entry in entries)if(entry?.rule?.id==species)return entry;return null;}
}
[Serializable] public sealed class GardenStock {public string species;public int inventory,seeds;public GardenCropLot[] lots;public bool lotsInitialized;}
