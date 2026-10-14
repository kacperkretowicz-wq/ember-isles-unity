using System;
using System.Text;
using Ember.TintMask;
using NUnit.Framework;

public class TintMaskLogicTests
{
    const string FilterPixels = "255,0,128,0,100,210,50,255,80,250,21,0,180,33,190,255";
    static readonly string[] FilterPngs =
    {
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAABtJREFUeJxj+M/QwJByyeg/Q8AvUYYtivv+AwBDCwfYAAAAAAAAAABJRU5ErkJggg==",
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAABtJREFUeJxj/M/QwJB6adN/xoBfogwp6iv/AwBHWwf8AAAAAAAAAABJRU5ErkJggg==",
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAABpJREFUeJxj+s/QwJByyeg/U+CvqQwB/j0MAEPgBvYAAAAAAAAAAElFTkSuQmCC",
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAABtJREFUeJxj/s/QwPD00qf/zBd/XWWIsp7dAABY0gl+AAAAAAAAAABJRU5ErkJggg==",
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAABtJREFUeJxj+c/QwJB6adN/lsBfUxlS1FcyAABJtQeEAAAAAAAAAABJRU5ErkJggg=="
    };
    const string ZeroAlphaPng = "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABCAYAAAD5PA/NAAAAAXNSR0IArs4c6QAAABBJREFUeNpj+M/AwMCARAAAIe8D/UP7f0sAAAAASUVORK5CYII=";

    static readonly byte[] ZeroAlphaPixels = { 255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255 };
    static readonly double[] White = { 1, 1, 1 };
    static readonly double[] Red = { 1, 0, 0 };
    static readonly double[] Green = { 0, 1, 0 };
    static readonly double[] Blue = { 0, 0, 1 };

    [Test]
    public void RgbaMetadataReadsStrideAndRejectsMismatchedDimensions()
    {
        var atlas = RgbaMaskMetadata.Parse("{\"size\":[4,1],\"colorSpace\":\"linear\"}");
        Assert.That(atlas.Width, Is.EqualTo(4));
        Assert.That(atlas.Height, Is.EqualTo(1));
        Assert.That(atlas.Stride, Is.EqualTo(16));
        Assert.That(atlas.Channels, Is.EqualTo(4));
        Assert.That(atlas.ColorSpace, Is.EqualTo("linear"));
        Assert.That(atlas.AlphaIsVisibility, Is.False);

        var tint = RgbaMaskMetadata.Parse("{\"width\":2,\"height\":2,\"stride\":8,\"channels\":4,\"tint_color_space\":\"linear-data\",\"tint_alpha_is_visibility\":false,\"tint_channels\":{\"R\":\"drewno\",\"G\":\"ściany\",\"B\":\"obramowanie\",\"A\":\"dach\"}}");
        Assert.That(tint.Stride, Is.EqualTo(8));
        Assert.That(tint.ChannelLabels["R"], Is.EqualTo("drewno"));
        Assert.That(tint.ChannelLabels["A"], Is.EqualTo("dach"));
        Assert.That(RgbaMaskMetadata.Parse(TintJson(tint)).Width, Is.EqualTo(tint.Width));

        AssertMessage(() => RgbaMaskMetadata.Parse("{\"width\":4,\"height\":1,\"stride\":12,\"channels\":4,\"colorSpace\":\"linear\"}"), "stride");
        AssertMessage(() => RgbaMaskMetadata.Parse("{\"width\":4,\"height\":1,\"stride\":16,\"channels\":3,\"colorSpace\":\"linear\"}"), "4 kanałów");
        AssertMessage(() => RgbaMaskMetadata.Parse("{\"size\":[4,1],\"colorSpace\":\"srgb\"}"), "sRGB");
        AssertMessage(() => RgbaMaskMetadata.Parse("{\"width\":4,\"height\":1,\"stride\":16,\"channels\":4,\"colorSpace\":\"linear\",\"alphaIsVisibility\":true}"), "alfą");
        AssertMessage(() => RgbaMaskMetadata.Parse("{\"size\":[4,1],\"width\":3,\"height\":1,\"stride\":12,\"channels\":4,\"colorSpace\":\"linear\"}"), "Niezgodne wymiary");
        AssertMessage(() => RgbaMaskMetadata.Parse("{\"width\":4,\"height\":1,\"stride\":16,\"channels\":4}"), "colorSpace");
    }

