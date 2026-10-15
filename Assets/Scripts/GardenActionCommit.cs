using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// One commit point for watering and harvest. An accepted action has an operationId.
/// A crop cycle has a separate sourceCycleId. Replaying an operation, or harvesting
/// a cycle that was already accepted, does not apply a second result. Cancelling
/// presentation only changes the presentation mark.
/// </summary>
public static class GardenMotion
{
    // Presentation reads this. It is not a veto on the commit.
    public static bool Reduced;
}

[Serializable]
public sealed class GardenAcceptedAction
{
    public string operationId;
    public long sourceCycleId;
    public string reason;
    public int bed = -1;
    public int coinsDelta;
    public int dewDelta;
    public int itemDelta;
    public string quality;
    public string species;
    public string color;
    public double atMs;
    public bool committed;
    // pending, finished, or cancelled. Cancelled never reverses committed.
    public string presentation = "pending";
}

public readonly struct GardenCareCallback
{
    public readonly string operationId;
    public readonly string reason;
    public readonly int bed;
    public readonly bool reducedMotion;
    public readonly double nowMs;

    public GardenCareCallback(string operationId, string reason, int bed, bool reducedMotion, double nowMs)
    {
        this.operationId = operationId;
        this.reason = reason;
        this.bed = bed;
        this.reducedMotion = reducedMotion;
        this.nowMs = nowMs;
    }
}

public readonly struct GardenActionResult
{
    public readonly bool committed;
    public readonly bool duplicate;
    public readonly bool rejected;
    public readonly string operationId;
    public readonly long sourceCycleId;
    public readonly string reason;
    public readonly string message;
    public readonly int itemDelta;
    public readonly string quality;
    public readonly string species;
    public readonly string color;
    public readonly double atMs;
    public readonly bool reducedMotion;
    // Plot index for presentation. Rejected before a plot is known uses -1.
    public readonly int bed;

    public GardenActionResult(bool committed, bool duplicate, bool rejected, string operationId, long sourceCycleId,
        string reason, string message, int itemDelta, string quality, string species, string color, double atMs, bool reducedMotion, int bed)
    {
        this.committed = committed;
        this.duplicate = duplicate;
        this.rejected = rejected;
        this.operationId = operationId;
        this.sourceCycleId = sourceCycleId;
        this.reason = reason;
        this.message = message;
        this.itemDelta = itemDelta;
        this.quality = quality;
        this.species = species;
        this.color = color;
        this.atMs = atMs;
        this.reducedMotion = reducedMotion;
        this.bed = bed;
    }

    public static GardenActionResult Rejected(string message) =>
        new GardenActionResult(false, false, true, null, 0, null, message, 0, null, null, null, 0, false, -1);
}

public static class GardenActionCommit
{
    const int RememberedWaters = 48;

    public static GardenActionResult Accept(UnityGardenSave save, GardenPlantState plant, PlantRule rule, GardenCareCallback callback)
    {
        if (save == null || plant == null || rule == null) return GardenActionResult.Rejected("Brakuje stanu rabatki.");
        if (callback.reason != "water" && callback.reason != "harvest") return GardenActionResult.Rejected("Nieznana czynność.");
        if (save.plants != null && GardenCultivationClock.ValidTimestamp(callback.nowMs))
            GardenHarvestState.Ensure(save, callback.nowMs);
        long cycleId = plant.cycleId;
        var existing = Find(save, callback.operationId);
        if (existing != null) return Duplicate(existing, callback.reducedMotion);
        var open = string.IsNullOrWhiteSpace(callback.operationId) ? FindPending(save, callback.reason, callback.bed, cycleId) : null;
        if (open != null) return Duplicate(open, callback.reducedMotion);
        if (callback.reason == "harvest" && cycleId > 0)
        {
            var harvested = FindHarvest(save, cycleId);
            if (harvested != null) return Duplicate(harvested, callback.reducedMotion);
        }

        string operationId = string.IsNullOrWhiteSpace(callback.operationId) ? Allocate(save) : callback.operationId;
        if (callback.reason == "water") return CommitWater(save, plant, rule, callback, operationId, cycleId);
        return CommitHarvest(save, plant, rule, callback, operationId, cycleId);
    }

    public static GardenAcceptedAction FinishPresentation(UnityGardenSave save, string operationId)
    {
        var record = Find(save, operationId);
        if (record == null || !record.committed || record.presentation != "pending") return null;
        record.presentation = "finished";
        return record;
    }

    public static GardenAcceptedAction CancelPresentation(UnityGardenSave save, string operationId)
    {
        var record = Find(save, operationId);
        if (record == null || !record.committed || record.presentation != "pending") return record != null && record.committed ? record : null;
        record.presentation = "cancelled";
        return record;
    }

    public static int CancelPending(UnityGardenSave save)
    {
        if (save?.acceptedActions == null) return 0;
        int count = 0;
        foreach (var action in save.acceptedActions)
        {
            if (action == null || !action.committed || action.presentation != "pending") continue;
            action.presentation = "cancelled";
            count++;
        }
        return count;
    }

    static GardenActionResult CommitWater(UnityGardenSave save, GardenPlantState plant, PlantRule rule, GardenCareCallback callback, string operationId, long cycleId)
    {
        if (!plant.planted) return GardenActionResult.Rejected("Ta rabatka jest pusta.");
        // Source dose is GardenCultivationRules.WaterDose (30). This call does not scale it.
        var watered = GardenCultivationRules.WaterPlot(true, false, plant.moisture, rule.moistureMax, false, false);
        if (!watered.ok) return GardenActionResult.Rejected(watered.reason == "flooded" ? GardenCultivationRules.FloodStatus : "Nie można podlać tej rabatki.");
        plant.moisture = (float)watered.after;
        plant.watered++;
        var record = Remember(save, operationId, cycleId, "water", callback, 0, null, plant.species, callback.nowMs);
        return Committed(record, callback.reducedMotion);
    }

