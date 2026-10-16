using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ember.TintMask;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.TintCoverage
{
    [Serializable]
    public sealed class TintCoverageFileReport
    {
        public int schema = 1;
        public string generatedUtc;
        public string name;
        public string spritePath;
        public string maskPath;
        public string error;
        public TintCoverageResult result;
    }

    [Serializable]
    public sealed class TintCoverageRunReport
    {
        public int schema = 1;
        public string generatedUtc;
        public TintCoverageFileReport[] files = Array.Empty<TintCoverageFileReport>();
    }

    public sealed class TintCoveragePair
    {
        public readonly string Name;
        public readonly string SpritePath;
        public readonly string MaskPath;

        public TintCoveragePair(string name, string spritePath, string maskPath)
        {
            Name = name;
            SpritePath = spritePath;
            MaskPath = maskPath;
        }
    }

    public static class TintCoverageCli
    {
        public static void Run()
        {
            var exitCode = 1;
            try
            {
                var arguments = CommandLineArguments.Parse(Environment.GetCommandLineArgs());
                var output = arguments.Value("-tcOut") ??
                             Path.Combine(Directory.GetCurrentDirectory(), "TintCoverageReports");
                var pairs = FindPairs(arguments);
                var options = BuildOptions(arguments);
                var reports = TintCoverageBatch.Run(pairs, output, options);
                exitCode = reports.Any(report =>
                    report.result == null || report.result.Verdict == TintCoverageVerdict.Fail) ? 1 : 0;
                Debug.Log("TINT_COVERAGE " + (exitCode == 0 ? "PASS" : "FAIL") +
                          "; pary=" + reports.Count + "; raport=" + Path.GetFullPath(output));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }
            EditorApplication.Exit(exitCode);
        }

        static List<TintCoveragePair> FindPairs(CommandLineArguments arguments)
        {
            var directory = arguments.Value("-tcDir");
            var sprite = arguments.Value("-tcSprite");
            var mask = arguments.Value("-tcMask");
            if (!string.IsNullOrEmpty(directory))
            {
                if (!string.IsNullOrEmpty(sprite) || !string.IsNullOrEmpty(mask))
                    throw new ArgumentException("Użyj -tcDir albo pary -tcSprite/-tcMask, nie obu trybów");
                return TintCoveragePairFinder.FindDirectory(directory);
            }

            if (string.IsNullOrEmpty(sprite) || string.IsNullOrEmpty(mask))
                throw new ArgumentException("Wymagane -tcDir albo oba argumenty -tcSprite i -tcMask");
            if (!File.Exists(sprite)) throw new FileNotFoundException("Brak -tcSprite", sprite);
            if (!File.Exists(mask)) throw new FileNotFoundException("Brak -tcMask", mask);
            return new List<TintCoveragePair>
            {
                new TintCoveragePair(Path.GetFileNameWithoutExtension(sprite), sprite, mask)
            };
        }

        static TintCoverageOptions BuildOptions(CommandLineArguments arguments)
        {
            var options = new TintCoverageOptions();
            SetString(arguments, "-tcTint", value => options.tintHex = value);
            SetString(arguments, "-tcLayer", value => options.layer = value);
            SetByte(arguments, "-tcMinSpriteAlpha", value => options.minSpriteAlpha = value);
            SetFloat(arguments, "-tcMinMaskWeight", value => options.minMaskWeight = value);
            SetByte(arguments, "-tcUnchangedDelta", value => options.maxUnchangedDelta = value);
            SetByte(arguments, "-tcExpectedDelta", value => options.minExpectedTintDelta = value);
            SetFloat(arguments, "-tcWarnPercent", value => options.warnHolePercent = value);
            SetFloat(arguments, "-tcFailPercent", value => options.failHolePercent = value);
            SetInt(arguments, "-tcMargin", value => options.coverageMarginPixels = value);
            return options;
        }

        static void SetString(CommandLineArguments arguments, string name, Action<string> setter)
        {
            var value = arguments.Value(name);
            if (!string.IsNullOrEmpty(value)) setter(value);
        }

        static void SetByte(CommandLineArguments arguments, string name, Action<byte> setter)
        {
            var text = arguments.Value(name);
            if (string.IsNullOrEmpty(text)) return;
            byte value;
            if (!byte.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ArgumentException(name + " wymaga liczby 0–255");
            setter(value);
        }

        static void SetInt(CommandLineArguments arguments, string name, Action<int> setter)
        {
            var text = arguments.Value(name);
            if (string.IsNullOrEmpty(text)) return;
            int value;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ArgumentException(name + " wymaga liczby całkowitej");
            setter(value);
        }

        static void SetFloat(CommandLineArguments arguments, string name, Action<float> setter)
        {
            var text = arguments.Value(name);
            if (string.IsNullOrEmpty(text)) return;
            float value;
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                throw new ArgumentException(name + " wymaga liczby z kropką dziesiętną");
            setter(value);
        }

        sealed class CommandLineArguments
        {
            readonly Dictionary<string, string> values =
                new Dictionary<string, string>(StringComparer.Ordinal);

            public static CommandLineArguments Parse(string[] arguments)
            {
                var parsed = new CommandLineArguments();
                var known = new HashSet<string>(StringComparer.Ordinal)
                {
                    "-tcSprite", "-tcMask", "-tcDir", "-tcOut", "-tcTint", "-tcLayer",
                    "-tcMinSpriteAlpha", "-tcMinMaskWeight", "-tcUnchangedDelta",
                    "-tcExpectedDelta", "-tcWarnPercent", "-tcFailPercent", "-tcMargin"
                };
                for (var index = 0; index < arguments.Length; index++)
                {
                    if (!known.Contains(arguments[index])) continue;
                    if (index + 1 >= arguments.Length ||
                        arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new ArgumentException("Brak wartości argumentu " + arguments[index]);
                    parsed.values[arguments[index]] = arguments[++index];
                }
                return parsed;
            }

            public string Value(string name)
            {
                string value;
                return values.TryGetValue(name, out value) ? value : null;
            }
        }
    }

    public static class TintCoveragePairFinder
    {
        public static List<TintCoveragePair> FindDirectory(string directory)
        {
            if (!Directory.Exists(directory))
                throw new DirectoryNotFoundException("Brak katalogu -tcDir: " + directory);
            var root = Path.GetFullPath(directory);
            var pairs = new List<TintCoveragePair>();
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var maskPath in Directory.GetFiles(root, "*.png", SearchOption.AllDirectories)
                         .OrderBy(path => path, StringComparer.Ordinal))
            {
                string spritePath;
                if (!TryFindSprite(maskPath, out spritePath)) continue;
                var key = Path.GetFullPath(spritePath) + "\n" + Path.GetFullPath(maskPath);
                if (!unique.Add(key)) continue;
                var relative = RelativePath(root, spritePath);
                pairs.Add(new TintCoveragePair(
                    RemovePngExtension(relative).Replace('\\', '/'), spritePath, maskPath));
            }
            if (pairs.Count == 0)
                throw new FileNotFoundException(
                    "Nie znaleziono par <id>.png + <id>_mask.png ani <id>_tint*.png");
            return pairs;
        }

        public static List<TintCoveragePair> FindSelection(IEnumerable<string> selectedPaths)
        {
            var selected = selectedPaths.Select(Path.GetFullPath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var directories = selected.Select(path =>
                    Directory.Exists(path) ? path : Path.GetDirectoryName(path))
                .Where(path => !string.IsNullOrEmpty(path) && Directory.Exists(path))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var pairs = new List<TintCoveragePair>();
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var directory in directories)
            {
                List<TintCoveragePair> candidates;
                try
                {
                    candidates = FindDirectory(directory);
                }
                catch (FileNotFoundException)
                {
                    continue;
                }
                foreach (var pair in candidates)
                {
                    if (!selected.Contains(Path.GetFullPath(directory)) &&
                        !selected.Contains(Path.GetFullPath(pair.SpritePath)) &&
                        !selected.Contains(Path.GetFullPath(pair.MaskPath))) continue;
                    var key = Path.GetFullPath(pair.SpritePath) + "\n" + Path.GetFullPath(pair.MaskPath);
                    if (unique.Add(key)) pairs.Add(pair);
                }
            }
            return pairs.OrderBy(pair => pair.Name, StringComparer.Ordinal).ToList();
        }

        static bool TryFindSprite(string maskPath, out string spritePath)
        {
            spritePath = null;
            var directory = Path.GetDirectoryName(maskPath) ?? "";
            var stem = Path.GetFileNameWithoutExtension(maskPath);
            var baseStem = "";
            var preservedSuffix = "";
            if (stem.EndsWith("_mask", StringComparison.OrdinalIgnoreCase))
            {
                baseStem = stem.Substring(0, stem.Length - "_mask".Length);
            }
            else
            {
                var markers = new[] { "_tint", ".tint", "-tint" };
                var markerIndex = -1;
                var markerLength = 0;
                foreach (var marker in markers)
                {
                    var found = stem.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                    if (found < 0 || markerIndex >= 0 && found >= markerIndex) continue;
                    markerIndex = found;
                    markerLength = marker.Length;
                }
                if (markerIndex < 0) return false;
                baseStem = stem.Substring(0, markerIndex);
                var suffix = stem.Substring(markerIndex + markerLength);
                if (suffix.StartsWith("@", StringComparison.Ordinal)) preservedSuffix = suffix;
            }

            var candidates = new List<string>();
            if (!string.IsNullOrEmpty(preservedSuffix))
                candidates.Add(Path.Combine(directory, baseStem + preservedSuffix + ".png"));
            candidates.Add(Path.Combine(directory, baseStem + ".png"));
            spritePath = candidates.FirstOrDefault(File.Exists);
            return spritePath != null &&
                   !string.Equals(Path.GetFullPath(spritePath), Path.GetFullPath(maskPath),
                       StringComparison.OrdinalIgnoreCase);
        }

        static string RelativePath(string root, string path)
        {
            var rootUri = new Uri(AppendSeparator(root));
            var pathUri = new Uri(Path.GetFullPath(path));
            return Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString())
                .Replace('/', Path.DirectorySeparatorChar);
        }

        static string AppendSeparator(string path)
        {
            return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? path
                : path + Path.DirectorySeparatorChar;
        }

        static string RemovePngExtension(string path)
        {
            return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? path.Substring(0, path.Length - 4)
                : path;
        }
    }

    public static class TintCoverageBatch
    {
        public static List<TintCoverageFileReport> Run(
            IEnumerable<TintCoveragePair> pairs,
            string outputDirectory,
            TintCoverageOptions options)
        {
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            if (options == null) throw new ArgumentNullException(nameof(options));
            var output = Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(output);
            var reports = new List<TintCoverageFileReport>();
            var usedStems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in pairs)
            {
                var report = AnalyzePair(pair, options);
                reports.Add(report);
                var stem = UniqueStem(SafeFileStem(pair.Name), usedStems);
                File.WriteAllText(
                    Path.Combine(output, stem + ".tintcoverage.json"),
                    JsonUtility.ToJson(report, true),
                    new UTF8Encoding(false));
                if (report.result != null && string.IsNullOrEmpty(report.error))
                    TintCoveragePreview.Write(
                        Path.Combine(output, stem + ".tintcoverage.png"),
                        pair.SpritePath,
                        report.result);
            }

            var run = new TintCoverageRunReport
            {
                generatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                files = reports.ToArray()
            };
            File.WriteAllText(
                Path.Combine(output, "wyniki.tintcoverage.json"),
                JsonUtility.ToJson(run, true),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(output, "raport.md"),
                BuildMarkdown(reports, options),
                new UTF8Encoding(false));
            return reports;
        }

        static TintCoverageFileReport AnalyzePair(TintCoveragePair pair, TintCoverageOptions options)
        {
            var report = new TintCoverageFileReport
            {
                generatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                name = pair.Name,
                spritePath = Path.GetFullPath(pair.SpritePath),
                maskPath = Path.GetFullPath(pair.MaskPath)
            };
            try
            {
                var sprite = TintCoverageImage.Load(pair.SpritePath);
                var mask = TintCoverageImage.Load(pair.MaskPath);
                report.result = TintCoverageAnalyzer.Analyze(
                    sprite.Pixels, sprite.Width, sprite.Height,
                    mask.Pixels, mask.Width, mask.Height,
                    options);
            }
            catch (Exception exception)
            {
                report.error = exception.Message;
                report.result = new TintCoverageResult
                {
                    verdict = "FAIL",
                    description = "FAIL: błąd odczytu lub analizy: " + exception.Message
                };
            }
            return report;
        }

        static string BuildMarkdown(
            List<TintCoverageFileReport> reports,
            TintCoverageOptions options)
        {
            var ordered = reports.OrderBy(report => VerdictOrder(report.result))
                .ThenByDescending(report => report.result == null ? 0f : report.result.holePercent)
                .ThenBy(report => report.name, StringComparer.Ordinal)
                .ToList();
            var builder = new StringBuilder();
            builder.AppendLine("# Raport pokrycia tintem");
            builder.AppendLine();
            builder.AppendLine("Współrzędne: piksele od lewego górnego rogu, oś Y w dół.");
            builder.AppendLine();
            builder.AppendLine("| Asset | Werdykt | Dziury | Piksele dziur | Brak wagi | Bez zmiany |");
            builder.AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (var report in ordered)
            {
                var result = report.result;
                builder.Append("| ").Append(EscapeTable(report.name))
                    .Append(" | ").Append(result == null ? "FAIL" : result.verdict)
                    .Append(" | ").Append(result == null ? "—" :
                        result.holePercent.ToString("0.00", CultureInfo.InvariantCulture) + "%")
                    .Append(" | ").Append(result == null ? 0 : result.holePixels)
                    .Append(" | ").Append(result == null ? 0 : result.missingWeightHolePixels)
                    .Append(" | ").Append(result == null ? 0 : result.unchangedTintHolePixels)
                    .AppendLine(" |");
            }

            builder.AppendLine();
            foreach (var report in ordered)
            {
                builder.Append("## ").AppendLine(report.name);
                builder.Append("- ").AppendLine(report.result == null
                    ? "FAIL: brak wyniku."
                    : report.result.description);
                if (!string.IsNullOrEmpty(report.error))
                    builder.Append("- Błąd: `").Append(report.error.Replace("`", "'")).AppendLine("`");
                if (report.result != null && report.result.clusters.Length > 0)
                {
                    builder.AppendLine("- Skupiska dziur:");
                    foreach (var cluster in report.result.clusters)
                        builder.Append("  - bbox x=").Append(cluster.xMin).Append("–").Append(cluster.xMax)
                            .Append(", y=").Append(cluster.yMin).Append("–").Append(cluster.yMax)
                            .Append(", piksele=").Append(cluster.pixels)
                            .Append(", ").Append(cluster.coveragePercent.ToString(
                                "0.00", CultureInfo.InvariantCulture)).AppendLine("% obszaru");
                }
                builder.AppendLine();
            }

            builder.Append("Progi: alfa sprite ≥").Append(options.minSpriteAlpha)
                .Append(", waga maski ≥").Append(options.minMaskWeight.ToString(
                    "0.###", CultureInfo.InvariantCulture))
                .Append(", ΔRGB bez zmiany ≤").Append(options.maxUnchangedDelta)
                .Append(", oczekiwane ΔRGB ≥").Append(options.minExpectedTintDelta)
                .Append(", WARN >").Append(options.warnHolePercent.ToString(
                    "0.###", CultureInfo.InvariantCulture)).Append("%")
                .Append(", FAIL >").Append(options.failHolePercent.ToString(
                    "0.###", CultureInfo.InvariantCulture)).Append("%")
                .Append(", margines ").Append(options.coverageMarginPixels).Append(" px")
                .Append(", warstwa `").Append(options.layer).Append("`")
                .Append(", tint `").Append(options.tintHex).AppendLine("`.");
            return builder.ToString();
        }

        static int VerdictOrder(TintCoverageResult result)
        {
            if (result == null || result.Verdict == TintCoverageVerdict.Fail) return 0;
            return result.Verdict == TintCoverageVerdict.Warn ? 1 : 2;
        }

        static string SafeFileStem(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var builder = new StringBuilder();
            foreach (var character in (name ?? "asset").Replace('/', '_').Replace('\\', '_'))
                builder.Append(invalid.Contains(character) ? '_' : character);
            return builder.Length == 0 ? "asset" : builder.ToString();
        }

        static string UniqueStem(string stem, Dictionary<string, int> used)
        {
            int count;
            if (!used.TryGetValue(stem, out count))
            {
                used[stem] = 1;
                return stem;
            }
            used[stem] = count + 1;
            return stem + "-" + (count + 1);
        }

        static string EscapeTable(string text)
        {
            return (text ?? "").Replace("|", "\\|");
        }
    }

    sealed class TintCoverageImage
    {
        public readonly int Width;
        public readonly int Height;
        public readonly byte[] Pixels;

        TintCoverageImage(int width, int height, byte[] pixels)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        public static TintCoverageImage Load(string path)
        {
            var png = File.ReadAllBytes(path);
            int width;
            int height;
            ReadDimensions(png, out width, out height);
            return new TintCoverageImage(width, height, TintPng.Decode(png, width, height));
        }

        static void ReadDimensions(byte[] png, out int width, out int height)
        {
            if (png == null || png.Length < 24 ||
                png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71 ||
                png[12] != (byte)'I' || png[13] != (byte)'H' ||
                png[14] != (byte)'D' || png[15] != (byte)'R')
                throw new InvalidDataException("Plik nie jest poprawnym PNG");
            width = ReadInt32(png, 16);
            height = ReadInt32(png, 20);
            if (width <= 0 || height <= 0)
                throw new InvalidDataException("PNG ma nieprawidłowe wymiary");
        }

        static int ReadInt32(byte[] bytes, int offset)
        {
            var value = ((uint)bytes[offset] << 24) |
                        ((uint)bytes[offset + 1] << 16) |
                        ((uint)bytes[offset + 2] << 8) |
                        bytes[offset + 3];
            if (value > int.MaxValue) throw new InvalidDataException("PNG ma zbyt duży wymiar");
            return (int)value;
        }
    }

    static class TintCoveragePreview
    {
        public static void Write(string path, string spritePath, TintCoverageResult result)
        {
            var sprite = TintCoverageImage.Load(spritePath);
            var pixels = result.tintedPixels != null &&
                         result.tintedPixels.Length == sprite.Pixels.Length
                ? (byte[])result.tintedPixels.Clone()
                : (byte[])sprite.Pixels.Clone();
            if (result.holeMask != null && result.holeMask.Length == sprite.Width * sprite.Height)
                for (var pixel = 0; pixel < result.holeMask.Length; pixel++)
                    if (result.holeMask[pixel]) Overlay(pixels, pixel * 4, 255, 24, 24, 0.82f);
            foreach (var cluster in result.clusters ?? Array.Empty<TintCoverageCluster>())
                DrawBox(pixels, sprite.Width, sprite.Height, cluster);
            if (!result.dimensionsMatch)
                DrawBox(pixels, sprite.Width, sprite.Height, new TintCoverageCluster
                {
                    xMin = 0,
                    yMin = 0,
                    xMax = sprite.Width - 1,
                    yMax = sprite.Height - 1
                });
            File.WriteAllBytes(path, TintPng.Encode(sprite.Width, sprite.Height, pixels));
        }

        static void DrawBox(
            byte[] pixels,
            int width,
            int height,
            TintCoverageCluster cluster)
        {
            for (var x = cluster.xMin; x <= cluster.xMax; x++)
            {
                Paint(pixels, width, height, x, cluster.yMin);
                Paint(pixels, width, height, x, cluster.yMax);
            }
            for (var y = cluster.yMin; y <= cluster.yMax; y++)
            {
                Paint(pixels, width, height, cluster.xMin, y);
                Paint(pixels, width, height, cluster.xMax, y);
            }
        }

        static void Paint(byte[] pixels, int width, int height, int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            var offset = (y * width + x) * 4;
            pixels[offset] = 255;
            pixels[offset + 1] = 0;
            pixels[offset + 2] = 255;
            pixels[offset + 3] = 255;
        }

        static void Overlay(
            byte[] pixels,
            int offset,
            byte red,
            byte green,
            byte blue,
            float alpha)
        {
            pixels[offset] = (byte)Math.Round(pixels[offset] * (1f - alpha) + red * alpha);
            pixels[offset + 1] =
                (byte)Math.Round(pixels[offset + 1] * (1f - alpha) + green * alpha);
            pixels[offset + 2] =
                (byte)Math.Round(pixels[offset + 2] * (1f - alpha) + blue * alpha);
            pixels[offset + 3] = Math.Max(pixels[offset + 3], (byte)220);
        }
    }

    public static class TintCoverageMenu
    {
        const string MenuPath = "Tools/Ember/Quality/Tint Coverage Check";

        [MenuItem(MenuPath)]
        public static void RunSelected()
        {
            try
            {
                var paths = Selection.objects.Select(AssetDatabase.GetAssetPath)
                    .Where(path => !string.IsNullOrEmpty(path))
                    .ToArray();
                var pairs = TintCoveragePairFinder.FindSelection(paths);
                if (pairs.Count == 0)
                    throw new InvalidOperationException(
                        "Zaznacz folder albo teksturę pary <id>.png / <id>_mask.png lub <id>_tint*.png.");
                var output = Path.GetFullPath("TintCoverageReports");
                var reports = TintCoverageBatch.Run(pairs, output, new TintCoverageOptions());
                EditorUtility.RevealInFinder(Path.Combine(output, "raport.md"));
                var failures = reports.Count(report =>
                    report.result == null || report.result.Verdict == TintCoverageVerdict.Fail);
                EditorUtility.DisplayDialog(
                    "Tint Coverage Check",
                    "Sprawdzono: " + reports.Count + "\nFAIL: " + failures + "\n" + output,
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Tint Coverage Check", exception.Message, "OK");
            }
        }

        [MenuItem(MenuPath, true)]
        static bool ValidateSelected()
        {
            return Selection.objects.Length > 0;
        }
    }
}
