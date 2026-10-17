using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// One persistent file per Unity profile. The Three.js save is never read or overwritten.
public sealed class GardenSaveRepository
{
    [Serializable] sealed class VersionProbe { public int schema = int.MinValue; }
    public const string ValidationSavePathKey = "MojOgrodek.ValidationSavePath";
    public const string PartialSuffix = ".tmp.writing";
    const int ActivePlotCap = 24;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    // Test seam. Production leaves this empty.
    // snapshot — przed jakimkolwiek plikiem; temporary — ucięty plik częściowy zostaje;
    // validated — sprawdzony .tmp zostaje, a plik główny nie; disk — nic na dysku się nie zmienia.
    public string InterruptAfter;

    readonly string path;
    readonly Predicate<string> knownPlantSpecies;
    bool writing;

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
    public GardenSaveRepository(string filePath, Predicate<string> knownSpecies = null)
    {
        path = filePath;
        knownPlantSpecies = knownSpecies;
    }
    public UnityGardenSave Load()
    {
        string[] candidates = { path, path + ".tmp", path + ".bak" };
        string[] labels = { "główny", "tymczasowy", "kopia" };
        for (int i = 0; i < candidates.Length; i++)
        {
            if (!File.Exists(candidates[i])) continue;
            try { return ReadCandidate(candidates[i]); }
            catch (NotSupportedException) { throw; }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is FormatException)
            {
                // Typ i rola pliku. Bez treści zapisu, paragonu i identyfikatora transakcji.
                Debug.LogWarning("Nie można odczytać zapisu Unity (" + labels[i] + ", " + e.GetType().Name + ").");
            }
        }
        return null;
    }

    // Kolejność: blokada ponownego wejścia, niezmienny JSON, plik tymczasowy,
    // flush, odczyt, SHA256 i walidacja, potem atomowa podmiana.
    // Hash wykrywa uszkodzenie. Nie jest dowodem uczciwości gracza.
    // Uszkodzony plik główny nie zastępuje dobrej kopii .bak.
    public void Write(UnityGardenSave state)
    {
        if (state == null) throw new ArgumentNullException(nameof(state));
        if (writing) return;
        writing = true;
        string partial = path + PartialSuffix;
        string temporary = path + ".tmp";
        bool keepPartial = false;
        try
        {
            GardenCultivationClock.Ensure(state, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            ParkExtraPlots(state);
            byte[] payload = Encode(JsonUtility.ToJson(state, true));
            ParsePayload(payload, false);
            if (InterruptAfter == "snapshot") throw new IOException("Zapis przerwany przed plikiem.");
            if (File.Exists(path)) PrimaryIsGood();
            if (InterruptAfter == "disk") throw new IOException("Brak miejsca na zapis ogrodu.");
            if (InterruptAfter == "temporary")
            {
                WriteDurable(partial, new byte[] { (byte)'{' });
                keepPartial = true;
                throw new IOException("Zapis przerwany przy pliku tymczasowym.");
            }
            WriteDurable(partial, payload);
            byte[] readBack = File.ReadAllBytes(partial);
            if (!SameBytes(readBack, payload)) throw new IOException("Odczyt kontrolny zapisu nie zgadza się.");
            ParsePayload(readBack, false);
            MoveOver(partial, temporary);
            if (InterruptAfter == "validated") throw new IOException("Zapis przerwany po sprawdzeniu pliku tymczasowego.");
            Publish(temporary);
        }
        finally
        {
            writing = false;
            if (!keepPartial) DeleteQuiet(partial);
        }
    }

    UnityGardenSave ReadCandidate(string candidate) => ParsePayload(File.ReadAllBytes(candidate), true);

    bool PrimaryIsGood()
    {
        if (!File.Exists(path)) return false;
        try
        {
            ReadCandidate(path);
            return true;
        }
        catch (NotSupportedException) { throw; }
        catch (IOException) { throw; }
        catch (Exception e) when (e is ArgumentException || e is FormatException) { return false; }
    }

    void Publish(string temporary)
    {
        bool exists = File.Exists(path);
        bool good = exists && PrimaryIsGood();
        if (!exists)
        {
            File.Move(temporary, path);
            return;
        }
        ReplacePublished(temporary, path, good ? path + ".bak" : null);
    }

    UnityGardenSave ParsePayload(byte[] bytes, bool enforceCatalog)
    {
        string json = Decode(bytes);
        var version = JsonUtility.FromJson<VersionProbe>(json);
        var data = JsonUtility.FromJson<UnityGardenSave>(json);
        if (data == null) throw new FormatException("Pusty zapis.");
        // JsonUtility applies field initializers when old JSON omits schema.
        // Probe presence separately so the newest DTO initializer cannot label
        // an old six-bed profile as already migrated.
        if (version?.schema == int.MinValue && data.schema == GardenCultivationClock.SaveSchema) data.schema = 1;
        // A newer profile stays on disk. Load must not fall back to an older backup
        // and Write must not replace the file with this build's schema.
        if (data.schema > GardenCultivationClock.SaveSchema)
            throw new NotSupportedException("Zapis pochodzi z nowszej wersji gry.");
        // Earlier schemas have no canonical lots. Normalize only this known
        // legacy domain before strict validation; future saves are never migrated.
        if (data.schema < 4) GardenCropInventory.Ensure(data);
        if (data.schema < 5) GardenProgressionRules.Ensure(data);
        // Schema 6 dokłada domenę mapy. Starszy zapis nie ma kupionych miejsc: pusta lista, pary wynikają z liczby rabat.
        if (data.schema < 6) GardenMapUnlocks.Ensure(data);
        // Schema 7 dokłada domenę „Urządź”. Starszy zapis nie ma ozdób: pusta lista, licznik id od 1.
        if (data.schema < 7) GardenDecor.Ensure(data);
        ParkExtraPlots(data);
        Validate(data, enforceCatalog);
        return data;
    }

    static void ParkExtraPlots(UnityGardenSave data)
    {
        if (data?.plants == null || data.plants.Length <= ActivePlotCap) return;
        int length = data.plants.Length;
        // Odd or short profiles are corruption, not a wider garden. Leave them for Validate.
        if (length < 6 || (length - 6) % 2 != 0) return;
        var kept = new GardenPlantState[ActivePlotCap];
        var extra = new GardenPlantState[length - ActivePlotCap];
        Array.Copy(data.plants, kept, ActivePlotCap);
        Array.Copy(data.plants, ActivePlotCap, extra, 0, extra.Length);
        var zone = new List<GardenPlantState>();
        if (data.preservedPlots != null) zone.AddRange(data.preservedPlots);
        zone.AddRange(extra);
        data.plants = kept;
        data.preservedPlots = zone.ToArray();
    }

    static byte[] Encode(string json)
    {
        byte[] body = Utf8.GetBytes(json);
        byte[] prefix = Utf8.GetBytes(Hex(body) + "\n");
        var payload = new byte[prefix.Length + body.Length];
        Buffer.BlockCopy(prefix, 0, payload, 0, prefix.Length);
        Buffer.BlockCopy(body, 0, payload, prefix.Length, body.Length);
        return payload;
    }

    static string Decode(byte[] bytes)
    {
        if (bytes != null && bytes.Length >= 65 && bytes[64] == (byte)'\n' && IsHex(bytes, 64))
        {
            var body = new byte[bytes.Length - 65];
            Buffer.BlockCopy(bytes, 65, body, 0, body.Length);
            string expected = Encoding.ASCII.GetString(bytes, 0, 64);
            if (!string.Equals(expected, Hex(body), StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Suma zapisu się nie zgadza.");
            return Utf8.GetString(body);
        }
        return Utf8.GetString(bytes ?? Array.Empty<byte>());
    }

    static string Hex(byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(data);
            var chars = new char[hash.Length * 2];
            const string alphabet = "0123456789abcdef";
            for (int i = 0; i < hash.Length; i++)
            {
                chars[i * 2] = alphabet[hash[i] >> 4];
                chars[i * 2 + 1] = alphabet[hash[i] & 15];
            }
            return new string(chars);
        }
    }

    static bool IsHex(byte[] data, int count)
    {
        for (int i = 0; i < count; i++)
        {
            byte value = data[i];
            bool digit = value >= (byte)'0' && value <= (byte)'9';
            bool lower = value >= (byte)'a' && value <= (byte)'f';
            bool upper = value >= (byte)'A' && value <= (byte)'F';
            if (!digit && !lower && !upper) return false;
        }
        return true;
    }

    static void WriteDurable(string file, byte[] payload)
    {
        string directory = Path.GetDirectoryName(file);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(payload, 0, payload.Length);
            stream.Flush();
        }
    }

    static void MoveOver(string source, string destination)
    {
        if (File.Exists(destination)) File.Delete(destination);
        File.Move(source, destination);
    }

    static void ReplacePublished(string temporary, string destination, string backup)
    {
        try { File.Replace(temporary, destination, backup); }
        catch (PlatformNotSupportedException)
        {
            if (!string.IsNullOrEmpty(backup))
            {
                string spare = backup + ".writing";
                File.Copy(destination, spare, true);
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(spare, backup);
            }
            if (File.Exists(destination)) File.Delete(destination);
            File.Move(temporary, destination);
        }
    }

    static void DeleteQuiet(string file)
    {
        try { if (!string.IsNullOrEmpty(file) && File.Exists(file)) File.Delete(file); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static bool SameBytes(byte[] left, byte[] right)
    {
        if (left == null || right == null || left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++) if (left[i] != right[i]) return false;
        return true;
    }

    void Validate(UnityGardenSave data, bool enforceCatalog)
    {
        if (data?.plants == null || data.plants.Length < 6 || data.plants.Length > ActivePlotCap || (data.plants.Length - 6) % 2 != 0)
            throw new FormatException("Invalid plot count.");
        if (data.schema > GardenCultivationClock.SaveSchema) throw new NotSupportedException("Zapis pochodzi z nowszej wersji gry.");
        if (data.wisdom < 0 || data.carePoints < 0 || data.harvests < 0) throw new FormatException("Invalid wisdom or harvest counters.");
        if (data.schema >= 5)
        {
            if (data.progression == null || !data.progression.initialized || data.progression.celebrated < 1 || data.progression.celebrated > 100 || data.progression.harvestedSpecies == null)
                throw new FormatException("Invalid wisdom progression metadata.");
            var harvested = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in data.progression.harvestedSpecies)
                if (string.IsNullOrWhiteSpace(id) || !harvested.Add(id)) throw new FormatException("Invalid harvested species registry.");
        }
        if (data.schema >= 6)
        {
            if (data.map == null || !data.map.initialized || data.map.bought == null) throw new FormatException("Invalid map unlock domain.");
            var bought = new HashSet<string>(StringComparer.Ordinal);
            foreach (var purchase in data.map.bought)
                if (purchase == null || string.IsNullOrWhiteSpace(purchase.id) || !bought.Add(purchase.id) || purchase.coins < 0 ||
                    !GardenCultivationClock.ValidTimestamp(purchase.atMs))
                    throw new FormatException("Invalid map unlock purchase.");
            // Nieznane id (nowszy katalog) zostają w zapisie, jak nieznane plony.
            if (data.neighborOrders != null && !GardenCultivationClock.ValidTimestamp(data.neighborOrders.restUntilMs))
                throw new FormatException("Invalid order rest.");
        }
        if (data.schema >= 7)
        {
            string decor = GardenDecor.Invalid(data.decor);
            if (decor != null) throw new FormatException(decor);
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
        foreach (var plant in data.plants) ValidatePlant(plant, cycleIds, enforceCatalog);
        if (data.preservedPlots != null)
            foreach (var plant in data.preservedPlots) ValidatePlant(plant, cycleIds, false);
        if (data.stock == null) return; // Legacy per-bed inventory is migrated by NativeGarden.
        var species = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stock in data.stock)
        {
            if (stock == null || string.IsNullOrWhiteSpace(stock.species) || stock.inventory < 0 || stock.seeds < 0)
                throw new FormatException("Invalid stock state.");
            if (!species.Add(stock.species)) throw new FormatException("Duplicate stock species: " + stock.species);
            if (stock.lotsInitialized && stock.lots == null) throw new FormatException("Initialized crop metadata is missing.");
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

    void ValidatePlant(GardenPlantState plant, HashSet<long> cycleIds, bool enforceCatalog)
    {
        if (plant == null || string.IsNullOrWhiteSpace(plant.species) || !float.IsFinite(plant.growth) ||
            !float.IsFinite(plant.moisture) || plant.growth < 0 || plant.growth > 1 || plant.moisture < 0 || plant.moisture > GardenCultivationRules.MoistureCeiling)
            throw new FormatException("Invalid plant state.");
        if (enforceCatalog && knownPlantSpecies != null && !knownPlantSpecies(plant.species))
            throw new FormatException("Saved plant species is unavailable: " + plant.species);
        if (plant.cycleId < 0 || plant.watered < 0 || !GardenCultivationClock.Finite(plant.stress) || plant.stress < 0 ||
            !GardenCultivationClock.Finite(plant.stressTotal) || plant.stressTotal < 0 ||
            !GardenCultivationClock.Finite(plant.rainMm) || plant.rainMm < 0 ||
            !GardenCultivationClock.ValidTimestamp(plant.plantedAtMs) ||
            plant.cycleId > 0 && !cycleIds.Add(plant.cycleId) || plant.careTracked && plant.cycleId == 0)
            throw new FormatException("Invalid crop care history or cycle identifier.");
    }
}

// Pause and focus loss are one background edge. A second signal for the same
// revision does not request another save. Resume is the opposite edge.
public sealed class GardenBackgroundGate
{
    public bool Paused { get; private set; }
    public bool Unfocused { get; private set; }
    public bool Suspended { get; private set; }

    public bool NotePause(bool pause)
    {
        Paused = pause;
        return Edge();
    }

    public bool NoteFocus(bool hasFocus)
    {
        Unfocused = !hasFocus;
        return Edge();
    }

    bool Edge()
    {
        bool next = Paused || Unfocused;
        if (next == Suspended) return false;
        Suspended = next;
        return true;
    }
}
