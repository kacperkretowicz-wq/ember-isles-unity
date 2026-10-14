using System;

namespace Ember.TintMask
{
    /// <summary>
    /// sRGB transfers from three.js ColorManagement and the TintMask shader.
    /// Mask weights do not use these conversions.
    /// </summary>
    public static class TintColor
    {
        public static double SrgbToLinear(double c)
        {
            return c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4);
        }

        public static double LinearToSrgb(double c)
        {
            if (c <= 0) return 0;
            return c < 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 0.41666) - 0.055;
        }

        public static byte LinearToSrgbByte(double linear)
        {
            var encoded = LinearToSrgb(linear);
            if (encoded < 0) encoded = 0;
            if (encoded > 1) encoded = 1;
            return (byte)Math.Round(encoded * 255.0, MidpointRounding.AwayFromZero);
        }

        public static double Luminance(double r, double g, double b)
        {
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        public static void RequireHex(string hex)
        {
            if (!IsHex(hex)) throw new ArgumentException("Kolor musi mieć postać #rrggbb: " + hex);
        }

        public static int HexChannel(string hex, int channel)
        {
            RequireHex(hex);
            return Convert.ToInt32(hex.Substring(1 + channel * 2, 2), 16);
        }

        public static double HexToLinearChannel(string hex, int channel)
        {
            return SrgbToLinear(HexChannel(hex, channel) / 255.0);
        }

        /// <summary>paints.js srgbToLinear. paintZoneLinear stores this value as already linear.</summary>
        public static double SrgbToLinearPaint(double c)
        {
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        public static void PaintZoneLinear(string hex, double referenceLuminance, double[] destination, int offset)
        {
            if (!(referenceLuminance > 0 && referenceLuminance <= 1))
                throw new ArgumentException("Luminancja odniesienia musi być w (0, 1]");
            if (destination == null || offset < 0 || offset + 3 > destination.Length)
                throw new ArgumentException("Bufor koloru strefy jest za krótki");
            for (var component = 0; component < 3; component++)
                destination[offset + component] = SrgbToLinearPaint(HexChannel(hex, component) / 255.0) / referenceLuminance;
        }

        /// <summary>woodRampBytes: 256×1 RGBA8, stops interpolated in sRGB, alpha 255.</summary>
        public static byte[] WoodRamp(string[] stops)
        {
            if (stops == null || stops.Length < 3 || stops.Length > 5)
                throw new ArgumentException("Gradient drewna wymaga 3–5 kolorów");
            var colors = new int[stops.Length * 3];
            for (var stop = 0; stop < stops.Length; stop++)
                for (var component = 0; component < 3; component++)
                    colors[stop * 3 + component] = HexChannel(stops[stop], component);
            var bytes = new byte[256 * 4];
            var last = stops.Length - 1;
            for (var i = 0; i < 256; i++)
            {
                var p = i / 255.0 * last;
                var index = (int)Math.Floor(p);
                if (index > last - 1) index = last - 1;
                var t = p - index;
                for (var component = 0; component < 3; component++)
                {
                    var from = colors[index * 3 + component];
                    var to = colors[(index + 1) * 3 + component];
                    bytes[i * 4 + component] = (byte)Math.Round(from + (to - from) * t, MidpointRounding.AwayFromZero);
                }
                bytes[i * 4 + 3] = 255;
            }
            return bytes;
        }

        static bool IsHex(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#') return false;
            for (var i = 1; i < 7; i++)
            {
                var c = hex[i];
                var digit = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!digit) return false;
            }
            return true;
        }
    }
}
