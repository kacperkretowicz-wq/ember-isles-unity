using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>Jeden kupiony obiekt mapy (pary rabat nie: ich stan to liczba rabat w zapisie).</summary>
[Serializable]
public sealed class GardenMapPurchase
{
    public string id;
    public double atMs;
    public int coins;
}

/// <summary>Domena zapisu od schema 6. Pusta domena = nic poza parami nie jest kupione.</summary>
[Serializable]
public sealed class GardenMapState
{
    public bool initialized;
    public GardenMapPurchase[] bought = Array.Empty<GardenMapPurchase>();
}

public enum GardenMapUnlockState { Hidden, Locked, Soon, Buyable, Unlocked }

/// <summary>
/// Jeden zablokowany obiekt mapy: para rabat, poziom budynku, parcela, miejsce za bramą albo działka planu W2.
/// Liczby i ich status: Docs/Plan/MODEL_ODBLOKOWAN.md §4.
/// </summary>
public sealed class GardenMapUnlock
{
    public readonly string id, kind, system, name, release, source, w2;
    // level = stopień Mądrości zakupu (0 = nieustalony, wtedy od razu „Wkrótce”); revealLevel = od kiedy widać tabliczkę.
    // beds = liczba rabat po zakupie pary; chapter = numer rozdziału fabuły Haliny (1 = pierwszy).
    public readonly int level, coins, revealLevel, chapter, plank, stone, rope, beds;
    readonly string[] requires;

    public GardenMapUnlock(string id, string kind, string system, string name, int level, int coins, int revealLevel, string release, string source,
        string w2 = null, string[] requires = null, int chapter = 0, int plank = 0, int stone = 0, int rope = 0, int beds = 0)
    {
        this.id = id; this.kind = kind; this.system = system; this.name = name; this.level = level; this.coins = coins; this.revealLevel = revealLevel;
        this.release = release; this.source = source; this.w2 = w2 ?? ""; this.requires = requires ?? Array.Empty<string>(); this.chapter = chapter;
        this.plank = plank; this.stone = stone; this.rope = rope; this.beds = beds;
    }

    public string[] Requires => (string[])requires.Clone();
    public bool NeedsMaterials => plank > 0 || stone > 0 || rope > 0;
}

/// <summary>Co umie dana wersja gry. Wpis gotowego systemu i wydania można kupić; reszta jest zapowiedzią.</summary>
public sealed class GardenMapBuild
{
    public readonly string name;
    public readonly bool postLaunch, undecided, waiveMaterials;
    readonly HashSet<string> systems;

    public GardenMapBuild(string name, bool postLaunch, bool undecided, bool waiveMaterials, params string[] systems)
    {
        this.name = name; this.postLaunch = postLaunch; this.undecided = undecided; this.waiveMaterials = waiveMaterials;
        this.systems = new HashSet<string>(systems ?? Array.Empty<string>(), StringComparer.Ordinal);
    }

    // Stragan (plac targowy) działa w każdej wersji gry: to jedno z pierwszych odblokowań (Kacper 16.10 22:39).
    public bool Ready(string system) => system == GardenMapUnlocks.StallSystem || systems.Contains("*") || systems.Contains(system);
    public bool Releases(string release) => release == GardenMapUnlocks.Release10 || release == GardenMapUnlocks.ReleaseLater && postLaunch || release == GardenMapUnlocks.ReleaseUndecided && undecided;

    // Gra dziś: działa tylko rozbudowa o pary rabat (GardenExpansion).
    public static readonly GardenMapBuild Today = new GardenMapBuild("gra dziś", false, false, false, GardenMapUnlocks.BedsSystem);
    // Plan 1.0 (D24, biblia r.10): dom L2, szklarnia L1, parcela 2. Materiałów do parceli nie ma skąd wziąć (brak tablicy dostaw).
    public static readonly GardenMapBuild Plan10 = new GardenMapBuild("plan 1.0", false, false, false, GardenMapUnlocks.BedsSystem, "dom", "szklarnia", "parcele");
    // „Co jeśli” do pytania 5 (MODEL_ODBLOKOWAN.md §9): plan 1.0, ale parcela 2 za same monety, dopóki nie ma tablicy dostaw.
    public static readonly GardenMapBuild Plan10NoMaterials = new GardenMapBuild("plan 1.0, parcela bez materiałów", false, false, true, GardenMapUnlocks.BedsSystem, "dom", "szklarnia", "parcele");
    // „Co jeśli” planu W2 r7: plan 1.0 + 20 działek W2 po cenach r7 (bez materiałów i bez treści po premierze).
    public static readonly GardenMapBuild PlanW2 = new GardenMapBuild("plan 1.0 + działki W2", false, true, false, GardenMapUnlocks.BedsSystem, "dom", "szklarnia", "parcele",
        "rozszerzenie", "pola", "sad", "warsztat_materialow", "warsztat_bukietow", "targ", "stodola");
    // Wszystko gotowe, materiały pominięte — tylko testy ścieżki zakupu.
    public static readonly GardenMapBuild Full = new GardenMapBuild("wszystko", true, true, true, "*");
}

