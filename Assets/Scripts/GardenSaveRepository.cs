using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// One persistent file per Unity profile. The Three.js save is never read or overwritten.
public sealed class GardenSaveRepository
{
    [Serializable] sealed class VersionProbe {public int schema=int.MinValue;}
    public const string ValidationSavePathKey = "MojOgrodek.ValidationSavePath";
    public static string ResolvePath(string normalProfilePath)
    {
        if (string.IsNullOrWhiteSpace(normalProfilePath)) throw new ArgumentException("A profile path is required.", nameof(normalProfilePath));
#if UNITY_EDITOR
        string validationPath = UnityEditor.SessionState.GetString(ValidationSavePathKey, "");
        if (!string.IsNullOrWhiteSpace(validationPath))
        {
            if (!Path.IsPathRooted(validationPath)) throw new InvalidOperationException("The Editor validation profile must use an absolute path.");
            string resolved = Path.GetFullPath(validationPath);
            if (string.Equals(resolved, Path.GetFullPath(normalProfilePath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The Editor validation profile must be separate from the player profile.");
            return resolved;
        }
#endif
        return normalProfilePath;
    }
    public static void ClearValidationPath()
    {
#if UNITY_EDITOR
        UnityEditor.SessionState.EraseString(ValidationSavePathKey);
#endif
    }
    readonly string path;
    readonly Predicate<string> knownPlantSpecies;
    bool recoveredFromBackup;
    public GardenSaveRepository(string filePath, Predicate<string> knownSpecies = null)
    {
        path = filePath;
        knownPlantSpecies = knownSpecies;
    }
    public UnityGardenSave Load()
    {
        foreach(string candidate in new[]{path,path+".bak"}){
            if(!File.Exists(candidate))continue;
            try{string json=File.ReadAllText(candidate);var version=JsonUtility.FromJson<VersionProbe>(json);var data=JsonUtility.FromJson<UnityGardenSave>(json);
                // JsonUtility applies field initializers when old JSON omits schema.
                // Probe presence separately so the newest DTO initializer cannot label
                // an old six-bed profile as already migrated.
                if(data!=null&&version?.schema==int.MinValue&&data.schema==GardenCultivationClock.SaveSchema)data.schema=1;
                // Earlier schemas have no canonical lots. Normalize only this known
                // legacy domain before strict validation; future saves are never migrated.
                if(data!=null&&data.schema<4)GardenCropInventory.Ensure(data);
                if(data!=null&&data.schema<5)GardenProgressionRules.Ensure(data);
                Validate(data);recoveredFromBackup=candidate!=path;return data;}
            catch(Exception e) when(e is ArgumentException||e is IOException||e is FormatException){Debug.LogWarning("Nie można odczytać zapisu Unity: "+e.Message);}
        }
        return null;
    }
    public void Write(UnityGardenSave state)
    {
        if(state==null)throw new ArgumentNullException(nameof(state));
        GardenCultivationClock.Ensure(state,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        string temporary=path+".tmp";
        File.WriteAllText(temporary,JsonUtility.ToJson(state,true));
        if(File.Exists(path))File.Replace(temporary,path,recoveredFromBackup?null:path+".bak");else File.Move(temporary,path);recoveredFromBackup=false;
    }
    void Validate(UnityGardenSave data)
    {
        if (data?.plants == null || data.plants.Length < 6 || data.plants.Length > 24 || (data.plants.Length - 6) % 2 != 0)
            throw new FormatException("Invalid plot count.");
        // Keep future-schema rejection distinct from corruption. Load must not silently
        // fall back to an older backup and later overwrite a newer-format profile.
        if (data.schema > GardenCultivationClock.SaveSchema) throw new NotSupportedException("Save was created by a newer Unity prototype.");
        if(data.wisdom<0||data.carePoints<0||data.harvests<0)throw new FormatException("Invalid wisdom or harvest counters.");
        if(data.schema>=5)
        {
            if(data.progression==null||!data.progression.initialized||data.progression.celebrated<1||data.progression.celebrated>100||data.progression.harvestedSpecies==null)
                throw new FormatException("Invalid wisdom progression metadata.");
            var harvested=new HashSet<string>(StringComparer.Ordinal);foreach(var id in data.progression.harvestedSpecies)if(string.IsNullOrWhiteSpace(id)||!harvested.Add(id))throw new FormatException("Invalid harvested species registry.");
        }
        if (data.clock != null && (!GardenCultivationClock.ValidTimestamp(data.clock.lastSimAtMs) ||
            !GardenCultivationClock.ValidTimestamp(data.clock.lastSeenAtMs) ||
            !GardenCultivationClock.Finite(data.clock.skippedMs) || data.clock.skippedMs < 0))
            throw new FormatException("Invalid cultivation clock.");
        double previousEnd = -1;
        foreach (var interval in data.weatherHistory?.intervals ?? Array.Empty<GardenWeatherInterval>())
        {
            if (interval == null || !GardenCultivationClock.ValidTimestamp(interval.fromMs) ||
                !GardenCultivationClock.ValidTimestamp(interval.toMs) || interval.fromMs >= interval.toMs || interval.fromMs < previousEnd ||
                !GardenCultivationClock.Finite(interval.temp) || !GardenCultivationClock.Finite(interval.rain) || interval.rain < 0 ||
                !GardenCultivationClock.Finite(interval.wind) || interval.wind < 0 ||
                !GardenCultivationClock.Finite(interval.cloud) || interval.cloud < 0 || interval.cloud > 100)
                throw new FormatException("Invalid weather history.");
            previousEnd = interval.toMs;
        }
        var cycleIds = new HashSet<long>();
        foreach (var plant in data.plants)
        {
            if (plant == null || string.IsNullOrWhiteSpace(plant.species) || !float.IsFinite(plant.growth) ||
                !float.IsFinite(plant.moisture) || plant.growth < 0 || plant.growth > 1 || plant.moisture < 0 || plant.moisture > GardenCultivationRules.MoistureCeiling)
                throw new FormatException("Invalid plant state.");
            if (knownPlantSpecies != null && !knownPlantSpecies(plant.species))
                throw new FormatException("Saved plant species is unavailable: " + plant.species);
            if (plant.cycleId < 0 || plant.watered < 0 || !GardenCultivationClock.Finite(plant.stress) || plant.stress < 0 ||
                !GardenCultivationClock.Finite(plant.stressTotal) || plant.stressTotal < 0 ||
                !GardenCultivationClock.Finite(plant.rainMm) || plant.rainMm < 0 ||
                !GardenCultivationClock.ValidTimestamp(plant.plantedAtMs) ||
                plant.cycleId > 0 && !cycleIds.Add(plant.cycleId) || plant.careTracked && plant.cycleId == 0)
                throw new FormatException("Invalid crop care history or cycle identifier.");
        }
        if (data.stock == null) return; // Legacy per-bed inventory is migrated by NativeGarden.
        var species = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stock in data.stock)
        {
            if (stock == null || string.IsNullOrWhiteSpace(stock.species) || stock.inventory < 0 || stock.seeds < 0)
                throw new FormatException("Invalid stock state.");
            if (!species.Add(stock.species)) throw new FormatException("Duplicate stock species: " + stock.species);
            if(stock.lotsInitialized&&stock.lots==null)throw new FormatException("Initialized crop metadata is missing.");
            if (stock.lots != null)
            {
                long count = 0; var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var lot in stock.lots)
                {
                    if (lot == null || lot.count <= 0 || !GardenCropInventory.KnownQuality(lot.quality) ||
                        lot.ageKnown && !GardenCultivationClock.ValidTimestamp(lot.harvestedAtMs))
                        throw new FormatException("Invalid crop lot.");
                    string key = lot.quality + "\0" + GardenCropSelection.EmptyColor(lot.color);
                    if (!keys.Add(key)) throw new FormatException("Duplicate crop lot.");
                    count += lot.count;
                }
                if (count > int.MaxValue || count != stock.inventory) throw new FormatException("Crop lot total differs from its compatibility aggregate.");
            }
            // Unknown stock is retained. It is not a planted object requiring a sprite/rule,
            // and deleting it would lose inventory that a later catalog may restore.
        }
    }
}
