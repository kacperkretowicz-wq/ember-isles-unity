using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Ember.Quality.ZoomSheet.Tests
{
    public class ZoomSheetTests
    {
        static readonly Color32 SolidColor = new Color32(90, 140, 190, 255);

        [Test]
        public void BoxFilterAveragesTwoByTwoCheckerboard()
        {
            var pixels = new[]
            {
                Black(), White(),
                White(), Black()
            };

            var result = ZoomSheetImaging.DownsampleBox(pixels, 2, 2, 2);

            Assert.That(result.Width, Is.EqualTo(1));
            Assert.That(result.Height, Is.EqualTo(1));
            Assert.That(result.Pixels[0].r, Is.EqualTo(128));
            Assert.That(result.Pixels[0].g, Is.EqualTo(128));
            Assert.That(result.Pixels[0].b, Is.EqualTo(128));
            Assert.That(result.Pixels[0].a, Is.EqualTo(255));
        }

        [Test]
        public void BoxFilterPreservesUniformColorForColorAndByteBuffers()
        {
            var source = Solid(8, 6, SolidColor);

            var colorResult = ZoomSheetImaging.DownsampleBox(source, 8, 6, 4);
            int width;
            int height;
            var byteResult = ZoomSheetImaging.DownsampleBox(
                new ZoomSheetImage(8, 6, source).ToRgba(),
                8,
                6,
                2,
                out width,
                out height);

            Assert.That(colorResult.Pixels.All(pixel => Same(pixel, SolidColor)), Is.True);
            Assert.That(width, Is.EqualTo(4));
            Assert.That(height, Is.EqualTo(3));
            Assert.That(byteResult[0], Is.EqualTo(SolidColor.r));
            Assert.That(byteResult[1], Is.EqualTo(SolidColor.g));
            Assert.That(byteResult[2], Is.EqualTo(SolidColor.b));
            Assert.That(byteResult[3], Is.EqualTo(SolidColor.a));
        }

        [Test]
        public void CompositionDimensionsAndSerializedPanelRectsAreConsistentAndDoNotOverlap()
        {
            var options = new ZoomSheetOptions
            {
                sheetColumns = 2,
                sheetGap = 3,
                sheetMargin = 2,
                panelBorder = 1
            };
            var crop = new ZoomSheetRect(0, 0, 10, 20);
            var images = new List<ZoomSheetNamedImage>
            {
                Named("a", 10, 20, crop),
                Named("b", 5, 10, crop),
                Named("c", 3, 5, crop),
                Named("d", 4, 7, crop)
            };

            var result = ZoomSheetImaging.Compose(images, options);
            var report = new ZoomSheetFileReport
            {
                sheetWidth = result.Image.Width,
                sheetHeight = result.Image.Height,
                panels = result.Panels
            };
            var restored = JsonUtility.FromJson<ZoomSheetFileReport>(
                JsonUtility.ToJson(report));

            Assert.That(result.Image.Width, Is.EqualTo(26));
            Assert.That(result.Image.Height, Is.EqualTo(38));
            Assert.That(restored.sheetWidth, Is.EqualTo(result.Image.Width));
            Assert.That(restored.sheetHeight, Is.EqualTo(result.Image.Height));
            Assert.That(restored.panels, Has.Length.EqualTo(images.Count));
            for (var left = 0; left < restored.panels.Length; left++)
            {
                Assert.That(restored.panels[left].rect.x, Is.EqualTo(result.Panels[left].rect.x));
                Assert.That(restored.panels[left].rect.y, Is.EqualTo(result.Panels[left].rect.y));
                Assert.That(restored.panels[left].rect.width, Is.EqualTo(result.Panels[left].rect.width));
                Assert.That(restored.panels[left].rect.height, Is.EqualTo(result.Panels[left].rect.height));
                Assert.That(restored.panels[left].rect.Right, Is.LessThanOrEqualTo(result.Image.Width));
                Assert.That(restored.panels[left].rect.Bottom, Is.LessThanOrEqualTo(result.Image.Height));
                for (var right = left + 1; right < restored.panels.Length; right++)
                    Assert.That(
                        restored.panels[left].rect.Intersects(restored.panels[right].rect),
                        Is.False,
                        restored.panels[left].name + " nakłada się na " + restored.panels[right].name);
            }
        }

        [Test]
        public void DeviceFrameUsesProfileAspectAndDrawsCutoutWithoutDarkeningSafeArea()
        {
            var device = ZoomSheetDeviceProfile.Defaults()
                .Single(profile => profile.name == "Standard notch");
            var source = new ZoomSheetImage(240, 480, Solid(240, 480, SolidColor));

            var frame = ZoomSheetImaging.RenderDevice(
                source,
                device,
                390,
                default(ZoomSheetFocus));

            Assert.That(frame.Image.Width, Is.EqualTo(390));
            Assert.That(frame.Image.Height, Is.EqualTo(844));
            Assert.That(
                (double)frame.SourceCrop.width / frame.SourceCrop.height,
                Is.EqualTo((double)device.width / device.height).Within(0.005));
            var notch = frame.Image.Pixels[8 * frame.Image.Width + frame.Image.Width / 2];
            Assert.That(notch.r, Is.Zero);
            Assert.That(notch.g, Is.Zero);
            Assert.That(notch.b, Is.Zero);
            var safePixel = frame.Image.Pixels[180 * frame.Image.Width + 40];
            Assert.That(Same(safePixel, SolidColor), Is.True);
        }

        [Test]
        public void OnePixelCheckerboardFailsAtQuarterScale()
        {
            var image = Checker(64, 64, 1);
            var region = Region("drobny", 0, 0, 64, 64);

            var result = ZoomSheetAnalyzer.Analyze(
                image,
                64,
                64,
                new[] { region },
                Array.Empty<ZoomSheetDeviceProfile>(),
                default(ZoomSheetFocus));

            var quarter = result[0].scales.Single(scale => scale.scalePercent == 25);
            Assert.That(quarter.Verdict, Is.EqualTo(ZoomSheetVerdict.Fail));
            Assert.That(quarter.preservedDetailRatio, Is.LessThan(0.30f));
            Assert.That(quarter.description, Does.Contain("nieczytelny"));
        }

        [Test]
        public void SixteenPixelBlocksPassAtQuarterScale()
        {
            var image = Checker(64, 64, 16);
            var region = Region("duzy", 0, 0, 64, 64);

            var result = ZoomSheetAnalyzer.Analyze(
                image,
                64,
                64,
                new[] { region },
                Array.Empty<ZoomSheetDeviceProfile>(),
                default(ZoomSheetFocus));

            var quarter = result[0].scales.Single(scale => scale.scalePercent == 25);
            Assert.That(quarter.Verdict, Is.EqualTo(ZoomSheetVerdict.Pass));
            Assert.That(quarter.description, Does.Contain("czytelny"));
        }

        [Test]
        public void DeviceAnalysisFailsForHudAndCutoutButPassesInCenter()
        {
            var device = ZoomSheetDeviceProfile.Defaults()
                .Single(profile => profile.name == "Standard notch");
            var source = Solid(device.width, device.height, SolidColor);
            var regions = new[]
            {
                Region("notch", 150, 0, 50, 20),
                Region("hud", 10, 70, 20, 20),
                Region("srodek", 170, 400, 20, 20)
            };

            var result = ZoomSheetAnalyzer.Analyze(
                source,
                device.width,
                device.height,
                regions,
                new[] { device },
                default(ZoomSheetFocus));

            var notch = result.Single(region => region.id == "notch").devices[0];
            var hud = result.Single(region => region.id == "hud").devices[0];
            var center = result.Single(region => region.id == "srodek").devices[0];
            Assert.That(notch.Verdict, Is.EqualTo(ZoomSheetVerdict.Fail));
            Assert.That(notch.underCutout, Is.True);
            Assert.That(hud.Verdict, Is.EqualTo(ZoomSheetVerdict.Fail));
            Assert.That(hud.underHud, Is.True);
            Assert.That(center.Verdict, Is.EqualTo(ZoomSheetVerdict.Pass));
            Assert.That(center.outsideSafeArea, Is.False);
            Assert.That(center.underHud, Is.False);
            Assert.That(center.underCutout, Is.False);
        }

        [Test]
        public void InvalidRegionJsonAndMissingFileHaveReadableErrors()
        {
            var invalid = Assert.Throws<ZoomSheetInputException>(
                () => ZoomSheetRegionFile.Parse("{bad", "zepsute.json"));
            var missingPath = Path.Combine(
                Path.GetTempPath(),
                "brak-regionow-" + Guid.NewGuid().ToString("N") + ".json");
            var missing = Assert.Throws<ZoomSheetInputException>(
                () => ZoomSheetRegionFile.Load(missingPath));

            Assert.That(invalid.Message, Does.Contain("Nieprawidłowy JSON").And.Contain("zepsute.json"));
            Assert.That(missing.Message, Does.Contain("Brak pliku regionów"));
        }

        [Test]
        public void BatchWritesPngJsonAndPolishReport()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "zoom-sheet-tests-" + Guid.NewGuid().ToString("N"));
            var input = Path.Combine(root, "wejscie.png");
            var output = Path.Combine(root, "wynik");
            Directory.CreateDirectory(root);
            try
            {
                ZoomSheetImageFile.WritePng(
                    input,
                    new ZoomSheetImage(32, 56, Solid(32, 56, SolidColor)));

                var reports = ZoomSheetBatch.Run(
                    new[] { input },
                    output,
                    Array.Empty<ZoomSheetRegion>(),
                    new[] { ZoomSheetDeviceProfile.Defaults()[0] },
                    default(ZoomSheetFocus),
                    new ZoomSheetOptions { devicePanelWidth = 64 });

                Assert.That(reports, Has.Count.EqualTo(1));
                Assert.That(reports[0].Verdict, Is.EqualTo(ZoomSheetVerdict.Pass));
                Assert.That(File.Exists(Path.Combine(output, "wejscie.zoomsheet.png")), Is.True);
                Assert.That(File.Exists(Path.Combine(output, "wejscie.zoomsheet.json")), Is.True);
                Assert.That(
                    File.ReadAllText(Path.Combine(output, "raport.md")),
                    Does.Contain("Raport ZoomSheet").And.Contain("| wejscie | PASS |"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        static ZoomSheetNamedImage Named(
            string name,
            int width,
            int height,
            ZoomSheetRect crop)
        {
            return new ZoomSheetNamedImage(
                name,
                new ZoomSheetImage(width, height, Solid(width, height, SolidColor)),
                1f,
                ZoomSheetImaging.FrameColor(ZoomSheetVerdict.Pass),
                crop);
        }

        static ZoomSheetRegion Region(string id, int x, int y, int width, int height)
        {
            return new ZoomSheetRegion { id = id, x = x, y = y, w = width, h = height };
        }

        static Color32[] Solid(int width, int height, Color32 color)
        {
            var pixels = new Color32[width * height];
            for (var index = 0; index < pixels.Length; index++) pixels[index] = color;
            return pixels;
        }

        static Color32[] Checker(int width, int height, int block)
        {
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * width + x] = ((x / block + y / block) & 1) == 0
                    ? Black()
                    : White();
            return pixels;
        }

        static Color32 Black()
        {
            return new Color32(0, 0, 0, 255);
        }

        static Color32 White()
        {
            return new Color32(255, 255, 255, 255);
        }

        static bool Same(Color32 left, Color32 right)
        {
            return left.r == right.r &&
                   left.g == right.g &&
                   left.b == right.b &&
                   left.a == right.a;
        }
    }
}
