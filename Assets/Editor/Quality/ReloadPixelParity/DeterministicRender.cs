using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Ember.Quality.ReloadPixelParity
{
    /// <summary>Jak przygotować kamerę przed renderem.</summary>
    [Serializable]
    public sealed class RenderOptions
    {
        public int width = DeterministicRender.DefaultWidth;
        public int height = DeterministicRender.DefaultHeight;
        /// <summary>1 = bez MSAA (domyślnie). 2/4/8 = jawne MSAA z resolve do RT 1-próbkowego.</summary>
        public int msaa = 1;
        /// <summary>SortingGroup.UpdateAllSortingGroups() przed renderem.</summary>
        public bool updateSortingGroups = true;
        /// <summary>Ile klatek renderować „do kosza” przed właściwą (rozgrzewka nowej kamery/RT).</summary>
        public int warmupFrames = DeterministicRender.DefaultWarmupFrames;
        /// <summary>Stan referencyjny: przed renderem przywracane są sort (mode/axis) i aspect.</summary>
        public CameraState reference;
        /// <summary>Renderuj tylko scenę kamery (maska culling sceny) — potrzebne przy scenach Additive.</summary>
        public bool isolateScene = true;
        public bool preserveAlpha;

        /// <summary>Surowy render: tylko ustalony RT, bez grup, bez rozgrzewki, bez przywracania stanu.</summary>
        public static RenderOptions Raw(int width, int height, int msaa = 1) => new RenderOptions
        {
            width = width, height = height, msaa = msaa, updateSortingGroups = false, warmupFrames = 0, reference = null
        };

        public static RenderOptions Prepared(int width, int height, CameraState reference, int msaa = 1,
            int warmupFrames = DeterministicRender.DefaultWarmupFrames) => new RenderOptions
        {
            width = width, height = height, msaa = msaa, updateSortingGroups = true, warmupFrames = warmupFrames,
            reference = reference
        };

        public RenderOptions Clone() => (RenderOptions)MemberwiseClone();
    }

    /// <summary>
    /// Deterministyczny Camera.Render do PNG. Zastępuje ad-hoc kod W1/W2:
    /// stan kamery (sort/aspect) nie wraca z pliku sceny, natywna lista SortingGroup
    /// bywa nieaktualna przed pierwszym renderem, a nowa kamera/RT potrzebuje rozgrzewki.
    /// </summary>
    public static class DeterministicRender
    {
        public const int DefaultWidth = 1080;
        public const int DefaultHeight = 2340;
        public const int DefaultWarmupFrames = 2;
        const float Epsilon = 1e-5f;

        // ---------- stan kamery ----------

        public static CameraState CaptureCameraState(Camera camera)
        {
            if (!camera) throw new ArgumentNullException(nameof(camera));
            var t = camera.transform;
            return new CameraState
            {
                objectPath = HierarchyPath(t),
                position = t.position,
                rotation = t.rotation,
                orthographic = camera.orthographic,
                orthographicSize = camera.orthographicSize,
                fieldOfView = camera.fieldOfView,
                nearClipPlane = camera.nearClipPlane,
                farClipPlane = camera.farClipPlane,
                aspect = camera.aspect,
                transparencySortMode = (int)camera.transparencySortMode,
                transparencySortModeName = camera.transparencySortMode.ToString(),
                transparencySortAxis = camera.transparencySortAxis,
                clearFlags = (int)camera.clearFlags,
                clearFlagsName = camera.clearFlags.ToString(),
                backgroundColor = camera.backgroundColor,
                cullingMask = camera.cullingMask,
                depth = camera.depth,
                rect = camera.rect,
                allowMSAA = camera.allowMSAA,
                allowHDR = camera.allowHDR,
            };
        }

        /// <summary>Przywraca pełny stan (transform, projekcja, sort, aspect, czyszczenie, maska).</summary>
        public static void ApplyCameraState(Camera camera, CameraState state)
        {
            if (!camera) throw new ArgumentNullException(nameof(camera));
            if (state == null) throw new ArgumentNullException(nameof(state));
            var t = camera.transform;
            t.SetPositionAndRotation(state.position, state.rotation);
            camera.orthographic = state.orthographic;
            camera.orthographicSize = state.orthographicSize;
            camera.fieldOfView = state.fieldOfView;
            camera.nearClipPlane = state.nearClipPlane;
            camera.farClipPlane = state.farClipPlane;
            camera.rect = state.rect;
            ApplySortAndAspect(camera, state);
            camera.clearFlags = (CameraClearFlags)state.clearFlags;
            camera.backgroundColor = state.backgroundColor;
            camera.cullingMask = state.cullingMask;
            camera.depth = state.depth;
            camera.allowMSAA = state.allowMSAA;
            camera.allowHDR = state.allowHDR;
        }

        /// <summary>Tylko to, czego Unity nie zapisuje w scenie: transparencySortMode/Axis i aspect.</summary>
        public static void ApplySortAndAspect(Camera camera, CameraState state)
        {
            camera.transparencySortMode = (TransparencySortMode)state.transparencySortMode;
            camera.transparencySortAxis = state.transparencySortAxis;
            if (state.aspect > 0f) camera.aspect = state.aspect;
        }

        /// <summary>Lista właściwości, które różnią się między stanami (np. przed i po reloadzie).</summary>
        public static List<CameraStateChange> CompareCameraStates(CameraState before, CameraState after,
            float epsilon = Epsilon)
        {
            var changes = new List<CameraStateChange>();
            if (before == null || after == null) return changes;
            void Vec(string name, Vector3 a, Vector3 b)
            {
                if ((a - b).sqrMagnitude > epsilon * epsilon) changes.Add(new CameraStateChange(name, Fmt(a), Fmt(b)));
            }
            void Num(string name, float a, float b)
            {
                if (Math.Abs(a - b) > epsilon * Math.Max(1f, Math.Abs(a))) changes.Add(new CameraStateChange(name, Fmt(a), Fmt(b)));
            }
            void Txt(string name, string a, string b)
            {
                if (a != b) changes.Add(new CameraStateChange(name, a, b));
            }
            Vec("position", before.position, after.position);
            if (Quaternion.Angle(before.rotation, after.rotation) > 1e-3f)
                changes.Add(new CameraStateChange("rotation", Fmt(before.rotation.eulerAngles), Fmt(after.rotation.eulerAngles)));
            Txt("orthographic", before.orthographic.ToString(), after.orthographic.ToString());
            Num("orthographicSize", before.orthographicSize, after.orthographicSize);
            Num("fieldOfView", before.fieldOfView, after.fieldOfView);
            Num("nearClipPlane", before.nearClipPlane, after.nearClipPlane);
            Num("farClipPlane", before.farClipPlane, after.farClipPlane);
            Num("aspect", before.aspect, after.aspect);
            Txt("transparencySortMode", ((TransparencySortMode)before.transparencySortMode).ToString(),
                ((TransparencySortMode)after.transparencySortMode).ToString());
            Vec("transparencySortAxis", before.transparencySortAxis, after.transparencySortAxis);
            Txt("clearFlags", ((CameraClearFlags)before.clearFlags).ToString(), ((CameraClearFlags)after.clearFlags).ToString());
            var ca = (Color32)before.backgroundColor;
            var cb = (Color32)after.backgroundColor;
            if (ca.r != cb.r || ca.g != cb.g || ca.b != cb.b || ca.a != cb.a)
                changes.Add(new CameraStateChange("backgroundColor", Fmt(ca), Fmt(cb)));
            if (before.cullingMask != after.cullingMask)
                changes.Add(new CameraStateChange("cullingMask", "0x" + before.cullingMask.ToString("X8"), "0x" + after.cullingMask.ToString("X8")));
            Num("depth", before.depth, after.depth);
            if (before.rect != after.rect) changes.Add(new CameraStateChange("rect", before.rect.ToString(), after.rect.ToString()));
            Txt("allowMSAA", before.allowMSAA.ToString(), after.allowMSAA.ToString());
            Txt("allowHDR", before.allowHDR.ToString(), after.allowHDR.ToString());
            return changes;
        }

        // ---------- render ----------

        /// <summary>
        /// UpdateAllSortingGroups + odtworzenie sortu/aspectu z <paramref name="reference"/> (jeśli podany)
        /// + rozgrzewka: <paramref name="warmupFrames"/> renderów do odrzucenia w RT o docelowym rozmiarze.
        /// Zmienia kamerę trwale tylko w zakresie sort/aspect (celowo — to jest „naprawa”).
        /// </summary>
        public static void PrepareForRender(Camera camera, CameraState reference = null,
            int width = DefaultWidth, int height = DefaultHeight, int warmupFrames = DefaultWarmupFrames, int msaa = 1)
        {
            var options = RenderOptions.Prepared(width, height, reference, msaa, warmupFrames);
            Object.DestroyImmediate(RenderInternal(camera, options, countWarmupOnly: true));
        }

        /// <summary>Render przez ustalony RT (domyślnie 1080×2340, 1 próbka, bez HDR) do Texture2D (RGB24/RGBA32).</summary>
        public static Texture2D RenderToTexture(Camera camera, RenderOptions options)
        {
            return RenderInternal(camera, options ?? new RenderOptions(), countWarmupOnly: false);
        }

        /// <summary>RenderToTexture + zapis PNG. Zwraca teksturę (wywołujący niszczy ją DestroyImmediate).</summary>
        public static Texture2D RenderToPng(Camera camera, int width, int height, string path, RenderOptions options = null)
        {
            var o = (options ?? new RenderOptions()).Clone();
            o.width = width;
            o.height = height;
            var texture = RenderToTexture(camera, o);
            if (!string.IsNullOrEmpty(path)) SavePng(texture, path);
            return texture;
        }

        public static void SavePng(Texture2D texture, string path)
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }

        static Texture2D RenderInternal(Camera camera, RenderOptions o, bool countWarmupOnly)
        {
            if (!camera) throw new ArgumentNullException(nameof(camera));
            if (o.width <= 0 || o.height <= 0) throw new ArgumentOutOfRangeException(nameof(o.width), "Rozmiar renderu musi być dodatni.");
            int samples = o.msaa <= 1 ? 1 : o.msaa;
            if (samples != 1 && samples != 2 && samples != 4 && samples != 8)
                throw new ArgumentOutOfRangeException(nameof(o.msaa), "MSAA musi być 1, 2, 4 albo 8.");

            var scene = camera.gameObject.scene;
            bool isolate = o.isolateScene && scene.IsValid();
            ulong sceneMask = 0, cameraMask = camera.overrideSceneCullingMask, available = 0;
            if (isolate)
            {
                available = EditorSceneManager.CalculateAvailableSceneCullingMask();
                if (available == 0) isolate = false;
                else sceneMask = EditorSceneManager.GetSceneCullingMask(scene);
            }

            var active = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var clearFlags = camera.clearFlags;
            bool msaaAllowed = camera.allowMSAA, hdr = camera.allowHDR, dynamicResolution = camera.allowDynamicResolution;
            bool srgbWrite = GL.sRGBWrite;
            float aspectBefore = camera.aspect;
            RenderTexture target = null, resolved = null;
            Texture2D image = null;
            try
            {
                if (o.reference != null)
                {
                    ApplySortAndAspect(camera, o.reference);
                    aspectBefore = camera.aspect; // przywrócony aspect ma zostać po renderze
                }
                if (o.updateSortingGroups) SortingGroup.UpdateAllSortingGroups();

                target = RenderTexture.GetTemporary(o.width, o.height, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB, samples);
                resolved = samples > 1
                    ? RenderTexture.GetTemporary(o.width, o.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 1)
                    : target;
                image = new Texture2D(o.width, o.height, o.preserveAlpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false, false);

                if (isolate)
                {
                    EditorSceneManager.SetSceneCullingMask(scene, available);
                    camera.overrideSceneCullingMask = available;
                }
                camera.aspect = o.width / (float)o.height;
                camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.allowMSAA = samples > 1;
                camera.allowHDR = false;
                camera.allowDynamicResolution = false;

                void Draw()
                {
                    RenderTexture.active = target;
                    GL.sRGBWrite = target.sRGB;
                    GL.Clear(true, true, camera.backgroundColor);
                    camera.Render();
                    if (resolved != target) Graphics.Blit(target, resolved);
                }

                for (int i = 0; i < Math.Max(0, o.warmupFrames); i++) Draw();
                if (!countWarmupOnly) Draw();
                RenderTexture.active = resolved;
                image.ReadPixels(new Rect(0, 0, o.width, o.height), 0, 0, false);
                image.Apply(false, false);
                return image;
            }
            catch
            {
                if (image) Object.DestroyImmediate(image);
                throw;
            }
            finally
            {
                try
                {
                    camera.targetTexture = previousTarget;
                    camera.aspect = aspectBefore;
                    camera.clearFlags = clearFlags;
                    camera.allowMSAA = msaaAllowed;
                    camera.allowHDR = hdr;
                    camera.allowDynamicResolution = dynamicResolution;
                    if (isolate)
                    {
                        camera.overrideSceneCullingMask = cameraMask;
                        EditorSceneManager.SetSceneCullingMask(scene, sceneMask);
                    }
                }
                finally
                {
                    RenderTexture.active = active;
                    if (resolved && resolved != target) RenderTexture.ReleaseTemporary(resolved);
                    if (target) RenderTexture.ReleaseTemporary(target);
                    RenderTexture.active = active;
                    GL.sRGBWrite = srgbWrite;
                }
            }
        }

        // ---------- pomocnicze ----------

        public static string HierarchyPath(Transform t)
        {
            if (!t) return "";
            var parts = new List<string>();
            for (var x = t; x; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string Fmt(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);
        static string Fmt(Vector3 v) => "(" + Fmt(v.x) + ", " + Fmt(v.y) + ", " + Fmt(v.z) + ")";
        static string Fmt(Color32 c) => "rgba(" + c.r + "," + c.g + "," + c.b + "," + c.a + ")";
    }
}
