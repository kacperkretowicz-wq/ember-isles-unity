using System;
using System.Collections.Generic;

/// <summary>Jedna zmiana liczby względem planu (rosliny.csv / źródło JS). Opis: Docs/Plan/MODEL_EKONOMII.md.</summary>
public readonly struct GardenEconomyChange
{
    public readonly string species, field, reason;
    public readonly double plan, tuned;
    public GardenEconomyChange(string species,string field,double plan,double tuned,string reason){this.species=species;this.field=field;this.plan=plan;this.tuned=tuned;this.reason=reason;}
}

/// <summary>
/// T24 — model ekonomii i tempa dla poziomów 1–10 (Docs/Plan/MODEL_EKONOMII.md).
/// Kurs wymiany jak w Hay Day (GDC 2018, Supercell „Design in Depth”): czas produkcji → wartość w diamentach (D)
/// → monety i Mądrość przez dwa kursy. Dane źródłowe zostają bez zmian (GardenRulesSource.json, katalog sceny,
/// GardenProgressionSourceData = plan). Ta klasa jest jedyną warstwą strojenia: każda różnica względem planu
/// jest w Changes. Czysta logika bez UnityEngine, więc testy rdzenia liczą ją też poza Unity.
/// </summary>
public static class GardenEconomyModel
{
    public const int Version = 1;

    // ---------- 1. Wartość czasu ----------
    // Kotwica z wykładu (relacja 4Gamer): pszenica 2 min = 1 D, własne 60 min ciastka = 6 D.
    // Potęga 0,5 przechodzi przez (2 min, 1 D) i daje 5,5 D za 60 min. Ceny 20 gatunków 1.0 z planu
    // układają się na tej samej krzywej (brutto ≈ 3,3 monety za 1 D).
    public const double AnchorMinutes = 2, TimeExponent = .5;
    public static double TimeValue(double minutes) =>
        minutes > 0 && !double.IsNaN(minutes) && !double.IsInfinity(minutes) ? Math.Pow(minutes / AnchorMinutes, TimeExponent) : 0;
    // Bylina po zbiorze zostaje na rabacie i odrasta od 45% (GardenActionCommit), więc kolejny plon trwa 55% czasu.
    public const double PerennialRegrowShare = .55;
    public static double CycleMinutes(PlantRule rule) =>
        rule == null ? 0 : rule.family == "perennial" ? rule.growMinutes * PerennialRegrowShare : rule.growMinutes;
    public static double CycleValue(PlantRule rule) => TimeValue(CycleMinutes(rule));

    // ---------- 2. Dwa kursy wymiany ----------
    // Monety: przychód brutto ze średniego plonu zwykłej jakości (dopasowanie do planu, nie strojone).
    public const double CoinsPerD = 3.3;
    // Mądrość: jedyne pokrętło tempa poziomów. Zbiór daje Mądrość = D × kurs (zaokrąglone, min. 1).
    public const double WisdomPerD = .35;
    // Nasiono kosztuje połowę średniego plonu (Hay Day: zasiew zużywa jeden z dwóch zebranych kłosów).
    public const double SeedShare = .5;
    // Prośba Haliny płaci 1,6 × wartość plonów (źródło: GardenNeighborOrders) — ten sam mnożnik dla Mądrości.
    public const double OrderBonus = 1.6;

    // ---------- 3. Mądrość za czynności ----------
    // Bez punktów za samo dotknięcie: posadzenie, podlanie, odsączenie i studnia nie tworzą wartości.
    // Źródło JS dawało +2/+2/+2/+7 — pętla „podlej → przelej → odsącz” biła uprawę (klikacz: poziom 56 w 3 dni).
    public const int PlantWisdom = 0, WaterWisdom = 0, DrainWisdom = 0, WellWisdom = 0;
    public static int HarvestWisdom(PlantRule rule) =>
        rule == null ? 0 : Math.Max(1, (int)Math.Floor(CycleValue(rule) * WisdomPerD + .5));
    public static int OrderWisdom(PlantRule rule, int count)
    {
        if (rule == null || count <= 0) return 0;
        double perUnit = CycleValue(rule) / Math.Max(1, (rule.yieldMin + rule.yieldMax) / 2.0);
        return Math.Max(1, (int)Math.Floor(perUnit * count * OrderBonus * WisdomPerD + .5));
    }

