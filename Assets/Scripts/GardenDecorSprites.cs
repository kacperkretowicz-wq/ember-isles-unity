using System;
using UnityEngine;

/// <summary>
/// Sprite'y katalogu „Urządź” (GardenDecor.Catalog → oryginały z Assets/ImportedEmber/Inbox/Props). Leży w Resources, żeby widok ozdób
/// działał w buildzie bez podpinania w scenie. Zgodność id → ścieżka sprawdza CoreDecorUnityTests.
/// </summary>
[CreateAssetMenu(menuName = "Mój Ogródek/Sprite'y Urządź", fileName = "GardenDecorSprites")]
public sealed class GardenDecorSprites : ScriptableObject
{
    [Serializable] public sealed class Entry { public string id; public Sprite sprite; }
    public const string ResourcePath = "GardenDecorSprites";
    public Entry[] entries = Array.Empty<Entry>();

    public Sprite Find(string id)
    {
        foreach (var entry in entries ?? Array.Empty<Entry>()) if (entry != null && entry.id == id && entry.sprite) return entry.sprite;
        return null;
    }

    public static GardenDecorSprites Load() => Resources.Load<GardenDecorSprites>(ResourcePath);
}
