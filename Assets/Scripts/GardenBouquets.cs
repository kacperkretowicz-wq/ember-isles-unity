using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class GardenBouquetStem
{
    public string id, color, quality = "plain";
}

[Serializable]
public sealed class GardenBouquet
{
    public int id, value;
    public GardenBouquetStem[] stems = Array.Empty<GardenBouquetStem>();
    public string vessel = "ribbon", shape = "wild";
    public double createdAt;
}

[Serializable]
public sealed class GardenBouquetState
{
    public int nextId = 1;
    public GardenBouquet[] owned = Array.Empty<GardenBouquet>();
    // Ownership transferred from the basket. A world display must render these entries;
    // storing them alone does not complete an exhibition or award exhibition progress.
    public GardenBouquet[] displayPending = Array.Empty<GardenBouquet>();
    public int totalEarned, halinaGifts, halinaBond;
}

public sealed class GardenBouquetResult
{
    public bool ok;
    public string reason, recipient;
    public GardenBouquet bouquet;
    public int coins, returnedCount, bond;

    public static GardenBouquetResult Failure(string reason) => new GardenBouquetResult { reason = reason };
}

/// <summary>
/// Original core/garden/bouquets.js rules with global Unity crop stock integration.
/// Two or three stems, including repeats, are consumed only after complete validation.
/// Exact selected crop lots provide quality/color; preview and consumption share the same selection.
/// </summary>
public sealed class GardenBouquets : MonoBehaviour
{
    public NativeGarden garden;
    public event Action Changed;
    public const int BasketCapacity = 24;
    public const int LocalTableSlots = 2; // Original HOUSE_LEVELS[1].stallSlots.

    bool Ready => garden != null && garden.state != null;

    public GardenBouquetState State
    {
        get { Ensure(); return Ready ? garden.state.bouquets : null; }
    }

    public GardenBouquet[] Owned => State?.owned ?? Array.Empty<GardenBouquet>();
    public GardenBouquet[] DisplayPending => State?.displayPending ?? Array.Empty<GardenBouquet>();

    public void Ensure()
    {
        if (!Ready) return;
        var state = garden.state.bouquets ?? (garden.state.bouquets = new GardenBouquetState());
        var ids = new HashSet<int>();
        // Restore one owner per ID. Display ownership takes priority if a malformed save
        // contains a duplicate in the basket. Do not truncate genuine refundable entries.
        state.displayPending = NormalizeEntries(state.displayPending, ids);
        state.owned = NormalizeEntries(state.owned, ids);
        int largest = 0;
        foreach (int id in ids) largest = Math.Max(largest, id);
        state.nextId = Math.Max(1, Math.Max(state.nextId, largest == int.MaxValue ? int.MaxValue : largest + 1));
        state.totalEarned = Math.Max(0, state.totalEarned);
        state.halinaGifts = Math.Max(0, state.halinaGifts);
        state.halinaBond = Math.Max(0, Math.Min(5, state.halinaBond));
    }

    static GardenBouquet[] NormalizeEntries(GardenBouquet[] raw, HashSet<int> ids)
    {
        var valid = new List<GardenBouquet>();
        foreach (var entry in raw ?? Array.Empty<GardenBouquet>())
        {
            var normalized = Normalize(entry);
            if (normalized != null && ids.Add(normalized.id)) valid.Add(normalized);
        }
        return valid.ToArray();
    }

    public static GardenBouquet Normalize(GardenBouquet raw)
    {
        if (raw == null || raw.id < 1 || raw.stems == null || raw.stems.Length < 2 || raw.stems.Length > 3 ||
            !ValidStyle(raw.vessel, raw.shape)) return null;
        var stems = new GardenBouquetStem[raw.stems.Length];
        for (int i = 0; i < stems.Length; i++)
        {
            var stem = raw.stems[i];
            var flower = GardenBouquetFlowerCatalog.Find(stem?.id);
            if (flower == null) return null;
            stems[i] = new GardenBouquetStem {
                id = flower.id,
                color = Array.IndexOf(flower.colors, stem.color) >= 0 ? stem.color : flower.colors[0],
                quality = KnownQuality(stem.quality) ? stem.quality : "plain"
            };
        }
        return new GardenBouquet {
            id = raw.id, stems = stems, vessel = raw.vessel, shape = raw.shape,
            value = Value(stems, raw.vessel, raw.shape),
            createdAt = Finite(raw.createdAt) ? Math.Max(0, raw.createdAt) : 0
        };
    }

    public GardenBouquetResult Create(string[] speciesIds, string vessel = "ribbon", string shape = "wild", double nowMs = -1)
    {
        if (!Ready) return GardenBouquetResult.Failure("not_ready");
        if (!ValidStyle(vessel, shape)) return GardenBouquetResult.Failure("invalid_style");
        if (speciesIds == null || speciesIds.Length < 2 || speciesIds.Length > 3) return GardenBouquetResult.Failure("stem_count");
        foreach (string id in speciesIds) if (GardenBouquetFlowerCatalog.Find(id) == null || garden.RuleForSpecies(id) == null)
            return GardenBouquetResult.Failure("flower_missing");
        // Compatibility for callers choosing only species: reserve lowest-value lots
        // consistently. The workshop UI supplies explicit selections instead.
        garden.InventoryCount(speciesIds[0]);
        if (!GardenCropInventory.TryDefaultSelection(garden.state, garden.RuleForSpecies, speciesIds, out var selections))
            return GardenBouquetResult.Failure("flower_missing");
        return Create(selections, vessel, shape, nowMs);
    }

