using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Ember.TintMask;
using UnityEditor;
using UnityEngine;

namespace Ember.TintMask.Editor
{
    // Opt-in conversion only. No scene, renderer or protected source importer writes.
    public static class TintMaskImporter
    {
        public const string Destination = "Assets/ImportedEmber/Inbox/Masks";
        public const string Manifest = "Docs/Evidence/T49/source-manifest.json";
        public const string Cache = "Library/T49Sources";
        [Serializable] public sealed class Catalog { public int schema; public Entry[] entries; }
        [Serializable] public sealed class Entry
        {
            public string assetId, sourcePath, commit, sourceRepo, sourceSha256, licenseStatus;
            public string metadataSource, metadataSha256, contract, payloadSha256, cachePath, colorSpace, status, error, warning;
            public int width, height, stride, channels;
            public bool alphaIsVisibility;
        }
        [Serializable] public sealed class Row
        {
            public Entry source;
            public string status, path, guid, pixelSha256, pngSha256, error;
        }
        [Serializable] public sealed class Report
        {
            public int schema = 1;
            public bool dryRun;
            public string createdUtc;
            public int imported, duplicates, blocked;
            public Row[] entries;
        }
        public static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        public static string Contained(string root, string relative)
        {
            var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var path = Path.GetFullPath(Path.Combine(fullRoot, relative ?? ""));
            if (!path.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Path escapes cache");
            return path;
        }
        public static Row ConvertOne(Entry entry, string cache, string destination, bool dryRun, Dictionary<string, string> known)
        {
            var row = new Row { source = entry };
            try
            {
                if (entry.status != "ready") throw new InvalidDataException(entry.error ?? "Source blocked");
                // Destination remains Inbox-only even when invoked by scripts or tests.
                var root = Path.GetFullPath(destination).Replace('\\', '/').TrimEnd('/');
                var inbox = Path.GetFullPath(Destination).Replace('\\', '/');
                if (root != inbox && !root.StartsWith(inbox + "/", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Destination outside Masks Inbox");
                var payload = File.ReadAllBytes(Contained(cache, entry.cachePath));
                if (Hash(payload) != entry.payloadSha256) throw new InvalidDataException("Payload hash mismatch");
                var metadata = RgbaMaskMetadata.Create(entry.width, entry.height, entry.stride, entry.channels, entry.colorSpace, entry.alphaIsVisibility);
                var buffer = RgbaMaskBuffer.FromRaw(metadata, payload);
                var png = buffer.ToPng(); // The merged logic owns conversion, byte order and validation.
                if (!TintPng.Decode(png, entry.width, entry.height).SequenceEqual(payload)) throw new InvalidDataException("PNG round-trip mismatch");
                row.pixelSha256 = Hash(payload);
                row.pngSha256 = Hash(png);
                // Include dimensions: identical flat bytes can represent different shapes.
                var key = entry.width + "x" + entry.height + "-" + row.pixelSha256;
                row.path = destination.TrimEnd('/') + "/" + key + ".png";
                if (known.TryGetValue(key, out var canonical)) row.path = canonical;
                if (File.Exists(row.path))
                {
                    if (!File.ReadAllBytes(row.path).SequenceEqual(png)) throw new InvalidDataException("Existing asset differs; preserved without overwrite");
                    ValidateImporter(row.path, entry.width, entry.height);
                    row.guid = AssetDatabase.AssetPathToGUID(row.path);
                    if (string.IsNullOrEmpty(row.guid)) throw new InvalidDataException("Missing GUID");
                    row.status = "duplicate";
                }
                else if (dryRun) row.status = known.ContainsKey(key) ? "duplicate-planned" : "ready";
                else
                {
                    Directory.CreateDirectory(destination);
                    File.WriteAllBytes(row.path, png);
                    AssetDatabase.ImportAsset(row.path, ImportAssetOptions.ForceSynchronousImport);
                    Configure(row.path, entry.width, entry.height);
                    row.guid = AssetDatabase.AssetPathToGUID(row.path);
                    row.status = "imported";
                }
                known[key] = row.path;
            }
            catch (Exception error) { row.status = "blocked"; row.error = error.Message; }
            return row;
        }
        static void Configure(string path, int width, int height)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = Mathf.NextPowerOfTwo(Math.Max(32, Math.Max(width, height)));
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
            importer.SaveAndReimport();
            ValidateImporter(path, width, height);
        }
        public static void ValidateImporter(string path, int width, int height)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!importer || !texture || texture.width != width || texture.height != height || importer.sRGBTexture || importer.mipmapEnabled || importer.alphaIsTransparency || importer.crunchedCompression || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None || importer.textureType != TextureImporterType.Default || importer.alphaSource != TextureImporterAlphaSource.FromInput)
                throw new InvalidDataException("Existing mask importer invalid; asset and meta preserved");
            foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                if (importer.GetPlatformTextureSettings(platform).overridden) throw new InvalidDataException("Mask has platform override; preserved");
        }
        public static Report Run(bool dryRun)
        {
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(Manifest));
            if (catalog.schema != 1 || catalog.entries == null) throw new InvalidDataException("Invalid T49 catalog");
            var known = new Dictionary<string, string>();
            var report = new Report { dryRun = dryRun, createdUtc = DateTime.UtcNow.ToString("o") };
            report.entries = catalog.entries.Select(e => ConvertOne(e, Cache, Destination, dryRun, known)).ToArray();
            report.imported = report.entries.Count(r => r.status == "imported");
            report.duplicates = report.entries.Count(r => r.status.StartsWith("duplicate"));
            report.blocked = report.entries.Count(r => r.status == "blocked");
            Directory.CreateDirectory("Docs/Evidence/T49");
            File.WriteAllText("Docs/Evidence/T49/" + (dryRun ? "dry-run" : "apply") + ".json", JsonUtility.ToJson(report, true));
            return report;
        }
    }
    public sealed class TintMaskWindow : EditorWindow
    {
        string summary = "Dry-run checks all entries without creating assets. Apply resumes by content hash; it never writes the garden scene.";
        [MenuItem("Ogrodek AI/Konwertuj maski i sprawdź tint")]
        public static void Open() => GetWindow<TintMaskWindow>("Maski i tint");
        void OnGUI()
        {
            EditorGUILayout.HelpBox(summary, MessageType.Info);
            if (GUILayout.Button("Dry-run")) Convert(true);
            if (GUILayout.Button("Apply")) Convert(false);
            if (GUILayout.Button("Sprawdź tint — podgląd A/B poza sceną")) TintMaskPreview.Generate();
        }
        void Convert(bool dry)
        {
            try { var report = TintMaskImporter.Run(dry); summary = $"Imported {report.imported}; duplicates {report.duplicates}; blocked {report.blocked}. Report: Docs/Evidence/T49"; }
            catch (Exception error) { summary = error.Message; }
        }
    }
}
