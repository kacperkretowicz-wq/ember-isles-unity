using System;
using System.Collections.Generic;

// „Urządź” — dekoracje ogrodu (T26 + cel na monety po dworku, Kacper 16.10 23:40 pkt 8). Opis i ceny: Docs/Plan/MODEL_URZADZ.md.
// Czysta logika bez UnityEngine (testy rdzenia liczą ją też poza Unity). Widok w świecie: GardenDecorView.
// Źródło reguł stawiania: zamrożony bank JS ef5bec0 — src/core/garden/placement.js (siatka 1×1, obrysy domku, straganu, szklarni,
// rabatek i drogi, reguła zasłaniania) i content.js (DECORATIONS: wymiary, wysokości, nazwy). Współrzędne gruntu (x, z) są te same,
// co w GardenLayoutData i GardenNavigation.Ground — scena Unity została zaimportowana z tego układu.

/// <summary>Jedna ozdoba w zapisie.</summary>
[Serializable] public sealed class GardenDecorItem
{
    public long id;
    public string type;
    // Środek podstawy na siatce 1×1 (współrzędne gruntu). Ozdoba w schowku nie ma miejsca w ogrodzie.
    public float x, z;
    public int rot;
    public bool stored;
    // Zapłacona cena (0 = prezent) i chwila zakupu.
    public int coins;
    public double boughtAtMs;
}

/// <summary>Jeden krok cofnięcia (T26): ostatni zakup, przestawienie, schowanie albo postawienie ze schowka.</summary>
[Serializable] public sealed class GardenDecorUndo
{
    public string kind = "";
    public long id;
    public float x, z;
    public int rot;
    public bool stored;
    public int coins;
    public double atMs;
}

/// <summary>Domena „Urządź” w zapisie (schema 7).</summary>
[Serializable] public sealed class GardenDecorState
{
    public bool initialized;
    public long nextId = 1;
    public GardenDecorItem[] items = Array.Empty<GardenDecorItem>();
    public GardenDecorUndo undo = new GardenDecorUndo();
}

/// <summary>Pozycja katalogu „Urządź”: istniejący sprite z Inbox/Props (pivot u podstawy z importu), wymiary w polach siatki.</summary>
public sealed class GardenDecorType
{
    public readonly string id, name, description, category, sprite, source;
    public readonly int w, d, price, level;
    public readonly float height;
    // Cień kontaktowy pod podstawą: wszystko, co wystaje nad trawę (płaska płytka ścieżki — bez cienia).
    public bool Shadow => height >= .15f;
    public GardenDecorType(string id, string name, string category, int w, int d, float height, int price, int level, string sprite, string source, string description)
    { this.id = id; this.name = name; this.category = category; this.w = w; this.d = d; this.height = height; this.price = price; this.level = level; this.sprite = sprite; this.source = source; this.description = description; }
}

public enum GardenDecorCardState { Hidden, Locked, Buyable }

/// <summary>Karta w szufladzie „Urządź”: stan, tabliczka (kłódka z progiem albo cena), ile już stoi w ogrodzie.</summary>
public readonly struct GardenDecorCard
{
    public readonly GardenDecorType type;
    public readonly GardenDecorCardState state;
    public readonly string sign;
    public readonly bool affordable;
    public readonly int owned, placed;
    public GardenDecorCard(GardenDecorType type, GardenDecorCardState state, string sign, bool affordable, int owned, int placed)
    { this.type = type; this.state = state; this.sign = sign; this.affordable = affordable; this.owned = owned; this.placed = placed; }
}

/// <summary>Wynik operacji „Urządź”. ok=false → nic się nie zmieniło (monety, ozdoby i krok cofnięcia bez zmian).</summary>
public readonly struct GardenDecorResult
{
    public readonly bool ok;
    public readonly string message;
    public readonly long id;
    public readonly int coins;
    public readonly float x, z;
    public readonly int rot;
    public GardenDecorResult(bool ok, string message, long id = 0, int coins = 0, float x = 0, float z = 0, int rot = 0)
    { this.ok = ok; this.message = message; this.id = id; this.coins = coins; this.x = x; this.z = z; this.rot = rot; }
    public static GardenDecorResult Fail(string message) => new GardenDecorResult(false, message);
}

