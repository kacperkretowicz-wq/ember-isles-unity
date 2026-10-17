using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.Quality.ReloadPixelParity.Tests
{
    public class CameraStateTests
    {
        Scene _scene;

        [SetUp]
        public void SetUp()
        {
            // EditorSceneManager, nie SceneManager.CreateScene (16/16 FAIL w batchmode).
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static Camera PhoneCamera(string name = "Kamera")
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 29.79f;
            c.transform.position = new Vector3(0.085f, -4.44f, -10f);
            c.aspect = 1080f / 2340f;
            c.transparencySortMode = TransparencySortMode.CustomAxis;
            c.transparencySortAxis = Vector3.up;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color32(120, 170, 90, 255);
            c.cullingMask = ~(1 << 5);
            return c;
        }

        [Test]
        public void CaptureApply_RoundTrip()
        {
            var source = PhoneCamera();
            var state = DeterministicRender.CaptureCameraState(source);
            Assert.That(state.transparencySortModeName, Is.EqualTo("CustomAxis"));
            Assert.That(state.objectPath, Is.EqualTo("Kamera"));

            var target = new GameObject("Inna").AddComponent<Camera>();
            DeterministicRender.ApplyCameraState(target, state);
            var copy = DeterministicRender.CaptureCameraState(target);
            Assert.That(DeterministicRender.CompareCameraStates(state, copy).Select(c => c.property),
                Is.Empty, "po Apply stan musi być identyczny (poza ścieżką obiektu)");

            var json = state.ToJson();
            var back = JsonUtility.FromJson<CameraState>(json);
            Assert.That(DeterministicRender.CompareCameraStates(state, back), Is.Empty, "JSON round-trip");
        }

        [Test]
        public void DetectsTransparencySortModeLostOnReload()
        {
            var camera = PhoneCamera();
            var built = DeterministicRender.CaptureCameraState(camera);
            // Symulacja reloadu: Unity nie zapisuje sortu i ręcznego aspectu w pliku sceny.
            camera.transparencySortMode = TransparencySortMode.Default;
            camera.transparencySortAxis = new Vector3(0, 0, 1);
            camera.ResetAspect();
            camera.aspect = 1f;
            var reloaded = DeterministicRender.CaptureCameraState(camera);

            var changes = DeterministicRender.CompareCameraStates(built, reloaded);
            var names = changes.Select(c => c.property).ToArray();
            Assert.That(names, Does.Contain("transparencySortMode"));
            Assert.That(names, Does.Contain("transparencySortAxis"));
            Assert.That(names, Does.Contain("aspect"));
            Assert.That(names, Does.Not.Contain("position"));
            var sort = changes.Single(c => c.property == "transparencySortMode");
            Assert.That(sort.ToString(), Is.EqualTo("transparencySortMode: CustomAxis → Default"));

            DeterministicRender.ApplySortAndAspect(camera, built);
            Assert.That(DeterministicRender.CompareCameraStates(built, DeterministicRender.CaptureCameraState(camera)), Is.Empty);
        }

        static PixelParityResult R(bool ok) => new PixelParityResult { within_tolerance = ok, equal = ok, width = 1 };

        [Test]
        public void Diagnose_NamesCause()
        {
            var state = new ParityPhase { raw = R(false), groupsOnly = R(false), within_tolerance = true };
            state.cameraChanges.Add(new CameraStateChange("transparencySortMode", "CustomAxis", "Default"));
            ReloadPixelParityGate.Diagnose(state);
            Assert.That(state.cause, Is.EqualTo("camera-state"));
            Assert.That(state.fixedByPrepareForRender, Is.True);
            Assert.That(state.cause_pl, Does.Contain("transparencySortMode: CustomAxis → Default"));

            var groups = new ParityPhase { raw = R(false), groupsOnly = R(true), within_tolerance = true };
            ReloadPixelParityGate.Diagnose(groups);
            Assert.That(groups.cause, Is.EqualTo("sorting-groups-warmup"));

            var none = new ParityPhase { raw = R(true), groupsOnly = R(true), within_tolerance = true };
            ReloadPixelParityGate.Diagnose(none);
            Assert.That(none.cause, Is.EqualTo("none"));
            Assert.That(none.fixedByPrepareForRender, Is.False);

            var content = new ParityPhase { raw = R(false), groupsOnly = R(false), within_tolerance = false };
            ReloadPixelParityGate.Diagnose(content);
            Assert.That(content.cause, Is.EqualTo("content"));
        }

        [Test]
        public void ParseArgs_ReadsThresholdsAndModes()
        {
            var o = ReloadPixelParityGate.ParseArgs(new[]
            {
                "Unity", "-rppScene", "Assets/S.unity", "-rppCamera", "Root/Kamera", "-rppPrefab", "Assets/P.prefab",
                "-rppOut", "/tmp/x", "-rppMaxPixels", "16", "-rppMaxDelta", "2", "-rppReload", "additive", "-rppStrictCamera",
            });
            Assert.That(o.scenePath, Is.EqualTo("Assets/S.unity"));
            Assert.That(o.camera, Is.EqualTo("Root/Kamera"));
            Assert.That(o.prefabPath, Is.EqualTo("Assets/P.prefab"));
            Assert.That(o.tolerance.maxChangedPixels, Is.EqualTo(16));
            Assert.That(o.tolerance.maxChannelDelta, Is.EqualTo(2));
            Assert.That(o.reloadMode, Is.EqualTo(ReloadMode.Additive));
            Assert.That(o.saveMode, Is.EqualTo(SaveMode.Copy));
            Assert.That(o.strictCameraState, Is.True);
            Assert.That(o.width, Is.EqualTo(1080));
            Assert.That(o.height, Is.EqualTo(2340));
            Assert.Throws<System.ArgumentException>(() => ReloadPixelParityGate.ParseArgs(new[] { "-rppMaxPixels", "-1" }));
        }
    }
}