/// <summary>Stan jednego wpisu dla sceny i UI: tabliczka, opis warunku, czy stać gracza.</summary>
public readonly struct GardenMapStatus
{
    public readonly string id, sign, reason;
    public readonly GardenMapUnlockState state;
    public readonly bool affordable;
    public readonly int missingCoins;
    public GardenMapStatus(string id, GardenMapUnlockState state, string sign, string reason, bool affordable, int missingCoins)
    { this.id = id; this.state = state; this.sign = sign; this.reason = reason; this.affordable = affordable; this.missingCoins = missingCoins; }
}

public readonly struct GardenMapPurchaseResult
{
    public readonly bool ok;
    public readonly string id, message;
    public readonly int coins;
    public GardenMapPurchaseResult(bool ok, string id, int coins, string message) { this.ok = ok; this.id = id; this.coins = coins; this.message = message; }
}

/// <summary>
/// Odblokowania i ekspansja mapy (Docs/Plan/MODEL_ODBLOKOWAN.md). Czysta logika bez UnityEngine: katalog, stany,
/// zakup, efekty i kontrakt danych dla sceny W2. Zakup zmienia wyłącznie monety i save.map.bought — atomowo.
/// Pary rabat kupuje GardenExpansion (tworzy obiekty rabat); tutaj jest ich cena, próg i stan.
/// </summary>
public static class GardenMapUnlocks
{
    public const int Version = 1;
    public const string Pair = "para", Building = "budynek", Parcel = "parcela", Place = "miejsce", Lot = "dzialka";
    public const string BedsSystem = "rabaty";
    // Stragan = osobny plac targowy, jedno z pierwszych odblokowań: tabliczka od startu, zakup w pierwszej sesji samouczka
    // (Kacper 16.10 22:39). Bez niego przy straganie nie ma klientów (GardenStallDemand). Koszt: założenie do decyzji —
    // mieści się w starcie #55 (12 monet), więc odblokowanie nie czeka na pierwszą sprzedaż.
    public const string StallId = "stragan", StallSystem = "stragan";
    public const int StallCoins = 10;
    public const string Release10 = "1.0", ReleaseLater = "po_premierze", ReleaseUndecided = "do_decyzji";
    public const int StartBeds = 6, MaxBeds = 24;
    // Kolejny poziom budynku pojawia się tyle stopni przed progiem zakupu (HAYDAY_ZASADY 32: wcześniej, nie wszystko naraz).
    public const int UpgradeLead = 2;
    // Halina proponuje kolejne miejsce (NextGoal) najwcześniej tyle minut gry po poprzedniej nowości — gatunku, parze, miejscu
    // (arch §8 „Tempo”: jedna nowość co 10–15 min; „inne czekają”). Reguła prezentacji dla Haliny/HUD; tabliczki zostają na mapie.
    public const int GoalPauseMinutes = 10;
    // Tempo nowych miejsc (strojenie straganu, Docs/Plan/MODEL_STRAGANU.md §5): kolejne miejsce poza parami rabat (budynek, parcela,
    // działka W2) najwcześniej tyle godzin zegara po poprzednim zakupie miejsca…
    public const double PlaceGapHours = 48;
    // …i najwyżej tyle miejsc w dowolnych 7 dniach zegara (Kacper 16.10: „2–3 nowe rzeczy w tygodniu 1”; aktywny gracz kupował 8).
    // Sama przerwa 48 h dopuszcza 4 miejsca w tygodniu (dzień 1, 3, 5, 7) — tak kupował gracz grający 6–8 h dziennie.
    // Reguły działają w wersjach z zegarem (Status/Describe/NextGoal z nowMs, NativeGarden.BuyMapUnlock); bez zegara — sam katalog.
    // Plac targowy jest poza tempem (Kacper 16.10 23:40 pkt 4): otwiera go samouczek, więc nie liczy się do 3 miejsc w tygodniu,
    // nie zaczyna przerwy 48 h i sam nigdy na nią nie czeka. Limit dotyczy miejsc po samouczku (Paced).
    public const int PlacesPerWeek = 3;
    public const double WeekHours = 168;

    const string PairSource = "cena: plan r.3.3; stopień: T24";
    const string StallSource = "Kacper 16.10 22:39 (stragan = plac targowy, wczesne odblokowanie); koszt 10: założenie (start #55 = 12 monet)";
    const string PlanSource = "plan (biblia, arch §8) = JS ef5bec0";
    const string PlaceSource = "plan r.5 (zał.)";
    const string W2Source = "W2 r7 — propozycja do zatwierdzenia";

    // ---------- ceny par (jedno źródło dla GardenExpansion i symulatora) ----------
    // Algebraicznie 40 + max(0, rabaty − 6) / 2 × 40 (biblia r.3.3: 40, 80, …, 360).
    public static int PairPrice(int currentCount) => (int)Math.Min(int.MaxValue, 40L + Math.Max(0L, (long)currentCount - StartBeds) * 20L);

