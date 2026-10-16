using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ember.Quality.ReloadPixelParity.Tests
{
    /// <summary>
    /// Mała scena w pamięci: kamera CustomAxis (0,1,0) + 2 nachodzące sprite'y w SortingGroup.
    /// Kolejność wynika z osi Y (bez ręcznego sortingOrder — reguła DepthRule).
    /// Przy domyślnym sortowaniu (po Z) kolejność jest odwrotna, więc utrata sortu kamery po reloadzie
    /// jest widoczna w pikselach. Pliki tylko w katalogu testowym usuwanym w TearDown.
    /// </summary>
    public class ReloadPixelParityGateTests
    {
        const string Folder = "Assets/__RppEditModeTests";
        const int W = 64, H = 128;
        string _out;

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Brak urządzenia graficznego (-nographics) — test renderu wymaga glcore.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", Folder.Substring(7));
            _out = Path.Combine(Path.GetTempPath(), "rpp-tests-" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(Folder);
            if (AssetDatabase.IsValidFolder(ReloadPixelParityGate.TempFolder)) AssetDatabase.DeleteAsset(ReloadPixelParityGate.TempFolder);
            if (!string.IsNullOrEmpty(_out) && Directory.Exists(_out)) Directory.Delete(_out, true);
        }

        static Sprite WhiteSpriteAsset()
        {
            string path = Folder + "/bialy.png";
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 256).ToArray());
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite MemorySprite()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 256).ToArray());
            tex.Apply();
            // DontSave: Unity nie osadzi ich w pliku sceny — model „zasób tylko w pamięci”.
            tex.hideFlags = HideFlags.DontSave;
            var sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>Korzeń „Farma” z kamerą i dwoma grupami. Czerwony z przodu tylko przy CustomAxis Y.</summary>
        static GameObject BuildScene(Sprite sprite)
        {
            var root = new GameObject("Farma");
            var cam = new GameObject("KameraTelefonu").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(40, 90, 50, 255);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.up;
            cam.aspect = W / (float)H;

            Group(root, "Przod-czerwony", new Vector3(0, 0, 0), new Color32(220, 40, 40, 255), sprite);
            // Wyżej na Y (dalej przy CustomAxis), ale bliżej kamery w Z (bliżej przy Default).
            Group(root, "Tyl-niebieski", new Vector3(0.4f, 0.5f, -1f), new Color32(40, 60, 220, 255), sprite);
            return root;
        }

        static void Group(GameObject root, string name, Vector3 position, Color32 color, Sprite sprite)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            g.transform.position = position;
            g.AddComponent<SortingGroup>();
            var child = new GameObject("sprite");
            child.transform.SetParent(g.transform, false);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
        }

        ReloadParityOptions Options(string prefab = "") => new ReloadParityOptions
        {
            width = W, height = H, outDir = _out, prefabPath = prefab,
            tolerance = ParityTolerance.AntiAliasing,
        };

        [Test]
        public void Gate_PassesAfterPrepareForRender_AndNamesLostSortMode()
        {
            var sprite = WhiteSpriteAsset();
            Assert.That(sprite, Is.Not.Null, "sprite testowy");
            var root = BuildScene(sprite);
            string prefabPath = Folder + "/Farma.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            var report = ReloadPixelParityGate.RunOnScene(root.scene, null, Options(prefabPath));

            Assert.That(report.pass, Is.True, report.summary_pl + "\n" + ReloadPixelParityGate.ReportPl(report));
            Assert.That(report.camera, Is.EqualTo("Farma/KameraTelefonu"));
            Assert.That(report.saved.equal, Is.True, report.saved.summary_pl);
            Assert.That(report.reload.within_tolerance, Is.True);
            Assert.That(report.prefab.@checked, Is.True);
            Assert.That(report.prefab.within_tolerance, Is.True, report.prefab.summary_pl);
            Assert.That(report.prefabCameraSource, Does.StartWith("prefab:"));

            // Przyczyna: sort kamery nie wraca z pliku sceny.
            Assert.That(report.reload.cameraChanges.Select(c => c.property), Does.Contain("transparencySortMode"),
                ReloadPixelParityGate.ReportPl(report));
            Assert.That(report.cameraStates.reload.transparencySortModeName, Is.EqualTo("Default"));
            Assert.That(report.reload.raw.within_tolerance, Is.False, "bez przygotowania reload ma odwróconą kolejność");
            Assert.That(report.reload.fixedByPrepareForRender, Is.True);
            Assert.That(report.reload.cause, Is.EqualTo("camera-state"));
            Assert.That(report.reload.cause_pl, Does.Contain("transparencySortMode: CustomAxis → Default"));
            Assert.That(report.warnings.Any(w => w.StartsWith("reload: stan kamery")), Is.True);

            // Pliki wynikowe i sprzątanie kopii sceny.
            Assert.That(File.Exists(Path.Combine(_out, "reload-parity.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(_out, "raport.txt")), Is.True);
            Assert.That(File.Exists(Path.Combine(_out, "reload.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(_out, "roznice-reload-surowy.png")), Is.True);
            Assert.That(File.Exists(report.savedScenePath), Is.False, "kopia sceny musi zostać usunięta");
            Assert.That(AssetDatabase.IsValidFolder(ReloadPixelParityGate.TempFolder), Is.False);

            var json = File.ReadAllText(Path.Combine(_out, "reload-parity.json"));
            StringAssert.Contains("\"within_tolerance\"", json);
            StringAssert.Contains("\"changed_pixels\"", json);
            StringAssert.Contains("\"cameraStates\"", json);
            StringAssert.Contains("\"pass\": true", json);
            KeepEvidence("bramka-scena-testowa");
        }

        /// <summary>Pod runnerem Tools/UnityBatch kopiuje wyniki do jego katalogu (dowód dla odbioru).</summary>
        void KeepEvidence(string name)
        {
            string runner = System.Environment.GetEnvironmentVariable("UNITY_BATCH_RUNNER_OUT");
            if (string.IsNullOrEmpty(runner) || !Directory.Exists(_out)) return;
            string target = Path.Combine(runner, "ReloadPixelParity", name);
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(_out))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        }

        [Test]
        public void Gate_StrictCamera_FailsOnLostSortMode()
        {
            var root = BuildScene(WhiteSpriteAsset());
            var o = Options();
            o.strictCameraState = true;
            o.writeImages = false;
            var report = ReloadPixelParityGate.RunOnScene(root.scene, null, o);
            Assert.That(report.reload.within_tolerance, Is.True);
            Assert.That(report.pass, Is.False, "strict: utrata sortu kamery = FAIL");
            Assert.That(report.prefab.@checked, Is.False);
        }

        [Test]
        public void Gate_FailsAndBlamesContent_WhenSpriteExistsOnlyInMemory()
        {
            var sprite = MemorySprite();
            try
            {
                var root = BuildScene(sprite);
                var o = Options();
                o.writeImages = false;
                var report = ReloadPixelParityGate.RunOnScene(root.scene, null, o);
                Assert.That(report.pass, Is.False);
                Assert.That(report.reload.within_tolerance, Is.False);
                Assert.That(report.reload.cause, Is.EqualTo("content"), report.reload.cause_pl);
                Assert.That(report.reload.fixedByPrepareForRender, Is.False);
            }
            finally
            {
                if (sprite) { Object.DestroyImmediate(sprite.texture); Object.DestroyImmediate(sprite); }
            }
        }

        [Test]
        public void PrepareForRender_RestoresSortAndRenderIsRepeatable()
        {
            var root = BuildScene(WhiteSpriteAsset());
            var cam = root.GetComponentInChildren<Camera>();
            var built = DeterministicRender.CaptureCameraState(cam);
            var options = RenderOptions.Prepared(W, H, built);
            var a = DeterministicRender.RenderToTexture(cam, options);
            cam.transparencySortMode = TransparencySortMode.Default; // „reload”
            DeterministicRender.PrepareForRender(cam, built, W, H);
            Assert.That(cam.transparencySortMode, Is.EqualTo(TransparencySortMode.CustomAxis));
            var b = DeterministicRender.RenderToTexture(cam, options);
            try
            {
                var r = PixelParity.Compare(a, b, ParityTolerance.Exact, "powtórka");
                Assert.That(r.equal, Is.True, r.summary_pl);
                // Środek nakładki: czerwony z przodu.
                var mid = a.GetPixel(W / 2, H / 2 + 2);
                Assert.That(mid.r, Is.GreaterThan(mid.b), "przy CustomAxis Y czerwony (niższy) jest z przodu");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }
    }
}