    public bool Preview(GardenCropSelection[] selections, out GardenBouquetStem[] stems)
    {
        stems = null;
        if (!Ready || selections == null || selections.Length < 2 || selections.Length > 3) return false;
        foreach (var selection in selections)
            if (selection == null || GardenBouquetFlowerCatalog.Find(selection.species) == null || garden.RuleForSpecies(selection.species) == null) return false;
        if (!GardenCropInventory.TrySelect(garden.state, selections, false, out var lots)) return false;
        // Source composeBouquet groups repeated inventory selections in first-use order.
        var grouped = new List<GardenCropSelection>();
        foreach (var selection in selections)
            if (!grouped.Exists(s => s.species == selection.species && s.quality == selection.quality &&
                GardenCropSelection.EmptyColor(s.color) == GardenCropSelection.EmptyColor(selection.color))) grouped.Add(selection);
        var result = new List<GardenBouquetStem>();
        for (int i = 0; i < lots.Length; i++)
        {
            var flower = GardenBouquetFlowerCatalog.Find(grouped[i].species);
            for (int n = 0; n < lots[i].count; n++) result.Add(new GardenBouquetStem {
                id = flower.id, quality = lots[i].quality, color = lots[i].color ?? flower.colors[0]
            });
        }
        stems = result.ToArray(); return true;
    }

    public GardenBouquetResult Create(GardenCropSelection[] selections, string vessel = "ribbon", string shape = "wild", double nowMs = -1)
    {
        if (!Ready) return GardenBouquetResult.Failure("not_ready");
        if (!ValidStyle(vessel, shape)) return GardenBouquetResult.Failure("invalid_style");
        if (selections == null || selections.Length < 2 || selections.Length > 3)
            return GardenBouquetResult.Failure("stem_count");
        Ensure();
        var state = garden.state.bouquets;
        if (state.owned.Length >= BasketCapacity) return GardenBouquetResult.Failure("full");
        if (state.nextId == int.MaxValue) return GardenBouquetResult.Failure("ids_exhausted");
        if (nowMs != -1 && (!Finite(nowMs) || nowMs < 0)) return GardenBouquetResult.Failure("invalid_time");

        if (!Preview(selections, out var stems)) return GardenBouquetResult.Failure("flower_missing");
        if (!GardenCropInventory.TrySelect(garden.state, selections, true, out _)) return GardenBouquetResult.Failure("flower_missing");
        var bouquet = new GardenBouquet {
            id = state.nextId++, stems = stems, vessel = vessel, shape = shape,
            value = Value(stems, vessel, shape), createdAt = nowMs == -1 ? NowMs() : nowMs
        };
        state.owned = Append(state.owned, bouquet);
        garden.story?.Record("bouquet", 1);
        Commit("Ułożono " + Name(bouquet).ToLowerInvariant() + ".");
        return new GardenBouquetResult { ok = true, bouquet = bouquet };
    }

    public GardenBouquetResult Create(string[] speciesIds, int[] amounts, string vessel = "ribbon", string shape = "wild", double nowMs = -1)
    {
        if (speciesIds == null || amounts == null || speciesIds.Length != amounts.Length)
            return GardenBouquetResult.Failure("stem_count");
        int total = 0;
        foreach (int amount in amounts)
        {
            if (amount < 0 || amount > 3) return GardenBouquetResult.Failure("stem_count");
            total += amount;
            if (total > 3) return GardenBouquetResult.Failure("stem_count");
        }
        if (total < 2) return GardenBouquetResult.Failure("stem_count");
        var expanded = new List<string>(total);
        for (int i = 0; i < speciesIds.Length; i++)
            for (int n = 0; n < amounts[i]; n++) expanded.Add(speciesIds[i]);
        return Create(expanded.ToArray(), vessel, shape, nowMs);
    }

    public GardenBouquetResult Sell(int id)
    {
        var state = State;
        if (state == null) return GardenBouquetResult.Failure("not_ready");
        int index = Array.FindIndex(state.owned, b => b.id == id);
        if (index < 0) return GardenBouquetResult.Failure("missing");
        var bouquet = state.owned[index];
        if ((long)garden.state.coins + bouquet.value > int.MaxValue) return GardenBouquetResult.Failure("coins_overflow");
        state.owned = RemoveAt(state.owned, index);
        state.totalEarned = (int)Math.Min(int.MaxValue, (long)state.totalEarned + bouquet.value);
        garden.story?.Record("sell", bouquet.value);
        // Reward owns the actual coin increment and arrival animation; never increment twice.
        garden.Reward(RewardOrigin(), bouquet.value);
        Commit("Bukiet sprzedany za " + bouquet.value + " monet.");
        return new GardenBouquetResult { ok = true, bouquet = bouquet, coins = bouquet.value };
    }

