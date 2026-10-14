using System;

namespace Ember.TintMask
{
    /// <summary>
    /// Channel order and CPU blend from TintMaskMaterial.js and the flower path in PlantMaterial.js.
    /// Frame light and the season LUT stay in the shader.
    /// House weights: R wood (door, shutters, porch), G walls, B trim, A roof.
    /// Flower variety uses mask R only. Output alpha is always the sprite alpha.
    /// </summary>
    public static class TintBlend
    {
        public static int WeightChannel(string layer)
        {
            if (layer == "walls") return 1;
            if (layer == "trim") return 2;
            if (layer == "roof") return 3;
            if (layer == "door" || layer == "shutters" || layer == "porch") return 0;
            throw new ArgumentException("Nieznana warstwa tintu: " + layer);
        }

        public static int WoodChannel(string layer)
        {
            if (layer == "walls") return 1;
            if (layer == "roof") return 3;
            if (layer == "door" || layer == "shutters" || layer == "porch" || layer == "trim") return 0;
            throw new ArgumentException("Nieznana warstwa tintu: " + layer);
        }

        public static bool BuildingUsesTintMask(string family)
        {
            if (family == "house") return true;
            if (family == "greenhouse" || family == "stall") return false;
            throw new ArgumentException("Nieznana rodzina budynku: " + family);
        }

        public static string[] FlowerZones(string primary)
        {
            if (string.IsNullOrEmpty(primary)) primary = "#ffffff";
            TintColor.RequireHex(primary);
            return new[] { primary, "#ffffff", "#ffffff", "#ffffff" };
        }

        public static string[] NormalizeZones(string[] zones)
        {
            if (zones != null && zones.Length > 4)
                throw new ArgumentException("TintMask obsługuje maksymalnie cztery kolory");
            var result = new[] { "#ffffff", "#ffffff", "#ffffff", "#ffffff" };
            if (zones == null) return result;
            for (var i = 0; i < zones.Length; i++)
            {
                TintColor.RequireHex(zones[i]);
                result[i] = zones[i];
            }
            return result;
        }

        public static int NormalizeWoodChannel(int woodChannel)
        {
            if (woodChannel < 0 || woodChannel > 3)
                throw new ArgumentException("Kanał drewna musi być w zakresie 0–3");
            return woodChannel;
        }

        public static byte[] ApplyTintMask(byte[] baseSrgb, byte[] mask, int width, int height, double[] zonesLinear, int woodChannel, byte[] woodRampSrgb)
        {
            RequireFrame(baseSrgb, mask, width, height);
            NormalizeWoodChannel(woodChannel);
            var zones = PadZones(zonesLinear);
            if (woodRampSrgb != null && woodRampSrgb.Length != 256 * 4)
                throw new ArgumentException("Pożyczony gradient drewna musi być sRGB 256×1");
            var output = new byte[baseSrgb.Length];
            for (var i = 0; i < width * height; i++)
            {
                var o = i * 4;
                var br = TintColor.SrgbToLinear(baseSrgb[o] / 255.0);
                var bg = TintColor.SrgbToLinear(baseSrgb[o + 1] / 255.0);
                var bb = TintColor.SrgbToLinear(baseSrgb[o + 2] / 255.0);
                var shade = TintColor.Luminance(br, bg, bb);
                var weights = new[]
                {
                    Clamp01(mask[o] / 255.0),
                    Clamp01(mask[o + 1] / 255.0),
                    Clamp01(mask[o + 2] / 255.0),
                    Clamp01(mask[o + 3] / 255.0)
                };
                var total = weights[0] + weights[1] + weights[2] + weights[3];
                var divisor = Math.Max(1.0, total);
                double woodR;
                double woodG;
                double woodB;
                if (woodRampSrgb != null) SampleRamp(woodRampSrgb, TintColor.LinearToSrgb(shade), out woodR, out woodG, out woodB);
                else
                {
                    woodR = zones[0] * shade;
                    woodG = zones[1] * shade;
                    woodB = zones[2] * shade;
                }
                var keep = 1.0 - Math.Min(1.0, total);
                var r = br * keep;
                var g = bg * keep;
                var b = bb * keep;
                for (var channel = 0; channel < 4; channel++)
                {
                    double sr;
                    double sg;
                    double sb;
                    if (woodRampSrgb != null && channel == woodChannel)
                    {
                        sr = woodR;
                        sg = woodG;
                        sb = woodB;
                    }
                    else
                    {
                        sr = zones[channel * 3] * shade;
                        sg = zones[channel * 3 + 1] * shade;
                        sb = zones[channel * 3 + 2] * shade;
                    }
                    var weight = weights[channel] / divisor;
                    r += weight * sr;
                    g += weight * sg;
                    b += weight * sb;
                }
                output[o] = TintColor.LinearToSrgbByte(r);
                output[o + 1] = TintColor.LinearToSrgbByte(g);
                output[o + 2] = TintColor.LinearToSrgbByte(b);
                output[o + 3] = baseSrgb[o + 3];
            }
            return output;
        }

