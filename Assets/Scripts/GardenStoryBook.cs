using System;
using UnityEngine;

[Serializable]
public sealed class GardenStoryTask
{
    public string kind, text, icon;
    public int count;
    public bool stateCheck;
}

[Serializable]
public sealed class GardenStoryTaskKind
{
    public string id, icon;
    public bool stateCheck;
}

[Serializable]
public sealed class GardenStoryReward
{
    public int coins, wisdom, dew;
    public string text;
}

[Serializable]
public sealed class GardenStoryChapter
{
    public string id, title, teller, letter;
    public GardenStoryTask[] tasks;
    public GardenStoryReward reward;
}

[Serializable]
public sealed class GardenStorySource
{
    public string sourcePath, sourceCommit, sourceSha256;
    public GardenStoryChapter[] chapters;
    public GardenStoryTaskKind[] taskKinds;
}

/// <summary>Original story content, separated from scene objects and runtime save.</summary>
[CreateAssetMenu(menuName = "Mój Ogródek/Opowieść źródłowa", fileName = "GardenStoryBook")]
public sealed class GardenStoryBook : ScriptableObject
{
    public string sourcePath, sourceCommit, sourceSha256;
    public GardenStoryChapter[] chapters;
    public GardenStoryTaskKind[] taskKinds;
}
