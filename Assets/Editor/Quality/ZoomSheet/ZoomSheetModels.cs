using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember.Quality.ZoomSheet
{
    public enum ZoomSheetVerdict
    {
        Pass,
        Warn,
        Fail
    }

    [Serializable]
    public struct ZoomSheetRect
    {
        public int x;
        public int y;
        public int width;
        public int height;

        public ZoomSheetRect(int x, int y, int width, int height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public int Right => x + width;
        public int Bottom => y + height;

        public bool Intersects(ZoomSheetRect other)
        {
            return x < other.Right && Right > other.x && y < other.Bottom && Bottom > other.y;
        }
    }

    [Serializable]
    public struct ZoomSheetFloatRect
    {
        public float x;
        public float y;
        public float width;
        public float height;

        public ZoomSheetFloatRect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public float Right => x + width;
        public float Bottom => y + height;

        public bool Intersects(ZoomSheetFloatRect other)
        {
            return x < other.Right && Right > other.x && y < other.Bottom && Bottom > other.y;
        }
    }

    [Serializable]
    public struct ZoomSheetFocus
    {
        public bool enabled;
        public int x;
        public int y;

        public ZoomSheetFocus(int x, int y)
        {
            enabled = true;
            this.x = x;
            this.y = y;
        }
    }

    [Serializable]
    public sealed class ZoomSheetRegion
    {
        public string id;
        public int x;
        public int y;
        public int w;
        public int h;

        public ZoomSheetRect Rect => new ZoomSheetRect(x, y, w, h);
    }

    [Serializable]
    public sealed class ZoomSheetOptions
    {
        public float warnDetailRatio = 0.50f;
        public float failDetailRatio = 0.30f;
        public float warnContrastRatio = 0.50f;
        public float failContrastRatio = 0.30f;
        public float warnMinSizePoints = 16f;
        public float failMinSizePoints = 12f;
        public int devicePanelWidth = 430;
        public int sheetColumns = 3;
        public int sheetGap = 20;
        public int sheetMargin = 20;
        public int panelBorder = 4;
    }

    [Serializable]
    public sealed class ZoomSheetDeviceProfile
    {
        public string name;
        public int width;
        public int height;
        public int safeTop;
        public int safeBottom;
        public int cutoutHeight;
        public float hudFraction = 0.12f;

        public float Aspect => (float)width / height;

        public static ZoomSheetDeviceProfile[] Defaults()
        {
            // TODO: ujednolicić z RenderCheck po scaleniu #38.
            return new[]
            {
                Make("iPhone SE", 375, 667, 0, 0, 0),
                Make("Standard notch", 390, 844, 47, 34, 30),
                Make("Pro Max", 430, 932, 47, 34, 30),
                Make("Dynamic Island", 393, 852, 59, 34, 37)
            };
        }

        static ZoomSheetDeviceProfile Make(
            string name,
            int width,
            int height,
            int safeTop,
            int safeBottom,
            int cutoutHeight)
        {
            return new ZoomSheetDeviceProfile
            {
                name = name,
                width = width,
                height = height,
                safeTop = safeTop,
                safeBottom = safeBottom,
                cutoutHeight = cutoutHeight,
                hudFraction = 0.12f
            };
        }
    }

    public sealed class ZoomSheetImage
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        public ZoomSheetImage(int width, int height, Color32[] pixels)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Wymiary obrazu muszą być dodatnie");
            if (pixels == null || pixels.LongLength != (long)width * height)
                throw new ArgumentException("Nieprawidłowa liczba pikseli obrazu");
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        public static ZoomSheetImage FromRgba(byte[] rgba, int width, int height)
        {
            if (rgba == null || rgba.LongLength != (long)width * height * 4)
                throw new ArgumentException("Nieprawidłowa długość bufora RGBA");
            var pixels = new Color32[width * height];
            for (var pixel = 0; pixel < pixels.Length; pixel++)
            {
                var offset = pixel * 4;
                pixels[pixel] = new Color32(
                    rgba[offset], rgba[offset + 1], rgba[offset + 2], rgba[offset + 3]);
            }
            return new ZoomSheetImage(width, height, pixels);
        }

        public byte[] ToRgba()
        {
            var rgba = new byte[Pixels.Length * 4];
            for (var pixel = 0; pixel < Pixels.Length; pixel++)
            {
                var offset = pixel * 4;
                rgba[offset] = Pixels[pixel].r;
                rgba[offset + 1] = Pixels[pixel].g;
                rgba[offset + 2] = Pixels[pixel].b;
                rgba[offset + 3] = Pixels[pixel].a;
            }
            return rgba;
        }
    }

    public sealed class ZoomSheetNamedImage
    {
        public readonly string Name;
        public readonly ZoomSheetImage Image;
        public readonly float Scale;
        public readonly Color32 FrameColor;
        public readonly ZoomSheetRect SourceCrop;

        public ZoomSheetNamedImage(
            string name,
            ZoomSheetImage image,
            float scale,
            Color32 frameColor,
            ZoomSheetRect sourceCrop)
        {
            Name = name;
            Image = image;
            Scale = scale;
            FrameColor = frameColor;
            SourceCrop = sourceCrop;
        }
    }

    [Serializable]
    public sealed class ZoomSheetPanel
    {
        public string name;
        public ZoomSheetRect rect;
        public ZoomSheetRect sourceCrop;
        public float scale;
    }

    public sealed class ZoomSheetComposition
    {
        public readonly ZoomSheetImage Image;
        public readonly ZoomSheetPanel[] Panels;

        public ZoomSheetComposition(ZoomSheetImage image, ZoomSheetPanel[] panels)
        {
            Image = image;
            Panels = panels;
        }
    }

    public sealed class ZoomSheetDeviceFrame
    {
        public readonly ZoomSheetImage Image;
        public readonly ZoomSheetRect SourceCrop;

        public ZoomSheetDeviceFrame(ZoomSheetImage image, ZoomSheetRect sourceCrop)
        {
            Image = image;
            SourceCrop = sourceCrop;
        }
    }

    [Serializable]
    public sealed class ZoomSheetScaleResult
    {
        public int scalePercent;
        public string verdict = "PASS";
        public float edgeEnergyOriginal;
        public float edgeEnergyRestored;
        public float edgeRatio;
        public float contrastOriginal;
        public float contrastRestored;
        public float contrastRatio;
        public float preservedDetailRatio;
        public string description;

        public ZoomSheetVerdict Verdict => ZoomSheetVerdicts.Parse(verdict);
    }

    [Serializable]
    public sealed class ZoomSheetDeviceResult
    {
        public string device;
        public string verdict = "PASS";
        public ZoomSheetRect sourceCrop;
        public ZoomSheetFloatRect regionOnDevice;
        public float minSizePoints;
        public bool outsideScreen;
        public bool outsideSafeArea;
        public bool underHud;
        public bool underCutout;
        public string description;

        public ZoomSheetVerdict Verdict => ZoomSheetVerdicts.Parse(verdict);
    }

    [Serializable]
    public sealed class ZoomSheetRegionResult
    {
        public string id;
        public ZoomSheetRect sourceRect;
        public string verdict = "PASS";
        public string description;
        public ZoomSheetScaleResult[] scales = Array.Empty<ZoomSheetScaleResult>();
        public ZoomSheetDeviceResult[] devices = Array.Empty<ZoomSheetDeviceResult>();

        public ZoomSheetVerdict Verdict => ZoomSheetVerdicts.Parse(verdict);
    }

    public static class ZoomSheetVerdicts
    {
        public static ZoomSheetVerdict Parse(string verdict)
        {
            if (verdict == "FAIL") return ZoomSheetVerdict.Fail;
            if (verdict == "WARN") return ZoomSheetVerdict.Warn;
            return ZoomSheetVerdict.Pass;
        }

        public static string Name(ZoomSheetVerdict verdict)
        {
            if (verdict == ZoomSheetVerdict.Fail) return "FAIL";
            if (verdict == ZoomSheetVerdict.Warn) return "WARN";
            return "PASS";
        }

        public static ZoomSheetVerdict Worst(
            ZoomSheetVerdict current,
            ZoomSheetVerdict candidate)
        {
            return (ZoomSheetVerdict)Math.Max((int)current, (int)candidate);
        }

        public static ZoomSheetVerdict Worst(IEnumerable<ZoomSheetRegionResult> regions)
        {
            var verdict = ZoomSheetVerdict.Pass;
            if (regions == null) return verdict;
            foreach (var region in regions) verdict = Worst(verdict, region.Verdict);
            return verdict;
        }
    }
}
