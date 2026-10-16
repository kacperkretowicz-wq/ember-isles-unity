using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.GoldenFrame
{
    /// <summary>
    /// Batchmode: -executeMethod Ember.Quality.GoldenFrame.GoldenFrameCli.Run
    ///   -gfCandidate PATH -gfGolden PATH -gfOut DIR [-gfId ID]
    /// </summary>
    public static class GoldenFrameCli
    {
        public static void Run()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                string candidate = Arg(args, "-gfCandidate");
                string golden = Arg(args, "-gfGolden");
                string outDir = Arg(args, "-gfOut");
                string id = Arg(args, "-gfId") ?? "compare";
                if (string.IsNullOrEmpty(candidate) || string.IsNullOrEmpty(golden) || string.IsNullOrEmpty(outDir))
                    throw new ArgumentException("Wymagane: -gfCandidate, -gfGolden, -gfOut");

                var report = GoldenFrameEditor.RunCompare(candidate, golden, outDir, id);
                EditorApplication.Exit(report.pass ? 0 : 1);
            }
            catch (Exception ex)
            {
                Debug.LogError("[GoldenFrame] " + ex.Message);
                EditorApplication.Exit(2);
            }
        }

        static string Arg(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
