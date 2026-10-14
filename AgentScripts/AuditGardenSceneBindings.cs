using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEditor;

/// <summary>Read-only scene and content binding audit. It never runs Ensure, Refresh, or save.</summary>
public static class AuditGardenSceneBindings
{
    [Serializable]
    public sealed class Report
    {
        public string scene;
        public bool playing, passed;
        public int realBeds, savedPlants, species, stockEntries, brokenReferences;
        public string[] errors, warnings, manualGates;
    }

    public static string Audit()
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var scene = SceneManager.GetActiveScene();
        var report = new Report { scene = scene.path, playing = Application.isPlaying };
        var gardens = new List<NativeGarden>();
        foreach (var candidate in UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.gameObject.scene == scene) gardens.Add(candidate);
        if (gardens.Count != 1) errors.Add("Expected one NativeGarden in the active scene; found " + gardens.Count + ".");
        var garden = gardens.Count == 1 ? gardens[0] : null;
        void Required(UnityEngine.Object value, string field) { if (value == null) errors.Add("Missing: " + field); }
        if (garden != null)
        {
            Required(garden.halina, "NativeGarden.halina NPC");
            Required(garden.halinaAnimator, "NativeGarden.halinaAnimator");
            Required(garden.visitor, "NativeGarden.visitor");
            Required(garden.well, "NativeGarden.well");
            Required(garden.gardenCamera, "NativeGarden.gardenCamera");
            Required(garden.hud, "NativeGarden.hud");
            Required(garden.safeArea, "NativeGarden.safeArea");
            Required(garden.coinDestination, "NativeGarden.coinDestination");
            Required(garden.coinsLabel, "NativeGarden.coinsLabel");
            Required(garden.waterLabel, "NativeGarden.waterLabel");
            Required(garden.bedLabel, "NativeGarden.bedLabel");
            Required(garden.actionLabel, "NativeGarden.actionLabel");
            Required(garden.statusLabel, "NativeGarden.statusLabel");
            Required(garden.dialogue, "NativeGarden.dialogue");
            Required(garden.sheet, "NativeGarden.sheet");
            Required(garden.sheetPortrait, "NativeGarden.sheetPortrait");
            Required(garden.coinSprite, "NativeGarden.coinSprite");
            Required(garden.dropSprite, "NativeGarden.dropSprite");
            Required(garden.normalSoil, "NativeGarden.normalSoil");
            Required(garden.drySoil, "NativeGarden.drySoil");
            Required(garden.wetSoil, "NativeGarden.wetSoil");
            Required(garden.waterButton, "NativeGarden.waterButton");
            Required(garden.harvestButton, "NativeGarden.harvestButton");
            Required(garden.sellButton, "NativeGarden.sellButton");
            Required(garden.weatherButton, "NativeGarden.weatherButton");
            Required(garden.changeSpeciesButton, "NativeGarden.changeSpeciesButton");
            Required(garden.rain, "NativeGarden.rain");
            Required(garden.story, "NativeGarden.story");
            Required(garden.neighborOrders, "NativeGarden.neighborOrders");
            Required(garden.journal, "NativeGarden.journal");
            Required(garden.expansion, "NativeGarden.expansion");
            Required(garden.speciesCatalog, "NativeGarden.speciesCatalog");
            Required(garden.bouquetService, "NativeGarden.bouquetService");
            Required(garden.workshop, "NativeGarden.workshop");
            Required(garden.careEffects, "NativeGarden.careEffects");
            if (garden.tabs == null || garden.tabs.Length == 0) errors.Add("No main navigation tabs.");
            else for (int i = 0; i < garden.tabs.Length; i++) Required(garden.tabs[i], "NativeGarden.tabs[" + i + "]");

            report.realBeds = garden.beds?.Length ?? 0;
            report.savedPlants = garden.state?.plants?.Length ?? 0;
            if (report.realBeds < 6 || report.realBeds > 24 || (report.realBeds - 6) % 2 != 0) errors.Add("Real bed count is outside source expansion rules.");
            if (garden.state != null && report.savedPlants != report.realBeds) errors.Add("Plant save count differs from real bed objects.");
            var roots = new HashSet<Transform>();
            for (int i = 0; i < report.realBeds; i++)
            {
                var bed = garden.beds[i];
                if (bed == null) { errors.Add("Null bed " + i); continue; }
                Required(bed.root, "beds[" + i + "].root");
                Required(bed.soil, "beds[" + i + "].soil");
                if (bed.root != null && !roots.Add(bed.root)) errors.Add("Two beds share the same scene root at " + i);
                if (bed.rule == null || string.IsNullOrEmpty(bed.rule.id)) errors.Add("Missing rule for bed " + i);
                if (bed.phases == null || bed.phases.Length < 4) errors.Add("Incomplete growth phases for bed " + i);
                else for (int phase = 0; phase < 4; phase++) Required(bed.phases[phase], "beds[" + i + "].phases[" + phase + "]");
                if (bed.flowers == null || bed.flowers.Length == 0) errors.Add("No flower renderers for bed " + i);
                else for (int flower = 0; flower < bed.flowers.Length; flower++) Required(bed.flowers[flower], "beds[" + i + "].flowers[" + flower + "]");
                if (bed.root != null && bed.root.GetComponentInChildren<Collider2D>(true) == null) errors.Add("Bed " + i + " has no tap collider.");
                if (garden.state?.plants != null && i < garden.state.plants.Length)
                {
                    var plant = garden.state.plants[i];
                    if (plant == null) errors.Add("Null saved plant " + i);
                    else if (bed.rule != null && plant.species != bed.rule.id) errors.Add("Saved species and displayed rule disagree at bed " + i);
                }
            }

            var layout = garden.expansion != null ? garden.expansion.sourceSlots : null;
            Required(layout, "GardenExpansion.sourceSlots");
            if (garden.expansion != null && garden.expansion.garden != garden) errors.Add("Expansion points to a different garden.");
            if (layout != null)
            {
                if (!layout.IsValid) errors.Add("Original 40-slot layout asset is invalid.");
                else for (int i = 0; i < report.realBeds && i < layout.slots.Length; i++)
                    if (garden.beds[i]?.root != null && Vector3.Distance(garden.beds[i].root.position, GardenNavigation.World(new Vector2(layout.slots[i].x, layout.slots[i].z))) > .001f)
                        errors.Add("Bed " + i + " differs from its original source position.");
            }
            if (garden.bouquetService != null && garden.bouquetService.garden != garden) errors.Add("Bouquet service points to a different garden.");
            if (garden.story != null) { Required(garden.story.book, "GardenStory.book"); if (garden.story.garden != garden) errors.Add("Story points to a different garden."); }

            var catalog = garden.speciesCatalog;
            report.species = catalog?.entries?.Length ?? 0;
            if (report.species != 52) errors.Add("Expected 52 migrated source species; found " + report.species + ".");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int missingPackets = 0;
            foreach (var entry in catalog?.entries ?? Array.Empty<GardenSpeciesVisual>())
            {
                if (entry?.rule == null || string.IsNullOrEmpty(entry.rule.id)) { errors.Add("Invalid species catalog entry."); continue; }
                if (!ids.Add(entry.rule.id)) errors.Add("Duplicate catalog species " + entry.rule.id);
                if (entry.rule.growMinutes <= 0 || entry.rule.seedPrice < 0 || entry.rule.productPrice < 0 || entry.rule.yieldMin < 1 || entry.rule.yieldMax < entry.rule.yieldMin) errors.Add("Invalid economic rule " + entry.rule.id);
                if (entry.phases == null || entry.phases.Length < 4) errors.Add("Incomplete catalog growth phases: " + entry.rule.id);
                else for (int phase = 0; phase < 4; phase++) Required(entry.phases[phase], "Catalog " + entry.rule.id + " phase " + phase);
                if (entry.seedPacket == null) missingPackets++;
            }
            if (missingPackets > 0) warnings.Add(missingPackets + " species lack a dedicated seed-packet image; inspect catalog fallback icons.");
            report.stockEntries = garden.state?.stock?.Length ?? 0;
            var stockIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stock in garden.state?.stock ?? Array.Empty<GardenStock>())
            {
                if (stock == null || string.IsNullOrEmpty(stock.species)) { errors.Add("Null or unnamed global stock entry."); continue; }
                if (!stockIds.Add(stock.species)) errors.Add("Duplicate global stock species " + stock.species);
                if (stock.inventory < 0 || stock.seeds < 0) errors.Add("Negative global stock " + stock.species);
                if (!ids.Contains(stock.species)) warnings.Add("Saved stock has an unknown retained species " + stock.species);
            }
            if (Application.isPlaying && garden.state?.stock == null) errors.Add("Global stock was not initialized during Play Mode.");
            if (garden.careEffects != null)
            {
                var care = garden.careEffects;
                Required(care.rig, "GardenCareEffects.rig"); Required(care.spout, "GardenCareEffects.spout");
                Required(care.tool, "GardenCareEffects.tool"); Required(care.animator, "GardenCareEffects.animator");
                Required(care.stream, "GardenCareEffects.stream"); Required(care.impacts, "GardenCareEffects.impacts");
                if (care.animator != null) Required(care.animator.runtimeAnimatorController, "GardenCareEffects controller");
                if (care.garden != garden) errors.Add("Care effects point to a different garden.");
                if (garden.halina != null && care.rig != null && care.rig.IsChildOf(garden.halina)) errors.Add("Touch watering rig is incorrectly attached to Halina NPC.");
            }

