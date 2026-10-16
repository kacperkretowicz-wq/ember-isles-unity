using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.ZoomSheet
{
    public sealed class ZoomSheetInputException : Exception
    {
        public ZoomSheetInputException(string message) : base(message)
        {
        }

        public ZoomSheetInputException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    [Serializable]
    public sealed class ZoomSheetFileReport
    {
        public int schema = 1;
        public string generatedUtc;
        public string name;
        public string sourcePath;
        public string sheetPath;
        public int sourceWidth;
        public int sourceHeight;
        public int sheetWidth;
        public int sheetHeight;
        public string verdict = "PASS";
        public string description;
        public string[] devices = Array.Empty<string>();
        public ZoomSheetOptions thresholds;
        public ZoomSheetPanel[] panels = Array.Empty<ZoomSheetPanel>();
        public ZoomSheetRegionResult[] regions = Array.Empty<ZoomSheetRegionResult>();

        public ZoomSheetVerdict Verdict => ZoomSheetVerdicts.Parse(verdict);
    }

    [Serializable]
    public sealed class ZoomSheetRegionDocument
    {
        public ZoomSheetRegion[] regions = Array.Empty<ZoomSheetRegion>();
    }

    public static class ZoomSheetRegionFile
    {
        public static ZoomSheetRegion[] Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ZoomSheetInputException("Brak ścieżki pliku regionów");
            if (!File.Exists(path))
                throw new ZoomSheetInputException("Brak pliku regionów: " + path);
            try
            {
                return Parse(File.ReadAllText(path), path);
            }
            catch (ZoomSheetInputException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw new ZoomSheetInputException(
                    "Nie można odczytać pliku regionów " + path + ": " + exception.Message,
                    exception);
            }
        }

        public static ZoomSheetRegion[] Parse(string json, string sourceName = "regiony.json")
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ZoomSheetInputException("Plik regionów jest pusty: " + sourceName);
            var text = json.Trim();
            if (text[0] == '[')
            {
                if (text[text.Length - 1] != ']')
                    throw InvalidJson(sourceName);
                text = "{\"regions\":" + text + "}";
            }
            else if (text[0] == '{')
            {
                if (text[text.Length - 1] != '}' ||
                    text.IndexOf("\"regions\"", StringComparison.Ordinal) < 0)
                    throw InvalidJson(sourceName);
            }
            else
            {
                throw InvalidJson(sourceName);
            }

            ZoomSheetRegionDocument document;
            try
            {
                document = JsonUtility.FromJson<ZoomSheetRegionDocument>(text);
            }
            catch (Exception exception)
            {
                throw new ZoomSheetInputException(
                    "Nieprawidłowy JSON regionów w " + sourceName + ": " + exception.Message,
                    exception);
            }
            if (document == null || document.regions == null)
                throw InvalidJson(sourceName);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var region in document.regions)
            {
                if (region == null || string.IsNullOrWhiteSpace(region.id))
                    throw new ZoomSheetInputException(
                        "Każdy region wymaga niepustego pola id w " + sourceName);
                if (!ids.Add(region.id))
                    throw new ZoomSheetInputException(
                        "Powtórzony identyfikator regionu „" + region.id + "” w " + sourceName);
                if (region.x < 0 || region.y < 0 || region.w <= 0 || region.h <= 0)
                    throw new ZoomSheetInputException(
                        "Region „" + region.id + "” ma nieprawidłowy prostokąt w " + sourceName);
            }
            return document.regions;
        }

        static ZoomSheetInputException InvalidJson(string sourceName)
        {
            return new ZoomSheetInputException(
                "Nieprawidłowy JSON regionów w " + sourceName +
                ". Oczekiwano tablicy albo obiektu {\"regions\":[...]}.");
        }
    }

    public static class ZoomSheetImageFile
    {
        public static ZoomSheetImage LoadPng(string path)
        {
            if (!File.Exists(path))
                throw new ZoomSheetInputException("Brak pliku PNG: " + path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                var bytes = File.ReadAllBytes(path);
                if (!ImageConversion.LoadImage(texture, bytes, false))
                    throw new ZoomSheetInputException("Nie można odczytać PNG: " + path);
                return new ZoomSheetImage(
                    texture.width,
                    texture.height,
                    FlipRows(texture.GetPixels32(), texture.width, texture.height));
            }
            catch (ZoomSheetInputException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw new ZoomSheetInputException(
                    "Nie można odczytać PNG " + path + ": " + exception.Message,
                    exception);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public static void WritePng(string path, ZoomSheetImage image)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            var texture = new Texture2D(
                image.Width,
                image.Height,
                TextureFormat.RGBA32,
                false,
                true);
            try
            {
                texture.SetPixels32(FlipRows(image.Pixels, image.Width, image.Height));
                texture.Apply(false, false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public static Color32[] FlipRows(Color32[] pixels, int width, int height)
        {
            if (pixels == null || pixels.Length != width * height)
                throw new ArgumentException("Nieprawidłowa liczba pikseli do odwrócenia");
            var flipped = new Color32[pixels.Length];
            for (var y = 0; y < height; y++)
                Array.Copy(pixels, y * width, flipped, (height - 1 - y) * width, width);
            return flipped;
        }
    }

    public static class ZoomSheetBatch
    {
        public static List<ZoomSheetFileReport> Run(
            IEnumerable<string> imagePaths,
            string outputDirectory,
            ZoomSheetRegion[] regions,
            ZoomSheetDeviceProfile[] devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options)
        {
            if (imagePaths == null) throw new ArgumentNullException(nameof(imagePaths));
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ZoomSheetInputException("Wymagany katalog -zsOut");
            regions = regions ?? Array.Empty<ZoomSheetRegion>();
            devices = devices ?? ZoomSheetDeviceProfile.Defaults();
            options = options ?? new ZoomSheetOptions();
            var paths = imagePaths.ToList();
            if (paths.Count == 0) throw new ZoomSheetInputException("Brak plików PNG do analizy");

            var output = Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(output);
            var reports = new List<ZoomSheetFileReport>();
            var usedStems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                var source = ZoomSheetImageFile.LoadPng(path);
                ValidateRegionsForImage(regions, source, path);
                var stem = UniqueStem(
                    SafeFileStem(Path.GetFileNameWithoutExtension(path)),
                    usedStems);
                var sheetPath = Path.Combine(output, stem + ".zoomsheet.png");
                var jsonPath = Path.Combine(output, stem + ".zoomsheet.json");
                var report = BuildReport(
                    path,
                    sheetPath,
                    source,
                    regions,
                    devices,
                    focus,
                    options);
                reports.Add(report);
                File.WriteAllText(
                    jsonPath,
                    JsonUtility.ToJson(report, true),
                    new UTF8Encoding(false));
            }
            File.WriteAllText(
                Path.Combine(output, "raport.md"),
                BuildMarkdown(reports),
                new UTF8Encoding(false));
            return reports;
        }

        static ZoomSheetFileReport BuildReport(
            string sourcePath,
            string sheetPath,
            ZoomSheetImage source,
            ZoomSheetRegion[] regions,
            ZoomSheetDeviceProfile[] devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options)
        {
            var analysis = ZoomSheetAnalyzer.Analyze(source, regions, devices, focus, options);
            var fullCrop = new ZoomSheetRect(0, 0, source.Width, source.Height);
            var half = ZoomSheetImaging.DownsampleBox(source, 2);
            var quarter = ZoomSheetImaging.DownsampleBox(source, 4);
            var named = new List<ZoomSheetNamedImage>
            {
                new ZoomSheetNamedImage(
                    "100%",
                    source,
                    1f,
                    ZoomSheetImaging.FrameColor(ZoomSheetVerdict.Pass),
                    fullCrop),
                new ZoomSheetNamedImage(
                    "50%",
                    half,
                    0.5f,
                    ZoomSheetImaging.FrameColor(ScaleVerdict(analysis, 50)),
                    fullCrop),
                new ZoomSheetNamedImage(
                    "25%",
                    quarter,
                    0.25f,
                    ZoomSheetImaging.FrameColor(ScaleVerdict(analysis, 25)),
                    fullCrop)
            };
            foreach (var device in devices)
            {
                var frame = ZoomSheetImaging.RenderDevice(
                    source,
                    device,
                    options.devicePanelWidth,
                    focus);
                named.Add(new ZoomSheetNamedImage(
                    device.name,
                    frame.Image,
                    (float)frame.Image.Width / frame.SourceCrop.width,
                    ZoomSheetImaging.FrameColor(DeviceVerdict(analysis, device.name)),
                    frame.SourceCrop));
            }
            var composition = ZoomSheetImaging.Compose(named, options);
            ZoomSheetImageFile.WritePng(sheetPath, composition.Image);
            var verdict = ZoomSheetVerdicts.Worst(analysis);
            return new ZoomSheetFileReport
            {
                generatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                name = Path.GetFileNameWithoutExtension(sourcePath),
                sourcePath = Path.GetFullPath(sourcePath),
                sheetPath = Path.GetFullPath(sheetPath),
                sourceWidth = source.Width,
                sourceHeight = source.Height,
                sheetWidth = composition.Image.Width,
                sheetHeight = composition.Image.Height,
                verdict = ZoomSheetVerdicts.Name(verdict),
                description = analysis.Length == 0
                    ? "PASS: arkusz utworzony; nie podano regionów ważnych detali."
                    : Summary(analysis, verdict),
                devices = devices.Select(device => device.name).ToArray(),
                thresholds = options,
                panels = composition.Panels,
                regions = analysis
            };
        }

        public static string BuildMarkdown(IList<ZoomSheetFileReport> reports)
        {
            var ordered = reports.OrderBy(report => VerdictOrder(report.Verdict))
                .ThenBy(report => report.name, StringComparer.Ordinal)
                .ToList();
            var builder = new StringBuilder();
            builder.AppendLine("# Raport ZoomSheet");
            builder.AppendLine();
            builder.AppendLine("Współrzędne: piksele od lewego górnego rogu, oś Y w dół.");
            builder.AppendLine();
            builder.AppendLine("| Zrzut | Werdykt | Wymiary źródła | Wymiary arkusza | Regiony |");
            builder.AppendLine("|---|---:|---:|---:|---:|");
            foreach (var report in ordered)
                builder.Append("| ").Append(EscapeTable(report.name))
                    .Append(" | ").Append(report.verdict)
                    .Append(" | ").Append(report.sourceWidth).Append("×").Append(report.sourceHeight)
                    .Append(" | ").Append(report.sheetWidth).Append("×").Append(report.sheetHeight)
                    .Append(" | ").Append(report.regions.Length).AppendLine(" |");
            builder.AppendLine();

            foreach (var report in ordered)
            {
                builder.Append("## ").AppendLine(report.name);
                builder.Append("- ").AppendLine(report.description);
                builder.Append("- Arkusz: `").Append(report.sheetPath.Replace("`", "'")).AppendLine("`");
                foreach (var region in report.regions)
                {
                    builder.Append("- **").Append(EscapeMarkdown(region.id)).Append("**: ")
                        .AppendLine(region.description);
                    foreach (var scale in region.scales)
                        builder.Append("  - ").AppendLine(scale.description);
                    foreach (var device in region.devices)
                        builder.Append("  - ").Append(device.verdict).Append(": ")
                            .AppendLine(device.description);
                }
                builder.AppendLine();
            }

            if (reports.Count > 0 && reports[0].thresholds != null)
            {
                var options = reports[0].thresholds;
                builder.Append("Progi: detal WARN <")
                    .Append(Percent(options.warnDetailRatio)).Append("%, FAIL <")
                    .Append(Percent(options.failDetailRatio)).Append("%; kontrast WARN <")
                    .Append(Percent(options.warnContrastRatio)).Append("%, FAIL <")
                    .Append(Percent(options.failContrastRatio)).Append("%; rozmiar WARN <")
                    .Append(Number(options.warnMinSizePoints)).Append(" pt, FAIL <")
                    .Append(Number(options.failMinSizePoints)).AppendLine(" pt.");
            }
            return builder.ToString();
        }

        static void ValidateRegionsForImage(
            ZoomSheetRegion[] regions,
            ZoomSheetImage source,
            string path)
        {
            foreach (var region in regions)
            {
                if ((long)region.x + region.w > source.Width ||
                    (long)region.y + region.h > source.Height)
                    throw new ZoomSheetInputException(
                        "Region „" + region.id + "” wykracza poza zrzut " +
                        source.Width + "×" + source.Height + ": " + path);
            }
        }

        static ZoomSheetVerdict ScaleVerdict(
            IEnumerable<ZoomSheetRegionResult> regions,
            int scalePercent)
        {
            var verdict = ZoomSheetVerdict.Pass;
            foreach (var region in regions)
            foreach (var scale in region.scales)
                if (scale.scalePercent == scalePercent)
                    verdict = ZoomSheetVerdicts.Worst(verdict, scale.Verdict);
            return verdict;
        }

        static ZoomSheetVerdict DeviceVerdict(
            IEnumerable<ZoomSheetRegionResult> regions,
            string deviceName)
        {
            var verdict = ZoomSheetVerdict.Pass;
            foreach (var region in regions)
            foreach (var device in region.devices)
                if (string.Equals(device.device, deviceName, StringComparison.Ordinal))
                    verdict = ZoomSheetVerdicts.Worst(verdict, device.Verdict);
            return verdict;
        }

        static string Summary(
            ZoomSheetRegionResult[] regions,
            ZoomSheetVerdict verdict)
        {
            var fail = regions.Count(region => region.Verdict == ZoomSheetVerdict.Fail);
            var warn = regions.Count(region => region.Verdict == ZoomSheetVerdict.Warn);
            return ZoomSheetVerdicts.Name(verdict) + ": regiony " + regions.Length +
                   ", FAIL " + fail + ", WARN " + warn + ".";
        }

        static int VerdictOrder(ZoomSheetVerdict verdict)
        {
            if (verdict == ZoomSheetVerdict.Fail) return 0;
            return verdict == ZoomSheetVerdict.Warn ? 1 : 2;
        }

        static string SafeFileStem(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var builder = new StringBuilder();
            foreach (var character in name ?? "zrzut")
                builder.Append(invalid.Contains(character) ? '_' : character);
            return builder.Length == 0 ? "zrzut" : builder.ToString();
        }

        static string UniqueStem(string stem, Dictionary<string, int> used)
        {
            int count;
            if (!used.TryGetValue(stem, out count))
            {
                used[stem] = 1;
                return stem;
            }
            count++;
            used[stem] = count;
            return stem + "-" + count;
        }

        static string EscapeTable(string text)
        {
            return (text ?? "").Replace("|", "\\|");
        }

        static string EscapeMarkdown(string text)
        {
            return (text ?? "").Replace("*", "\\*").Replace("_", "\\_");
        }

        static string Percent(float ratio)
        {
            return (ratio * 100f).ToString("0", CultureInfo.InvariantCulture);
        }

        static string Number(float value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }

    public static class ZoomSheetCli
    {
        public static void Run()
        {
            var exitCode = 2;
            try
            {
                var arguments = CommandLineArguments.Parse(Environment.GetCommandLineArgs());
                var output = arguments.Required("-zsOut");
                var images = FindImages(arguments);
                var regionsPath = arguments.Value("-zsRegions");
                var regions = string.IsNullOrEmpty(regionsPath)
                    ? Array.Empty<ZoomSheetRegion>()
                    : ZoomSheetRegionFile.Load(regionsPath);
                var devices = ParseDevices(arguments.Value("-zsDevices"));
                var focus = ParseFocus(arguments.Value("-zsFocus"));
                var options = BuildOptions(arguments);
                var reports = ZoomSheetBatch.Run(
                    images,
                    output,
                    regions,
                    devices,
                    focus,
                    options);
                exitCode = reports.Any(report => report.Verdict == ZoomSheetVerdict.Fail) ? 1 : 0;
                Debug.Log(
                    "ZOOM_SHEET " + (exitCode == 0 ? "PASS" : "FAIL") +
                    "; zrzuty=" + reports.Count +
                    "; raport=" + Path.GetFullPath(output));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 2;
            }
            EditorApplication.Exit(exitCode);
        }

        static List<string> FindImages(CommandLineArguments arguments)
        {
            var image = arguments.Value("-zsImage");
            var directory = arguments.Value("-zsDir");
            if (!string.IsNullOrEmpty(image) && !string.IsNullOrEmpty(directory))
                throw new ZoomSheetInputException(
                    "Użyj -zsImage albo -zsDir, nie obu trybów jednocześnie");
            if (!string.IsNullOrEmpty(image))
            {
                if (!File.Exists(image))
                    throw new ZoomSheetInputException("Brak pliku -zsImage: " + image);
                if (!image.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    throw new ZoomSheetInputException("-zsImage musi wskazywać plik PNG");
                return new List<string> { image };
            }
            if (string.IsNullOrEmpty(directory))
                throw new ZoomSheetInputException("Wymagany -zsImage albo -zsDir");
            if (!Directory.Exists(directory))
                throw new ZoomSheetInputException("Brak katalogu -zsDir: " + directory);
            var images = Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly)
                .Where(path => !path.EndsWith(".zoomsheet.png", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            if (images.Count == 0)
                throw new ZoomSheetInputException("Katalog -zsDir nie zawiera plików PNG");
            return images;
        }

        static ZoomSheetDeviceProfile[] ParseDevices(string value)
        {
            var defaults = ZoomSheetDeviceProfile.Defaults();
            if (string.IsNullOrWhiteSpace(value)) return defaults;
            var selected = new List<ZoomSheetDeviceProfile>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawName in value.Split(','))
            {
                var name = rawName.Trim();
                var profile = defaults.FirstOrDefault(
                    candidate => string.Equals(candidate.name, name, StringComparison.OrdinalIgnoreCase));
                if (profile == null)
                    throw new ZoomSheetInputException(
                        "Nieznany profil -zsDevices „" + name + "”. Dostępne: " +
                        string.Join(", ", defaults.Select(device => device.name)));
                if (names.Add(profile.name)) selected.Add(profile);
            }
            if (selected.Count == 0)
                throw new ZoomSheetInputException("-zsDevices nie zawiera nazwy urządzenia");
            return selected.ToArray();
        }

        static ZoomSheetFocus ParseFocus(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return default(ZoomSheetFocus);
            var parts = value.Split(',');
            int x;
            int y;
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
                throw new ZoomSheetInputException(
                    "-zsFocus wymaga postaci x,y w pikselach zrzutu");
            return new ZoomSheetFocus(x, y);
        }

        static ZoomSheetOptions BuildOptions(CommandLineArguments arguments)
        {
            var options = new ZoomSheetOptions();
            SetFloat(arguments, "-zsWarnDetail", value => options.warnDetailRatio = value);
            SetFloat(arguments, "-zsFailDetail", value => options.failDetailRatio = value);
            SetFloat(arguments, "-zsWarnContrast", value => options.warnContrastRatio = value);
            SetFloat(arguments, "-zsFailContrast", value => options.failContrastRatio = value);
            SetFloat(arguments, "-zsWarnPoints", value => options.warnMinSizePoints = value);
            SetFloat(arguments, "-zsFailPoints", value => options.failMinSizePoints = value);
            SetInt(arguments, "-zsPanelWidth", value => options.devicePanelWidth = value);
            return options;
        }

        static void SetFloat(
            CommandLineArguments arguments,
            string name,
            Action<float> setter)
        {
            var text = arguments.Value(name);
            if (string.IsNullOrEmpty(text)) return;
            float value;
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                throw new ZoomSheetInputException(name + " wymaga liczby z kropką dziesiętną");
            setter(value);
        }

        static void SetInt(
            CommandLineArguments arguments,
            string name,
            Action<int> setter)
        {
            var text = arguments.Value(name);
            if (string.IsNullOrEmpty(text)) return;
            int value;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ZoomSheetInputException(name + " wymaga liczby całkowitej");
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
                    "-zsImage", "-zsDir", "-zsOut", "-zsRegions", "-zsFocus", "-zsDevices",
                    "-zsWarnDetail", "-zsFailDetail", "-zsWarnContrast", "-zsFailContrast",
                    "-zsWarnPoints", "-zsFailPoints", "-zsPanelWidth"
                };
                for (var index = 0; index < arguments.Length; index++)
                {
                    if (!known.Contains(arguments[index])) continue;
                    if (index + 1 >= arguments.Length ||
                        arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new ZoomSheetInputException(
                            "Brak wartości argumentu " + arguments[index]);
                    parsed.values[arguments[index]] = arguments[++index];
                }
                return parsed;
            }

            public string Value(string name)
            {
                string value;
                return values.TryGetValue(name, out value) ? value : null;
            }

            public string Required(string name)
            {
                var value = Value(name);
                if (string.IsNullOrWhiteSpace(value))
                    throw new ZoomSheetInputException("Wymagany argument " + name);
                return value;
            }
        }
    }

    public static class ZoomSheetMenu
    {
        const string MenuPath = "Tools/Ember/Quality/Zoom Sheet";

        [MenuItem(MenuPath)]
        public static void Run()
        {
            var imagePath = EditorUtility.OpenFilePanel("Wybierz zrzut PNG", "", "png");
            if (string.IsNullOrEmpty(imagePath)) return;
            var defaultDirectory = Path.GetDirectoryName(imagePath) ?? "";
            var output = EditorUtility.OpenFolderPanel(
                "Wybierz katalog wyników ZoomSheet",
                defaultDirectory,
                "ZoomSheetReports");
            if (string.IsNullOrEmpty(output)) return;
            try
            {
                var reports = ZoomSheetBatch.Run(
                    new[] { imagePath },
                    output,
                    Array.Empty<ZoomSheetRegion>(),
                    ZoomSheetDeviceProfile.Defaults(),
                    default(ZoomSheetFocus),
                    new ZoomSheetOptions());
                EditorUtility.RevealInFinder(reports[0].sheetPath);
                EditorUtility.DisplayDialog(
                    "Zoom Sheet",
                    reports[0].description + "\n" + reports[0].sheetPath,
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Zoom Sheet", exception.Message, "OK");
            }
        }
    }
}
