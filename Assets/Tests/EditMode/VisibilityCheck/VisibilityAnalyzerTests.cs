using System.Collections.Generic;
using Ember.Quality.VisibilityCheck;
using NUnit.Framework;
using UnityEngine;

public class VisibilityAnalyzerTests
{
    [Test]
    public void CompareIsolated_FullyVisible_Passes()
    {
        const int w = 32, h = 32;
        var isolated = SolidRect(w, h, 8, 8, 16, 16, new Color32(10, 200, 10, 255));
        var full = (Color32[])isolated.Clone();
        var result = VisibilityAnalyzer.CompareIsolated(full, isolated, w, h, null, "stragan");
        Assert.That(result.Pass, Is.True, result.description);
        Assert.That(result.obscuredPixels, Is.EqualTo(0));
        Assert.That(result.opaquePixels, Is.EqualTo(16 * 16));
        Assert.That(result.visibleFraction, Is.EqualTo(1f).Within(0.001f));
        Assert.That(result.verdict, Is.EqualTo("PASS"));
    }

    [Test]
    public void CompareIsolated_RoofCoversHalf_Fails()
    {
        const int w = 40, h = 40;
        var green = new Color32(20, 180, 20, 255);
        var roof = new Color32(180, 60, 40, 255);
        var isolated = SolidRect(w, h, 5, 5, 20, 20, green);
        var full = (Color32[])isolated.Clone();
        // Dach zasłania lewą połowę straganu.
        FillRect(full, w, 5, 5, 10, 20, roof);
        var options = new VisibilityOptions { minVisibleFraction = 0.95f, minOpaquePixels = 50 };
        var result = VisibilityAnalyzer.CompareIsolated(full, isolated, w, h, options, "G03");
        Assert.That(result.Pass, Is.False);
        Assert.That(result.verdict, Is.EqualTo("FAIL"));
        Assert.That(result.obscuredPixels, Is.EqualTo(10 * 20));
        Assert.That(result.visibleFraction, Is.EqualTo(0.5f).Within(0.01f));
        Assert.That(result.samples.Length, Is.GreaterThan(0));
        Assert.That(result.issues[0].code, Is.EqualTo("zasloniety"));
    }

    [Test]
    public void CompareIsolated_SlightEdgeDiff_WithinDelta_StillPass()
    {
        const int w = 16, h = 16;
        var isolated = SolidRect(w, h, 2, 2, 12, 12, new Color32(50, 50, 50, 255));
        var full = (Color32[])isolated.Clone();
        // Szum poniżej progu Δ=6.
        full[5 * w + 5] = new Color32(52, 51, 50, 255);
        var options = new VisibilityOptions { colorDeltaThreshold = 6, minOpaquePixels = 10 };
        var result = VisibilityAnalyzer.CompareIsolated(full, isolated, w, h, options, "rabata");
        Assert.That(result.Pass, Is.True, result.description);
        Assert.That(result.obscuredPixels, Is.EqualTo(0));
    }

    [Test]
    public void CompareIsolated_SubjectOutsideRoi_FailsInFrame()
    {
        const int w = 20, h = 20;
        var isolated = SolidRect(w, h, 0, 0, 4, 4, new Color32(1, 2, 3, 255));
        var full = (Color32[])isolated.Clone();
        var options = new VisibilityOptions
        {
            roi = new RectInt(8, 8, 8, 8),
            minOpaquePixels = 1
        };
        var result = VisibilityAnalyzer.CompareIsolated(full, isolated, w, h, options, "tabliczka");
        Assert.That(result.inFrame, Is.False);
        Assert.That(result.Pass, Is.False);
        Assert.That(result.opaquePixels, Is.EqualTo(0));
    }

    [Test]
    public void CompareMask_UsesExpectedColor()
    {
        const int w = 10, h = 10;
        var expected = new Color32(100, 100, 100, 255);
        var mask = new byte[w * h];
        var full = new Color32[w * h];
        for (var i = 0; i < mask.Length; i++)
        {
            mask[i] = 255;
            full[i] = expected;
        }

        // 3 zasłonięte piksele.
        full[0] = new Color32(255, 0, 0, 255);
        full[1] = new Color32(255, 0, 0, 255);
        full[2] = new Color32(255, 0, 0, 255);
        var options = new VisibilityOptions { minVisibleFraction = 0.99f, minOpaquePixels = 5 };
        var result = VisibilityAnalyzer.CompareMask(full, mask, w, h, expected, options, "studnia");
        Assert.That(result.obscuredPixels, Is.EqualTo(3));
        Assert.That(result.Pass, Is.False);
    }