    // Wartość modelu dla gatunku (do tabel, testów i porównania z planem).
    public static double ModelGross(PlantRule rule) => rule == null ? 0 : CycleValue(rule) * CoinsPerD;
    public static double PlanGross(PlantRule rule) => rule == null ? 0 : (rule.yieldMin + rule.yieldMax) / 2.0 * rule.productPrice;

    // ---------- 4. Rozbudowa: para rabat od stopnia Mądrości ----------
    // Ceny par bez zmian (biblia r.3.3: 40, 80, …, 360). Nowy jest próg stopnia: wzór Hay Day („limit pól rośnie
    // z poziomem”) i arch §8: pierwsza para w dniu 1 po sprzedaży, kolejna w dniu 3, tydzień 1 = 1–2 pary.
    // Indeks = numer pary (0 → rabaty 7–8, 8 → rabaty 23–24). Pary 6–9 leżą poza zakresem 1–10 (wstępne).
    static readonly int[] PairLevels = { 1, 4, 10, 13, 15, 17, 19, 21, 23 };
    public static int PlotPairLevel(int currentCount)
    {
        int pair = Math.Max(0, (currentCount - 6) / 2);
        return pair < PairLevels.Length ? PairLevels[pair] : int.MaxValue;
    }
    public static int[] PlotPairLevels => (int[])PairLevels.Clone();

    // ---------- 5. Odblokowania gatunków ----------
    // Reguła źródła zostaje: „zbiory ALBO stopień” (biblia r.3.2). Progi zbiorów z planu × UnlockHarvestFactor —
    // kolejność odkryć z planu bez zmian. Przy 6–10 rabatach plan odsłaniał 28 gatunków w 1,5–3 h gry.
    public const int UnlockHarvestFactor = 4, MaxUnlockHarvests = 899;

    // ---------- 5a. Tempo odkryć: druga droga „ALBO stopień” dla wczesnych gatunków (T24, Kacper 16.10 23:40 pkt 5–6) ----------
    // Progi zbiorów zostają (plan × 4). Czterem wczesnym gatunkom dochodzi stopień 3 — reguła „zbiory ALBO stopień” bez zmian (biblia r.3.2).
    // Gracz sadzący długie uprawy ma mało zbiorów (rozrzutny: 33–45 w pierwszych 3 h zamiast ~95) i bez tej drogi po 95. minucie gry
    // nie miał nic do odkrycia (5–6 chwil z nowością). Po stopniu 3 czeka na niego kolejka, a GardenProgressionRules.PaceDiscoveries
    // wydaje z niej jeden gatunek co 10 min. Przegląd 288 przebiegów (4 wersje gry × 6 graczy × 6 seedów × start 120/12 monet):
    // każdy ma ≥ 9 chwil z nowością w pierwszych 3 h, żadna chwila nie ma 3+ gatunków (Docs/Tests/SYMULACJA_ODKRYCIA.md).
    static readonly (string id, int level, string reason)[] DiscoveryLevels =
    {
        ("lettuce", 3, "tempo odkryć: albo 32 zbiory, albo stopień 3 (gracz z długimi uprawami ma kolejkę po stopniu 3)"),
        ("marigold", 3, "tempo odkryć: albo 40 zbiorów, albo stopień 3"),
        ("daffodil", 3, "tempo odkryć: albo 52 zbiory, albo stopień 3"),
        ("chamomile", 3, "tempo odkryć: albo 60 zbiorów, albo stopień 3"),
    };
    static int? DiscoveryLevel(string id){foreach(var row in DiscoveryLevels)if(row.id==id)return row.level;return null;}
    static string DiscoveryReason(string id){foreach(var row in DiscoveryLevels)if(row.id==id)return row.reason;return null;}
    public static string[] DiscoveryLevelSpecies{get{var ids=new string[DiscoveryLevels.Length];for(int i=0;i<ids.Length;i++)ids[i]=DiscoveryLevels[i].id;return ids;}}

