using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ember.Quality.ReloadPixelParity.Tests
{
    public class PixelParityTests
    {
        static Color32[] Solid(int w, int h, Color32 c) => Enumerable.Repeat(c, w * h).ToArray();
        static readonly Color32 Grass = new Color32(90, 160, 70, 255);

        [Test]
        public void IdenticalBuffers_AreEqual()
        {
            var a = Solid(8, 4, Grass);
            var r = PixelParity.Compare(a, (Color32[])a.Clone(), 8, 4, ParityTolerance.Exact, "saved");
            Assert.That(r.equal, Is.True);
            Assert.That(r.changed_pixels, Is.Zero);
            Assert.That(r.max_channel_delta, Is.Zero);
            Assert.That(r.within_tolerance, Is.True);
            Assert.That(r.HasBbox, Is.False);
            Assert.That(r.summary_pl, Does.Contain("identyczne"));
        }

        [Test]
        public void IdenticalTextures_AreEqual()
        {
            var a = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var b = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            try
            {
                a.SetPixels32(Solid(4, 4, Grass)); a.Apply();
                b.SetPixels32(Solid(4, 4, Grass)); b.Apply();
                Assert.That(PixelParity.Compare(a, b).equal, Is.True);
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void OnePixelDeltaOne_WithinAntiAliasingTolerance_ButNotExact()
        {
            var a = Solid(10, 10, Grass);
            var b = (Color32[])a.Clone();
            b[23] = new Color32(91, 160, 70, 255);

            var exact = PixelParity.Compare(a, b, 10, 10, ParityTolerance.Exact, "reload");
            Assert.That(exact.equal, Is.False);
            Assert.That(exact.changed_pixels, Is.EqualTo(1));
            Assert.That(exact.max_channel_delta, Is.EqualTo(1));
            Assert.That(exact.within_tolerance, Is.False, "0/0 nie dopuszcza żadnej różnicy");

            var aa = PixelParity.Compare(a, b, 10, 10, ParityTolerance.AntiAliasing, "reload");
            Assert.That(aa.within_tolerance, Is.True);
            Assert.That(aa.summary_pl, Does.StartWith("reload: 1 piksel różny, Δ1"));
            Assert.That(aa.summary_pl, Does.Contain("w tolerancji"));
        }

        [Test]
        public void Bbox_IsInPngCoordinates_ExclusiveUpperBound()
        {
            int w = 6, h = 5;
            var a = Solid(w, h, Grass);
            var b = (Color32[])a.Clone();
            // Texture2D: wiersz 0 na dole. (x=1, y=0) → PNG y = 4; (x=3, y=2) → PNG y = 2.
            b[0 * w + 1] = new Color32(0, 0, 0, 255);
            b[2 * w + 3] = new Color32(0, 0, 0, 255);
            var r = PixelParity.Compare(a, b, w, h);
            Assert.That(r.bbox, Is.EqualTo(new[] { 1, 2, 4, 5 }));
            Assert.That(r.changed_pixels, Is.EqualTo(2));
            Assert.That(r.max_channel_delta, Is.EqualTo(160));
        }

        [Test]
        public void AlphaChannel_CountsAsDifference()
        {
            var a = Solid(2, 2, Grass);
            var b = (Color32[])a.Clone();
            b[3] = new Color32(90, 160, 70, 250);
            var r = PixelParity.Compare(a, b, 2, 2);
            Assert.That(r.max_channel_delta, Is.EqualTo(5));
            Assert.That(r.changed_pixels, Is.EqualTo(1));
        }

        [Test]
        public void CountThreshold_IgnoresSmallDeltas_ButKeepsMaxDelta()
        {
            var a = Solid(4, 4, Grass);
            var b = (Color32[])a.Clone();
            b[0] = new Color32(98, 160, 70, 255);
            var t = new ParityTolerance { maxChangedPixels = 0, maxChannelDelta = 8, countThreshold = 8 };
            var r = PixelParity.Compare(a, b, 4, 4, t);
            Assert.That(r.changed_pixels, Is.Zero);
            Assert.That(r.max_channel_delta, Is.EqualTo(8));
            Assert.That(r.equal, Is.False);
            Assert.That(r.within_tolerance, Is.True);
        }

        [Test]
        public void SizeMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(() => PixelParity.Compare(Solid(2, 2, Grass), Solid(3, 2, Grass), 2, 2));
        }

        [Test]
        public void DiffMap_MarksChangedPixelRed()
        {
            var a = Solid(3, 3, Grass);
            var b = (Color32[])a.Clone();
            b[4] = new Color32(91, 160, 70, 255);
            var map = PixelParity.DiffMap(a, b, 3, 3);
            try
            {
                var px = map.GetPixels32();
                Assert.That(px[4].r, Is.GreaterThanOrEqualTo(96));
                Assert.That(px[4].g, Is.Zero);
                Assert.That(px[0].r, Is.EqualTo(px[0].g), "niezmienione piksele są szare");
            }
            finally { Object.DestroyImmediate(map); }
        }

        [TestCase(1, "1 piksel")]
        [TestCase(3, "3 piksele")]
        [TestCase(5, "5 pikseli")]
        [TestCase(12, "12 pikseli")]
        [TestCase(22, "22 piksele")]
        [TestCase(112000, "112000 pikseli")]
        public void PolishPlural(int n, string expected)
        {
            Assert.That(PixelParity.Pixels(n), Is.EqualTo(expected));
        }
    }
}
