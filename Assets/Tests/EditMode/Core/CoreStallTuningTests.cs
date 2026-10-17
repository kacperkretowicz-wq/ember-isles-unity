using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Strojenie straganu (Docs/Plan/MODEL_STRAGANU.md, Docs/Tests/SYMULACJA_STRAGAN.md). „Przed” = przebiegi #53
    // (CoreMapUnlockSimulationTests: koszyk bez limitu i kolejka klientek #48). „Po” = gra po zmianie: kolejka klientów przy straganie
    // (GardenStallDemand, GardenStallTuning.Default) i tempo miejsc z zegarem (GardenMapUnlocks.PlaceGapHours).
    // Ten sam seed, te same sesje i ci sami gracze co #48/#53; strażnik tempa z #48 bez zmian.
    public class CoreStallTuningTests
    {
        public const int Days = 7;
        public static object Tuning(string name, int[] places, int lot, double minutes) => G.New("GardenStallTuning", name, places, lot, minutes);
        public static object Tuning(string name, int[] places, int lot, double minutes, int budget) => G.New("GardenStallTuning", name, places, lot, minutes, budget);
        public static object Default => G.StaticField("GardenStallTuning", "Default");
        static string NameOf(object tuning) => G.Get<string>(tuning, "name");
        static int Lot(object tuning) => G.Get<int>(tuning, "lotSize");
        static double Arrival(object tuning) => G.Get<double>(tuning, "arrivalMinutes");
        static int[] Places(object tuning) => (int[])G.Get(tuning, "PlacesByHouse");

        // Kandydaci przeglądu (miejsca dom L1/L2, sztuk w partii, minut do kolejnego klienta). Domyślny = wybrany na danych.
        public static object[] Candidates => candidates ?? (candidates = new[]
        {
            Tuning("D: partia 10 szt., co 15 min", new[] { 2, 4, 6, 10 }, 10, 15),
            Tuning("D30: partia 10 szt., co 30 min", new[] { 2, 4, 6, 10 }, 10, 30),
            Tuning("H40: 10 szt. i 40 monet, co 15 min", new[] { 2, 4, 6, 10 }, 10, 15, 40),
            Tuning("H50: 10 szt. i 50 monet, co 20 min", new[] { 2, 4, 6, 10 }, 10, 20, 50),
            Tuning("H60: 10 szt. i 60 monet, co 20 min (wybrany)", new[] { 2, 4, 6, 10 }, 10, 20, 60),
            Tuning("H60/22: 10 szt. i 60 monet, co 22 min", new[] { 2, 4, 6, 10 }, 10, 22, 60),
            Tuning("H70: 10 szt. i 70 monet, co 20 min", new[] { 2, 4, 6, 10 }, 10, 20, 70),
            Tuning("H60/1: 1/2 miejsca, 10 szt. i 60 monet, co 20 min", new[] { 1, 2, 3, 5 }, 10, 20, 60),
        });
        static object[] candidates;

        public sealed class Run
        {
            public readonly string Build, BuildName, Variant; public readonly CoreMapUnlockSimulationTests.Player Player; public readonly GardenSim Sim; public readonly object Tuning;
            public Run(string build, string buildName, string variant, CoreMapUnlockSimulationTests.Player player, GardenSim sim, object tuning)
            { Build = build; BuildName = buildName; Variant = variant; Player = player; Sim = sim; Tuning = tuning; }
            public CoreTempoTests.Variant TempoVariant => new CoreTempoTests.Variant(Sim.Name, Sim, Player.Reasonable, Player.MaxBeds);
        }

        static GardenSim Simulate(string name, CoreMapUnlockSimulationTests.Player p, string build, object tuning, int startCoins = 120) =>
            new GardenSim(name, p.Strategy, p.Sessions, Days, sales: SimSales.Stall, build: build, stallTuning: tuning, pacePlaces: true, startCoins: startCoins).Run();

        // „Po”: wszystkie profile wersji × gracze #53 z domyślnym strojeniem.
        static Run[] after, sweep, start55;
        public static Run[] After => after ?? (after = CoreMapUnlockSimulationTests.Builds.SelectMany(b => CoreMapUnlockSimulationTests.Players.Select(p =>
            new Run(b.id, b.name, "po", p, Simulate("po, " + b.name + ": " + p.Name, p, b.id, Default), Default))).ToArray());

        // Przegląd kandydatów: plan 1.0 i plan 1.0 + W2, wszyscy gracze.
        public static Run[] Sweep => sweep ?? (sweep = Candidates.SelectMany(t => new[] { ("Plan10", "plan 1.0"), ("PlanW2", "plan 1.0 + W2") }.SelectMany(b =>
            CoreMapUnlockSimulationTests.Players.Select(p => new Run(b.Item1, b.Item2, NameOf(t), p, Simulate(NameOf(t) + ", " + b.Item2 + ": " + p.Name, p, b.Item1, t), t)))).ToArray());

        // Start uszczuplony z draftu PR #55 (12 monet zamiast 120; stokrotka i tak kosztuje 0). Halina i pary jak w #53 — rozbieżności w raporcie.
        public static Run[] Start55 => start55 ?? (start55 = new[] { ("Today", "gra dziś"), ("Plan10", "plan 1.0") }.SelectMany(b =>
            CoreMapUnlockSimulationTests.Players.Where(p => p.Strategy == SimStrategy.Greedy).Select(p =>
                new Run(b.Item1, b.Item2, "start #55", p, Simulate("start #55 (12 monet), " + b.Item2 + ": " + p.Name, p, b.Item1, Default, 12), Default))).ToArray());

        static IEnumerable<Run> AllAfter => After.Concat(Start55);
        static SimRow EndOfDay(GardenSim sim, int day) => CoreTempoTests.EndOfDay(sim, day);
        static IEnumerable<SimMapEvent> Bought(GardenSim sim) => sim.MapEvents.Where(e => e.What == "kupiono");
        // Miejsca liczone do tempa (3 w 7 dniach, 48 h odstępu): bez placu targowego, który otwiera samouczek (Kacper 16.10 23:40 pkt 4).
        static IEnumerable<SimMapEvent> PacedPlaces(GardenSim sim) => Bought(sim).Where(e => (bool)G.Call("GardenMapUnlocks", "Paced", e.Id));
        public static int PlacesInWeekOne(GardenSim sim) => PacedPlaces(sim).Count(e => e.Day <= 7);
        public static long Income(GardenSim sim) => CoreMapUnlockSimulationTests.Income(sim);
        public static double HalinaShare(GardenSim sim) => CoreMapUnlockSimulationTests.HalinaShare(sim);

        // ---------- testy ----------

        [Test]
        public void TunedRunsHaveNoSoftlockAndCoinsBalance()
        {
            foreach (var run in AllAfter.Concat(Sweep))
            {
                var sim = run.Sim;
                Assert.That(sim.Problems, Is.Empty, sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(20)));
                Assert.That(sim.SoftlockMinutes, Is.Zero, sim.Name);
                Assert.That(sim.TutorialDoneMinute, Is.GreaterThanOrEqualTo(0), sim.Name);
                SimRow previous = null;
                foreach (var row in sim.Rows)
                {
                    Assert.That(row.Coins, Is.EqualTo(sim.StartCoins + row.SoldCoins + row.OrderCoins + row.StoryCoins + row.LevelCoins + row.RabbitCoins - row.SeedCoins - row.PairCoins - row.UnlockCoins), sim.Name + ": bilans godz. " + row.Hour);
                    if (previous != null && previous.ActiveMinutes == row.ActiveMinutes)
                        Assert.That((row.Coins, row.MapBought, row.SoldCoins), Is.EqualTo((previous.Coins, previous.MapBought, previous.SoldCoins)), sim.Name + ": offline nic się nie sprzedaje i nie kupuje");
                    previous = row;
                }
            }
        }

        // ---------- logika straganu (GardenStallDemand) ----------

        const double Minute = 60000d, Hour = 3600000d;
        static object Sell(object save, double at, string keep = null, int count = 0) =>
            G.Call("GardenStallDemand", "SellBasket", save, Rules.Lookup(), at, Default, keep, count);
        static int Buyers(object save, double at) => (int)G.Call("GardenStallDemand", "Buyers", save, at, Default);
        static int StallPlaces(object save) => (int)G.Call("GardenStallDemand", "Places", save, Default);
        static void Own(object save, string id, double at)
        {
            G.Call("GardenMapUnlocks", "Ensure", save);
            var purchase = G.New("GardenMapPurchase");
            G.Set(purchase, "id", id); G.Set(purchase, "atMs", at); G.Set(purchase, "coins", GardenSim.Catalog[id].Coins);
            var list = G.Items(G.Get(G.Get(save, "map"), "bought")).ToList(); list.Add(purchase);
            G.Set(G.Get(save, "map"), "bought", G.Arr("GardenMapPurchase", list.ToArray()));
        }
        // Plac targowy odblokowany dawno temu (poza oknem tempa miejsc) — stragan z kolejką klientów.
        static object OpenStall(object save) { Own(save, "stragan", Saves.Now - 1000 * Hour); return save; }
        // Zapis na wskazanym stopniu Mądrości (jak CoreMapUnlockTests.SaveAt).
        static object SaveAt(int level, int coins, int beds = 10)
        {
            var save = Saves.EmptyStart(beds);
            G.Set(save, "wisdom", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points"));
            G.Set(save, "carePoints", 0);
            G.Set(G.Get(save, "progression"), "celebrated", level);
            G.Set(save, "coins", coins);
            Assert.That(Saves.Level(save), Is.EqualTo(level));
            return save;
        }

        [Test]
        public void BuyersWaitUpToTheStallPlacesAndTheManorDoublesThem()
        {
            Assert.That(Places(Default), Is.EqualTo(new[] { 2, 4, 6, 10 }), "house.js: miejsca straganu dla domu L1–L4");
            Assert.That((Lot(Default), G.Get<int>(Default, "budget"), Arrival(Default)), Is.EqualTo((10, 60, 20d)), "wybrane strojenie (SYMULACJA_STRAGAN.md)");
            var save = OpenStall(Saves.EmptyStart());
            double t = Saves.Now;
            Assert.That((StallPlaces(save), Buyers(save, t)), Is.EqualTo((2, 2)), "plac odblokowany: kolejka pełna (house.js: dom L1 = 2 miejsca)");
            Saves.AddCrop(save, "tulip", 30);
            Saves.AddCrop(save, "daisy", 25);
            var sale = Sell(save, t);
            Assert.That((G.Get<bool>(sale, "sold"), G.Get<int>(sale, "coins"), G.Get<int>(sale, "pieces"), G.Get<int>(sale, "lots"), G.Get<int>(sale, "buyersLeft"), G.Get<int>(sale, "leftover")),
                Is.EqualTo((true, 100, 20, 2, 0, 35)), "każdy z 2 klientów kupuje 10 tulipanów po 5 monet");
            Assert.That(Saves.Coins(save), Is.EqualTo(120), "SellBasket nie wypłaca — robi to NativeGarden.Reward");
            Assert.That((Saves.Inventory(save, "tulip"), Saves.Inventory(save, "daisy")), Is.EqualTo((10, 25)));
            Assert.That(G.Get<string>(sale, "message"), Is.EqualTo("Klienci kupili 20 sztuk za 100 monet. W koszyku zostało: 35 szt. Następny klient za ok. 20 min."));
            var empty = Sell(save, t + Minute);
            Assert.That((G.Get<bool>(empty, "sold"), G.Get<bool>(empty, "rejected")), Is.EqualTo((false, false)));
            Assert.That(G.Get<string>(empty, "message"), Is.EqualTo("W kolejce nie ma teraz klientów. Następny przyjdzie za ok. 19 min."));
            Assert.That((Saves.Inventory(save, "tulip"), Saves.Inventory(save, "daisy")), Is.EqualTo((10, 25)), "bez klientów nic nie znika z koszyka");
            Assert.That(new[] { Buyers(save, t + 20 * Minute - 1), Buyers(save, t + 20 * Minute), Buyers(save, t + 40 * Minute), Buyers(save, t + 10 * Hour) }, Is.EqualTo(new[] { 0, 1, 2, 2 }),
                "klient co 20 min, także offline, ale najwyżej pełna kolejka — offline nikt nie płaci");
            Assert.That(Buyers(save, t - Hour), Is.Zero, "cofnięty zegar nie dokłada klientów");
            Own(save, "dom-2", t);
            Assert.That((StallPlaces(save), Buyers(save, t + 10 * Hour)), Is.EqualTo((4, 4)), "Bielony Dworek (dom L2) = kolejka 4 klientów (house.js, arch §8.2)");
            var big = Sell(save, t + 10 * Hour);
            Assert.That((G.Get<int>(big, "lots"), G.Get<int>(big, "coins")), Is.EqualTo((4, 50 + 20 + 20 + 10)), "4 klientów: 10 tulipanów, potem 10, 10 i 5 stokrotek");
            Assert.That(Saves.TotalInventory(save), Is.Zero);
        }

        [Test]
        public void BuyerTakesTheMostValuableLotWithinTenPiecesAndSixtyCoins()
        {
            var save = OpenStall(Saves.EmptyStart());
            double t = Saves.Now;
            Saves.AddCrop(save, "rose", 7);      // 16 monet: do 60 monet = 3 sztuki (48)
            Saves.AddCrop(save, "sunflower", 4); // 22 monety: 2 sztuki (44)
            Saves.AddCrop(save, "tulip", 12);    // 5 monet: 10 sztuk (50)
            Saves.AddCrop(save, "daisy", 30);    // 2 monety: 10 sztuk (20)
            var sale = Sell(save, t);
            Assert.That((G.Get<int>(sale, "coins"), G.Get<int>(sale, "pieces")), Is.EqualTo((50 + 48, 13)), "najpierw najcenniejsze partie: 10 tulipanów, potem 3 róże");
            Assert.That((Saves.Inventory(save, "tulip"), Saves.Inventory(save, "rose"), Saves.Inventory(save, "sunflower")), Is.EqualTo((2, 4, 4)));
            // Jedną sztukę droższą od budżetu klient i tak weźmie (dynia, okazałe plony).
            Assert.That((int)G.CallOn(Default, "Take", 75, 3), Is.EqualTo(1));
            // Odłożone dla Haliny róże zostają w koszyku.
            var reserved = OpenStall(Saves.EmptyStart());
            Saves.AddCrop(reserved, "rose", 7); Saves.AddCrop(reserved, "sunflower", 4);
            var kept = Sell(reserved, t, "rose", 7);
            Assert.That((G.Get<int>(kept, "coins"), Saves.Inventory(reserved, "rose"), Saves.Inventory(reserved, "sunflower")), Is.EqualTo((88, 7, 0)), "2 klientów kupuje po 2 słoneczniki, róże czekają na Halinę");
            // Limit monet: sprzedaż odrzucona, koszyk i kolejka bez zmian.
            var full = OpenStall(Saves.EmptyStart());
            Saves.AddCrop(full, "daisy", 2);
            G.Set(full, "coins", int.MaxValue);
            var rejected = Sell(full, t);
            Assert.That((G.Get<bool>(rejected, "rejected"), Saves.Inventory(full, "daisy"), G.Get<int>(G.Get(full, "stall") ?? G.New("GardenStallSave"), "buyers")), Is.EqualTo((true, 2, -1)));
            Assert.That(G.Get<bool>(Sell(full, double.NaN), "rejected"), Is.True, "zły zegar");
        }

        [Test]
        public void PanelLotNeedsABuyerAndStaysWithinTheLot()
        {
            var save = OpenStall(Saves.EmptyStart());
            double t = Saves.Now;
            var daisy = Rules.Rule("daisy");
            Saves.AddCrop(save, "daisy", 30);
            object Open(int count) => G.Call("GardenStallDemand", "OpenLot", save, daisy, "plain", null, count, t, Default);
            object Confirm() => G.Call("GardenStallDemand", "ConfirmLot", save, Rules.Lookup(), t, Default);
            Assert.That(G.Get<string>(Open(12), "message"), Is.EqualTo("Klient weźmie najwyżej 10 sztuk naraz."));
            Assert.That(G.Get<bool>(Open(10), "ready"), Is.True);
            Assert.That(G.Get<bool>(Confirm(), "committed"), Is.True);
            Assert.That((Saves.Coins(save), Buyers(save, t)), Is.EqualTo((140, 1)), "partia obsłużyła jednego klienta z kolejki");
            Assert.That(G.Get<bool>(Open(10), "ready"), Is.True);
            Assert.That(G.Get<bool>(Confirm(), "committed"), Is.True);
            Assert.That(G.Get<string>(Open(5), "message"), Is.EqualTo("W kolejce nie ma teraz klienta. Następny przyjdzie za ok. 20 min."));
            // Partia otwarta z pominięciem kolejki (stary panel) nie przejdzie bez klienta i nic nie sprzeda.
            Assert.That(G.Get<bool>(G.Call("GardenStall", "OpenLot", save, daisy, "plain", null, 5), "ready"), Is.True);
            var blocked = Confirm();
            Assert.That((G.Get<bool>(blocked, "committed"), Saves.Coins(save), Saves.Inventory(save, "daisy")), Is.EqualTo((false, 160, 10)));
            Assert.That(G.Get<string>(blocked, "message"), Does.EndWith("Nic nie sprzedano."));
            var later = G.Call("GardenStallDemand", "ConfirmLot", save, Rules.Lookup(), t + 20 * Minute, Default);
            Assert.That((G.Get<bool>(later, "committed"), Saves.Coins(save), Buyers(save, t + 20 * Minute)), Is.EqualTo((true, 170, 0)), "po 20 min przyszedł klient");
        }

        [Test]
        public void StallIsAnEarlyUnlockWithASignFromTheStart()
        {
            // Kacper 16.10 22:39: stragan = plac targowy, jedno z pierwszych odblokowań — tabliczka od startu, zakup w pierwszej sesji.
            var save = Saves.EmptyStart();
            G.Set(save, "coins", 12); // start #55
            double t = Saves.Now;
            var today = G.StaticField("GardenMapBuild", "Today");
            var status = G.Call("GardenMapUnlocks", "Status", save, "stragan", today, t);
            Assert.That((G.Get(status, "state").ToString(), G.Get<string>(status, "sign"), G.Get<bool>(status, "affordable")), Is.EqualTo(("Buyable", "10 monet", true)),
                "gra dziś: tabliczka od startu i stać na nią przy starcie #55 (12 monet)");
            Assert.That(G.Get<string>(G.Call("GardenMapUnlocks", "NextGoal", save, today, t), "id"), Is.EqualTo("stragan"), "pierwszy cel Haliny (przed parą 7–8)");
            Assert.That((StallPlaces(save), Buyers(save, t), (string)G.Call("GardenStallDemand", "QueueText", save, t, Default)), Is.EqualTo((0, 0, "Stragan zamknięty")));
            Saves.AddCrop(save, "tulip", 12);
            var closed = Sell(save, t);
            Assert.That((G.Get<bool>(closed, "sold"), G.Get<string>(closed, "message")), Is.EqualTo((false, "Stragan jest jeszcze zamknięty. Odblokuj plac targowy na mapie (10 monet).")));
            Assert.That(G.Get<string>(G.Call("GardenStallDemand", "OpenLot", save, Rules.Rule("tulip"), "plain", null, 5, t, Default), "message"), Does.StartWith("Stragan jest jeszcze zamknięty."));
            Assert.That(G.Get<bool>(G.Call("GardenMapUnlocks", "TryBuy", save, "stragan", today, t), "ok"), Is.True);
            Assert.That((Saves.Coins(save), StallPlaces(save), Buyers(save, t)), Is.EqualTo((2, 2, 2)), "po odblokowaniu kolejka od razu pełna");
            Assert.That((string)G.Call("GardenStallDemand", "QueueText", save, t, Default), Is.EqualTo("W kolejce: 2"));
            Assert.That(G.Get<int>(Sell(save, t), "coins"), Is.EqualTo(60), "12 tulipanów: partia 10 i partia 2");
        }

        [Test]
        public void MarketSquareStaysOutsideThePlacePace()
        {
            // Kacper 16.10 23:40 pkt 4: plac targowy otwiera samouczek — nie liczy się do 3 nowych miejsc w tygodniu, nie zaczyna
            // przerwy 48 h i sam nigdy nie czeka na tempo miejsc (np. starszy zapis z kupionymi miejscami, ale bez placu).
            Assert.That(((bool)G.Call("GardenMapUnlocks", "Paced", "stragan"), (bool)G.Call("GardenMapUnlocks", "Paced", "para-08"), (bool)G.Call("GardenMapUnlocks", "Paced", "szklarnia-1")),
                Is.EqualTo((false, false, true)));
            var plan = G.StaticField("GardenMapBuild", "Plan10");
            double t = Saves.Now;
            var save = SaveAt(5, 5000);
            Assert.That(G.Get<bool>(G.Call("GardenMapUnlocks", "TryBuy", save, "stragan", plan, t), "ok"), Is.True);
            Assert.That(((int)G.Call("GardenMapUnlocks", "PlaceWaitHours", save, t + Minute), (double)G.Call("GardenMapUnlocks", "LastPlaceAtMs", save)), Is.EqualTo((0, 0d)),
                "po placu targowym nie ma przerwy 48 h");
            var greenhouse = G.Call("GardenMapUnlocks", "Status", save, "szklarnia-1", plan, t + Minute);
            Assert.That((G.Get(greenhouse, "state").ToString(), G.Get<string>(greenhouse, "sign")), Is.EqualTo(("Buyable", "420 monet")), "szklarnia od razu po placu");
            Assert.That(G.Get<string>(G.Call("GardenMapUnlocks", "NextGoal", save, plan, t + Minute), "id"), Is.EqualTo("szklarnia-1"));
            // Trzy miejsca w 7 dniach i 4 h po ostatnim: plac i tak do kupienia, a czwarte miejsce czeka tyle samo co bez placu.
            var full = SaveAt(10, 20000);
            var w2 = G.StaticField("GardenMapBuild", "PlanW2");
            Own(full, "szklarnia-1", t); Own(full, "dom-2", t + 48 * Hour); Own(full, "w2-X7-11", t + 96 * Hour);
            var stall = G.Call("GardenMapUnlocks", "Status", full, "stragan", w2, t + 100 * Hour);
            Assert.That((G.Get(stall, "state").ToString(), G.Get<string>(stall, "sign")), Is.EqualTo(("Buyable", "10 monet")), "plac nie czeka na tempo miejsc");
            Assert.That(G.Get<bool>(G.Call("GardenMapUnlocks", "TryBuy", full, "stragan", w2, t + 100 * Hour), "ok"), Is.True);
            Assert.That(G.Get<string>(G.Call("GardenMapUnlocks", "Status", full, "w2-X7-12", w2, t + 144 * Hour), "sign"), Is.EqualTo("Za 24 h"), "plac nie przesuwa czwartego miejsca");
            Assert.That(G.Get(G.Call("GardenMapUnlocks", "Status", full, "w2-X7-12", w2, t + 168 * Hour), "state").ToString(), Is.EqualTo("Buyable"));
        }

        [Test]
        public void QueueServesEveryCustomerAndKeepsHalinasRequest()
        {
            // Kacper 16.10 22:36: stragan sprzedaje każdemu klientowi w kolejce, kolejka obsługiwana automatycznie z koszyka.
            // Plony na bieżącą prośbę Haliny zostają (najtańsze sztuki jej gatunku), jak u gracza w symulacji.
            var save = OpenStall(Saves.EmptyStart());
            double t = Saves.Now;
            var orders = G.New("GardenNeighborOrderState");
            var order = G.New("GardenNeighborOrder");
            G.Set(order, "itemId", "rose"); G.Set(order, "count", 3);
            G.Set(orders, "current", order);
            G.Set(save, "neighborOrders", orders);
            Saves.AddCrop(save, "rose", 7);
            Saves.AddCrop(save, "tulip", 12);
            object Serve(double at) => G.Call("GardenStallDemand", "ServeQueue", save, Rules.Lookup(), at, Default);
            var sale = Serve(t);
            Assert.That((G.Get<int>(sale, "lots"), G.Get<int>(sale, "coins"), G.Get<int>(sale, "buyersLeft")), Is.EqualTo((2, 50 + 48, 0)), "obaj klienci kupili: 10 tulipanów, potem 3 róże");
            Assert.That((Saves.Inventory(save, "rose"), Saves.Inventory(save, "tulip")), Is.EqualTo((4, 2)), "3 róże zostają na prośbę Haliny");
            var later = Serve(t + 40 * Minute);
            Assert.That((G.Get<int>(later, "lots"), G.Get<int>(later, "coins")), Is.EqualTo((2, 10 + 16)), "po 40 min dwóch kolejnych klientów: 2 tulipany i 1 róża ponad prośbę");
            Assert.That(Saves.Inventory(save, "rose"), Is.EqualTo(3));
            Assert.That(G.Get<bool>(Serve(t + 80 * Minute), "sold"), Is.False, "zostały tylko róże dla Haliny — klienci czekają w kolejce");
            Assert.That(Buyers(save, t + 80 * Minute), Is.EqualTo(2));
        }

        // ---------- symulacja: przed / po ----------

        static Run AfterRun(string build, string player) => After.Single(r => r.Build == build && r.Player.Name == player);
        static CoreMapUnlockSimulationTests.Run Before(string build, string player) => CoreMapUnlockSimulationTests.Runs.Single(r => r.Build == build && r.Player.Name == player);
        static CoreMapUnlockSimulationTests.Run Queue(string build, string player) => CoreMapUnlockSimulationTests.Customers.Single(r => r.Build == build && r.Player.Name == player);

        [Test]
        public void StallEndsTheBasketFloodWithoutTheQueueHunger()
        {
            // Nadmiar (#53): sprzedaż całego koszyka. Gracze zachłanni i oszczędni sprzedają co najwyżej połowę dawnej kwoty
            // i kończą tydzień z mniejszą liczbą monet. Rozrzutny jest w tabeli, ale nie w tej regule (wydaje od ręki, inaczej sadzi).
            // Próg pierwotny (e4915e0). W 1cb0ab8 obniżony do 55% (oszczędny 135 min w planie 1.0: 50,04%, bo plac kupiony po samouczku
            // zaczynał przerwę 48 h); od rundy 2 plac otwiera samouczek i jest poza tempem miejsc — oszczędny ma 45,6% (SYMULACJA_STRAGAN.md).
            foreach (var build in new[] { "Today", "Plan10" })
                foreach (var player in CoreMapUnlockSimulationTests.Players.Where(p => p.Strategy != SimStrategy.Spender))
                {
                    var after = AfterRun(build, player.Name).Sim; var before = Before(build, player.Name).Sim;
                    Assert.That(after.SoldCoins, Is.LessThanOrEqualTo(before.SoldCoins / 2), after.Name + ": sprzedaż w tygodniu");
                    Assert.That(EndOfDay(after, 7).Coins, Is.LessThan(EndOfDay(before, 7).Coins), after.Name + ": monety D7");
                }
            // Głód (#53 §5): kolejka #48 trzymała 10–92 monet, bez szklarni i domu, ok. 670 plonów w koszyku.
            foreach (var player in new[] { "rozsądny 90 min", "aktywny 135 min", "30 min dziennie" })
            {
                var after = AfterRun("Plan10", player).Sim; var queue = Queue("Plan10", player).Sim;
                Assert.That(EndOfDay(after, 7).Basket * 2, Is.LessThanOrEqualTo(EndOfDay(queue, 7).Basket), after.Name + ": zalegające plony");
                Assert.That(after.LowCoinMinutes, Is.LessThanOrEqualTo(Math.Max(10, queue.LowCoinMinutes / 10)), after.Name + ": minuty z < 10 monetami");
                Assert.That(Bought(after).Any(e => e.Id == "szklarnia-1"), Is.True, after.Name + ": szklarnia w tygodniu 1");
            }
            // arch §8: dom L2 / szklarnia L1 w zasięgu przy aktywnej grze; szklarnia nie w dniu 1, oba dopiero od stopnia 5.
            foreach (var player in new[] { "rozsądny 90 min", "aktywny 135 min" })
                foreach (string id in new[] { "szklarnia-1", "dom-2" })
                {
                    var bought = Bought(AfterRun("Plan10", player).Sim).FirstOrDefault(e => e.Id == id);
                    Assert.That(bought, Is.Not.Null, player + ": " + id + " w tygodniu 1");
                    Assert.That((bought.Day >= 2, bought.Level >= 5), Is.EqualTo((true, true)), player + ": " + id);
                }
            // Halina zostaje pobocznym przychodem (45 min odpoczynku, nagroda bez zmian) i prosi co najmniej raz dziennie.
            foreach (var run in AllAfter)
            {
                Assert.That(HalinaShare(run.Sim), Is.LessThanOrEqualTo(1 / 3d), run.Sim.Name);
                Assert.That(run.Sim.FulfilledOrders, Is.GreaterThanOrEqualTo(Days), run.Sim.Name);
                Assert.That(run.Sim.HalinaRest, Is.EqualTo(45d), run.Sim.Name);
            }
            // Dom L2 = kolejka 4 klientów: ten sam gracz sprzedaje więcej, gdy może kupić dworek (plan 1.0), niż gdy nie może (gra dziś):
            // co najmniej +25% (próg pierwotny z e4915e0; w 1cb0ab8 obniżony do +15%). Wynik: rozsądny +44%, aktywny +42%.
            foreach (var player in new[] { "rozsądny 90 min", "aktywny 135 min" })
                Assert.That(AfterRun("Plan10", player).Sim.SoldCoins, Is.GreaterThan(AfterRun("Today", player).Sim.SoldCoins * 5 / 4), player + ": dworek dokłada kupców");
        }

        static double WallMinutes(SimMapEvent e)
        {
            var clock = e.Clock.Substring(e.Clock.IndexOf(' ') + 1).Split(':');
            return (e.Day - 1) * 1440d + int.Parse(clock[0], CultureInfo.InvariantCulture) * 60 + int.Parse(clock[1], CultureInfo.InvariantCulture) - 8 * 60;
        }

        [Test]
        public void EveryPlayerOpensTheStallInTheTutorialBeforeBasia()
        {
            // Kacper 16.10 22:39 i 23:40 pkt 7: plac targowy otwiera samouczek — krok „odblokuj plac targowy za 10 monet” przed sprzedażą
            // Basi (GardenTutorial, krok „market”). Każdy gracz kupuje go w dniu 1, w samouczku, przed każdym innym miejscem — także ze startem #55.
            foreach (var run in AllAfter.Concat(Marathons))
            {
                var first = Bought(run.Sim).FirstOrDefault();
                Assert.That(first?.Id, Is.EqualTo("stragan"), run.Sim.Name + ": " + Purchases(run.Sim));
                Assert.That((first.Day, first.ActiveMinute <= run.Sim.TutorialDoneMinute), Is.EqualTo((1, true)),
                    run.Sim.Name + ": " + first.Clock + " (" + first.ActiveMinute + " min gry), samouczek do " + run.Sim.TutorialDoneMinute + " min");
                int market = run.Sim.Events.FindIndex(e => e.Contains("kupiono Plac targowy (stragan) za 10 w samouczku"));
                int basia = run.Sim.Events.FindIndex(e => e.Contains("sprzedaż Basi z samouczka"));
                Assert.That((market >= 0, basia > market), Is.EqualTo((true, true)), run.Sim.Name + ": plac przed sprzedażą Basi\n" + string.Join("\n", run.Sim.Events.Take(12)));
                Assert.That(run.Sim.MapEvents.Any(e => e.Id == "stragan" && e.What == "oferta"), Is.False, run.Sim.Name + ": plac otwiera samouczek, nie cel Haliny");
            }
        }

        [Test]
        public void WeekOneHasAtMostThreeNewPlacesTwoDaysApart()
        {
            // Kacper 16.10: „2–3 nowe rzeczy w tygodniu 1”. #53: aktywny gracz w planie W2 kupił 8 miejsc (szklarnia, dom, 6 działek).
            Assert.That(PlacesInWeekOne(Before("PlanW2", "aktywny 135 min").Sim), Is.GreaterThan(3), "przed: problem z #53");
            double gap = (double)G.StaticField("GardenMapUnlocks", "PlaceGapHours") * 60;
            foreach (var run in AllAfter)
            {
                // Plac targowy (samouczek) nie liczy się do 3 miejsc i nie zaczyna przerwy 48 h (Kacper 16.10 23:40 pkt 4).
                var bought = PacedPlaces(run.Sim).ToList();
                Assert.That(PlacesInWeekOne(run.Sim), Is.LessThanOrEqualTo(3), run.Sim.Name + ": " + Purchases(run.Sim));
                for (int i = 1; i < bought.Count; i++)
                    Assert.That(WallMinutes(bought[i]) - WallMinutes(bought[i - 1]), Is.GreaterThanOrEqualTo(gap), run.Sim.Name + ": " + bought[i].Id + " za szybko po " + bought[i - 1].Id);
            }
        }

        // Maratończyk w planie 1.0 + W2 (najwięcej miejsc do kupienia), 14 dni. Stopień 5 ma już w dniu 1, więc sama przerwa 48 h
        // dawała mu 4 miejsca w tygodniu 1 (dzień 1, 3, 5, 7 — przebieg kontrolny na kodzie 53118f9, SYMULACJA_STRAGAN.md §6).
        public static readonly (string name, SimSession[] sessions)[] MarathonPlayers =
        {
            ("maraton 6 h dziennie", new[] { new SimSession(8, 120), new SimSession(13, 120), new SimSession(19, 120) }),
            ("maraton 8 h dziennie", new[] { new SimSession(8, 240), new SimSession(16, 240) }),
        };
        public const int MarathonDays = 14;
        static Run[] marathons;
        public static Run[] Marathons => marathons ?? (marathons = MarathonPlayers.Select(m =>
        {
            var player = new CoreMapUnlockSimulationTests.Player(m.name, SimStrategy.Greedy, m.sessions, false, CoreTempoTests.Week1MaxBeds + 2);
            return new Run("PlanW2", "plan 1.0 + W2", "maraton", player, new GardenSim("maraton, plan 1.0 + W2: " + m.name, player.Strategy, player.Sessions, MarathonDays,
                sales: SimSales.Stall, build: "PlanW2", pacePlaces: true).Run(), Default);
        }).ToArray());
        // Najwięcej miejsc kupionych w dowolnych 7 dniach zegara.
        public static int MostPlacesInSevenDays(GardenSim sim)
        {
            var at = PacedPlaces(sim).Select(WallMinutes).ToList();
            return at.Count == 0 ? 0 : at.Max(start => at.Count(m => m >= start && m < start + 7 * 1440d));
        }

        [Test]
        public void FourthPlaceWaitsUntilTheOldestOfThreeIsAWeekOld()
        {
            Assert.That(((int)G.StaticField("GardenMapUnlocks", "PlacesPerWeek"), (double)G.StaticField("GardenMapUnlocks", "WeekHours")), Is.EqualTo((3, 168d)));
            var save = SaveAt(10, 20000);
            var w2 = G.StaticField("GardenMapBuild", "PlanW2");
            double t = Saves.Now;
            object At(string id, double at) => G.Call("GardenMapUnlocks", "Status", save, id, w2, at);
            Own(save, "szklarnia-1", t);
            Own(save, "dom-2", t + 48 * Hour);
            Assert.That((G.Get<string>(At("w2-X7-11", t + 50 * Hour), "sign"), G.Get<string>(At("w2-X7-11", t + 50 * Hour), "reason")),
                Is.EqualTo(("Za 46 h", "Targ: ogród urządza jeszcze poprzednie miejsce. Kolejne miejsce za ok. 46 h.")), "dwa miejsca: zwykła przerwa 48 h");
            Own(save, "w2-X7-11", t + 96 * Hour);
            // Trzy miejsca w 7 dniach: czwarte dopiero tydzień po pierwszym z nich (nie 48 h po trzecim).
            Assert.That((G.Get<string>(At("w2-X7-12", t + 144 * Hour), "sign"), G.Get<string>(At("w2-X7-12", t + 144 * Hour), "reason")),
                Is.EqualTo(("Za 24 h", "Działka pod stodołę: w ostatnich 7 dniach ogród dostał już 3 nowe miejsca. Kolejne miejsce za ok. 24 h.")));
            Assert.That(G.Get<string>(At("w2-X7-12", t + 100 * Hour), "sign"), Is.EqualTo("Za 68 h"));
            Assert.That(G.Get(At("w2-X7-12", t + 168 * Hour - 1), "state").ToString(), Is.EqualTo("Locked"));
            Assert.That(G.Get(At("w2-X7-12", t + 168 * Hour), "state").ToString(), Is.EqualTo("Buyable"), "tydzień po pierwszym z trzech miejsc");
            Assert.That(G.Get<string>(At("w2-X7-12", t - 1000 * Hour), "sign"), Is.EqualTo("Za 72 h"), "cofnięty zegar: najwyżej tyle, ile od ostatniego zakupu");
            Assert.That(G.Get(G.Call("GardenMapUnlocks", "Status", save, "w2-X7-12", w2), "state").ToString(), Is.EqualTo("Buyable"), "bez zegara: sam katalog");
            Own(save, "w2-X7-12", t + 168 * Hour);
            Assert.That(G.Get<string>(At("w2-X7-09", t + 200 * Hour), "sign"), Is.EqualTo("Za 16 h"), "piąte: 7 dni po drugim miejscu = 48 h po czwartym");
        }

        [Test]
        public void MarathonPlayersGetAtMostThreePlacesInAnySevenDays()
        {
            foreach (var run in Marathons)
            {
                var sim = run.Sim;
                Assert.That((sim.Problems.Count, sim.SoftlockMinutes), Is.EqualTo((0, 0)), sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(5)));
                Assert.That(CoreTempoTests.DayOf(sim, "level5"), Is.EqualTo(1), sim.Name + ": stopień 5 już w dniu 1 — przypadek, którego nie trzymała sama przerwa 48 h");
                Assert.That(PlacesInWeekOne(sim), Is.EqualTo(3), sim.Name + ": " + Purchases(sim));
                Assert.That(MostPlacesInSevenDays(sim), Is.EqualTo(3), sim.Name + ": " + Purchases(sim));
                var at = PacedPlaces(sim).Select(WallMinutes).ToList();
                for (int i = 1; i < at.Count; i++) Assert.That(at[i] - at[i - 1], Is.GreaterThanOrEqualTo(48 * 60d), sim.Name + ": " + Purchases(sim));
                Assert.That(PacedPlaces(sim).Count(e => e.Day > 7), Is.GreaterThanOrEqualTo(2), sim.Name + ": w tygodniu 2 kolejne miejsca dalej przychodzą");
            }
        }

        [Test]
        public void HalinaShowsOneGoalAtATimeWithTheTenMinutePause()
        {
            // Zasada z #53 zostaje: jeden cel, oferta miejsca najwcześniej 10 min po poprzedniej nowości (bez awansów).
            int pause = (int)G.StaticField("GardenMapUnlocks", "GoalPauseMinutes");
            Assert.That(pause, Is.EqualTo(10));
            foreach (var run in AllAfter)
            {
                var paced = run.Sim.Novelties.Where(n => n.Kind != "poziom").ToList();
                for (int i = 1; i < paced.Count; i++)
                    // Plac targowy otwiera samouczek (tabliczka od startu), nie Halina — bez przerwy jednego celu.
                    if (paced[i].Kind == "miejsce" && paced[i].Id != "stragan")
                        Assert.That(paced[i].ActiveMinute - paced[i - 1].ActiveMinute, Is.GreaterThanOrEqualTo(pause), run.Sim.Name + ": " + paced[i].Id + " zaraz po " + paced[i - 1].Kind + " " + paced[i - 1].Id);
                // Halina proponuje jedno miejsce naraz: kolejna oferta dopiero po zakupie poprzedniej.
                string open = null;
                foreach (var e in run.Sim.MapEvents.Where(e => e.What == "oferta" || e.What == "kupiono"))
                {
                    if (e.What == "oferta") { Assert.That(open == null || open == e.Id, Is.True, run.Sim.Name + ": druga oferta " + e.Id + " przed zakupem " + open); open = e.Id; }
                    else if (e.Id == open) open = null;
                }
            }
            // Z zegarem (NativeGarden.MapGoal): po zakupie szklarni dworek czeka 48 h jako jeden cel „Za N h”.
            var save = OpenStall(SaveAt(5, 5000));
            var plan = G.StaticField("GardenMapBuild", "Plan10");
            double t = Saves.Now;
            string Goal(double at) { var goal = G.Call("GardenMapUnlocks", "NextGoal", save, plan, at); return G.Get<string>(goal, "id") + ":" + G.Get(goal, "state") + ":" + G.Get<string>(goal, "sign"); }
            Assert.That(Goal(t), Is.EqualTo("szklarnia-1:Buyable:420 monet"));
            Assert.That(G.Get<bool>(G.Call("GardenMapUnlocks", "TryBuy", save, "szklarnia-1", plan, t), "ok"), Is.True);
            Assert.That(Goal(t + Hour), Is.EqualTo("dom-2:Locked:Za 47 h"));
            Assert.That(G.Get<string>(G.Call("GardenMapUnlocks", "Status", save, "dom-2", plan, t + Hour), "reason"), Does.Contain("Kolejne miejsce za ok. 47 h"));
            Assert.That(Goal(t + 48 * Hour), Is.EqualTo("dom-2:Buyable:400 monet"));
            Assert.That(G.Get(G.Call("GardenMapUnlocks", "NextGoal", save, plan), "state").ToString(), Is.EqualTo("Buyable"), "bez zegara: sam katalog (testy i eksport W2)");
            Assert.That(Goal(t - 1000 * Hour), Is.EqualTo("dom-2:Locked:Za 48 h"), "cofnięty zegar nie wydłuża czekania ponad jeden okres");
        }

        [Test]
        public void TempoGuardHoldsWithTheTunedStall()
        {
            // Strażnik tempa #48 (CoreTempoTests.Violations) na wszystkich przebiegach po strojeniu.
            // Wyjątek: rozrzutny 135 min — w 65. min gry jeden zbiór kilku stokrotek naraz przekracza dwa progi zbiorów
            // (szczypiorek 16, ogórek 20) w tej samej chwili, w której stopień 3 odkrywa miętę i koper. To 4 gatunki naraz z progów T24,
            // bez pary i bez miejsca. Opis i pytanie: Docs/Tests/SYMULACJA_STRAGAN.md §6.
            // Od 16.10 22:50 (plac targowy jako odblokowanie, start #55) ten sam zbieg ma też gracz 30 min ze startem 12 monet
            // (D2 09:00 po nocy: szczypiorek, ogórek, mięta, koper). Dopuszczony jest tylko ten jeden zestaw 4 gatunków.
            var known4 = new[] { "chives", "cucumber", "dill", "mint" };
            var problems = AllAfter.SelectMany(run => CoreTempoTests.Violations(run.TempoVariant)).ToList();
            var known = problems.Where(p => p.EndsWith(": 4 nowości naraz (cel ≤ 3)", StringComparison.Ordinal)).ToList();
            foreach (var run in AllAfter)
            {
                var bursts = run.Sim.Novelties.Where(n => n.Kind != "poziom" && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Where(g => g.Count() > CoreTempoTests.MaxNoveltiesAtOnce).ToList();
                foreach (var burst in bursts)
                    Assert.That((burst.All(n => n.Kind == "gatunek"), string.Join(",", burst.Select(n => n.Id).OrderBy(id => id, StringComparer.Ordinal))), Is.EqualTo((true, string.Join(",", known4))),
                        run.Sim.Name + ": " + string.Join(", ", burst.Select(n => n.Kind + " " + n.Id)));
            }
            Assert.That(problems.Except(known), Is.Empty, string.Join("\n", problems.Except(known)));
            // Rozsądny gracz ma pełny rytm planu (8–14 chwil do 180 min, poziom 5 w dniach 2–4, 8–10 rabat) we wszystkich profilach.
            foreach (var run in AllAfter.Where(r => r.Player.Reasonable)) Assert.That(CoreTempoTests.Violations(run.TempoVariant), Is.Empty, run.Sim.Name);
        }

        [Test]
        public void StallSaleCountsForTheSecondChapterInTheSimulator()
        {
            // T14 w symulatorze (odwzorowanie NativeGarden.SellInventory i ConfirmStallOffer): sprzedaż straganu zapisuje „sell”.
            var sim = new GardenSim("T14 sell", SimStrategy.Greedy, CoreTempoTests.Reasonable, sales: SimSales.Stall);
            OpenStall(sim.Save);
            var story = G.New("GardenStoryState");
            G.Set(story, "chapter", 1);
            G.Set(sim.Save, "story", story);
            Assert.That(GardenSim.Book.chapters[1].id, Is.EqualTo("first_coins"));
            int sellTask = Array.FindIndex(GardenSim.Book.chapters[1].tasks, task => task.kind == "sell");
            Saves.AddCrop(sim.Save, "tulip", 12);
            Assert.That(sim.Sell(null, 0), Is.EqualTo(60));
            Assert.That(((int[])G.Get(story, "progress"))[sellTask], Is.EqualTo(60), "rozdział 2: „sprzedaj za 60 monet” — 12 tulipanów, 2 klientów");
        }

        // ---------- kilka seedów (odporność wyboru; nie pełny odbiór T24) ----------

        public static readonly uint[] Seeds = { 31051987, 7, 101, 2026, 4242, 99991 };
        static (uint seed, string player, GardenSim before, GardenSim after)[] seeded;
        public static (uint seed, string player, GardenSim before, GardenSim after)[] Seeded => seeded ?? (seeded = Seeds.SelectMany(seed =>
            CoreMapUnlockSimulationTests.Players.Where(p => p.Strategy == SimStrategy.Greedy && p.Name != "1 h dziennie").Select(p => (seed, p.Name,
                new GardenSim("seed " + seed + ", przed: " + p.Name, p.Strategy, p.Sessions, Days, build: "Plan10", seed: seed).Run(),
                new GardenSim("seed " + seed + ", po: " + p.Name, p.Strategy, p.Sessions, Days, sales: SimSales.Stall, build: "Plan10", pacePlaces: true, seed: seed).Run())))
            .ToArray());

        [Test]
        public void OtherSeedsKeepTheWeekOneShape()
        {
            foreach (var run in Seeded)
            {
                var after = run.after;
                Assert.That((after.Problems.Count, after.SoftlockMinutes), Is.EqualTo((0, 0)), after.Name + ":\n" + string.Join("\n", after.Problems.Take(5)));
                Assert.That(after.SoldCoins * 2, Is.LessThanOrEqualTo(run.before.SoldCoins), after.Name + ": sprzedaż najwyżej połowa koszyka");
                Assert.That(PlacesInWeekOne(after), Is.LessThanOrEqualTo(3), after.Name);
                Assert.That(Bought(after).Any(e => e.Id == "szklarnia-1"), Is.True, after.Name + ": szklarnia w tygodniu 1");
                if (run.player != "30 min dziennie") Assert.That(Bought(after).Any(e => e.Id == "dom-2"), Is.True, after.Name + ": dworek w tygodniu 1");
                Assert.That(HalinaShare(after), Is.LessThanOrEqualTo(1 / 3d), after.Name);
                // Strażnik tempa #48: na innych seedach rozsądny gracz ma 7 chwil z nowością do 180 min (cel 8–14) — granica opisana
                // w SYMULACJA_STRAGAN.md §6 (przegląd 8 kandydatów × 6 seedów: każdy ma seedy z 7 chwilami). Nic poza tym jednym naruszeniem.
                bool reasonable = run.player.StartsWith("rozsądny", StringComparison.Ordinal);
                var tempo = CoreTempoTests.Violations(new CoreTempoTests.Variant(after.Name, after, reasonable, run.player.Contains("135") ? CoreTempoTests.Week1MaxBeds + 2 : CoreTempoTests.Week1MaxBeds));
                Assert.That(tempo.Where(v => !(reasonable && v.EndsWith(": 7 chwil z nowością do 180 min gry (cel 8–14)", StringComparison.Ordinal))), Is.Empty, after.Name);
                if (reasonable) Assert.That(CoreTempoTests.DayOf(after, "level5"), Is.EqualTo(3), after.Name + ": stopień 5 w dniu 3 (plan: „w okolicy dnia 3”)");
            }
        }

        [Test]
        public void WritesTheStallReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-stragan.csv"), Csv(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-stragan-tabele.md"), Report(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-stragan-tabele.md")), Is.True);
        }

        // ---------- raport ----------

        static string Days4(GardenSim sim, Func<SimRow, int> value) => string.Join(" / ", new[] { 1, 3, 5, 7 }.Select(d => value(EndOfDay(sim, d))));
        static string Purchases(GardenSim sim) { var b = Bought(sim).Select(e => e.Id + " D" + e.Day).ToArray(); return b.Length == 0 ? "—" : string.Join(", ", b); }
        static string Pct(double value) => (100 * value).ToString("0", CultureInfo.InvariantCulture) + "%";

        public static string Row(string label, string build, string player, GardenSim sim)
        {
            var violations = CoreTempoTests.Violations(new CoreTempoTests.Variant(sim.Name, sim, player.StartsWith("rozsądny", StringComparison.Ordinal), player.Contains("135") ? CoreTempoTests.Week1MaxBeds + 2 : CoreTempoTests.Week1MaxBeds));
            return "| " + label + " | " + build + " | " + player + " | " + Days4(sim, r => r.Coins) + " | " + EndOfDay(sim, 3).IdleCoins + " / " + EndOfDay(sim, 7).IdleCoins
                + " | " + sim.SoldCoins + " (" + sim.StallPieces + " szt. / " + sim.StallLots + " partii) | " + Purchases(sim) + " | " + PlacesInWeekOne(sim) + " | " + EndOfDay(sim, 7).Basket + " / " + sim.MaxBasket
                + " | " + sim.FulfilledOrders + " / " + sim.OrderCoins + " / " + Pct(HalinaShare(sim)) + " | " + sim.LowCoinMinutes + " | " + EndOfDay(sim, 7).Level + " / " + EndOfDay(sim, 7).Beds
                + " | " + sim.SoftlockMinutes + " | " + CoreTempoTests.DayOf(sim, "level5") + " | " + sim.SeedCoins + " | " + string.Join(", ", sim.PlantedBySpecies.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + " " + x.Value)) + " | " + (violations.Count == 0 ? "brak" : string.Join("; ", violations)) + " |";
        }

        const string Header = "| Wariant | Profil | Gracz | Monety D1/D3/D5/D7 | Bez celu D3/D7 | Sprzedaż (tydz.) | Zakupy (dzień) | Miejsca w tyg. 1 | Koszyk D7 / maks. | Halina: prośby / monety / udział | Min. < 10 monet | Stopień / rabaty D7 | Softlock (min) | Poziom 5 (dzień) | Nasiona (monety) | Najczęściej sadzone | Naruszenia tempa |\n|---|---|---|---|---|---:|---|---:|---|---|---:|---|---:|---:|---:|---|---|\n";

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("## Przegląd kandydatów (plan 1.0 i plan 1.0 + W2)\n\n").Append(Header);
            foreach (var run in Sweep) md.Append(Row(run.Variant, run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Po strojeniu — wszystkie profile (" + NameOf(Default) + ")\n\n").Append(Header);
            foreach (var run in After) md.Append(Row("po", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Przed — #53 (koszyk bez limitu) i kolejka klientek #48\n\n").Append(Header);
            foreach (var run in CoreMapUnlockSimulationTests.Runs) md.Append(Row("przed: koszyk", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            foreach (var run in CoreMapUnlockSimulationTests.Customers) md.Append(Row("przed: klientki #48", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Start uszczuplony z PR #55 (12 monet)\n\n").Append(Header);
            foreach (var run in Start55) md.Append(Row("start #55", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Maraton 6–8 h dziennie (plan 1.0 + W2, " + MarathonDays + " dni)\n\n| Gracz | Poziom 5 (dzień) | Zakupy (dzień) | Miejsca w tyg. 1 | Najwięcej w 7 dniach | Monety D7 / D14 | Sprzedaż (" + MarathonDays + " dni) | Koszyk D14 | Softlock (min) |\n|---|---:|---|---:|---:|---|---:|---:|---:|\n");
            foreach (var run in Marathons)
                md.Append("| " + run.Player.Name + " | " + CoreTempoTests.DayOf(run.Sim, "level5") + " | " + Purchases(run.Sim) + " | " + PlacesInWeekOne(run.Sim) + " | " + MostPlacesInSevenDays(run.Sim)
                    + " | " + EndOfDay(run.Sim, 7).Coins + " / " + EndOfDay(run.Sim, MarathonDays).Coins + " | " + run.Sim.SoldCoins + " | " + EndOfDay(run.Sim, MarathonDays).Basket + " | " + run.Sim.SoftlockMinutes + " |\n");
            md.Append("\n## Inne seedy (plan 1.0): przed → po\n\n| Seed | Gracz | Monety D3: przed → po | Monety D7: przed → po | Sprzedaż w tyg.: przed → po | Zakupy po (dzień) | Koszyk D7 po | Chwile z nowością do 180 min: przed → po | Naruszenia tempa po |\n|---:|---|---|---|---|---|---:|---|---|\n");
            foreach (var run in Seeded)
            {
                var violations = CoreTempoTests.Violations(new CoreTempoTests.Variant(run.after.Name, run.after, run.player.StartsWith("rozsądny", StringComparison.Ordinal), run.player.Contains("135") ? CoreTempoTests.Week1MaxBeds + 2 : CoreTempoTests.Week1MaxBeds));
                md.Append("| " + run.seed + " | " + run.player + " | " + EndOfDay(run.before, 3).Coins + " → " + EndOfDay(run.after, 3).Coins + " | " + EndOfDay(run.before, 7).Coins + " → " + EndOfDay(run.after, 7).Coins
                    + " | " + run.before.SoldCoins + " → " + run.after.SoldCoins + " | " + Purchases(run.after) + " | " + EndOfDay(run.after, 7).Basket
                    + " | " + CoreTempoTests.Moments(run.before, run.before.TutorialDoneMinute, CoreTempoTests.FirstHours).Length + " → " + CoreTempoTests.Moments(run.after, run.after.TutorialDoneMinute, CoreTempoTests.FirstHours).Length + " | " + (violations.Count == 0 ? "brak" : string.Join("; ", violations.Select(v => v.Substring(v.IndexOf(": ", StringComparison.Ordinal) + 2)))) + " |\n");
            }
            md.Append("\n## Inne seedy: nowości rozsądnego gracza do 180 min (przed / po)\n\n");
            foreach (var run in Seeded.Where(r => r.player.StartsWith("rozsądny", StringComparison.Ordinal)))
                foreach (var sim in new[] { run.before, run.after })
                {
                    int start = sim.TutorialDoneMinute;
                    md.Append("- " + sim.Name + " (" + CoreTempoTests.Moments(sim, start, CoreTempoTests.FirstHours).Length + " chwil): "
                        + string.Join("; ", sim.Novelties.Where(n => n.ActiveMinute > start && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Select(g => g.Key + ": " + string.Join(", ", g.Select(n => n.Kind + " " + n.Id))))).Append('\n');
                }
            md.Append("\n## Chwile z 3+ nowościami (bez awansów) do 180 min gry\n\n");
            foreach (var run in AllAfter.Concat(Sweep))
                foreach (var group in run.Sim.Novelties.Where(n => n.Kind != "poziom" && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Where(g => g.Count() >= 3))
                    md.Append("- " + run.Sim.Name + ": " + group.Key + " min (" + group.First().Clock + "): " + string.Join(", ", group.Select(n => n.Kind + " " + n.Id)) + "\n");
            md.Append("\n## Nowości rozsądnego gracza do 180 min gry (plan 1.0)\n\n");
            foreach (var run in Sweep.Concat(After).Where(r => r.Build == "Plan10" && r.Player.Reasonable))
            {
                int start = run.Sim.TutorialDoneMinute;
                md.Append("- " + run.Sim.Name + " (" + CoreTempoTests.Moments(run.Sim, start, CoreTempoTests.FirstHours).Length + " chwil): "
                    + string.Join("; ", run.Sim.Novelties.Where(n => n.ActiveMinute > start && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Select(g => g.Key + ": " + string.Join(", ", g.Select(n => n.Kind + " " + n.Id))))).Append('\n');
            }
            md.Append("\n## Zdarzenia mapy — po strojeniu\n");
            foreach (var run in AllAfter)
            {
                md.Append("\n### " + run.Sim.Name + "\n\n");
                var events = run.Sim.MapEvents.Where(e => e.What == "kupiono" || e.What == "oferta").ToList();
                if (events.Count == 0) md.Append("- brak zakupów miejsc\n");
                foreach (var e in events) md.Append("- " + e.Clock + " (" + e.ActiveMinute + " min gry, stopień " + e.Level + ", monety " + e.Coins + "): " + (e.What == "kupiono" ? "kupiono " : "Halina proponuje ") + e.Id + "\n");
            }
            return md.ToString();
        }

        public static string Csv()
        {
            var text = new StringBuilder("wariant;profil_wersji;gracz;dzien;minuty_gry;monety;bez_celu;sprzedaz_monet;prosby_haliny;monety_halina;koszyk;poziom;rabaty;kupione_miejsca;wydane_na_miejsca;cel_haliny\n");
            foreach (var run in AllAfter.Concat(Sweep))
                for (int day = 1; day <= Days; day++)
                {
                    var r = EndOfDay(run.Sim, day);
                    text.Append(string.Join(";", run.Variant, run.BuildName, run.Player.Name, day, r.ActiveMinutes, r.Coins, r.IdleCoins, r.SoldCoins, r.Orders, r.OrderCoins, r.Basket, r.Level, r.Beds, r.MapBought, r.UnlockCoins, r.Goal)).Append('\n');
                }
            return text.ToString();
        }
    }
}
