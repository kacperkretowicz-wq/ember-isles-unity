using System;
using System.IO;
using Ember.Quality.TintCoverage;
using Ember.TintMask;
using NUnit.Framework;

namespace Ember.Quality.TintCoverage.Tests
{
    public class TintCoverageAnalyzerTests
    {
        [Test]
        public void FullMaskAndExtremeTintHaveNoHoles()
        {
            var sprite = SolidSprite(8, 8, 180, 150, 100, 255);
            var mask = Mask(8, 8, 0, 255);

            var result = Analyze(sprite, 8, 8, mask, 8, 8);

            Assert.That(result.Verdict, Is.EqualTo(TintCoverageVerdict.Pass));
            Assert.That(result.coveringPixels, Is.EqualTo(64));
            Assert.That(result.holePixels, Is.Zero);
            Assert.That(result.clusters, Is.Empty);
            Assert.That(result.tintedPixels, Is.Not.EqualTo(sprite));
        }

        [Test]
        public void ZeroWeightHoleFailsAndReportsExactBoundingBox()
        {
            var sprite = SolidSprite(10, 10, 170, 140, 90, 255);
            var mask = Mask(10, 10, 0, 255);
            ClearMask(mask, 10, 4, 4, 5, 5);

            var result = Analyze(sprite, 10, 10, mask, 10, 10);

            Assert.That(result.Verdict, Is.EqualTo(TintCoverageVerdict.Fail));
            Assert.That(result.holePixels, Is.EqualTo(4));
            Assert.That(result.missingWeightHolePixels, Is.EqualTo(4));
            Assert.That(result.holePercent, Is.EqualTo(4f));
            Assert.That(result.clusters, Has.Length.EqualTo(1));
            Assert.That(result.clusters[0].xMin, Is.EqualTo(4));
            Assert.That(result.clusters[0].yMin, Is.EqualTo(4));
            Assert.That(result.clusters[0].xMax, Is.EqualTo(5));
            Assert.That(result.clusters[0].yMax, Is.EqualTo(5));
        }

        [Test]
        public void EmptyMaskOnOpaqueSpriteFails()
        {
            var sprite = SolidSprite(8, 8, 100, 130, 160, 255);
            var mask = new byte[8 * 8 * 4];

            var result = Analyze(sprite, 8, 8, mask, 8, 8);

            Assert.That(result.Verdict, Is.EqualTo(TintCoverageVerdict.Fail));
            Assert.That(result.holePixels, Is.EqualTo(64));
            Assert.That(result.holePercent, Is.EqualTo(100f));
            Assert.That(result.clusters, Has.Length.EqualTo(1));
            Assert.That(result.clusters[0].xMin, Is.Zero);
            Assert.That(result.clusters[0].yMin, Is.Zero);
            Assert.That(result.clusters[0].xMax, Is.EqualTo(7));
            Assert.That(result.clusters[0].yMax, Is.EqualTo(7));
        }

        [Test]
        public void TransparentSpritePixelsAreIgnored()
        {
            var sprite = SolidSprite(6, 6, 200, 120, 80, 0);
            var mask = new byte[6 * 6 * 4];

            var result = Analyze(sprite, 6, 6, mask, 6, 6);

            Assert.That(result.Verdict, Is.EqualTo(TintCoverageVerdict.Pass));
            Assert.That(result.coveringPixels, Is.Zero);
            Assert.That(result.holePixels, Is.Zero);
            Assert.That(result.description, Does.Contain("nie ma pikseli"));
        }

        [Test]
        public void DifferentDimensionsReturnPolishFailure()
        {
            var result = Analyze(
                SolidSprite(4, 4, 150, 120, 90, 255), 4, 4,
                Mask(5, 4, 0, 255), 5, 4);

            Assert.That(result.Verdict, Is.EqualTo(TintCoverageVerdict.Fail));
            Assert.That(result.dimensionsMatch, Is.False);
            Assert.That(result.description,
                Does.Contain("różne wymiary").And.Contain("4×4").And.Contain("5×4"));
        }

