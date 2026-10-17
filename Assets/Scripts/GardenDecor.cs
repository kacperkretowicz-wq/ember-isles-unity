using System;
using System.Collections.Generic;

// „Urządź” — dekoracje ogrodu (T26 + cel na monety po dworku, Kacper 16.10 23:40 pkt 8). Opis i ceny: Docs/Plan/MODEL_URZADZ.md.
// Czysta logika bez UnityEngine (testy rdzenia liczą ją też poza Unity). Układ i rzut: GardenDecorLayout. Widok w świecie: GardenDecorView.
// Źródło reguł stawiania: zamrożony bank JS ef5bec0 — src/core/garden/placement.js (siatka 1×1, obrysy, reguła zasłaniania)
// i content.js (DECORATIONS: wymiary, wysokości, nazwy). Ceny i stopnie nie pochodzą z JS ani z makiet — strojenie na symulacji 7 dni.

/// <summary>Jedna ozdoba w zapisie.</summary>
[Serializable] public sealed class GardenDecorItem
{
    public long id;
    public string type;
    // Środek podstawy na siatce 1×1 (współrzędne gruntu). Ozdoba w schowku nie stoi w ogrodzie (x, z = ostatnie miejsce).
    public float x, z;
    public int rot;
    public bool stored;
    // Zapłacona cena (0 = prezent) i chwila zakupu albo otrzymania.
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
    // Prezent (pamiątka): nie ma go w sprzedaży, trafia do schowka.
    public bool Gift => price <= 0;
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

/// <summary>Reguły „Urządź”: katalog, karty z kłódką, podgląd, zakup, przestawianie, schowek, jeden krok cofnięcia, prezenty.</summary>
public static class GardenDecor
{
    public const int Version = 1;
    public const string Buy = "buy", Move = "move", StoreKind = "store", Place = "place";
    // Szuflada pokazuje kłódkę z progiem najwyżej tyle stopni wcześniej (HAYDAY_ZASADY: „wcześniej jako zablokowane, nie wszystko naraz”).
    public const int SignLead = 2;
    // „Urządź” otwiera się ze stopniem pierwszych ozdób (do tego czasu wejście w doku z kłódką).
    public static int OpensAtLevel { get { int min = int.MaxValue; foreach (var t in Catalog) if (!t.Gift) min = Math.Min(min, t.level); return min; } }
    public static readonly string[] Categories = { "Donice", "Płotki i ścieżki", "Latarnie", "Ławki i stoły", "Kwiaty i krzewy", "Ozdoby" };

    const string Props = "Assets/ImportedEmber/Inbox/Props/";
    const string Js = "JS ef5bec0 DECORATIONS: ";

    // Katalog 1.0 (MODEL_URZADZ.md §3). Ceny i stopnie: strojenie na symulacji 7 dni (CoreDecorSimulationTests) — nie liczby z makiet.
    // Wymiary i wysokości: content.js @ef5bec0; pozycje bez odpowiednika w JS — wymiary z obrysu sprite'a (96 px = 1 pole siatki).
    public static readonly GardenDecorType[] Catalog =
    {
        new GardenDecorType("path", "Ścieżka", "Płotki i ścieżki", 1, 1, .06f, 10, 2, Props + "w7-or-1-path-default_2x-e1e529d9052d.png", Js + "path 1×1, h 0,06, cena 3", "Kamienna płytka. Poprowadź ją między rabatkami."),
        new GardenDecorType("fence", "Zielony płotek", "Płotki i ścieżki", 1, 1, .8f, 15, 2, Props + "w7-or-1-fence-sage_2x-180c6f64248d.png", Js + "fence 1×1, h 0,8, cena 6", "Niski płotek. Stawiaj bok w bok."),
        new GardenDecorType("stone", "Kamień", "Ozdoby", 1, 1, .6f, 25, 2, Props + "w7-or-2-stone-default_2x-862f5cb79cfc.png", Js + "stone 1×1, h 0,6, cena 5", "Omszały głaz. Dobrze wygląda obok lawendy."),
        new GardenDecorType("planter", "Donica z pelargonią", "Donice", 1, 1, .9f, 40, 2, Props + "w7-or-1-planter-default_2x-55899c0bfe42.png", Js + "planter 1×1, h 0,9, cena 12", "Terakotowa donica z różową pelargonią."),
        new GardenDecorType("fence_wood", "Drewniany płotek", "Płotki i ścieżki", 1, 1, .8f, 20, 3, Props + "a2-04-fence_2x-096d3c46cfdf.png", "nowa pozycja (wariant płotka)", "Płotek z sosnowych sztachet."),
        new GardenDecorType("clover", "Kępka koniczyny", "Kwiaty i krzewy", 1, 1, .4f, 30, 3, Props + "bd-clover_2x-d0b22a47f464.png", "nowa pozycja", "Niska kępka z białymi główkami."),
        new GardenDecorType("planter_sage", "Zielona donica z białą pelargonią", "Donice", 1, 1, .9f, 50, 3, Props + "w7-or-1-planter-sage_2x-6393290b635e.png", Js + "planter (wariant sage)", "Zielona donica, białe kwiaty."),
        new GardenDecorType("chair", "Krzesło ogrodowe", "Ławki i stoły", 1, 1, 1f, 60, 4, Props + "a2-04-chair_2x-33ee8a03731f.png", "nowa pozycja", "Drewniane krzesło na herbatę w cieniu."),
        new GardenDecorType("flower_pot", "Donica z zawilcami", "Donice", 1, 1, 1f, 70, 4, Props + "w7-or-1-specimen-default_2x-e596f30590c0.png", "nowa pozycja (sprite donicy z okazem)", "Terakotowa donica z różowymi zawilcami."),
        new GardenDecorType("meadow_cool", "Łączka chabrowa", "Kwiaty i krzewy", 1, 1, .6f, 90, 5, Props + "bd-meadow-cool_2x-1cf639d77280.png", "nowa pozycja", "Chabry i dzwonki w kępie trawy."),
        new GardenDecorType("small_table", "Mały stolik", "Ławki i stoły", 1, 1, .9f, 90, 5, Props + "a2-04-table_2x-960864739ab4.png", "nowa pozycja", "Stolik na konewkę albo dzbanek."),
        new GardenDecorType("flower_pot_sage", "Zielona donica z białymi zawilcami", "Donice", 1, 1, 1f, 80, 6, Props + "w7-or-1-specimen-sage_2x-197b6d7be343.png", "nowa pozycja (sprite donicy z okazem)", "Zielona donica, białe zawilce."),
        new GardenDecorType("meadow_warm", "Łączka słoneczna", "Kwiaty i krzewy", 1, 1, .6f, 90, 6, Props + "bd-meadow-warm_2x-2b9d371aaaae.png", "nowa pozycja", "Jaskry i koniczyna czerwona w kępie trawy."),
        new GardenDecorType("round_bush", "Krzew kulisty", "Kwiaty i krzewy", 1, 1, 1f, 110, 6, Props + "a2-04-round_2x-3065275b0ba6.png", "nowa pozycja", "Gęsty, przycięty w kulę krzew."),
        new GardenDecorType("lantern", "Latarenka", "Latarnie", 1, 1, 1.45f, 120, 6, Props + "w7-or-2-lantern-default_2x-2cc885b07b92.png", Js + "lantern 1×1, h 1,45, cena 45", "Wieczorem daje ciepłe światło."),
        new GardenDecorType("bench", "Zielona ławka", "Ławki i stoły", 2, 1, .95f, 150, 6, Props + "w7-or-1-bench-sage_2x-e22a7c27d18f.png", Js + "bench 2×1, h 0,95, cena 15", "Miejsce, żeby usiąść i popatrzeć na kwiaty."),
        new GardenDecorType("flowering_bush", "Kwitnący krzew", "Kwiaty i krzewy", 1, 1, .8f, 130, 7, Props + "a2-04-flowering_2x-5eea8df187be.png", "nowa pozycja", "Krzew obsypany drobnymi białymi kwiatami."),
        new GardenDecorType("lantern_sage", "Zielona latarenka", "Latarnie", 1, 1, 1.45f, 140, 7, Props + "w7-or-2-lantern-sage_2x-3520f85b9f6e.png", Js + "lantern (wariant sage)", "Zielona latarenka, ciepłe światło wieczorem."),
        new GardenDecorType("hedge", "Żywopłot", "Kwiaty i krzewy", 2, 1, .6f, 160, 7, Props + "a2-04-long_2x-3fef2faf3d43.png", "nowa pozycja", "Niski żywopłot. Dobrze oddziela kąciki ogrodu."),
        new GardenDecorType("feeder", "Karmnik", "Ozdoby", 1, 1, 1.4f, 180, 7, Props + "w7-or-2-feeder-default_2x-54aba6cf4e51.png", Js + "feeder 1×1, h 1,4, cena 40", "Przyciąga ptaki. Warto mieć w zasięgu wzroku."),
        new GardenDecorType("table", "Stolik", "Ławki i stoły", 2, 2, .95f, 240, 8, Props + "w7-or-2-table-default_2x-d42b2ba4632c.png", Js + "table 2×2, h 0,95, cena 70", "Ogrodowy stolik na herbatę."),
        new GardenDecorType("pond", "Oczko wodne", "Ozdoby", 2, 2, .2f, 600, 8, Props + "w7-or-2-pond-default_2x-3644fc1782f2.png", Js + "pond 2×2, h 0,2, cena 220", "Małe oczko z liliami. Lubią je żaby i ważki."),
        new GardenDecorType("pergola", "Pergola z różami", "Ozdoby", 2, 2, 2.3f, 900, 9, Props + "w7-or-2-pergola-default_2x-22a4c9580197.png", Js + "pergola 2×2, h 2,3, cena 360", "Drewniana pergola z pnącą różą. Ozdoba całego ogrodu."),
        // Prezent Haliny za 3. prośbę (GardenNeighborOrderRules.GiftFor). Nie ma go w sprzedaży.
        new GardenDecorType("can", "Ozdobna konewka", "Ozdoby", 1, 1, .55f, 0, 1, Props + "w7-or-1-can-default_2x-a1bfad270f88.png", Js + "can 1×1, h 0,55 (prezent)", "Ozdobna konewka od Haliny. Ta do podlewania jest zawsze pod ręką."),
    };

    static Dictionary<string, GardenDecorType> byId;
    public static GardenDecorType Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (byId == null) { var map = new Dictionary<string, GardenDecorType>(StringComparer.Ordinal); foreach (var t in Catalog) map[t.id] = t; byId = map; }
        return byId.TryGetValue(id, out var type) ? type : null;
    }

    /// <summary>Domena w zapisie. Pierwsze utworzenie przenosi do schowka prezenty Haliny zapisane przed „Urządź” (neighborOrders.giftIds).</summary>
    public static void Ensure(UnityGardenSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        save.decor ??= new GardenDecorState();
        save.decor.items ??= Array.Empty<GardenDecorItem>();
        save.decor.undo ??= new GardenDecorUndo();
        save.decor.undo.kind ??= "";
        if (save.decor.nextId < 1) save.decor.nextId = 1;
        if (save.decor.initialized) return;
        save.decor.initialized = true;
        foreach (string gift in save.neighborOrders?.giftIds ?? Array.Empty<string>()) AddGift(save, gift, 0);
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
    static IEnumerable<GardenDecorItem> Items(UnityGardenSave save) { foreach (var item in save?.decor?.items ?? Array.Empty<GardenDecorItem>()) if (item != null) yield return item; }
    public static int Owned(UnityGardenSave save, string type) { int n = 0; foreach (var item in Items(save)) if (item.type == type) n++; return n; }
    public static int PlacedCount(UnityGardenSave save) { int n = 0; foreach (var item in Items(save)) if (!item.stored && Find(item.type) != null) n++; return n; }
    public static int StoredCount(UnityGardenSave save) { int n = 0; foreach (var item in Items(save)) if (item.stored) n++; return n; }
    public static GardenDecorItem[] Placed(UnityGardenSave save) { var list = new List<GardenDecorItem>(); foreach (var item in Items(save)) if (!item.stored && Find(item.type) != null) list.Add(item); return list.ToArray(); }
    public static GardenDecorItem[] Stored(UnityGardenSave save) { var list = new List<GardenDecorItem>(); foreach (var item in Items(save)) if (item.stored && Find(item.type) != null) list.Add(item); return list.ToArray(); }
    public static bool IsOpen(UnityGardenSave save) => Level(save) >= OpensAtLevel;

    public static GardenDecorCard Card(UnityGardenSave save, GardenDecorType type)
    {
        int level = Level(save), owned = Owned(save, type.id), placed = 0;
        foreach (var item in Items(save)) if (item.type == type.id && !item.stored) placed++;
        if (type.Gift) return new GardenDecorCard(type, GardenDecorCardState.Hidden, "Prezent", false, owned, placed);
        if (level >= type.level) return new GardenDecorCard(type, GardenDecorCardState.Buyable, type.price + " monet", save != null && save.coins >= type.price, owned, placed);
        // Kłódka z progiem pojawia się najwyżej SignLead stopni przed odblokowaniem; dalsze pozycje są jeszcze niewidoczne.
        if (type.level - level <= SignLead) return new GardenDecorCard(type, GardenDecorCardState.Locked, "Od stopnia " + type.level, false, owned, placed);
        return new GardenDecorCard(type, GardenDecorCardState.Hidden, "", false, owned, placed);
    }

    /// <summary>Karty szuflady w kolejności katalogu (bez ukrytych i bez prezentów — te są w schowku).</summary>
    public static GardenDecorCard[] Cards(UnityGardenSave save)
    {
        var list = new List<GardenDecorCard>();
        foreach (var type in Catalog) { var card = Card(save, type); if (card.state != GardenDecorCardState.Hidden) list.Add(card); }
        return list.ToArray();
    }

    /// <summary>Cel na monety (miara „bez celu” w symulacji): suma cen pozycji, których gracz jeszcze nie ma, dostępnych teraz
    /// albo w ciągu SignLead stopni (z kłódką). Każda pozycja raz — kolejny płotek nie jest nowym celem.</summary>
    public static int TargetsInReach(UnityGardenSave save)
    {
        int level = Level(save), total = 0;
        foreach (var type in Catalog) if (!type.Gift && type.level <= level + SignLead && Owned(save, type.id) == 0) total += type.price;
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
        if (type == null || type.Gift) return GardenDecorResult.Fail("Tej ozdoby nie ma w sprzedaży.");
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
        if (item == null || Find(item.type) == null) return GardenDecorResult.Fail("Nie ma takiej ozdoby.");
        var preview = Preview(save, item.type, x, z, rot, layout, id);
        if (!preview.ok) return preview;
        var undo = new GardenDecorUndo { kind = item.stored ? Place : Move, id = id, x = item.x, z = item.z, rot = item.rot, stored = item.stored };
        item.x = preview.x; item.z = preview.z; item.rot = rot; item.stored = false;
        save.decor.undo = undo;
        return new GardenDecorResult(true, (undo.kind == Place ? "Postawiono: " : "Przestawiono: ") + Find(item.type).name + ".", id, 0, item.x, item.z, rot);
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
        return new GardenDecorResult(true, "Schowano: " + (Find(item.type)?.name ?? "ozdoba") + ".", id);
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
        string name = Find(item.type)?.name ?? "ozdoba";
        if (undo.kind == Buy)
        {
            if (item.stored || item.x != undo.x || item.z != undo.z || item.rot != undo.rot) return GardenDecorResult.Fail("Ozdoba zmieniła miejsce od zakupu.");
            if (undo.coins > int.MaxValue - save.coins) return GardenDecorResult.Fail("Licznik monet jest pełny.");
            Remove(save, item.id);
            save.coins += undo.coins;
            save.decor.undo = new GardenDecorUndo();
            return new GardenDecorResult(true, "Cofnięto zakup: " + name + " (+" + undo.coins + " monet).", item.id, -undo.coins);
        }
        if (undo.stored)
        {
            item.stored = true;
            save.decor.undo = new GardenDecorUndo();
            return new GardenDecorResult(true, name + " wraca do schowka.", item.id);
        }
        string error = (layout ?? GardenDecorLayout.Default).PlacementError(save, Find(item.type), undo.x, undo.z, undo.rot, item.id);
        if (error != null) return GardenDecorResult.Fail("Poprzednie miejsce jest zajęte. " + error);
        item.x = undo.x; item.z = undo.z; item.rot = undo.rot; item.stored = false;
        save.decor.undo = new GardenDecorUndo();
        return new GardenDecorResult(true, "Cofnięto: " + name + ".", item.id, 0, item.x, item.z, item.rot);
    }

    /// <summary>Koniec trybu „Urządź” (zamknięcie szuflady, nowe uruchomienie gry): zakupy i ruchy są utrwalone, krok cofnięcia znika.</summary>
    public static bool EndSession(UnityGardenSave save)
    {
        if (save?.decor?.undo == null || string.IsNullOrEmpty(save.decor.undo.kind)) return false;
        save.decor.undo = new GardenDecorUndo();
        return true;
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

    /// <summary>Prezent (np. od Haliny) trafia do schowka: bez monet, bez kroku cofnięcia. Nieznany typ = false.</summary>
    public static bool AddGift(UnityGardenSave save, string typeId, double nowMs)
    {
        if (save?.decor == null || Find(typeId) == null || save.decor.nextId >= long.MaxValue) return false;
        Append(save, new GardenDecorItem { id = save.decor.nextId++, type = typeId, stored = true, coins = 0, boughtAtMs = GardenCultivationClock.ValidTimestamp(nowMs) ? nowMs : 0 });
        return true;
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
        if (decor.undo.coins < 0 || float.IsNaN(decor.undo.x) || float.IsNaN(decor.undo.z) || decor.undo.rot < 0 || decor.undo.rot > 3) return "Invalid decor undo.";
        return null;
    }

    static GardenDecorItem Item(UnityGardenSave save, long id) { foreach (var item in Items(save)) if (item.id == id) return item; return null; }
    static void Append(UnityGardenSave save, GardenDecorItem item)
    {
        var items = save.decor.items; Array.Resize(ref items, items.Length + 1); items[^1] = item; save.decor.items = items;
    }
    static void Remove(UnityGardenSave save, long id)
    {
        var list = new List<GardenDecorItem>(save.decor.items); list.RemoveAll(item => item != null && item.id == id); save.decor.items = list.ToArray();
    }
}