    [Test]
    public void FileNamesDistinguishTintPngFromRawRgba()
    {
        var walls = RgbaMaskMetadata.ParseFileName("house/walls.tint@2x.png");
        Assert.That(walls.Stem, Is.EqualTo("walls"));
        Assert.That(walls.Kind, Is.EqualTo("tint"));
        Assert.That(walls.Scale, Is.EqualTo(2));
        Assert.That(walls.IsRaw, Is.False);
        var mask = RgbaMaskMetadata.ParseFileName("ready.mask@1x.rgba");
        Assert.That(mask.Kind, Is.EqualTo("mask"));
        Assert.That(mask.Scale, Is.EqualTo(1));
        Assert.That(mask.IsRaw, Is.True);
        AssertMessage(() => RgbaMaskMetadata.ParseFileName("walls.tint@3x.png"), "Nieznana nazwa");
    }

    [Test]
    public void RawRgbaBecomesPngWithoutSrgbCorrectionOrTouchingSpriteAlpha()
    {
        var metadata = RgbaMaskMetadata.Parse("{\"width\":4,\"height\":1,\"stride\":16,\"channels\":4,\"colorSpace\":\"linear\"}");
        var source = (byte[])ZeroAlphaPixels.Clone();
        var sprite = new byte[] { 1, 2, 3, 0, 4, 5, 6, 255, 7, 8, 9, 10, 11, 12, 13, 14 };
        var first = RgbaMaskBuffer.WithSprite(metadata, source, sprite, false);
        source[0] = 1;
        sprite[3] = 99;
        var second = RgbaMaskBuffer.FromRaw(metadata, first.Pixels);
        Assert.That(first.Pixels, Is.EqualTo(ZeroAlphaPixels));
        Assert.That(second.Pixels, Is.EqualTo(first.Pixels));
        Assert.That(first.SpriteAlpha, Is.EqualTo(new byte[] { 0, 255, 10, 14 }));
        Assert.That(HasChunk(first.ToPng(), "sRGB"), Is.False);

        var png = first.ToPng();
        var again = RgbaMaskBuffer.FromTintPng(metadata, png).ToPng();
        Assert.That(again, Is.EqualTo(png));
        Assert.That(TintPng.Decode(png, 4, 1), Is.EqualTo(ZeroAlphaPixels));

        var shortRaw = new byte[15];
        AssertMessage(() => RgbaMaskBuffer.FromRaw(metadata, shortRaw), "długość");
        AssertMessage(() => RgbaMaskBuffer.WithSprite(metadata, ZeroAlphaPixels, new byte[8], false), "Niezgodne wymiary");
    }

    [Test]
    public void TintPngFiltersMatchTheJsOracleAndRejectBrokenSizes()
    {
        var expected = Bytes(FilterPixels);
        for (var filter = 0; filter < FilterPngs.Length; filter++)
            Assert.That(TintPng.Decode(Convert.FromBase64String(FilterPngs[filter]), 2, 2), Is.EqualTo(expected), "filtr " + filter);

        var jsPng = Convert.FromBase64String(ZeroAlphaPng);
        Assert.That(HasChunk(jsPng, "sRGB"), Is.True);
        Assert.That(TintPng.Decode(jsPng, 4, 1), Is.EqualTo(ZeroAlphaPixels));

        var metadata = RgbaMaskMetadata.Parse("{\"size\":[2,2],\"colorSpace\":\"linear\"}");
        Assert.That(RgbaMaskBuffer.FromTintPng(metadata, Convert.FromBase64String(FilterPngs[4])).Pixels, Is.EqualTo(expected));
        AssertMessage(() => TintPng.Decode(jsPng, 1, 2), "rozmiarze");
        AssertMessage(() => TintPng.Decode(Sub(jsPng, 25), 4, 1), "Ucięta");
        AssertMessage(() => TintPng.Decode(new byte[8], 2, 2), "nie jest PNG");
        AssertMessage(() => RgbaMaskBuffer.FromTintPng(RgbaMaskMetadata.Parse("{\"size\":[4,1],\"colorSpace\":\"linear\"}"), Convert.FromBase64String(FilterPngs[0])), "rozmiarze");
    }

