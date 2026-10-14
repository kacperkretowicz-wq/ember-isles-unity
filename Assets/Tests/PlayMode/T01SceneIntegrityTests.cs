using System.Collections;
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class T01SceneIntegrityTests
{
    [UnityTest]
    public IEnumerator AuthoredGardenLoadsWithSixBedsAndThirtySixFlowersOnAnIsolatedSave()
    {
        // Awake initializes a save, so select an isolated profile before loading.
#if UNITY_EDITOR
        const string key = "MojOgrodek.ValidationSavePath";
        var previousProfile = UnityEditor.SessionState.GetString(key, "");
        var testDirectory = Path.Combine(Path.GetTempPath(), "Ogrodek-T01-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        UnityEditor.SessionState.SetString(key, Path.Combine(testDirectory, "save.json"));
#endif
        var previousScale = Time.timeScale;
        Time.timeScale = 0;
        var load = SceneManager.LoadSceneAsync("MojOgrodekSprite", LoadSceneMode.Additive);
        yield return load;
        var scene = SceneManager.GetSceneByName("MojOgrodekSprite");
        try
        {
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots) root.SetActive(false);
            var scripts = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            Assert.That(scripts.All(s => s != null), Is.True, "Missing script in authored scene");
            var garden = scripts.Single(s => s.GetType().Name == "NativeGarden");
            var beds = (System.Array)garden.GetType().GetField("beds").GetValue(garden);
            Assert.That(beds.Length, Is.EqualTo(6), "Protected bed count changed");
            var flowerCount = beds.Cast<object>().Sum(b => ((System.Array)b.GetType().GetField("flowers").GetValue(b)).Length);
            Assert.That(flowerCount, Is.EqualTo(36), "Protected flower count changed");
        }
        finally
        {
            Time.timeScale = previousScale;
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(key, previousProfile);
#endif
        }
        yield return SceneManager.UnloadSceneAsync(scene);
    }
}