    static GardenActionResult CommitHarvest(UnityGardenSave save, GardenPlantState plant, PlantRule rule, GardenCareCallback callback, string operationId, long cycleId)
    {
        if (!plant.planted) return GardenActionResult.Rejected("Ta rabatka jest pusta.");
        if (plant.growth < 1) return GardenActionResult.Rejected("Ta roślina jeszcze rośnie. Podlej ją i wróć później.");
        if (rule.tolerance <= 0) return GardenActionResult.Rejected("Brakuje reguł pielęgnacji tego gatunku.");
        if (rule.family == "perennial" && (save.nextPlantCycleId < 1 || save.nextPlantCycleId == long.MaxValue))
            return GardenActionResult.Rejected("Nie można rozpocząć kolejnego cyklu uprawy.");
        // Unobserved care in an existing pre-quality cycle is not fabricated as perfect care.
        double stress = plant.careTracked ? plant.stressTotal : Math.Max(plant.stressTotal, rule.tolerance / 2.0 + 1);
        var crop = GardenCultivationRules.RollHarvest(save.seed, cycleId, rule.yieldMin, rule.yieldMax, rule.tolerance, stress, plant.weak, plant.nibbled, false, plant.hardened);
        var stock = Stock(save, plant.species);
        if (!GardenCropInventory.Add(stock, crop.count, crop.quality, plant.color, callback.nowMs))
            return GardenActionResult.Rejected("Koszyk tego gatunku jest pełny.");
        string species = plant.species;
        string color = plant.color;
        plant.cycles++;
        plant.growth = rule.family == "perennial" ? .45f : 0;
        plant.planted = rule.family == "perennial";
        plant.gift = false;
        if (plant.planted) GardenHarvestState.Begin(save, plant, callback.nowMs, true);
        save.harvests++;
        var record = Remember(save, operationId, cycleId, "harvest", callback, crop.count, crop.quality, species, callback.nowMs);
        record.color = color;
        return Committed(record, callback.reducedMotion);
    }

    static GardenAcceptedAction Remember(UnityGardenSave save, string operationId, long cycleId, string reason, GardenCareCallback callback, int itemDelta, string quality, string species, double atMs)
    {
        var record = new GardenAcceptedAction
        {
            operationId = operationId,
            sourceCycleId = cycleId,
            reason = reason,
            bed = callback.bed,
            itemDelta = itemDelta,
            quality = quality,
            species = species,
            atMs = atMs,
            committed = true,
            presentation = "pending"
        };
        var list = new List<GardenAcceptedAction>(save.acceptedActions ?? Array.Empty<GardenAcceptedAction>());
        list.Add(record);
        int waters = 0;
        for (int i = list.Count - 1; i >= 0; i--)
            if (list[i] != null && list[i].reason == "water" && list[i].presentation != "pending") waters++;
        while (waters > RememberedWaters)
        {
            int oldest = list.FindIndex(item => item != null && item.reason == "water" && item.presentation != "pending");
            if (oldest < 0) break;
            list.RemoveAt(oldest);
            waters--;
        }
        save.acceptedActions = list.ToArray();
        return record;
    }

    static GardenStock Stock(UnityGardenSave save, string species)
    {
        GardenCropInventory.Ensure(save);
        foreach (var stock in save.stock) if (stock.species == species) return stock;
        var created = new GardenStock { species = species };
        Array.Resize(ref save.stock, save.stock.Length + 1);
        save.stock[^1] = created;
        GardenCropInventory.Ensure(created);
        return created;
    }

    static string Allocate(UnityGardenSave save)
    {
        if (save.nextCareOperation < 0 || save.nextCareOperation == long.MaxValue)
            throw new InvalidOperationException("Care operation identifiers exhausted.");
        if (save.nextCareOperation < 1) save.nextCareOperation = 1;
        long serial = save.nextCareOperation++;
        return "care-" + serial.ToString(CultureInfo.InvariantCulture);
    }

    static GardenAcceptedAction Find(UnityGardenSave save, string operationId)
    {
        if (save?.acceptedActions == null || string.IsNullOrWhiteSpace(operationId)) return null;
        foreach (var action in save.acceptedActions)
            if (action != null && action.operationId == operationId) return action;
        return null;
    }

    static GardenAcceptedAction FindPending(UnityGardenSave save, string reason, int bed, long cycleId)
    {
        if (save?.acceptedActions == null) return null;
        foreach (var action in save.acceptedActions)
            if (action != null && action.committed && action.presentation == "pending" && action.reason == reason && action.bed == bed && action.sourceCycleId == cycleId)
                return action;
        return null;
    }

    static GardenAcceptedAction FindHarvest(UnityGardenSave save, long cycleId)
    {
        if (save?.acceptedActions == null || cycleId <= 0) return null;
        foreach (var action in save.acceptedActions)
            if (action != null && action.committed && action.reason == "harvest" && action.sourceCycleId == cycleId)
                return action;
        return null;
    }

    static GardenActionResult Duplicate(GardenAcceptedAction record, bool reducedMotion) =>
        new GardenActionResult(false, true, false, record.operationId, record.sourceCycleId, record.reason,
            "Ta czynność jest już zapisana.", record.itemDelta, record.quality, record.species, record.color, record.atMs, reducedMotion, record.bed);

    static GardenActionResult Committed(GardenAcceptedAction record, bool reducedMotion) =>
        new GardenActionResult(true, false, false, record.operationId, record.sourceCycleId, record.reason,
            null, record.itemDelta, record.quality, record.species, record.color, record.atMs, reducedMotion, record.bed);
}