    [Test]
    public void SimulateDepth_HigherOrderOccludesKey()
    {
        const int w = 8, h = 8;
        var stall = new byte[w * h];
        var house = new byte[w * h];
        FillMaskRect(stall, w, 1, 1, 6, 6, 255);
        FillMaskRect(house, w, 2, 2, 4, 4, 255);
        var layers = new List<VisibilitySpriteLayer>
        {
            new VisibilitySpriteLayer { id = "stragan", sortingOrder = 100, maskAlpha = stall },
            new VisibilitySpriteLayer { id = "dom", sortingOrder = 200, maskAlpha = house }
        };
        var options = new VisibilityOptions { minVisibleFraction = 0.95f, minOpaquePixels = 10 };
        var result = VisibilityAnalyzer.SimulateDepthOcclusion(layers, "stragan", w, h, options);
        Assert.That(result.Pass, Is.False, result.description);
        Assert.That(result.obscuredPixels, Is.EqualTo(16));
        Assert.That(result.opaquePixels, Is.EqualTo(36));
    }

    [Test]
    public void SimulateDepth_KeyOnTop_Passes()
    {
        const int w = 8, h = 8;
        var stall = new byte[w * h];
        var bush = new byte[w * h];
        FillMaskRect(stall, w, 1, 1, 6, 6, 255);
        FillMaskRect(bush, w, 2, 2, 4, 4, 255);
        var layers = new List<VisibilitySpriteLayer>
        {
            new VisibilitySpriteLayer { id = "stragan", sortingOrder = 300, maskAlpha = stall },
            new VisibilitySpriteLayer { id = "krzak", sortingOrder = 100, maskAlpha = bush }
        };
        var result = VisibilityAnalyzer.SimulateDepthOcclusion(
            layers, "stragan", w, h, new VisibilityOptions { minOpaquePixels = 10 });
        Assert.That(result.Pass, Is.True, result.description);
        Assert.That(result.obscuredPixels, Is.EqualTo(0));
    }

    [Test]
    public void WarnBand_BetweenFailAndWarnThresholds()
    {
        const int w = 20, h = 20;
        var green = new Color32(0, 200, 0, 255);
        var red = new Color32(200, 0, 0, 255);
        var isolated = SolidRect(w, h, 0, 0, 20, 20, green); // 400 px
        var full = (Color32[])isolated.Clone();
        // Zasłoń 3% (12 px) — FAIL przy 95%, WARN przy 98% → WARN.
        FillRect(full, w, 0, 0, 4, 3, red);
        var options = new VisibilityOptions
        {
            minVisibleFraction = 0.95f,
            warnVisibleFraction = 0.98f,
            minOpaquePixels = 50
        };
        var result = VisibilityAnalyzer.CompareIsolated(full, isolated, w, h, options, "szklarnia");
        Assert.That(result.verdict, Is.EqualTo("WARN"), result.description);
        Assert.That(result.Pass, Is.False);
    }

    [Test]
    public void FormatPolishReport_ContainsVerdictAndSamples()
    {
        const int w = 10, h = 10;
        var isolated = SolidRect(w, h, 0, 0, 10, 10, new Color32(1, 1, 1, 255));
        var full = (Color32[])isolated.Clone();
        FillRect(full, w, 0, 0, 10, 10, new Color32(9, 9, 9, 255));
        var result = VisibilityAnalyzer.CompareIsolated(
            full, isolated, w, h,
            new VisibilityOptions { minOpaquePixels = 1, minVisibleFraction = 1f },
            "drzwi");
        var md = VisibilityAnalyzer.FormatPolishReport(result);
        Assert.That(md, Does.Contain("FAIL"));
        Assert.That(md, Does.Contain("drzwi"));
        Assert.That(md, Does.Contain("Przykłady"));
    }

    [Test]
    public void TooFewOpaquePixels_Fails()
    {
        const int w = 8, h = 8;
        var isolated = new Color32[w * h];
        isolated[0] = new Color32(1, 2, 3, 255);
        var full = (Color32[])isolated.Clone();
        var result = VisibilityAnalyzer.CompareIsolated(
            full, isolated, w, h,
            new VisibilityOptions { minOpaquePixels = 100 },
            "maly");
        Assert.That(result.Pass, Is.False);
        Assert.That(result.issues[0].code, Is.EqualTo("za-malo-rdzenia"));
    }

    static Color32[] SolidRect(int w, int h, int x, int y, int rw, int rh, Color32 color)
    {
        var pixels = new Color32[w * h];
        FillRect(pixels, w, x, y, rw, rh, color);
        return pixels;
    }

    static void FillRect(Color32[] pixels, int w, int x, int y, int rw, int rh, Color32 color)
    {
        for (var yy = y; yy < y + rh; yy++)
        for (var xx = x; xx < x + rw; xx++)
            pixels[yy * w + xx] = color;
    }

    static void FillMaskRect(byte[] mask, int w, int x, int y, int rw, int rh, byte alpha)
    {
        for (var yy = y; yy < y + rh; yy++)
        for (var xx = x; xx < x + rw; xx++)
            mask[yy * w + xx] = alpha;
    }
}
