using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Refreshes rule data only. Existing flower art, seed packets and catalog ordering are retained.</summary>
public static class GardenCatalogCareMigration
{
    [MenuItem("Mój Ogródek/Odśwież źródłowe reguły pielęgnacji")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Refresh care rules in Edit Mode.");
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/GardenRulesSource.json");
        var catalog = AssetDatabase.LoadAssetAtPath<GardenSpeciesCatalog>("Assets/Data/GardenSpeciesCatalog.asset");
        if (!text || !catalog || catalog.entries == null) throw new InvalidOperationException("Source rules or the existing flower catalog are missing.");
        var source = JsonUtility.FromJson<GardenRuleSource>(text.text);
        var rules = new Dictionary<string, PlantRule>(StringComparer.Ordinal);
        foreach (var rule in source.rules ?? Array.Empty<PlantRule>()) rules.Add(rule.id, rule);
        foreach (var entry in catalog.entries)
            if (entry?.rule == null || !rules.TryGetValue(entry.rule.id, out var rule) || rule.tolerance <= 0 || string.IsNullOrEmpty(rule.rarity))
                throw new InvalidOperationException("Incomplete source care rule in the existing catalog.");
        Undo.RecordObject(catalog, "Odśwież reguły pielęgnacji");
        foreach (var entry in catalog.entries) entry.rule = rules[entry.rule.id];
        catalog.sourceCommit = source.sourceCommit; catalog.sourceSha256 = source.sourceSha256;
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Debug.Log("GARDEN_CARE_CATALOG_UPDATED " + catalog.entries.Length + " existing species; sprites and seed packets retained.");
    }
}
