using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.VisibilityCheck
{
    public static class VisibilityEditor
    {
        const string MenuPath = "Tools/Ember/Quality/Visibility Check";

        [MenuItem(MenuPath + "/Porównaj dwa PNG (pełny vs izolowany)")]
        public static void MenuCompareTwoPng()
        {
            var fullPath = EditorUtility.OpenFilePanel("Pełny kadr PNG", Application.dataPath, "png");
            if (string.IsNullOrEmpty(fullPath)) return;
            var isolatedPath = EditorUtility.OpenFilePanel("Izolowany obiekt PNG", Path.GetDirectoryName(fullPath), "png");
            if (string.IsNullOrEmpty(isolatedPath)) return;
            var outDir = EditorUtility.OpenFolderPanel("Folder raportu", Path.GetDirectoryName(fullPath), "");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.GetDirectoryName(fullPath);

            try
            {
                var result = ComparePngFiles(fullPath, isolatedPath, null, Path.GetFileNameWithoutExtension(isolatedPath));
                WriteReport(outDir, result);
                EditorUtility.DisplayDialog(
                    "VisibilityCheck",
                    $"{result.verdict}\n{result.description}\nRaport: {outDir}",
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("VisibilityCheck — błąd", ex.Message, "OK");
            }
        }

        /// <summary>
        /// CLI: -executeMethod Ember.Quality.VisibilityCheck.VisibilityEditor.Run
        ///   -vcFull &lt;png&gt; -vcIsolated &lt;png&gt; [-vcOut &lt;dir&gt;] [-vcId &lt;id&gt;]
        ///   [-vcMinVisible 0.95] [-vcDelta 6]
        /// Exit: 0 PASS, 1 FAIL/WARN, 2 błąd wejścia.
        /// </summary>
        public static void Run()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var full = GetArg(args, "-vcFull");
                var isolated = GetArg(args, "-vcIsolated");
                var outDir = GetArg(args, "-vcOut") ?? "Library/VisibilityCheck";
                var id = GetArg(args, "-vcId");
                var options = new VisibilityOptions();
                if (float.TryParse(GetArg(args, "-vcMinVisible"), NumberStyles.Float, CultureInfo.InvariantCulture, out var minVis))
                    options.minVisibleFraction = minVis;
                if (int.TryParse(GetArg(args, "-vcDelta"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var delta))
                    options.colorDeltaThreshold = delta;

                if (string.IsNullOrEmpty(full) || string.IsNullOrEmpty(isolated))
                {
                    Console.Error.WriteLine("VisibilityCheck: wymagane -vcFull i -vcIsolated (ścieżki PNG).");
                    EditorApplication.Exit(2);
                    return;
                }

                Directory.CreateDirectory(outDir);
                var result = ComparePngFiles(full, isolated, options, id ?? Path.GetFileNameWithoutExtension(isolated));
                WriteReport(outDir, result);
                Console.WriteLine(VisibilityAnalyzer.FormatPolishReport(result));
                EditorApplication.Exit(result.Pass ? 0 : 1);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("VisibilityCheck błąd: " + ex);
                EditorApplication.Exit(2);
            }
        }

        public static VisibilityResult ComparePngFiles(
            string fullPath,
            string isolatedPath,
            VisibilityOptions options,
            string objectId)
        {
            var fullTex = LoadPng(fullPath);
            var isoTex = LoadPng(isolatedPath);
            try
            {
                if (fullTex.width != isoTex.width || fullTex.height != isoTex.height)
                    throw new ArgumentException(
                        $"Wymiary PNG się różnią: pełny {fullTex.width}×{fullTex.height}, izolowany {isoTex.width}×{isoTex.height}");

                return VisibilityAnalyzer.CompareIsolated(
                    fullTex.GetPixels32(),
                    isoTex.GetPixels32(),
                    fullTex.width,
                    fullTex.height,
                    options,
                    objectId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fullTex);
                UnityEngine.Object.DestroyImmediate(isoTex);
            }
        }

        public static void WriteReport(string outDir, VisibilityResult result)
        {
            Directory.CreateDirectory(outDir);
            var jsonPath = Path.Combine(outDir, "visibility.json");
            var mdPath = Path.Combine(outDir, "raport.md");
            File.WriteAllText(jsonPath, JsonUtility.ToJson(result, true), Encoding.UTF8);
            File.WriteAllText(mdPath, VisibilityAnalyzer.FormatPolishReport(result), Encoding.UTF8);
        }

        static Texture2D LoadPng(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Brak pliku PNG", path);
            var bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                throw new InvalidOperationException("Nie udało się wczytać PNG: " + path);
            }

            return tex;
        }

        static string GetArg(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }

            return null;
        }
    }
}