    // ---------- katalog ----------
    // Pola statyczne startują w kolejności tekstu: tabela W2 musi stać przed katalogiem.
    // Kopia liczb z /workspace/koordynacja/review/w2-plan/PLAN-r7.json (odblokowania X7-01…X7-20, 16.10 14:46).
    static readonly (string id, string name, string system, int level, int coins)[] W2Lots =
    {
        ("X7-01", "Łąka", "rozszerzenie", 16, 2250), ("X7-02", "Pola", "pola", 15, 1550), ("X7-03", "Sad", "sad", 16, 2000),
        ("X7-04", "Warsztat", "warsztat_materialow", 13, 2600), ("X7-05", "Pola", "pola", 13, 1250), ("X7-06", "Sad", "sad", 12, 1400),
        ("X7-07", "Pola", "pola", 11, 950), ("X7-08", "Łąka", "rozszerzenie", 11, 1500), ("X7-09", "Bukiety", "warsztat_bukietow", 9, 1700),
        ("X7-10", "Sad", "sad", 10, 1100), ("X7-11", "Targ", "targ", 7, 800), ("X7-12", "Działka pod stodołę", "stodola", 8, 2350),
        ("X7-13", "Pola", "pola", 10, 800), ("X7-14", "Sad", "sad", 11, 1250), ("X7-15", "Łąka", "rozszerzenie", 12, 1650),
        ("X7-16", "Bukiety", "warsztat_bukietow", 13, 2300), ("X7-17", "Warsztat", "warsztat_materialow", 14, 2750), ("X7-18", "Pola", "pola", 15, 1550),
        ("X7-19", "Sad", "sad", 16, 2000), ("X7-20", "Łąka", "rozszerzenie", 16, 2250),
    };

    // Rabaty 7–22 planu W2 r7 (layout_ogrodu.obiekty: „Rabata uzupełniająca 7–14”, U7-1…6, V7-1…2) przypisane parom po kolei.
    // Propozycja: R11+L1 leżą w dwóch różnych grupach po 3 rabaty; para 23–24 nie ma miejsca w r7 (Docs/Plan/API_ODBLOKOWAN_W2.md).
    static readonly string[] W2PairBeds = { "A1+A2", "R9+R10", "R11+L1", "L2+M1", "U7-1+U7-2", "U7-3+U7-4", "U7-5+U7-6", "V7-1+V7-2", "" };

    static readonly GardenMapUnlock[] Entries = BuildCatalog();
    static readonly Dictionary<string, GardenMapUnlock> ById = Index();

