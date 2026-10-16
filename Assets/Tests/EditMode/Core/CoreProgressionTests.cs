using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Postęp: progi Mądrości, awanse płacone raz, odblokowania „zbiory ALBO poziom”, brak cofania.
    public class CoreProgressionTests
    {
        static object Wisdom(int points) => G.Call("GardenProgressionRules", "Wisdom", points);
        static int LevelFor(int points) => G.Get<int>(Wisdom(points), "level");
        static object Advance(object save) => G.Call("GardenProgressionRules", "Advance", save);
        static string[] Unlocked(object save) => (string[])G.Get(save, "unlockedSpecies");
        static object[] SourceSpecies => G.Items(G.StaticField("GardenProgressionSourceData", "Species"));

        [Test]
        public void ThresholdsRiseAndLevelNeverDrops()
        {
            var levels = G.Items(G.StaticField("GardenProgressionSourceData", "Levels"));
            for (int i = 1; i < levels.Length; i++)
            {
                int previous = G.Get<int>(levels[i - 1], "points"), current = G.Get<int>(levels[i], "points");
                Assert.That(current, Is.GreaterThan(previous), "próg " + (i + 1));
                Assert.That(LevelFor(current), Is.EqualTo(i + 1), "dokładnie na progu");
                Assert.That(LevelFor(current - 1), Is.EqualTo(i), "punkt przed progiem");
            }
            Assert.That(LevelFor(-50), Is.EqualTo(1));
            Assert.That(LevelFor(int.MaxValue), Is.EqualTo(100));
            int last = 1;
            for (int points = 0; points <= 140000; points += 7)
            {
                int level = LevelFor(points);
                Assert.That(level, Is.GreaterThanOrEqualTo(last), "poziom spadł przy " + points + " pkt");
                last = level;
            }
        }

        [Test]
        public void EveryLevelPaysOnceAndAReplayPaysNothing()
        {
            var save = Saves.EmptyStart();
            int coins = Saves.Coins(save);
            G.Set(save, "carePoints", 80); // poziom 3
            var change = Advance(save);
            Assert.That(G.Get<int>(change, "level"), Is.EqualTo(3));
            Assert.That(G.Get<int>(change, "coins"), Is.EqualTo(2 * 5 + 3 * 5), "awans płaci poziom × 5");
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 25));
            Assert.That(Saves.Seeds(save, "basil"), Is.EqualTo(1), "prezent poziomu 2");
            Assert.That(G.Get<int>(G.Get(save, "progression"), "celebrated"), Is.EqualTo(3));

            var replay = Advance(save);
            Assert.That(G.Get<bool>(replay, "Changed"), Is.False);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 25), "drugie Advance nic nie płaci");
            Assert.That(Saves.Seeds(save, "basil"), Is.EqualTo(1));

            // Mniej punktów (np. ręczna edycja) nie cofa uczczonego poziomu i nie zabiera monet.
            G.Set(save, "carePoints", 10);
            Advance(save);
            Assert.That(G.Get<int>(G.Get(save, "progression"), "celebrated"), Is.EqualTo(3));
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 25));
            G.Set(save, "carePoints", 80);
            Advance(save);
            Assert.That(Saves.Coins(save), Is.EqualTo(coins + 25), "powrót do tych samych punktów nie płaci drugi raz");
        }

        [Test]
        public void OldProfileAcknowledgesEarlierLevelsWithoutPaying()
        {
            var save = Saves.EmptyStart();
            G.Set(save, "progression", null);
            G.Set(save, "carePoints", 600); // poziom 8 przed wprowadzeniem nagród
            int coins = Saves.Coins(save);
            G.Call("GardenProgressionRules", "Ensure", save);
            Assert.That(G.Get<int>(G.Get(save, "progression"), "celebrated"), Is.EqualTo(8));
            var change = Advance(save);
            Assert.That(G.Get<int>(change, "coins"), Is.EqualTo(0));
            Assert.That(Saves.Coins(save), Is.EqualTo(coins));
        }

        [Test]
        public void RewardThatWouldOverflowCoinsWaitsAndKeepsTheLevel()
        {
            var save = Saves.EmptyStart();
            G.Set(save, "coins", int.MaxValue - 3);
            G.Set(save, "carePoints", 31);
            var change = Advance(save);
            Assert.That(G.Get<bool>(change, "rewardPending"), Is.True);
            Assert.That(Saves.Coins(save), Is.EqualTo(int.MaxValue - 3));
            Assert.That(G.Get<int>(G.Get(save, "progression"), "celebrated"), Is.EqualTo(1));
        }

        [Test]
        public void UnlockNeedsHarvestsOrLevelNeverBoth()
        {
            foreach (var rule in SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround")))
            {
                string id = G.Get<string>(rule, "id");
                int harvests = G.Get<int>(rule, "harvests"), level = G.Get<int>(rule, "level");
                Assert.That((bool)G.Call("GardenProgressionRules", "Eligible", rule, harvests, 1), Is.True, id + ": sam próg zbiorów wystarcza");
                if (harvests > 0) Assert.That((bool)G.Call("GardenProgressionRules", "Eligible", rule, harvests - 1, 1), Is.False, id);
                if (level > 1) Assert.That((bool)G.Call("GardenProgressionRules", "Eligible", rule, 0, level), Is.True, id + ": sam poziom wystarcza");
            }
        }

        // Kolejność odkryć przy samych zbiorach (poziom 1) = kolejność progów z rosliny.csv.
        // Od T24 gra mnoży progi zbiorów przez GardenEconomyModel.UnlockHarvestFactor (kolejność bez zmian),
        // więc próba idzie do progu, który gra naprawdę stosuje dla gatunków z planu ≤ 150 zbiorów.
        [Test]
        public void UnlockOrderFollowsPlanThresholdsAndNeverShrinks()
        {
            var save = Saves.EmptyStart();
            G.Set(save, "unlockedSpecies", new[] { "daisy" }); // start wg planu (pytanie P2)
            var order = new List<string>();
            var seen = new HashSet<string>(Unlocked(save));
            int limit = SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround") && G.Get<int>(r, "harvests") <= 150)
                .Max(r => G.Get<int>(G.Call("GardenEconomyModel", "Unlock", r), "harvests"));
            for (int harvests = 0; harvests <= limit; harvests++)
            {
                G.Set(save, "harvests", harvests);
                var before = Unlocked(save);
                Advance(save);
                var after = Unlocked(save);
                Assert.That(after, Is.SupersetOf(before), "odkrycie zniknęło przy " + harvests + " zbiorach");
                foreach (string id in after) if (seen.Add(id)) order.Add(id);
            }
            var expected = SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround") && G.Get<string>(r, "id") != "daisy" && G.Get<int>(r, "harvests") <= 150)
                .OrderBy(r => G.Get<int>(r, "harvests")).ThenBy(r => Array.IndexOf(SourceSpecies, r)).Select(r => G.Get<string>(r, "id")).ToList();
            // Gatunki z progiem poziomu wchodzą po progu zbiorów (poziom 1 stały w tej próbie).
            Assert.That(order, Is.EqualTo(expected));
            Assert.That(order.Take(5), Is.EqualTo(new[] { "radish", "tulip", "chives", "cucumber", "basil" }), "arch §8: pierwsze odkrycia");
        }

        [Test]
        public void EveryUnlockedSpeciesCanReallyBePlanted()
        {
            foreach (int level in new[] { 1, 2, 3, 5, 8, 10, 15, 25 })
                foreach (int harvests in new[] { 0, 3, 10, 30, 60, 120, 300 })
                {
                    var save = Saves.EmptyStart();
                    G.Set(save, "harvests", harvests);
                    G.Set(save, "carePoints", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points"));
                    G.Set(save, "coins", 0);
                    Advance(save);
                    foreach (string id in Unlocked(save))
                        Assert.That(Rules.CanGrow(save, id), Is.True, id + " odkryty, ale nie do posadzenia (poziom " + level + ", zbiory " + harvests + ")");
                }
        }

        [Test]
        public void LevelGiftsTwoToTenArePlantableAtOnce()
        {
            foreach (int level in new[] { 2, 4, 6, 8, 10 })
            {
                var save = Saves.EmptyStart();
                G.Set(save, "carePoints", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points"));
                Advance(save);
                string gift = (string)G.Call("GardenProgressionRules", "Gift", level);
                Assert.That(Saves.Seeds(save, gift), Is.EqualTo(1), "prezent poziomu " + level);
                Assert.That(Rules.CanGrow(save, gift), Is.True, gift + " z prezentu poziomu " + level + " musi dać się posadzić");
            }
        }

        [Test]
        public void HarvestRegistryKeepsEachSpeciesOnce()
        {
            var save = Saves.EmptyStart();
            foreach (string id in new[] { "daisy", "radish", "daisy", " ", null, "radish" }) G.Call("GardenProgressionRules", "RecordHarvest", save, id);
            Assert.That((string[])G.Get(G.Get(save, "progression"), "harvestedSpecies"), Is.EqualTo(new[] { "daisy", "radish" }));
        }
    }
}
