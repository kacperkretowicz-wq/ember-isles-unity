using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ember.Quality.GoldenFrame
{
    public static class GoldenFrameAnalyzer
    {
        public static GoldenFrameReport Compare(
            Color32[] candidate,
            Color32[] golden,
            int width,
            int height,
            GoldenFrameOptions options,
            string wzorzecId = null,
            string candidatePath = null,
            string goldenPath = null)
        {
            if (options == null) options = new GoldenFrameOptions();
            GoldenFrameImaging.EnsureSameSize(candidate, width, height, golden, width, height);

            var report = new GoldenFrameReport
            {
                wzorzecId = wzorzecId ?? "",
                candidatePath = candidatePath ?? "",
                goldenPath = goldenPath ?? "",
                width = width,
                height = height,
                meanDifference = GoldenFrameImaging.MeanAbsoluteDifference(candidate, golden),
                findings = new List<GoldenFrameFinding>()
            };

            int cols = Math.Min(options.diffColumns, width);
            int rows = Math.Min(options.diffRows, height);
            if (cols < 1) cols = 1;
            if (rows < 1) rows = 1;
            var means = GoldenFrameImaging.CellMeanDifferences(
                candidate, golden, width, height, cols, rows);
            report.totalCells = means.Length;
            int fail = 0;
            for (int i = 0; i < means.Length; i++)
            {
                bool cellPass = means[i] <= options.maxMeanDifference;
                if (!cellPass) fail++;
                int col = i % options.diffColumns;
                int row = i / options.diffColumns;
                report.findings.Add(new GoldenFrameFinding
                {
                    id = $"komorka-{col}-{row}",
                    pass = cellPass,
                    value = means[i],
                    x = col * width / options.diffColumns,
                    y = row * height / options.diffRows,
                    message = cellPass
                        ? $"Komórka ({col},{row}) OK (Δ={means[i]:0.###})"
                        : $"Komórka ({col},{row}) FAIL (Δ={means[i]:0.###} > {options.maxMeanDifference})"
                });
            }

            report.failCells = fail;
            float fraction = report.totalCells == 0 ? 0f : (float)fail / report.totalCells;
            bool sizeOk = true;
            report.findings.Insert(0, new GoldenFrameFinding
            {
                id = "rozmiar",
                pass = sizeOk,
                value = width,
                message = $"Rozmiar zgodny: {width}×{height}"
            });
            report.findings.Insert(1, new GoldenFrameFinding
            {
                id = "srednia",
                pass = report.meanDifference <= options.maxMeanDifference,
                value = report.meanDifference,
                message = report.meanDifference <= options.maxMeanDifference
                    ? $"Średnia różnica OK: {report.meanDifference:0.###}"
                    : $"Średnia różnica FAIL: {report.meanDifference:0.###} > {options.maxMeanDifference}"
            });
            report.findings.Insert(2, new GoldenFrameFinding
            {
                id = "udzial-fail",
                pass = fraction <= options.maxFailCellFraction,
                value = fraction,
                message = fraction <= options.maxFailCellFraction
                    ? $"Udział komórek FAIL OK: {fail}/{report.totalCells} ({fraction:0.###})"
                    : $"Udział komórek FAIL: {fail}/{report.totalCells} ({fraction:0.###} > {options.maxFailCellFraction})"
            });

            report.pass = report.findings.TrueForAll(f => f.pass);
            return report;
        }

        public static GoldenFrameRegistry LoadRegistry(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return new GoldenFrameRegistry();
            var json = File.ReadAllText(path);
            var reg = JsonUtility.FromJson<GoldenFrameRegistry>(json);
            return reg ?? new GoldenFrameRegistry();
        }

        public static GoldenFrameEntry FindApproved(GoldenFrameRegistry registry, string id)
        {
            if (registry?.wzorce == null) return null;
            foreach (var e in registry.wzorce)
            {
                if (e != null && e.id == id && e.status == "zatwierdzony")
                    return e;
            }
            return null;
        }

        public static string FormatPolishReport(GoldenFrameReport report)
        {
            if (report == null) return "Brak raportu.";
            var lines = new List<string>
            {
                report.pass ? "WYNIK: PASS" : "WYNIK: FAIL",
                $"Wzorzec: {report.wzorzecId}",
                $"Kandydat: {report.candidatePath}",
                $"Złoty kadr: {report.goldenPath}",
                $"Rozmiar: {report.width}×{report.height}",
                $"Średnia Δ: {report.meanDifference:0.###}",
                $"Komórki FAIL: {report.failCells}/{report.totalCells}",
                ""
            };
            foreach (var f in report.findings)
            {
                if (!f.pass)
                    lines.Add($"- BŁĄD [{f.id}] x={f.x} y={f.y}: {f.message}");
            }
            if (report.pass)
                lines.Add("Brak błędów względem zatwierdzonego wzorca.");
            return string.Join("\n", lines);
        }
    }
}
