using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Ember.Quality.ZoomSheet
{
    public static class ZoomSheetAnalyzer
    {
        public static ZoomSheetRegionResult[] Analyze(
            byte[] rgba,
            int width,
            int height,
            IEnumerable<ZoomSheetRegion> regions,
            IEnumerable<ZoomSheetDeviceProfile> devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options = null)
        {
            return Analyze(
                ZoomSheetImage.FromRgba(rgba, width, height),
                regions,
                devices,
                focus,
                options);
        }

        public static ZoomSheetRegionResult[] Analyze(
            Color32[] pixels,
            int width,
            int height,
            IEnumerable<ZoomSheetRegion> regions,
            IEnumerable<ZoomSheetDeviceProfile> devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options = null)
        {
            return Analyze(
                new ZoomSheetImage(width, height, pixels),
                regions,
                devices,
                focus,
                options);
        }

        public static ZoomSheetRegionResult[] Analyze(
            ZoomSheetImage source,
            IEnumerable<ZoomSheetRegion> regions,
            IEnumerable<ZoomSheetDeviceProfile> devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            options = options ?? new ZoomSheetOptions();
            ValidateOptions(options);
            var deviceList = devices == null
                ? new List<ZoomSheetDeviceProfile>()
                : new List<ZoomSheetDeviceProfile>(devices);
            var results = new List<ZoomSheetRegionResult>();
            if (regions == null) return results.ToArray();
            foreach (var region in regions)
            {
                ValidateRegion(region, source.Width, source.Height);
                results.Add(AnalyzeRegion(source, region, deviceList, focus, options));
            }
            return results.ToArray();
        }

        static ZoomSheetRegionResult AnalyzeRegion(
            ZoomSheetImage source,
            ZoomSheetRegion region,
            List<ZoomSheetDeviceProfile> devices,
            ZoomSheetFocus focus,
            ZoomSheetOptions options)
        {
            var scales = new[]
            {
                AnalyzeScale(source, region, 2, 50, options),
                AnalyzeScale(source, region, 4, 25, options)
            };
            var deviceResults = new ZoomSheetDeviceResult[devices.Count];
            for (var index = 0; index < devices.Count; index++)
                deviceResults[index] = AnalyzeDevice(
                    source.Width,
                    source.Height,
                    region,
                    devices[index],
                    focus,
                    options);

            var verdict = ZoomSheetVerdict.Pass;
            foreach (var scale in scales) verdict = ZoomSheetVerdicts.Worst(verdict, scale.Verdict);
            foreach (var device in deviceResults) verdict = ZoomSheetVerdicts.Worst(verdict, device.Verdict);
            var worstScale = scales[0].preservedDetailRatio <= scales[1].preservedDetailRatio
                ? scales[0]
                : scales[1];
            var description = region.id + ": przy " + worstScale.scalePercent + "% zostaje " +
                              Percent(worstScale.preservedDetailRatio) + "% detalu — " +
                              ReadabilityWord(worstScale.Verdict);
            if (verdict == ZoomSheetVerdict.Fail &&
                worstScale.Verdict != ZoomSheetVerdict.Fail)
                description = region.id + ": FAIL — detal jest zasłonięty lub zbyt mały na urządzeniu.";
            else if (verdict == ZoomSheetVerdict.Warn &&
                     worstScale.Verdict == ZoomSheetVerdict.Pass)
                description = region.id + ": WARN — detal ma mały rozmiar na urządzeniu.";

            return new ZoomSheetRegionResult
            {
                id = region.id,
                sourceRect = region.Rect,
                verdict = ZoomSheetVerdicts.Name(verdict),
                description = description,
                scales = scales,
                devices = deviceResults
            };
        }

        static ZoomSheetScaleResult AnalyzeScale(
            ZoomSheetImage source,
            ZoomSheetRegion region,
            int divisor,
            int percent,
            ZoomSheetOptions options)
        {
            var original = Extract(source, region.Rect);
            var reduced = ZoomSheetImaging.DownsampleBox(original, divisor);
            var restored = ZoomSheetImaging.ResizeBilinear(
                reduced,
                new ZoomSheetRect(0, 0, reduced.Width, reduced.Height),
                original.Width,
                original.Height);
            var originalEnergy = EdgeEnergy(original);
            var restoredEnergy = EdgeEnergy(restored);
            var originalContrast = Contrast(original);
            var restoredContrast = Contrast(restored);
            var edgeRatio = Ratio(restoredEnergy, originalEnergy);
            var contrastRatio = Ratio(restoredContrast, originalContrast);
            var detailRatio = Math.Min(edgeRatio, contrastRatio);

            var verdict = ZoomSheetVerdict.Pass;
            if (edgeRatio < options.failDetailRatio ||
                contrastRatio < options.failContrastRatio)
                verdict = ZoomSheetVerdict.Fail;
            else if (edgeRatio < options.warnDetailRatio ||
                     contrastRatio < options.warnContrastRatio)
                verdict = ZoomSheetVerdict.Warn;

            return new ZoomSheetScaleResult
            {
                scalePercent = percent,
                verdict = ZoomSheetVerdicts.Name(verdict),
                edgeEnergyOriginal = (float)originalEnergy,
                edgeEnergyRestored = (float)restoredEnergy,
                edgeRatio = edgeRatio,
                contrastOriginal = (float)originalContrast,
                contrastRestored = (float)restoredContrast,
                contrastRatio = contrastRatio,
                preservedDetailRatio = detailRatio,
                description = region.id + ": przy " + percent + "% zostaje " +
                              Percent(detailRatio) + "% detalu (krawędzie " +
                              Percent(edgeRatio) + "%, kontrast " + Percent(contrastRatio) +
                              "%) — " + ReadabilityWord(verdict)
            };
        }

        static ZoomSheetDeviceResult AnalyzeDevice(
            int sourceWidth,
            int sourceHeight,
            ZoomSheetRegion region,
            ZoomSheetDeviceProfile device,
            ZoomSheetFocus focus,
            ZoomSheetOptions options)
        {
            var crop = ZoomSheetImaging.CalculateDeviceCrop(sourceWidth, sourceHeight, device, focus);
            var scaleX = (float)device.width / crop.width;
            var scaleY = (float)device.height / crop.height;
            var mapped = new ZoomSheetFloatRect(
                (region.x - crop.x) * scaleX,
                (region.y - crop.y) * scaleY,
                region.w * scaleX,
                region.h * scaleY);
            var screen = new ZoomSheetFloatRect(0, 0, device.width, device.height);
            var safe = new ZoomSheetFloatRect(
                0,
                device.safeTop,
                device.width,
                device.height - device.safeTop - device.safeBottom);
            var hudHeight = device.height * device.hudFraction;
            var topHud = new ZoomSheetFloatRect(0, 0, device.width, hudHeight);
            var bottomHud = new ZoomSheetFloatRect(
                0,
                device.height - hudHeight,
                device.width,
                hudHeight);
            var cutout = new ZoomSheetFloatRect(
                device.width * 0.33f,
                0,
                device.width * 0.34f,
                device.cutoutHeight);

            var outsideScreen = !Contains(screen, mapped);
            var outsideSafe = !Contains(safe, mapped);
            var underHud = mapped.Intersects(topHud) || mapped.Intersects(bottomHud);
            var underCutout = device.cutoutHeight > 0 && mapped.Intersects(cutout);
            var minSize = Math.Min(mapped.width, mapped.height);
            var verdict = ZoomSheetVerdict.Pass;
            if (outsideScreen || outsideSafe || underHud || underCutout ||
                minSize < options.failMinSizePoints)
                verdict = ZoomSheetVerdict.Fail;
            else if (minSize < options.warnMinSizePoints)
                verdict = ZoomSheetVerdict.Warn;

            var issues = new List<string>();
            if (outsideScreen) issues.Add("poza ekranem");
            if (outsideSafe) issues.Add("poza safe area");
            if (underHud) issues.Add("pod HUD");
            if (underCutout) issues.Add("pod notchem/Dynamic Island");
            if (minSize < options.failMinSizePoints)
                issues.Add("mniej niż " + Number(options.failMinSizePoints) + " pt");
            else if (minSize < options.warnMinSizePoints)
                issues.Add("mniej niż " + Number(options.warnMinSizePoints) + " pt");
            var issueText = issues.Count == 0 ? "widoczny" : string.Join(", ", issues);
            return new ZoomSheetDeviceResult
            {
                device = device.name,
                verdict = ZoomSheetVerdicts.Name(verdict),
                sourceCrop = crop,
                regionOnDevice = mapped,
                minSizePoints = minSize,
                outsideScreen = outsideScreen,
                outsideSafeArea = outsideSafe,
                underHud = underHud,
                underCutout = underCutout,
                description = region.id + " na " + device.name + ": " +
                              Number(mapped.width) + "×" + Number(mapped.height) +
                              " pt, " + issueText + "."
            };
        }

        static ZoomSheetImage Extract(ZoomSheetImage source, ZoomSheetRect rect)
        {
            var pixels = new Color32[rect.width * rect.height];
            for (var y = 0; y < rect.height; y++)
                Array.Copy(
                    source.Pixels,
                    (rect.y + y) * source.Width + rect.x,
                    pixels,
                    y * rect.width,
                    rect.width);
            return new ZoomSheetImage(rect.width, rect.height, pixels);
        }

        static double EdgeEnergy(ZoomSheetImage image)
        {
            double energy = 0;
            long samples = 0;
            for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
            {
                var current = Luminance(image.Pixels[y * image.Width + x]);
                if (x + 1 < image.Width)
                {
                    energy += Math.Abs(current - Luminance(image.Pixels[y * image.Width + x + 1]));
                    samples++;
                }
                if (y + 1 < image.Height)
                {
                    energy += Math.Abs(current - Luminance(image.Pixels[(y + 1) * image.Width + x]));
                    samples++;
                }
            }
            return samples == 0 ? 0 : energy / samples;
        }

        static double Contrast(ZoomSheetImage image)
        {
            double sum = 0;
            double squares = 0;
            foreach (var pixel in image.Pixels)
            {
                var luminance = Luminance(pixel);
                sum += luminance;
                squares += luminance * luminance;
            }
            var count = image.Pixels.Length;
            var mean = sum / count;
            return Math.Sqrt(Math.Max(0, squares / count - mean * mean));
        }

        static double Luminance(Color32 pixel)
        {
            return 0.2126 * pixel.r + 0.7152 * pixel.g + 0.0722 * pixel.b;
        }

        static float Ratio(double restored, double original)
        {
            if (original < 0.0001) return 1f;
            return (float)Math.Max(0d, Math.Min(1d, restored / original));
        }

        static bool Contains(ZoomSheetFloatRect outer, ZoomSheetFloatRect inner)
        {
            const float epsilon = 0.001f;
            return inner.x >= outer.x - epsilon &&
                   inner.y >= outer.y - epsilon &&
                   inner.Right <= outer.Right + epsilon &&
                   inner.Bottom <= outer.Bottom + epsilon;
        }

        static void ValidateRegion(
            ZoomSheetRegion region,
            int sourceWidth,
            int sourceHeight)
        {
            if (region == null) throw new ArgumentException("Region nie może być pusty");
            if (string.IsNullOrWhiteSpace(region.id))
                throw new ArgumentException("Region wymaga niepustego pola id");
            if (region.x < 0 || region.y < 0 || region.w <= 0 || region.h <= 0)
                throw new ArgumentException("Region " + region.id + " ma nieprawidłowy prostokąt");
            if ((long)region.x + region.w > sourceWidth ||
                (long)region.y + region.h > sourceHeight)
                throw new ArgumentException(
                    "Region " + region.id + " wykracza poza zrzut " +
                    sourceWidth + "×" + sourceHeight);
        }

        static void ValidateOptions(ZoomSheetOptions options)
        {
            if (options.failDetailRatio < 0 || options.warnDetailRatio < options.failDetailRatio ||
                options.failContrastRatio < 0 || options.warnContrastRatio < options.failContrastRatio ||
                options.failMinSizePoints < 0 || options.warnMinSizePoints < options.failMinSizePoints)
                throw new ArgumentException("Progi ZoomSheet są niespójne");
            if (options.devicePanelWidth <= 0)
                throw new ArgumentException("Szerokość panelu urządzenia musi być dodatnia");
        }

        static string ReadabilityWord(ZoomSheetVerdict verdict)
        {
            if (verdict == ZoomSheetVerdict.Fail) return "nieczytelny.";
            if (verdict == ZoomSheetVerdict.Warn) return "na granicy czytelności.";
            return "czytelny.";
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
}
