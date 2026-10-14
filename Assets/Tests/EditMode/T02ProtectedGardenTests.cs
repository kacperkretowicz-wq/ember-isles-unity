using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class T02ProtectedGardenTests
{
    Type protection;
    Scene previous, opened;
    object garden;
    object Invoke(string name, params object[] args) => protection.GetMethod(name).Invoke(null, args);
    string Snapshot() => Invoke("Snapshot", garden).ToString();

    [SetUp]
    public void SetUp()
    {
        protection = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ProtectedGarden")).First(t => t != null);
        previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/MojOgrodekSprite.unity");
        if (!scene.IsValid() || !scene.isLoaded) scene = opened = EditorSceneManager.OpenScene("Assets/Scenes/MojOgrodekSprite.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        garden = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Single(m => m && m.GetType().Name == "NativeGarden");
    }

    [TearDown]
    public void TearDown()
    {
        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        if (opened.IsValid()) EditorSceneManager.CloseScene(opened, true);
    }

    [Test]
    public void ApplyTwiceAndDryRunKeepEveryProtectedFieldAndSceneBytes()
    {
        var before = Snapshot();
        var bytes = File.ReadAllBytes("Assets/Scenes/MojOgrodekSprite.unity");
        Invoke("Run", true);
        Invoke("Run", false);
        Assert.That(Snapshot(), Is.EqualTo(before));
        Invoke("Run", false);
        Assert.That(Snapshot(), Is.EqualTo(before), "Includes table world/local transform, parents, sprites, PPU/pivots and importer metadata");
        Assert.That(File.ReadAllBytes("Assets/Scenes/MojOgrodekSprite.unity"), Is.EqualTo(bytes));
        Assert.That(SceneManager.GetActiveScene().isDirty, Is.False);
    }

    [Test]
    public void EveryProtectedRootAncestorAndDescendantIsBlocked()
    {
        var roots = (Transform[])Invoke("Roots", garden);
        Assert.That(roots.Length, Is.EqualTo(43));
        foreach (var root in roots)
        {
            for (var t = root; t; t = t.parent) Assert.That(Invoke("BlocksTransform", t, garden), Is.True, t.name);
            foreach (var child in root.GetComponentsInChildren<Transform>(true)) Assert.That(Invoke("BlocksTransform", child, garden), Is.True, child.name);
        }
        var camera = (Camera)garden.GetType().GetField("gardenCamera").GetValue(garden);
        Assert.That(Invoke("BlocksTransform", camera.transform, garden), Is.False, "A sibling outside protected hierarchy is not protected");
    }

    [Test]
    public void ReportListsEachProtectedBedScaleTableScaleAndImporterField()
    {
        Invoke("Run", true);
        var report = File.ReadAllText("Docs/Evidence/T02/dry-run.json");
        foreach (var root in (Transform[])Invoke("Roots", garden)) Assert.That(report, Does.Contain((string)Invoke("PathOf", root)));
        Assert.That(report, Does.Contain("spritePixelsPerUnit"));
        Assert.That(report, Does.Contain("spritePivot (all sub-sprites)"));
        Assert.That(report, Does.Contain("protected object/descendant/ancestor"));
        Assert.That(report, Does.Contain("\"protectedFieldChanges\": 0"));
    }

    [Test]
    public void ProtectedTextureReimportPreservesMetaAndFullBaseline()
    {
        var before = Snapshot();
        var root = ((Transform[])Invoke("Roots", garden)).Last();
        var sprite = root.GetComponentInChildren<SpriteRenderer>(true).sprite;
        var path = AssetDatabase.GetAssetPath(sprite);
        Assert.That(Invoke("BlocksImport", path), Is.True);
        var bytes = File.ReadAllBytes(path + ".meta");
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        Assert.That(File.ReadAllBytes(path + ".meta"), Is.EqualTo(bytes));
        Assert.That(Snapshot(), Is.EqualTo(before));
    }

    [Test]
    public void ImportPolicyProtectsCatalogPhasesAndFailsClosedOnCorruptManifest()
    {
        var paths = (System.Collections.Generic.HashSet<string>)Invoke("AssetPaths", garden);
        Assert.That(paths.Count, Is.GreaterThan(36), "Includes non-visible phases and shared soils");
        foreach (var path in paths) Assert.That(Invoke("BlocksImport", path), Is.True, path);
        Assert.That(Invoke("BlocksImport", "Assets/T02-unrelated-texture.png"), Is.False);
        const string manifest = "Assets/AgentScripts/ProtectedGarden/protected-objects.json";
        var backup = File.ReadAllBytes(manifest);
        try
        {
            File.WriteAllText(manifest, "invalid manifest");
            Assert.That(Invoke("BlocksImport", "Assets/T02-unrelated-texture.png"), Is.True, "No fallback normalization with corrupt manifest");
        }
        finally { File.WriteAllBytes(manifest, backup); }
        Invoke("ValidateBaseline", garden);
    }

    [Test]
    public void BaselineDriftIsRejectedWithoutAutomaticRollback()
    {
        var table = ((Transform[])Invoke("Roots", garden)).Last();
        var before = table.localPosition;
        try
        {
            table.localPosition += Vector3.right;
            var error = Assert.Throws<TargetInvocationException>(() => Invoke("Run", false));
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(table.localPosition, Is.EqualTo(before + Vector3.right), "No automatic scene rollback");
        }
        finally { table.localPosition = before; }
    }
}