    // ---------- 6. Tabela gatunków: plan → T24 ----------
    // Tylko pola, które zmieniamy. Brak wpisu = liczba z planu. Poza zakresem 1–10 zmieniamy wyłącznie progi zbiorów.
    sealed class Tuning
    {
        public string id, reason;
        public float? grow; public int? seed, price, yieldMin, yieldMax, level;
    }
    // Zasada: gatunek przeszacowany o > 25% względem kursu (plon brutto vs D × CoinsPerD) dostaje plon z kursu;
    // jego nasiono (roślina jednoroczna) = ½ nowego plonu. Nasiono byliny płaci się raz, więc zostaje z planu.
    // Niedoszacowanych (marchew −30%, stokrotka celowo darmowa) nie ruszamy — nie przyspieszają tempa.
    static readonly Tuning[] Table =
    {
        // Rośliny ze startu i pierwszych odkryć (poziomy 1–4).
        new Tuning { id = "chives", yieldMin = 2, yieldMax = 3, reason = "bylina: plon z kursu dla odrostu 9,9 min (plan +84%, 82 monety/h z rabaty)" },
        new Tuning { id = "cucumber", yieldMin = 2, yieldMax = 4, seed = 6, reason = "plon z kursu (plan +54%)" },
        new Tuning { id = "basil", yieldMin = 2, yieldMax = 3, seed = 6, reason = "plon z kursu (plan +47%)" },
        new Tuning { id = "mint", yieldMin = 2, yieldMax = 3, reason = "bylina: plon z kursu dla odrostu 33 min (plan +68%)" },
        new Tuning { id = "dill", yieldMin = 2, yieldMax = 4, seed = 9, reason = "plon z kursu (plan +28%)" },
        // Poziomy 5–10 (prezenty awansów i bardziej wymagające rośliny).
        new Tuning { id = "dahlia", yieldMin = 2, yieldMax = 3, seed = 15, reason = "plon z kursu (plan +34%)" },
        new Tuning { id = "bellflower", yieldMin = 2, yieldMax = 3, reason = "bylina: plon z kursu dla odrostu 72 min (plan +105%)" },
        new Tuning { id = "wild_rose", yieldMin = 1, yieldMax = 2, reason = "bylina: plon z kursu dla odrostu 99 min (plan +141%)" },
        new Tuning { id = "carnation", yieldMin = 2, yieldMax = 3, seed = 17, reason = "plon z kursu (plan +70%)" },
        new Tuning { id = "sage", yieldMin = 2, yieldMax = 4, reason = "bylina: plon z kursu dla odrostu 176 min (plan +42%)" },
        new Tuning { id = "peony", yieldMin = 2, yieldMax = 3, reason = "bylina: plon z kursu dla odrostu 187 min (plan +41%)" },
        new Tuning { id = "lavender", yieldMin = 2, yieldMax = 4, reason = "bylina: plon z kursu dla odrostu 264 min (plan +27%)" },
        // Nasiono droższe niż ¾ plonu — gatunek prawie bez zysku (martwa opcja). Róża (73%) i cynia (75%) zostają z planu.
        new Tuning { id = "hydrangea", seed = 22, reason = "nasiono = ½ plonu (plan 40 przy plonie 45: brak zysku)" },
        new Tuning { id = "iris", seed = 18, reason = "nasiono = ½ plonu (plan 30 przy plonie 36)" },
    };

    static readonly Dictionary<string, Tuning> ById = BuildIndex();
    static Dictionary<string, Tuning> BuildIndex()
    {
        var index = new Dictionary<string, Tuning>(StringComparer.Ordinal);
        foreach (var row in Table) index[row.id] = row;
        return index;
    }

    sealed class Cached { public PlantRule source, tuned; }
    static readonly Dictionary<string, Cached> Rules = new Dictionary<string, Cached>(StringComparer.Ordinal);
    static readonly object Gate = new object();

    /// <summary>Reguła gatunku po strojeniu T24. Nie zmienia obiektu źródłowego (katalog sceny jest assetem).</summary>
    public static PlantRule Apply(PlantRule source)
    {
        if (source == null || string.IsNullOrEmpty(source.id) || !ById.TryGetValue(source.id, out var row)) return source;
        lock (Gate)
        {
            if (Rules.TryGetValue(source.id, out var cached) && ReferenceEquals(cached.source, source) && Same(cached.tuned, source, row)) return cached.tuned;
            var tuned = Clone(source);
            if (row.grow.HasValue) tuned.growMinutes = row.grow.Value;
            if (row.seed.HasValue) tuned.seedPrice = row.seed.Value;
            if (row.price.HasValue) tuned.productPrice = row.price.Value;
            if (row.yieldMin.HasValue) tuned.yieldMin = row.yieldMin.Value;
            if (row.yieldMax.HasValue) tuned.yieldMax = row.yieldMax.Value;
            Rules[source.id] = new Cached { source = source, tuned = tuned };
            return tuned;
        }
    }