    static GardenMapUnlock[] BuildCatalog()
    {
        var list = new List<GardenMapUnlock>();
        // Plac targowy ze straganem: stopień 1, tabliczka od startu (revealLevel 0), kupowany w pierwszej sesji.
        list.Add(new GardenMapUnlock(StallId, Place, StallSystem, "Plac targowy", 1, StallCoins, 0, Release10, StallSource));
        // Pary rabat 7–24 na działce 1. Pierwsza widoczna od startu (arch §2: obrys G09), kolejne po zakupie poprzedniej.
        for (int count = StartBeds; count + 2 <= MaxBeds; count += 2)
        {
            int beds = count + 2;
            list.Add(new GardenMapUnlock(PairId(beds), Pair, BedsSystem, "Rabaty " + (count + 1) + "–" + beds, GardenEconomyModel.PlotPairLevel(count), PairPrice(count), 1,
                Release10, PairSource, W2PairBeds[(count - StartBeds) / 2], count == StartBeds ? null : new[] { PairId(count) }, beds: beds));
        }
        // Budynki na działce (biblia GENERATED:BUILDINGS, house.js, greenhouse.js).
        list.Add(new GardenMapUnlock("szklarnia-1", Building, "szklarnia", "Tunel foliowy", 5, 420, 1, Release10, PlanSource, "GH"));
        list.Add(new GardenMapUnlock("szklarnia-2", Building, "szklarnia", "Drewniana szklarnia", 9, 950, 9 - UpgradeLead, ReleaseLater, PlanSource, "GH", new[] { "szklarnia-1" }));
        list.Add(new GardenMapUnlock("szklarnia-3", Building, "szklarnia", "Oranżeria wiktoriańska", 15, 2400, 15 - UpgradeLead, ReleaseLater, PlanSource, "GH", new[] { "szklarnia-2" }));
        list.Add(new GardenMapUnlock("dom-2", Building, "dom", "Bielony Dworek z Gankiem", 5, 400, 5 - UpgradeLead, Release10, PlanSource, "G01"));
        list.Add(new GardenMapUnlock("dom-3", Building, "dom", "Dworkowa Posiadłość", 12, 1500, 12 - UpgradeLead, ReleaseLater, PlanSource, "G01", new[] { "dom-2" }));
        list.Add(new GardenMapUnlock("dom-4", Building, "dom", "Rezydencja Ogrodowa", 20, 4000, 20 - UpgradeLead, ReleaseLater, PlanSource, "G01", new[] { "dom-3" }));
        // Parcele za bramami (land.js): materiały z tablicy dostaw, której w Unity jeszcze nie ma.
        list.Add(new GardenMapUnlock("parcela-2", Parcel, "parcele", "Łąka sąsiadki", 8, 900, 1, Release10, PlanSource, "G-NE", plank: 3, stone: 2, rope: 1));
        list.Add(new GardenMapUnlock("parcela-3", Parcel, "parcele", "Pole przy strumieniu", 13, 2600, 1, ReleaseLater, PlanSource, "G-SE", new[] { "parcela-2" }, plank: 5, stone: 4, rope: 2));
        list.Add(new GardenMapUnlock("parcela-4", Parcel, "parcele", "Zagajnik za domem", 19, 5500, 1, ReleaseLater, PlanSource, "G-NW", new[] { "parcela-3" }, plank: 8, stone: 6, rope: 3));
        // Miejsca z biblii r.5 (liczby „zał.” planu). Łowisko to T45 w 1.0; koszt ustali T45.
        list.Add(new GardenMapUnlock("lowisko", Place, "lowisko", "Łowisko przy strumieniu", 5, 0, 5 - UpgradeLead, Release10, PlaceSource, "G-SE", chapter: 3));
        list.Add(new GardenMapUnlock("pasieka", Place, "pasieka", "Kwietna Łąka Zapylaczy i Pasieka", 12, 800, 12 - UpgradeLead, ReleaseLater, PlaceSource, "G-NE", new[] { "parcela-2" }, 5, plank: 4, rope: 2));
        list.Add(new GardenMapUnlock("herbaciarnia", Place, "herbaciarnia", "Herbaciarnia", 16, 1600, 16 - UpgradeLead, ReleaseLater, PlaceSource, "G-NE", new[] { "parcela-2" }, 7, plank: 6));
        list.Add(new GardenMapUnlock("polana", Place, "polana", "Leśna Polana", 20, 2200, 20 - UpgradeLead, ReleaseLater, PlaceSource, "G-SW", null, 9, plank: 4, stone: 4));
        list.Add(new GardenMapUnlock("przystan", Place, "przystan", "Przystań nad Stawem", 24, 3000, 24 - UpgradeLead, ReleaseLater, PlaceSource, "G-SE", new[] { "parcela-3" }, 10, plank: 8, rope: 3));
        list.Add(new GardenMapUnlock("mlyn", Place, "mlyn", "Stary Młyn Wodny", 30, 4500, 30 - UpgradeLead, ReleaseLater, PlaceSource, "G-SE", null, 11, plank: 10, stone: 8));
        list.Add(new GardenMapUnlock("wzgorze", Place, "wzgorze", "Wzgórze Wiatrakowe", 35, 6000, 35 - UpgradeLead, ReleaseLater, PlaceSource, "G-NW", null, 12, plank: 12, stone: 10));
        list.Add(new GardenMapUnlock("oranzeria", Place, "oranzeria", "Szklana Oranżeria i Motylarnia", 45, 9000, 45 - UpgradeLead, ReleaseLater, PlaceSource, "G-NW", new[] { "parcela-4", "szklarnia-3" }, 14, plank: 16, stone: 12));
        // Działki planu W2 r7 (PLAN-r7.json „odblokowania”): tabliczka od startu, liczby do zatwierdzenia.
        foreach (var lot in W2Lots) list.Add(new GardenMapUnlock("w2-" + lot.id, Lot, lot.system, lot.name, lot.level, lot.coins, 1, ReleaseUndecided, W2Source, lot.id));
        // Zagrody W2 r7 z podpisem „wkrótce” (T31): stopień nieustalony.
        list.Add(new GardenMapUnlock("w2-K", Building, "zwierzeta", "Kurnik", 0, 0, 1, ReleaseLater, "W2 r7 — „wg T31”", "K"));
        list.Add(new GardenMapUnlock("w2-KR", Building, "zwierzeta", "Zagroda królików", 0, 0, 1, ReleaseLater, "W2 r7 — „wg zatwierdzonej karty”", "KR"));
        list.Add(new GardenMapUnlock("w2-OW", Building, "zwierzeta", "Wiata owiec", 0, 0, 1, ReleaseLater, "W2 r7 — „wg zatwierdzonej karty”", "OW"));
        return list.ToArray();
    }

    static Dictionary<string, GardenMapUnlock> Index()
    {
        var index = new Dictionary<string, GardenMapUnlock>(StringComparer.Ordinal);
        foreach (var entry in Entries) index.Add(entry.id, entry);
        return index;
    }

    public static string PairId(int bedsAfter) => "para-" + bedsAfter.ToString("00", CultureInfo.InvariantCulture);
    public static GardenMapUnlock[] Catalog => (GardenMapUnlock[])Entries.Clone();
    public static GardenMapUnlock Find(string id) => id != null && ById.TryGetValue(id, out var entry) ? entry : null;

    // ---------- zapis ----------
    /// <summary>Tworzy domenę mapy. Starszy zapis (schema &lt; 6) dostaje pustą listę: pary dalej wynikają z liczby rabat.</summary>
    public static void Ensure(UnityGardenSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        if (save.map == null) save.map = new GardenMapState();
        save.map.bought ??= Array.Empty<GardenMapPurchase>();
        save.map.initialized = true;
    }

