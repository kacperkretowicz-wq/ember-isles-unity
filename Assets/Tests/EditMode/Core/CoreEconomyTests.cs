using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Ekonomia: cena z cennika, sprzedaż partii raz, brak dublowania plonów, brak ujemnych stanów.
    public class CoreEconomyTests
    {
        static readonly string[] Qualities = { "weak", "plain", "fine", "grand" };
        static readonly double[] Multipliers = { .6, 1, 1.3, 1.7 };

        static object Result(object result, string field) => G.Get(result, field);
        static bool Flag(object result, string field) => G.Get<bool>(result, field);

        static object Ripe(object save, int bed, string species)
        {
            var plant = Saves.PlantAt(save, bed);
            G.Set(plant, "species", species);
            G.Call("GardenHarvestState", "Begin", save, plant, Saves.Now, false);
            G.Set(plant, "planted", true);
            G.Set(plant, "growth", 1f);
            G.Set(plant, "moisture", 50f);
            return plant;
        }

        [Test]
        public void UnitPriceIsCatalogPriceTimesQualityRounded()
        {
            foreach (var pair in Rules.All)
            {
                int basePrice = G.Get<int>(pair.Value, "productPrice");
                for (int q = 0; q < Qualities.Length; q++)
                {
                    int expected = (int)Math.Max(1, Math.Floor(basePrice * Multipliers[q] + .5));
                    Assert.That((double)G.Call("GardenCultivationRules", "ItemUnitPrice", (double)basePrice, Qualities[q], 1d), Is.EqualTo(expected), pair.Key + " " + Qualities[q]);
                    Assert.That((int)G.Call("GardenStall", "CatalogUnit", pair.Value, Qualities[q]), Is.EqualTo(expected), "stragan liczy tym samym kalkulatorem");
                    var lot = G.New("GardenCropLot"); G.Set(lot, "quality", Qualities[q]); G.Set(lot, "count", 1);
                    Assert.That((int)G.Call("GardenCropInventory", "UnitPrice", pair.Value, lot), Is.EqualTo(expected), "koszyk liczy tym samym kalkulatorem");
                }
            }
            Assert.That((int)G.Call("GardenStall", "CatalogUnit", Rules.Rule("daisy"), "plain"), Is.EqualTo(2), "T14: zwykła stokrotka = 2 monety, nie 150/300 z planszy");
        }

        [Test]
        public void StallSellsTheChosenLotOnceAtCatalogPrice()
        {
            var save = Saves.EmptyStart();
            Saves.AddCrop(save, "daisy", 3, "fine");
            Saves.AddCrop(save, "daisy", 2, "plain");
            int coins = Saves.Coins(save);
            var rules = Rules.Lookup();

            var open = G.Call("GardenStall", "OpenLot", save, Rules.Rule("daisy"), "fine", null, 2);
            Assert.That(Flag(open, "ready"), Is.True, (string)Result(open, "message"));
            Assert.That(G.Get<int>(open, "coins"), Is.EqualTo(6), "2 × ładna stokrotka (3)");
            Assert.That(Saves.Coins(save), Is.EqualTo(coins), "otwarcie oferty nic nie płaci");

            var paid = G.Call("GardenStall", "ConfirmPending", save, rules, Saves.Now);
            Assert.That(Flag(paid, "committed"), Is.True);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 6));
            Assert.That((int)G.Call("GardenCropInventory", "Count", save, G.New("GardenCropSelection", "daisy", "fine", null)), Is.EqualTo(1));
            Assert.That((int)G.Call("GardenCropInventory", "Count", save, G.New("GardenCropSelection", "daisy", "plain", null)), Is.EqualTo(2), "inna partia zostaje");

            var again = G.Call("GardenStall", "ConfirmPending", save, rules, Saves.Now);
            Assert.That(Flag(again, "committed"), Is.False, "drugie dotknięcie nie sprzedaje drugi raz");
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 6));

            G.Call("GardenStall", "OpenLot", save, Rules.Rule("daisy"), "plain", null, 2);
            var cancel = G.Call("GardenStall", "CancelPending", save);
            Assert.That(Flag(cancel, "changed"), Is.True);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 6), "anulowanie nie płaci");
            Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(3), "anulowanie nie zabiera plonu");
            var late = G.Call("GardenStall", "ConfirmPending", save, rules, Saves.Now);
            Assert.That(Flag(late, "committed"), Is.False, "po anulowaniu nie ma czego potwierdzić");
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 6));
        }

        [Test]
        public void StallRefusesMissingLotsSeedsAndOverflow()
        {
            var save = Saves.EmptyStart();
            var stock = Saves.Stock(save, "rose", true);
            G.Set(stock, "seeds", 5);
            var seedsOnly = G.Call("GardenStall", "OpenLot", save, Rules.Rule("rose"), "plain", null, 1);
            Assert.That(Flag(seedsOnly, "rejected"), Is.True, "nasion nie da się sprzedać");
            Assert.That(Saves.Seeds(save, "rose"), Is.EqualTo(5));
            Assert.That(G.Items(G.Call("GardenCropInventory", "Choices", save, Rules.Rule("rose"))), Is.Empty, "koszyk nie proponuje nasion do sprzedaży");

            Saves.AddCrop(save, "rose", 2);
            var tooMany = G.Call("GardenStall", "OpenLot", save, Rules.Rule("rose"), "plain", null, 3);
            Assert.That(Flag(tooMany, "rejected"), Is.True);

            G.Set(save, "coins", int.MaxValue - 10);
            var overflow = G.Call("GardenStall", "OpenLot", save, Rules.Rule("rose"), "plain", null, 2);
            Assert.That(Flag(overflow, "rejected"), Is.True, "32 monety przekroczyłyby int.MaxValue");
            Assert.That(Saves.Coins(save), Is.EqualTo(int.MaxValue - 10));
            Assert.That(Saves.Inventory(save, "rose"), Is.EqualTo(2));
        }

        [Test]
        public void TutorialSaleToBasiaPaysOnlyOnce()
        {
            var save = Saves.EmptyStart();
            var tutorial = G.Get(save, "tutorial");
            G.Set(tutorial, "step", "sell");
            Saves.AddCrop(save, "daisy", 1);
            var rules = Rules.Lookup();
            int coins = Saves.Coins(save);
            Assert.That((bool)G.Call("GardenTutorial", "PrepareCustomer", save, rules, Saves.Now), Is.True);
            var offer = G.Call("GardenStall", "PrepareTutorialOffer", save, rules, Saves.Now);
            Assert.That(G.Get<int>(offer, "coins"), Is.EqualTo(2));
            var paid = G.Call("GardenStall", "ConfirmPending", save, rules, Saves.Now);
            Assert.That(Flag(paid, "committed"), Is.True);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 2));
            Assert.That(G.Get<bool>(tutorial, "saleClaimed"), Is.True);
            Assert.That(G.Get<string>(tutorial, "step"), Is.EqualTo("done"));

            // Kolejna stokrotka i ponowna próba odebrania nagrody samouczka.
            Saves.AddCrop(save, "daisy", 1);
            G.Set(tutorial, "step", "sell");
            G.Set(tutorial, "customerWaiting", true);
            var replay = G.Call("GardenStall", "PrepareTutorialOffer", save, rules, Saves.Now);
            Assert.That(Flag(replay, "rejected"), Is.True, "saleClaimed blokuje drugą nagrodę");
            G.Call("GardenStall", "ConfirmPending", save, rules, Saves.Now);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 2));
            Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(1));
        }

        [Test]
        public void HarvestCountsOncePerCropCycle()
        {
            var save = Saves.EmptyStart();
            Ripe(save, 1, "daisy");
            var first = Saves.Accept(save, 1, "harvest", "zbior-1");
            Assert.That(Flag(first, "committed"), Is.True);
            int crops = G.Get<int>(first, "itemDelta");
            Assert.That(crops, Is.InRange(1, 2), "stokrotka: plon 1–2");
            Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(crops));
            Assert.That(G.Get<int>(save, "harvests"), Is.EqualTo(1));
            Assert.That(G.Get<bool>(Saves.PlantAt(save, 1), "planted"), Is.False, "roślina jednoroczna zostawia pustą rabatę");

            foreach (string operation in new[] { "zbior-1", "zbior-2", null })
            {
                var replay = Saves.Accept(save, 1, "harvest", operation);
                Assert.That(Flag(replay, "committed"), Is.False, "powtórka " + (operation ?? "bez id"));
                Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(crops));
                Assert.That(G.Get<int>(save, "harvests"), Is.EqualTo(1));
            }
        }

        [Test]
        public void UnripeHarvestChangesNothingAndLeavesTheIdFree()
        {
            var save = Saves.EmptyStart();
            var plant = Ripe(save, 0, "radish");
            G.Set(plant, "growth", .6f);
            int records = G.Items(G.Get(save, "acceptedActions")).Length;
            var early = Saves.Accept(save, 0, "harvest", "zbior-a");
            Assert.That(Flag(early, "rejected"), Is.True);
            Assert.That(Saves.Inventory(save, "radish"), Is.EqualTo(0));
            Assert.That(G.Items(G.Get(save, "acceptedActions")).Length, Is.EqualTo(records));
            G.Set(plant, "growth", 1f);
            Assert.That(Flag(Saves.Accept(save, 0, "harvest", "zbior-a"), "committed"), Is.True, "odrzucona próba nie zajmuje identyfikatora");
        }

        [Test]
        public void WateringReplayPoursOnceAndFloodingWaitsForDrain()
        {
            var save = Saves.EmptyStart();
            var plant = Ripe(save, 2, "daisy");
            G.Set(plant, "growth", .3f);
            G.Set(plant, "moisture", 40f);
            Assert.That(Flag(Saves.Accept(save, 2, "water", "woda-1"), "committed"), Is.True);
            Assert.That(G.Get<float>(plant, "moisture"), Is.EqualTo(70f));
            Assert.That(Flag(Saves.Accept(save, 2, "water", "woda-1"), "duplicate"), Is.True);
            Assert.That(Flag(Saves.Accept(save, 2, "water", null), "duplicate"), Is.True, "trwająca prezentacja tej rabaty to ta sama czynność");
            Assert.That(G.Get<float>(plant, "moisture"), Is.EqualTo(70f));
            G.Call("GardenActionCommit", "FinishPresentation", save, "woda-1");
            Assert.That(Flag(Saves.Accept(save, 2, "water", "woda-2"), "committed"), Is.True);
            Assert.That(G.Get<float>(plant, "moisture"), Is.EqualTo(100f), "100 to jeszcze nie przelanie");
            G.Call("GardenActionCommit", "FinishPresentation", save, "woda-2");
            Assert.That(Flag(Saves.Accept(save, 2, "water", "woda-3"), "committed"), Is.True);
            Assert.That(G.Get<float>(plant, "moisture"), Is.EqualTo(130f));
            G.Call("GardenActionCommit", "FinishPresentation", save, "woda-3");
            var flooded = Saves.Accept(save, 2, "water", "woda-4");
            Assert.That(Flag(flooded, "rejected"), Is.True, "przelana rabata czeka na odsączenie");
            Assert.That(G.Get<float>(plant, "moisture"), Is.EqualTo(130f));
        }

        // 3000 losowych dotknięć (stały seed): powtórzone id, anulowane prezentacje, upływ czasu, ponowne sadzenie.
        [Test]
        public void RandomTapStormNeverDuplicatesCropsOrBreaksState()
        {
            var random = new Random(16102026);
            var save = Saves.EmptyStart();
            var rules = Rules.Lookup();
            Func<double, double> hour = ms => ((ms / 3600000d) + 2) % 24;
            double now = Saves.Now;
            string[] species = { "daisy", "radish", "tulip", "daisy", "radish", "daisy" };
            for (int bed = 0; bed < 6; bed++) { var plant = Ripe(save, bed, species[bed]); G.Set(plant, "growth", (float)random.NextDouble()); }
            string[] ids = { null, null, "a", "b", "c", "d", "e" };
            for (int step = 0; step < 3000; step++)
            {
                int bed = random.Next(6);
                string id = ids[random.Next(ids.Length)];
                id = id == null ? null : id + random.Next(4);
                switch (random.Next(7))
                {
                    case 0: case 1: Saves.Accept(save, bed, "water", id, now); break;
                    case 2: case 3: Saves.Accept(save, bed, "harvest", id, now); break;
                    case 4:
                        foreach (var record in G.Items(G.Get(save, "acceptedActions")))
                            if (random.Next(3) == 0) G.Call("GardenActionCommit", "FinishPresentation", save, G.Get<string>(record, "operationId"));
                        if (random.Next(4) == 0) G.Call("GardenActionCommit", "CancelPending", save);
                        break;
                    case 5:
                        now += random.Next(1, 20) * 60000;
                        G.Call("GardenCultivationClock", "Advance", save, rules, now, hour);
                        break;
                    default:
                        var empty = Saves.PlantAt(save, bed);
                        if (!G.Get<bool>(empty, "planted"))
                        {
                            G.Call("GardenHarvestState", "Begin", save, empty, now, false);
                            G.Set(empty, "planted", true); G.Set(empty, "growth", 0f); G.Set(empty, "moisture", 20f);
                        }
                        break;
                }
                CheckLedger(save, step);
            }
            Assert.That(G.Get<int>(save, "harvests"), Is.GreaterThan(20), "burza musi obejmować wiele zbiorów");
        }

        static void CheckLedger(object save, int step)
        {
            var harvests = G.Items(G.Get(save, "acceptedActions")).Where(r => G.Get<string>(r, "reason") == "harvest").ToArray();
            int recorded = harvests.Sum(r => G.Get<int>(r, "itemDelta"));
            Assert.That(Saves.TotalInventory(save), Is.EqualTo(recorded), "krok " + step + ": plony bez wpisu w rejestrze");
            Assert.That(harvests.Select(r => G.Get<long>(r, "sourceCycleId")).Distinct().Count(), Is.EqualTo(harvests.Length), "krok " + step + ": dwa zbiory jednego cyklu");
            Assert.That(G.Get<int>(save, "harvests"), Is.EqualTo(harvests.Length), "krok " + step);
            foreach (var plant in Saves.Plants(save))
            {
                Assert.That(G.Get<float>(plant, "growth"), Is.InRange(0f, 1f), "krok " + step);
                Assert.That(G.Get<float>(plant, "moisture"), Is.InRange(0f, 160f), "krok " + step);
            }
            foreach (var stock in Saves.Stocks(save))
            {
                var lots = G.Items(G.Get(stock, "lots"));
                Assert.That(lots.All(lot => G.Get<int>(lot, "count") > 0), Is.True, "krok " + step + ": pusta partia");
                Assert.That(G.Get<int>(stock, "inventory"), Is.EqualTo(lots.Sum(lot => G.Get<int>(lot, "count"))), "krok " + step);
            }
        }
    }
}
