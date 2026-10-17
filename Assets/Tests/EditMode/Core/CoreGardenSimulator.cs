using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Ogrodek.Tests.Core
{
    // Fabuła z Assets/Data/GardenStorySource.json — te same rozdziały, które czyta GardenStoryBook.
    [Serializable] public sealed class StoryBookDto { public StoryChapterDto[] chapters; }
    [Serializable] public sealed class StoryChapterDto { public string id, title; public StoryTaskDto[] tasks; public StoryRewardDto reward; }
    [Serializable] public sealed class StoryTaskDto { public string kind, text; public int count; public bool stateCheck; }
    [Serializable] public sealed class StoryRewardDto { public int coins, wisdom, dew; public string text; }

    public enum SimStrategy { Greedy, Saver, Spender, Clicker }

    // Model = zasady gry po T24 (GardenEconomyModel). Legacy = zasady sprzed T24 (PR #43): surowe reguły źródła,
    // Mądrość +2 za posadzenie/podlanie/odsączenie, +7 studnia, +15 prośba, progi odkryć z planu, rabaty bez progu stopnia.
    public enum SimEconomy { Model, Legacy }

    // Basket = gra dziś (koszyk po cenie katalogu). Customers = „co jeśli” z planu i źródła JS (stall.js):
    // sprzedaż tylko klientkom straganu — 2 miejsca, nowa klientka co 22 min, cena × 1,5–1,8, cierpliwość 8 h,
    // sława 30/100 → 3/4 miejsca. Tego nie ma w grze; wariant mierzy lukę monet (MODEL_EKONOMII.md §7).
    // Stall = gra po strojeniu straganu (GardenStallDemand: kupcy przy straganie, partia do N sztuk, kolejny kupiec co M min).
    // Basket zostaje jako „przed”: dawny przycisk „Sprzedaj” skupujący cały koszyk (baza #48 i #53).
    public enum SimSales { Basket, Customers, Stall }

    // Nowość w rozumieniu arch §8 „Tempo”: gatunek, awans albo nowa oferta rozbudowy.
    public sealed class SimNovelty
    {
        public readonly int ActiveMinute; public readonly string Clock, Kind, Id;
        public SimNovelty(int minute, string clock, string kind, string id) { ActiveMinute = minute; Clock = clock; Kind = kind; Id = id; }
    }

    public sealed class SimSession
    {
        public readonly double StartHour, Minutes;
        public SimSession(double startHour, double minutes) { StartHour = startHour; Minutes = minutes; }
    }

    // Zakup z katalogu mapy (GardenMapUnlocks.TryBuy) albo pierwsza zmiana stanu wpisu (tabliczka, do kupienia).
    public sealed class SimMapEvent
    {
        public readonly int ActiveMinute, Day, Level, Coins; public readonly string Clock, Id, What;
        public SimMapEvent(int minute, string clock, int day, string id, string what, int level, int coins) { ActiveMinute = minute; Clock = clock; Day = day; Id = id; What = what; Level = level; Coins = coins; }
    }

    // Zakup ozdoby w „Urządź” (GardenDecor.BuyAndPlace): kiedy, co, za ile i na jakim stopniu.
    public sealed class SimDecorEvent
    {
        public readonly int ActiveMinute, Day, Level, Price, CoinsAfter; public readonly string Clock, Type;
        public SimDecorEvent(int minute, string clock, int day, string type, int price, int level, int coinsAfter) { ActiveMinute = minute; Clock = clock; Day = day; Type = type; Price = price; Level = level; CoinsAfter = coinsAfter; }
    }

    public sealed class SimRow
    {
        public string Variant, Clock;
        public int Hour, Day, ActiveMinutes, Coins, Points, Level, Unlocked, Beds, EmptyBeds, Planted, Ripe, Basket, Seeds, Harvests, SoldCoins, Orders, Chapter, Novelties;
        public long OrderCoins, StoryCoins, LevelCoins, RabbitCoins, SeedCoins, PairCoins;
        public int CustomersServed, CustomersDismissed, CustomersLeft;
        public string NewUnlocks = "";
        // Odblokowania mapy: wydane monety, liczba kupionych wpisów, cele w zasięgu i monety ponad nimi („bez celu”).
        public long UnlockCoins;
        public int MapBought, Targets, IdleCoins, HalinaOrdersAvailable;
        // „Urządź” (GardenDecor): wydane na ozdoby, ozdoby w ogrodzie, cele z szuflady w zasięgu i monety ponad cele mapy + szuflady.
        public long DecorCoins;
        public int DecorPlaced, DecorTargets, IdleWithDecor;
        // Tabliczki na mapie: zablokowane (od stopnia), zapowiedzi „Wkrótce”, do kupienia; bieżący cel Haliny (NextGoal).
        public int SignsLocked, SignsSoon, SignsBuyable;
        public string Goal = "";
    }

    /// <summary>
    /// Czysty symulator pierwszych dni (bez sceny i UI). Każda czynność to ta sama ścieżka co w NativeGarden,
    /// wywołana na prawdziwych regułach gry: GardenActionCommit, GardenCultivationClock, GardenProgressionRules,
    /// GardenStall, GardenTutorial, GardenCropInventory. Odwzorowane miejsca NativeGarden są opisane przy metodach.
    /// Pogoda: stała „bez deszczu” (18°C, 45% chmur) — tak jak gra bez przełącznika deszczu.
    /// </summary>
    public sealed class GardenSim
    {
        public const double Start = Saves.Now; // 16.10.2026, 08:00 w Warszawie
        static readonly string[] SourceFlowerOrder = { "daisy", "pansy", "sunflower", "tulip", "lavender", "rose" };
        static StoryBookDto book;

        public readonly string Name;
        public readonly SimStrategy Strategy;
        public readonly SimEconomy Economy;
        public readonly SimSales Sales;
        // Profil wersji gry dla katalogu mapy (GardenMapBuild: Today, Plan10, PlanW2, Full) i odpoczynek Haliny w minutach.
        public readonly string BuildName;
        public readonly double HalinaRest;
        // Strojenie straganu: liczby kupców (GardenStallTuning; null = GardenStallTuning.Default), tempo miejsc z zegarem
        // (GardenMapUnlocks.PlaceGapHours) i monety na starcie (120 = plan; 12 = start uszczuplony z PR #55).
        public readonly object StallTuning;
        public readonly bool PacePlaces;
        public const string StallId = "stragan";
        // Stragan od startu (świat „przed”): nie liczy się do kupionych miejsc w tabelach.
        public readonly bool StallPreowned;
        public readonly int StartCoins;
        // Tempo odkryć (T24, Kacper 16.10 23:40 pkt 5–6): true = gra (GardenProgressionRules.Advance z zegarem + drogi „ALBO stopień 3”).
        // false = świat „przed” (#58): wszystkie gotowe gatunki naraz i bez nowych dróg przez stopień — do porównania przed/po.
        public readonly bool PaceDiscoveries;
        // „Urządź” (Kacper 16.10 23:40 pkt 8): true = gracz kupuje ozdoby z monet ponad bieżący cel Haliny (BuyDecor).
        // false = gracz nie urządza (przebiegi #48–#58 i T24 bez zmian). Szuflada i jej cele istnieją w obu (DecorTargets).
        public readonly bool Decorate;
        public long DecorCoins;
        public int DecorBought, DecorOpenedMinute = -1;
        public readonly List<SimDecorEvent> DecorEvents = new List<SimDecorEvent>();
        public int StallLots, StallPieces, MaxBasket, LowCoinMinutes;
        readonly object mapBuild;
        readonly SimSession[] sessions;
        readonly int days;
        public readonly object Save;
        readonly Delegate rules;
        bool Legacy => Economy == SimEconomy.Legacy;
        static readonly Func<double, double> LocalHour = ms => ((ms / 3600000d) + 2) % 24;
        double now;
        public int ActiveMinutes { get; private set; }
        public readonly List<SimRow> Rows = new List<SimRow>();
        public readonly List<string> Events = new List<string>();
        public readonly List<string> Problems = new List<string>();
        public readonly List<string> Notes = new List<string>();
        public long CoinsIn, CoinsOut, SoldCoins;
        public int SoftlockMinutes, IdleMinutes, FulfilledOrders, StoryClaims, Expansions, TapCount;
        public readonly List<SimNovelty> Novelties = new List<SimNovelty>();
        // Liczba zbiorów po każdej minucie gry (indeks = minuta gry − 1) — do strojenia progów odkryć (T24).
        public readonly List<int> HarvestLog = new List<int>();
        // Rozbicie przepływu monet (do raportu „skąd monety”) i zasiewy według gatunku.
        public long SeedCoins, PairCoins, OrderCoins, StoryCoins, LevelCoins, RabbitCoins, TutorialCoins;
        public readonly SortedDictionary<string, int> PlantedBySpecies = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public int TutorialDoneMinute = -1;
        int offeredPairs;
        int lastLevel = 1, lastHarvests;
        string[] lastUnlocked = new string[0];
        readonly HashSet<string> seenUnlocks = new HashSet<string>();
        readonly Dictionary<string, string> firsts = new Dictionary<string, string>();
        double wellReadyAt, lastRabbitWindow = -1;

        public static StoryBookDto Book
        {
            get
            {
                if (book != null) return book;
                string json = File.ReadAllText(G.ProjectFile("Assets/Data/GardenStorySource.json"));
#if UNITY_5_3_OR_NEWER
                book = UnityEngine.JsonUtility.FromJson<StoryBookDto>(json);
#else
                book = System.Text.Json.JsonSerializer.Deserialize<StoryBookDto>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
#endif
                return book;
            }
        }

        public GardenSim(string name, SimStrategy strategy, SimSession[] sessions, int days = 3, string[] startUnlocked = null, SimEconomy economy = SimEconomy.Model, SimSales sales = SimSales.Basket,
            string build = "Today", double halinaRest = -1, object stallTuning = null, bool pacePlaces = false, int startCoins = 120, uint seed = 0, bool paceDiscoveries = true,
            bool decorate = false)
        {
            Name = name; Strategy = strategy; this.sessions = sessions; this.days = days; Economy = economy; Sales = sales; PaceDiscoveries = paceDiscoveries; Decorate = decorate;
            StallTuning = stallTuning ?? G.StaticField("GardenStallTuning", "Default"); PacePlaces = pacePlaces; StartCoins = startCoins;
            BuildName = build; mapBuild = G.StaticField("GardenMapBuild", build);
            // Legacy = gra sprzed T24: Halina bez odpoczynku (orders.js). Model = gra dziś: GardenNeighborOrderRules.RestMinutes.
            HalinaRest = halinaRest >= 0 ? halinaRest : economy == SimEconomy.Legacy ? 0 : (double)G.StaticField("GardenNeighborOrderRules", "RestMinutes");
            rules = economy == SimEconomy.Legacy ? Rules.SourceLookup() : Rules.Lookup();
            now = Start;
            Save = Saves.EmptyStart(6, Start); // decyzja 15.10 11:12 i Kacper 15.10 23:14: 6 pustych + stokrotka
            G.Set(Save, "coins", startCoins);
            // Inny seed = inne plony, jakości i prośby Haliny (0 = seed zapisu 31051987, jak #48 i #53).
            if (seed != 0) G.Set(Save, "seed", seed);
            // Świat „przed” (#48, #53): stragan działał od startu. Po zmianie (Kacper 16.10 22:39) plac targowy jest wczesnym
            // odblokowaniem z mapy — gracz kupuje go sam (BuyMapUnlocks). Wpis bez monet i bez zdarzenia, poza licznikiem miejsc.
            if (sales != SimSales.Stall)
            {
                G.Call("GardenMapUnlocks", "Ensure", Save);
                var stall = G.New("GardenMapPurchase");
                G.Set(stall, "id", StallId); G.Set(stall, "atMs", Start); G.Set(stall, "coins", 0);
                G.Set(G.Get(Save, "map"), "bought", G.Arr("GardenMapPurchase", new[] { stall }));
                StallPreowned = true;
            }
            // GardenBouquets.Ensure inicjalizuje pusty koszyk w ogrodzie. Jawny stan
            // zapobiega też różnicy null/pusty obiekt po klonowaniu przez JsonUtility.
            G.Set(Save, "bouquets", G.New("GardenBouquetState"));
            if (startUnlocked != null) G.Set(Save, "unlockedSpecies", startUnlocked);
            EnsureStock();
            NewOrderIfMissing();
            lastUnlocked = Unlocked();
            foreach (var id in lastUnlocked) seenUnlocks.Add(id);
        }

        // ---------- odwzorowanie NativeGarden ----------

        // Reguła gatunku tak, jak widzi ją gra w danym trybie (NativeGarden.RuleForSpecies).
        object Rule(string id) => Legacy ? Rules.SourceRule(id) : Rules.Rule(id);
        int Int(string id, string field) => G.Get<int>(Rule(id), field);
        float Float(string id, string field) => G.Get<float>(Rule(id), field);
        string Text(string id, string field) => G.Get<string>(Rule(id), field);
        static int ModelPoints(string field) => (int)G.StaticField("GardenEconomyModel", field);
        int PlantPoints => Legacy ? 2 : ModelPoints("PlantWisdom");
        int WaterPoints => Legacy ? 2 : ModelPoints("WaterWisdom");
        int DrainPoints => Legacy ? 2 : ModelPoints("DrainWisdom");
        int WellPoints => Legacy ? 7 : ModelPoints("WellWisdom");
        int HarvestPoints(string species) => Legacy ? (int)G.Call("GardenProgressionRules", "HarvestPoints", Text(species, "rarity")) : (int)G.Call("GardenEconomyModel", "HarvestWisdom", Rule(species));
        int OrderPoints(string species, int count) => Legacy ? 15 : (int)G.Call("GardenEconomyModel", "OrderWisdom", Rule(species), count);
        // GardenExpansion.RequiredLevelFor: w Legacy rozbudowa nie miała progu stopnia.
        int PairLevel(int count) => Legacy ? 1 : (int)G.Call("GardenEconomyModel", "PlotPairLevel", count);
        void Novelty(string kind, string id) => Novelties.Add(new SimNovelty(ActiveMinutes, Clock(now), kind, id));

        object Plant(int bed) => Saves.PlantAt(Save, bed);
        object[] PlantsNow => Saves.Plants(Save);
        string[] Unlocked() => ((string[])G.Get(Save, "unlockedSpecies")).ToArray();
        int Coins { get => Saves.Coins(Save); set => G.Set(Save, "coins", value); }
        int Level => Saves.Level(Save);
        string Clock(double at) { var t = DateTimeOffset.FromUnixTimeMilliseconds((long)at).ToOffset(TimeSpan.FromHours(2)); return "D" + (1 + (int)((at - Start) / 86400000d)) + " " + t.ToString("HH:mm", CultureInfo.InvariantCulture); }
        void Event(string text) => Events.Add(Clock(now) + " (" + ActiveMinutes + " min gry) " + text);
        void First(string key, string text) { if (firsts.ContainsKey(key)) return; firsts[key] = Clock(now) + " / " + ActiveMinutes + " min gry"; Event(text); }
        public string FirstAt(string key) => firsts.TryGetValue(key, out var value) ? value : "—";

        // NativeGarden.EnsureStock (NativeGarden.cs:427-433)
        void EnsureStock()
        {
            if (G.Get(Save, "unlockedSpecies") == null) G.Set(Save, "unlockedSpecies", new[] { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" });
            G.Set(Save, "schema", (int)G.StaticField("GardenCultivationClock", "SaveSchema"));
            G.Call("GardenCropInventory", "Ensure", Save);
            G.Call("GardenHarvestState", "Ensure", Save, now);
            G.Call("GardenProgressionRules", "Ensure", Save);
            G.Call("GardenMapUnlocks", "Ensure", Save);
        }

        // NativeGarden.CheckProgression (NativeGarden.cs:65-71)
        void CheckProgression()
        {
            EnsureStock();
            int before = Coins;
            if (Legacy) LegacyUnlocks();
            // Gra woła Advance z zegarem (tempo odkryć T24: najwyżej 2 gatunki naraz). Legacy = gra sprzed T24: bez tempa odkryć
            // i bez nowych dróg „ALBO stopień” (GardenEconomyModel.DiscoveryLevels) — odkrycia robi tylko LegacyUnlocks.
            var legacyUnlocked = Legacy ? G.Get(Save, "unlockedSpecies") : null;
            var change = Legacy || !PaceDiscoveries ? G.Call("GardenProgressionRules", "Advance", Save) : G.Call("GardenProgressionRules", "Advance", Save, now);
            if (Legacy) G.Set(Save, "unlockedSpecies", legacyUnlocked);
            else if (!PaceDiscoveries) WithoutDiscoveryLevels(change);
            int bonus = Coins - before;
            if (bonus < 0) Problems.Add(Clock(now) + ": awans zabrał monety");
            CoinsIn += bonus; LevelCoins += bonus;
            if (G.Get<bool>(change, "LeveledUp"))
            {
                int level = G.Get<int>(change, "level");
                var gifts = (string[])G.Get(change, "giftSpecies");
                for (int reached = G.Get<int>(change, "fromLevel") + 1; reached <= level; reached++) Novelty("poziom", reached.ToString(CultureInfo.InvariantCulture));
                First("level" + level, "awans na poziom " + level + " (+" + bonus + " monet" + (gifts.Length > 0 ? ", prezent: " + string.Join(", ", gifts) : "") + ")");
            }
            if (!Legacy) foreach (string id in (string[])G.Get(change, "species")) if (seenUnlocks.Add(id)) { Novelty("gatunek", id); First("unlock:" + id, "odkryto: " + id); }
            NoteOffer();
        }

        // Świat „przed” (#58): gatunki z GardenEconomyModel.DiscoveryLevels odkrywały się tylko progiem zbiorów (bez stopnia 3).
        void WithoutDiscoveryLevels(object change)
        {
            int harvests = G.Get<int>(Save, "harvests");
            var early = ((string[])G.StaticField("GardenEconomyModel", "DiscoveryLevelSpecies"))
                .Where(id => harvests < G.Get<int>(G.Call("GardenProgressionRules", "EffectiveSpecies", id), "harvests")).ToArray();
            if (early.Length == 0) return;
            G.Set(Save, "unlockedSpecies", Unlocked().Where(id => !early.Contains(id)).ToArray());
            G.Set(change, "species", ((string[])G.Get(change, "species")).Where(id => !early.Contains(id)).ToArray());
        }

        // Przed T24 GardenProgressionRules.Advance odkrywał według surowych progów planu. Tryb Legacy dokłada
        // te gatunki przed Advance w tej samej kolejności, więc wynik jest taki jak w PR #43.
        void LegacyUnlocks()
        {
            G.Call("GardenProgressionRules", "Ensure", Save);
            int harvests = G.Get<int>(Save, "harvests"), level = Saves.Level(Save);
            var unlocked = Unlocked().ToList();
            foreach (var rule in G.Items(G.StaticField("GardenProgressionSourceData", "Species")))
            {
                string id = G.Get<string>(rule, "id");
                if (!G.Get<bool>(rule, "supportedGround") || unlocked.Contains(id) || !(bool)G.Call("GardenProgressionRules", "Eligible", rule, harvests, level)) continue;
                unlocked.Add(id);
                if (seenUnlocks.Add(id)) { Novelty("gatunek", id); First("unlock:" + id, "odkryto: " + id); }
            }
            G.Set(Save, "unlockedSpecies", unlocked.ToArray());
        }

        // Oferta kolejnej pary rabat: pierwsza chwila, gdy para jest dozwolona (stopień) i osiągalna (monety).
        void NoteOffer()
        {
            if (TutorialDoneMinute < 0) return; // arch §8: oferta pary dopiero po pierwszej sprzedaży
            int count = PlantsNow.Length;
            int pair = (count - 6) / 2;
            if (pair < offeredPairs || count + 2 > 24) return;
            if (Level < PairLevel(count) || Coins < ExpansionPrice(count)) return;
            offeredPairs = pair + 1;
            Novelty("para", (count + 2).ToString(CultureInfo.InvariantCulture));
        }

        // NativeGarden.AddCarePoints (NativeGarden.cs:64)
        void AddCarePoints(int points)
        {
            G.Call("GardenProgressionRules", "Ensure", Save);
            G.Set(Save, "carePoints", (int)Math.Min(int.MaxValue, (long)G.Get<int>(Save, "carePoints") + Math.Max(0, points)));
            CheckProgression();
        }

        // NativeGarden.SettleCultivation (NativeGarden.cs:178-186); w sesji obserwuje lokalną pogodę jak Update().
        double observedAt = Start;
        void Settle(bool inSession)
        {
            G.Call("GardenCultivationClock", "Ensure", Save, now);
            if (inSession) G.Call("GardenCultivationClock", "Observe", Save, observedAt, now, G.New("GardenCultivationRules+Weather", 18d, 0d, 8d, 45d));
            G.Call("GardenCultivationClock", "Advance", Save, rules, now, LocalHour);
            observedAt = now;
            if (inSession) CheckProgression();
        }

        object Accept(int bed, string reason)
        {
            TapCount++;
            EnsureStock();
            var plant = Plant(bed);
            return G.Call("GardenActionCommit", "Accept", Save, plant, Rule(G.Get<string>(plant, "species")), Saves.Care(null, reason, bed, now));
        }

        // NativeGarden.WaterSelected + ReceiveCareCallback + NotifyPresentationFinished (NativeGarden.cs:198, 241-274, 282-287)
        public bool Water(int bed)
        {
            var plant = Plant(bed);
            if (!G.Get<bool>(plant, "planted")) return false;
            if ((bool)G.Call("GardenCultivationRules", "IsFlooded", (double)G.Get<float>(plant, "moisture"))) return Drain(bed);
            var result = Accept(bed, "water");
            if (!G.Get<bool>(result, "committed")) return false;
            AddCarePoints(WaterPoints); Record("water", 1);
            G.Call("GardenTutorial", "NotifyWater", Save, bed, now);
            G.Call("GardenActionCommit", "FinishPresentation", Save, G.Get<string>(result, "operationId"));
            return true;
        }

        // NativeGarden.DrainSelected (NativeGarden.cs:199)
        bool Drain(int bed)
        {
            TapCount++;
            var plant = Plant(bed);
            var rule = Rule(G.Get<string>(plant, "species"));
            if (!G.Get<bool>(plant, "planted") || G.Get<float>(plant, "moisture") <= G.Get<float>(rule, "moistureMax")) return false;
            G.Set(plant, "moisture", G.Get<float>(rule, "moistureMax") - 5);
            G.Set(plant, "stress", 0d);
            AddCarePoints(DrainPoints); Record("drain", 1);
            return true;
        }

        // Zbiór: ReceiveCareCallback „harvest” (NativeGarden.cs:255-264)
        public bool Harvest(int bed)
        {
            var plant = Plant(bed);
            if (!G.Get<bool>(plant, "planted") || G.Get<float>(plant, "growth") < 1f) return false;
            string species = G.Get<string>(plant, "species");
            var result = Accept(bed, "harvest");
            if (!G.Get<bool>(result, "committed")) { Problems.Add(Clock(now) + ": dojrzała rabata " + bed + " odrzuciła zbiór: " + G.Get<string>(result, "message")); return false; }
            G.Call("GardenProgressionRules", "RecordHarvest", Save, species);
            AddCarePoints(HarvestPoints(species));
            Record("harvest", 1);
            G.Call("GardenTutorial", "NotifyHarvest", Save, bed, now, rules);
            G.Call("GardenActionCommit", "FinishPresentation", Save, G.Get<string>(result, "operationId"));
            First("harvest", "pierwszy zbiór");
            return true;
        }

        // NativeGarden.ChangeSelectedSpecies + HarvestSelected (sadzenie) (NativeGarden.cs:310-323, 450-457)
        public bool PlantSpecies(int bed, string species)
        {
            TapCount++;
            var plant = Plant(bed);
            if (G.Get<bool>(plant, "planted")) return false;
            if (G.Get<string>(plant, "species") != species)
            {
                if (!Rules.CanGrow(Save, species)) return false;
                G.Set(plant, "species", species);
            }
            if (!Rules.CanGrow(Save, species)) return false;
            if (G.Get<long>(Save, "nextPlantCycleId") == long.MaxValue) return false;
            var stock = Saves.Stock(Save, species, true);
            if (G.Get<int>(stock, "seeds") > 0) G.Set(stock, "seeds", G.Get<int>(stock, "seeds") - 1);
            else
            {
                int cost = Int(species, "seedPrice");
                if (Coins < cost) return false;
                Coins -= cost; CoinsOut += cost; SeedCoins += cost;
            }
            G.Call("GardenTutorial", "NotePlotChosen", Save, bed, now);
            bool gift = (bool)G.Call("GardenTutorial", "ClaimGiftPlant", Save, bed);
            G.Call("GardenHarvestState", "Begin", Save, plant, now, false);
            G.Set(plant, "planted", true); G.Set(plant, "growth", 0f);
            G.Set(plant, "moisture", (float)(double)G.StaticField("GardenCultivationRules", "DefaultPlantMoisture"));
            G.Set(plant, "gift", gift);
            G.Call("GardenTutorial", "NotifyPlanted", Save, bed, now);
            AddCarePoints(PlantPoints); Record("plant", 1);
            PlantedBySpecies[species] = (PlantedBySpecies.TryGetValue(species, out var planted) ? planted : 0) + 1;
            return true;
        }

        // Stall: gra po strojeniu straganu (StallSell). Basket = wzorzec „przed” (#48, #53): bez rezerwy dawny
        // NativeGarden.SellInventory (cały koszyk), z rezerwą dla Haliny partie przez GardenStall bez kupców i bez zdarzenia „sell”.
        public int Sell(string keepSpecies, int keep)
        {
            if (Sales == SimSales.Stall) return StallSell(keepSpecies, keep);
            if (keepSpecies == null || keep <= 0) return SellInventory();
            int total = 0;
            foreach (var stock in Saves.Stocks(Save).ToArray())
            {
                string species = G.Get<string>(stock, "species");
                var rule = Rule(species);
                if (rule == null) continue;
                int reserve = species == keepSpecies ? keep : 0;
                var lots = G.Items(G.Get(stock, "lots")).OrderBy(lot => (int)G.Call("GardenCropInventory", "UnitPrice", rule, lot)).ToList();
                foreach (var lot in lots)
                {
                    int count = G.Get<int>(lot, "count");
                    int kept = Math.Min(reserve, count); reserve -= kept;
                    int sell = count - kept;
                    if (sell < 1) continue;
                    int expected = (int)G.Call("GardenCropInventory", "UnitPrice", rule, lot) * sell;
                    int before = Coins;
                    var open = G.Call("GardenStall", "OpenLot", Save, rule, G.Get<string>(lot, "quality"), G.Get<string>(lot, "color"), sell);
                    var paid = G.Call("GardenStall", "ConfirmPending", Save, rules, now);
                    TapCount += 2;
                    if (!G.Get<bool>(paid, "committed")) { Problems.Add(Clock(now) + ": stragan odrzucił partię " + species + ": " + G.Get<string>(paid, "message") + " / " + G.Get<string>(open, "message")); continue; }
                    if (Coins - before != expected) Problems.Add(Clock(now) + ": stragan zapłacił " + (Coins - before) + " zamiast " + expected + " (cena koszyka)");
                    total += Coins - before;
                }
            }
            if (total > 0) { CoinsIn += total; SoldCoins += total; First("sale", "pierwsza własna sprzedaż (" + total + " monet)"); }
            return total;
        }

        // Gra po strojeniu: NativeGarden.SellInventory = GardenStallDemand.SellBasket + Reward + story „sell”.
        // Gracz odkłada dla Haliny najtańsze sztuki jej kwiatu (jak w wariancie z rezerwą).
        int StallSell(string keepSpecies, int keep)
        {
            EnsureStock();
            var sale = G.Call("GardenStallDemand", "SellBasket", Save, rules, now, StallTuning, keepSpecies, keep);
            if (!G.Get<bool>(sale, "sold")) return 0;
            int paid = G.Get<int>(sale, "coins");
            Record("sell", paid);
            Coins += paid; CoinsIn += paid; SoldCoins += paid; TapCount++;
            StallLots += G.Get<int>(sale, "lots"); StallPieces += G.Get<int>(sale, "pieces");
            First("sale", "pierwsza własna sprzedaż (" + paid + " monet)");
            return paid;
        }

        // NativeGarden.InventoryValue + SellInventory + Reward: jedna atomowa sprzedaż
        // całego znanego koszyka, bez OpenLot/ConfirmPending i bez paragonu straganu.
        int SellInventory()
        {
            EnsureStock();
            long total = 0;
            foreach (var stock in Saves.Stocks(Save))
            {
                var rule = Rule(G.Get<string>(stock, "species"));
                if (rule == null) continue;
                foreach (var lot in G.Items(G.Get(stock, "lots")))
                    total += (long)(int)G.Call("GardenCropInventory", "UnitPrice", rule, lot) * G.Get<int>(lot, "count");
            }
            if (total == 0 || total > int.MaxValue - Coins) return 0;
            foreach (var stock in Saves.Stocks(Save))
            {
                if (Rule(G.Get<string>(stock, "species")) == null) continue;
                G.Set(stock, "lots", G.Arr("GardenCropLot", new object[0]));
                G.Call("GardenCropInventory", "Sync", stock);
            }
            int paid = (int)total;
            Record("sell", paid);
            Coins += paid; CoinsIn += paid; SoldCoins += paid; TapCount++;
            First("sale", "pierwsza własna sprzedaż (" + paid + " monet)");
            return paid;
        }

        // Pierwsza sprzedaż Basi: NativeGarden.PrepareStallOffer + ConfirmStallOffer (NativeGarden.cs:517-527)
        public void TutorialSale()
        {
            G.Call("GardenStall", "PrepareTutorialOffer", Save, rules, now);
            int before = Coins;
            var paid = G.Call("GardenStall", "ConfirmPending", Save, rules, now);
            // T14: NativeGarden.ConfirmStallOffer zapisuje „sell” jak „Sprzedaj” (rozdział 1 nie ma zadania „sell” — bez zmiany wyniku).
            if (G.Get<bool>(paid, "committed") && !Legacy) Record("sell", G.Get<int>(paid, "coins"));
            if (G.Get<bool>(paid, "committed")) { CoinsIn += Coins - before; SoldCoins += Coins - before; TutorialCoins += Coins - before; First("tutorialSale", "sprzedaż Basi z samouczka (+" + (Coins - before) + ")"); }
        }

        // GardenNeighborOrders.New/Fulfill (GardenNeighborOrders.cs:67-91, 130-158), po poprawce pustego zamówienia.
        object OrderState => G.Get(Save, "neighborOrders");
        object Order => OrderState == null ? null : G.Get(OrderState, "current");
        void NewOrderIfMissing()
        {
            if (OrderState == null) G.Set(Save, "neighborOrders", G.New("GardenNeighborOrderState"));
            var current = Order;
            if (current != null && G.Get<int>(current, "id") >= 1 && !string.IsNullOrEmpty(G.Get<string>(current, "itemId"))) return;
            G.Set(OrderState, "current", null);
            // GardenNeighborOrders.Ensure: po oddaniu prośby Halina odpoczywa (GardenNeighborOrderRules).
            if ((bool)G.Call("GardenNeighborOrderRules", "Resting", OrderState, now, HalinaRest)) return;
            var pool = SourceFlowerOrder.Where(id => Rules.CanGrow(Save, id)).ToArray();
            int seq = G.Get<int>(OrderState, "seq");
            if (pool.Length == 0 || seq == int.MaxValue) return;
            seq = Math.Max(0, seq) + 1;
            G.Set(OrderState, "seq", seq);
            var rng = G.New("EmberGardenRng", (uint)G.Call("EmberGardenRng", "HashString", G.Get<uint>(Save, "seed").ToString(CultureInfo.InvariantCulture) + ":order:" + seq.ToString(CultureInfo.InvariantCulture)));
            double remaining = (double)G.CallOn(rng, "Next") * pool.Length * 3;
            string pick = pool[0];
            foreach (var flower in pool) { remaining -= 3; if (remaining <= 0) { pick = flower; break; } }
            int count = (int)G.CallOn(rng, "Int", 2, 3);
            int reward = (int)G.Call("GardenNeighborOrderRules", "Reward", Rule(pick), count);
            var order = G.New("GardenNeighborOrder");
            G.Set(order, "id", seq); G.Set(order, "itemId", pick); G.Set(order, "count", count); G.Set(order, "reward", reward); G.Set(order, "createdAt", now);
            G.Set(OrderState, "current", order);
        }

        bool FulfillOrder()
        {
            var order = Order;
            if (order == null) return false;
            string item = G.Get<string>(order, "itemId");
            int count = G.Get<int>(order, "count"), reward = G.Get<int>(order, "reward");
            if (Saves.Inventory(Save, item) < count) return false;
            TapCount++;
            if (!(bool)G.Call("GardenCropInventory", "ConsumeCheapest", Saves.Stock(Save, item), Rule(item), count)) { Problems.Add(Clock(now) + ": zamówienie nie zużyło plonów"); return false; }
            G.Set(OrderState, "done", G.Get<int>(OrderState, "done") + 1);
            AddCarePoints(OrderPoints(item, count));
            // GardenNeighborOrders.Fulfill: co 3. prośba prezent — od schema 7 ozdoba w schowku „Urządź” (bez monet).
            string gift = (string)G.Call("GardenNeighborOrderRules", "GiftFor", G.Get<int>(OrderState, "done"));
            if (gift != null)
            {
                G.Call("GardenDecor", "Ensure", Save); G.Call("GardenDecor", "AddGift", Save, gift, now);
                if (Decorate) First("gift:" + gift, "prezent Haliny w schowku: " + gift);
            }
            G.Set(OrderState, "current", null);
            G.Call("GardenNeighborOrderRules", "BeginRest", OrderState, now, HalinaRest);
            NewOrderIfMissing();
            Record("order", 1);
            if (reward > 0 && reward <= int.MaxValue - Coins) { Coins += reward; CoinsIn += reward; OrderCoins += reward; }
            FulfilledOrders++;
            First("order", "pierwsza prośba Haliny (" + count + " × " + item + ", +" + reward + ")");
            return true;
        }

        // Zamiana prośby bez kosztu (GardenNeighborOrders.Swap). Gracz zamienia prośby o rośliny dłuższe niż 2 h.
        void SwapLongOrders()
        {
            for (int i = 0; i < 10; i++)
            {
                var order = Order;
                if (order == null || Float(G.Get<string>(order, "itemId"), "growMinutes") <= 120) return;
                TapCount++;
                G.Set(OrderState, "current", null);
                NewOrderIfMissing();
            }
        }

        // Rozsądny gracz robi bieżącą prośbę Haliny (arch §8: Halina „1 proste zadanie”, jeden widoczny cel):
        // brakujący kwiat sadzi na wolnych rabatach, aż najmniejszy plon pokryje prośbę. Bez tej reguły zachłanny gracz
        // potrafił od D4 do końca tygodnia nie ruszać prośby o bratki (5 próśb w 7 dni). Legacy = dawny gracz (wzorzec CSV).
        void PlantForOrder()
        {
            var order = Order;
            if (Legacy || order == null) return;
            string item = G.Get<string>(order, "itemId");
            if (!Rules.CanGrow(Save, item)) return;
            int yieldMin = Math.Max(1, Int(item, "yieldMin"));
            for (int bed = 0; bed < PlantsNow.Length; bed++)
            {
                if (G.Get<int>(order, "count") - Saves.Inventory(Save, item) - Growing(item) * yieldMin <= 0) return;
                if (!G.Get<bool>(Plant(bed), "planted")) PlantSpecies(bed, item);
            }
        }

        // GardenStory.Record/TaskProgress/Claim (GardenStory.cs:58-126)
        object Story { get { var story = G.Get(Save, "story"); if (story == null) { story = G.New("GardenStoryState"); G.Set(Save, "story", story); } return story; } }
        StoryChapterDto Chapter { get { int chapter = G.Get<int>(Story, "chapter"); return chapter < Book.chapters.Length ? Book.chapters[chapter] : null; } }
        int[] Progress
        {
            get
            {
                var chapter = Chapter;
                int length = chapter?.tasks?.Length ?? 0;
                var progress = (int[])G.Get(Story, "progress") ?? new int[0];
                if (progress.Length != length) { var resized = new int[length]; Array.Copy(progress, resized, Math.Min(progress.Length, length)); progress = resized; G.Set(Story, "progress", progress); }
                return progress;
            }
        }
        void Record(string kind, int amount)
        {
            var chapter = Chapter; if (chapter?.tasks == null) return;
            var progress = Progress;
            for (int i = 0; i < chapter.tasks.Length; i++)
                if (!chapter.tasks[i].stateCheck && chapter.tasks[i].kind == kind) progress[i] = (int)Math.Min(chapter.tasks[i].count, (long)progress[i] + amount);
        }
        int TaskProgress(StoryTaskDto task, int index)
        {
            if (!task.stateCheck) return Progress[index];
            int actual = task.kind == "plots" ? PlantsNow.Length : task.kind == "dew" ? G.Get<int>(Save, "dew") : task.kind == "wisdom" ? Level
                : task.kind == "species" ? ((string[])G.Get(G.Get(Save, "progression"), "harvestedSpecies")).Length
                : task.kind == "decor" ? (int)G.Call("GardenDecor", "PlacedCount", Save) : 0;
            return Math.Min(actual, task.count);
        }
        bool ClaimStory()
        {
            var chapter = Chapter; if (chapter?.tasks == null || chapter.tasks.Length == 0) return false;
            for (int i = 0; i < chapter.tasks.Length; i++) if (TaskProgress(chapter.tasks[i], i) < chapter.tasks[i].count) return false;
            TapCount++;
            var claimed = ((string[])G.Get(Story, "claimed") ?? new string[0]).ToList(); claimed.Add(chapter.id);
            G.Set(Story, "claimed", claimed.ToArray());
            G.Set(Story, "chapter", G.Get<int>(Story, "chapter") + 1);
            G.Set(Story, "progress", new int[0]);
            G.Set(Save, "wisdom", G.Get<int>(Save, "wisdom") + Math.Max(0, chapter.reward?.wisdom ?? 0));
            G.Set(Save, "dew", G.Get<int>(Save, "dew") + Math.Max(0, chapter.reward?.dew ?? 0));
            int coins = chapter.reward?.coins ?? 0;
            if (coins > 0 && coins <= int.MaxValue - Coins) { Coins += coins; CoinsIn += coins; StoryCoins += coins; }
            StoryClaims++;
            First("story:" + chapter.id, "rozdział „" + chapter.title + "” odebrany (+" + coins + " monet, +" + (chapter.reward?.wisdom ?? 0) + " Mądrości)");
            CheckProgression();
            return true;
        }
        static readonly HashSet<string> CountedStateKinds = new HashSet<string> { "plots", "dew", "wisdom", "species", "decor" };
        public string StoryBlocker
        {
            get
            {
                var chapter = Chapter; if (chapter?.tasks == null) return null;
                var dead = chapter.tasks.Where(task => task.stateCheck && !CountedStateKinds.Contains(task.kind)).Select(task => task.kind).ToArray();
                return dead.Length == 0 ? null : "rozdział „" + chapter.title + "” wymaga stanu " + string.Join(", ", dead) + ", którego gra nie liczy";
            }
        }

        // GardenExpansion.Expand + NativeGarden.AddPlotPair (GardenExpansion.cs:21-73; NativeGarden.cs:477-487)
        public static int ExpansionPrice(int count) => (int)G.Call("GardenMapUnlocks", "PairPrice", count);
        bool Expand()
        {
            int count = PlantsNow.Length, price = ExpansionPrice(count);
            if (count + 2 > 24 || Level < PairLevel(count) || Coins < price) return false;
            TapCount++;
            // Para staje się „do kupienia” i jest kupowana w tej samej minucie — zapisz ten stan (raport mapy). Legacy nie ma progów T24.
            string pairId = (string)G.Call("GardenMapUnlocks", "PairId", count + 2);
            if (!Legacy && MapStateOf(pairId) != "Buyable") { MapEvent(pairId, MapStateOf(pairId) + "→Buyable"); mapState[pairId] = "Buyable"; }
            var list = PlantsNow.ToList();
            for (int i = 0; i < 2; i++) list.Add(Saves.Plant("daisy", false, 0f, (float)(double)G.StaticField("GardenCultivationRules", "DefaultPlantMoisture")));
            G.Set(Save, "plants", G.Arr("GardenPlantState", list.ToArray()));
            Coins -= price; CoinsOut += price; PairCoins += price;
            Record("plots", 2);
            Expansions++;
            First("expand" + (count + 2), "kupiono parę rabat (" + (count + 2) + ") za " + price);
            CheckProgression();
            return true;
        }

        // Studnia (NativeGarden.TryDrawWell, NativeGarden.cs:392-399) i królik w deszczu (NativeGarden.cs:408-410) — tylko wariant „klikacz”.
        void ClickerExtras()
        {
            if (now >= wellReadyAt) { wellReadyAt = now + 60000; G.Set(Save, "wellTotalDrawn", G.Get<int>(Save, "wellTotalDrawn") + 100); TapCount++; AddCarePoints(WellPoints); }
            double window = Math.Floor(now / 7200000d);
            if (window != lastRabbitWindow) { lastRabbitWindow = window; TapCount += 2; Coins += 12; CoinsIn += 12; RabbitCoins += 12; Record("observe", 1); }
            for (int bed = 0; bed < PlantsNow.Length; bed++) if (G.Get<bool>(Plant(bed), "planted")) { Water(bed); Water(bed); }
        }

        // ---------- „co jeśli”: kolejka klientek straganu (stall.js, tylko symulator) ----------

        sealed class Customer { public string Species; public int Count; public double Mult, ArrivedAt; }
        static readonly (int reputation, int slots, int arrivalMin, double priceMul)[] StallLevels = { (0, 2, 22, 1.5), (30, 3, 15, 1.7), (100, 4, 10, 1.9) };
        readonly List<Customer> customers = new List<Customer>();
        bool stallOpen; double nextArrivalAt; int stallSeq, reputation;
        public int CustomersServed, CustomersDismissed, CustomersLeft;
        (int reputation, int slots, int arrivalMin, double priceMul) StallLevel => StallLevels.Last(l => reputation >= l.reputation);

        object StallRng() => G.New("EmberGardenRng", (uint)G.Call("EmberGardenRng", "HashString", G.Get<uint>(Save, "seed").ToString(CultureInfo.InvariantCulture) + ":stall:" + (stallSeq++).ToString(CultureInfo.InvariantCulture)));

        Customer NewCustomer(double arrivedAt)
        {
            var rng = StallRng();
            var basket = Saves.Stocks(Save).Where(stock => G.Get<int>(stock, "inventory") > 0 && Rule(G.Get<string>(stock, "species")) != null)
                .Select(stock => (id: G.Get<string>(stock, "species"), weight: 2 + Math.Min(6, G.Get<int>(stock, "inventory")))).ToList();
            var pool = basket.Count > 0 && (double)G.CallOn(rng, "Next") < .75 ? basket
                : Unlocked().Where(id => Rules.CanGrow(Save, id)).Select(id => (id, weight: Float(id, "growMinutes") <= 120 ? 3 : 1)).ToList();
            if (pool.Count == 0) pool = basket;
            if (pool.Count == 0) return null;
            double r = (double)G.CallOn(rng, "Next") * pool.Sum(w => w.weight);
            string wish = pool[0].id;
            foreach (var w in pool) { r -= w.weight; if (r <= 0) { wish = w.id; break; } }
            G.CallOn(rng, "Next"); // wybór postaci klientki w stall.js
            int price = Int(wish, "productPrice");
            int count = price >= 20 ? 1 : price >= 8 ? (int)G.CallOn(rng, "Int", 1, 2) : (int)G.CallOn(rng, "Int", 1, 3);
            double mult = Math.Floor((StallLevel.priceMul + (double)G.CallOn(rng, "Next") * .3) * 100 + .5) / 100;
            return new Customer { Species = wish, Count = count, Mult = mult, ArrivedAt = arrivedAt };
        }

        // stall.js settleStall: otwarcie po 2 zbiorach, po przerwie dochodzi jedna zaległa klientka, do limitu miejsc.
        void SettleStall()
        {
            if (!stallOpen) { if (G.Get<int>(Save, "harvests") < 2) return; stallOpen = true; nextArrivalAt = now; }
            customers.RemoveAll(c => { bool gone = now - c.ArrivedAt >= 8 * 3600000d && Saves.Inventory(Save, c.Species) < c.Count; if (gone) CustomersLeft++; return gone; });
            var level = StallLevel;
            for (int guard = 0; customers.Count < level.slots && now >= nextArrivalAt && guard < 6; guard++)
            {
                var customer = NewCustomer(Math.Max(nextArrivalAt, now - 3600000d));
                if (customer == null) { nextArrivalAt = now + 5 * 60000d; break; }
                customers.Add(customer);
                nextArrivalAt = Math.Max(now, nextArrivalAt) + level.arrivalMin * 60000d;
            }
            if (customers.Count >= level.slots && nextArrivalAt < now) nextArrivalAt = now + level.arrivalMin * 60000d;
        }

        // stall.js serveCustomer: najtańsze partie, cena × mnożnik klientki. Gracz odprawia klientki, których prośby nie spełni.
        void ServeCustomers()
        {
            SettleStall();
            foreach (var customer in customers.ToArray())
            {
                var rule = Rule(customer.Species);
                if (Saves.Inventory(Save, customer.Species) >= customer.Count)
                {
                    var stock = Saves.Stock(Save, customer.Species);
                    int need = customer.Count; double value = 0;
                    foreach (var lot in G.Items(G.Get(stock, "lots")).OrderBy(lot => (int)G.Call("GardenCropInventory", "UnitPrice", rule, lot)))
                    {
                        int take = Math.Min(G.Get<int>(lot, "count"), need);
                        value += (int)G.Call("GardenCropInventory", "UnitPrice", rule, lot) * take; need -= take;
                        if (need <= 0) break;
                    }
                    int coins = Math.Max(1, (int)Math.Round(value * customer.Mult, MidpointRounding.AwayFromZero));
                    if (coins > int.MaxValue - Coins) continue;
                    if (!(bool)G.Call("GardenCropInventory", "ConsumeCheapest", stock, rule, customer.Count)) { Problems.Add(Clock(now) + ": klientka nie dostała plonu"); continue; }
                    Coins += coins; CoinsIn += coins; SoldCoins += coins; TapCount++;
                    Record("sell", coins);
                    customers.Remove(customer); CustomersServed++; reputation += customer.Count;
                    nextArrivalAt = Math.Min(nextArrivalAt, now + Math.Floor(StallLevel.arrivalMin * .6 + .5) * 60000d);
                    First("sale", "pierwsza klientka straganu (" + coins + " monet)");
                }
                else if (Growing(customer.Species) == 0)
                {
                    customers.Remove(customer); CustomersDismissed++; TapCount++;
                    nextArrivalAt = Math.Min(nextArrivalAt, now + 4 * 60000d);
                }
            }
            SettleStall();
        }

        // ---------- odblokowania mapy (GardenMapUnlocks, NativeGarden.BuyMapUnlock) ----------

        public sealed class MapEntry { public string Id, Kind, Name; public int Coins, Level; public object Entry; }
        static Dictionary<string, MapEntry> catalog;
        public static Dictionary<string, MapEntry> Catalog
        {
            get
            {
                if (catalog != null) return catalog;
                var result = new Dictionary<string, MapEntry>(StringComparer.Ordinal);
                foreach (var entry in G.Items(G.StaticField("GardenMapUnlocks", "Catalog")))
                    result[G.Get<string>(entry, "id")] = new MapEntry { Id = G.Get<string>(entry, "id"), Kind = G.Get<string>(entry, "kind"), Name = G.Get<string>(entry, "name"),
                        Coins = G.Get<int>(entry, "coins"), Level = G.Get<int>(entry, "level"), Entry = entry };
                return catalog = result;
            }
        }
        public long UnlockCoins;
        public readonly List<SimMapEvent> MapEvents = new List<SimMapEvent>();
        readonly Dictionary<string, string> mapState = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly HashSet<string> mapOffered = new HashSet<string>(StringComparer.Ordinal);
        public int MaxIdleCoins, MaxIdleDay;

        object[] MapStatuses() => G.Items(PacePlaces ? G.Call("GardenMapUnlocks", "Describe", Save, mapBuild, now) : G.Call("GardenMapUnlocks", "Describe", Save, mapBuild));
        static string StateOf(object status) => G.Get(status, "state").ToString();
        public string MapStateOf(string id) => mapState.TryGetValue(id, out var state) ? state : "Hidden";
        public int Day => 1 + (int)((now - Start) / 86400000d);
        void MapEvent(string id, string what) => MapEvents.Add(new SimMapEvent(ActiveMinutes, Clock(now), Day, id, what, Level, Coins));

        // Jeden bieżący cel (GardenMapUnlocks.NextGoal = NativeGarden.MapGoal): to pokazuje Halina i HUD.
        object Goal() => PacePlaces ? G.Call("GardenMapUnlocks", "NextGoal", Save, mapBuild, now) : G.Call("GardenMapUnlocks", "NextGoal", Save, mapBuild);
        public string GoalId { get { var goal = Goal(); return goal == null ? "" : G.Get<string>(goal, "id"); } }
        string lastGoal = "";

        // Zmiany stanów (tabliczka pojawia się, staje się „do kupienia”, zakup) i zmiana celu Haliny.
        void NoteMap()
        {
            foreach (var status in MapStatuses())
            {
                string id = G.Get<string>(status, "id"), state = StateOf(status);
                string before = MapStateOf(id);
                if (state != before) { mapState[id] = state; if (ActiveMinutes > 0 || state != "Hidden") MapEvent(id, before + "→" + state); }
            }
            var goal = Goal();
            string goalId = goal == null ? "" : G.Get<string>(goal, "id");
            if (goalId != lastGoal) { lastGoal = goalId; if (goalId.Length > 0) MapEvent(goalId, "cel (" + StateOf(goal) + ")"); }
            OfferGoal();
        }

        // Oferta celu = nowość tempa (arch §8, jak oferta pary w NoteOffer): Halina proponuje cel, który można kupić i na który
        // stać gracza — najwcześniej GoalPauseMinutes po poprzedniej nowości (bez awansów). Gracz kupuje tylko zaproponowany cel.
        string offeredGoal = "";
        void OfferGoal()
        {
            if (TutorialDoneMinute < 0) return;
            var goal = Goal();
            if (goal == null) return;
            string id = G.Get<string>(goal, "id");
            if (id == offeredGoal || Catalog[id].Kind == "para" || StateOf(goal) != "Buyable" || !G.Get<bool>(goal, "affordable")) return;
            var last = Novelties.LastOrDefault(n => n.Kind != "poziom");
            // Plac targowy otwiera samouczek (tabliczka od startu), nie cel Haliny — nie czeka na przerwę jednego celu.
            if (id != StallId && last != null && ActiveMinutes - last.ActiveMinute < (int)G.StaticField("GardenMapUnlocks", "GoalPauseMinutes")) return;
            offeredGoal = id;
            if (mapOffered.Add(id)) Novelty("miejsce", id);
            MapEvent(id, "oferta");
        }

        bool WantsUnlock(int price)
        {
            if (Strategy == SimStrategy.Spender) return true;
            if (Strategy == SimStrategy.Saver) return Coins >= price * 2;
            return Coins >= price + 40; // zachłanny: zostawia zapas na nasiona, pary kupuje wcześniej (Act)
        }

        // NativeGarden.BuyMapUnlock → GardenMapUnlocks.TryBuy. Gracz idzie za jednym celem Haliny (NextGoal):
        // kupuje go, gdy go stać i chce wydać monety. Pary rabat kupuje rozbudowa (Expand), więc cel-para czeka na nią.
        void BuyMapUnlocks()
        {
            if (TutorialDoneMinute < 0) return;
            for (int guard = 0; guard < 8; guard++)
            {
                var goal = Goal();
                if (goal == null || StateOf(goal) != "Buyable" || !G.Get<bool>(goal, "affordable")) return;
                OfferGoal();
                var pick = Catalog[G.Get<string>(goal, "id")];
                // Plac targowy kupuje od razu, gdy go stać: bez niego nie ma klientów (w grze prowadzi do niego samouczek).
                if (pick.Kind == "para" || pick.Id != offeredGoal || pick.Id != StallId && !WantsUnlock(pick.Coins)) return;
                // Stan „do kupienia” mógł pojawić się w tej samej minucie (awans w trakcie czynności) — zapisz go przed zakupem.
                if (MapStateOf(pick.Id) != "Buyable") { MapEvent(pick.Id, MapStateOf(pick.Id) + "→Buyable"); mapState[pick.Id] = "Buyable"; }
                int before = Coins;
                var result = G.Call("GardenMapUnlocks", "TryBuy", Save, pick.Id, mapBuild, now);
                if (!G.Get<bool>(result, "ok")) { Problems.Add(Clock(now) + ": zakup " + pick.Id + " odrzucony: " + G.Get<string>(result, "message")); return; }
                int paid = before - Coins;
                if (paid != pick.Coins) Problems.Add(Clock(now) + ": zakup " + pick.Id + " kosztował " + paid + " zamiast " + pick.Coins);
                CoinsOut += paid; UnlockCoins += paid; TapCount += 2;
                MapEvent(pick.Id, "kupiono");
                First("map:" + pick.Id, "kupiono " + pick.Name + " (" + pick.Id + ") za " + paid);
                CheckProgression();
            }
        }

        // Cele w zasięgu: wszystko, co ta wersja gry sprzeda teraz albo w ciągu 2 stopni (z kolejną parą). Monety ponad to = „bez celu”.
        public int TargetsInReach()
        {
            int level = Level, total = 0;
            foreach (var status in MapStatuses())
            {
                string state = StateOf(status);
                if (state != "Buyable" && state != "Locked") continue;
                var entry = Catalog[G.Get<string>(status, "id")];
                if (entry.Level > level + 2 || !(bool)G.Call("GardenMapUnlocks", "Offered", entry.Entry, mapBuild)) continue;
                total += entry.Coins;
            }
            return total;
        }

        // ---------- „Urządź” (GardenDecor; NativeGarden.BuyDecor) ----------

        // Gracz odkłada monety na bieżący cel Haliny (NextGoal) i na najbliższe miejsce widoczne na mapie (tabliczka z kłódką do 2 stopni
        // wcześniej, np. szklarnia „od stopnia 5”) oraz 40 na nasiona; ozdoby kupuje z reszty.
        // Kolekcjoner: najtańsza pozycja, której jeszcze nie ma (prezenty Haliny się liczą). Rozrzutny kupuje, gdy go stać.
        int DecorReserve()
        {
            var goal = Goal();
            int reserve = goal == null ? 0 : Catalog[G.Get<string>(goal, "id")].Coins;
            MapEntry next = null;
            foreach (var status in MapStatuses())
            {
                string state = StateOf(status);
                if (state != "Buyable" && state != "Locked") continue;
                var entry = Catalog[G.Get<string>(status, "id")];
                if (entry.Kind == "para" || entry.Level > Level + 2 || !(bool)G.Call("GardenMapUnlocks", "Offered", entry.Entry, mapBuild)) continue;
                if (next == null || entry.Level < next.Level || entry.Level == next.Level && entry.Coins < next.Coins) next = entry;
            }
            return 40 + Math.Max(reserve, next?.Coins ?? 0);
        }
        bool WantsDecor(int price)
        {
            if (Strategy == SimStrategy.Spender) return Coins >= price;
            if (Strategy == SimStrategy.Saver) return Coins >= 2 * (price + DecorReserve());
            return Coins >= price + DecorReserve();
        }
        // Ozdoby stają wokół miejsca przed rabatkami (spirala FindFreeSpot w układzie z banku JS — ten sam co w grze bez sceny).
        public const double DecorAnchorX = 0.5, DecorAnchorZ = 8.5;
        void BuyDecor()
        {
            if (TutorialDoneMinute < 0) return;
            if (DecorOpenedMinute < 0 && (bool)G.Call("GardenDecor", "IsOpen", Save)) { DecorOpenedMinute = ActiveMinutes; First("decor:open", "„Urządź” otwarte (stopień " + Level + ")"); }
            if (DecorOpenedMinute < 0) return;
            for (int guard = 0; guard < 6; guard++)
            {
                object pick = null; int price = int.MaxValue;
                foreach (var card in G.Items(G.Call("GardenDecor", "Cards", Save)))
                {
                    var type = G.Get(card, "type");
                    if (G.Get(card, "state").ToString() != "Buyable" || G.Get<int>(card, "owned") > 0) continue;
                    int p = G.Get<int>(type, "price");
                    if (p < price) { price = p; pick = type; }
                }
                if (pick == null || !WantsDecor(price)) return;
                string id = G.Get<string>(pick, "id");
                var spot = G.Call("GardenDecor", "FindFreeSpot", Save, id, DecorAnchorX, DecorAnchorZ, 0, null, 12);
                if (spot == null) { Notes.Add(Clock(now) + ": brak miejsca na ozdobę " + id); return; }
                var (x, z) = ((ValueTuple<float, float>)spot);
                int before = Coins;
                var result = G.Call("GardenDecor", "BuyAndPlace", Save, id, (double)x, (double)z, 0, now, null);
                if (!G.Get<bool>(result, "ok")) { Problems.Add(Clock(now) + ": ozdoba " + id + " odrzucona: " + G.Get<string>(result, "message")); return; }
                int paid = before - Coins;
                if (paid != price) Problems.Add(Clock(now) + ": ozdoba " + id + " kosztowała " + paid + " zamiast " + price);
                CoinsOut += paid; DecorCoins += paid; DecorBought++; TapCount += 3;
                // Wyjście z trybu „Urządź” utrwala zakup (NativeGarden.CloseDecor → GardenDecor.EndSession).
                G.Call("GardenDecor", "EndSession", Save);
                DecorEvents.Add(new SimDecorEvent(ActiveMinutes, Clock(now), Day, id, paid, Level, Coins));
                First("decor:" + id, "kupiono ozdobę " + id + " za " + paid);
            }
        }

        // ---------- decyzje gracza ----------

        double NextSessionStartAfter(double at)
        {
            for (int day = 0; day <= days; day++)
                foreach (var session in sessions)
                {
                    double start = Start + day * 86400000d + (session.StartHour - 8) * 3600000d;
                    if (start >= at) return start;
                }
            return double.MaxValue;
        }

        double SessionEnd(double at)
        {
            for (int day = 0; day <= days; day++)
                foreach (var session in sessions)
                {
                    double start = Start + day * 86400000d + (session.StartHour - 8) * 3600000d;
                    if (at >= start && at < start + session.Minutes * 60000d) return start + session.Minutes * 60000d;
                }
            return at;
        }

        string Choose()
        {
            var order = Order;
            string orderItem = order == null ? null : G.Get<string>(order, "itemId");
            int orderNeed = order == null ? 0 : Math.Max(0, G.Get<int>(order, "count") - Saves.Inventory(Save, orderItem) - Growing(orderItem));
            var candidates = Unlocked().Where(id => Rules.CanGrow(Save, id)).Select(id => new
            {
                id,
                seeds = Saves.Seeds(Save, id),
                price = Int(id, "seedPrice"),
                minutes = Float(id, "growMinutes"),
                value = (Int(id, "yieldMin") + Int(id, "yieldMax")) / 2.0 * Int(id, "productPrice")
            }).Where(c => c.seeds > 0 || Coins >= c.price).ToList();
            // Przy sprzedaży tylko klientkom gracz nie dokupuje nasion na zapas: gatunek z ≥ 8 sztukami w koszyku czeka.
            if (Sales == SimSales.Customers) candidates = candidates.Where(c => c.seeds > 0 || c.price == 0 || Saves.Inventory(Save, c.id) < 8).ToList();
            // Przy straganie z kupcami gracz nie kupuje nasion gatunku, którego ma w koszyku na dwie pełne partie.
            // Gdy w koszyku leży więcej, niż kupcy wezmą przy dwóch pełnych straganach, sadzi tylko darmowe albo posiadane nasiona.
            if (Sales == SimSales.Stall)
            {
                candidates = candidates.Where(c => c.seeds > 0 || c.price == 0 || Saves.Inventory(Save, c.id) < 2 * (int)G.CallOn(StallTuning, "Take", Int(c.id, "productPrice"), int.MaxValue)).ToList();
                if (BasketValue() >= 2L * StallPlaces() * BuyerValue()) candidates = candidates.Where(c => c.seeds > 0 || c.price == 0).ToList();
            }
            if (candidates.Count == 0) return null;
            if (Strategy == SimStrategy.Spender) return candidates.OrderByDescending(c => c.price).ThenBy(c => c.id).First().id;
            if (Strategy == SimStrategy.Saver)
            {
                var free = candidates.Where(c => c.seeds > 0 || c.price == 0).OrderBy(c => c.minutes).FirstOrDefault();
                if (free != null && Coins < 150) return free.id;
                return candidates.Where(c => c.price <= Coins / 10 || c.seeds > 0).OrderByDescending(c => (c.value - (c.seeds > 0 ? 0 : c.price)) / c.minutes).Select(c => c.id).FirstOrDefault() ?? candidates.OrderBy(c => c.price).First().id;
            }
            // Zachłanny: największy zysk na godzinę do najbliższej okazji zbioru (w tej sesji albo w następnej).
            double end = SessionEnd(now);
            return candidates.OrderByDescending(c =>
            {
                double ripe = now + c.minutes * 60000d;
                double harvestAt = ripe <= end ? ripe : NextSessionStartAfter(ripe);
                double hours = Math.Max(1 / 60d, (harvestAt - now) / 3600000d);
                double profit = c.value - (c.seeds > 0 ? 0 : c.price);
                if (c.id == orderItem && orderNeed > 0) profit += G.Get<int>(order, "reward") / (double)G.Get<int>(order, "count");
                return profit / hours;
            }).ThenBy(c => c.id).First().id;
        }

        long BasketValue() => Saves.Stocks(Save).Sum(stock => { var rule = Rule(G.Get<string>(stock, "species")); return rule == null ? 0L : (long)G.Get<int>(stock, "inventory") * G.Get<int>(rule, "productPrice"); });
        int StallPlaces() => (int)G.Call("GardenStallDemand", "Places", Save, StallTuning);
        // Ile monet weźmie jeden kupiec: budżet partii albo (bez budżetu) partia sztuk po ok. 5 monet.
        int BuyerValue() { int budget = G.Get<int>(StallTuning, "budget"); return budget == int.MaxValue ? G.Get<int>(StallTuning, "lotSize") * 5 : budget; }

        int Growing(string species) => species == null ? 0 : PlantsNow.Count(p => G.Get<bool>(p, "planted") && G.Get<string>(p, "species") == species);

        bool WantsExpansion()
        {
            int price = ExpansionPrice(PlantsNow.Length);
            if (Strategy == SimStrategy.Spender) return true;
            if (Strategy == SimStrategy.Saver) return Coins >= price * 3;
            return Coins >= price + 40; // zachłanny: zostawia zapas na nasiona
        }

        void Tutorial()
        {
            for (int guard = 0; guard < 8; guard++)
            {
                if (!(bool)G.Call("GardenTutorial", "Active", Save)) return;
                var tutorial = G.Get(Save, "tutorial");
                string step = G.Get<string>(tutorial, "step");
                int gift = G.Get<int>(tutorial, "giftPlot");
                bool moved = step == "welcome" || step == "plant" ? PlantSpecies(gift, "daisy")
                    : step == "water" ? Water(gift)
                    : step == "wait" ? (bool)G.Call("GardenTutorial", "NotifyGiftReady", Save, now) || Harvest(gift)
                    : step == "harvest" ? Harvest(gift)
                    : step == "sell" && G.Get<bool>(G.Call("GardenTutorial", "Preview", Save), "ready") && SellTutorial();
                if (!moved) return;
            }
        }

        bool SellTutorial() { TutorialSale(); return true; }

        void Act(bool lastMinute)
        {
            Tutorial();
            if ((bool)G.Call("GardenTutorial", "Active", Save)) return; // w samouczku gracz idzie za wskazówką
            if (TutorialDoneMinute < 0) { TutorialDoneMinute = ActiveMinutes; NoteOffer(); }
            NewOrderIfMissing(); // gracz zagląda do Haliny: po odpoczynku czeka nowa prośba (GardenNeighborOrders.Current)
            for (int bed = 0; bed < PlantsNow.Length; bed++) Harvest(bed);
            while (ClaimStory()) { }
            SwapLongOrders();
            FulfillOrder();
            var order = Order;
            if (Sales == SimSales.Customers) ServeCustomers();
            else Sell(order == null ? null : G.Get<string>(order, "itemId"), order == null ? 0 : G.Get<int>(order, "count"));
            FulfillOrder();
            while (WantsExpansion() && Expand()) { }
            BuyMapUnlocks();
            if (Decorate) BuyDecor();
            PlantForOrder();
            for (int bed = 0; bed < PlantsNow.Length; bed++)
                if (!G.Get<bool>(Plant(bed), "planted")) { string pick = Choose(); if (pick != null) PlantSpecies(bed, pick); }
            for (int bed = 0; bed < PlantsNow.Length; bed++)
            {
                var plant = Plant(bed);
                if (!G.Get<bool>(plant, "planted") || G.Get<float>(plant, "growth") >= 1f) continue;
                var rule = Rule(G.Get<string>(plant, "species"));
                float moisture = G.Get<float>(plant, "moisture"), min = G.Get<float>(rule, "moistureMin"), max = G.Get<float>(rule, "moistureMax");
                // Podlewa suche; przed wyjściem dolewa, jeśli nie przekroczy górnej granicy.
                if (moisture < min || lastMinute && moisture + 30 <= max) Water(bed);
            }
            if (Strategy == SimStrategy.Clicker) ClickerExtras();
            while (ClaimStory()) { }
        }

        // ---------- kontrola stanu ----------

        void Check()
        {
            string at = Clock(now);
            int coins = Coins;
            if (coins < 0) Problems.Add(at + ": ujemne monety " + coins);
            long expected = StartCoins + CoinsIn - CoinsOut;
            if (coins != expected) Problems.Add(at + ": monety " + coins + " ≠ rejestr " + expected + " (monety z niczego albo zgubione)");
            foreach (var stock in Saves.Stocks(Save))
            {
                int inventory = G.Get<int>(stock, "inventory"), seeds = G.Get<int>(stock, "seeds");
                var lots = G.Items(G.Get(stock, "lots"));
                if (inventory < 0 || seeds < 0 || lots.Any(lot => G.Get<int>(lot, "count") <= 0) || inventory != lots.Sum(lot => G.Get<int>(lot, "count")))
                    Problems.Add(at + ": zły stan koszyka " + G.Get<string>(stock, "species"));
                string species = G.Get<string>(stock, "species");
                if (seeds > 0 && !Rules.CanGrow(Save, species) && deadSeeds.Add(species)) Notes.Add(at + ": nasiona " + species + " w koszyku, ale nie da się ich posadzić");
            }
            foreach (var plant in PlantsNow)
            {
                float growth = G.Get<float>(plant, "growth"), moisture = G.Get<float>(plant, "moisture");
                if (growth < 0 || growth > 1 || moisture < 0 || moisture > 160) Problems.Add(at + ": roślina poza zakresem");
            }
            int level = Level;
            if (level < lastLevel) Problems.Add(at + ": poziom spadł " + lastLevel + "→" + level);
            lastLevel = Math.Max(lastLevel, level);
            var unlocked = Unlocked();
            if (lastUnlocked.Except(unlocked).Any()) Problems.Add(at + ": zniknęło odkrycie");
            foreach (string id in unlocked) if (!Rules.CanGrow(Save, id)) Problems.Add(at + ": martwe odblokowanie " + id);
            lastUnlocked = unlocked;
            int harvests = G.Get<int>(Save, "harvests");
            if (harvests < lastHarvests) Problems.Add(at + ": cofnięte zbiory");
            lastHarvests = harvests;
        }

        // Softlock: nic nie rośnie, nic do sprzedania, a gracz nie może nic posadzić.
        public bool Softlocked()
        {
            if (PlantsNow.Any(p => G.Get<bool>(p, "planted"))) return false;
            if (Saves.TotalInventory(Save) > 0) return false;
            return !Unlocked().Any(id => Rules.CanGrow(Save, id) && (Saves.Seeds(Save, id) > 0 || Coins >= Int(id, "seedPrice")));
        }

        // ---------- przebieg ----------

        bool InSession(double at)
        {
            for (int day = 0; day < days; day++)
                foreach (var session in sessions)
                {
                    double start = Start + day * 86400000d + (session.StartHour - 8) * 3600000d;
                    if (at >= start && at < start + session.Minutes * 60000d) return true;
                }
            return false;
        }

        public GardenSim Run()
        {
            double end = Start + days * 86400000d;
            double nextRow = Start;
            while (now <= end)
            {
                if (now >= nextRow) { Settle(InSession(now)); Row(); nextRow += 3600000d; }
                if (InSession(now))
                {
                    Settle(true);
                    bool last = !InSession(now + 60000d);
                    Act(last);
                    ActiveMinutes++;
                    HarvestLog.Add(G.Get<int>(Save, "harvests"));
                    NoteMap();
                    Check();
                    if (Softlocked()) { SoftlockMinutes++; if (SoftlockMinutes == 1) Problems.Add(Clock(now) + ": SOFTLOCK — brak monet na nasiona i brak plonów"); }
                    if (TutorialDoneMinute >= 0 && Coins < 10) LowCoinMinutes++;
                    MaxBasket = Math.Max(MaxBasket, Saves.TotalInventory(Save));
                    if (!PlantsNow.Any(p => G.Get<bool>(p, "planted") && G.Get<float>(p, "growth") >= 1f) && Saves.TotalInventory(Save) == 0 && PlantsNow.All(p => G.Get<bool>(p, "planted"))) IdleMinutes++;
                    now += 60000d;
                }
                else
                {
                    double next = Math.Min(nextRow, NextSessionStartAfter(now));
                    if (next > end) next = Math.Min(nextRow, end + 1);
                    now = Math.Max(now + 1, next);
                }
            }
            var blocker = StoryBlocker;
            if (blocker != null) Notes.Add("fabuła stoi: " + blocker);
            return this;
        }

        void Row()
        {
            var unlocked = Unlocked();
            var row = new SimRow
            {
                Variant = Name, Clock = Clock(now), Hour = (int)Math.Round((now - Start) / 3600000d), Day = 1 + (int)((now - Start) / 86400000d),
                ActiveMinutes = ActiveMinutes, Coins = Coins, Points = Saves.Points(Save), Level = Level, Unlocked = unlocked.Length,
                Beds = PlantsNow.Length, EmptyBeds = PlantsNow.Count(p => !G.Get<bool>(p, "planted")), Planted = PlantsNow.Count(p => G.Get<bool>(p, "planted")),
                Ripe = PlantsNow.Count(p => G.Get<bool>(p, "planted") && G.Get<float>(p, "growth") >= 1f), Basket = Saves.TotalInventory(Save), Seeds = Saves.TotalSeeds(Save),
                Harvests = G.Get<int>(Save, "harvests"), SoldCoins = (int)SoldCoins, Orders = FulfilledOrders, Chapter = G.Get<int>(Story, "chapter"),
                Novelties = Novelties.Count,
                OrderCoins = OrderCoins, StoryCoins = StoryCoins, LevelCoins = LevelCoins, RabbitCoins = RabbitCoins, SeedCoins = SeedCoins, PairCoins = PairCoins,
                CustomersServed = CustomersServed, CustomersDismissed = CustomersDismissed, CustomersLeft = CustomersLeft,
                UnlockCoins = UnlockCoins, MapBought = G.Items(G.Get(G.Get(Save, "map"), "bought")).Count(p => !(StallPreowned && G.Get<string>(p, "id") == StallId)), HalinaOrdersAvailable = Order == null ? 0 : 1
            };
            foreach (var status in MapStatuses())
            {
                string state = StateOf(status);
                if (state == "Locked") row.SignsLocked++; else if (state == "Soon") row.SignsSoon++; else if (state == "Buyable") row.SignsBuyable++;
            }
            row.Goal = GoalId;
            row.Targets = TargetsInReach();
            row.IdleCoins = Math.Max(0, Coins - row.Targets);
            row.DecorCoins = DecorCoins;
            row.DecorPlaced = (int)G.Call("GardenDecor", "PlacedCount", Save);
            row.DecorTargets = (int)G.Call("GardenDecor", "TargetsInReach", Save);
            row.IdleWithDecor = Math.Max(0, Coins - row.Targets - row.DecorTargets);
            if (row.IdleCoins > MaxIdleCoins) { MaxIdleCoins = row.IdleCoins; MaxIdleDay = row.Day; }
            row.NewUnlocks = string.Join(" ", unlocked.Where(id => Rows.Count > 0 && !RowUnlocks.Contains(id)));
            foreach (string id in unlocked) RowUnlocks.Add(id);
            Rows.Add(row);
        }
        readonly HashSet<string> RowUnlocks = new HashSet<string>();
        readonly HashSet<string> deadSeeds = new HashSet<string>();
    }
}