    public static bool IsBought(UnityGardenSave save, string id)
    {
        foreach (var purchase in save?.map?.bought ?? Array.Empty<GardenMapPurchase>())
            if (purchase != null && purchase.id == id) return true;
        return false;
    }

    public static int Beds(UnityGardenSave save) => save?.plants?.Length ?? StartBeds;
    public static int Level(UnityGardenSave save) => GardenProgressionRules.Wisdom(GardenProgressionRules.TotalPoints(save)).level;
    // Numer bieżącego rozdziału fabuły (1 = pierwszy), jak w biblii r.5 „rozdział N”.
    public static int Chapter(UnityGardenSave save) => (save?.story?.chapter ?? 0) + 1;

    public static bool IsUnlocked(UnityGardenSave save, string id)
    {
        var entry = Find(id);
        if (entry == null) return IsBought(save, id);
        return entry.kind == Pair ? Beds(save) >= entry.beds : IsBought(save, id);
    }

    // ---------- stan i tabliczka ----------
    public static GardenMapUnlockState State(UnityGardenSave save, GardenMapUnlock entry, GardenMapBuild build) => Status(save, entry, build).state;

    public static GardenMapStatus Status(UnityGardenSave save, string id, GardenMapBuild build)
    {
        var entry = Find(id);
        return entry == null ? new GardenMapStatus(id, GardenMapUnlockState.Hidden, "", "Nie ma takiego miejsca.", false, 0) : Status(save, entry, build);
    }

