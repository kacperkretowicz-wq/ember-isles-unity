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
    }
}
#endif
