using System.Linq;
using Ember.Quality.ShadowContact;
using NUnit.Framework;
using UnityEngine;

namespace Ember.Quality.ShadowContact.Tests
{
    public class ShadowContactAnalyzerTests
    {
        static readonly Color32 OpaqueSprite = new Color32(220, 160, 90, 255);
        static readonly Color32 StrongShadow = new Color32(74, 64, 38, 128);

        [Test]
        public void FullContactPasses()
        {
            var sprite = Pixels(24, 20);
            var shadow = Pixels(24, 20);
            Fill(sprite, 24, 5, 3, 14, 10, OpaqueSprite);
            Fill(shadow, 24, 5, 10, 14, 14, StrongShadow);

            var result = Analyze(sprite, shadow, 24, 20);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Pass));
            Assert.That(result.contactCoveragePercent, Is.EqualTo(100f));
            Assert.That(result.problems, Is.Empty);
        }

        [Test]
        public void LegOutsideShadowFailsWithExactColumnRange()
        {
            var sprite = Pixels(30, 22);
            var shadow = Pixels(30, 22);
            Fill(sprite, 30, 5, 3, 14, 10, OpaqueSprite);
            Fill(sprite, 30, 15, 8, 19, 14, OpaqueSprite);
            Fill(shadow, 30, 5, 10, 14, 16, StrongShadow);

            var result = Analyze(sprite, shadow, 30, 22);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(result.contactGaps, Has.Length.EqualTo(1));
            Assert.That(result.contactGaps[0].xFrom, Is.EqualTo(15));
            Assert.That(result.contactGaps[0].xTo, Is.EqualTo(19));
            Assert.That(result.contactGaps[0].bottomYMin, Is.EqualTo(14));
            Assert.That(result.problems.Single(issue => issue.code == "CONTACT_GAP").description,
                Does.Contain("x=15–19").And.Contain("spód y=14"));
        }

        [Test]
        public void BottomJumpSeparatesOverhangFromGroundContactGap()
        {
            var sprite = Pixels(24, 22);
            var shadow = Pixels(24, 22);
            Fill(sprite, 24, 1, 3, 4, 5, OpaqueSprite);
            Fill(sprite, 24, 5, 8, 15, 16, OpaqueSprite);
            Fill(shadow, 24, 13, 16, 15, 19, StrongShadow);

            var result = Analyze(sprite, shadow, 24, 22);

            Assert.That(result.contactGaps, Has.Length.EqualTo(1));
            Assert.That(result.contactGaps[0].xFrom, Is.EqualTo(5));
            Assert.That(result.contactGaps[0].xTo, Is.EqualTo(12));
            Assert.That(result.contactGaps[0].bottomYMin, Is.EqualTo(16));
            Assert.That(result.contactGaps[0].bottomYMax, Is.EqualTo(16));
        }

        [Test]
        public void ExplicitUncoveredContactPointAlwaysFails()
        {
            var sprite = Pixels(24, 20);
            var shadow = Pixels(24, 20);
            Fill(sprite, 24, 5, 3, 14, 10, OpaqueSprite);
            Fill(shadow, 24, 5, 10, 14, 14, StrongShadow);
            var options = new ShadowContactOptions
            {
                contactPoints = new[] { new ShadowPixelPoint(20, 15, "stopa") }
            };

            var result = Analyze(sprite, shadow, 24, 20, options);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(result.problems.Any(issue =>
                issue.code == "CONTACT_POINT" && issue.description.Contains("stopa")), Is.True);
        }

        [Test]
        public void LargeSpillCanWarnOrFailAndReportsBoundingBox()
        {
            var sprite = Pixels(20, 20);
            var shadow = Pixels(20, 20);
            Fill(sprite, 20, 1, 1, 2, 2, OpaqueSprite);
            Fill(shadow, 20, 1, 2, 2, 3, StrongShadow);
            Fill(shadow, 20, 12, 12, 16, 16, StrongShadow);
            var warningOptions = new ShadowContactOptions
            {
                maxSpillPx = 2,
                spillWarnPercent = 20,
                spillFailPercent = 90
            };

            var warning = Analyze(sprite, shadow, 20, 20, warningOptions);
            Assert.That(warning.Verdict, Is.EqualTo(ShadowContactVerdict.Warn));
            Assert.That(warning.spillRegions, Has.Length.EqualTo(1));
            Assert.That(warning.spillRegions[0].xMin, Is.EqualTo(12));
            Assert.That(warning.spillRegions[0].yMin, Is.EqualTo(12));
            Assert.That(warning.spillRegions[0].xMax, Is.EqualTo(16));
            Assert.That(warning.spillRegions[0].yMax, Is.EqualTo(16));

            warningOptions.spillFailPercent = 50;
            var failure = Analyze(sprite, shadow, 20, 20, warningOptions);
            Assert.That(failure.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(failure.problems.Any(issue =>
                issue.code == "SHADOW_SPILL" && issue.severity == "FAIL"), Is.True);
        }

        [Test]
        public void LowAlphaFailsVisibilityAndHigherAlphaPasses()
        {
            var sprite = Pixels(24, 20);
            Fill(sprite, 24, 5, 3, 14, 10, OpaqueSprite);
            var weak = Pixels(24, 20);
            var strong = Pixels(24, 20);
            Fill(weak, 24, 5, 10, 14, 14, new Color32(74, 64, 38, 30));
            Fill(strong, 24, 5, 10, 14, 14, new Color32(74, 64, 38, 100));

            var weakResult = Analyze(sprite, weak, 24, 20);
            var strongResult = Analyze(sprite, strong, 24, 20);

            Assert.That(weakResult.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(weakResult.problems.Any(issue => issue.code == "INVISIBLE_SHADOW"), Is.True);
            Assert.That(weakResult.requiredAlphaForDeltaLStar, Is.InRange(0.24f, 0.27f));
            Assert.That(strongResult.Verdict, Is.EqualTo(ShadowContactVerdict.Pass));
            Assert.That(strongResult.deltaLStar, Is.GreaterThanOrEqualTo(8f));
        }

        [Test]
        public void DifferentDimensionsReturnConsistencyError()
        {
            var result = ShadowContactAnalyzer.Analyze(
                Pixels(10, 10), 10, 10,
                Pixels(11, 10), 11, 10);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(result.dimensionsMatch, Is.False);
            Assert.That(result.problems.Single().code, Is.EqualTo("DIMENSIONS"));
        }

        [Test]
        public void IgnoredXRangeDoesNotCreateFailure()
        {
            var sprite = Pixels(30, 22);
            var shadow = Pixels(30, 22);
            Fill(sprite, 30, 5, 3, 14, 10, OpaqueSprite);
            Fill(sprite, 30, 15, 8, 19, 14, OpaqueSprite);
            Fill(shadow, 30, 5, 10, 14, 16, StrongShadow);
            var options = new ShadowContactOptions
            {
                ignoredXRanges = new[] { new ShadowIgnoreRange(15, 19) }
            };

            var result = Analyze(sprite, shadow, 30, 22, options);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Pass));
            Assert.That(result.contactGaps, Is.Empty);
            Assert.That(result.evaluatedContactColumns, Is.EqualTo(10));
        }

        [Test]
        public void PivotMustLieInShadowWhenProvided()
        {
            var sprite = Pixels(24, 20);
            var shadow = Pixels(24, 20);
            Fill(sprite, 24, 5, 3, 14, 10, OpaqueSprite);
            Fill(shadow, 24, 5, 10, 14, 14, StrongShadow);
            var options = new ShadowContactOptions
            {
                hasPivot = true,
                pivot = new ShadowPixelPoint(20, 18, "pivot")
            };

            var result = Analyze(sprite, shadow, 24, 20, options);

            Assert.That(result.Verdict, Is.EqualTo(ShadowContactVerdict.Fail));
            Assert.That(result.problems.Any(issue => issue.code == "PIVOT_OUTSIDE_SHADOW"), Is.True);
        }

        static ShadowContactResult Analyze(
            Color32[] sprite,
            Color32[] shadow,
            int width,
            int height,
            ShadowContactOptions options = null)
        {
            return ShadowContactAnalyzer.Analyze(sprite, width, height, shadow, width, height, options);
        }

        static Color32[] Pixels(int width, int height)
        {
            return new Color32[width * height];
        }

        static void Fill(
            Color32[] pixels,
            int width,
            int xFrom,
            int yFrom,
            int xTo,
            int yTo,
            Color32 color)
        {
            for (var y = yFrom; y <= yTo; y++)
            for (var x = xFrom; x <= xTo; x++)
                pixels[y * width + x] = color;
        }
    }
}
