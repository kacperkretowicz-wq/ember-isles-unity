using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Editor-only, opt-in Inbox copies. Never runs scene installers/postprocessors.
public sealed class EmberInboxImporter : EditorWindow
{
    public const string Inbox = "Assets/ImportedEmber/Inbox";
    public const string CatalogPath = "Docs/AssetImport/t06-source-manifest.json";
    [Serializable] public sealed class Catalog { public int schema; public Entry[] entries; }
    [Serializable] public sealed class Entry
    {
        public string assetId, family, sourceRepo, sourcePath, commit, sha256, contentSha256;
        public string cachePath, originalCachePath, format, anchor, tintMask, licenseStatus, releaseScope, workingStatus, importResult, error;
        public string[] variants;
        public int width, height;
        public bool alpha;
        public float pivotX = .5f, pivotY = .5f, ppu = 100;
        public float[] border;
    }
    [Serializable] public sealed class Result
    {
        public Entry source;
        public string unityPath, guid, importResult, error;
    }
    [Serializable] public sealed class Report
    {
        public int schema = 1;
        public bool dryRun;
        public string createdUtc;
        public int imported, duplicates, blocked;
        public Result[] entries;
    }
    static readonly HashSet<string> Families = new HashSet<string> {
        "Icons", "UI", "Props", "Buildings", "Plants", "Animals", "NPC", "House", "Masks", "Map", "Weather", "Archive"
    };
    string cacheRoot = "Library/T06Sources", gitRoot = "", python = "python", message = "";
    Process preparation;
    readonly List<Result> results = new List<Result>();
    readonly Dictionary<string, string> contentPaths = new Dictionary<string, string>();
    Entry[] queue;
    int cursor;
    bool running;

    [MenuItem("Ogrodek AI/Import assetów")]
    [MenuItem("Ogrodek AI/Import Ember 2D do Inbox")]
    public static void Open() => GetWindow<EmberInboxImporter>("Import assetów").Show();

