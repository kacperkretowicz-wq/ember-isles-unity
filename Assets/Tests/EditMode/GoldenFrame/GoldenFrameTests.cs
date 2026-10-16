using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Ember.Quality.GoldenFrame.Tests
{
    public class GoldenFrameTests
    {
        static readonly Color32 Red = new Color32(200, 40, 40, 255);
        static readonly Color32 Blue = new Color32(40, 40, 200, 255);
        static readonly Color32 NearRed = new Color32(195, 45, 40, 255);

        [Test]
        public void IdenticalImagesPassWithZeroMean()
        {
            var a = GoldenFrameImaging.Solid(8, 8, Red);
            var b = GoldenFrameImaging.Solid(8, 8, Red);
            var report = GoldenFrameAnalyzer.Compare(a, b, 8, 8, new GoldenFrameOptions
            {
                maxMeanDifference = 12f,
                diffColumns = 4,
                diffRows = 4,
                maxFailCellFraction = 0.05f
            }, "t-ident");

            Assert.That(report.pass, Is.True);
            Assert.That(report.meanDifference, Is.EqualTo(0f));
            Assert.That(report.failCells, Is.EqualTo(0));
            Assert.That(report.findings.All(f => f.pass), Is.True);
        }

        [Test]
        public void LargeDifferenceFailsMeanAndCells()
        {
            var a = GoldenFrameImaging.Solid(8, 8, Red);
            var b = GoldenFrameImaging.Solid(8, 8, Blue);
            var report = GoldenFrameAnalyzer.Compare(a, b, 8, 8, new GoldenFrameOptions
            {
                maxMeanDifference = 12f,
                diffColumns = 2,
                diffRows = 2,
                maxFailCellFraction = 0.05f
            }, "t-diff");

            Assert.That(report.pass, Is.False);
            Assert.That(report.meanDifference, Is.GreaterThan(12f));
            Assert.That(report.failCells, Is.EqualTo(4));
            Assert.That(report.findings.Any(f => f.id == "srednia" && !f.pass), Is.True);
        }

        [Test]
        public void SmallDifferenceWithinTolerancePasses()
        {
            var a = GoldenFrameImaging.Solid(4, 4, Red);
            var b = GoldenFrameImaging.Solid(4, 4, NearRed);
            var report = GoldenFrameAnalyzer.Compare(a, b, 4, 4, new GoldenFrameOptions
            {
                maxMeanDifference = 12f,
                diffColumns = 2,
                diffRows = 2,
                maxFailCellFraction = 0.25f
            });

            Assert.That(report.meanDifference, Is.LessThan(12f));
            Assert.That(report.pass, Is.True);
        }

        [Test]
        public void MismatchedSizeThrows()
        {
            var a = GoldenFrameImaging.Solid(4, 4, Red);
            var b = GoldenFrameImaging.Solid(8, 4, Red);
            Assert.Throws<System.ArgumentException>(() =>
                GoldenFrameAnalyzer.Compare(a, b, 4, 4, new GoldenFrameOptions()));
        }

        [Test]
        public void DifferenceMapHighlightsChangedPixels()
        {
            var a = GoldenFrameImaging.Solid(2, 1, Red);
            var b = new[] { Red, Blue };
            var map = GoldenFrameImaging.BuildDifferenceMap(a, b, 2, 1);
            Assert.That(map[0].r, Is.EqualTo(0));
            Assert.That(map[1].r, Is.GreaterThan(0));
        }

        [Test]
        public void CellGridCoversAllPixels()
        {
            var a = GoldenFrameImaging.Solid(10, 10, Red);
            var b = GoldenFrameImaging.Solid(10, 10, Red);
            var means = GoldenFrameImaging.CellMeanDifferences(a, b, 10, 10, 5, 5);
            Assert.That(means.Length, Is.EqualTo(25));
            Assert.That(means.All(m => m == 0f), Is.True);
        }

        [Test]
        public void FindApprovedIgnoresPending()
        {
            var reg = new GoldenFrameRegistry();
            reg.wzorce.Add(new GoldenFrameEntry { id = "a", status = "oczekuje" });
            reg.wzorce.Add(new GoldenFrameEntry { id = "b", status = "zatwierdzony", zatwierdzony = "x.png" });
            Assert.That(GoldenFrameAnalyzer.FindApproved(reg, "a"), Is.Null);
            Assert.That(GoldenFrameAnalyzer.FindApproved(reg, "b").zatwierdzony, Is.EqualTo("x.png"));
        }

        [Test]
        public void PolishReportContainsWynik()
        {
            var a = GoldenFrameImaging.Solid(4, 4, Red);
            var report = GoldenFrameAnalyzer.Compare(a, a, 4, 4, new GoldenFrameOptions
            {
                diffColumns = 2,
                diffRows = 2
            }, "demo");
            var text = GoldenFrameAnalyzer.FormatPolishReport(report);
            Assert.That(text, Does.Contain("WYNIK: PASS"));
            Assert.That(text, Does.Contain("demo"));
        }

        [Test]
        public void OptionsRejectInvalidGrid()
        {
            var a = GoldenFrameImaging.Solid(4, 4, Red);
            Assert.Throws<System.ArgumentException>(() =>
                GoldenFrameImaging.CellMeanDifferences(a, a, 4, 4, 0, 2));
            Assert.Throws<System.ArgumentException>(() =>
                GoldenFrameImaging.CellMeanDifferences(a, a, 4, 4, 8, 8));
        }

        [Test]
        public void EmptyRegistryLoadsSafely()
        {
            var reg = GoldenFrameAnalyzer.LoadRegistry("/nonexistent/golden-frame-registry.json");
            Assert.That(reg, Is.Not.Null);
            Assert.That(reg.wzorce, Is.Not.Null);
            Assert.That(reg.wzorce.Count, Is.EqualTo(0));
        }
    }
}
