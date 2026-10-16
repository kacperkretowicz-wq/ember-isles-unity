using System;
using System.Collections.Generic;
using Ember.TintMask;

namespace Ember.Quality.TintCoverage
{
    public enum TintCoverageVerdict
    {
        Pass,
        Warn,
        Fail
    }

    [Serializable]
    public sealed class TintCoverageOptions
    {
        public byte minSpriteAlpha = 16;
        public float minMaskWeight = 0.05f;
        public byte maxUnchangedDelta = 12;
        public byte minExpectedTintDelta = 24;
        public float warnHolePercent = 0.5f;
        public float failHolePercent = 2f;
        public int coverageMarginPixels;
        public string tintHex = "#FF00FF";
        public string layer = "all";
    }

    [Serializable]
    public sealed class TintCoverageCluster
    {
        public int xMin;
        public int yMin;
        public int xMax;
        public int yMax;
        public int pixels;
        public float coveragePercent;
    }

    [Serializable]
    public sealed class TintCoverageResult
    {
        public string verdict = "PASS";
        public string description;
        public bool dimensionsMatch;
        public int width;
        public int height;
        public string layer;
        public string tintHex;
        public int coveringPixels;
        public int weightedPixels;
        public int holePixels;
        public int missingWeightHolePixels;
        public int unchangedTintHolePixels;
        public float holePercent;
        public TintCoverageCluster[] clusters = Array.Empty<TintCoverageCluster>();

        [NonSerialized] public byte[] tintedPixels;
        [NonSerialized] public bool[] holeMask;
        [NonSerialized] public bool[] missingWeightMask;

        public TintCoverageVerdict Verdict
        {
            get
            {
                if (verdict == "FAIL") return TintCoverageVerdict.Fail;
                if (verdict == "WARN") return TintCoverageVerdict.Warn;
                return TintCoverageVerdict.Pass;
            }
        }
    }

    public static class TintCoverageAnalyzer
    {
        public static TintCoverageResult Analyze(
            byte[] spriteSrgb,
            int spriteWidth,
            int spriteHeight,
            byte[] maskRgba,
            int maskWidth,
            int maskHeight,
            TintCoverageOptions options = null)
        {
            options = options ?? new TintCoverageOptions();
            ValidateFrame(spriteSrgb, spriteWidth, spriteHeight, "sprite");
            ValidateFrame(maskRgba, maskWidth, maskHeight, "maska");
            ValidateOptions(options);

            var result = new TintCoverageResult
            {
                dimensionsMatch = spriteWidth == maskWidth && spriteHeight == maskHeight,
                width = spriteWidth,
                height = spriteHeight,
                layer = NormalizeLayer(options.layer),
                tintHex = options.tintHex
            };
            if (!result.dimensionsMatch)
            {
                result.verdict = "FAIL";
                result.description = "FAIL: sprite i maska mają różne wymiary (" +
                                     spriteWidth + "×" + spriteHeight + " oraz " +
                                     maskWidth + "×" + maskHeight + ").";
                return result;
            }

            var channels = SelectedChannels(result.layer);
            var isolatedMask = IsolateMask(maskRgba, channels);
            var zones = ExtremeZones(options.tintHex);
            var woodChannel = FirstSelectedChannel(channels);
            result.tintedPixels = TintBlend.ApplyTintMask(
                spriteSrgb, isolatedMask, spriteWidth, spriteHeight, zones, woodChannel, null);

            var expectedMask = FullyWeightedMask(spriteWidth, spriteHeight, woodChannel);
            var expectedTint = TintBlend.ApplyTintMask(
                spriteSrgb, expectedMask, spriteWidth, spriteHeight, zones, woodChannel, null);
            result.holeMask = new bool[spriteWidth * spriteHeight];
            result.missingWeightMask = new bool[result.holeMask.Length];

            int xMin;
            int yMin;
            int xMax;
            int yMax;
            if (!OpaqueBounds(spriteSrgb, spriteWidth, spriteHeight, options.minSpriteAlpha,
                    out xMin, out yMin, out xMax, out yMax))
            {
                result.description = "PASS: sprite nie ma pikseli o alfie objętej analizą.";
                return result;
            }

            xMin += options.coverageMarginPixels;
            yMin += options.coverageMarginPixels;
            xMax -= options.coverageMarginPixels;
            yMax -= options.coverageMarginPixels;
            if (xMin > xMax || yMin > yMax)
            {
                result.description = "PASS: margines wykluczył cały kryjący obszar sprite'a.";
                return result;
            }

            for (var y = yMin; y <= yMax; y++)
            for (var x = xMin; x <= xMax; x++)
            {
                var pixel = y * spriteWidth + x;
                var offset = pixel * 4;
                if (spriteSrgb[offset + 3] < options.minSpriteAlpha) continue;
                result.coveringPixels++;

                var weight = SelectedWeight(maskRgba, offset, channels);
                if (weight < options.minMaskWeight)
                {
                    result.holeMask[pixel] = true;
                    result.missingWeightMask[pixel] = true;
                    result.holePixels++;
                    result.missingWeightHolePixels++;
                    continue;
                }

                result.weightedPixels++;
                var expectedDelta = MaxRgbDelta(spriteSrgb, expectedTint, offset);
                var actualDelta = MaxRgbDelta(spriteSrgb, result.tintedPixels, offset);
                if (expectedDelta < options.minExpectedTintDelta ||
                    actualDelta > options.maxUnchangedDelta) continue;
                result.holeMask[pixel] = true;
                result.holePixels++;
                result.unchangedTintHolePixels++;
            }

            result.holePercent = result.coveringPixels == 0
                ? 0f
                : 100f * result.holePixels / result.coveringPixels;
            result.clusters = FindClusters(
                result.holeMask, spriteWidth, spriteHeight, result.coveringPixels);
            SetVerdictAndDescription(result, options);
            return result;
        }

