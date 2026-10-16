using System;
using System.IO;
using System.Linq;
using Ember.TintMask.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.TintMask.Editor
{
    public static class TintMaskPreview
    {
        public const string Evidence = "Docs/Evidence/T49";
        [Serializable] public sealed class Check { public string family; public int width, height, maxRgbError, alphaErrors; public bool pass; }
        [Serializable] public sealed class Checks { public string createdUtc, graphicsDevice, colorSpace; public Check[] checks; }
        public static Texture2D Load(string path, bool linear)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
            if (!texture.LoadImage(File.ReadAllBytes(path), false)) { UnityEngine.Object.DestroyImmediate(texture); throw new InvalidDataException(path); }
            texture.filterMode = FilterMode.Bilinear; texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }
        // Actual Built-in GPU capture, no GameObject, camera or scene writes.
        public static Texture2D Render(Texture2D source, Material material, int width, int height)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) throw new InvalidOperationException("GPU required for visual evidence");
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var output = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            var srcBlend = material.GetFloat("_SrcBlend"); var dstBlend = material.GetFloat("_DstBlend");
            try
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.One); material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                Graphics.Blit(source, target, material);
                RenderTexture.active = target;
                output.ReadPixels(new Rect(0, 0, width, height), 0, 0); output.Apply();
                return output;
            }
            catch { UnityEngine.Object.DestroyImmediate(output); throw; }
            finally
            {
                material.SetFloat("_SrcBlend", srcBlend); material.SetFloat("_DstBlend", dstBlend);
                RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target);
            }
        }
        public static Check Compare(string family, byte[] expected, Texture2D actual)
        {
            var rendered = TintPng.Decode(actual.EncodeToPNG(), actual.width, actual.height);
            var result = new Check { family = family, width = actual.width, height = actual.height };
            for (var i = 0; i < expected.Length; i++)
                if (i % 4 == 3) { if (expected[i] != rendered[i]) result.alphaErrors++; }
                else result.maxRgbError = Math.Max(result.maxRgbError, Math.Abs(expected[i] - rendered[i]));
            result.pass = result.maxRgbError <= 2 && result.alphaErrors == 0;
            return result;
        }
        public static void Generate()
        {
            Directory.CreateDirectory(Evidence);
            var checks = new Checks { createdUtc = DateTime.UtcNow.ToString("o"), graphicsDevice = SystemInfo.graphicsDeviceName, colorSpace = QualitySettings.activeColorSpace.ToString(), checks = new Check[3] };
            var families = new[] { "plant", "house", "greenhouse" };
            var zones = new[] { "#bd7487", "#e5bd81", "#63826d", "#a85f46" };
            var linear = zones.SelectMany(z => new[] { TintColor.HexToLinearChannel(z, 0), TintColor.HexToLinearChannel(z, 1), TintColor.HexToLinearChannel(z, 2) }).ToArray();
            for (var i = 0; i < families.Length; i++)
            {
                var family = families[i];
                var source = Load("Library/T49Sources/Preview/" + family + "-base.png", false);
                Texture2D mask = null; Sprite sprite = null; Material before = null, after = null;
                try
                {
                    var bytes = TintPng.Decode(source.EncodeToPNG(), source.width, source.height);
                    byte[] maskBytes = null;
                    if (family != "greenhouse") { mask = Load("Library/T49Sources/Preview/" + family + "-mask.png", true); maskBytes = TintPng.Decode(mask.EncodeToPNG(), mask.width, mask.height); }
                    sprite = Sprite.Create(source, new Rect(0, 0, source.width, source.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                    before = TintMaskMaterials.Create(sprite, null, "greenhouse");
                    after = TintMaskMaterials.Create(sprite, mask, family == "plant" ? "flower" : family, zones);
                    var expected = family == "plant" ? TintBlend.ApplyFlower(bytes, maskBytes, source.width, source.height, zones[0]) : TintBlend.ApplyBuilding(family, bytes, maskBytes, source.width, source.height, linear, 0, null);
                    foreach (var size in new[] { 0, 48, 72, 128 })
                    {
                        var width = size == 0 ? source.width : Math.Max(1, Mathf.RoundToInt(source.width * (float)size / Math.Max(source.width, source.height)));
                        var height = size == 0 ? source.height : Math.Max(1, Mathf.RoundToInt(source.height * (float)size / Math.Max(source.width, source.height)));
                        var a = Render(source, before, width, height); var b = Render(source, after, width, height);
                        try
                        {
                            File.WriteAllBytes(Evidence + "/" + family + "-before" + (size == 0 ? "" : "-" + size) + ".png", a.EncodeToPNG());
                            File.WriteAllBytes(Evidence + "/" + family + "-after" + (size == 0 ? "" : "-" + size) + ".png", b.EncodeToPNG());
                            if (size == 0) checks.checks[i] = Compare(family, expected, b);
                        }
                        finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(source); if (mask) UnityEngine.Object.DestroyImmediate(mask); if (sprite) UnityEngine.Object.DestroyImmediate(sprite); if (before) UnityEngine.Object.DestroyImmediate(before); if (after) UnityEngine.Object.DestroyImmediate(after); }
            }
            File.WriteAllText(Evidence + "/gpu-oracle.json", JsonUtility.ToJson(checks, true));
            if (!checks.checks.All(c => c.pass)) throw new InvalidOperationException("GPU differs from merged TintBlend; inspect gpu-oracle.json");
            if (!File.Exists(TintMaskMaterials.MaterialPath))
            {
                Directory.CreateDirectory("Assets/Materials"); AssetDatabase.Refresh();
                AssetDatabase.CreateAsset(new Material(Shader.Find(TintMaskMaterials.ShaderName)), TintMaskMaterials.MaterialPath);
            }
        }
    }
}