    void OnGUI()
    {
        EditorGUILayout.LabelField("Oryginały A–H → Inbox", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Import nie podłącza assetów do gry. Źródła są przypięte commitem; brak źródła, konwersji lub licencji pozostaje w raporcie. Maski czekają na T49.", MessageType.Info);
        python = EditorGUILayout.TextField("Python z Pillow", python);
        gitRoot = EditorGUILayout.TextField("Klon źródłowego repo", gitRoot);
        if (GUILayout.Button("Wybierz istniejący klon źródeł")) gitRoot = EditorUtility.OpenFolderPanel("Repo Ember Isles (tylko odczyt)", gitRoot, "");
        cacheRoot = EditorGUILayout.TextField("Cache oryginałów/PNG", cacheRoot);
        using (new EditorGUI.DisabledScope(running || preparation != null || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("1. Przygotuj źródła z listy Docs/Plan")) PrepareSources();
            if (GUILayout.Button("2. Dry-run i raport")) RunDry();
            if (GUILayout.Button("3. Importuj / wznów")) BeginImport();
        }
        if (running && GUILayout.Button("Zatrzymaj po bieżącym pliku")) Finish();
        EditorGUILayout.LabelField(message, EditorStyles.wordWrappedLabel);
        if (running) EditorGUILayout.LabelField(cursor + " / " + queue.Length);
    }
    void PrepareSources()
    {
        try
        {
            if (!Directory.Exists(gitRoot)) throw new DirectoryNotFoundException("Wybierz klon z historią źródłowych commitów.");
            var root = Path.GetFullPath(".");
            preparation = new Process { StartInfo = new ProcessStartInfo(python,
                Quote(Path.Combine(root, "Tools/prepare_ember_inbox.py")) + " --repo " + Quote(Path.GetFullPath(gitRoot)) + " --project " + Quote(root)) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
            }};
            // Drain both streams asynchronously to avoid a full pipe blocking preparation.
            preparation.OutputDataReceived += (_, e) => { if (e.Data != null) preparationOutput += e.Data + "\n"; };
            preparation.ErrorDataReceived += (_, e) => { if (e.Data != null) preparationOutput += e.Data + "\n"; };
            preparationOutput = "";
            preparation.Start(); preparation.BeginOutputReadLine(); preparation.BeginErrorReadLine();
            EditorApplication.update += CheckPreparation;
            message = "Przygotowanie pinned originals; bez fetch/merge/generacji.";
        }
        catch (Exception e) { preparation?.Dispose(); preparation = null; message = e.Message; }
    }
    string preparationOutput = "";
    static string Quote(string text)
    {
        if (text.Contains("\"") || text.Contains("\n")) throw new ArgumentException("Nieprawidłowa ścieżka");
        return "\"" + text.TrimEnd('\\') + "\"";
    }
    void CheckPreparation()
    {
        if (preparation == null || !preparation.HasExited) return;
        preparation.WaitForExit();
        message = "Kod " + preparation.ExitCode + ": " + preparationOutput;
        preparation.Dispose(); preparation = null;
        EditorApplication.update -= CheckPreparation;
        Repaint();
    }
    public static Catalog ReadCatalog(string path)
    {
        var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(path));
        if (catalog == null || catalog.schema != 1 || catalog.entries == null) throw new InvalidDataException("Nieobsługiwany manifest źródeł");
        if (catalog.entries.Any(e => e == null || string.IsNullOrWhiteSpace(e.assetId))) throw new InvalidDataException("Brak assetId");
        if (catalog.entries.Select(e => e.assetId).Distinct().Count() != catalog.entries.Length) throw new InvalidDataException("Powtórzone assetId");
        return catalog;
    }
    public void RunDry()
    {
        try
        {
            var catalog = ReadCatalog(CatalogPath);
            var rows = catalog.entries.Select(e => Inspect(e, cacheRoot)).ToArray();
            SaveReport(rows, true);
            message = "Dry-run: " + rows.Count(r => r.importResult == "ready") + " gotowych; " + rows.Count(r => r.importResult != "ready") + " odroczonych/błędów. Raport: Docs/AssetImport/t06-dry-run.json";
        }
        catch (Exception e) { message = e.Message; Debug.LogException(e); }
    }
    public void BeginImport()
    {
        if (running) throw new InvalidOperationException("Import już trwa");
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Import wymaga Edit Mode");
        try
        {
            queue = ReadCatalog(CatalogPath).entries;
            results.Clear(); contentPaths.Clear(); cursor = 0;
            // Existing Inbox only: don't rewrite accepted sprite import settings to reuse an alias.
            if (Directory.Exists(Inbox))
                foreach (var path in Directory.GetFiles(Inbox, "*.png", SearchOption.AllDirectories))
                    contentPaths[HashFile(path)] = path.Replace('\\', '/');
            running = true;
            EditorApplication.update += Step;
            message = "Import w partiach; istniejące różne pliki nigdy nie są nadpisywane.";
        }
        catch (Exception e) { message = e.Message; Debug.LogException(e); }
    }
    void Step()
    {
        if (!running) return;
        // One asset per update keeps cancellation and UI responsive.
        if (cursor >= queue.Length) { Finish(); return; }
        results.Add(ImportOne(queue[cursor++], cacheRoot, contentPaths));
        if (cursor % 25 == 0) SaveReport(results.ToArray(), false);
        Repaint();
    }
    public void Finish()
    {
        EditorApplication.update -= Step;
        running = false;
        var fullReport = results.Concat(queue.Skip(cursor).Select(e => new Result { source = e, importResult = "pending" })).ToArray();
        SaveReport(fullReport, false);
        message = "Raport: " + results.Count + " pozycji; import " + results.Count(r => r.importResult == "imported") + ", aliasy " + results.Count(r => r.importResult == "duplicate") + ". Ponów, aby wznowić całą kolejkę.";
        AssetDatabase.Refresh();
    }
    void OnDisable()
    {
        if (running) Finish();
        // Preparation may finish after closing the window; keep its callback until done.
    }
    public static string HashFile(string path)
    {
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }
    public static string ContainedPath(string root, string relative)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(fullRoot, relative ?? ""));
        if (!full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Ścieżka wychodzi poza cache/Inbox");
        return full;
    }
    static Result Inspect(Entry e, string sourceRoot)
    {
        var row = new Result { source = e, importResult = e.importResult, error = e.error };
        if (e.importResult != "ready") return row;
        try
        {
            if (!Families.Contains(e.family) || e.family == "Masks") throw new InvalidDataException("Nieobsługiwana rodzina");
            if (e.commit == null || e.commit.Length != 40 || e.sha256 == null || e.sha256.Length != 64) throw new InvalidDataException("Brak przypiętego commita/hash oryginału");
            var source = ContainedPath(sourceRoot, e.cachePath);
            if (!File.Exists(source)) throw new FileNotFoundException("Brak przygotowanego PNG", source);
            if (HashFile(source) != e.contentSha256) throw new InvalidDataException("Hash kopii PNG nie zgadza się z katalogiem");
            if (HashFile(ContainedPath(sourceRoot, e.originalCachePath)) != e.sha256) throw new InvalidDataException("Hash oryginału nie zgadza się z katalogiem");
            if (e.width <= 0 || e.height <= 0 || e.width > 16384 || e.height > 16384) throw new InvalidDataException("Nieobsługiwany rozmiar Sprite");
            row.importResult = "ready";
        }
        catch (Exception ex) { row.importResult = "blocked"; row.error = ex.Message; }
        return row;
    }
    public static Result ImportOne(Entry entry, string sourceRoot, Dictionary<string, string> known)
    {
        var row = Inspect(entry, sourceRoot);
        if (row.importResult != "ready") return row;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Wymagany Edit Mode");
            if (known.TryGetValue(entry.contentSha256, out var existing) && File.Exists(existing) && HashFile(existing) == entry.contentSha256)
            {
                if (!Path.GetFullPath(existing).StartsWith(Path.GetFullPath(Inbox) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Alias poza Inbox");
                row.unityPath = existing; row.importResult = "duplicate";
                // The canonical sprite owns its pivot/border; aliases retain their source metadata.
                ValidateExisting(existing, entry);
            }
            else
            {
                var fileName = Path.GetFileNameWithoutExtension(entry.sourcePath);
                fileName = string.Concat(fileName.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_'));
                var relative = entry.family + "/" + fileName + "-" + entry.contentSha256.Substring(0, 12) + ".png";
                var target = ContainedPath(Inbox, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (File.Exists(target) && HashFile(target) != entry.contentSha256) throw new IOException("Konflikt istniejącego pliku; zachowano oryginał");
                bool exists = File.Exists(target);
                if (!exists) File.Copy(ContainedPath(sourceRoot, entry.cachePath), target, false);
                row.unityPath = Inbox + "/" + relative;
                if (exists) ValidateExisting(row.unityPath, entry);
                else Configure(row.unityPath, entry);
                known[entry.contentSha256] = row.unityPath;
                row.importResult = exists ? "duplicate" : "imported";
            }
            row.guid = AssetDatabase.AssetPathToGUID(row.unityPath);
            if (string.IsNullOrEmpty(row.guid)) throw new InvalidDataException("Nie utworzono GUID");
        }
        catch (Exception ex) { row.importResult = "blocked"; row.error = ex.Message; }
        return row;
    }
    static void Configure(string path, Entry entry)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidDataException("Brak TextureImporter");
        var before = EditorJsonUtility.ToJson(importer);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = Math.Max(32, Mathf.NextPowerOfTwo(Math.Max(entry.width, entry.height)));
        importer.spritePixelsPerUnit = entry.ppu > 0 ? entry.ppu : 100;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(Mathf.Clamp01(entry.pivotX), Mathf.Clamp01(entry.pivotY));
        if (entry.border != null && entry.border.Length == 4) settings.spriteBorder = new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3]);
        importer.SetTextureSettings(settings);
        foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            importer.ClearPlatformTextureSettings(platform);
        if (before != EditorJsonUtility.ToJson(importer)) importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite || sprite.rect.width != entry.width || sprite.rect.height != entry.height) throw new InvalidDataException("Sprite utracił wymiary źródła");
    }
    static void ValidateExisting(string path, Entry entry)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!importer || !sprite || importer.textureType != TextureImporterType.Sprite || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.crunchedCompression || importer.npotScale != TextureImporterNPOTScale.None || sprite.rect.width != entry.width || sprite.rect.height != entry.height)
            throw new InvalidDataException("Istniejący alias wymaga bezstratnego Sprite o oryginalnych wymiarach; nie nadpisano metadanych");
        foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            if (importer.GetPlatformTextureSettings(platform).overridden) throw new InvalidDataException("Istniejący alias ma override platformy; zachowano plik");
    }
    static void SaveReport(Result[] rows, bool dry)
    {
        var report = new Report { dryRun = dry, createdUtc = DateTime.UtcNow.ToString("o"), entries = rows,
            imported = rows.Count(r => r.importResult == "imported"), duplicates = rows.Count(r => r.importResult == "duplicate"),
            blocked = rows.Count(r => r.importResult != "imported" && r.importResult != "duplicate" && r.importResult != "ready") };
        Directory.CreateDirectory("Docs/AssetImport");
        var json = JsonUtility.ToJson(report, true);
        File.WriteAllText(dry ? "Docs/AssetImport/t06-dry-run.json" : "Docs/AssetImport/t06-import-report.json", json);
        if (!dry) { Directory.CreateDirectory(Inbox); File.WriteAllText(Inbox + "/manifest.json", json); }
    }
}