        static void SetVerdictAndDescription(TintCoverageResult result, TintCoverageOptions options)
        {
            if (result.holePercent > options.failHolePercent) result.verdict = "FAIL";
            else if (result.holePercent > options.warnHolePercent) result.verdict = "WARN";
            else result.verdict = "PASS";

            if (result.holePixels == 0)
            {
                result.description = "PASS: nie wykryto nieprzebarwionych pikseli w kryjącym obszarze.";
                return;
            }

            result.description = result.verdict + ": wykryto " + result.holePixels +
                                 " nieprzebarwionych pikseli (" +
                                 result.holePercent.ToString("0.00") + "%): brak wagi " +
                                 result.missingWeightHolePixels + ", tint bliski oryginałowi " +
                                 result.unchangedTintHolePixels + ".";
        }

        static TintCoverageCluster[] FindClusters(bool[] holes, int width, int height, int coveringPixels)
        {
            var clusters = new List<TintCoverageCluster>();
            var visited = new bool[holes.Length];
            var queue = new Queue<int>();
            for (var start = 0; start < holes.Length; start++)
            {
                if (!holes[start] || visited[start]) continue;
                visited[start] = true;
                queue.Enqueue(start);
                var cluster = new TintCoverageCluster
                {
                    xMin = width,
                    yMin = height,
                    xMax = -1,
                    yMax = -1
                };
                while (queue.Count > 0)
                {
                    var index = queue.Dequeue();
                    var x = index % width;
                    var y = index / width;
                    cluster.xMin = Math.Min(cluster.xMin, x);
                    cluster.yMin = Math.Min(cluster.yMin, y);
                    cluster.xMax = Math.Max(cluster.xMax, x);
                    cluster.yMax = Math.Max(cluster.yMax, y);
                    cluster.pixels++;
                    for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var nextX = x + dx;
                        var nextY = y + dy;
                        if (nextX < 0 || nextX >= width || nextY < 0 || nextY >= height) continue;
                        var next = nextY * width + nextX;
                        if (!holes[next] || visited[next]) continue;
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
                cluster.coveragePercent = coveringPixels == 0
                    ? 0f
                    : 100f * cluster.pixels / coveringPixels;
                clusters.Add(cluster);
            }
            clusters.Sort((left, right) =>
            {
                var size = right.pixels.CompareTo(left.pixels);
                if (size != 0) return size;
                var y = left.yMin.CompareTo(right.yMin);
                return y != 0 ? y : left.xMin.CompareTo(right.xMin);
            });
            return clusters.ToArray();
        }

        static bool OpaqueBounds(
            byte[] sprite,
            int width,
            int height,
            byte alphaThreshold,
            out int xMin,
            out int yMin,
            out int xMax,
            out int yMax)
        {
            xMin = width;
            yMin = height;
            xMax = -1;
            yMax = -1;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (sprite[(y * width + x) * 4 + 3] < alphaThreshold) continue;
                xMin = Math.Min(xMin, x);
                yMin = Math.Min(yMin, y);
                xMax = Math.Max(xMax, x);
                yMax = Math.Max(yMax, y);
            }
            return xMax >= 0;
        }

