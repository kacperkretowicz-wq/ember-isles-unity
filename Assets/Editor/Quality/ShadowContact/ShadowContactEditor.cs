using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.ShadowContact
{
    [Serializable]
    public sealed class ShadowContactFileReport
    {
        public int schema = 1;
        public string generatedUtc;
        public string name;
        public string spritePath;
        public string shadowPath;
        public ShadowContactResult result;
    }

    public static class ShadowContactCli
    {
        public static void Run()
        {
            var exitCode = 1;
            try
            {
                var arguments = CommandLineArguments.Parse(Environment.GetCommandLineArgs());
                var pairs = FindPairs(arguments);
                var output = arguments.Value("-scOut") ??
                             Path.Combine(Directory.GetCurrentDirectory(), "ShadowContactReports");
                var options = BuildOptions(arguments);
                var reports = ShadowContactBatch.Run(pairs, output, options);
                exitCode = reports.Any(report => report.result.Verdict == ShadowContactVerdict.Fail) ? 1 : 0;
                Debug.Log("SHADOW_CONTACT_CHECK " + (exitCode == 0 ? "PASS" : "FAIL") +
                          "; pary=" + reports.Count + "; raport=" + Path.GetFullPath(output));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }
            EditorApplication.Exit(exitCode);
        }

        static List<ShadowContactPair> FindPairs(CommandLineArguments arguments)
        {
            var directory = arguments.Value("-scDir");
            var sprite = arguments.Value("-scSprite");
            var shadow = arguments.Value("-scShadow");
            if (!string.IsNullOrEmpty(directory))
            {
                if (!string.IsNullOrEmpty(sprite) || !string.IsNullOrEmpty(shadow))
                    throw new ArgumentException("Użyj -scDir albo pary -scSprite/-scShadow, nie obu trybów");
                if (!Directory.Exists(directory))
                    throw new DirectoryNotFoundException("Brak katalogu -scDir: " + directory);
                var pairs = new List<ShadowContactPair>();
                foreach (var shadowPath in Directory.GetFiles(directory, "*_shadow.png", SearchOption.TopDirectoryOnly)
                             .OrderBy(path => path, StringComparer.Ordinal))
                {
                    var stem = Path.GetFileNameWithoutExtension(shadowPath);
                    var name = stem.Substring(0, stem.Length - "_shadow".Length);
                    var spritePath = Path.Combine(Path.GetDirectoryName(shadowPath) ?? "", name + ".png");
                    if (File.Exists(spritePath)) pairs.Add(new ShadowContactPair(name, spritePath, shadowPath));
                    else Debug.LogWarning("Brak sprite'a dla cienia: " + shadowPath);
                }
                if (pairs.Count == 0) throw new FileNotFoundException("Nie znaleziono par <nazwa>.png + <nazwa>_shadow.png");
                return pairs;
            }

            if (string.IsNullOrEmpty(sprite) || string.IsNullOrEmpty(shadow))
                throw new ArgumentException("Wymagane -scDir albo oba argumenty -scSprite i -scShadow");
            if (!File.Exists(sprite)) throw new FileNotFoundException("Brak -scSprite", sprite);
            if (!File.Exists(shadow)) throw new FileNotFoundException("Brak -scShadow", shadow);
            return new List<ShadowContactPair>
            {
                new ShadowContactPair(Path.GetFileNameWithoutExtension(sprite), sprite, shadow)
            };
        }

        static ShadowContactOptions BuildOptions(CommandLineArguments arguments)
        {
            var options = new ShadowContactOptions();
            var pivot = arguments.Value("-scPivot");
            if (!string.IsNullOrEmpty(pivot))
            {
                var parts = pivot.Split(',');
                if (parts.Length != 2 ||
                    !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ||
                    !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var y))
                    throw new ArgumentException("-scPivot wymaga postaci x,y w pikselach od lewego górnego rogu");
                options.hasPivot = true;
                options.pivot = new ShadowPixelPoint(x, y, "pivot");
            }

            var ground = arguments.Value("-scGround");
            if (!string.IsNullOrEmpty(ground)) options.groundColor = ParseColor(ground);
            return options;
        }

        static Color32 ParseColor(string value)
        {
            if (value == null || value.Length != 7 || value[0] != '#')
                throw new ArgumentException("-scGround wymaga postaci #RRGGBB");
            if (!byte.TryParse(value.Substring(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var red) ||
                !byte.TryParse(value.Substring(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var green) ||
                !byte.TryParse(value.Substring(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var blue))
                throw new ArgumentException("-scGround wymaga postaci #RRGGBB");
            return new Color32(red, green, blue, 255);
        }

        sealed class CommandLineArguments
        {
            readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);

            public static CommandLineArguments Parse(string[] arguments)
            {
                var parsed = new CommandLineArguments();
                var known = new HashSet<string>(StringComparer.Ordinal)
                {
                    "-scSprite", "-scShadow", "-scDir", "-scPivot", "-scGround", "-scOut"
                };
                for (var index = 0; index < arguments.Length; index++)
                {
                    if (!known.Contains(arguments[index])) continue;
                    if (index + 1 >= arguments.Length || arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new ArgumentException("Brak wartości argumentu " + arguments[index]);
                    parsed.values[arguments[index]] = arguments[++index];
                }
                return parsed;
            }

            public string Value(string name)
            {
                return values.TryGetValue(name, out var value) ? value : null;
            }
        }
    }

    public sealed class ShadowContactPair
    {
        public readonly string Name;
        public readonly string SpritePath;
        public readonly string ShadowPath;

        public ShadowContactPair(string name, string spritePath, string shadowPath)
        {
            Name = name;
            SpritePath = spritePath;
            ShadowPath = shadowPath;
        }
    }

    public static class ShadowContactBatch
    {
        public static List<ShadowContactFileReport> Run(
            IEnumerable<ShadowContactPair> pairs,
            string outputDirectory,
            ShadowContactOptions options)
        {
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            if (options == null) throw new ArgumentNullException(nameof(options));
            var output = Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(output);
            var reports = new List<ShadowContactFileReport>();
            foreach (var pair in pairs)
            {
                var sprite = ShadowContactImage.Load(pair.SpritePath);
                var shadow = ShadowContactImage.Load(pair.ShadowPath);
                var result = ShadowContactAnalyzer.Analyze(
                    sprite.Pixels, sprite.Width, sprite.Height,
                    shadow.Pixels, shadow.Width, shadow.Height,
                    options);
                var report = new ShadowContactFileReport
                {
                    generatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    name = pair.Name,
                    spritePath = Path.GetFullPath(pair.SpritePath),
                    shadowPath = Path.GetFullPath(pair.ShadowPath),
                    result = result
                };
                reports.Add(report);
                File.WriteAllText(
                    Path.Combine(output, pair.Name + ".shadowcheck.json"),
                    JsonUtility.ToJson(report, true),
                    new UTF8Encoding(false));
                ShadowContactPreview.Write(
                    Path.Combine(output, pair.Name + ".shadowcheck.png"),
                    sprite,
                    shadow,
                    options,
                    result);
            }
            File.WriteAllText(Path.Combine(output, "raport.md"), BuildMarkdown(reports, options), new UTF8Encoding(false));
            return reports;
        }

        static string BuildMarkdown(List<ShadowContactFileReport> reports, ShadowContactOptions options)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Raport kontroli styku cienia");
            builder.AppendLine();
            builder.AppendLine("Współrzędne: piksele od lewego górnego rogu, oś Y w dół.");
            builder.AppendLine();
            builder.AppendLine("| Asset | Werdykt | Pokrycie styku | Wyciek | ΔL* | Typowa alfa | Alfa dla progu |");
            builder.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
            foreach (var report in reports)
            {
                var result = report.result;
                builder.Append("| ").Append(EscapeTable(report.name))
                    .Append(" | ").Append(result.verdict)
                    .Append(" | ").Append(result.contactCoveragePercent.ToString("0.0", CultureInfo.InvariantCulture)).Append("%")
                    .Append(" | ").Append(result.spillPercent.ToString("0.0", CultureInfo.InvariantCulture)).Append("%")
                    .Append(" | ").Append(result.deltaLStar.ToString("0.0", CultureInfo.InvariantCulture))
                    .Append(" | ").Append(result.typicalShadowAlpha.ToString("0.000", CultureInfo.InvariantCulture))
                    .Append(" | ").Append(result.requiredAlphaForDeltaLStar.ToString("0.000", CultureInfo.InvariantCulture))
                    .AppendLine(" |");
            }
            builder.AppendLine();
            foreach (var report in reports)
            {
                builder.Append("## ").AppendLine(report.name);
                if (report.result.problems.Length == 0) builder.AppendLine("- Brak problemów.");
                else
                    foreach (var problem in report.result.problems)
                        builder.Append("- **").Append(problem.severity).Append("** `")
                            .Append(problem.code).Append("`: ").AppendLine(problem.description);
                if (report.result.spillRegions.Length > 0)
                {
                    builder.AppendLine("- Obszary wycieku:");
                    foreach (var region in report.result.spillRegions)
                        builder.Append("  - bbox x=").Append(region.xMin).Append("–").Append(region.xMax)
                            .Append(", y=").Append(region.yMin).Append("–").Append(region.yMax)
                            .Append(", ").Append(region.shadowPercent.ToString("0.0", CultureInfo.InvariantCulture))
                            .AppendLine("% powierzchni cienia");
                }
                builder.AppendLine();
            }
            builder.Append("Progi: alfa sprite ≥").Append(options.spriteAlphaThreshold)
                .Append(", alfa cienia ≥").Append(options.shadowAlphaThreshold)
                .Append(", pas styku ").Append(options.contactBandPx).Append(" px")
                .Append(", dopuszczalna luka ").Append(options.maxGapPx).Append(" px")
                .Append(", wyciek >").Append(options.maxSpillPx).Append(" px")
                .Append(", WARN >").Append(options.spillWarnPercent.ToString("0.#", CultureInfo.InvariantCulture)).Append("%")
                .Append(", FAIL >").Append(options.spillFailPercent.ToString("0.#", CultureInfo.InvariantCulture)).Append("%")
                .Append(", widoczność ΔL* ≥").Append(options.minDeltaLStar.ToString("0.#", CultureInfo.InvariantCulture))
                .AppendLine(".");
            return builder.ToString();
        }

        static string EscapeTable(string text)
        {
            return (text ?? "").Replace("|", "\\|");
        }
    }

    public sealed class ShadowContactImage
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        ShadowContactImage(int width, int height, Color32[] pixels)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        public static ShadowContactImage Load(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                    throw new InvalidDataException("Nie można odczytać PNG: " + path);
                var bottomUp = texture.GetPixels32();
                var topDown = FlipRows(bottomUp, texture.width, texture.height);
                return new ShadowContactImage(texture.width, texture.height, topDown);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public static Color32[] FlipRows(Color32[] pixels, int width, int height)
        {
            var flipped = new Color32[pixels.Length];
            for (var y = 0; y < height; y++)
                Array.Copy(pixels, y * width, flipped, (height - 1 - y) * width, width);
            return flipped;
        }
    }

    static class ShadowContactPreview
    {
        static readonly Color32 SpillColor = new Color32(255, 0, 255, 255);
        static readonly Color32 MissingColor = new Color32(255, 32, 32, 255);
        static readonly Color32 CoveredColor = new Color32(30, 220, 80, 255);

        public static void Write(
            string path,
            ShadowContactImage sprite,
            ShadowContactImage shadow,
            ShadowContactOptions options,
            ShadowContactResult result)
        {
            var width = sprite.Width;
            var height = sprite.Height;
            var preview = new Color32[width * height];
            for (var index = 0; index < preview.Length; index++) preview[index] = options.groundColor;
            Blend(preview, width, height, shadow);
            Blend(preview, width, height, sprite);

            if (result.spillMask != null && shadow.Width == width && shadow.Height == height)
                for (var index = 0; index < result.spillMask.Length; index++)
                    if (result.spillMask[index]) preview[index] = Overlay(preview[index], SpillColor, 0.72f);

            if (result.contactEvaluated != null)
                for (var x = 0; x < width; x++)
                {
                    if (!result.contactEvaluated[x]) continue;
                    var color = result.contactCovered[x] ? CoveredColor : MissingColor;
                    var y = result.contactBottomY[x];
                    for (var offset = -1; offset <= 2; offset++)
                    {
                        var markerY = y + offset;
                        if (markerY >= 0 && markerY < height) preview[markerY * width + x] = color;
                    }
                }

            if (!result.dimensionsMatch)
            {
                for (var x = 0; x < width; x++)
                {
                    preview[x] = MissingColor;
                    preview[(height - 1) * width + x] = MissingColor;
                }
                for (var y = 0; y < height; y++)
                {
                    preview[y * width] = MissingColor;
                    preview[y * width + width - 1] = MissingColor;
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels32(ShadowContactImage.FlipRows(preview, width, height));
                texture.Apply(false, false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static void Blend(Color32[] destination, int width, int height, ShadowContactImage source)
        {
            var commonWidth = Math.Min(width, source.Width);
            var commonHeight = Math.Min(height, source.Height);
            for (var y = 0; y < commonHeight; y++)
            for (var x = 0; x < commonWidth; x++)
            {
                var targetIndex = y * width + x;
                var sourcePixel = source.Pixels[y * source.Width + x];
                destination[targetIndex] = AlphaBlend(destination[targetIndex], sourcePixel);
            }
        }

        static Color32 AlphaBlend(Color32 background, Color32 foreground)
        {
            var alpha = foreground.a / 255f;
            return new Color32(
                (byte)Mathf.RoundToInt(background.r * (1f - alpha) + foreground.r * alpha),
                (byte)Mathf.RoundToInt(background.g * (1f - alpha) + foreground.g * alpha),
                (byte)Mathf.RoundToInt(background.b * (1f - alpha) + foreground.b * alpha),
                255);
        }

        static Color32 Overlay(Color32 background, Color32 foreground, float alpha)
        {
            foreground.a = (byte)Mathf.RoundToInt(255f * alpha);
            return AlphaBlend(background, foreground);
        }
    }

    public static class ShadowContactMenu
    {
        const string MenuPath = "Tools/Ember/Quality/Shadow Contact Check";

        [MenuItem(MenuPath)]
        public static void RunSelected()
        {
            try
            {
                var pairs = SelectedPairs();
                if (pairs.Count == 0)
                    throw new InvalidOperationException("Zaznacz teksturę pary <nazwa>.png / <nazwa>_shadow.png.");
                var output = Path.GetFullPath("ShadowContactReports");
                var reports = ShadowContactBatch.Run(pairs, output, new ShadowContactOptions());
                AssetDatabase.Refresh();
                EditorUtility.RevealInFinder(Path.Combine(output, "raport.md"));
                var fail = reports.Count(report => report.result.Verdict == ShadowContactVerdict.Fail);
                EditorUtility.DisplayDialog("Shadow Contact Check",
                    "Sprawdzono: " + reports.Count + "\nFAIL: " + fail + "\n" + output, "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Shadow Contact Check", exception.Message, "OK");
            }
        }

        [MenuItem(MenuPath, true)]
        static bool ValidateSelected()
        {
            return Selection.objects.OfType<Texture2D>().Any();
        }

        static List<ShadowContactPair> SelectedPairs()
        {
            var pairs = new Dictionary<string, ShadowContactPair>(StringComparer.Ordinal);
            foreach (var texture in Selection.objects.OfType<Texture2D>())
            {
                var selected = AssetDatabase.GetAssetPath(texture);
                if (string.IsNullOrEmpty(selected) || !selected.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;
                var directory = Path.GetDirectoryName(selected) ?? "";
                var stem = Path.GetFileNameWithoutExtension(selected);
                var name = stem.EndsWith("_shadow", StringComparison.Ordinal)
                    ? stem.Substring(0, stem.Length - "_shadow".Length)
                    : stem;
                var sprite = Path.Combine(directory, name + ".png").Replace('\\', '/');
                var shadow = Path.Combine(directory, name + "_shadow.png").Replace('\\', '/');
                if (!File.Exists(sprite) || !File.Exists(shadow)) continue;
                pairs[name] = new ShadowContactPair(name, sprite, shadow);
            }
            return pairs.Values.OrderBy(pair => pair.Name, StringComparer.Ordinal).ToList();
        }
    }
}
