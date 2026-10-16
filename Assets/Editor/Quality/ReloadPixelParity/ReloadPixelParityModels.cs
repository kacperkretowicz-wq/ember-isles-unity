using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember.Quality.ReloadPixelParity
{
    /// <summary>
    /// Serializowalny stan kamery istotny dla deterministycznego renderu 2D.
    /// transparencySortMode/Axis i ręczny aspect NIE są zapisywane w pliku sceny
    /// (Unity trzyma je tylko w instancji), dlatego po reloadzie potrafią wrócić do domyślnych.
    /// </summary>
    [Serializable]
    public sealed class CameraState
    {
        public string objectPath = "";
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public bool orthographic;
        public float orthographicSize;
        public float fieldOfView;
        public float nearClipPlane;
        public float farClipPlane;
        public float aspect;
        public int transparencySortMode;
        public string transparencySortModeName = "";
        public Vector3 transparencySortAxis;
        public int clearFlags;
        public string clearFlagsName = "";
        public Color backgroundColor;
        public int cullingMask;
        public float depth;
        public Rect rect;
        public bool allowMSAA;
        public bool allowHDR;

        public CameraState Clone() => (CameraState)MemberwiseClone();
        public string ToJson(bool pretty = true) => JsonUtility.ToJson(this, pretty);
    }

    /// <summary>Jedna zmieniona właściwość kamery (np. po reloadzie).</summary>
    [Serializable]
    public sealed class CameraStateChange
    {
        public string property;
        public string before;
        public string after;

        public CameraStateChange(string property, string before, string after)
        {
            this.property = property;
            this.before = before;
            this.after = after;
        }

        public override string ToString() => property + ": " + before + " → " + after;
    }

    /// <summary>Progi porównania. Domyślnie 0/0 (piksel w piksel).</summary>
    [Serializable]
    public sealed class ParityTolerance
    {
        /// <summary>Maksymalna liczba różnych pikseli, przy której para jest „w tolerancji”.</summary>
        public int maxChangedPixels;
        /// <summary>Maksymalna różnica kanału (0–255) na dowolnym pikselu.</summary>
        public int maxChannelDelta;
        /// <summary>Piksel liczy się jako „różny”, gdy max |Δkanał| &gt; tej wartości (domyślnie 0 = każda różnica).</summary>
        public int countThreshold;

        public static ParityTolerance Exact => new ParityTolerance();

        /// <summary>
        /// Udokumentowany margines antyaliasingu/rasteryzacji: ≤ 16 px i Δ ≤ 2/255.
        /// W2 r10c: reload różnił się o 1 px Δ1 przy identycznym stanie kamery.
        /// </summary>
        public static ParityTolerance AntiAliasing => new ParityTolerance { maxChangedPixels = 16, maxChannelDelta = 2 };

        public string Describe() => "≤" + maxChangedPixels + " px, Δ≤" + maxChannelDelta
            + (countThreshold > 0 ? ", liczone od Δ>" + countThreshold : "");
    }

    /// <summary>Wynik porównania dwóch obrazów tego samego rozmiaru.</summary>
    [Serializable]
    public sealed class PixelParityResult
    {
        public string name = "";
        public bool @checked = true;
        public bool equal;
        public int changed_pixels;
        public int max_channel_delta;
        public bool within_tolerance;
        /// <summary>[x0, y0, x1, y1) w układzie PNG (lewy górny róg), x1/y1 wyłączne; puste przy braku różnic.</summary>
        public int[] bbox = new int[0];
        public int width;
        public int height;
        public int compared_pixels;
        public double changed_percent;
        public string tolerance = "";
        public string summary_pl = "";
        public string diff_png = "";

        public bool HasBbox => bbox != null && bbox.Length == 4;
    }

    /// <summary>Jedna faza bramki (saved/reload/prefab) z diagnozą przyczyny.</summary>
    [Serializable]
    public sealed class ParityPhase
    {
        public string name = "";
        public bool @checked;
        // Wynik właściwy: render po PrepareForRender (stan kamery z buildu, grupy, rozgrzewka).
        public bool equal;
        public int changed_pixels;
        public int max_channel_delta;
        public bool within_tolerance;
        public int[] bbox = new int[0];
        public string summary_pl = "";
        // Diagnoza: ten sam moment bez przygotowania i tylko z grupami/rozgrzewką.
        public PixelParityResult raw;
        public PixelParityResult groupsOnly;
        public PixelParityResult prepared;
        public List<CameraStateChange> cameraChanges = new List<CameraStateChange>();
        public bool fixedByPrepareForRender;
        public string cause = "";
        public string cause_pl = "";

        public void Adopt(PixelParityResult result)
        {
            prepared = result;
            equal = result.equal;
            changed_pixels = result.changed_pixels;
            max_channel_delta = result.max_channel_delta;
            within_tolerance = result.within_tolerance;
            bbox = result.bbox;
            summary_pl = result.summary_pl;
        }
    }

    [Serializable]
    public sealed class CameraStates
    {
        public CameraState build;
        public CameraState saved;
        public CameraState reload;
        public CameraState prefab;
    }

    /// <summary>Raport bramki (zapisywany jako reload-parity.json).</summary>
    [Serializable]
    public sealed class ReloadParityReport
    {
        public int schema = 1;
        public string tool = "ReloadPixelParity";
        public string scene = "";
        public string savedScenePath = "";
        public string prefabPath = "";
        public string camera = "";
        public string prefabCameraSource = "";
        public int width;
        public int height;
        public int msaa;
        public string reloadMode = "";
        public string saveMode = "";
        public ParityTolerance tolerance = new ParityTolerance();
        /// <summary>Pierwszy render buildu bez przygotowania vs render przygotowany (przyczyny 2/3 z W2 r4–r5).</summary>
        public PixelParityResult firstRender;
        public ParityPhase saved = new ParityPhase { name = "saved" };
        public ParityPhase reload = new ParityPhase { name = "reload" };
        public ParityPhase prefab = new ParityPhase { name = "prefab" };
        public CameraStates cameraStates = new CameraStates();
        public List<string> warnings = new List<string>();
        public bool pass;
        public string verdict = "";
        public string summary_pl = "";
        public string outDir = "";

        public string ToJson() => JsonUtility.ToJson(this, true);
    }

    public enum ReloadMode { Single, Additive }
    public enum SaveMode { Copy, InPlace }

    /// <summary>Ustawienia bramki. Wszystko ma rozsądne wartości domyślne.</summary>
    [Serializable]
    public sealed class ReloadParityOptions
    {
        public string scenePath = "";
        /// <summary>Nazwa obiektu albo ścieżka w hierarchii („Root/Kamera”). Puste = MainCamera, potem pierwsza kamera.</summary>
        public string camera = "";
        public string prefabPath = "";
        /// <summary>Kamera w instancji prefabu (nazwa/ścieżka względem korzenia). Puste = ta sama nazwa co w scenie.</summary>
        public string prefabCamera = "";
        public string outDir = "";
        public int width = DeterministicRender.DefaultWidth;
        public int height = DeterministicRender.DefaultHeight;
        public int msaa = 1;
        public int warmupFrames = DeterministicRender.DefaultWarmupFrames;
        public ParityTolerance tolerance = ParityTolerance.Exact;
        public ReloadMode reloadMode = ReloadMode.Single;
        public SaveMode saveMode = SaveMode.Copy;
        public bool keepTemp;
        /// <summary>true = utrata stanu kamery po reloadzie (nawet gdy PrepareForRender ją naprawia) to FAIL.</summary>
        public bool strictCameraState;
        public bool writeImages = true;
    }
}