    public GardenBouquetResult Gift(int id, string recipient = "halina")
    {
        if (recipient != "halina") return GardenBouquetResult.Failure("unknown_recipient");
        var state = State;
        if (state == null) return GardenBouquetResult.Failure("not_ready");
        int index = Array.FindIndex(state.owned, b => b.id == id);
        if (index < 0) return GardenBouquetResult.Failure("missing");
        var bouquet = state.owned[index];
        state.owned = RemoveAt(state.owned, index);
        state.halinaGifts = (int)Math.Min(int.MaxValue, (long)state.halinaGifts + 1);
        state.halinaBond = Math.Min(5, state.halinaBond + 1);
        garden.story?.Record("gift", 1);
        Commit("Pani Halina: „Piękny dar, postawię go na kredensie w wazonie.”");
        return new GardenBouquetResult { ok = true, bouquet = bouquet, recipient = recipient, bond = state.halinaBond };
    }

    public GardenBouquetResult GiftHalina(int id) => Gift(id, "halina");

    public GardenBouquetResult AddToExhibition(int id)
    {
        var state = State;
        if (state == null) return GardenBouquetResult.Failure("not_ready");
        if (state.displayPending.Length >= LocalTableSlots) return GardenBouquetResult.Failure("stall_full");
        int index = Array.FindIndex(state.owned, b => b.id == id);
        if (index < 0) return GardenBouquetResult.Failure("missing");
        var bouquet = state.owned[index];
        state.owned = RemoveAt(state.owned, index);
        state.displayPending = Append(state.displayPending, bouquet);
        Commit("Bukiet odłożono do wystawienia.");
        return new GardenBouquetResult { ok = true, bouquet = bouquet };
    }

    public GardenBouquetResult CancelExhibition()
    {
        var state = State;
        if (state == null) return GardenBouquetResult.Failure("not_ready");
        if (state.displayPending.Length == 0) return GardenBouquetResult.Failure("empty_stall");
        int returned = state.displayPending.Length;
        var owned = new List<GardenBouquet>(state.owned);
        owned.AddRange(state.displayPending);
        state.owned = owned.ToArray();
        state.displayPending = Array.Empty<GardenBouquet>();
        // As in the source, cancellation refunds complete bouquets, not flower stems.
        // Refund is never blocked by the 24-item creation limit.
        Commit("Bukiety wróciły ze stołu do koszyka.");
        return new GardenBouquetResult { ok = true, returnedCount = returned };
    }

    void Commit(string message)
    {
        garden.RefreshState();
        garden.Status(message);
        Changed?.Invoke();
    }

    Vector3 RewardOrigin() => garden.halina != null ? garden.halina.position : garden.transform.position;

    public static bool ValidStyle(string vessel, string shape) =>
        (vessel == "ribbon" || vessel == "jar") && (shape == "wild" || shape == "round");

    public static int Value(GardenBouquetStem[] stems, string vessel = "ribbon", string shape = "wild")
    {
        double total = 0;
        foreach (var stem in stems ?? Array.Empty<GardenBouquetStem>())
        {
            var flower = GardenBouquetFlowerCatalog.Find(stem?.id);
            if (flower != null) total += flower.price * QualityMultiplier(stem.quality);
        }
        double value = total * 1.3 * (vessel == "jar" ? 1.15 : 1) * (shape == "round" ? 1.1 : 1);
        return (int)Math.Max(1, Math.Min(int.MaxValue, Math.Floor(value + .5)));
    }

    public static int Value(GardenBouquet bouquet) => bouquet == null ? 1 : Value(bouquet.stems, bouquet.vessel, bouquet.shape);

    public static string Name(GardenBouquet bouquet)
    {
        string id = null;
        foreach (var stem in bouquet?.stems ?? Array.Empty<GardenBouquetStem>())
        {
            if (id != null && stem?.id != id) return "Bukiet mieszany";
            id = stem?.id;
        }
        return id == null ? "Bukiet mieszany" : "Bukiet: " + (GardenBouquetFlowerCatalog.Find(id)?.name ?? "kwiaty");
    }

    // Same source metadata values used by real harvested crop lots and restored bouquets.
    static bool KnownQuality(string quality) => quality == "weak" || quality == "plain" || quality == "fine" || quality == "grand";
    static double QualityMultiplier(string quality) => quality == "weak" ? .6 : quality == "fine" ? 1.3 : quality == "grand" ? 1.7 : 1;
    static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    static double NowMs() => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;

    static GardenBouquet[] Append(GardenBouquet[] source, GardenBouquet item)
    {
        var result = new GardenBouquet[source.Length + 1];
        Array.Copy(source, result, source.Length); result[source.Length] = item;
        return result;
    }

    static GardenBouquet[] RemoveAt(GardenBouquet[] source, int index)
    {
        var result = new GardenBouquet[source.Length - 1];
        if (index > 0) Array.Copy(source, 0, result, 0, index);
        if (index < result.Length) Array.Copy(source, index + 1, result, index, result.Length - index);
        return result;
    }
}
