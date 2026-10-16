using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember.Quality.ShadowContact
{
    public enum ShadowContactVerdict
    {
        Pass,
        Warn,
        Fail
    }

    [Serializable]
    public struct ShadowPixelPoint
    {
        public string label;
        public int x;
        public int y;

        public ShadowPixelPoint(int x, int y, string label = null)
        {
            this.x = x;
            this.y = y;
            this.label = label;
        }
    }

    [Serializable]
    public struct ShadowIgnoreRange
    {
        public int xFrom;
        public int xTo;

        public ShadowIgnoreRange(int xFrom, int xTo)
        {
            this.xFrom = xFrom;
            this.xTo = xTo;
        }
    }

    [Serializable]
    public sealed class ShadowContactOptions
    {
        // Średnia niezasłoniętej trawy z makieta-v3-start.png, ROI (12,800)-(124,950).
        public static readonly Color32 DefaultGroundColor = new Color32(172, 210, 118, 255);

        public byte spriteAlphaThreshold = 128;
        public byte shadowAlphaThreshold = 23;
        public int contactBandPx = 6;
        public int maxGapPx = 4;
        public int maxBottomJumpPx = 10;
        public int maxSpillPx = 24;
        public float spillWarnPercent = 8f;
        public float spillFailPercent = 20f;
        public float minDeltaLStar = 8f;
        public Color32 groundColor = DefaultGroundColor;
        public ShadowPixelPoint[] contactPoints = Array.Empty<ShadowPixelPoint>();
        public ShadowIgnoreRange[] ignoredXRanges = Array.Empty<ShadowIgnoreRange>();
        public bool hasPivot;
        public ShadowPixelPoint pivot;
    }

    [Serializable]
    public sealed class ShadowContactIssue
    {
        public string severity;
        public string code;
        public string description;

        public ShadowContactIssue(string severity, string code, string description)
        {
            this.severity = severity;
            this.code = code;
            this.description = description;
        }
    }

    [Serializable]
    public sealed class ShadowContactGap
    {
        public int xFrom;
        public int xTo;
        public int bottomYMin;
        public int bottomYMax;
    }

    [Serializable]
    public sealed class ShadowSpillRegion
    {
        public int xMin;
        public int yMin;
        public int xMax;
        public int yMax;
        public int pixels;
        public float shadowPercent;
    }

    [Serializable]
    public sealed class ShadowContactResult
    {
        public string verdict = "PASS";
        public ShadowContactIssue[] problems = Array.Empty<ShadowContactIssue>();
        public ShadowContactGap[] contactGaps = Array.Empty<ShadowContactGap>();
        public ShadowSpillRegion[] spillRegions = Array.Empty<ShadowSpillRegion>();
        public bool dimensionsMatch;
        public float contactCoveragePercent;
        public float spillPercent;
        public float deltaLStar;
        public float typicalShadowAlpha;
        public float requiredAlphaForDeltaLStar;
        public int evaluatedContactColumns;
        public int coveredContactColumns;
        public int shadowPixels;
        public int spillPixels;

        [NonSerialized] public bool[] contactEvaluated;
        [NonSerialized] public bool[] contactCovered;
        [NonSerialized] public int[] contactBottomY;
        [NonSerialized] public bool[] spillMask;

        public ShadowContactVerdict Verdict
        {
            get
            {
                if (verdict == "FAIL") return ShadowContactVerdict.Fail;
                if (verdict == "WARN") return ShadowContactVerdict.Warn;
                return ShadowContactVerdict.Pass;
            }
        }
    }

    public static class ShadowContactAnalyzer
    {
        const double InfiniteDistance = 1e20;

        public static ShadowContactResult Analyze(
            Color32[] spritePixels,
            int spriteWidth,
            int spriteHeight,
            Color32[] shadowPixels,
            int shadowWidth,
            int shadowHeight,
            ShadowContactOptions options = null)
        {
            options = options ?? new ShadowContactOptions();
            ValidateInput(spritePixels, spriteWidth, spriteHeight, "sprite");
            ValidateInput(shadowPixels, shadowWidth, shadowHeight, "cień");
            ValidateOptions(options);

            var result = new ShadowContactResult
            {
                dimensionsMatch = spriteWidth == shadowWidth && spriteHeight == shadowHeight
            };
            var issues = new List<ShadowContactIssue>();
            if (!result.dimensionsMatch)
            {
                AddIssue(issues, result, ShadowContactVerdict.Fail, "DIMENSIONS",
                    "różne wymiary sprite/cień: sprite " + spriteWidth + "×" + spriteHeight +
                    " px, cień " + shadowWidth + "×" + shadowHeight + " px");
                result.problems = issues.ToArray();
                return result;
            }

            var width = spriteWidth;
            var height = spriteHeight;
            result.contactEvaluated = new bool[width];
            result.contactCovered = new bool[width];
            result.contactBottomY = new int[width];
            for (var x = 0; x < width; x++) result.contactBottomY[x] = -1;

            AnalyzeContact(spritePixels, shadowPixels, width, height, options, result, issues);
            AnalyzePivot(shadowPixels, width, height, options, result, issues);
            AnalyzeSpill(spritePixels, shadowPixels, width, height, options, result, issues);
            AnalyzeVisibility(shadowPixels, width, height, options, result, issues);

            result.problems = issues.ToArray();
            return result;
        }

        static void AnalyzeContact(
            Color32[] sprite,
            Color32[] shadow,
            int width,
            int height,
            ShadowContactOptions options,
            ShadowContactResult result,
            List<ShadowContactIssue> issues)
        {
            var gaps = new List<ShadowContactGap>();
            var runStart = -1;
            var runYMin = int.MaxValue;
            var runYMax = int.MinValue;
            var previousBottom = -1;

            for (var x = 0; x <= width; x++)
            {
                var evaluated = false;
                var covered = false;
                var bottom = -1;
                if (x < width && !IsIgnored(x, options.ignoredXRanges))
                {
                    bottom = FindBottom(sprite, width, height, x, options.spriteAlphaThreshold);
                    if (bottom >= 0)
                    {
                        evaluated = true;
                        covered = FindContactAlpha(shadow, width, height, x, bottom, options.contactBandPx) >=
                                  options.shadowAlphaThreshold;
                        result.contactEvaluated[x] = true;
                        result.contactCovered[x] = covered;
                        result.contactBottomY[x] = bottom;
                        result.evaluatedContactColumns++;
                        if (covered) result.coveredContactColumns++;
                    }
                }

                if (evaluated && !covered)
                {
                    if (runStart >= 0 && Math.Abs(bottom - previousBottom) > options.maxBottomJumpPx)
                    {
                        RecordGap(gaps, issues, result, runStart, x - 1, runYMin, runYMax, options.maxGapPx);
                        runStart = -1;
                        runYMin = int.MaxValue;
                        runYMax = int.MinValue;
                    }
                    if (runStart < 0) runStart = x;
                    runYMin = Math.Min(runYMin, bottom);
                    runYMax = Math.Max(runYMax, bottom);
                    previousBottom = bottom;
                    continue;
                }

                if (runStart < 0) continue;
                RecordGap(gaps, issues, result, runStart, x - 1, runYMin, runYMax, options.maxGapPx);
                runStart = -1;
                runYMin = int.MaxValue;
                runYMax = int.MinValue;
                previousBottom = -1;
            }

            result.contactGaps = gaps.ToArray();
            result.contactCoveragePercent = result.evaluatedContactColumns == 0
                ? 0f
                : 100f * result.coveredContactColumns / result.evaluatedContactColumns;
            if (result.evaluatedContactColumns == 0)
                AddIssue(issues, result, ShadowContactVerdict.Fail, "NO_SILHOUETTE",
                    "sprite nie ma pikseli o alfie wymaganej do wyznaczenia styku");

            foreach (var point in options.contactPoints ?? Array.Empty<ShadowPixelPoint>())
            {
                var alpha = PointContactAlpha(shadow, width, height, point, options.contactBandPx);
                if (alpha >= options.shadowAlphaThreshold) continue;
                var label = string.IsNullOrEmpty(point.label) ? "" : " „" + point.label + "”";
                AddIssue(issues, result, ShadowContactVerdict.Fail, "CONTACT_POINT",
                    "jawny punkt styku" + label + " bez cienia: x=" + point.x + ", y=" + point.y +
                    ", alfa " + alpha + "/255");
            }
        }

        static void RecordGap(
            List<ShadowContactGap> gaps,
            List<ShadowContactIssue> issues,
            ShadowContactResult result,
            int runStart,
            int runEnd,
            int runYMin,
            int runYMax,
            int maxGapPx)
        {
            if (runEnd - runStart + 1 <= maxGapPx) return;
            var gap = new ShadowContactGap
            {
                xFrom = runStart,
                xTo = runEnd,
                bottomYMin = runYMin,
                bottomYMax = runYMax
            };
            gaps.Add(gap);
            var yText = runYMin == runYMax
                ? "spód y=" + runYMin
                : "spód y≈" + runYMin + "–" + runYMax;
            AddIssue(issues, result, ShadowContactVerdict.Fail, "CONTACT_GAP",
                "brak cienia pod spodem obiektu: x=" + runStart + "–" + runEnd +
                ", " + yText + " (obiekt wisi)");
        }

        static void AnalyzePivot(
            Color32[] shadow,
            int width,
            int height,
            ShadowContactOptions options,
            ShadowContactResult result,
            List<ShadowContactIssue> issues)
        {
            if (!options.hasPivot) return;
            var point = options.pivot;
            var alpha = point.x >= 0 && point.x < width && point.y >= 0 && point.y < height
                ? shadow[point.y * width + point.x].a
                : 0;
            if (alpha >= options.shadowAlphaThreshold) return;
            AddIssue(issues, result, ShadowContactVerdict.Fail, "PIVOT_OUTSIDE_SHADOW",
                "pivot nie leży w cieniu: x=" + point.x + ", y=" + point.y + ", alfa " + alpha + "/255");
        }

        static void AnalyzeSpill(
            Color32[] sprite,
            Color32[] shadow,
            int width,
            int height,
            ShadowContactOptions options,
            ShadowContactResult result,
            List<ShadowContactIssue> issues)
        {
            var distanceSquared = SquaredDistanceTransform(sprite, width, height, options.spriteAlphaThreshold);
            var maxSquared = options.maxSpillPx * options.maxSpillPx;
            var spill = new bool[width * height];
            for (var i = 0; i < shadow.Length; i++)
            {
                if (shadow[i].a < options.shadowAlphaThreshold) continue;
                result.shadowPixels++;
                if (distanceSquared[i] <= maxSquared) continue;
                spill[i] = true;
                result.spillPixels++;
            }
            result.spillMask = spill;
            result.spillPercent = result.shadowPixels == 0 ? 0f : 100f * result.spillPixels / result.shadowPixels;
            result.spillRegions = FindSpillRegions(spill, width, height, result.shadowPixels);

            if (result.spillPercent > options.spillFailPercent)
                AddIssue(issues, result, ShadowContactVerdict.Fail, "SHADOW_SPILL",
                    "wyciek cienia " + FormatPercent(result.spillPercent) + "% powierzchni cienia, limit FAIL " +
                    FormatPercent(options.spillFailPercent) + "%");
            else if (result.spillPercent > options.spillWarnPercent)
                AddIssue(issues, result, ShadowContactVerdict.Warn, "SHADOW_SPILL",
                    "wyciek cienia " + FormatPercent(result.spillPercent) + "% powierzchni cienia, próg WARN " +
                    FormatPercent(options.spillWarnPercent) + "%");
        }

        static void AnalyzeVisibility(
            Color32[] shadow,
            int width,
            int height,
            ShadowContactOptions options,
            ShadowContactResult result,
            List<ShadowContactIssue> issues)
        {
            var samples = new List<Color32>();
            for (var x = 0; x < width; x++)
            {
                if (!result.contactEvaluated[x] || !result.contactCovered[x]) continue;
                var bottom = result.contactBottomY[x];
                var best = default(Color32);
                for (var y = bottom; y <= Math.Min(height - 1, bottom + options.contactBandPx); y++)
                {
                    var pixel = shadow[y * width + x];
                    if (pixel.a > best.a) best = pixel;
                }
                if (best.a > 0) samples.Add(best);
            }

            if (samples.Count == 0)
            {
                result.typicalShadowAlpha = 0f;
                result.deltaLStar = 0f;
                result.requiredAlphaForDeltaLStar = 1f;
                AddIssue(issues, result, ShadowContactVerdict.Fail, "INVISIBLE_SHADOW",
                    "cień niewidoczny: brak próbek cienia w strefie styku");
                return;
            }

            samples.Sort((left, right) => left.a.CompareTo(right.a));
            var typicalAlphaByte = samples[samples.Count / 2].a;
            var colorSamples = samples.FindAll(pixel => pixel.a == typicalAlphaByte);
            var shadowColor = MedianColor(colorSamples.Count == 0 ? samples : colorSamples);
            result.typicalShadowAlpha = typicalAlphaByte / 255f;
            result.deltaLStar = (float)DeltaLStar(options.groundColor, shadowColor, result.typicalShadowAlpha);
            result.requiredAlphaForDeltaLStar =
                (float)RequiredAlpha(options.groundColor, shadowColor, options.minDeltaLStar);

            if (result.deltaLStar < options.minDeltaLStar)
                AddIssue(issues, result, ShadowContactVerdict.Fail, "INVISIBLE_SHADOW",
                    "cień niewidoczny: ΔL*=" + result.deltaLStar.ToString("0.0") +
                    " przy typowej alfie " + result.typicalShadowAlpha.ToString("0.000") +
                    "; próg " + options.minDeltaLStar.ToString("0.0") +
                    ", potrzebna alfa ≈" + result.requiredAlphaForDeltaLStar.ToString("0.000") +
                    " (do decyzji Kacpra)");
        }

        static ShadowSpillRegion[] FindSpillRegions(bool[] spill, int width, int height, int shadowPixels)
        {
            var regions = new List<ShadowSpillRegion>();
            var visited = new bool[spill.Length];
            var queue = new Queue<int>();
            for (var start = 0; start < spill.Length; start++)
            {
                if (!spill[start] || visited[start]) continue;
                visited[start] = true;
                queue.Enqueue(start);
                var xMin = width;
                var xMax = -1;
                var yMin = height;
                var yMax = -1;
                var pixels = 0;
                while (queue.Count > 0)
                {
                    var index = queue.Dequeue();
                    var x = index % width;
                    var y = index / width;
                    xMin = Math.Min(xMin, x);
                    xMax = Math.Max(xMax, x);
                    yMin = Math.Min(yMin, y);
                    yMax = Math.Max(yMax, y);
                    pixels++;
                    for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var nx = x + dx;
                        var ny = y + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        var next = ny * width + nx;
                        if (!spill[next] || visited[next]) continue;
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
                regions.Add(new ShadowSpillRegion
                {
                    xMin = xMin,
                    xMax = xMax,
                    yMin = yMin,
                    yMax = yMax,
                    pixels = pixels,
                    shadowPercent = shadowPixels == 0 ? 0f : 100f * pixels / shadowPixels
                });
            }
            regions.Sort((left, right) =>
            {
                var size = right.pixels.CompareTo(left.pixels);
                if (size != 0) return size;
                var y = left.yMin.CompareTo(right.yMin);
                return y != 0 ? y : left.xMin.CompareTo(right.xMin);
            });
            return regions.ToArray();
        }

        static double[] SquaredDistanceTransform(Color32[] sprite, int width, int height, byte alphaThreshold)
        {
            var firstPass = new double[width * height];
            var source = new double[Math.Max(width, height)];
            var transformed = new double[Math.Max(width, height)];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                    source[x] = sprite[y * width + x].a >= alphaThreshold ? 0d : InfiniteDistance;
                TransformLine(source, transformed, width);
                for (var x = 0; x < width; x++) firstPass[y * width + x] = transformed[x];
            }

            var result = new double[width * height];
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++) source[y] = firstPass[y * width + x];
                TransformLine(source, transformed, height);
                for (var y = 0; y < height; y++) result[y * width + x] = transformed[y];
            }
            return result;
        }

        // Dokładna transformata odległości euklidesowej 1D, dolna obwiednia parabol.
        static void TransformLine(double[] source, double[] destination, int length)
        {
            var sites = new int[length];
            var boundaries = new double[length + 1];
            var count = 0;
            for (var q = 0; q < length; q++)
            {
                if (source[q] >= InfiniteDistance) continue;
                var boundary = double.NegativeInfinity;
                while (count > 0)
                {
                    var previous = sites[count - 1];
                    boundary = ((source[q] + q * q) - (source[previous] + previous * previous)) /
                               (2d * q - 2d * previous);
                    if (boundary > boundaries[count - 1]) break;
                    count--;
                }
                sites[count] = q;
                boundaries[count] = count == 0 ? double.NegativeInfinity : boundary;
                count++;
                boundaries[count] = double.PositiveInfinity;
            }

            if (count == 0)
            {
                for (var q = 0; q < length; q++) destination[q] = InfiniteDistance;
                return;
            }
            var site = 0;
            for (var q = 0; q < length; q++)
            {
                while (site + 1 < count && boundaries[site + 1] < q) site++;
                var delta = q - sites[site];
                destination[q] = delta * delta + source[sites[site]];
            }
        }

        static int FindBottom(Color32[] pixels, int width, int height, int x, byte threshold)
        {
            for (var y = height - 1; y >= 0; y--)
                if (pixels[y * width + x].a >= threshold) return y;
            return -1;
        }

        static byte FindContactAlpha(Color32[] pixels, int width, int height, int x, int y, int band)
        {
            byte alpha = 0;
            for (var sampleY = y; sampleY <= Math.Min(height - 1, y + band); sampleY++)
                alpha = Math.Max(alpha, pixels[sampleY * width + x].a);
            return alpha;
        }

        static byte PointContactAlpha(
            Color32[] pixels,
            int width,
            int height,
            ShadowPixelPoint point,
            int band)
        {
            if (point.x < 0 || point.x >= width || point.y < 0 || point.y >= height) return 0;
            return FindContactAlpha(pixels, width, height, point.x, point.y, band);
        }

        static bool IsIgnored(int x, ShadowIgnoreRange[] ranges)
        {
            foreach (var range in ranges ?? Array.Empty<ShadowIgnoreRange>())
                if (x >= Math.Min(range.xFrom, range.xTo) && x <= Math.Max(range.xFrom, range.xTo))
                    return true;
            return false;
        }

        static Color32 MedianColor(List<Color32> samples)
        {
            var red = new List<byte>(samples.Count);
            var green = new List<byte>(samples.Count);
            var blue = new List<byte>(samples.Count);
            foreach (var pixel in samples)
            {
                red.Add(pixel.r);
                green.Add(pixel.g);
                blue.Add(pixel.b);
            }
            red.Sort();
            green.Sort();
            blue.Sort();
            var middle = samples.Count / 2;
            return new Color32(red[middle], green[middle], blue[middle], 255);
        }

        static double DeltaLStar(Color32 ground, Color32 shadow, double alpha)
        {
            var groundLinear = LinearRgb(ground);
            var shadowLinear = LinearRgb(shadow);
            var blended = new[]
            {
                groundLinear[0] * (1d - alpha) + shadowLinear[0] * alpha,
                groundLinear[1] * (1d - alpha) + shadowLinear[1] * alpha,
                groundLinear[2] * (1d - alpha) + shadowLinear[2] * alpha
            };
            return Math.Abs(LStar(groundLinear) - LStar(blended));
        }

        static double RequiredAlpha(Color32 ground, Color32 shadow, double minimumDelta)
        {
            if (minimumDelta <= 0) return 0;
            if (DeltaLStar(ground, shadow, 1d) < minimumDelta) return 1d;
            var low = 0d;
            var high = 1d;
            for (var i = 0; i < 24; i++)
            {
                var middle = (low + high) * 0.5d;
                if (DeltaLStar(ground, shadow, middle) < minimumDelta) low = middle;
                else high = middle;
            }
            return high;
        }

        static double[] LinearRgb(Color32 color)
        {
            return new[]
            {
                SrgbToLinear(color.r / 255d),
                SrgbToLinear(color.g / 255d),
                SrgbToLinear(color.b / 255d)
            };
        }

        static double SrgbToLinear(double channel)
        {
            return channel <= 0.04045
                ? channel / 12.92
                : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        static double LStar(double[] linearRgb)
        {
            var y = 0.2126 * linearRgb[0] + 0.7152 * linearRgb[1] + 0.0722 * linearRgb[2];
            const double epsilon = 216d / 24389d;
            const double kappa = 24389d / 27d;
            return y > epsilon ? 116d * Math.Pow(y, 1d / 3d) - 16d : kappa * y;
        }

        static void AddIssue(
            List<ShadowContactIssue> issues,
            ShadowContactResult result,
            ShadowContactVerdict severity,
            string code,
            string description)
        {
            var name = severity == ShadowContactVerdict.Fail ? "FAIL" :
                severity == ShadowContactVerdict.Warn ? "WARN" : "PASS";
            issues.Add(new ShadowContactIssue(name, code, description));
            if (severity == ShadowContactVerdict.Fail ||
                severity == ShadowContactVerdict.Warn && result.verdict == "PASS")
                result.verdict = name;
        }

        static void ValidateInput(Color32[] pixels, int width, int height, string label)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Nieprawidłowe wymiary: " + label);
            if (pixels == null || pixels.Length != width * height)
                throw new ArgumentException("Nieprawidłowa liczba pikseli: " + label);
        }

        static void ValidateOptions(ShadowContactOptions options)
        {
            if (options.spriteAlphaThreshold == 0 || options.shadowAlphaThreshold == 0)
                throw new ArgumentException("Progi alfa muszą być większe od zera");
            if (options.contactBandPx < 0 || options.maxGapPx < 0 ||
                options.maxBottomJumpPx < 0 || options.maxSpillPx < 0)
                throw new ArgumentException("Odległości i długości nie mogą być ujemne");
            if (options.spillWarnPercent < 0 || options.spillFailPercent < options.spillWarnPercent)
                throw new ArgumentException("Progi wycieku są niespójne");
            if (options.minDeltaLStar < 0) throw new ArgumentException("Próg ΔL* nie może być ujemny");
        }

        static string FormatPercent(float value)
        {
            return value.ToString("0.0");
        }
    }
}
