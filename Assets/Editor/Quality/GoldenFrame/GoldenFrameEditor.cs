using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.GoldenFrame
{
    public static class GoldenFrameEditor
    {
        const string MenuPath = "Tools/Ember/Quality/Golden Frame Compare";

        [MenuItem(MenuPath)]
        static void CompareDialog()
        {
            var candidatePath = EditorUtility.OpenFilePanel("Kandydat (zrzut z gry)", Application.dataPath, "png");
            if (string.IsNullOrEmpty(candidatePath)) return;
            var goldenPath = EditorUtility.OpenFilePanel("Zatwierdzony wzorzec", Application.dataPath, "png");
            if (string.IsNullOrEmpty(goldenPath)) return;
            var outDir = EditorUtility.OpenFolderPanel("Katalog wyników", Application.dataPath, "");
            if (string.IsNullOrEmpty(outDir)) return;

            RunCompare(candidatePath, goldenPath, outDir, "manual");
        }

        public static GoldenFrameReport RunCompare(
            string candidatePath,
            string goldenPath,
            string outDir,
            string wzorzecId)
        {
            var candTex = LoadPng(candidatePath);
            var goldTex = LoadPng(goldenPath);
            try
            {
                var cand = candTex.GetPixels32();
                var gold = goldTex.GetPixels32();
                var report = GoldenFrameAnalyzer.Compare(
                    cand, gold, candTex.width, candTex.height,
                    new GoldenFrameOptions(), wzorzecId, candidatePath, goldenPath);

                Directory.CreateDirectory(outDir);
                var stem = Path.Combine(outDir, (wzorzecId ?? "compare") + ".goldenframe");
                File.WriteAllText(stem + ".json", JsonUtility.ToJson(report, true));
                File.WriteAllText(stem + ".md", GoldenFrameAnalyzer.FormatPolishReport(report));

                var diff = GoldenFrameImaging.BuildDifferenceMap(cand, gold, candTex.width, candTex.height);
                var diffTex = new Texture2D(candTex.width, candTex.height, TextureFormat.RGBA32, false);
                diffTex.SetPixels32(diff);
                diffTex.Apply();
                File.WriteAllBytes(stem + ".png", diffTex.EncodeToPNG());
                Object.DestroyImmediate(diffTex);

                Debug.Log(GoldenFrameAnalyzer.FormatPolishReport(report));
                return report;
            }
            finally
            {
                Object.DestroyImmediate(candTex);
                Object.DestroyImmediate(goldTex);
            }
        }

        static Texture2D LoadPng(string path)
        {
            var bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                Object.DestroyImmediate(tex);
                throw new IOException("Nie udało się wczytać PNG: " + path);
            }
            return tex;
        }
    }
}
