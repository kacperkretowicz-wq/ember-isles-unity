using System;
using System.Collections.Generic;

namespace Ember.Quality.GoldenFrame
{
    [Serializable]
    public class GoldenFrameOptions
    {
        /// <summary>Max mean channel difference (0–255) for a cell to PASS.</summary>
        public float maxMeanDifference = 12f;
        public int diffColumns = 8;
        public int diffRows = 8;
        /// <summary>Max fraction of failing cells (0–1) before whole compare FAILs.</summary>
        public float maxFailCellFraction = 0.05f;
    }

    [Serializable]
    public class GoldenFrameFinding
    {
        public string id;
        public bool pass;
        public string message;
        public float value;
        public int x;
        public int y;
    }

    [Serializable]
    public class GoldenFrameReport
    {
        public string wzorzecId;
        public string candidatePath;
        public string goldenPath;
        public bool pass;
        public float meanDifference;
        public int width;
        public int height;
        public int failCells;
        public int totalCells;
        public List<GoldenFrameFinding> findings = new List<GoldenFrameFinding>();
    }

    [Serializable]
    public class GoldenFrameEntry
    {
        public string id;
        public string status; // oczekuje | zatwierdzony
        public string zrodlo;
        public string idealny;
        public string zatwierdzony;
        public string notatki;
        public string data;
    }

    [Serializable]
    public class GoldenFrameRegistry
    {
        public List<GoldenFrameEntry> wzorce = new List<GoldenFrameEntry>();
    }
}
