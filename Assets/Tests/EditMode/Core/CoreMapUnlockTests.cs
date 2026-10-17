using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Odblokowania mapy (Docs/Plan/MODEL_ODBLOKOWAN.md): katalog z planu, stany, reguła „najpierw jako zablokowane”,
    // zakup atomowy, efekty i kontrakt danych dla planu W2. Wszystko przez prawdziwe typy gry (refleksja).
    public class CoreMapUnlockTests
    {
        static object Build(string name) => G.StaticField("GardenMapBuild", name);
        static object Entry(string id) => G.Call("GardenMapUnlocks", "Find", id);
        static object[] Catalog => G.Items(G.StaticField("GardenMapUnlocks", "Catalog"));
        static object StatusOf(object save, string id, string build = "Today") => G.Call("GardenMapUnlocks", "Status", save, id, Build(build));
        static string State(object save, string id, string build = "Today") => G.Get(StatusOf(save, id, build), "state").ToString();
        static string Sign(object save, string id, string build = "Today") => G.Get<string>(StatusOf(save, id, build), "sign");
        static string Reason(object save, string id, string build = "Today") => G.Get<string>(StatusOf(save, id, build), "reason");
        static object Buy(object save, string id, string build, double at = Saves.Now) => G.Call("GardenMapUnlocks", "TryBuy", save, id, Build(build), at);
        static object[] Bought(object save) => G.Items(G.Get(G.Get(save, "map"), "bought"));
        static int Int(object entry, string field) => G.Get<int>(entry, field);
        static string Text(object entry, string field) => G.Get<string>(entry, field);
        static string[] Requires(object entry) => (string[])G.Get(entry, "Requires");

        // Zapis na wskazanym stopniu Mądrości bez wypłaty awansów (celebrated = stopień).
        static object SaveAt(int level, int beds = 6, int coins = 100000, int chapter = 0)
        {
            var save = Saves.EmptyStart(beds);
            int points = G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points");
            G.Set(save, "wisdom", points);
            G.Set(save, "carePoints", 0);
            G.Set(G.Get(save, "progression"), "celebrated", level);
            G.Set(save, "coins", coins);
            var story = G.New("GardenStoryState");
            G.Set(story, "chapter", chapter);
            G.Set(save, "story", story);
            Assert.That(Saves.Level(save), Is.EqualTo(level));
            return save;
        }

        static void Own(object save, params string[] ids)
        {
            var list = Bought(save).ToList();
            foreach (var id in ids)
            {
                var purchase = G.New("GardenMapPurchase");
                G.Set(purchase, "id", id); G.Set(purchase, "atMs", Saves.Now); G.Set(purchase, "coins", Int(Entry(id), "coins"));
                list.Add(purchase);
            }
            G.Set(G.Get(save, "map"), "bought", G.Arr("GardenMapPurchase", list.ToArray()));
        }

        // Wszystkie wpisy, których wymaga dany wpis (łańcuch), bez par.
        static string[] Chain(string id)
        {
            var result = new List<string>();
            void Walk(string at) { foreach (var before in Requires(Entry(at))) { Walk(before); if (!result.Contains(before)) result.Add(before); } }
            Walk(id);
            return result.Where(r => Text(Entry(r), "kind") != "para").ToArray();
        }

        [Test]
        public void CatalogMatchesThePlanAndT24()
        {
            var ids = Catalog.Select(e => Text(e, "id")).ToArray();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length), "unikalne id");
            var seen = new HashSet<string>();
            foreach (var entry in Catalog)
            {
                foreach (var before in Requires(entry)) Assert.That(seen.Contains(before), Is.True, Text(entry, "id") + " wymaga " + before + " zdefiniowanego wcześniej");
                seen.Add(Text(entry, "id"));
                Assert.That(new[] { "1.0", "po_premierze", "do_decyzji" }, Does.Contain(Text(entry, "release")));
                Assert.That(Int(entry, "coins"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Text(entry, "source"), Is.Not.Empty, "każda liczba ma status");
            }
            // Pary: ceny z biblii r.3.3, stopnie z modelu T24.
            var pairs = Catalog.Where(e => Text(e, "kind") == "para").ToArray();
            Assert.That(pairs.Select(e => Text(e, "id")), Is.EqualTo(new[] { "para-08", "para-10", "para-12", "para-14", "para-16", "para-18", "para-20", "para-22", "para-24" }));
            for (int i = 0; i < pairs.Length; i++)
            {
                Assert.That(Int(pairs[i], "coins"), Is.EqualTo(40 + 40 * i), "biblia r.3.3");
                Assert.That(Int(pairs[i], "level"), Is.EqualTo((int)G.Call("GardenEconomyModel", "PlotPairLevel", 6 + 2 * i)), "T24");
                Assert.That(Int(pairs[i], "beds"), Is.EqualTo(8 + 2 * i));
            }
            Assert.That(pairs.Sum(e => Int(e, "coins")), Is.EqualTo(1800), "biblia r.3.3: łącznie od 6");
            // Pary na rabatach 7–22 planu W2 r7 (propozycja przypisania, API_ODBLOKOWAN_W2.md); para 23–24 nie ma miejsca w r7.
            Assert.That(pairs.Select(e => Text(e, "w2")), Is.EqualTo(new[] { "A1+A2", "R9+R10", "R11+L1", "L2+M1", "U7-1+U7-2", "U7-3+U7-4", "U7-5+U7-6", "V7-1+V7-2", "" }));
            // Budynki i parcele: tabele GENERATED:BUILDINGS biblii = house.js, greenhouse.js, land.js @ ef5bec0.
            var plan = new Dictionary<string, (int level, int coins, int plank, int stone, int rope)>
            {
                ["dom-2"] = (5, 400, 0, 0, 0), ["dom-3"] = (12, 1500, 0, 0, 0), ["dom-4"] = (20, 4000, 0, 0, 0),
                ["szklarnia-1"] = (5, 420, 0, 0, 0), ["szklarnia-2"] = (9, 950, 0, 0, 0), ["szklarnia-3"] = (15, 2400, 0, 0, 0),
                ["parcela-2"] = (8, 900, 3, 2, 1), ["parcela-3"] = (13, 2600, 5, 4, 2), ["parcela-4"] = (19, 5500, 8, 6, 3),
            };
            foreach (var row in plan)
            {
                var entry = Entry(row.Key);
                Assert.That((Int(entry, "level"), Int(entry, "coins"), Int(entry, "plank"), Int(entry, "stone"), Int(entry, "rope")), Is.EqualTo(row.Value), row.Key);
            }
            // 1.0 = 24 rabaty, dom L1–L2, szklarnia L1, 2 parcele (biblia r.10, D09, D24).
            Assert.That(Catalog.Where(e => Text(e, "release") == "1.0" && Text(e, "kind") != "para").Select(e => Text(e, "id")),
                Is.EquivalentTo(new[] { "stragan", "szklarnia-1", "dom-2", "parcela-2", "lowisko" }), "Kacper 16.10 22:39: plac targowy jako wczesne odblokowanie");
            // Plan W2 r7: 20 działek, stopnie 7–16, razem 34 000 monet — propozycja, wydanie do decyzji.
            var lots = Catalog.Where(e => Text(e, "kind") == "dzialka").ToArray();
            Assert.That(lots.Length, Is.EqualTo(20));
            Assert.That(lots.Select(e => Text(e, "w2")), Is.EqualTo(Enumerable.Range(1, 20).Select(i => "X7-" + i.ToString("00"))));
            Assert.That(lots.Sum(e => Int(e, "coins")), Is.EqualTo(34000));
            Assert.That(lots.All(e => Int(e, "level") >= 7 && Int(e, "level") <= 16 && Text(e, "release") == "do_decyzji"), Is.True);
            Assert.That(Entry("w2-X7-12"), Is.Not.Null, "Kacper 13:19: działka pod stodołę, nie budynek");
            Assert.That(Text(Entry("w2-X7-12"), "kind"), Is.EqualTo("dzialka"));
        }

        [Test]
        public void EverySystemIsShownLockedBeforeItCanBeBought()
        {
            // HAYDAY_ZASADY 32: każdy system widać wcześniej jako zablokowany obiekt z podpisem „od stopnia X”.
            foreach (var entry in Catalog)
            {
                string id = Text(entry, "id"), kind = Text(entry, "kind");
                int level = Int(entry, "level"), chapter = Int(entry, "chapter");
                int beds = kind == "para" ? Int(entry, "beds") - 2 : 6;
                if (level <= 1)
                {
                    var start = SaveAt(1, beds, chapter: Math.Max(0, chapter - 1));
                    Own(start, Chain(id));
                    Assert.That(State(start, id, "Full"), Is.Not.EqualTo("Hidden"), id + ": widoczny od startu");
                    continue;
                }
                var before = SaveAt(level - 1, beds, chapter: Math.Max(0, chapter - 1));
                Own(before, Chain(id));
                Assert.That(State(before, id, "Full"), Is.EqualTo("Locked"), id + ": stopień wcześniej tabliczka już stoi");
                Assert.That(Sign(before, id, "Full"), Is.EqualTo(kind == "para" ? "2 grządki · od stopnia " + level : "Od stopnia " + level), id);
                var at = SaveAt(level, beds, chapter: Math.Max(0, chapter - 1));
                Own(at, Chain(id));
                Assert.That(State(at, id, "Full"), Is.EqualTo("Buyable"), id + ": na swoim stopniu do kupienia (gdy system istnieje)");
            }
        }

        [Test]
        public void TodayOnlyBedPairsCanBeBought()
        {
            // Gra dziś: działa tylko GardenExpansion. Reszta katalogu po progu pokazuje „Wkrótce”, bez zakupu.
            var save = SaveAt(50, chapter: 13);
            // Wyjątek od 16.10 22:39: plac targowy ze straganem działa w każdej wersji gry (pierwsze odblokowanie).
            Assert.That((State(SaveAt(1), "stragan"), Sign(SaveAt(1), "stragan")), Is.EqualTo(("Buyable", "10 monet")), "gra dziś: plac targowy od startu z tabliczką");
            foreach (var entry in Catalog.Where(e => Text(e, "kind") != "para" && Text(e, "id") != "stragan"))
            {
                string id = Text(entry, "id");
                Own(save, Chain(id).Where(r => !(bool)G.Call("GardenMapUnlocks", "IsBought", save, r)).ToArray());
                Assert.That(State(save, id), Is.EqualTo("Soon"), id);
                Assert.That(Sign(save, id), Is.EqualTo("Wkrótce"), id);
                int coins = Saves.Coins(save), bought = Bought(save).Length;
                Assert.That(G.Get<bool>(Buy(save, id, "Today"), "ok"), Is.False, id);
                Assert.That((Saves.Coins(save), Bought(save).Length), Is.EqualTo((coins, bought)), id + ": odrzucony zakup nic nie zmienia");
            }
            Assert.That(State(SaveAt(1), "para-08"), Is.EqualTo("Buyable"));
            Assert.That(Sign(SaveAt(1), "para-08"), Is.EqualTo("2 grządki · 40"), "arch §2: podpis pary");
        }

        [Test]
        public void HouseAndGreenhouseFollowThePlanInVersionOne()
        {
            var save = SaveAt(1, coins: 1000);
            Assert.That(State(save, "szklarnia-1", "Plan10"), Is.EqualTo("Locked"), "arch §2: miejsce szklarni widać od startu");
            Assert.That(Sign(save, "szklarnia-1", "Plan10"), Is.EqualTo("Od stopnia 5"));
            Assert.That(State(save, "dom-2", "Plan10"), Is.EqualTo("Hidden"), "remont domu pojawia się 2 stopnie przed progiem");
            Assert.That(State(SaveAt(3), "dom-2", "Plan10"), Is.EqualTo("Locked"));
            save = SaveAt(5, coins: 1000);
            Assert.That(State(save, "szklarnia-1", "Plan10"), Is.EqualTo("Buyable"));
            Assert.That(Sign(save, "szklarnia-1", "Plan10"), Is.EqualTo("420 monet"));
            Assert.That(Sign(save, "dom-2", "Plan10"), Is.EqualTo("400 monet"));
            Assert.That(State(save, "szklarnia-2", "Plan10"), Is.EqualTo("Hidden"), "L2 dopiero po L1");
            Assert.That(G.Get<bool>(Buy(save, "szklarnia-1", "Plan10"), "ok"), Is.True);
            Assert.That(G.Get<bool>(Buy(save, "dom-2", "Plan10"), "ok"), Is.True);
            Assert.That(Saves.Coins(save), Is.EqualTo(180));
            Assert.That((int)G.Call("GardenMapUnlocks", "GreenhouseLevel", save), Is.EqualTo(1));
            Assert.That((int)G.Call("GardenMapUnlocks", "GreenhouseBeds", save), Is.EqualTo(4), "greenhouse.js: tunel = 4 grządki");
            Assert.That((int)G.Call("GardenMapUnlocks", "HouseLevel", save), Is.EqualTo(2));
            Assert.That((int)G.Call("GardenMapUnlocks", "StallSlots", save), Is.EqualTo(4), "house.js: dworek = 4 miejsca straganu");
            Assert.That(State(save, "szklarnia-2", "Plan10"), Is.EqualTo("Hidden"), "L2 widać od stopnia 7");
            G.Set(save, "wisdom", 410);
            Assert.That(State(save, "szklarnia-2", "Plan10"), Is.EqualTo("Locked"));
            G.Set(save, "wisdom", 690);
            Assert.That(State(save, "szklarnia-2", "Plan10"), Is.EqualTo("Soon"), "L2 po premierze (D09)");
            Assert.That(State(save, "szklarnia-2", "Full"), Is.EqualTo("Buyable"));
        }

        [Test]
        public void HalinaShowsOneGoalAtATime()
        {
            // arch §8: jeden widoczny bieżący cel; „jedno miejsce dostaje pełne odsłonięcie, inne czekają”.
            string Goal(object save, string build)
            {
                var goal = G.Call("GardenMapUnlocks", "NextGoal", save, Build(build));
                return goal == null ? null : G.Get<string>(goal, "id") + ":" + G.Get(goal, "state");
            }
            // Kacper 16.10 22:39: plac targowy to pierwsze odblokowanie — cel przed parą 7–8. Dalej kolejność #53 z kupionym placem.
            Assert.That(Goal(CoreMapUnlockTests.SaveAt(1), "Plan10"), Is.EqualTo("stragan:Buyable"), "zaraz po starcie: plac targowy");
            object SaveAt(int level, int beds = 6, int coins = 100000, int chapter = 0) { var opened = CoreMapUnlockTests.SaveAt(level, beds, coins, chapter); Own(opened, "stragan"); return opened; }
            Assert.That(Goal(SaveAt(1), "Plan10"), Is.EqualTo("para-08:Buyable"), "po samouczku i placu: pierwsza para (arch §8 dzień 1)");
            Assert.That(Goal(SaveAt(1, beds: 8), "Plan10"), Is.EqualTo("para-10:Locked"), "nic do kupienia: najbliższa tabliczka");
            Assert.That(Goal(SaveAt(4, beds: 10), "Plan10"), Is.EqualTo("szklarnia-1:Locked"), "para 11–12 od stopnia 10, szklarnia od 5");
            var five = SaveAt(5, beds: 10, coins: 0);
            Assert.That(Goal(five, "Plan10"), Is.EqualTo("szklarnia-1:Buyable"), "szklarnia i dom L2 na stopniu 5: najpierw szklarnia (arch §8 dzień 3)");
            Assert.That(State(five, "dom-2", "Plan10"), Is.EqualTo("Buyable"), "dom czeka, ale dalej ma tabliczkę z ceną");
            Own(five, "szklarnia-1");
            Assert.That(Goal(five, "Plan10"), Is.EqualTo("dom-2:Buyable"), "cel zmienia się dopiero po zakupie");
            Own(five, "dom-2");
            Assert.That(Goal(five, "Plan10"), Is.EqualTo("para-12:Locked"), "parcela 2 bez dostaw to „Wkrótce”, nie cel");
            Assert.That(Goal(five, "Plan10NoMaterials"), Is.EqualTo("parcela-2:Locked"));
            Assert.That(Goal(SaveAt(10, beds: 10), "Plan10"), Is.EqualTo("para-12:Buyable"), "nowa para wyprzedza starsze cele");
            Assert.That(Goal(SaveAt(1, beds: 8), "Today"), Is.EqualTo("para-10:Locked"), "gra dziś: tylko pary");
            Assert.That(Goal(SaveAt(23, beds: 24), "Today"), Is.Null, "24 rabaty i brak innych systemów: brak celu");
            var lots = SaveAt(9, beds: 10);
            Own(lots, "szklarnia-1", "dom-2");
            Assert.That(Goal(lots, "PlanW2"), Is.EqualTo("w2-X7-11:Buyable"), "W2: najpierw działka z najniższym stopniem (targ, 7)");
            Own(lots, "w2-X7-11");
            Assert.That(Goal(lots, "PlanW2"), Is.EqualTo("w2-X7-12:Buyable"), "potem stopień 8, choć X7-09 (stopień 9) jest tańsza");
        }

        [Test]
        public void ParcelWaitsForDeliveriesOfMaterials()
        {
            var save = SaveAt(8);
            Assert.That(State(save, "parcela-2", "Plan10"), Is.EqualTo("Soon"));
            Assert.That(Reason(save, "parcela-2", "Plan10"), Does.Contain("3 deski, 2 kamienie, 1 sznurek"));
            Assert.That(Reason(save, "parcela-2", "Plan10"), Does.Contain("Dostawy jeszcze nie działają"));
            Assert.That(State(save, "parcela-2", "Full"), Is.EqualTo("Buyable"));
            Assert.That(Sign(save, "parcela-2", "Full"), Is.EqualTo("900 monet + 3 deski, 2 kamienie, 1 sznurek"));
            // Pytanie 4: „co jeśli” parcela za same monety, dopóki nie ma tablicy dostaw. Po premierze dalej „Wkrótce”.
            Assert.That(State(save, "parcela-2", "Plan10NoMaterials"), Is.EqualTo("Buyable"));
            Assert.That(State(SaveAt(13), "parcela-3", "Plan10NoMaterials"), Is.EqualTo("Hidden"), "parcela 3 po parceli 2");
            Assert.That(State(save, "parcela-3", "Full"), Is.EqualTo("Hidden"), "land.js: parcele po kolei");
            Assert.That(State(save, "pasieka", "Full"), Is.EqualTo("Hidden"), "pasieka po parceli 2");
            Assert.That(G.Get<bool>(Buy(save, "parcela-2", "Full"), "ok"), Is.True);
            Assert.That((int)G.Call("GardenMapUnlocks", "LandLevel", save), Is.EqualTo(2));
            Assert.That(State(save, "parcela-3", "Full"), Is.EqualTo("Locked"));
            Assert.That(State(save, "pasieka", "Full"), Is.EqualTo("Hidden"), "pasieka widać 2 stopnie przed 12");
        }

        [Test]
        public void PurchaseIsAtomicAndPaysOnce()
        {
            var save = SaveAt(5, coins: 419);
            var failed = Buy(save, "szklarnia-1", "Plan10");
            Assert.That(G.Get<bool>(failed, "ok"), Is.False);
            Assert.That(G.Get<string>(failed, "message"), Is.EqualTo("Brakuje 1 monety na: Tunel foliowy."));
            Assert.That((Saves.Coins(save), Bought(save).Length), Is.EqualTo((419, 0)));
            Assert.That(G.Get<bool>(StatusOf(save, "szklarnia-1", "Plan10"), "affordable"), Is.False);
            G.Set(save, "coins", 420);
            Assert.That(G.Get<bool>(Buy(save, "szklarnia-1", "Plan10", double.NaN), "ok"), Is.False, "zły zegar");
            Assert.That(Bought(save), Is.Empty);
            var paid = Buy(save, "szklarnia-1", "Plan10", Saves.Now + 5);
            Assert.That(G.Get<bool>(paid, "ok"), Is.True);
            Assert.That(G.Get<string>(paid, "message"), Is.EqualTo("Odblokowano: Tunel foliowy za 420 monet."));
            Assert.That(Saves.Coins(save), Is.Zero);
            var record = Bought(save).Single();
            Assert.That((G.Get<string>(record, "id"), G.Get<double>(record, "atMs"), G.Get<int>(record, "coins")), Is.EqualTo(("szklarnia-1", Saves.Now + 5, 420)));
            G.Set(save, "coins", 5000);
            Assert.That(G.Get<bool>(Buy(save, "szklarnia-1", "Plan10"), "ok"), Is.False, "drugi zakup tego samego");
            Assert.That((Saves.Coins(save), Bought(save).Length), Is.EqualTo((5000, 1)));
            Assert.That(G.Get<bool>(Buy(save, "nie-ma-takiego", "Full"), "ok"), Is.False);
            Assert.That(G.Get<string>(Buy(save, "para-08", "Full"), "message"), Does.Contain("rozbudowa ogrodu"), "parę kupuje GardenExpansion");
            Assert.That((Saves.Coins(save), Bought(save).Length), Is.EqualTo((5000, 1)));
        }

        [Test]
        public void PairStateFollowsTheBedCount()
        {
            var six = SaveAt(1);
            Assert.That(State(six, "para-08"), Is.EqualTo("Buyable"));
            Assert.That(State(six, "para-10"), Is.EqualTo("Hidden"), "arch §2: nie pokazujemy dziewięciu cen naraz");
            var eight = SaveAt(1, beds: 8);
            Assert.That(State(eight, "para-08"), Is.EqualTo("Unlocked"));
            Assert.That(State(eight, "para-10"), Is.EqualTo("Locked"));
            Assert.That(Sign(eight, "para-10"), Is.EqualTo("2 grządki · od stopnia 4"));
            var four = SaveAt(4, beds: 8, coins: 79);
            Assert.That(State(four, "para-10"), Is.EqualTo("Buyable"));
            Assert.That(G.Get<int>(StatusOf(four, "para-10"), "missingCoins"), Is.EqualTo(1));
            Assert.That(G.Get<bool>(StatusOf(four, "para-10"), "affordable"), Is.False);
            Assert.That(State(SaveAt(23, beds: 24), "para-24"), Is.EqualTo("Unlocked"));
            Assert.That((bool)G.Call("GardenMapUnlocks", "IsUnlocked", SaveAt(1, beds: 10), "para-10"), Is.True);
            Assert.That((int)G.Call("GardenMapUnlocks", "PairPrice", 6), Is.EqualTo(40));
            Assert.That((int)G.Call("GardenMapUnlocks", "PairPrice", 22), Is.EqualTo(360));
#if UNITY_5_3_OR_NEWER
            for (int count = 6; count < 24; count += 2)
                Assert.That((int)G.Call("GardenExpansion", "ExpansionPrice", count), Is.EqualTo((int)G.Call("GardenMapUnlocks", "PairPrice", count)), "GardenExpansion bierze cenę z katalogu");
#endif
        }

        [Test]
        public void EnsureCreatesAnEmptyDomainOnce()
        {
            var save = G.New("UnityGardenSave");
            G.Set(save, "map", null);
            G.Call("GardenMapUnlocks", "Ensure", save);
            Assert.That(G.Get<bool>(G.Get(save, "map"), "initialized"), Is.True);
            Assert.That(Bought(save), Is.Empty);
            Own(save, "dom-2");
            G.Call("GardenMapUnlocks", "Ensure", save);
            Assert.That(Bought(save).Length, Is.EqualTo(1), "Ensure nie kasuje zakupów");
            // Domena po JsonUtility bez pola „map” (stary zapis): obiekt jest, ale nie zainicjalizowany.
            var old = G.New("UnityGardenSave");
            G.Set(old, "map", G.New("GardenMapState"));
            G.Call("GardenMapUnlocks", "Ensure", old);
            Assert.That(G.Get<bool>(G.Get(old, "map"), "initialized"), Is.True);
            Assert.That((int)G.StaticField("GardenCultivationClock", "SaveSchema"), Is.GreaterThanOrEqualTo(6), "domena mapy jest w zapisie od schema 6");
        }

        [Test]
        public void HalinaRestsAfterAnOrderAndTheClockCannotStretchIt()
        {
            var orders = G.New("GardenNeighborOrderState");
            double rest = (double)G.StaticField("GardenNeighborOrderRules", "RestMinutes");
            Assert.That(rest, Is.GreaterThan(0));
            Assert.That((bool)G.Call("GardenNeighborOrderRules", "Resting", orders, Saves.Now, rest), Is.False, "nowy profil: prośba od razu");
            G.Call("GardenNeighborOrderRules", "BeginRest", orders, Saves.Now, rest);
            Assert.That(G.Get<double>(orders, "restUntilMs"), Is.EqualTo(Saves.Now + rest * 60000));
            Assert.That((bool)G.Call("GardenNeighborOrderRules", "Resting", orders, Saves.Now + rest * 60000 - 1, rest), Is.True);
            Assert.That((int)G.Call("GardenNeighborOrderRules", "RemainingMinutes", orders, Saves.Now + 60000d), Is.EqualTo((int)rest - 1));
            Assert.That((string)G.Call("GardenNeighborOrderRules", "RestText", orders, Saves.Now), Is.EqualTo("Halina odpoczywa. Nowa prośba za ok. " + (int)rest + " min."));
            Assert.That((bool)G.Call("GardenNeighborOrderRules", "Resting", orders, Saves.Now + rest * 60000, rest), Is.False, "po odpoczynku prośba może przyjść");
            // Zegar cofnięty o dobę: odpoczynek nie rośnie ponad jeden okres.
            double back = Saves.Now - 86400000d;
            Assert.That((bool)G.Call("GardenNeighborOrderRules", "Resting", orders, back, rest), Is.True);
            Assert.That(G.Get<double>(orders, "restUntilMs"), Is.EqualTo(back + rest * 60000));
            G.Call("GardenNeighborOrderRules", "BeginRest", orders, Saves.Now, 0d);
            Assert.That(G.Get<double>(orders, "restUntilMs"), Is.Zero, "bez odpoczynku (tryb sprzed T24)");
            // Nagroda jak w źródle orders.js: round(cena × liczba × 1,6) + 2.
            Assert.That((int)G.Call("GardenNeighborOrderRules", "Reward", Rules.Rule("rose"), 2), Is.EqualTo(53));
            Assert.That((int)G.Call("GardenNeighborOrderRules", "Reward", Rules.Rule("daisy"), 3), Is.EqualTo(12));
        }

        [Test]
        public void W2ContractFileMatchesTheCatalog()
        {
            string generated = (string)G.Call("GardenMapUnlocks", "ExportJson");
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "odblokowania-w2.json"), generated, new System.Text.UTF8Encoding(false));
            string committed = File.ReadAllText(G.ProjectFile("Docs/Plan/odblokowania-w2.json")).Replace("\r\n", "\n");
            Assert.That(committed, Is.EqualTo(generated), "Docs/Plan/odblokowania-w2.json musi być kopią GardenMapUnlocks.ExportJson()");
            Assert.That(generated, Does.Contain("\"id\": \"w2-X7-11\""));
            Assert.That(generated, Does.Contain("\"Buyable\": \"2 grządki · 40\""));
        }
    }
}
