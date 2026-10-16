#if UNITY_5_3_OR_NEWER
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ogrodek.Tests.Core
{
    // Prawdziwy NativeGarden na nieaktywnym obiekcie (jak T15): bez sceny, bez Awake, z katalogiem gatunków.
    public class CoreGardenRigTests
    {
        sealed class Rig : IDisposable
        {
            public readonly GameObject Go;
            public readonly Behaviour Garden, Orders;
            public readonly object Repository;
            readonly string dir;

            public Rig(object save, bool withRepository = false)
            {
                Go = new GameObject("rdzen-rig");
                Go.SetActive(false);
                Garden = (Behaviour)Go.AddComponent(G.T("NativeGarden"));
                Orders = (Behaviour)Go.AddComponent(G.T("GardenNeighborOrders"));
                G.Set(Orders, "garden", Garden);
                G.Set(Garden, "neighborOrders", Orders);
                G.Set(Garden, "state", save);
                G.Set(Garden, "speciesCatalog", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenSpeciesCatalog.asset"));
                G.Set(Garden, "beds", Array.CreateInstance(G.T("GardenBed"), 0));
                if (!withRepository) return;
                dir = Path.Combine(Path.GetTempPath(), "rdzen-rig-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);
                Repository = G.New("GardenSaveRepository", Path.Combine(dir, "garden.json"), null);
                G.Set(Garden, "saveRepository", Repository);
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(Go);
                if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // Scena zapisuje stan ogrodu z pustym zamówieniem (id 0, itemId ""), bo Unity nie ma null dla klas.
        // Otwarcie prośby Haliny czytało wtedy koszyk gatunku "" i tworzyło zapas bez nazwy,
        // a T15 odrzuca taki zapas przy każdym zapisie — gra przestawała zapisywać postęp.
        [Test]
        public void EmptyOrderFromTheSceneDoesNotStopSaving()
        {
            var save = Saves.EmptyStart();
            var phantom = G.New("GardenNeighborOrder");
            G.Set(phantom, "itemId", "");
            var orders = G.New("GardenNeighborOrderState");
            G.Set(orders, "current", phantom);
            G.Set(save, "neighborOrders", orders);
            using (var rig = new Rig(save, withRepository: true))
            {
                G.CallOn(rig.Orders, "Have"); // zakładka Haliny: „W koszyku: x/y”
                Assert.That(Saves.Stocks(save).Any(stock => string.IsNullOrWhiteSpace(G.Get<string>(stock, "species"))), Is.False, "zapas bez nazwy gatunku");
                Assert.DoesNotThrow(() => G.CallOn(rig.Garden, "Save"), "zapis po otwarciu prośby Haliny");
                var current = G.Get(G.Get(save, "neighborOrders"), "current");
                Assert.That(G.Get<int>(current, "id"), Is.GreaterThan(0), "puste zamówienie ze sceny zastąpione prawdziwym");
                Assert.That(G.Get<string>(current, "itemId"), Is.Not.Empty);
                Assert.That(G.CallOn(rig.Repository, "Load"), Is.Not.Null);
            }
        }

        [Test]
        public void HalinaOrderRewardFollowsTheSourceFormula()
        {
            var save = Saves.EmptyStart();
            using (var rig = new Rig(save))
            {
                string[] flowers = { "daisy", "pansy", "sunflower", "tulip", "lavender", "rose" };
                var first = Enumerable.Range(1, 40).Select(_ => G.CallOn(rig.Orders, "New", Saves.Now)).ToArray();
                for (int i = 0; i < first.Length; i++)
                {
                    var order = first[i];
                    string item = G.Get<string>(order, "itemId");
                    int count = G.Get<int>(order, "count");
                    Assert.That(flowers, Does.Contain(item));
                    Assert.That(Rules.CanGrow(save, item), Is.True, "prośba o kwiat, którego nie można posadzić");
                    Assert.That(count, Is.InRange(2, 3));
                    int price = Math.Max(1, Rules.Int(item, "productPrice"));
                    Assert.That(G.Get<int>(order, "reward"), Is.EqualTo((int)Math.Floor(price * count * 1.6 + .5) + 2), item + " ×" + count);
                    Assert.That(G.Get<int>(order, "reward"), Is.GreaterThan(price * count), "prośba płaci więcej niż sprzedaż tych kwiatów");
                    Assert.That(G.Get<int>(order, "id"), Is.EqualTo(i + 1));
                }
                G.Set(G.Get(save, "neighborOrders"), "seq", 0);
                var replay = Enumerable.Range(1, 40).Select(_ => G.CallOn(rig.Orders, "New", Saves.Now)).ToArray();
                Assert.That(replay.Select(o => G.Get<string>(o, "itemId") + G.Get<int>(o, "count")), Is.EqualTo(first.Select(o => G.Get<string>(o, "itemId") + G.Get<int>(o, "count"))), "ten sam seed = te same prośby");
            }
        }

        [Test]
        public void BuyingSeedsChargesTheExactPriceAndNeverGoesNegative()
        {
            var save = Saves.EmptyStart();
            G.Set(save, "coins", 40);
            using (var rig = new Rig(save))
            {
                Assert.That((bool)G.CallOn(rig.Garden, "BuySeedsForSpecies", "rose"), Is.True);
                Assert.That(Saves.Coins(save), Is.EqualTo(5));
                Assert.That(Saves.Seeds(save, "rose"), Is.EqualTo(1));
                Assert.That((bool)G.CallOn(rig.Garden, "BuySeedsForSpecies", "rose"), Is.False, "5 monet nie wystarcza na różę (35)");
                Assert.That(Saves.Coins(save), Is.EqualTo(5));
                Assert.That((bool)G.CallOn(rig.Garden, "BuySeedsForSpecies", "carrot"), Is.False, "marchew nie jest odkryta");
                G.Set(save, "coins", 0);
                Assert.That((bool)G.CallOn(rig.Garden, "BuySeedsForSpecies", "daisy"), Is.True, "stokrotka kosztuje 0");
                Assert.That(Saves.Coins(save), Is.EqualTo(0));
                Assert.That(Saves.Seeds(save, "daisy"), Is.EqualTo(1));
            }
        }

        [Test]
        public void BouquetAddsThirtyPercentAndTheFreeStyleBonus()
        {
            object Stems(string id, string quality, int n) => G.Arr("GardenBouquetStem", Enumerable.Range(0, n).Select(_ =>
            {
                var stem = G.New("GardenBouquetStem"); G.Set(stem, "id", id); G.Set(stem, "quality", quality); return stem;
            }).ToArray());
            int Value(object stems, string vessel, string shape) => (int)G.Call("GardenBouquets", "Value", stems, vessel, shape);
            Assert.That(Value(Stems("daisy", "plain", 2), "ribbon", "wild"), Is.EqualTo(5), "2 × 2 × 1,3 = 5,2");
            Assert.That(Value(Stems("daisy", "plain", 2), "jar", "round"), Is.EqualTo(7), "słoik i okrągły kształt: ×1,15 ×1,1 bez kosztu (pytanie P10)");
            Assert.That(Value(Stems("rose", "grand", 3), "ribbon", "wild"), Is.EqualTo(106));
            Assert.That(Value(G.Arr("GardenBouquetStem"), "ribbon", "wild"), Is.EqualTo(1));
        }

        [Test]
        public void PairsOfBedsCostFortyMoreEachTimeUpToTwentyFour()
        {
            int[] planTable = { 40, 80, 120, 160, 200, 240, 280, 320, 360 }; // biblia r.3.3
            int total = 0;
            for (int i = 0; i < planTable.Length; i++)
            {
                int price = (int)G.Call("GardenExpansion", "ExpansionPrice", 6 + 2 * i);
                Assert.That(price, Is.EqualTo(planTable[i]), "para do " + (8 + 2 * i) + " rabat");
                total += price;
            }
            Assert.That(total, Is.EqualTo(1800));
        }

        // Rabaty rigu z rendererem ziemi, żeby RefreshState po prośbie Haliny mógł odświeżyć obiekty (jak w teście zgodności).
        static void GiveBeds(Rig rig, object save)
        {
            var plants = Saves.Plants(save);
            var beds = Array.CreateInstance(G.T("GardenBed"), plants.Length);
            for (int i = 0; i < plants.Length; i++)
            {
                var root = new GameObject("rabata-" + i);
                root.transform.SetParent(rig.Go.transform, false);
                var soil = new GameObject("ziemia").AddComponent<SpriteRenderer>();
                soil.transform.SetParent(root.transform, false);
                var bed = G.New("GardenBed");
                G.Set(bed, "root", root.transform); G.Set(bed, "soil", soil); G.Set(bed, "flowers", new SpriteRenderer[0]);
                G.Set(bed, "phases", new Sprite[4]); G.Set(bed, "rule", Rules.Rule(G.Get<string>(plants[i], "species")));
                beds.SetValue(bed, i);
            }
            G.Set(rig.Garden, "beds", beds);
        }

        // MODEL_ODBLOKOWAN.md §6: po oddanej prośbie Halina odpoczywa; wymiana nie skraca odpoczynku; potem prośba wraca.
        [Test]
        public void HalinaRestsAfterAFulfilledOrderAndSwapCannotSkipIt()
        {
            var save = Saves.EmptyStart();
            using (var rig = new Rig(save))
            {
                GiveBeds(rig, save);
                double rest = (double)G.StaticField("GardenNeighborOrderRules", "RestMinutes");
                // RefreshState po prośbie czyta prawdziwy zegar (NowMs), więc test też liczy od teraz.
                double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var order = G.CallOn(rig.Orders, "New", now);
                string item = G.Get<string>(order, "itemId");
                int count = G.Get<int>(order, "count"), reward = G.Get<int>(order, "reward");
                Saves.AddCrop(save, item, count);
                int coins = Saves.Coins(save);
                bool ignored = UnityEngine.TestTools.LogAssert.ignoreFailingMessages;
                try
                {
                    // Lot monet startuje korutynę na nieaktywnym obiekcie — monety są już zapisane.
                    UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
                    Assert.That((bool)G.CallOn(rig.Orders, "Fulfill", now), Is.True);
                }
                finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = ignored; }
                var orders = G.Get(save, "neighborOrders");
                Assert.That(Saves.Coins(save), Is.EqualTo(coins + reward), "nagroda za samą prośbę bez zmian (orders.js)");
                Assert.That(G.Get(orders, "current"), Is.Null, "po oddaniu Halina odpoczywa");
                Assert.That(G.Get<double>(orders, "restUntilMs"), Is.EqualTo(now + rest * 60000));
                Assert.That((bool)G.CallOn(rig.Orders, "Resting", now + 60000d), Is.True);
                G.CallOn(rig.Orders, "Ensure", now + 60000d);
                Assert.That(G.Get(orders, "current"), Is.Null);
                Assert.That(G.CallOn(rig.Orders, "Swap", now + 60000d), Is.Null, "wymiana w czasie odpoczynku nic nie daje");
                Assert.That(G.Get(orders, "current"), Is.Null);
                Assert.That(Saves.Coins(save), Is.EqualTo(coins + reward));
                G.CallOn(rig.Orders, "Ensure", now + rest * 60000);
                var next = G.Get(orders, "current");
                Assert.That(next, Is.Not.Null, "po odpoczynku czeka nowa prośba");
                Assert.That(G.Get<int>(next, "id"), Is.EqualTo(G.Get<int>(order, "id") + 1));
            }
        }

        // NativeGarden.BuyMapUnlock: zakup z katalogu odblokowań (GardenMapUnlocks) i profil wersji gry.
        [Test]
        public void GardenBuysMapUnlocksOnlyWhenTheBuildOffersThem()
        {
            var save = Saves.EmptyStart();
            G.Set(save, "wisdom", 210); // stopień 5
            G.Set(G.Get(save, "progression"), "celebrated", 5);
            G.Set(save, "coins", 1000);
            using (var rig = new Rig(save))
            {
                Assert.That((bool)G.CallOn(rig.Garden, "BuyMapUnlock", "szklarnia-1"), Is.False, "gra dziś: szklarnia to zapowiedź");
                Assert.That(G.Get<string>(rig.Garden, "LastStatus"), Does.Contain("wkrótce"));
                Assert.That(Saves.Coins(save), Is.EqualTo(1000));
                G.Set(rig.Garden, "MapBuild", G.StaticField("GardenMapBuild", "Plan10"));
                string unlocked = null;
                var handler = Delegate.CreateDelegate(typeof(Action<string>), new Recorder(id => unlocked = id), typeof(Recorder).GetMethod("Note"));
                rig.Garden.GetType().GetEvent("MapUnlocked").AddEventHandler(rig.Garden, handler);
                Assert.That((bool)G.CallOn(rig.Garden, "BuyMapUnlock", "szklarnia-1"), Is.True);
                Assert.That(unlocked, Is.EqualTo("szklarnia-1"));
                Assert.That(Saves.Coins(save), Is.EqualTo(580));
                Assert.That(G.Get<string>(rig.Garden, "LastStatus"), Does.StartWith("Odblokowano: Tunel foliowy za 420 monet."));
                Assert.That((bool)G.CallOn(rig.Garden, "BuyMapUnlock", "szklarnia-1"), Is.False, "drugi raz nie płaci");
                Assert.That(Saves.Coins(save), Is.EqualTo(580));
                var statuses = G.Items(G.CallOn(rig.Garden, "MapUnlocks"));
                Assert.That(statuses.Length, Is.EqualTo(G.Items(G.StaticField("GardenMapUnlocks", "Catalog")).Length));
                Assert.That(G.Get(statuses.Single(st => G.Get<string>(st, "id") == "szklarnia-1"), "state").ToString(), Is.EqualTo("Unlocked"));
                // Parę rabat buduje GardenExpansion; bez niego zakup pary się nie odbywa i nic nie znika.
                Assert.That((bool)G.CallOn(rig.Garden, "BuyMapUnlock", "para-08"), Is.False);
                Assert.That(Saves.Coins(save), Is.EqualTo(580));
                Assert.That(Saves.Plants(save).Length, Is.EqualTo(6));
            }
        }

        sealed class Recorder
        {
            readonly Action<string> note;
            public Recorder(Action<string> note) { this.note = note; }
            public void Note(string id) => note(id);
        }
    }
}
#endif
