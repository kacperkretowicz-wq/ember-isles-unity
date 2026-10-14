using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class T06InboxTests
{
    Type importer, entryType;
    string cache, destination;
    object entry;
    static object Field(object value, string name) => value.GetType().GetField(name).GetValue(value);
    void Set(string field, object value) => entryType.GetField(field).SetValue(entry, value);
    object Call(string method, params object[] args) => importer.GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);

    [SetUp]
    public void SetUp()
    {
        destination = null;
        importer = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("EmberInboxImporter")).First(t => t != null);
        entryType = importer.GetNestedType("Entry");
        entry = Activator.CreateInstance(entryType);
        cache = Path.GetFullPath("Library/T06Tests/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(cache);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.SetPixels(new[] { Color.red, Color.clear, Color.green, Color.blue }); texture.Apply();
        File.WriteAllBytes(Path.Combine(cache, "fixture.png"), texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        var hash = (string)Call("HashFile", Path.Combine(cache, "fixture.png"));
        Set("assetId", "test-" + Guid.NewGuid().ToString("N")); Set("family", "Icons");
        Set("sourcePath", "fixture-" + Guid.NewGuid().ToString("N") + ".png"); Set("commit", new string('a', 40));
        Set("sha256", hash); Set("contentSha256", hash); Set("cachePath", "fixture.png"); Set("originalCachePath", "fixture.png");
        Set("width", 2); Set("height", 2); Set("alpha", true); Set("importResult", "ready");
    }
    [TearDown]
    public void TearDown()
    {
        if (string.IsNullOrEmpty(destination) || !File.Exists(destination)) return;
        // Keep a recoverable copy before removing this newly-created fixture.
        File.Copy(destination, Path.Combine(cache, "imported.png"), true);
        if (File.Exists(destination + ".meta")) File.Copy(destination + ".meta", Path.Combine(cache, "imported.png.meta"), true);
        AssetDatabase.DeleteAsset(destination);
    }
    [Test]
    public void RepeatedImportRetainsGuidPixelsAndUncompressedSpriteSettings()
    {
        var known = new Dictionary<string, string>();
        var first = Call("ImportOne", entry, cache, known);
        Assert.That(Field(first, "importResult"), Is.EqualTo("imported"));
        destination = (string)Field(first, "unityPath");
        var guid = (string)Field(first, "guid");
        var meta = File.ReadAllBytes(destination + ".meta");
        var second = Call("ImportOne", entry, cache, new Dictionary<string, string>());
        Assert.That(Field(second, "importResult"), Is.EqualTo("duplicate"));
        Assert.That(Field(second, "guid"), Is.EqualTo(guid));
        Assert.That(File.ReadAllBytes(destination + ".meta"), Is.EqualTo(meta));
        var settings = (TextureImporter)AssetImporter.GetAtPath(destination);
        Assert.That(settings.textureType, Is.EqualTo(TextureImporterType.Sprite));
        Assert.That(settings.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(settings.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
        Assert.That(File.ReadAllBytes(destination), Is.EqualTo(File.ReadAllBytes(Path.Combine(cache, "fixture.png"))));
    }
    [Test]
    public void CorruptSourceIsReportedWithoutCreatingAnAsset()
    {
        Set("contentSha256", new string('0', 64));
        var result = Call("ImportOne", entry, cache, new Dictionary<string, string>());
        Assert.That(Field(result, "importResult"), Is.EqualTo("blocked"));
        Assert.That(Field(result, "unityPath"), Is.Null.Or.Empty);
    }
    [Test]
    public void PathTraversalCannotLeaveCache()
    {
        var error = Assert.Throws<TargetInvocationException>(() => Call("ContainedPath", cache, "../outside.png"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidDataException>());
    }
    [Test]
    public void MissingPinnedSourceRemainsExplicitlyUnavailable()
    {
        Set("importResult", "source-unavailable");
        var result = Call("ImportOne", entry, cache, new Dictionary<string, string>());
        Assert.That(Field(result, "importResult"), Is.EqualTo("source-unavailable"));
        Assert.That(Field(result, "unityPath"), Is.Null.Or.Empty);
    }
}