    public static GardenMapStatus Status(UnityGardenSave save, GardenMapUnlock entry, GardenMapBuild build)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        build ??= GardenMapBuild.Today;
        if (IsUnlocked(save, entry.id)) return new GardenMapStatus(entry.id, GardenMapUnlockState.Unlocked, "", entry.name + " · odblokowane.", true, 0);
        int level = Level(save);
        foreach (string before in entry.Requires)
            if (!IsUnlocked(save, before)) return new GardenMapStatus(entry.id, GardenMapUnlockState.Hidden, "", "Najpierw: " + (Find(before)?.name ?? before) + ".", false, 0);
        if (level < entry.revealLevel) return new GardenMapStatus(entry.id, GardenMapUnlockState.Hidden, "", "", false, 0);
        if (entry.kind == Pair && Beds(save) != entry.beds - 2)
            return new GardenMapStatus(entry.id, GardenMapUnlockState.Hidden, "", "Ta działka ma inną liczbę rabat.", false, 0);
        if (entry.level > 0 && level < entry.level)
            return new GardenMapStatus(entry.id, GardenMapUnlockState.Locked, LockedSign(entry),
                entry.name + ": odblokujesz na stopniu " + entry.level + " Mądrości.", false, 0);
        if (entry.chapter > 0 && Chapter(save) < entry.chapter)
            return new GardenMapStatus(entry.id, GardenMapUnlockState.Locked, "Od rozdziału " + entry.chapter,
                entry.name + ": odblokujesz w rozdziale " + entry.chapter + " opowieści Haliny.", false, 0);
        string soon = SoonReason(entry, build);
        if (soon != null) return new GardenMapStatus(entry.id, GardenMapUnlockState.Soon, "Wkrótce", soon, false, 0);
        int missing = Math.Max(0, entry.coins - Math.Max(0, save.coins));
        // Dopełniacz po „brakuje”: 1 monety, 2/5/22 monet.
        string reason = missing > 0 ? "Brakuje " + missing + (missing == 1 ? " monety" : " monet") + " na: " + entry.name + "." : entry.kind == Pair ? "Przygotuj dwie rabatki za " + entry.coins + " monet." : "Kup za " + PriceText(entry) + ".";
        return new GardenMapStatus(entry.id, GardenMapUnlockState.Buyable, BuyableSign(entry), reason, missing == 0, missing);
    }

    /// <summary>Czy ta wersja gry sprzeda wpis po spełnieniu warunków (inaczej po progu stopnia pokazuje „Wkrótce”).</summary>
    public static bool Offered(GardenMapUnlock entry, GardenMapBuild build)
    {
        if (entry == null) return false;
        build ??= GardenMapBuild.Today;
        return entry.level > 0 && build.Ready(entry.system) && build.Releases(entry.release) && (!entry.NeedsMaterials || build.waiveMaterials);
    }

    static string SoonReason(GardenMapUnlock entry, GardenMapBuild build)
    {
        if (Offered(entry, build)) return null;
        if (entry.NeedsMaterials && entry.level > 0 && build.Ready(entry.system) && build.Releases(entry.release))
            return entry.name + ": potrzebne materiały z dostaw (" + MaterialsText(entry) + "). Dostawy jeszcze nie działają.";
        return entry.name + ": wkrótce w ogrodzie.";
    }

    static string LockedSign(GardenMapUnlock entry) => entry.kind == Pair ? "2 grządki · od stopnia " + entry.level : "Od stopnia " + entry.level;
    static string BuyableSign(GardenMapUnlock entry) => entry.kind == Pair ? "2 grządki · " + entry.coins : PriceText(entry);

    public static string PriceText(GardenMapUnlock entry)
    {
        string coins = entry.coins + " " + Plural(entry.coins, "moneta", "monety", "monet");
        return entry.NeedsMaterials ? coins + " + " + MaterialsText(entry) : coins;
    }

    public static string MaterialsText(GardenMapUnlock entry)
    {
        var parts = new List<string>();
        if (entry.plank > 0) parts.Add(entry.plank + " " + Plural(entry.plank, "deska", "deski", "desek"));
        if (entry.stone > 0) parts.Add(entry.stone + " " + Plural(entry.stone, "kamień", "kamienie", "kamieni"));
        if (entry.rope > 0) parts.Add(entry.rope + " " + Plural(entry.rope, "sznurek", "sznurki", "sznurków"));
        return string.Join(", ", parts);
    }

    static string Plural(int count, string one, string few, string many)
    {
        if (count == 1) return one;
        int tens = count % 100, units = count % 10;
        return units >= 2 && units <= 4 && (tens < 12 || tens > 14) ? few : many;
    }

    /// <summary>Stan wszystkich wpisów w kolejności katalogu — scena W2 rysuje z tego tabliczki.</summary>
    public static GardenMapStatus[] Describe(UnityGardenSave save, GardenMapBuild build)
    {
        var list = new GardenMapStatus[Entries.Length];
        for (int i = 0; i < Entries.Length; i++) list[i] = Status(save, Entries[i], build);
        return list;
    }

    /// <summary>
    /// Jeden bieżący cel rozwoju dla Haliny i HUD (arch §8: „jeden widoczny bieżący cel”; „jedno miejsce dostaje pełne
    /// odsłonięcie, inne czekają”). Najpierw to, co można kupić: para rabat, potem najniższy stopień, potem kolejność katalogu —
    /// cel trzyma się do zakupu (wyprzedza go tylko nowa para albo niższy stopień). Gdy nic nie jest do kupienia: najbliższa tabliczka
    /// „od stopnia X”, którą ta wersja gry sprzeda (Halina zapowiada miejsce przed odsłonięciem). „Wkrótce” nie jest celem.
    /// Pozostałe wpisy dalej mają tabliczki na mapie i da się je kupić dotykiem. Brak celu = null.
    /// </summary>
    public static GardenMapStatus? NextGoal(UnityGardenSave save, GardenMapBuild build)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        build ??= GardenMapBuild.Today;
        GardenMapStatus? goal = null;
        (int group, int first, int second, int index) best = (int.MaxValue, 0, 0, 0);
        for (int i = 0; i < Entries.Length; i++)
        {
            var entry = Entries[i];
            var status = Status(save, entry, build);
            // Stragan wyprzedza nawet pary: bez niego nie ma sprzedaży (pierwsze odblokowanie).
            int pair = entry.id == StallId ? -1 : entry.kind == Pair ? 0 : 1;
            (int group, int first, int second, int index) key;
            if (status.state == GardenMapUnlockState.Buyable) key = (0, pair, entry.level, i);
            else if (status.state == GardenMapUnlockState.Locked && Offered(entry, build)) key = (1, entry.level, pair, i);
            else continue;
            if (key.CompareTo(best) < 0) { best = key; goal = status; }
        }
        return goal;
    }

    // ---------- tempo miejsc (z zegarem) ----------
    /// <summary>Czy zakup wpisu liczy się do tempa miejsc (przerwa 48 h i 3 miejsca w 7 dniach). Pary rabat i plac targowy — nie.</summary>
    public static bool Paced(string id) => id != StallId && Find(id)?.kind != Pair;

    // Chwile zakupów miejsc od najnowszej (pary rabat i plac targowy się nie liczą).
    static List<double> PlaceTimes(UnityGardenSave save)
    {
        var times = new List<double>();
        foreach (var purchase in save?.map?.bought ?? Array.Empty<GardenMapPurchase>())
            if (purchase != null && Paced(purchase.id) && GardenCultivationClock.ValidTimestamp(purchase.atMs)) times.Add(purchase.atMs);
        times.Sort((a, b) => b.CompareTo(a));
        return times;
    }

    /// <summary>Chwila ostatniego zakupu miejsca liczonego do tempa (bez par rabat i placu targowego). 0 = jeszcze żadnego.</summary>
    public static double LastPlaceAtMs(UnityGardenSave save)
    {
        var times = PlaceTimes(save);
        return times.Count == 0 ? 0 : times[0];
    }

    // Kolejne miejsce: PlaceGapHours po ostatnim i nie wcześniej, niż najstarsze z PlacesPerWeek ostatnich skończy 7 dni.
    static (double next, bool week) NextPlace(UnityGardenSave save)
    {
        var times = PlaceTimes(save);
        if (times.Count == 0) return (0, false);
        double next = times[0] + PlaceGapHours * 3600000d;
        bool week = false;
        if (times.Count >= PlacesPerWeek && times[PlacesPerWeek - 1] + WeekHours * 3600000d > next)
        {
            next = times[PlacesPerWeek - 1] + WeekHours * 3600000d;
            week = true;
        }
        return (Math.Min(GardenCultivationClock.MaxTimestampMs, next), week);
    }

    /// <summary>Od kiedy można kupić kolejne miejsce (0 = od razu).</summary>
    public static double NextPlaceAtMs(UnityGardenSave save) => NextPlace(save).next;

    /// <summary>Godziny do kolejnego miejsca (0 = można). Zegar cofnięty przed ostatni zakup nie wydłuża czekania ponad jeden okres.</summary>
    public static int PlaceWaitHours(UnityGardenSave save, double nowMs)
    {
        double next = NextPlaceAtMs(save);
        if (next <= 0 || !GardenCultivationClock.ValidTimestamp(nowMs) || nowMs >= next) return 0;
        double wait = Math.Min(next - nowMs, next - LastPlaceAtMs(save));
        return Math.Max(1, (int)Math.Ceiling(wait / 3600000d));
    }

    /// <summary>Stan wpisu z tempem miejsc: miejsce „do kupienia” czeka jako „Za N h”, dopóki nie minie przerwa po poprzednim miejscu.
    /// Pary rabat i plac targowy nie czekają (Paced).</summary>
    public static GardenMapStatus Status(UnityGardenSave save, GardenMapUnlock entry, GardenMapBuild build, double nowMs)
    {
        var status = Status(save, entry, build);
        if (status.state != GardenMapUnlockState.Buyable || !Paced(entry.id)) return status;
        int hours = PlaceWaitHours(save, nowMs);
        if (hours == 0) return status;
        string reason = NextPlace(save).week
            ? "w ostatnich 7 dniach ogród dostał już " + PlacesPerWeek + " nowe miejsca. Kolejne miejsce za ok. " + hours + " h."
            : "ogród urządza jeszcze poprzednie miejsce. Kolejne miejsce za ok. " + hours + " h.";
        return new GardenMapStatus(entry.id, GardenMapUnlockState.Locked, "Za " + hours + " h", entry.name + ": " + reason, false, 0);
    }

    public static GardenMapStatus Status(UnityGardenSave save, string id, GardenMapBuild build, double nowMs)
    {
        var entry = Find(id);
        return entry == null ? new GardenMapStatus(id, GardenMapUnlockState.Hidden, "", "Nie ma takiego miejsca.", false, 0) : Status(save, entry, build, nowMs);
    }

    public static GardenMapStatus[] Describe(UnityGardenSave save, GardenMapBuild build, double nowMs)
    {
        var list = new GardenMapStatus[Entries.Length];
        for (int i = 0; i < Entries.Length; i++) list[i] = Status(save, Entries[i], build, nowMs);
        return list;
    }

    /// <summary>Jeden cel Haliny z tempem miejsc: ta sama kolejność co NextGoal, ale czekające miejsce jest celem „Za N h”, nie zakupem.</summary>
    public static GardenMapStatus? NextGoal(UnityGardenSave save, GardenMapBuild build, double nowMs)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        build ??= GardenMapBuild.Today;
        GardenMapStatus? goal = null;
        (int group, int first, int second, int index) best = (int.MaxValue, 0, 0, 0);
        for (int i = 0; i < Entries.Length; i++)
        {
            var entry = Entries[i];
            var status = Status(save, entry, build, nowMs);
            // Stragan wyprzedza nawet pary: bez niego nie ma sprzedaży (pierwsze odblokowanie).
            int pair = entry.id == StallId ? -1 : entry.kind == Pair ? 0 : 1;
            (int group, int first, int second, int index) key;
            if (status.state == GardenMapUnlockState.Buyable) key = (0, pair, entry.level, i);
            else if (status.state == GardenMapUnlockState.Locked && Offered(entry, build)) key = (1, entry.level, pair, i);
            else continue;
            if (key.CompareTo(best) < 0) { best = key; goal = status; }
        }
        return goal;
    }

    // ---------- zakup ----------
    /// <summary>
    /// Kupuje wpis (bez par). Albo zmienia monety i dopisuje zakup, albo nie zmienia niczego.
    /// Pary rabat: GardenExpansion.Expand, bo potrzebują obiektów rabat w scenie.
    /// </summary>
    public static GardenMapPurchaseResult TryBuy(UnityGardenSave save, string id, GardenMapBuild build, double nowMs)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        var entry = Find(id);
        if (entry == null) return new GardenMapPurchaseResult(false, id, 0, "Nie ma takiego miejsca.");
        if (entry.kind == Pair) return new GardenMapPurchaseResult(false, id, 0, "Dwie rabatki przygotowuje rozbudowa ogrodu.");
        if (!GardenCultivationClock.ValidTimestamp(nowMs)) return new GardenMapPurchaseResult(false, id, 0, "Zegar gry jest niepoprawny. Spróbuj ponownie.");
        Ensure(save);
        var status = Status(save, entry, build);
        if (status.state == GardenMapUnlockState.Unlocked) return new GardenMapPurchaseResult(false, id, 0, entry.name + " jest już Twoje.");
        if (status.state != GardenMapUnlockState.Buyable) return new GardenMapPurchaseResult(false, id, 0, status.reason.Length > 0 ? status.reason : entry.name + ": jeszcze niedostępne.");
        if (!status.affordable) return new GardenMapPurchaseResult(false, id, 0, status.reason);
        var bought = new GardenMapPurchase[save.map.bought.Length + 1];
        Array.Copy(save.map.bought, bought, save.map.bought.Length);
        bought[^1] = new GardenMapPurchase { id = entry.id, atMs = nowMs, coins = entry.coins };
        save.coins -= entry.coins;
        save.map.bought = bought;
        return new GardenMapPurchaseResult(true, entry.id, entry.coins, "Odblokowano: " + entry.name + " za " + entry.coins + " " + Plural(entry.coins, "monetę", "monety", "monet") + ".");
    }

    // ---------- efekty ----------
    static int Chain(UnityGardenSave save, string prefix, int first, int last)
    {
        int reached = first - 1;
        for (int step = first; step <= last && IsBought(save, prefix + step.ToString(CultureInfo.InvariantCulture)); step++) reached = step;
        return reached;
    }

    // Dom startuje na poziomie 1 (bezpłatnym), szklarni na starcie nie ma, działka 1 jest od startu.
    public static int HouseLevel(UnityGardenSave save) => Chain(save, "dom-", 2, 4);
    public static int GreenhouseLevel(UnityGardenSave save) => Chain(save, "szklarnia-", 1, 3);
    public static int LandLevel(UnityGardenSave save) => Chain(save, "parcela-", 2, 4);
    // house.js stallSlots i greenhouse.js beds.
    public static int StallSlots(UnityGardenSave save) => new[] { 2, 4, 6, 10 }[HouseLevel(save) - 1];
    public static int GreenhouseBeds(UnityGardenSave save) => new[] { 0, 4, 6, 8 }[GreenhouseLevel(save)];

    // ---------- kontrakt danych dla planu W2 (Docs/Plan/odblokowania-w2.json) ----------
    public static string ExportJson()
    {
        var json = new StringBuilder();
        json.Append("{\n  \"format\": \"ogrodek-odblokowania\",\n  \"wersja\": ").Append(Version).Append(",\n");
        json.Append("  \"zrodlo\": \"Assets/Scripts/GardenMapUnlocks.cs\",\n");
        json.Append("  \"stany\": [\"Hidden\", \"Locked\", \"Soon\", \"Buyable\", \"Unlocked\"],\n");
        json.Append("  \"rodzaje\": [\"").Append(Pair).Append("\", \"").Append(Building).Append("\", \"").Append(Parcel).Append("\", \"").Append(Place).Append("\", \"").Append(Lot).Append("\"],\n");
        json.Append("  \"cel_haliny\": \"NextGoal: najpierw do kupienia (para, potem najniższy stopień, potem kolejność wpisów), inaczej najbliższa tabliczka od stopnia; Wkrótce nie jest celem\",\n");
        json.Append("  \"wpisy\": [\n");
        for (int i = 0; i < Entries.Length; i++)
        {
            var e = Entries[i];
            json.Append("    {\"id\": ").Append(Quote(e.id)).Append(", \"rodzaj\": ").Append(Quote(e.kind)).Append(", \"system\": ").Append(Quote(e.system))
                .Append(", \"nazwa\": ").Append(Quote(e.name)).Append(", \"stopien\": ").Append(e.level).Append(", \"monety\": ").Append(e.coins)
                .Append(", \"materialy\": {\"deski\": ").Append(e.plank).Append(", \"kamienie\": ").Append(e.stone).Append(", \"sznurki\": ").Append(e.rope).Append('}')
                .Append(", \"wymaga\": [").Append(string.Join(", ", Array.ConvertAll(e.Requires, Quote))).Append(']')
                .Append(", \"widac_od_stopnia\": ").Append(e.revealLevel).Append(", \"rozdzial\": ").Append(e.chapter)
                .Append(", \"rabaty_po_zakupie\": ").Append(e.beds).Append(", \"wydanie\": ").Append(Quote(e.release))
                .Append(", \"status_liczb\": ").Append(Quote(e.source)).Append(", \"w2\": ").Append(Quote(e.w2))
                .Append(", \"tabliczka\": {\"Locked\": ").Append(Quote(e.level > 0 ? LockedSign(e) : "Wkrótce")).Append(", \"Soon\": \"Wkrótce\", \"Buyable\": ").Append(Quote(BuyableSign(e))).Append("}}")
                .Append(i + 1 < Entries.Length ? ",\n" : "\n");
        }
        json.Append("  ]\n}\n");
        return json.ToString();
    }

    static string Quote(string text)
    {
        var quoted = new StringBuilder("\"");
        foreach (char c in text ?? "")
        {
            if (c == '"' || c == '\\') quoted.Append('\\').Append(c);
            else if (c < ' ') quoted.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            else quoted.Append(c);
        }
        return quoted.Append('"').ToString();
    }
}
