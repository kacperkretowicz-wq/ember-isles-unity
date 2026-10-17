#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ogrodek.Tests.Core
{
    // Symulator odwzorowuje klej NativeGarden, bo bez sceny nie da się go wywołać w pętli 3 dni.
    // Ten test robi te same czynności na prawdziwym NativeGarden (nieaktywny obiekt, jak w T15)
    // i w symulatorze, a potem porównuje cały zapis. Rozjazd = symulator kłamie o grze.
    public class CoreSimulatorParityTests
    {
        static readonly string[] TimeFields = { "plantedAtMs", "atMs", "stepAtMs", "completedAtMs", "harvestedAtMs", "lastSimAtMs", "lastSeenAtMs", "createdAt", "intervals", "buyersAtMs" };

        static object Bed(GameObject parent, int index, string species)
        {
            var root = new GameObject("rabata-" + index);
            root.transform.SetParent(parent.transform, false);
            var soil = new GameObject("ziemia").AddComponent<SpriteRenderer>();
            soil.transform.SetParent(root.transform, false);
            var bed = G.New("GardenBed");
            G.Set(bed, "root", root.transform);
            G.Set(bed, "soil", soil);
            G.Set(bed, "flowers", new SpriteRenderer[0]);
            G.Set(bed, "phases", new Sprite[4]);
            G.Set(bed, "rule", Rules.Rule(species));
            return bed;
        }

        static void Compare(object expected, object actual, string path, List<string> differences)
        {
            if (TimeFields.Any(field => path.EndsWith("." + field))) return;
            bool empty(object value) => value == null || value as string == "" || value is Array array && array.Length == 0;
            if (empty(expected) || empty(actual)) { if (!(empty(expected) && empty(actual))) differences.Add(path + ": " + (expected ?? "null") + " ≠ " + (actual ?? "null")); return; }
            var type = expected.GetType();
            if (type.IsPrimitive || type.IsEnum || type == typeof(string)) { if (!expected.Equals(actual)) differences.Add(path + ": symulator " + expected + " ≠ gra " + actual); return; }
            if (expected is Array left)
            {
                var right = (Array)actual;
                if (left.Length != right.Length) { differences.Add(path + ": długość " + left.Length + " ≠ " + right.Length); return; }
                for (int i = 0; i < left.Length; i++) Compare(left.GetValue(i), right.GetValue(i), path + "[" + i + "]", differences);
                return;
            }
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) Compare(field.GetValue(expected), field.GetValue(actual), path + "." + field.Name, differences);
        }

        [Test]
        public void SimulatorDoesWhatNativeGardenDoes()
        {
            // Strojenie straganu: NativeGarden.SellInventory obsługuje kolejkę klientów (GardenStallDemand) — symulator w trybie Stall.
            var sim = new GardenSim("zgodność", SimStrategy.Greedy, CoreThreeDaySimulationTests.Daily, sales: SimSales.Stall);
            var state = JsonUtility.FromJson(JsonUtility.ToJson(sim.Save), G.T("UnityGardenSave"));
            var go = new GameObject("rdzen-zgodnosc");
            go.SetActive(false);
            try
            {
                var garden = (Behaviour)go.AddComponent(G.T("NativeGarden"));
                var story = (Behaviour)go.AddComponent(G.T("GardenStory"));
                G.Set(story, "garden", garden);
                G.Set(story, "book", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenStoryBook.asset"));
                G.Set(garden, "story", story);
                G.Set(garden, "state", state);
                G.Set(garden, "speciesCatalog", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenSpeciesCatalog.asset"));
                var plants = Saves.Plants(state);
                var beds = Array.CreateInstance(G.T("GardenBed"), plants.Length);
                for (int i = 0; i < plants.Length; i++) beds.SetValue(Bed(go, i, G.Get<string>(plants[i], "species")), i);
                G.Set(garden, "beds", beds);

                void Ripe(int bed)
                {
                    G.Set(Saves.PlantAt(sim.Save, bed), "growth", 1f);
                    G.Set(Saves.PlantAt(state, bed), "growth", 1f);
                    G.Call("GardenTutorial", "NotifyGiftReady", sim.Save, GardenSim.Start);
                    G.Call("GardenTutorial", "NotifyGiftReady", state, GardenSim.Start);
                }

                // Samouczek: prezentowa stokrotka, podlanie, zbiór, plac targowy (krok „market”), sprzedaż Basi.
                G.CallOn(garden, "SelectBed", 1);
                G.CallOn(garden, "HarvestSelected"); Assert.That(sim.PlantSpecies(1, "daisy"), Is.True);
                G.CallOn(garden, "WaterSelected"); Assert.That(sim.Water(1), Is.True);
                Ripe(1);
                G.CallOn(garden, "HarvestSelected"); Assert.That(sim.Harvest(1), Is.True);
                Assert.That((G.Get<string>(G.Get(state, "tutorial"), "step"), G.Get<string>(G.Get(sim.Save, "tutorial"), "step")), Is.EqualTo(("market", "market")));
                // Plac targowy (Kacper 16.10 22:39 i 23:40 pkt 7): samouczek otwiera go przed sprzedażą Basi — w grze NativeGarden.BuyMapUnlock,
                // w symulatorze GardenSim.OpenMarket (to samo: GardenMapUnlocks.TryBuy + GardenTutorial.NotifyMarketOpened).
                bool bought;
                bool ignoredBuy = LogAssert.ignoreFailingMessages;
                try { LogAssert.ignoreFailingMessages = true; bought = (bool)G.CallOn(garden, "BuyMapUnlock", "stragan"); }
                finally { LogAssert.ignoreFailingMessages = ignoredBuy; }
                Assert.That(bought, Is.True, G.Get<string>(garden, "LastStatus"));
                Assert.That(sim.OpenMarket(), Is.True);
                G.CallOn(garden, "PrepareStallOffer", GardenSim.Start); G.CallOn(garden, "ConfirmStallOffer"); sim.TutorialSale();
                Assert.That((G.Get<string>(G.Get(state, "tutorial"), "step"), Saves.Coins(state)), Is.EqualTo(("done", 120 - 10 + 2)), "plac 10 monet, Basia 2 monety");
                var afterTutorial = new List<string>();
                Compare(sim.Save, state, "save", afterTutorial);
                Assert.That(afterTutorial, Is.Empty, "Rozjazd po sprzedaży samouczka:\n" + string.Join("\n", afterTutorial));
                int nextOperation = G.Get<int>(G.Get(state, "stall"), "nextOperation");
                int receipts = G.Items(G.Get(G.Get(state, "stall"), "receipts")).Length;

                // Zwykła gra: zmiana gatunku i zakup nasiona przy sadzeniu, podlanie, zbiór, sprzedaż.
                G.CallOn(garden, "SelectBed", 0);
                Assert.That((bool)G.CallOn(garden, "ChangeSelectedSpecies", "radish"), Is.True);
                G.CallOn(garden, "HarvestSelected"); Assert.That(sim.PlantSpecies(0, "radish"), Is.True);
                G.CallOn(garden, "WaterSelected"); Assert.That(sim.Water(0), Is.True);
                Ripe(0);
                G.CallOn(garden, "HarvestSelected"); Assert.That(sim.Harvest(0), Is.True);
                // Lot monet startuje korutynę na nieaktywnym obiekcie — Unity to loguje; monety są już zapisane.
                bool ignoredMessages = LogAssert.ignoreFailingMessages;
                try
                {
                    LogAssert.ignoreFailingMessages = true;
                    G.CallOn(garden, "SellInventory");
                }
                finally { LogAssert.ignoreFailingMessages = ignoredMessages; }
                Assert.That(sim.Sell(null, 0), Is.GreaterThan(0));
                Assert.That(G.Get<int>(G.Get(sim.Save, "stall"), "nextOperation"), Is.EqualTo(nextOperation), "SellInventory nie otwiera oferty straganu");
                Assert.That(G.Items(G.Get(G.Get(sim.Save, "stall"), "receipts")).Length, Is.EqualTo(receipts), "SellInventory nie tworzy paragonu");

                Assert.That(Saves.Coins(state), Is.GreaterThan(120 + 2 - 4 - 10), "sprzedaż rzodkiewek coś przyniosła (10 monet poszło na plac targowy)");
                var differences = new List<string>();
                Compare(sim.Save, state, "save", differences);
                Assert.That(differences, Is.Empty, "Symulator różni się od NativeGarden:\n" + string.Join("\n", differences));
                Assert.That(sim.Problems, Is.Empty, string.Join("\n", sim.Problems));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void WholeBasketSaleRejectsOverflowWithoutSellingAnyLot()
        {
            var sim = new GardenSim("limit monet", SimStrategy.Greedy, CoreThreeDaySimulationTests.Daily);
            var stock = Saves.Stock(sim.Save, "daisy", true);
            Assert.That((bool)G.Call("GardenCropInventory", "Add", stock, 2, "plain", null, -1d), Is.True);
            G.Set(sim.Save, "coins", int.MaxValue);
            string before = JsonUtility.ToJson(sim.Save);

            Assert.That(sim.Sell(null, 0), Is.Zero);
            Assert.That(JsonUtility.ToJson(sim.Save), Is.EqualTo(before), "odrzucona sprzedaż nie zużywa plonów ani nie otwiera straganu");
            Assert.That(sim.SoldCoins, Is.Zero);
        }
    }
}
#endif