            // Unity 6.6 uses EntityId; older Editors expose an integer instance ID. Reflection
            // keeps this standalone audit compatible without compiling obsolete-error APIs.
            var referenceId = typeof(SerializedProperty).GetProperty("objectReferenceEntityIdValue") ?? typeof(SerializedProperty).GetProperty("objectReferenceInstanceIDValue");
            object defaultId = referenceId != null ? Activator.CreateInstance(referenceId.PropertyType) : null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null) { errors.Add("Missing script in scene hierarchy."); continue; }
                    var serialized = new SerializedObject(component);
                    var iterator = serialized.GetIterator();
                    while (iterator.NextVisible(true))
                        if (iterator.propertyType == SerializedPropertyType.ObjectReference && iterator.objectReferenceValue == null && referenceId != null && !Equals(referenceId.GetValue(iterator), defaultId))
                        {
                            report.brokenReferences++;
                            errors.Add("Broken reference: " + component.name + "." + iterator.propertyPath);
                        }
                }
            bool hasInput = false;
            foreach (var input in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (input.gameObject.scene == scene) hasInput = true;
            if (!hasInput) errors.Add("No EventSystem in active scene.");
        }
        report.errors = errors.ToArray(); report.warnings = warnings.ToArray(); report.passed = errors.Count == 0;
        report.manualGates = new[] {
            "This read-only audit proves bindings, not animation quality or mobile-device behavior.",
            "Play Mode: buy seeds with all coins spent, verify global seed stock enables planting and basket shows actual stock.",
            "Play Mode: expansion must create two tappable empty beds, charge once, keep six accepted flowers unchanged, and restore eight real beds after reload.",
            "Play Mode: select a different species on an empty bed; shop image, price, name, growth sprite and inventory must all agree.",
            "Play Mode: create/sell/gift bouquets and verify exact stem consumption, single coin reward, saved ownership and actual Halina reaction.",
            "Visual: inspect Android and iPhone proportions, icon legibility, scrolling, modal overlap, flower scale preservation and watering footage."
        };
        return JsonUtility.ToJson(report, true);
    }
}
