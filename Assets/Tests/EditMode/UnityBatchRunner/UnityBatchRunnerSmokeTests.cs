using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Ember.UnityBatchRunner.Tests
{
    /// <summary>
    /// Dym dla Tools/UnityBatch: potwierdza, że runner uruchomił Unity w batchmode
    /// na właściwym projekcie i że katalog wyników jest zapisywalny. Nie dotyka scen ani kodu gry.
    /// </summary>
    public class UnityBatchRunnerSmokeTests
    {
        static bool StartedByRunner => Environment.GetEnvironmentVariable("UNITY_BATCH_RUNNER") == "1";

        [Test]
        public void RunnerStartsUnityInBatchMode()
        {
            if (!StartedByRunner)
                Assert.Ignore("Test dymny ma sens tylko pod Tools/UnityBatch (UNITY_BATCH_RUNNER=1).");
            Assert.That(Application.isBatchMode, Is.True, "Runner powinien uruchamiać Unity z -batchmode.");
        }

        [Test]
        public void ProjectDirectoryIsAccessible()
        {
            string assets = Application.dataPath;
            string project = Directory.GetParent(assets).FullName;
            Assert.That(Directory.Exists(assets), Is.True, "Brak katalogu Assets: " + assets);
            Assert.That(Directory.Exists(Path.Combine(project, "ProjectSettings")), Is.True,
                "Brak ProjectSettings w " + project);
            Assert.That(File.Exists(Path.Combine(project, "Tools", "UnityBatch", "unity_batch.py")), Is.True,
                "Unity otworzył inny projekt niż ten z runnerem.");
        }

        [Test]
        public void RunnerOutputDirectoryIsWritable()
        {
            if (!StartedByRunner)
                Assert.Ignore("Test dymny ma sens tylko pod Tools/UnityBatch (UNITY_BATCH_RUNNER=1).");
            string outDir = Environment.GetEnvironmentVariable("UNITY_BATCH_RUNNER_OUT");
            Assert.That(string.IsNullOrEmpty(outDir), Is.False, "Runner nie ustawił UNITY_BATCH_RUNNER_OUT.");
            string probe = Path.Combine(outDir, "smoke-probe.txt");
            File.WriteAllText(probe, "ok");
            Assert.That(File.ReadAllText(probe), Is.EqualTo("ok"));
            File.Delete(probe);
        }
    }
}