        static byte[] IsolateMask(byte[] mask, bool[] channels)
        {
            var isolated = new byte[mask.Length];
            for (var offset = 0; offset < mask.Length; offset += 4)
                for (var channel = 0; channel < 4; channel++)
                    if (channels[channel]) isolated[offset + channel] = mask[offset + channel];
            return isolated;
        }

        static byte[] FullyWeightedMask(int width, int height, int channel)
        {
            var mask = new byte[width * height * 4];
            for (var offset = channel; offset < mask.Length; offset += 4) mask[offset] = 255;
            return mask;
        }

        static double[] ExtremeZones(string hex)
        {
            TintColor.RequireHex(hex);
            var red = TintColor.HexToLinearChannel(hex, 0);
            var green = TintColor.HexToLinearChannel(hex, 1);
            var blue = TintColor.HexToLinearChannel(hex, 2);
            return new[]
            {
                red, green, blue,
                red, green, blue,
                red, green, blue,
                red, green, blue
            };
        }

        static float SelectedWeight(byte[] mask, int offset, bool[] channels)
        {
            var weight = 0f;
            for (var channel = 0; channel < 4; channel++)
                if (channels[channel]) weight += mask[offset + channel] / 255f;
            return weight;
        }

        static int MaxRgbDelta(byte[] left, byte[] right, int offset)
        {
            var red = Math.Abs(left[offset] - right[offset]);
            var green = Math.Abs(left[offset + 1] - right[offset + 1]);
            var blue = Math.Abs(left[offset + 2] - right[offset + 2]);
            return Math.Max(red, Math.Max(green, blue));
        }

        static string NormalizeLayer(string layer)
        {
            if (string.IsNullOrEmpty(layer) ||
                string.Equals(layer, "all", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(layer, "wszystkie", StringComparison.OrdinalIgnoreCase))
                return "all";
            var normalized = layer.ToLowerInvariant();
            TintBlend.WeightChannel(normalized);
            return normalized;
        }

        static bool[] SelectedChannels(string layer)
        {
            var channels = new bool[4];
            if (layer == "all")
            {
                for (var channel = 0; channel < channels.Length; channel++) channels[channel] = true;
            }
            else
            {
                channels[TintBlend.WeightChannel(layer)] = true;
            }
            return channels;
        }

        static int FirstSelectedChannel(bool[] channels)
        {
            for (var channel = 0; channel < channels.Length; channel++)
                if (channels[channel]) return channel;
            return 0;
        }

        static void ValidateFrame(byte[] rgba, int width, int height, string label)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Nieprawidłowe wymiary: " + label);
            var expected = (long)width * height * 4;
            if (rgba == null || rgba.LongLength != expected)
                throw new ArgumentException("Nieprawidłowa długość RGBA: " + label);
        }

        static void ValidateOptions(TintCoverageOptions options)
        {
            if (options.minSpriteAlpha == 0)
                throw new ArgumentException("Próg alfy sprite'a musi być większy od zera");
            if (options.minMaskWeight < 0f || options.minMaskWeight > 4f)
                throw new ArgumentException("Próg wagi maski musi być w zakresie 0–4");
            if (options.warnHolePercent < 0f ||
                options.failHolePercent < options.warnHolePercent)
                throw new ArgumentException("Progi WARN/FAIL są niespójne");
            if (options.coverageMarginPixels < 0)
                throw new ArgumentException("Margines obszaru nie może być ujemny");
            TintColor.RequireHex(options.tintHex);
        }
    }
}
