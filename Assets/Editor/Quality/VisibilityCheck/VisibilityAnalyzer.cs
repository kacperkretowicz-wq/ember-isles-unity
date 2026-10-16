using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember.Quality.VisibilityCheck
{
    /// <summary>
    /// Porównuje pełny kadr z izolowanym renderem obiektu (jak W1StallVisibility),
    /// albo z maską sylwetki + pełnym kadrem. Zwraca % widocznego rdzenia i punkty zasłonięcia.
    /// </summary>
    public static class VisibilityAnalyzer
    {
        public static VisibilityResult CompareIsolated(
            Color32[] fullScene,
            Color32[] isolatedSubject,
            int width,
            int height,
            VisibilityOptions options = null,
            string objectId = null)
        {
            if (fullScene == null) throw new ArgumentNullException(nameof(fullScene));
            if (isolatedSubject == null) throw new ArgumentNullException(nameof(isolatedSubject));
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Wymiary obrazu muszą być dodatnie");
            if (fullScene.Length != width * height || isolatedSubject.Length != width * height)
                throw new ArgumentException("Tablica pikseli nie pasuje do width*height");

            options = CloneOptions(options);
            var result = new VisibilityResult
            {
                objectId = objectId,
                width = width,
                height = height,
                options = options,
                inFrame = true
            };

            var samples = new List<VisibilitySamplePoint>(options.maxSamplePoints);
            var issues = new List<VisibilityIssue>();

            GetRoi(options, width, height, out var x0, out var y0, out var x1, out var y1);

            var opaque = 0;
            var obscured = 0;
            var subjectHitsOutsideRoi = 0;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = y * width + x;
                var subject = isolatedSubject[i];
                if (subject.a < options.subjectAlphaThreshold)
                    continue;

                if (x < x0 || x >= x1 || y < y0 || y >= y1)
                {
                    subjectHitsOutsideRoi++;
                    continue;
                }

                opaque++;
                var actual = fullScene[i];
                var delta = Math.Abs(actual.r - subject.r)
                            + Math.Abs(actual.g - subject.g)
                            + Math.Abs(actual.b - subject.b);
                if (delta <= options.colorDeltaThreshold)
                    continue;

                obscured++;
                if (samples.Count < options.maxSamplePoints)
                {
                    samples.Add(new VisibilitySamplePoint(
                        x,
                        y,
                        $"Δ={delta} pełny=({actual.r},{actual.g},{actual.b}) izol=({subject.r},{subject.g},{subject.b})"));
                }
            }

            if (subjectHitsOutsideRoi > 0)
            {
                result.inFrame = false;
                issues.Add(new VisibilityIssue(
                    "FAIL",
                    "poza-kadrem",
                    $"Część sylwetki ({subjectHitsOutsideRoi} px) leży poza ROI/kadrem."));
            }

            FillVerdict(result, opaque, obscured, samples, issues, options);
            return result;
        }

        /// <summary>
        /// Wariant bez izolowanego renderu: maska alfa obiektu + pełny kadr + oczekiwany kolor
        /// (średnia z izolacji lub stały kolor). Gdy expectedColor=null, bierze medianę z
        /// niezasłoniętych sąsiadów w masce — uproszczenie: wymaga expectedRgb.
        /// </summary>
        public static VisibilityResult CompareMask(
            Color32[] fullScene,
            byte[] subjectMaskAlpha,
            int width,
            int height,
            Color32 expectedRgb,
            VisibilityOptions options = null,
            string objectId = null)
        {
            if (fullScene == null) throw new ArgumentNullException(nameof(fullScene));
            if (subjectMaskAlpha == null) throw new ArgumentNullException(nameof(subjectMaskAlpha));
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Wymiary obrazu muszą być dodatnie");
            if (fullScene.Length != width * height || subjectMaskAlpha.Length != width * height)
                throw new ArgumentException("Tablica pikseli nie pasuje do width*height");

            options = CloneOptions(options);
            var isolated = new Color32[width * height];
            for (var i = 0; i < isolated.Length; i++)
            {
                var a = subjectMaskAlpha[i];
                if (a < options.subjectAlphaThreshold)
                {
                    isolated[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                isolated[i] = new Color32(expectedRgb.r, expectedRgb.g, expectedRgb.b, 255);
            }

            return CompareIsolated(fullScene, isolated, width, height, options, objectId);
        }

        /// <summary>
        /// Symulacja zasłaniania bez kamery: sylwetki jako maski alfa + sortingOrder.
        /// Wyższy order rysuje się na wierzchu. Obiekt keyId jest „kluczowy”.
        /// </summary>
        public static VisibilityResult SimulateDepthOcclusion(
            IReadOnlyList<VisibilitySpriteLayer> layers,
            string keyId,
            int width,
            int height,
            VisibilityOptions options = null)
        {
            if (layers == null || layers.Count == 0)
                throw new ArgumentException("Brak warstw do symulacji");
            if (string.IsNullOrEmpty(keyId))
                throw new ArgumentException("keyId jest wymagane");
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Wymiary muszą być dodatnie");

            options = CloneOptions(options);
            VisibilitySpriteLayer key = null;
            foreach (var layer in layers)
            {
                if (layer == null) continue;
                if (layer.id == keyId) key = layer;
            }

            if (key == null)
                throw new ArgumentException($"Brak warstwy o id={keyId}");
            if (key.maskAlpha == null || key.maskAlpha.Length != width * height)
                throw new ArgumentException("Maska kluczowego obiektu ma zły rozmiar");

            var topOrder = new int[width * height];
            var topOwner = new int[width * height];
            for (var i = 0; i < topOrder.Length; i++)
            {
                topOrder[i] = int.MinValue;
                topOwner[i] = -1;
            }

            for (var li = 0; li < layers.Count; li++)
            {
                var layer = layers[li];
                if (layer?.maskAlpha == null || layer.maskAlpha.Length != width * height)
                    continue;
                for (var i = 0; i < layer.maskAlpha.Length; i++)
                {
                    if (layer.maskAlpha[i] < options.subjectAlphaThreshold)
                        continue;
                    if (layer.sortingOrder >= topOrder[i])
                    {
                        topOrder[i] = layer.sortingOrder;
                        topOwner[i] = li;
                    }
                }
            }

            var isolated = new Color32[width * height];
            var full = new Color32[width * height];
            var keyColor = new Color32(40, 180, 40, 255);
            var occluderColor = new Color32(200, 40, 40, 255);
            var clear = new Color32(0, 0, 0, 0);

            for (var i = 0; i < isolated.Length; i++)
            {
                var keyHit = key.maskAlpha[i] >= options.subjectAlphaThreshold;
                isolated[i] = keyHit ? keyColor : clear;
                if (!keyHit)
                {
                    full[i] = clear;
                    continue;
                }

                var owner = topOwner[i];
                if (owner < 0)
                {
                    full[i] = clear;
                    continue;
                }

                full[i] = layers[owner].id == keyId ? keyColor : occluderColor;
            }

            return CompareIsolated(full, isolated, width, height, options, keyId);
        }

        public static string FormatPolishReport(VisibilityResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            var lines = new List<string>
            {
                $"# VisibilityCheck — {result.objectId ?? "(obiekt)"}",
                "",
                $"Werdykt: **{result.verdict}**",
                result.description ?? "",
                "",
                $"- Rdzeń (px): {result.opaquePixels}",
                $"- Zasłonięte (px): {result.obscuredPixels}",
                $"- Widoczne: {result.visibleFraction:P1}",
                $"- W kadrze: {(result.inFrame ? "tak" : "NIE")}",
                $"- Rozmiar: {result.width}×{result.height}"
            };

            if (result.issues != null && result.issues.Length > 0)
            {
                lines.Add("");
                lines.Add("## Problemy");
                foreach (var issue in result.issues)
                    lines.Add($"- [{issue.severity}] `{issue.code}`: {issue.description}");
            }

            if (result.samples != null && result.samples.Length > 0)
            {
                lines.Add("");
                lines.Add("## Przykłady zasłonięć");
                foreach (var sample in result.samples)
                    lines.Add($"- ({sample.x},{sample.y}) {sample.note}");
            }

            lines.Add("");
            return string.Join("\n", lines);
        }

        static void FillVerdict(
            VisibilityResult result,
            int opaque,
            int obscured,
            List<VisibilitySamplePoint> samples,
            List<VisibilityIssue> issues,
            VisibilityOptions options)
        {
            result.opaquePixels = opaque;
            result.obscuredPixels = obscured;
            result.visiblePixels = Math.Max(0, opaque - obscured);
            result.visibleFraction = opaque == 0 ? 0f : result.visiblePixels / (float)opaque;
            result.samples = samples.ToArray();

            if (opaque < options.minOpaquePixels)
            {
                issues.Add(new VisibilityIssue(
                    "FAIL",
                    "za-malo-rdzenia",
                    $"Rdzeń ma tylko {opaque} px (wymagane ≥ {options.minOpaquePixels}). Obiekt poza kadrem albo za mały."));
            }

            if (opaque >= options.minOpaquePixels && result.visibleFraction < options.minVisibleFraction)
            {
                issues.Add(new VisibilityIssue(
                    "FAIL",
                    "zasloniety",
                    $"Widoczne {result.visibleFraction:P1} ({result.visiblePixels}/{opaque}), wymagane ≥ {options.minVisibleFraction:P0}. Zasłonięte: {obscured} px."));
            }
            else if (opaque >= options.minOpaquePixels
                     && result.visibleFraction < options.warnVisibleFraction
                     && result.visibleFraction >= options.minVisibleFraction)
            {
                issues.Add(new VisibilityIssue(
                    "WARN",
                    "ledwo-widoczny",
                    $"Widoczne {result.visibleFraction:P1} — powyżej progu FAIL ({options.minVisibleFraction:P0}), poniżej WARN ({options.warnVisibleFraction:P0})."));
            }

            result.issues = issues.ToArray();
            var hasFail = false;
            var hasWarn = false;
            foreach (var issue in issues)
            {
                if (string.Equals(issue.severity, "FAIL", StringComparison.OrdinalIgnoreCase))
                    hasFail = true;
                else if (string.Equals(issue.severity, "WARN", StringComparison.OrdinalIgnoreCase))
                    hasWarn = true;
            }

            if (hasFail || !result.inFrame)
            {
                result.verdict = "FAIL";
                result.description = hasFail
                    ? issues[0].description
                    : "Obiekt wystaje poza kadr.";
            }
            else if (hasWarn)
            {
                result.verdict = "WARN";
                result.description = issues[0].description;
            }
            else
            {
                result.verdict = "PASS";
                result.description =
                    opaque == 0
                        ? "Brak pikseli rdzenia do oceny."
                        : $"Obiekt widoczny w {result.visibleFraction:P1} ({result.visiblePixels}/{opaque} px).";
            }
        }

        static void GetRoi(
            VisibilityOptions options,
            int width,
            int height,
            out int x0,
            out int y0,
            out int x1,
            out int y1)
        {
            if (options.roi.HasValue)
            {
                var r = options.roi.Value;
                x0 = Math.Max(0, r.x);
                y0 = Math.Max(0, r.y);
                x1 = Math.Min(width, r.x + Math.Max(0, r.width));
                y1 = Math.Min(height, r.y + Math.Max(0, r.height));
                return;
            }

            x0 = 0;
            y0 = 0;
            x1 = width;
            y1 = height;
        }

        static VisibilityOptions CloneOptions(VisibilityOptions source)
        {
            if (source == null) return new VisibilityOptions();
            return new VisibilityOptions
            {
                subjectAlphaThreshold = source.subjectAlphaThreshold,
                colorDeltaThreshold = source.colorDeltaThreshold,
                minVisibleFraction = source.minVisibleFraction,
                warnVisibleFraction = source.warnVisibleFraction,
                minOpaquePixels = source.minOpaquePixels,
                maxSamplePoints = source.maxSamplePoints,
                roi = source.roi
            };
        }
    }

    [Serializable]
    public sealed class VisibilitySpriteLayer
    {
        public string id;
        public int sortingOrder;
        public byte[] maskAlpha;
    }
}