    [Test]
    public void ChannelOrderAndBlendMatchJsForRoofWallsPorchFlowersAndBuildings()
    {
        Assert.That(TintBlend.WeightChannel("walls"), Is.EqualTo(1));
        Assert.That(TintBlend.WeightChannel("trim"), Is.EqualTo(2));
        Assert.That(TintBlend.WeightChannel("roof"), Is.EqualTo(3));
        Assert.That(TintBlend.WeightChannel("porch"), Is.EqualTo(0));
        Assert.That(TintBlend.WeightChannel("door"), Is.EqualTo(0));
        Assert.That(TintBlend.WeightChannel("shutters"), Is.EqualTo(0));
        Assert.That(TintBlend.WoodChannel("walls"), Is.EqualTo(1));
        Assert.That(TintBlend.WoodChannel("roof"), Is.EqualTo(3));
        Assert.That(TintBlend.WoodChannel("porch"), Is.EqualTo(0));
        Assert.That(TintBlend.WoodChannel("trim"), Is.EqualTo(0));
        AssertMessage(() => TintBlend.WeightChannel("details"), "warstwa");

        var zones = TintBlend.NormalizeZones(new[] { "#ff0000", "#00ff00" });
        Assert.That(zones, Is.EqualTo(new[] { "#ff0000", "#00ff00", "#ffffff", "#ffffff" }));
        zones[0] = "#ffffff";
        Assert.That(TintBlend.NormalizeZones(new[] { "#ff0000" })[0], Is.EqualTo("#ff0000"));
        AssertMessage(() => TintBlend.NormalizeZones(new[] { "#fff", "#fff", "#fff", "#fff", "#fff" }), "cztery kolory");
        AssertMessage(() => TintBlend.NormalizeWoodChannel(4), "Kanał");
        AssertMessage(() => TintBlend.NormalizeWoodChannel(-1), "Kanał");
        Assert.That(Math.Abs(TintColor.SrgbToLinear(128 / 255.0) - 0.21586), Is.LessThan(0.0001));

        var flower = TintBlend.FlowerZones("#f5b8c8");
        Assert.That(flower, Is.EqualTo(new[] { "#f5b8c8", "#ffffff", "#ffffff", "#ffffff" }));
        var oak = TintColor.WoodRamp(new[] { "#67452d", "#997040", "#bf965b", "#e4c68f" });
        Assert.That(Pixel(oak, 0), Is.EqualTo(new byte[] { 103, 69, 45, 255 }));
        Assert.That(Pixel(oak, 128), Is.EqualTo(new byte[] { 172, 131, 78, 255 }));
        Assert.That(Pixel(oak, 255), Is.EqualTo(new byte[] { 228, 198, 143, 255 }));

        var wallZones = Zones(White, Red, White, White);
        var baseWall = new byte[] { 255, 255, 255, 255 };
        var maskWall = new byte[] { 0, 255, 0, 0 };
        AssertBlend(baseWall, maskWall, wallZones, TintBlend.WoodChannel("walls"), null, new byte[] { 255, 0, 0, 255 });
        Assert.That(baseWall, Is.EqualTo(new byte[] { 255, 255, 255, 255 }));
        Assert.That(maskWall, Is.EqualTo(new byte[] { 0, 255, 0, 0 }));

        AssertBlend(new byte[] { 180, 90, 40, 200 }, new byte[] { 0, 0, 0, 0 }, wallZones, 1, null, new byte[] { 180, 90, 40, 200 });
        AssertBlend(new byte[] { 255, 255, 255, 128 }, new byte[] { 255, 0, 0, 0 }, Zones(White, White, White, White), TintBlend.WoodChannel("porch"), oak, new byte[] { 228, 198, 143, 128 });
        AssertBlend(new byte[] { 200, 180, 160, 255 }, new byte[] { 0, 0, 0, 255 }, Zones(White, White, White, new[] { 0.2, 0.4, 0.6 }), TintBlend.WoodChannel("roof"), null, new byte[] { 87, 121, 145, 255 });
        AssertBlend(new byte[] { 255, 255, 255, 10 }, new byte[] { 0, 0, 0, 255 }, Zones(White, White, White, White), 3, oak, new byte[] { 228, 198, 143, 10 });
        AssertBlend(new byte[] { 128, 128, 128, 255 }, new byte[] { 255, 255, 0, 0 }, Zones(Red, Green, Blue, White), 0, null, new byte[] { 92, 92, 0, 255 });
        AssertBlend(new byte[] { 255, 128, 64, 77 }, new byte[] { 0, 128, 0, 0 }, wallZones, 1, null, new byte[] { 216, 92, 44, 77 });
        AssertBlend(new byte[] { 10, 20, 30, 0 }, new byte[] { 255, 0, 0, 0 }, wallZones, 0, null, new byte[] { 19, 19, 19, 0 });

        var flowerBase = new byte[] { 210, 180, 190, 240 };
        Assert.That(TintBlend.ApplyFlower(flowerBase, new byte[] { 0, 255, 0, 0 }, 1, 1, "#f5b8c8"), Is.EqualTo(flowerBase));
        Assert.That(TintBlend.ApplyFlower(new byte[] { 210, 180, 190, 255 }, new byte[] { 255, 0, 0, 0 }, 1, 1, flower[0]), Is.EqualTo(new byte[] { 180, 134, 146, 255 }));
        Assert.That(TintBlend.ApplyFlower(new byte[] { 210, 180, 190, 255 }, new byte[] { 128, 0, 0, 0 }, 1, 1, "#f5b8c8"), Is.EqualTo(new byte[] { 196, 159, 170, 255 }));

        var lawenda = new double[12];
        TintColor.PaintZoneLinear("#d1b1df", 0.33585607882957824, lawenda, 9);
        Assert.That(Math.Abs(lawenda[9] - 1.8984229084552768), Is.LessThan(1e-9));
        Assert.That(Math.Abs(lawenda[10] - 1.3090642139724731), Is.LessThan(1e-9));
        Assert.That(Math.Abs(lawenda[11] - 2.1971030309895476), Is.LessThan(1e-9));
        var paintedRoof = TintBlend.ApplyTintMask(new byte[] { 255, 255, 255, 255 }, new byte[] { 0, 0, 0, 255 }, 1, 1, lawenda, 3, null);
        Assert.That(paintedRoof, Is.EqualTo(new byte[] { 255, 255, 255, 255 }));

        var sprite = new byte[] { 9, 8, 7, 6 };
        Assert.That(TintBlend.BuildingUsesTintMask("house"), Is.True);
        Assert.That(TintBlend.BuildingUsesTintMask("greenhouse"), Is.False);
        Assert.That(TintBlend.BuildingUsesTintMask("stall"), Is.False);
        Assert.That(TintBlend.ApplyBuilding("greenhouse", sprite, new byte[] { 255, 0, 0, 0 }, 1, 1, wallZones, 1, null), Is.EqualTo(sprite));
        Assert.That(TintBlend.ApplyBuilding("stall", sprite, null, 1, 1, null, 0, null), Is.EqualTo(sprite));
        Assert.That(TintBlend.ApplyBuilding("house", baseWall, maskWall, 1, 1, wallZones, TintBlend.WoodChannel("walls"), null), Is.EqualTo(new byte[] { 255, 0, 0, 255 }));
        AssertMessage(() => TintBlend.BuildingUsesTintMask("barn"), "rodzina");
    }

