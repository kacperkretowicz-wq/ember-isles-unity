using System;
using System.Collections.Generic;

// Układ działki dla „Urządź” (port placement.js @ef5bec0): obrys posiadłości, stałe obiekty, droga i rabatki.
// Czysta logika bez UnityEngine. Współrzędne gruntu (x, z) są te same co w GardenLayoutData i GardenNavigation.Ground.

/// <summary>Prostokąt podstawy na gruncie (x, z) z wysokością bryły.</summary>
public readonly struct GardenDecorRect
{
    public readonly double x0, x1, z0, z1, h;
    public GardenDecorRect(double x0, double x1, double z0, double z1, double h = 0) { this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1; this.h = h; }
    public bool Overlaps(GardenDecorRect other, double pad = 0) => x0 < other.x1 + pad && x1 > other.x0 - pad && z0 < other.z1 + pad && z1 > other.z0 - pad;
    public double CenterX => (x0 + x1) / 2;
    public double CenterZ => (z0 + z1) / 2;
    public static GardenDecorRect Around(double x, double z, double halfX, double halfZ, double h = 0) => new GardenDecorRect(x - halfX, x + halfX, z - halfZ, z + halfZ, h);
}

/// <summary>
/// Układ działki dla stawiania. Default = bank JS ef5bec0 (symulator, testy rdzenia). Scena dokłada własne przeszkody
/// (drzewa, krzewy, studnia, stół Basi, płot) przez AddObstacle i własną ścieżkę przez SetRoad (GardenDecorView.SceneLayout).
/// Scena W1/W2 (mapa v3) poda swój układ przez ten sam kontrakt (Docs/Plan/MODEL_URZADZ.md §6).
/// </summary>
public sealed class GardenDecorLayout
{
    // content.js @ef5bec0: PROPERTY, HOUSE, STALL, GREENHOUSE, ROAD, PLOT_SLOTS; placement.js: PLOT_HALF, marginesy obrysów.
    public const double PropertyRx = 17, PropertyRz = 14.5, PropertyCorner = 4.5, FenceMargin = 1.04;
    public const double PlotHalf = 1.15, PlotSpacing = 2.7;
    // Dom z gankiem i schodami (houseRect: ±0,4 w bok, +1,7 przed drzwiami).
    public static readonly GardenDecorRect House = new GardenDecorRect(-8.6 - 2.3 - .4, -8.6 + 2.3 + .4, -8.2 - 1.9, -8.2 + 1.9 + 1.7, 4.3);
    public static readonly GardenDecorRect Stall = new GardenDecorRect(-12.6 - .9 - .4, -12.6 + .9 + .4, 11.8 - 1.6 - .4, 11.8 + 1.6 + .4, 2.2);
    // Szklarnia L1 (GREENHOUSE.levels[0]): miejsce zarezerwowane od startu, żeby zakup szklarni nie trafił na ozdobę.
    public static readonly GardenDecorRect Greenhouse = new GardenDecorRect(.6, 6.1, -14.2, -8.4, 3.2);
    public static readonly double[][] Road = { new[] { -10.5, 14.6 }, new[] { -9.7, 10.5 }, new[] { -9.6, 4.0 }, new[] { -9.7, -2.0 }, new[] { -9.7, -4.2 } };
    // Wszystkie 24 miejsca rabat 1.0 są zarezerwowane — kupiona później para nie trafi na ozdobę.
    public const int ReservedPlots = 24;

    readonly List<(GardenDecorRect rect, string message)> obstacles = new List<(GardenDecorRect, string)>();
    List<(double x, double z)> road;
    static List<(double x, double z)> sourceRoad;

    public static GardenDecorLayout Default => new GardenDecorLayout();

    /// <summary>Dodatkowa przeszkoda sceny (np. drzewo, studnia, stół Basi) z komunikatem dla gracza.</summary>
    public GardenDecorLayout AddObstacle(GardenDecorRect rect, string message) { obstacles.Add((rect, message)); return this; }
    public int ObstacleCount => obstacles.Count;