    // Źródło mogło zostać zmienione w miejscu (edytor, test) — wtedy liczymy klon od nowa.
    static bool Same(PlantRule tuned, PlantRule source, Tuning row) =>
        tuned.id == source.id && tuned.name == source.name && tuned.moistureMin == source.moistureMin && tuned.moistureMax == source.moistureMax
        && tuned.dryRate == source.dryRate && tuned.tolerance == source.tolerance && tuned.rarity == source.rarity
        && (row.grow.HasValue || tuned.growMinutes == source.growMinutes) && (row.seed.HasValue || tuned.seedPrice == source.seedPrice)
        && (row.price.HasValue || tuned.productPrice == source.productPrice) && (row.yieldMin.HasValue || tuned.yieldMin == source.yieldMin)
        && (row.yieldMax.HasValue || tuned.yieldMax == source.yieldMax);

    static PlantRule Clone(PlantRule s) => new PlantRule
    {
        id = s.id, name = s.name, product = s.product, sun = s.sun, family = s.family, rarity = s.rarity, group = s.group,
        growMinutes = s.growMinutes, dryRate = s.dryRate, moistureMin = s.moistureMin, moistureMax = s.moistureMax, tolerance = s.tolerance,
        seedPrice = s.seedPrice, productPrice = s.productPrice, yieldMin = s.yieldMin, yieldMax = s.yieldMax,
        unlockHarvests = s.unlockHarvests, reqLevel = s.reqLevel, dewPrice = s.dewPrice, needsGreenhouse = s.needsGreenhouse, storyOnly = s.storyOnly
    };

    /// <summary>Warunek odkrycia po strojeniu: próg zbiorów × UnlockHarvestFactor, stopień z tabeli albo z planu.</summary>
    public static GardenSpeciesUnlock Unlock(GardenSpeciesUnlock source)
    {
        if (source == null || !source.supportedGround || source.storyOnly) return source;
        ById.TryGetValue(source.id, out var row);
        // GardenProgressionRules.Eligible traktuje próg ≥ 900 jako „nigdy” (znacznik gatunków fabularnych).
        int harvests = (int)Math.Min(MaxUnlockHarvests, (long)source.harvests * UnlockHarvestFactor);
        int level = DiscoveryLevel(source.id) ?? row?.level ?? source.level;
        if (harvests == source.harvests && level == source.level) return source;
        return new GardenSpeciesUnlock(source.id, source.name, source.group, harvests, level, source.greenhouse, source.dewPrice, source.storyOnly, source.supportedGround);
    }

    /// <summary>Wszystkie różnice względem planu (do dokumentu i testów kontraktu).</summary>
    public static GardenEconomyChange[] Changes(Func<string, PlantRule> sourceRule, IEnumerable<GardenSpeciesUnlock> sourceUnlocks)
    {
        var list = new List<GardenEconomyChange>();
        foreach (var row in Table)
        {
            var s = sourceRule?.Invoke(row.id);
            if (s == null) continue;
            if (row.grow.HasValue && row.grow.Value != s.growMinutes) list.Add(new GardenEconomyChange(row.id, "growMinutes", s.growMinutes, row.grow.Value, row.reason));
            if (row.seed.HasValue && row.seed.Value != s.seedPrice) list.Add(new GardenEconomyChange(row.id, "seedPrice", s.seedPrice, row.seed.Value, row.reason));
            if (row.price.HasValue && row.price.Value != s.productPrice) list.Add(new GardenEconomyChange(row.id, "productPrice", s.productPrice, row.price.Value, row.reason));
            if (row.yieldMin.HasValue && row.yieldMin.Value != s.yieldMin) list.Add(new GardenEconomyChange(row.id, "yieldMin", s.yieldMin, row.yieldMin.Value, row.reason));
            if (row.yieldMax.HasValue && row.yieldMax.Value != s.yieldMax) list.Add(new GardenEconomyChange(row.id, "yieldMax", s.yieldMax, row.yieldMax.Value, row.reason));
        }
        foreach (var source in sourceUnlocks ?? Array.Empty<GardenSpeciesUnlock>())
        {
            var tuned = Unlock(source);
            if (tuned.harvests != source.harvests) list.Add(new GardenEconomyChange(source.id, "unlockHarvests", source.harvests, tuned.harvests, "próg zbiorów × " + UnlockHarvestFactor));
            if (tuned.level != source.level) list.Add(new GardenEconomyChange(source.id, "reqLevel", source.level, tuned.level, DiscoveryReason(source.id) ?? (ById.TryGetValue(source.id, out var row) ? row.reason : "")));
        }
        return list.ToArray();
    }
}
