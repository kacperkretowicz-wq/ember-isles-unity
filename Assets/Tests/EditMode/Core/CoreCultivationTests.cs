using System;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Uprawa: czasy wzrostu z katalogu, woda, zbiór tylko dojrzałych, zegar przy przerwie i zmianie czasu.
    public class CoreCultivationTests
    {
        static readonly Func<double, double> Hour = ms => ((ms / 3600000d) + 2) % 24; // czas warszawski, bez zegara maszyny

        static object Advance(object save, double nowMs) => G.Call("GardenCultivationClock", "Advance", save, Rules.Lookup(), nowMs, Hour);
        static object Weather(double temp, double rain, double wind, double cloud) => G.New("GardenCultivationRules+Weather", temp, rain, wind, cloud);

        static object Planted(object save, int bed, string species, float moisture, bool gift = false)
        {
            var plant = Saves.PlantAt(save, bed);
            G.Set(plant, "species", species);
            G.Call("GardenHarvestState", "Begin", save, plant, Saves.Now, false);
            G.Set(plant, "planted", true);
            G.Set(plant, "growth", 0f);
            G.Set(plant, "moisture", moisture);
            G.Set(plant, "gift", gift);
            return plant;
        }

        [Test]
        public void EveryGroundSpeciesRipensInCatalogTimeWithGoodCare()
        {
            var ground = G.Items(G.StaticField("GardenProgressionSourceData", "Species")).Where(r => G.Get<bool>(r, "supportedGround")).Select(r => G.Get<string>(r, "id"));
            foreach (string id in ground)
            {
                var save = Saves.EmptyStart();
                float mid = (Rules.Float(id, "moistureMin") + Rules.Float(id, "moistureMax")) / 2;
                var plant = Planted(save, 0, id, mid);
                float minutes = Rules.Float(id, "growMinutes");
                int ripeAt = -1;
                for (int minute = 1; minute <= minutes + 3; minute++)
                {
                    Advance(save, Saves.Now + minute * 60000d);
                    G.Set(plant, "moisture", mid); // dobra opieka: wilgotność w zakresie
                    if (G.Get<float>(plant, "growth") >= 1f) { ripeAt = minute; break; }
                }
                Assert.That(ripeAt, Is.GreaterThanOrEqualTo((int)Math.Ceiling(minutes)), id + " dojrzał szybciej niż katalog");
                Assert.That(ripeAt, Is.LessThanOrEqualTo((int)Math.Ceiling(minutes) + 1), id + ": katalog " + minutes + " min");
            }
        }

        [Test]
        public void GiftDaisyRipensInAboutTwentyFiveSecondsAndNormalDaisyKeepsFifteenMinutes()
        {
            var save = Saves.EmptyStart();
            var gift = Planted(save, 1, "daisy", 55f, gift: true);
            var normal = Planted(save, 3, "daisy", 55f);
            Advance(save, Saves.Now + 20000);
            Assert.That(G.Get<float>(gift, "growth"), Is.LessThan(1f), "prezent nie jest natychmiastowy");
            Advance(save, Saves.Now + 30000);
            Assert.That(G.Get<float>(gift, "growth"), Is.EqualTo(1f), "biblia r.6: ok. 25 s");
            Assert.That(G.Get<float>(normal, "growth"), Is.LessThan(.05f), "zwykła stokrotka nadal 15 min");
        }

        [Test]
        public void DryAndFloodedSoilSlowGrowth()
        {
            double Rate(double moisture) => (double)G.Call("GardenCultivationRules", "GrowthRate", moisture, 25d, 75d, "any", Weather(18, 0, 8, 45),
                false, false, false, null, null, null, false, false, false, null);
            Assert.That(Rate(50), Is.EqualTo(1d));
            Assert.That(Rate(20), Is.EqualTo(.5d), "lekko sucho");
            Assert.That(Rate(10), Is.EqualTo(.15d), "bardzo sucho");
            Assert.That(Rate(90), Is.EqualTo(.15d), "mokro");
            Assert.That(Rate(120), Is.EqualTo(.05d), "przelane");
            // Świeżo posadzona roślina ma wilgotność 20 — bez podlania rzodkiewka (min 35) rośnie 0,15 tempa.
            Assert.That((double)G.StaticField("GardenCultivationRules", "DefaultPlantMoisture"), Is.EqualTo(20d));
        }

        [Test]
        public void EmptyBedTakesNoWaterAndNoHarvest()
        {
            var save = Saves.EmptyStart();
            Assert.That(G.Get<bool>(Saves.Accept(save, 0, "water", "w"), "rejected"), Is.True);
            Assert.That(G.Get<bool>(Saves.Accept(save, 0, "harvest", "h"), "rejected"), Is.True);
            Assert.That(G.Items(G.Get(save, "acceptedActions")), Is.Empty);
        }

        [Test]
        public void LongBreakEqualsLivePlayAndClockGoingBackDoesNothing()
        {
            object Garden()
            {
                var save = Saves.EmptyStart();
                Planted(save, 0, "radish", 60f); Planted(save, 1, "daisy", 30f); Planted(save, 2, "tulip", 90f);
                Planted(save, 3, "pansy", 45f); Planted(save, 4, "rose", 70f); Planted(save, 5, "lavender", 20f);
                return save;
            }
            var away = Garden();
            var live = Garden();
            Advance(away, Saves.Now + 8 * 3600000d);
            for (int minute = 5; minute <= 8 * 60; minute += 5) Advance(live, Saves.Now + minute * 60000d);
            for (int bed = 0; bed < 6; bed++)
            {
                Assert.That(G.Get<float>(Saves.PlantAt(away, bed), "growth"), Is.EqualTo(G.Get<float>(Saves.PlantAt(live, bed), "growth")), "rabata " + bed);
                Assert.That(G.Get<float>(Saves.PlantAt(away, bed), "moisture"), Is.EqualTo(G.Get<float>(Saves.PlantAt(live, bed), "moisture")), "rabata " + bed);
            }
            var growth = Saves.Plants(away).Select(p => G.Get<float>(p, "growth")).ToArray();
            var back = Advance(away, Saves.Now + 2 * 3600000d);
            Assert.That(G.Get<int>(back, "steps"), Is.EqualTo(0));
            Assert.That(Saves.Plants(away).Select(p => G.Get<float>(p, "growth")), Is.EqualTo(growth), "cofnięty zegar nic nie cofa");
            Assert.That(G.Get<double>(G.Get(away, "clock"), "lastSimAtMs"), Is.EqualTo(Saves.Now + 8 * 3600000d), "cofnięty zegar nie przesuwa kotwicy");
        }

        [Test]
        public void CatchUpStopsAtSeventyTwoHours()
        {
            var save = Saves.EmptyStart();
            Planted(save, 0, "rose", 50f);
            var result = Advance(save, Saves.Now + 100 * 3600000d);
            Assert.That(G.Get<int>(result, "steps"), Is.EqualTo(72 * 3600 / 5));
            Assert.That(G.Get<double>(result, "skippedMs"), Is.EqualTo(28 * 3600000d));
            Assert.That(G.Get<double>(G.Get(save, "clock"), "skippedMs"), Is.EqualTo(28 * 3600000d));
        }

        [Test]
        public void ClockFarInTheFutureIsRepairedWithoutGrowth()
        {
            var save = Saves.EmptyStart();
            var plant = Planted(save, 0, "rose", 50f);
            G.Set(G.Get(save, "clock"), "lastSimAtMs", Saves.Now + 8 * 86400000d);
            G.Set(plant, "plantedAtMs", Saves.Now + 8 * 86400000d);
            var result = Advance(save, Saves.Now);
            Assert.That(G.Get<bool>(result, "clockRepaired"), Is.True);
            Assert.That(G.Get<float>(plant, "growth"), Is.EqualTo(0f));
            Assert.That(G.Get<double>(plant, "plantedAtMs"), Is.LessThanOrEqualTo(Saves.Now));
            Assert.That(G.Get<double>(G.Get(save, "clock"), "lastSimAtMs"), Is.EqualTo(Saves.Now));
        }

        [Test]
        public void OfflineTimeNeverHarvestsSellsOrPays()
        {
            var save = Saves.EmptyStart();
            for (int bed = 0; bed < 6; bed++) Planted(save, bed, "daisy", 50f);
            Saves.AddCrop(save, "radish", 4);
            int coins = Saves.Coins(save), points = Saves.Points(save);
            Advance(save, Saves.Now + 72 * 3600000d);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins));
            Assert.That(Saves.Points(save), Is.EqualTo(points));
            Assert.That(G.Get<int>(save, "harvests"), Is.EqualTo(0));
            Assert.That(Saves.Inventory(save, "radish"), Is.EqualTo(4));
            Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(0));
            foreach (var plant in Saves.Plants(save))
            {
                Assert.That(G.Get<bool>(plant, "planted"), Is.True, "dojrzała roślina czeka na gracza");
                Assert.That(G.Get<float>(plant, "growth"), Is.EqualTo(1f));
            }
        }

        [Test]
        public void MoistureStaysWithinBoundsInAnyWeather()
        {
            var random = new Random(5000);
            double ceiling = (double)G.StaticField("GardenCultivationRules", "MoistureCeiling");
            Assert.That(ceiling, Is.EqualTo(160d));
            for (int i = 0; i < 5000; i++)
            {
                double moisture = random.NextDouble() * ceiling;
                var weather = Weather(random.Next(-10, 41), random.Next(0, 3) == 0 ? random.NextDouble() * 20 : 0, random.NextDouble() * 100, random.NextDouble() * 100);
                var result = G.Call("GardenCultivationRules", "StepMoisture", moisture, random.NextDouble() * 12, weather, random.NextDouble() * 24, random.NextDouble() * 2,
                    random.Next(2) == 0, random.Next(2) == 0, random.Next(2) == 0, null);
                Assert.That(G.Get<double>(result, "moisture"), Is.InRange(0d, ceiling));
            }
        }
    }
}