    /// <summary>Droga tej sceny jako łamana (środek ścieżki). Pola 1×1, przez które przechodzi, są zablokowane.</summary>
    public GardenDecorLayout SetRoad(IReadOnlyList<(double x, double z)> polyline)
    {
        road = Cells(polyline);
        return this;
    }
    public IReadOnlyList<(double x, double z)> RoadCells => road ?? (sourceRoad ??= Cells(Array.ConvertAll(Road, p => (p[0], p[1]))));

    // Pola drogi (środki 1×1) — tak jak roadCells() w placement.js: nic na drodze, klienci mają którędy iść.
    static List<(double x, double z)> Cells(IReadOnlyList<(double x, double z)> points)
    {
        var cells = new List<(double x, double z)>(); var seen = new HashSet<(double, double)>();
        if (points == null) return cells;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            double ax = points[i].x, az = points[i].z, bx = points[i + 1].x, bz = points[i + 1].z;
            int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)) * 2));
            for (int k = 0; k <= n; k++)
            {
                double t = (double)k / n, x = ax + (bx - ax) * t, z = az + (bz - az) * t;
                var cell = (Math.Floor(x) + .5, Math.Floor(z) + .5);
                if (seen.Add(cell)) cells.Add(cell);
            }
        }
        return cells;
    }

    public static (double x, double z) PlotSlot(int index)
    {
        // PLOT_SLOTS @ef5bec0 = Assets/Data/GardenLayoutData.asset (sloty 0–23): 6 na start (blok 3×2), kolejne pary wokół — kolumna c, rząd r.
        int[,] cr = { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 1, 1 }, { 2, 1 }, { 3, 1 }, { 0, 0 }, { 4, 0 }, { 0, 1 }, { 4, 1 }, { 1, 2 }, { 2, 2 }, { 3, 2 }, { 0, 2 }, { 4, 2 }, { 2, 3 },
            { 1, 3 }, { 3, 3 }, { 0, 3 }, { 4, 3 }, { 5, 0 }, { 5, 1 }, { 5, 2 }, { 5, 3 } };
        return (-6.75 + cr[index, 0] * PlotSpacing, -3.2 + cr[index, 1] * PlotSpacing);
    }
    public static GardenDecorRect PlotRect(int index) { var s = PlotSlot(index); return GardenDecorRect.Around(s.x, s.z, PlotHalf, PlotHalf, 1.2); }

    public static bool IsGardenLand(double x, double z)
    {
        double ax = Math.Abs(x), az = Math.Abs(z);
        if (ax > PropertyRx || az > PropertyRz) return false;
        double dx = ax - (PropertyRx - PropertyCorner), dz = az - (PropertyRz - PropertyCorner);
        if (dx <= 0 || dz <= 0) return true;
        return dx * dx + dz * dz <= PropertyCorner * PropertyCorner;
    }

    // ---------- rzut kamery Unity (GardenNavigation: azymut 0,76, elewacja 0,72; JS miał elewację 0,98) ----------
    public const double Azimuth = .76, Elevation = .72;
    static readonly double SinA = Math.Sin(Azimuth), CosA = Math.Cos(Azimuth), SinE = Math.Sin(Elevation), CosE = Math.Cos(Elevation);
    public static double ScreenX(double x, double z) => x * CosA - z * SinA;
    public static double ScreenY(double x, double y, double z) => y * CosE - (x * SinA + z * CosA) * SinE;
    // Większa głębokość = bliżej kamery (niżej na ekranie).
    public static double Depth(double x, double z) => x * SinA + z * CosA;
    // Szerokość rzutu podstawy w×d na ekranie (jednostki świata sceny przed skalą korzenia).
    public static double ScreenWidth(double w, double d) => w * CosA + d * SinA;
    static (double x0, double x1, double y0, double y1) ScreenBox(GardenDecorRect r)
    {
        double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
        foreach (var (x, z) in new[] { (r.x0, r.z0), (r.x1, r.z0), (r.x0, r.z1), (r.x1, r.z1) })
        {
            double sx = ScreenX(x, z); x0 = Math.Min(x0, sx); x1 = Math.Max(x1, sx);
            foreach (double y in new[] { 0, r.h }) { double sy = ScreenY(x, y, z); y0 = Math.Min(y0, sy); y1 = Math.Max(y1, sy); }
        }
        return (x0, x1, y0, y1);
    }
    // Czy bryła zasłania cel z punktu widzenia kamery (stoi bliżej kamery i nachodzi na jego rzut; cel pomniejszony o 18%).
    public static bool Occludes(GardenDecorRect obj, GardenDecorRect target, double shrink = .18)
    {
        if (!(obj.h > 0) || Depth(obj.CenterX, obj.CenterZ) <= Depth(target.CenterX, target.CenterZ)) return false;
        var a = ScreenBox(obj); var b = ScreenBox(target);
        double mx = (b.x1 - b.x0) * shrink, my = (b.y1 - b.y0) * shrink;
        return a.x0 < b.x1 - mx && a.x1 > b.x0 + mx && a.y0 < b.y1 - my && a.y1 > b.y0 + my;
    }

    /// <summary>Dlaczego nie można postawić (krótki tekst do panelu) albo null = można. ignoreId: przestawiana ozdoba.</summary>
    public string PlacementError(UnityGardenSave save, GardenDecorType type, double x, double z, int rot, long ignoreId = 0)
    {
        if (type == null) return "Nie ma takiej ozdoby.";
        if (double.IsNaN(x) || double.IsNaN(z) || double.IsInfinity(x) || double.IsInfinity(z)) return "Wybierz miejsce w ogrodzie.";
        if (rot < 0 || rot > 3) return "Nie można tak obrócić.";
        var rect = GardenDecor.Rect(type, x, z, rot);
        foreach (var (cx, cz) in new[] { (rect.x0, rect.z0), (rect.x1, rect.z0), (rect.x0, rect.z1), (rect.x1, rect.z1) })
            if (!IsGardenLand(cx * FenceMargin, cz * FenceMargin)) return "Za blisko płotu.";
        if (rect.Overlaps(House, .2)) return "Tu stoi domek.";
        if (rect.Overlaps(Stall, .1)) return "Tu stoi stragan.";
        if (rect.Overlaps(Greenhouse, .2)) return "Tu stanie szklarnia.";
        int beds = Math.Max(0, Math.Min(ReservedPlots, save?.plants?.Length ?? 0));
        for (int i = 0; i < ReservedPlots; i++) if (rect.Overlaps(PlotRect(i), .1)) return i < beds ? "Tu jest rabatka." : "Tu będzie rabatka.";
        foreach (var (rx, rz) in RoadCells) if (rect.Overlaps(GardenDecorRect.Around(rx, rz, .5, .5))) return "Tu biegnie ścieżka.";
        foreach (var (obstacle, message) in obstacles) if (rect.Overlaps(obstacle)) return message;
        foreach (var other in save?.decor?.items ?? Array.Empty<GardenDecorItem>())
        {
            if (other == null || other.id == ignoreId || other.stored) continue;
            var otherType = GardenDecor.Find(other.type);
            if (rect.Overlaps(otherType == null ? GardenDecorRect.Around(other.x, other.z, .5, .5) : GardenDecor.Rect(otherType, other.x, other.z, other.rot)))
                return "Tu stoi: " + (otherType?.name ?? "ozdoba") + ".";
        }
        // Widoczność (placement.js occlusionError): niskie nie zasłaniają nic; do 1,6 j. pilnują domku; wyższe — też rabatek i straganu.
        if (rect.h >= 1.0)
        {
            if (Occludes(rect, House)) return "Zasłoniłoby domek. Przesuń w bok albo dalej.";
            if (rect.h >= 1.6)
            {
                for (int i = 0; i < beds; i++) if (Occludes(rect, PlotRect(i))) return "Zasłoniłoby rabatkę. Przesuń w bok albo dalej.";
                if (Occludes(rect, Stall)) return "Zasłoniłoby stragan. Przesuń w bok albo dalej.";
            }
        }
        return null;
    }
}