/// <summary>Prostokąt podstawy na gruncie (x, z) z wysokością bryły.</summary>
public readonly struct GardenDecorRect
{
    public readonly double x0, x1, z0, z1, h;
    public GardenDecorRect(double x0, double x1, double z0, double z1, double h = 0) { this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1; this.h = h; }
    public bool Overlaps(GardenDecorRect other, double pad = 0) => x0 < other.x1 + pad && x1 > other.x0 - pad && z0 < other.z1 + pad && z1 > other.z0 - pad;
    public double CenterX => (x0 + x1) / 2;
    public double CenterZ => (z0 + z1) / 2;
}

/// <summary>
/// Układ działki dla stawiania (port placement.js @ef5bec0): obrys posiadłości, stałe obiekty, droga i rabatki.
/// Default = układ obecnej sceny i symulatora. Widok może dołożyć przeszkody sceny (drzewa, studnia, stół Basi) przez AddObstacle.
/// Scena W1/W2 (mapa v3) dostarczy własny układ przez ten sam kontrakt (MODEL_URZADZ.md §6).
/// </summary>
public sealed class GardenDecorLayout
{
    // content.js @ef5bec0: PROPERTY, HOUSE, STALL, GREENHOUSE, ROAD, PLOT_SLOTS; placement.js: PLOT_HALF, marginesy obrysów.
    public const double PropertyRx = 17, PropertyRz = 14.5, PropertyCorner = 4.5, FenceMargin = 1.04;
    public const double PlotHalf = 1.15, PlotSpacing = 2.7;
    public static readonly GardenDecorRect House = new GardenDecorRect(-8.6 - 2.3 - .4, -8.6 + 2.3 + .4, -8.2 - 1.9, -8.2 + 1.9 + 1.7, 4.3); // z gankiem i schodami
    public static readonly GardenDecorRect Stall = new GardenDecorRect(-12.6 - .9 - .4, -12.6 + .9 + .4, 11.8 - 1.6 - .4, 11.8 + 1.6 + .4, 2.2);
    // Szklarnia L1 (fundament z planu v3): miejsce zarezerwowane od startu, żeby zakup szklarni nie trafił na ozdobę.
    public static readonly GardenDecorRect Greenhouse = new GardenDecorRect(.6, 6.1, -14.2, -8.4, 3.2);
    public static readonly double[][] Road = { new[] { -10.5, 14.6 }, new[] { -9.7, 10.5 }, new[] { -9.6, 4.0 }, new[] { -9.7, -2.0 }, new[] { -9.7, -4.2 } };
    public const int ReservedPlots = 24;

    readonly List<(GardenDecorRect rect, string message)> obstacles = new List<(GardenDecorRect, string)>();
    static List<(double x, double z)> roadCells;

    public static GardenDecorLayout Default => new GardenDecorLayout();

    /// <summary>Dodatkowa przeszkoda sceny (np. drzewo, studnia, stół Basi) z komunikatem dla gracza.</summary>
    public GardenDecorLayout AddObstacle(GardenDecorRect rect, string message) { obstacles.Add((rect, message)); return this; }
    public int ObstacleCount => obstacles.Count;