    static void AssertBlend(byte[] baseSrgb, byte[] mask, double[] zones, int woodChannel, byte[] ramp, byte[] expected)
    {
        var once = TintBlend.ApplyTintMask(baseSrgb, mask, 1, 1, zones, woodChannel, ramp);
        var twice = TintBlend.ApplyTintMask(baseSrgb, mask, 1, 1, zones, woodChannel, ramp);
        Assert.That(once, Is.EqualTo(expected));
        Assert.That(twice, Is.EqualTo(once));
    }

    static double[] Zones(double[] a, double[] b, double[] c, double[] d)
    {
        return new[] { a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2], d[0], d[1], d[2] };
    }

    static byte[] Pixel(byte[] rgba, int index)
    {
        return new[] { rgba[index * 4], rgba[index * 4 + 1], rgba[index * 4 + 2], rgba[index * 4 + 3] };
    }

    static byte[] Bytes(string csv)
    {
        var parts = csv.Split(',');
        var bytes = new byte[parts.Length];
        for (var i = 0; i < parts.Length; i++) bytes[i] = byte.Parse(parts[i]);
        return bytes;
    }

    static byte[] Sub(byte[] source, int length)
    {
        var copy = new byte[length];
        Buffer.BlockCopy(source, 0, copy, 0, length);
        return copy;
    }

    static bool HasChunk(byte[] png, string type)
    {
        var offset = 8;
        while (offset + 12 <= png.Length)
        {
            var length = (png[offset] << 24) | (png[offset + 1] << 16) | (png[offset + 2] << 8) | png[offset + 3];
            var name = Encoding.ASCII.GetString(png, offset + 4, 4);
            if (name == type) return true;
            if (name == "IEND") return false;
            offset += length + 12;
        }
        return false;
    }

    static string TintJson(RgbaMaskMetadata metadata)
    {
        return "{\"width\":" + metadata.Width + ",\"height\":" + metadata.Height + ",\"stride\":" + metadata.Stride + ",\"channels\":" + metadata.Channels + ",\"colorSpace\":\"" + metadata.ColorSpace + "\"}";
    }

    static void AssertMessage(Action call, string fragment)
    {
        var error = Assert.Throws<ArgumentException>(delegate { call(); });
        Assert.That(error.Message, Does.Contain(fragment));
    }
}
