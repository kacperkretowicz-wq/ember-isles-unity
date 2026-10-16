using System;
using UnityEngine;

namespace Ember.Quality.VisibilityCheck
{
    public enum VisibilityVerdict
    {
        Pass,
        Warn,
        Fail
    }

    [Serializable]
    public sealed class VisibilityOptions
    {
        /// <summary>Minimalna alfa piksela obiektu (0–255), by uznać go za nieprzezroczysty rdzeń.</summary>
        public byte subjectAlphaThreshold = 250;

        /// <summary>Suma |ΔR|+|ΔG|+|ΔB| powyżej której piksel w pełnym kadrze ≠ izolowany = zasłonięty.</summary>
        public int colorDeltaThreshold = 6;

        /// <summary>Wymagany udział widocznych pikseli rdzenia (0–1). Domyślnie 95%.</summary>
        public float minVisibleFraction = 0.95f;

        /// <summary>Poniżej tego udziału = WARN zamiast FAIL (gdy Warn &gt; Fail).</summary>
        public float warnVisibleFraction = 0.98f;

        /// <summary>Minimalna liczba pikseli rdzenia — poniżej = FAIL (obiekt niewidoczny / poza kadrem).</summary>
        public int minOpaquePixels = 100;

        /// <summary>Ile przykładowych punktów zasłonięcia zapisać w raporcie.</summary>
        public int maxSamplePoints = 12;

        /// <summary>Opcjonalny prostokąt ROI w pikselach (x,y,w,h). null = cały obraz.</summary>
        public RectInt? roi;
    }

    [Serializable]
    public sealed class VisibilitySamplePoint
    {
        public int x;
        public int y;
        public string note;

        public VisibilitySamplePoint()
        {
        }

        public VisibilitySamplePoint(int x, int y, string note = null)
        {
            this.x = x;
            this.y = y;
            this.note = note;
        }
    }

    [Serializable]
    public sealed class VisibilityIssue
    {
        public string severity;
        public string code;
        public string description;

        public VisibilityIssue()
        {
        }

        public VisibilityIssue(string severity, string code, string description)
        {
            this.severity = severity;
            this.code = code;
            this.description = description;
        }
    }

    [Serializable]
    public sealed class VisibilityResult
    {
        public string objectId;
        public int width;
        public int height;
        public int opaquePixels;
        public int obscuredPixels;
        public int visiblePixels;
        public float visibleFraction;
        public bool inFrame;
        public string verdict = "PASS";
        public string description;
        public VisibilityOptions options;
        public VisibilitySamplePoint[] samples = Array.Empty<VisibilitySamplePoint>();
        public VisibilityIssue[] issues = Array.Empty<VisibilityIssue>();

        public bool Pass =>
            string.Equals(verdict, "PASS", StringComparison.OrdinalIgnoreCase);
    }

    [Serializable]
    public sealed class VisibilityKeyObject
    {
        public string id;
        public string role;
        public float minVisibleFraction = 0.95f;
    }

    [Serializable]
    public sealed class VisibilityCatalog
    {
        public int schema = 1;
        public VisibilityKeyObject[] objects = Array.Empty<VisibilityKeyObject>();
    }

    [Serializable]
    public sealed class VisibilityBatchReport
    {
        public int schema = 1;
        public string generatedUtc;
        public string source;
        public string verdict = "PASS";
        public VisibilityResult[] results = Array.Empty<VisibilityResult>();
        public VisibilityIssue[] issues = Array.Empty<VisibilityIssue>();
    }
}