        [Test]
        public void NamedLayerUsesOnlyItsChannel()
        {
            var sprite = SolidSprite(5, 5, 160, 130, 90, 255);
            var redOnlyMask = Mask(5, 5, 0, 255);
            var walls = new TintCoverageOptions { layer = "walls" };

            var missingWalls = TintCoverageAnalyzer.Analyze(
                sprite, 5, 5, redOnlyMask, 5, 5, walls);

            Assert.That(missingWalls.Verdict, Is.EqualTo(TintCoverageVerdict.Fail));
            Assert.That(missingWalls.missingWeightHolePixels, Is.EqualTo(25));

            var greenMask = Mask(5, 5, 1, 255);
            var coveredWalls = TintCoverageAnalyzer.Analyze(
                sprite, 5, 5, greenMask, 5, 5, walls);
            Assert.That(coveredWalls.Verdict, Is.EqualTo(TintCoverageVerdict.Pass));
            Assert.That(coveredWalls.holePixels, Is.Zero);
        }

        [Test]
        public void BatchFindsPairAndWritesJsonPreviewAndPolishReport()
        {
            var root = Path.Combine(
                Path.GetTempPath(), "tint-coverage-tests-" + Guid.NewGuid().ToString("N"));
            var input = Path.Combine(root, "input");
            var output = Path.Combine(root, "output");
            Directory.CreateDirectory(input);
            try
            {
                File.WriteAllBytes(
                    Path.Combine(input, "dom.png"),
                    TintPng.Encode(4, 4, SolidSprite(4, 4, 160, 120, 80, 255)));
                File.WriteAllBytes(
                    Path.Combine(input, "dom_mask.png"),
                    TintPng.Encode(4, 4, Mask(4, 4, 0, 255)));

                var pairs = TintCoveragePairFinder.FindDirectory(input);
                var reports = TintCoverageBatch.Run(pairs, output, new TintCoverageOptions());

                Assert.That(pairs, Has.Count.EqualTo(1));
                Assert.That(reports[0].result.Verdict, Is.EqualTo(TintCoverageVerdict.Pass));
                Assert.That(File.Exists(Path.Combine(output, "dom.tintcoverage.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(output, "dom.tintcoverage.png")), Is.True);
                Assert.That(File.Exists(Path.Combine(output, "wyniki.tintcoverage.json")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(output, "raport.md")),
                    Does.Contain("Raport pokrycia tintem").And.Contain("| dom | PASS |"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void InvalidBufferLengthThrows()
        {
            var error = Assert.Throws<ArgumentException>(() =>
                Analyze(new byte[15], 2, 2, new byte[16], 2, 2));
            Assert.That(error.Message, Does.Contain("sprite"));
        }

        static TintCoverageResult Analyze(
            byte[] sprite,
            int spriteWidth,
            int spriteHeight,
            byte[] mask,
            int maskWidth,
            int maskHeight)
        {
            return TintCoverageAnalyzer.Analyze(
                sprite, spriteWidth, spriteHeight,
                mask, maskWidth, maskHeight,
                new TintCoverageOptions());
        }

        static byte[] SolidSprite(
            int width,
            int height,
            byte red,
            byte green,
            byte blue,
            byte alpha)
        {
            var pixels = new byte[width * height * 4];
            for (var offset = 0; offset < pixels.Length; offset += 4)
            {
                pixels[offset] = red;
                pixels[offset + 1] = green;
                pixels[offset + 2] = blue;
                pixels[offset + 3] = alpha;
            }
            return pixels;
        }

        static byte[] Mask(int width, int height, int channel, byte weight)
        {
            var pixels = new byte[width * height * 4];
            for (var offset = channel; offset < pixels.Length; offset += 4) pixels[offset] = weight;
            return pixels;
        }

        static void ClearMask(
            byte[] mask,
            int width,
            int xMin,
            int yMin,
            int xMax,
            int yMax)
        {
            for (var y = yMin; y <= yMax; y++)
            for (var x = xMin; x <= xMax; x++)
            {
                var offset = (y * width + x) * 4;
                for (var channel = 0; channel < 4; channel++) mask[offset + channel] = 0;
            }
        }
    }
}
