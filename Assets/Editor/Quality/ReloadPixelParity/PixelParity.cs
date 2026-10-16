using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ember.Quality.ReloadPixelParity
{
    /// <summary>
    /// Porównanie piksel w piksel dwóch obrazów tego samego rozmiaru (RGBA, 0–255).
    /// Ta sama reguła co Tools/ReloadParity/compare_png.py:
    /// piksel jest „różny”, gdy max |Δ| po kanałach R,G,B,A &gt; countThreshold (domyślnie 0).
    /// bbox w układzie PNG (lewy górny róg), [x0, y0, x1, y1) z wyłącznym x1/y1 — jak PIL getbbox().
    /// </summary>
    public static class PixelParity
    {
        public static PixelParityResult Compare(Color32[] a, Color32[] b, int width, int height,
            ParityTolerance tolerance = null, string name = "")
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (width <= 0 || height <= 0) throw new ArgumentException("Wymiary obrazów muszą być dodatnie");
            if (a.Length != width * height || b.Length != width * height)
                throw new ArgumentException($"Bufor pikseli nie zgadza się z wymiarami {width}×{height} ({a.Length} vs {b.Length})");
            var t = tolerance ?? ParityTolerance.Exact;

            int changed = 0, maxDelta = 0;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    int d = Delta(a[row + x], b[row + x]);
                    if (d > maxDelta) maxDelta = d;
                    if (d <= t.countThreshold) continue;
                    changed++;
                    // Texture2D ma wiersz 0 na dole; PNG/PIL na górze.
                    int py = height - 1 - y;
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (py < y0) y0 = py;
                    if (py > y1) y1 = py;
                }
            }

            var result = new PixelParityResult
            {
                name = name ?? "",
                width = width,
                height = height,
                compared_pixels = width * height,
                changed_pixels = changed,
                max_channel_delta = maxDelta,
                equal = maxDelta == 0,
                within_tolerance = changed <= t.maxChangedPixels && maxDelta <= t.maxChannelDelta,
                bbox = changed > 0 ? new[] { x0, y0, x1 + 1, y1 + 1 } : new int[0],
                changed_percent = Math.Round(100.0 * changed / (width * (double)height), 6),
                tolerance = t.Describe(),
            };
            result.summary_pl = SummaryPl(result);
            return result;
        }

        public static PixelParityResult Compare(Texture2D a, Texture2D b, ParityTolerance tolerance = null, string name = "")
        {
            if (!a) throw new ArgumentNullException(nameof(a));
            if (!b) throw new ArgumentNullException(nameof(b));
            if (a.width != b.width || a.height != b.height)
                throw new ArgumentException($"Obrazy muszą mieć ten sam rozmiar: {a.width}×{a.height} vs {b.width}×{b.height}");
            return Compare(a.GetPixels32(), b.GetPixels32(), a.width, a.height, tolerance, name);
        }

        public static PixelParityResult ComparePng(string pathA, string pathB, ParityTolerance tolerance = null, string name = "")
        {
            Texture2D a = null, b = null;
            try
            {
                a = LoadPng(pathA);
                b = LoadPng(pathB);
                return Compare(a, b, tolerance, name);
            }
            finally
            {
                if (a) Object.DestroyImmediate(a);
                if (b) Object.DestroyImmediate(b);
            }
        }

        public static Texture2D LoadPng(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Brak PNG: " + path, path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!texture.LoadImage(File.ReadAllBytes(path), false))
            {
                Object.DestroyImmediate(texture);
                throw new InvalidDataException("Nieczytelny PNG: " + path);
            }
            return texture;
        }

        /// <summary>max |Δ| po kanałach R, G, B, A.</summary>
        public static int Delta(Color32 p, Color32 q)
        {
            int d = Math.Abs(p.r - q.r);
            d = Math.Max(d, Math.Abs(p.g - q.g));
            d = Math.Max(d, Math.Abs(p.b - q.b));
            return Math.Max(d, Math.Abs(p.a - q.a));
        }

        /// <summary>
        /// Mapa różnic: tło = przyciemniony obraz A w szarości, różne piksele na czerwono
        /// (jasność ∝ Δ, minimum 96, żeby Δ1 było widać), ramka bbox na żółto.
        /// </summary>
        public static Texture2D DiffMap(Color32[] a, Color32[] b, int width, int height, int countThreshold = 0)
        {
            var output = new Color32[width * height];
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            for (int i = 0; i < output.Length; i++)
            {
                int d = Delta(a[i], b[i]);
                if (d > countThreshold)
                {
                    byte v = (byte)Math.Min(255, 96 + d * 4);
                    output[i] = new Color32(v, 0, 0, 255);
                    int x = i % width, y = i / width;
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (y < y0) y0 = y;
                    if (y > y1) y1 = y;
                }
                else
                {
                    var p = a[i];
                    byte g = (byte)((p.r * 30 + p.g * 59 + p.b * 11) / 100 / 4);
                    output[i] = new Color32(g, g, g, 255);
                }
            }
            if (x1 >= 0)
            {
                var frame = new Color32(255, 220, 0, 255);
                for (int x = x0; x <= x1; x++) { Mark(x, y0); Mark(x, y1); }
                for (int y = y0; y <= y1; y++) { Mark(x0, y); Mark(x1, y); }
                void Mark(int x, int y)
                {
                    int i = y * width + x;
                    if (Delta(a[i], b[i]) <= countThreshold) output[i] = frame;
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            texture.SetPixels32(output);
            texture.Apply(false, false);
            return texture;
        }

        public static void SaveDiffMap(Texture2D a, Texture2D b, string path, int countThreshold = 0)
        {
            var map = DiffMap(a.GetPixels32(), b.GetPixels32(), a.width, a.height, countThreshold);
            try { DeterministicRender.SavePng(map, path); }
            finally { Object.DestroyImmediate(map); }
        }

        /// <summary>„reload: 1 piksel różny, Δ1 – w tolerancji (≤16 px, Δ≤2)”.</summary>
        public static string SummaryPl(PixelParityResult r)
        {
            string head = string.IsNullOrEmpty(r.name) ? "" : r.name + ": ";
            if (r.equal) return head + "identyczne (0 pikseli różnych)";
            string verdict = r.within_tolerance ? "w tolerancji" : "POZA tolerancją";
            string where = r.HasBbox ? $", obszar x {r.bbox[0]}–{r.bbox[2] - 1}, y {r.bbox[1]}–{r.bbox[3] - 1}" : "";
            if (r.changed_pixels == 0)
                return head + $"0 pikseli ponad próg, maks. Δ{r.max_channel_delta} – {verdict} ({r.tolerance})";
            return head + $"{Pixels(r.changed_pixels)} {Different(r.changed_pixels)}, Δ{r.max_channel_delta}{where} – {verdict} ({r.tolerance})";
        }

        /// <summary>Polska odmiana: 1 piksel, 2–4 piksele, 5+ pikseli (12–14 pikseli).</summary>
        public static string Pixels(int n)
        {
            if (n == 1) return "1 piksel";
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return n + " piksele";
            return n + " pikseli";
        }

        static string Different(int n)
        {
            if (n == 1) return "różny";
            int mod10 = n % 10, mod100 = n % 100;
            return mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14) ? "różne" : "różnych";
        }
    }
}