        public static byte[] ApplyFlower(byte[] baseSrgb, byte[] mask, int width, int height, string flowerHex)
        {
            RequireFrame(baseSrgb, mask, width, height);
            var fr = TintColor.HexToLinearChannel(flowerHex, 0);
            var fg = TintColor.HexToLinearChannel(flowerHex, 1);
            var fb = TintColor.HexToLinearChannel(flowerHex, 2);
            var output = new byte[baseSrgb.Length];
            for (var i = 0; i < width * height; i++)
            {
                var o = i * 4;
                var br = TintColor.SrgbToLinear(baseSrgb[o] / 255.0);
                var bg = TintColor.SrgbToLinear(baseSrgb[o + 1] / 255.0);
                var bb = TintColor.SrgbToLinear(baseSrgb[o + 2] / 255.0);
                var shade = TintColor.Luminance(br, bg, bb);
                var flower = Clamp01(mask[o] / 255.0);
                output[o] = TintColor.LinearToSrgbByte(br * (1 - flower) + shade * fr * flower);
                output[o + 1] = TintColor.LinearToSrgbByte(bg * (1 - flower) + shade * fg * flower);
                output[o + 2] = TintColor.LinearToSrgbByte(bb * (1 - flower) + shade * fb * flower);
                output[o + 3] = baseSrgb[o + 3];
            }
            return output;
        }

        public static byte[] ApplyBuilding(string family, byte[] baseSrgb, byte[] mask, int width, int height, double[] zonesLinear, int woodChannel, byte[] woodRampSrgb)
        {
            if (!BuildingUsesTintMask(family))
            {
                if (baseSrgb == null) throw new ArgumentException("Niezgodne wymiary sprite'u i maski");
                var copy = new byte[baseSrgb.Length];
                Buffer.BlockCopy(baseSrgb, 0, copy, 0, baseSrgb.Length);
                return copy;
            }
            return ApplyTintMask(baseSrgb, mask, width, height, zonesLinear, woodChannel, woodRampSrgb);
        }

        static void RequireFrame(byte[] baseSrgb, byte[] mask, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Niezgodne wymiary maski");
            var bytes = width * height * 4;
            if (baseSrgb == null || mask == null || baseSrgb.Length != bytes || mask.Length != bytes)
                throw new ArgumentException("Niezgodne wymiary sprite'u i maski");
        }

        static double[] PadZones(double[] zonesLinear)
        {
            if (zonesLinear != null && (zonesLinear.Length > 12 || zonesLinear.Length % 3 != 0))
                throw new ArgumentException("TintMask obsługuje maksymalnie cztery kolory");
            var zones = new[] { 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0 };
            if (zonesLinear != null)
                for (var i = 0; i < zonesLinear.Length; i++) zones[i] = zonesLinear[i];
            return zones;
        }

        static void SampleRamp(byte[] ramp, double brightness, out double r, out double g, out double b)
        {
            var x = brightness * 255.0;
            if (x < 0) x = 0;
            if (x > 255) x = 255;
            var i0 = (int)Math.Floor(x);
            if (i0 > 255) i0 = 255;
            var i1 = i0 < 255 ? i0 + 1 : 255;
            var t = x - i0;
            r = Lerp(TintColor.SrgbToLinear(ramp[i0 * 4] / 255.0), TintColor.SrgbToLinear(ramp[i1 * 4] / 255.0), t);
            g = Lerp(TintColor.SrgbToLinear(ramp[i0 * 4 + 1] / 255.0), TintColor.SrgbToLinear(ramp[i1 * 4 + 1] / 255.0), t);
            b = Lerp(TintColor.SrgbToLinear(ramp[i0 * 4 + 2] / 255.0), TintColor.SrgbToLinear(ramp[i1 * 4 + 2] / 255.0), t);
        }

        static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

        static double Clamp01(double value)
        {
            if (value < 0) return 0;
            if (value > 1) return 1;
            return value;
        }
    }
}
