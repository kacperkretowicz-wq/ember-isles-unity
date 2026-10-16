using System;
using UnityEngine;

namespace Ember.Quality.GoldenFrame
{
    /// <summary>
    /// Pure pixel compare against an approved golden frame. No scene writes.
    /// </summary>
    public static class GoldenFrameImaging
    {
        public static void EnsureSameSize(Color32[] a, int aw, int ah, Color32[] b, int bw, int bh)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (aw <= 0 || ah <= 0 || bw <= 0 || bh <= 0)
                throw new ArgumentException("Wymiary obrazów muszą być dodatnie");
            if (a.Length != aw * ah || b.Length != bw * bh)
                throw new ArgumentException("Bufor pikseli nie zgadza się z wymiarami");
            if (aw != bw || ah != bh)
                throw new ArgumentException(
                    $"Wzorzec i kandydat muszą mieć ten sam rozmiar: kandydat {aw}×{ah}, wzorzec {bw}×{bh}");
        }

        public static float MeanAbsoluteDifference(Color32[] a, Color32[] b)
        {
            if (a == null || b == null) throw new ArgumentNullException();
            if (a.Length != b.Length) throw new ArgumentException("Różna liczba pikseli");
            if (a.Length == 0) return 0f;
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                sum += Math.Abs(a[i].r - b[i].r);
                sum += Math.Abs(a[i].g - b[i].g);
                sum += Math.Abs(a[i].b - b[i].b);
            }
            return (float)(sum / (a.Length * 3.0));
        }

        public static float[] CellMeanDifferences(
            Color32[] candidate,
            Color32[] golden,
            int width,
            int height,
            int columns,
            int rows)
        {
            if (columns < 1 || rows < 1)
                throw new ArgumentException("Siatka różnic musi mieć co najmniej 1×1");
            if (columns > width || rows > height)
                throw new ArgumentException("Siatka różnic nie może być większa niż obraz");
            EnsureSameSize(candidate, width, height, golden, width, height);

            var sums = new double[columns * rows];
            var counts = new int[columns * rows];
            for (int y = 0; y < height; y++)
            {
                int row = y * rows / height;
                for (int x = 0; x < width; x++)
                {
                    int col = x * columns / width;
                    int idx = row * columns + col;
                    int i = y * width + x;
                    sums[idx] += (
                        Math.Abs(candidate[i].r - golden[i].r) +
                        Math.Abs(candidate[i].g - golden[i].g) +
                        Math.Abs(candidate[i].b - golden[i].b)) / 3.0;
                    counts[idx]++;
                }
            }

            var means = new float[sums.Length];
            for (int i = 0; i < sums.Length; i++)
                means[i] = counts[i] == 0 ? 0f : (float)(sums[i] / counts[i]);
            return means;
        }

        public static Color32[] BuildDifferenceMap(Color32[] candidate, Color32[] golden, int width, int height)
        {
            EnsureSameSize(candidate, width, height, golden, width, height);
            var map = new Color32[width * height];
            for (int i = 0; i < map.Length; i++)
            {
                int d = (
                    Math.Abs(candidate[i].r - golden[i].r) +
                    Math.Abs(candidate[i].g - golden[i].g) +
                    Math.Abs(candidate[i].b - golden[i].b)) / 3;
                byte v = (byte)Math.Min(255, d * 4);
                map[i] = new Color32(v, 0, 0, 255);
            }
            return map;
        }

        public static Color32[] Solid(int width, int height, Color32 color)
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            return pixels;
        }
    }
}