    public static (double x, double z) PlotSlot(int index)
    {
        // PLOT_SLOTS @ef5bec0: 6 na start (blok 3×2), kolejne pary wokół — kolumna c, rząd r.
        int[,] cr = { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 1, 1 }, { 2, 1 }, { 3, 1 }, { 0, 0 }, { 4, 0 }, { 0, 1 }, { 4, 1 }, { 1, 2 }, { 2, 2 }, { 3, 2 }, { 0, 2 }, { 4, 2 }, { 2, 3 },
            { 1, 3 }, { 3, 3 }, { 0, 3 }, { 4, 3 }, { 5, 0 }, { 5, 1 }, { 5, 2 }, { 5, 3 } };
        return (-6.75 + cr[index, 0] * PlotSpacing, -3.2 + cr[index, 1] * PlotSpacing);
    }
    public static GardenDecorRect PlotRect(int index) { var s = PlotSlot(index); return new GardenDecorRect(s.x - PlotHalf, s.x + PlotHalf, s.z - PlotHalf, s.z + PlotHalf, 1.2); }

    public static bool IsGardenLand(double x, double z)
    {
        double ax = Math.Abs(x), az = Math.Abs(z);
        if (ax > PropertyRx || az > PropertyRz) return false;
        double dx = ax - (PropertyRx - PropertyCorner), dz = az - (PropertyRz - PropertyCorner);
        if (dx <= 0 || dz <= 0) return true;
        return dx * dx + dz * dz <= PropertyCorner * PropertyCorner;
    }

    // Pola drogi (środki 1×1) — tak jak roadCells() w placement.js: nic na drodze, klienci mają którędy iść.
    public static IReadOnlyList<(double x, double z)> RoadCells
    {
        get
        {
            if (roadCells != null) return roadCells;
            var cells = new List<(double x, double z)>(); var seen = new HashSet<(double, double)>();
            for (int i = 0; i < Road.Length - 1; i++)
            {
                double ax = Road[i][0], az = Road[i][1], bx = Road[i + 1][0], bz = Road[i + 1][1];
                int n = (int)Math.Ceiling(Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)) * 2);
                for (int k = 0; k <= n; k++)
                {
                    double t = (double)k / n, x = ax + (bx - ax) * t, z = az + (bz - az) * t;
                    var cell = (Math.Floor(x) + .5, Math.Floor(z) + .5);
                    if (seen.Add(cell)) cells.Add(cell);
                }
            }
            return roadCells = cells;
        }
    }

    // ---------- rzut kamery (placement.js: azymut 0,76, elewacja 0,72 — te same stałe co GardenNavigation) ----------
    const double Azimuth = .76, Elevation = .72;
    static readonly double SinA = Math.Sin(Azimuth), CosA = Math.Cos(Azimuth), SinE = Math.Sin(Elevation), CosE = Math.Cos(Elevation);
    static double ScreenX(double x, double z) => x * CosA - z * SinA;
    static double ScreenY(double x, double y, double z) => y * CosE - (x * SinA + z * CosA) * SinE;
    static double Depth(double x, double z) => x * SinA + z * CosA;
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
        if (double.IsNaN(x) || double.IsNaN(z) || double.IsInfinity(x) || double.IsInfinity(z)) return "Nie ma takiego miejsca.";
        if (rot < 0 || rot > 3) return "Nie można tak obrócić.";
        var rect = GardenDecor.Rect(type, x, z, rot);
        foreach (var (cx, cz) in new[] { (rect.x0, rect.z0), (rect.x1, rect.z0), (rect.x0, rect.z1), (rect.x1, rect.z1) })
            if (!IsGardenLand(cx * FenceMargin, cz * FenceMargin)) return "Za blisko płotu.";
        if (rect.Overlaps(House, .2)) return "Tu stoi domek.";
        if (rect.Overlaps(Stall, .1)) return "Tu stoi stragan.";
        if (rect.Overlaps(Greenhouse, .2)) return "Tu stanie szklarnia.";
        int beds = Math.Max(0, Math.Min(ReservedPlots, save?.plants?.Length ?? 0));
        for (int i = 0; i < ReservedPlots; i++) if (rect.Overlaps(PlotRect(i), .1)) return i < beds ? "Tu jest rabatka." : "Tu będzie rabatka.";
        foreach (var (rx, rz) in RoadCells) if (rect.Overlaps(new GardenDecorRect(rx - .5, rx + .5, rz - .5, rz + .5))) return "Tu biegnie droga.";
        foreach (var (obstacle, message) in obstacles) if (rect.Overlaps(obstacle)) return message;
        foreach (var other in save?.decor?.items ?? Array.Empty<GardenDecorItem>())
        {
            if (other == null || other.id == ignoreId || other.stored) continue;
            var otherType = GardenDecor.Find(other.type);
            if (rect.Overlaps(otherType == null ? new GardenDecorRect(other.x - .5, other.x + .5, other.z - .5, other.z + .5) : GardenDecor.Rect(otherType, other.x, other.z, other.rot)))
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

/// <summary>Reguły „Urządź”: katalog, karty z kłódką, podgląd, zakup, przestawianie, schowek, jeden krok cofnięcia.</summary>
public static class GardenDecor
{
    public const int Version = 1;
    public const string Buy = "buy", Move = "move", StoreKind = "store", Place = "place";
    // Szuflada pokazuje kłódkę z progiem najwyżej tyle stopni wcześniej (HAYDAY_ZASADY 32: „wcześniej jako zablokowane, nie wszystko naraz”).
    public const int SignLead = 2;
    // „Urządź” otwiera się ze stopniem pierwszych ozdób (karta w doku z kłódką do tego czasu).
    public static int OpensAtLevel { get { int min = int.MaxValue; foreach (var t in Catalog) if (t.price > 0) min = Math.Min(min, t.level); return min; } }
    public const string Categories = "Donice, Płotki i ścieżki, Latarnie, Ławki i stoły, Kwiaty i krzewy, Ozdoby";

    const string Props = "Assets/ImportedEmber/Inbox/Props/";
    const string Js = "JS ef5bec0 DECORATIONS: ";

    // Katalog 1.0 (MODEL_URZADZ.md §3). Ceny i stopnie: strojenie T24 na symulacji 7 dni (CoreDecorSimulationTests) — nie liczby z makiet.
    // Wymiary i wysokości: content.js @ef5bec0; nowe pozycje (bez odpowiednika w JS) — wymiary z obrysu sprite'a.
    public static readonly GardenDecorType[] Catalog =
    {
        new GardenDecorType("path", "Ścieżka", "Płotki i ścieżki", 1, 1, .06f, 10, 2, Props + "w7-or-1-path-default_2x-e1e529d9052d.png", Js + "path 1×1, h 0,06, cena 3", "Kamienna płytka. Poprowadź ją między rabatkami."),
        new GardenDecorType("fence", "Zielony płotek", "Płotki i ścieżki", 1, 1, .8f, 15, 2, Props + "w7-or-1-fence-sage_2x-180c6f64248d.png", Js + "fence 1×1, h 0,8, cena 6", "Niski płotek. Stawiaj bok w bok."),
        new GardenDecorType("planter", "Donica z pelargonią", "Donice", 1, 1, .9f, 40, 2, Props + "w7-or-1-planter-default_2x-55899c0bfe42.png", Js + "planter 1×1, h 0,9, cena 12", "Terakotowa donica z różową pelargonią."),
        new GardenDecorType("stone", "Kamień", "Ozdoby", 1, 1, .6f, 25, 2, Props + "w7-or-2-stone-default_2x-862f5cb79cfc.png", Js + "stone 1×1, h 0,6, cena 5", "Omszały głaz. Dobrze wygląda obok lawendy."),
        new GardenDecorType("fence_wood", "Drewniany płotek", "Płotki i ścieżki", 1, 1, .8f, 20, 3, Props + "a2-04-fence_2x-096d3c46cfdf.png", "nowa pozycja (wariant płotka)", "Płotek z sosnowych sztachet."),
        new GardenDecorType("clover", "Kępka koniczyny", "Kwiaty i krzewy", 1, 1, .4f, 30, 3, Props + "bd-clover_2x-d0b22a47f464.png", "nowa pozycja", "Niska kępka z białymi główkami."),
        new GardenDecorType("planter_sage", "Zielona donica z białą pelargonią", "Donice", 1, 1, .9f, 50, 3, Props + "w7-or-1-planter-sage_2x-6393290b635e.png", Js + "planter (wariant sage)", "Zielona donica, białe kwiaty."),
        new GardenDecorType("chair", "Krzesło ogrodowe", "Ławki i stoły", 1, 1, 1f, 60, 3, Props + "a2-04-chair_2x-33ee8a03731f.png", "nowa pozycja", "Drewniane krzesło na herbatę w cieniu."),
        new GardenDecorType("flower_pot", "Donica z zawilcami", "Donice", 1, 1, 1f, 70, 4, Props + "w7-or-1-specimen-default_2x-e596f30590c0.png", "nowa pozycja (sprite donicy z okazem)", "Terakotowa donica z różowymi zawilcami."),
        new GardenDecorType("meadow_cool", "Łączka chabrowa", "Kwiaty i krzewy", 1, 1, .6f, 90, 4, Props + "bd-meadow-cool_2x-1cf639d77280.png", "nowa pozycja", "Chabry i dzwonki w kępie trawy."),
        new GardenDecorType("lantern", "Latarenka", "Latarnie", 1, 1, 1.45f, 120, 4, Props + "w7-or-2-lantern-default_2x-2cc885b07b92.png", Js + "lantern 1×1, h 1,45, cena 45", "Wieczorem daje ciepłe światło."),
        new GardenDecorType("small_table", "Mały stolik", "Ławki i stoły", 1, 1, .9f, 90, 5, Props + "a2-04-table_2x-960864739ab4.png", "nowa pozycja", "Stolik na konewkę albo dzbanek."),
        new GardenDecorType("meadow_warm", "Łączka słoneczna", "Kwiaty i krzewy", 1, 1, .6f, 90, 5, Props + "bd-meadow-warm_2x-2b9d371aaaae.png", "nowa pozycja", "Jaskry i koniczyna czerwona w kępie trawy."),
        new GardenDecorType("round_bush", "Krzew kulisty", "Kwiaty i krzewy", 1, 1, 1f, 110, 5, Props + "a2-04-round_2x-3065275b0ba6.png", "nowa pozycja", "Gęsty, przycięty w kulę krzew."),
        new GardenDecorType("bench", "Zielona ławka", "Ławki i stoły", 2, 1, .95f, 150, 5, Props + "w7-or-1-bench-sage_2x-e22a7c27d18f.png", Js + "bench 2×1, h 0,95, cena 15", "Miejsce, żeby usiąść i popatrzeć na kwiaty."),
        new GardenDecorType("flower_pot_sage", "Zielona donica z białymi zawilcami", "Donice", 1, 1, 1f, 80, 6, Props + "w7-or-1-specimen-sage_2x-197b6d7be343.png", "nowa pozycja (sprite donicy z okazem)", "Zielona donica, białe zawilce."),
        new GardenDecorType("flowering_bush", "Kwitnący krzew", "Kwiaty i krzewy", 1, 1, .8f, 130, 6, Props + "a2-04-flowering_2x-5eea8df187be.png", "nowa pozycja", "Krzew obsypany drobnymi białymi kwiatami."),
        new GardenDecorType("lantern_sage", "Zielona latarenka", "Latarnie", 1, 1, 1.45f, 140, 6, Props + "w7-or-2-lantern-sage_2x-3520f85b9f6e.png", Js + "lantern (wariant sage)", "Zielona latarenka, ciepłe światło wieczorem."),
        new GardenDecorType("feeder", "Karmnik", "Ozdoby", 1, 1, 1.4f, 180, 6, Props + "w7-or-2-feeder-default_2x-54aba6cf4e51.png", Js + "feeder 1×1, h 1,4, cena 40", "Przyciąga ptaki. Warto mieć w zasięgu wzroku."),
        new GardenDecorType("hedge", "Żywopłot", "Kwiaty i krzewy", 2, 1, .6f, 160, 7, Props + "a2-04-long_2x-3fef2faf3d43.png", "nowa pozycja", "Niski żywopłot. Dobrze oddziela kąciki ogrodu."),
        new GardenDecorType("table", "Stolik", "Ławki i stoły", 2, 2, .95f, 240, 7, Props + "w7-or-2-table-default_2x-d42b2ba4632c.png", Js + "table 2×2, h 0,95, cena 70", "Ogrodowy stolik na herbatę."),
        new GardenDecorType("pond", "Oczko wodne", "Ozdoby", 2, 2, .2f, 600, 8, Props + "w7-or-2-pond-default_2x-3644fc1782f2.png", Js + "pond 2×2, h 0,2, cena 220", "Małe oczko z liliami. Lubią je żaby i ważki."),
        new GardenDecorType("pergola", "Pergola z różami", "Ozdoby", 2, 2, 2.3f, 900, 9, Props + "w7-or-2-pergola-default_2x-22a4c9580197.png", Js + "pergola 2×2, h 2,3, cena 360", "Drewniana pergola z pnącą różą. Ozdoba całego ogrodu."),
    };

    static Dictionary<string, GardenDecorType> byId;
    public static GardenDecorType Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (byId == null) { var map = new Dictionary<string, GardenDecorType>(StringComparer.Ordinal); foreach (var t in Catalog) map[t.id] = t; byId = map; }
        return byId.TryGetValue(id, out var type) ? type : null;
    }

    public static void Ensure(UnityGardenSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        save.decor ??= new GardenDecorState();
        save.decor.items ??= Array.Empty<GardenDecorItem>();
        save.decor.undo ??= new GardenDecorUndo();
        save.decor.undo.kind ??= "";
        if (save.decor.nextId < 1) save.decor.nextId = 1;
        save.decor.initialized = true;
    }

    // ---------- siatka ----------
    // Wymiary podstawy po obrocie (nieparzysty obrót zamienia szerokość z głębokością).
    public static (int w, int d) Size(GardenDecorType type, int rot) => rot % 2 == 0 ? (type.w, type.d) : (type.d, type.w);
    public static GardenDecorRect Rect(GardenDecorType type, double x, double z, int rot)
    {
        var (w, d) = Size(type, rot);
        return new GardenDecorRect(x - w / 2.0, x + w / 2.0, z - d / 2.0, z + d / 2.0, type.height);
    }
    // Przyciąga do siatki 1×1 (środek pola); parzysta szerokość siada na krawędzi pól (placement.js snapPosition).
    public static (float x, float z) Snap(GardenDecorType type, double x, double z, int rot)
    {
        var (w, d) = Size(type, rot);
        double sx = w % 2 == 0 ? Math.Floor(x + .5) : Math.Floor(x) + .5;   // Math.round z JS: połówki w górę
        double sz = d % 2 == 0 ? Math.Floor(z + .5) : Math.Floor(z) + .5;
        return ((float)sx, (float)sz);
    }

    // ---------- karty z kłódką ----------
    static int Level(UnityGardenSave save) => GardenProgressionRules.Wisdom(GardenProgressionRules.TotalPoints(save)).level;
    public static int Owned(UnityGardenSave save, string type) { int n = 0; foreach (var item in save?.decor?.items ?? Array.Empty<GardenDecorItem>()) if (item != null && item.type == type) n++; return n; }
    public static int PlacedCount(UnityGardenSave save) { int n = 0; foreach (var item in save?.decor?.items ?? Array.Empty<GardenDecorItem>()) if (item != null && !item.stored) n++; return n; }
    public static int StoredCount(UnityGardenSave save) { int n = 0; foreach (var item in save?.decor?.items ?? Array.Empty<GardenDecorItem>()) if (item != null && item.stored) n++; return n; }

    public static GardenDecorCard Card(UnityGardenSave save, GardenDecorType type)
    {
        int level = Level(save), owned = Owned(save, type.id), placed = 0;
        foreach (var item in save?.decor?.items ?? Array.Empty<GardenDecorItem>()) if (item != null && item.type == type.id && !item.stored) placed++;
        if (type.price <= 0) return new GardenDecorCard(type, GardenDecorCardState.Hidden, "Pamiątka", false, owned, placed);
        if (level >= type.level) return new GardenDecorCard(type, GardenDecorCardState.Buyable, type.price + " monet", save != null && save.coins >= type.price, owned, placed);
        // Kłódka z progiem pojawia się najwyżej SignLead stopni przed odblokowaniem; dalsze pozycje są jeszcze niewidoczne.
        if (type.level - level <= SignLead) return new GardenDecorCard(type, GardenDecorCardState.Locked, "Od stopnia " + type.level, false, owned, placed);
        return new GardenDecorCard(type, GardenDecorCardState.Hidden, "", false, owned, placed);
    }

    /// <summary>Karty szuflady w kolejności katalogu (bez ukrytych).</summary>
    public static GardenDecorCard[] Cards(UnityGardenSave save)
    {
        var list = new List<GardenDecorCard>();
        foreach (var type in Catalog) { var card = Card(save, type); if (card.state != GardenDecorCardState.Hidden) list.Add(card); }
        return list.ToArray();
    }

    /// <summary>Cel na monety (do „bez celu” w symulacji i do Haliny): suma cen pozycji, których gracz jeszcze nie ma,
    /// dostępnych teraz albo w ciągu SignLead stopni (z kłódką). Każda pozycja raz — powtórki płotków nie są nowym celem.</summary>
    public static int TargetsInReach(UnityGardenSave save)
    {
        int level = Level(save), total = 0;
        foreach (var type in Catalog) if (type.price > 0 && type.level <= level + SignLead && Owned(save, type.id) == 0) total += type.price;
        return total;
    }

    // ---------- podgląd, zakup, przestawianie ----------
    /// <summary>Podgląd (ghost) bez zmian w zapisie: dokąd przyciągnie siatka i czy wolno tu postawić.</summary>
    public static GardenDecorResult Preview(UnityGardenSave save, string typeId, double x, double z, int rot, GardenDecorLayout layout = null, long ignoreId = 0)
    {
        var type = Find(typeId);
        if (type == null) return GardenDecorResult.Fail("Nie ma takiej ozdoby.");
        var (sx, sz) = Snap(type, x, z, rot);
        string error = (layout ?? GardenDecorLayout.Default).PlacementError(save, type, sx, sz, rot, ignoreId);
        return new GardenDecorResult(error == null, error ?? "Można tu postawić.", 0, type.price, sx, sz, rot);
    }

    /// <summary>Kup i postaw (Zatwierdź). Atomowo: monety, ozdoba i krok cofnięcia — albo nic. Anulowanie podglądu nie woła tej metody.</summary>
    public static GardenDecorResult BuyAndPlace(UnityGardenSave save, string typeId, double x, double z, int rot, double nowMs, GardenDecorLayout layout = null)
    {
        if (save == null) return GardenDecorResult.Fail("Brak zapisu.");
        Ensure(save);
        var type = Find(typeId);
        if (type == null || type.price <= 0) return GardenDecorResult.Fail("Tej ozdoby nie ma w sprzedaży.");
        if (!GardenCultivationClock.ValidTimestamp(nowMs)) return GardenDecorResult.Fail("Zegar gry jest niepoprawny.");
        if (Level(save) < type.level) return GardenDecorResult.Fail(type.name + ": od stopnia " + type.level + " Mądrości.");
        if (save.coins < type.price) return GardenDecorResult.Fail("Brakuje monet: " + type.name + " kosztuje " + type.price + ".");
        if (save.decor.nextId >= long.MaxValue) return GardenDecorResult.Fail("Nie można dodać kolejnej ozdoby.");
        var preview = Preview(save, typeId, x, z, rot, layout);
        if (!preview.ok) return preview;
        var item = new GardenDecorItem { id = save.decor.nextId, type = type.id, x = preview.x, z = preview.z, rot = rot, stored = false, coins = type.price, boughtAtMs = nowMs };
        save.coins -= type.price;
        save.decor.nextId++;
        Append(save, item);
        save.decor.undo = new GardenDecorUndo { kind = Buy, id = item.id, x = item.x, z = item.z, rot = item.rot, stored = false, coins = type.price, atMs = nowMs };
        return new GardenDecorResult(true, "Kupiono: " + type.name + " (" + type.price + " monet).", item.id, type.price, item.x, item.z, rot);
    }

    /// <summary>Przestaw ozdobę stojącą w ogrodzie albo postaw ją ze schowka. Bez kosztu.</summary>
    public static GardenDecorResult MoveTo(UnityGardenSave save, long id, double x, double z, int rot, GardenDecorLayout layout = null)
    {
        if (save == null) return GardenDecorResult.Fail("Brak zapisu.");
        Ensure(save);
        var item = Item(save, id);
        if (item == null) return GardenDecorResult.Fail("Nie ma takiej ozdoby.");
        var preview = Preview(save, item.type, x, z, rot, layout, id);
        if (!preview.ok) return preview;
        var undo = new GardenDecorUndo { kind = item.stored ? Place : Move, id = id, x = item.x, z = item.z, rot = item.rot, stored = item.stored, atMs = 0 };
        item.x = preview.x; item.z = preview.z; item.rot = rot; item.stored = false;
        save.decor.undo = undo;
        return new GardenDecorResult(true, (undo.kind == Place ? "Postawiono: " : "Przestawiono: ") + Find(item.type)?.name + ".", id, 0, item.x, item.z, rot);
    }

    /// <summary>Schowaj ozdobę do schowka „Urządź” — bezpłatnie, bez odkupywania.</summary>
    public static GardenDecorResult Store(UnityGardenSave save, long id)
    {
        if (save == null) return GardenDecorResult.Fail("Brak zapisu.");
        Ensure(save);
        var item = Item(save, id);
        if (item == null) return GardenDecorResult.Fail("Nie ma takiej ozdoby.");
        if (item.stored) return GardenDecorResult.Fail("Ta ozdoba jest już w schowku.");
        save.decor.undo = new GardenDecorUndo { kind = StoreKind, id = id, x = item.x, z = item.z, rot = item.rot, stored = false };
        item.stored = true;
        return new GardenDecorResult(true, "Schowano: " + Find(item.type)?.name + ".", id);
    }

    /// <summary>Jeden krok cofnięcia: zakup (zwrot monet), przestawienie, schowanie albo postawienie ze schowka.</summary>
    public static GardenDecorResult Undo(UnityGardenSave save, GardenDecorLayout layout = null)
    {
        if (save == null) return GardenDecorResult.Fail("Brak zapisu.");
        Ensure(save);
        var undo = save.decor.undo;
        if (string.IsNullOrEmpty(undo.kind)) return GardenDecorResult.Fail("Nie ma czego cofnąć.");
        var item = Item(save, undo.id);
        if (item == null) { save.decor.undo = new GardenDecorUndo(); return GardenDecorResult.Fail("Tej ozdoby już nie ma."); }
        if (undo.kind == Buy)
        {
            if (item.stored || item.x != undo.x || item.z != undo.z) return GardenDecorResult.Fail("Ozdoba zmieniła miejsce od zakupu.");
            if (undo.coins > int.MaxValue - save.coins) return GardenDecorResult.Fail("Licznik monet jest pełny.");
            Remove(save, item.id);
            save.coins += undo.coins;
            save.decor.undo = new GardenDecorUndo();
            return new GardenDecorResult(true, "Cofnięto zakup: " + Find(item.type)?.name + " (+" + undo.coins + " monet).", item.id, -undo.coins);
        }
        if (undo.stored)
        {
            item.stored = true;
            save.decor.undo = new GardenDecorUndo();
            return new GardenDecorResult(true, "Ozdoba wróciła do schowka.", item.id);
        }
        string error = (layout ?? GardenDecorLayout.Default).PlacementError(save, Find(item.type), undo.x, undo.z, undo.rot, item.id);
        if (error != null) return GardenDecorResult.Fail("Poprzednie miejsce jest zajęte. " + error);
        item.x = undo.x; item.z = undo.z; item.rot = undo.rot; item.stored = false;
        save.decor.undo = new GardenDecorUndo();
        return new GardenDecorResult(true, "Cofnięto.", item.id, 0, item.x, item.z, item.rot);
    }

    /// <summary>Bezpieczne miejsce obok wskazanego punktu (spirala jak findFreeSpot w placement.js) albo null.</summary>
    public static (float x, float z)? FindFreeSpot(UnityGardenSave save, string typeId, double nearX, double nearZ, int rot = 0, GardenDecorLayout layout = null, int radius = 8)
    {
        var type = Find(typeId);
        if (type == null) return null;
        layout ??= GardenDecorLayout.Default;
        for (int r = 0; r <= radius; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                    var (sx, sz) = Snap(type, nearX + dx, nearZ + dz, rot);
                    if (layout.PlacementError(save, type, sx, sz, rot) == null) return (sx, sz);
                }
        return null;
    }

    /// <summary>Ozdoby, które po rozbudowie (np. szklarnia L2) stałyby w obrysie, wracają bezpłatnie do schowka.</summary>
    public static int StoreOverlapping(UnityGardenSave save, GardenDecorRect rect, double pad = .1)
    {
        Ensure(save); int moved = 0;
        foreach (var item in save.decor.items)
        {
            var type = Find(item?.type);
            if (item == null || item.stored || type == null || !Rect(type, item.x, item.z, item.rot).Overlaps(rect, pad)) continue;
            item.stored = true; moved++;
        }
        if (moved > 0) save.decor.undo = new GardenDecorUndo();
        return moved;
    }

    /// <summary>Kontrakt zapisu (schema ≥ 7): poprawne id, typy, obroty, położenia i krok cofnięcia. Nieznane typy (nowszy katalog) zostają.</summary>
    public static string Invalid(GardenDecorState decor)
    {
        if (decor == null || !decor.initialized || decor.items == null || decor.undo == null) return "Invalid decor domain.";
        if (decor.nextId < 1) return "Invalid decor counter.";
        var ids = new HashSet<long>();
        foreach (var item in decor.items)
        {
            if (item == null || item.id < 1 || item.id >= decor.nextId || !ids.Add(item.id)) return "Invalid decor id.";
            if (string.IsNullOrWhiteSpace(item.type) || item.rot < 0 || item.rot > 3 || item.coins < 0) return "Invalid decor item.";
            if (float.IsNaN(item.x) || float.IsNaN(item.z) || float.IsInfinity(item.x) || float.IsInfinity(item.z)) return "Invalid decor position.";
            if (item.boughtAtMs != 0 && !GardenCultivationClock.ValidTimestamp(item.boughtAtMs)) return "Invalid decor time.";
        }
        string kind = decor.undo.kind ?? "";
        if (kind != "" && kind != Buy && kind != Move && kind != StoreKind && kind != Place) return "Invalid decor undo.";
        if (decor.undo.coins < 0) return "Invalid decor undo.";
        return null;
    }

    static GardenDecorItem Item(UnityGardenSave save, long id) { foreach (var item in save.decor.items) if (item != null && item.id == id) return item; return null; }
    static void Append(UnityGardenSave save, GardenDecorItem item)
    {
        var items = save.decor.items; Array.Resize(ref items, items.Length + 1); items[^1] = item; save.decor.items = items;
    }
    static void Remove(UnityGardenSave save, long id)
    {
        var list = new List<GardenDecorItem>(save.decor.items); list.RemoveAll(item => item != null && item.id == id); save.decor.items = list.ToArray();
    }
}
