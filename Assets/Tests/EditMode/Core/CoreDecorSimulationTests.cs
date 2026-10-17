using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // „Urządź” jako cel na monety po dworku (Kacper 16.10 23:40 pkt 8; Docs/Tests/SYMULACJA_URZADZ.md, Docs/Plan/MODEL_URZADZ.md).
    // Ten sam seed, sesje, gracze i stragan co #58 (CoreStallTuningTests „po”) i tempo odkryć T24. „Przed” = gracz nie urządza
    // (i gra bez szuflady: monety „bez celu” liczone tylko z mapy). „Po” = gracz kupuje ozdoby z monet ponad cel Haliny (GardenSim.Decorate).
    public class CoreDecorSimulationTests
    {
        public const int Days = 7;
        static readonly string[] Places = { "stragan", "szklarnia-1", "dom-2" };

        public sealed class Pair
        {
            public readonly string Build, BuildName, Label; public readonly CoreMapUnlockSimulationTests.Player Player; public readonly GardenSim Before, After;
            public Pair(string build, string buildName, string label, CoreMapUnlockSimulationTests.Player player, GardenSim before, GardenSim after)
            { Build = build; BuildName = buildName; Label = label; Player = player; Before = before; After = after; }
        }

        static GardenSim Simulate(string name, CoreMapUnlockSimulationTests.Player p, string build, bool decorate, int startCoins = 120, uint seed = 0) =>
            new GardenSim(name, p.Strategy, p.Sessions, Days, sales: SimSales.Stall, build: build, stallTuning: CoreStallTuningTests.Default, pacePlaces: true,
                startCoins: startCoins, seed: seed, decorate: decorate).Run();

        static Pair Make(string build, string buildName, string label, CoreMapUnlockSimulationTests.Player p, int startCoins = 120, uint seed = 0) =>
            new Pair(build, buildName, label, p,
                Simulate(label + ", " + buildName + ": " + p.Name + " (przed)", p, build, false, startCoins, seed),
                Simulate(label + ", " + buildName + ": " + p.Name + " (urządza)", p, build, true, startCoins, seed));

        static Pair[] runs, seeded, start55;
        // Plan 1.0 (tu było ok. 1600 monet „bez celu” w D7) i gra dziś — wszyscy gracze #53/#58.
        public static Pair[] Runs => runs ?? (runs = new[] { ("Plan10", "plan 1.0"), ("Today", "gra dziś") }.SelectMany(b =>
            CoreMapUnlockSimulationTests.Players.Select(p => Make(b.Item1, b.Item2, "seed 31051987", p))).ToArray());
        // 6 seedów planu 1.0 (jak #58): rozsądny, 30 min, aktywny.
        public static Pair[] Seeded => seeded ?? (seeded = CoreStallTuningTests.Seeds.Skip(1).SelectMany(seed =>
            CoreMapUnlockSimulationTests.Players.Where(p => p.Reasonable || p.Name == "30 min dziennie" || p.Name == "aktywny 135 min")
                .Select(p => Make("Plan10", "plan 1.0", "seed " + seed, p, 120, seed))).ToArray());
        // Start uszczuplony z #55 (12 monet).
        public static Pair[] Start55 => start55 ?? (start55 = CoreMapUnlockSimulationTests.Players.Where(p => p.Strategy == SimStrategy.Greedy && p.Name != "1 h dziennie")
            .Select(p => Make("Plan10", "plan 1.0", "start #55 (12 monet)", p, 12)).ToArray());
        static IEnumerable<Pair> All => Runs.Concat(Seeded).Concat(Start55);

        static SimRow EndOfDay(GardenSim sim, int day) => CoreTempoTests.EndOfDay(sim, day);
        static int PlaceDay(GardenSim sim, string id) { var e = sim.MapEvents.FirstOrDefault(m => m.Id == id && m.What == "kupiono"); return e == null ? int.MaxValue : e.Day; }
        static int PlaceMinute(GardenSim sim, string id) { var e = sim.MapEvents.FirstOrDefault(m => m.Id == id && m.What == "kupiono"); return e == null ? int.MaxValue : e.ActiveMinute; }
        static bool Unlimited(CoreMapUnlockSimulationTests.Player p) => p.Strategy == SimStrategy.Spender;

        // ---------- testy ----------

        [Test]
        public void DecoratingRunsHaveNoSoftlockAndCoinsBalance()
        {
            foreach (var pair in All)
                foreach (var sim in new[] { pair.Before, pair.After })
                {
                    Assert.That(sim.Problems, Is.Empty, sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(20)));
                    Assert.That(sim.SoftlockMinutes, Is.Zero, sim.Name);
                    foreach (var row in sim.Rows)
                        Assert.That(row.Coins, Is.EqualTo(sim.StartCoins + row.SoldCoins + row.OrderCoins + row.StoryCoins + row.LevelCoins + row.RabbitCoins
                            - row.SeedCoins - row.PairCoins - row.UnlockCoins - row.DecorCoins), sim.Name + ": bilans godz. " + row.Hour);
                }
            // Gracz, który nie urządza, nie wydaje na ozdoby; ten, który urządza — kupuje.
            Assert.That(All.All(p => p.Before.DecorCoins == 0 && p.Before.DecorBought == 0), Is.True);
            Assert.That(Runs.Where(p => p.Build == "Plan10").All(p => p.After.DecorBought > 0), Is.True);
        }

        // Ozdoby nie opóźniają miejsc z mapy: rozsądny gracz (90 min, 6 seedów) kupuje plac, szklarnię i dworek najpóźniej tego samego dnia
        // co bez ozdób (odkłada na cel Haliny i na miejsce z tabliczką). Pozostali najwyżej dzień później: kto wydaje monety na ozdoby
        // w D1–D2, kupuje tańsze nasiona i wolniej zbiera Mądrość (koszt wyboru gracza, opisany w SYMULACJA_URZADZ.md).
        [Test]
        public void DecorDoesNotDelayTheMapGoals()
        {
            var late = new List<string>();
            foreach (var pair in All)
                foreach (string id in Places)
                {
                    int before = PlaceDay(pair.Before, id), after = PlaceDay(pair.After, id);
                    if (after <= before) continue;
                    int allowed = pair.Player.Reasonable && pair.Label != "start #55 (12 monet)" ? 0 : 1;
                    late.Add(pair.After.Name + ": " + id + " D" + (before == int.MaxValue ? "—" : before.ToString(CultureInfo.InvariantCulture)) + " → D" + (after == int.MaxValue ? "—" : after.ToString(CultureInfo.InvariantCulture)) + (after - before > allowed ? " (ZA PÓŹNO)" : ""));
                }
            Console.WriteLine("Opóźnienia miejsc przez ozdoby:\n" + string.Join("\n", late));
            Assert.That(late.Where(text => text.EndsWith("(ZA PÓŹNO)")), Is.Empty, string.Join("\n", late));
        }

        // Zlecenie: „w D7 nie zostaje ~1600 monet bez celu”. Bez szuflady rozsądny gracz planu 1.0 ma w D7 > 1000 monet ponad cele mapy;
        // z „Urządź” każdy gracz planu 1.0 (urządzający i nie) ma w D7 najwyżej 300 monet ponad cele mapy i szuflady.
        [Test]
        public void NoPileOfCoinsWithoutAGoalOnDaySeven()
        {
            var reasonable = Runs.Single(p => p.Build == "Plan10" && p.Player.Reasonable);
            Assert.That(EndOfDay(reasonable.Before, 7).IdleCoins, Is.GreaterThan(1000), "przed: kupka monet bez celu po dworku (#58)");
            foreach (var pair in All.Where(p => p.Build == "Plan10"))
            {
                Assert.That(EndOfDay(pair.After, 7).IdleWithDecor, Is.LessThanOrEqualTo(300), pair.After.Name);
                Assert.That(EndOfDay(pair.Before, 7).IdleWithDecor, Is.LessThanOrEqualTo(300), pair.Before.Name + ": szuflada daje cel także graczowi, który jeszcze nie urządza");
                Assert.That(EndOfDay(pair.After, 7).DecorTargets, Is.GreaterThan(0), pair.After.Name + ": po tygodniu w szufladzie zostaje cel");
            }
        }

        // „Cel na monety po dworku”: rozsądny gracz wydaje na ozdoby większość po zakupie dworku, a przed nim tylko drobne (stopnie 2–5 = 500 monet).
        [Test]
        public void DecorIsMostlyBoughtAfterTheManor()
        {
            foreach (var pair in Runs.Concat(Seeded).Where(p => p.Build == "Plan10" && p.Player.Reasonable))
            {
                var sim = pair.After;
                int manor = PlaceMinute(sim, "dom-2");
                Assert.That(manor, Is.LessThan(int.MaxValue), sim.Name + ": dworek w tygodniu 1");
                int before = sim.DecorEvents.Where(e => e.ActiveMinute <= manor).Sum(e => e.Price), total = (int)sim.DecorCoins;
                Assert.That(total, Is.GreaterThanOrEqualTo(800), sim.Name + ": ozdoby wchłaniają nadwyżkę tygodnia");
                Assert.That(before, Is.LessThanOrEqualTo(total * .5), sim.Name + ": przed dworkiem " + before + " z " + total);
                Assert.That(sim.DecorOpenedMinute, Is.InRange(0, 60), sim.Name + ": „Urządź” otwiera się w 1. godzinie gry (arch §8: dzień 1 po pierwszej parze)");
            }
        }

        // Strażnik tempa #48 bez zmian (≥ 8 chwil w 3 h u każdego, ≤ 2 gatunki naraz, poziom 5 nie w D1 …) — urządzanie go nie psuje.
        [Test]
        public void DecoratingKeepsTheTempoGuard()
        {
            var problems = All.Where(p => p.Build == "Plan10" || p.Build == "Today").SelectMany(p => new[] { p.Before, p.After }
                .SelectMany(sim => CoreTempoTests.Violations(new CoreTempoTests.Variant(sim.Name, sim, p.Player.Reasonable, p.Player.MaxBeds)))).ToList();
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // Zadanie fabuły „Postaw 2 ozdoby w ogrodzie” (rozdział 3) liczy się dopiero, gdy ozdoby stoją; prezenty Haliny lądują w schowku.
        [Test]
        public void StoryCountsPlacedDecorAndGiftsLandInStorage()
        {
            var sim = Runs.Single(p => p.Build == "Plan10" && p.Player.Reasonable).After;
            var save = sim.Save;
            Assert.That((int)G.Call("GardenDecor", "PlacedCount", save), Is.EqualTo(sim.DecorBought), "każda kupiona ozdoba stoi w ogrodzie");
            var gifts = G.Items(G.Get(G.Get(save, "decor"), "items")).Where(i => G.Get<int>(i, "coins") == 0).ToArray();
            int done = G.Get<int>(G.Get(save, "neighborOrders"), "done");
            Assert.That(gifts.Length, Is.EqualTo(done / 3), "co 3. prośba Haliny = prezent w schowku");
            Assert.That(gifts.All(i => G.Get<bool>(i, "stored")), Is.True);
            Assert.That(G.Call("GardenDecor", "Invalid", G.Get(save, "decor")), Is.Null, "zapis po tygodniu spełnia kontrakt schema 7");
            Assert.That(sim.StoryBlocker == null || !sim.StoryBlocker.Contains("decor"), Is.True, "„decor” jest liczony przez grę: " + sim.StoryBlocker);
        }

        [Test]
        public void WritesTheDecorReport()
        {
            string report = Report(), csv = Csv();
            Assert.That(report, Does.Contain("Plan 1.0"));
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("OGRODEK_SIM_OUT nie ustawione — raport tylko w pamięci.");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-urzadz-tabele.md"), report, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-urzadz.csv"), csv, new UTF8Encoding(false));
        }

        // ---------- raport ----------

        static string Days4(GardenSim sim, Func<SimRow, long> value) => string.Join(" / ", new[] { 1, 3, 5, 7 }.Select(d => value(EndOfDay(sim, d)).ToString(CultureInfo.InvariantCulture)));
        static string PlacesText(GardenSim sim) => string.Join(", ", Places.Select(id => { int d = PlaceDay(sim, id); return d == int.MaxValue ? null : id + " D" + d; }).Where(t => t != null));
        static string DecorText(GardenSim sim) => sim.DecorBought == 0 ? "—" : sim.DecorBought + " szt. / " + sim.DecorCoins + " monet";
        static int Violations(Pair p, GardenSim sim) => CoreTempoTests.Violations(new CoreTempoTests.Variant(sim.Name, sim, p.Player.Reasonable, p.Player.MaxBeds)).Count;

        static void Table(StringBuilder md, IEnumerable<Pair> pairs)
        {
            md.Append("| Przebieg | Gracz | Monety D1/D3/D5/D7: nie urządza → urządza | Bez celu D7: przed (bez szuflady) → z szufladą (nie urządza / urządza) | Ozdoby do D7 | Miejsca z mapy: nie urządza → urządza | Stopień D7 | Naruszenia tempa |\n");
            md.Append("|---|---|---|---|---|---|---|---|\n");
            foreach (var p in pairs)
            {
                var b = EndOfDay(p.Before, 7); var a = EndOfDay(p.After, 7);
                md.Append("| " + p.Label + ", " + p.BuildName + " | " + p.Player.Name + " | " + Days4(p.Before, r => r.Coins) + " → " + Days4(p.After, r => r.Coins)
                    + " | " + b.IdleCoins + " → " + b.IdleWithDecor + " / " + a.IdleWithDecor + " | " + DecorText(p.After) + " | " + PlacesText(p.Before) + " → " + PlacesText(p.After)
                    + " | " + b.Level + " / " + a.Level + " | " + Violations(p, p.Before) + " / " + Violations(p, p.After) + " |\n");
            }
        }

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("# Symulacja 7 dni — „Urządź” jako cel na monety (tabele generowane przez CoreDecorSimulationTests)\n\n");
            md.Append("Stragan i tempo jak #58 + T24 (kolejka klientów, tempo miejsc z zegarem, kolejka odkryć). „Nie urządza” = te same przebiegi co #58/T24 (bajt w bajt). ");
            md.Append("„Urządza” = gracz kupuje najtańszą brakującą ozdobę, gdy po zakupie zostaje mu cena bieżącego celu Haliny + 40 monet (oszczędny: 2×; rozrzutny: gdy go stać).\n\n");
            md.Append("„Bez celu” = monety ponad ceny wszystkiego, co gra sprzedaje teraz albo w ciągu 2 stopni: przed = tylko mapa (gra bez szuflady, #58); z szufladą = mapa + brakujące ozdoby „Urządź”.\n\n");
            md.Append("## 1. Plan 1.0 i gra dziś (seed 31051987)\n\n");
            Table(md, Runs);
            md.Append("\n## 2. Plan 1.0 na 5 kolejnych seedach (#58)\n\n");
            Table(md, Seeded);
            md.Append("\n## 3. Start uszczuplony #55 (12 monet), plan 1.0\n\n");
            Table(md, Start55);
            var reasonable = Runs.Single(p => p.Build == "Plan10" && p.Player.Reasonable).After;
            md.Append("\n## 4. Zakupy ozdób rozsądnego gracza (plan 1.0, seed 31051987)\n\n");
            md.Append("| Kiedy | Min gry | Stopień | Ozdoba | Cena | Monety po zakupie |\n|---|---|---|---|---|---|\n");
            foreach (var e in reasonable.DecorEvents) md.Append("| " + e.Clock + " | " + e.ActiveMinute + " | " + e.Level + " | " + e.Type + " | " + e.Price + " | " + e.CoinsAfter + " |\n");
            md.Append("\n„Urządź” otwarte w " + reasonable.DecorOpenedMinute + ". min gry; dworek kupiony w " + PlaceMinute(reasonable, "dom-2") + ". min gry.\n");
            md.Append("\n## 5. Katalog: cena, stopień i kto kupił w tygodniu 1 (plan 1.0, seed 31051987)\n\n");
            md.Append("| Ozdoba | Stopień | Cena | rozsądny | 30 min | aktywny | oszczędny | rozrzutny |\n|---|---|---|---|---|---|---|---|\n");
            var plan = Runs.Where(p => p.Build == "Plan10").ToDictionary(p => p.Player.Name, p => p.After);
            foreach (var type in G.Items(G.StaticField("GardenDecor", "Catalog")).Where(t => !G.Get<bool>(t, "Gift")))
            {
                string id = G.Get<string>(type, "id");
                string When(string player) { var e = plan[player].DecorEvents.FirstOrDefault(d => d.Type == id); return e == null ? "—" : "D" + e.Day; }
                md.Append("| " + G.Get<string>(type, "name") + " (`" + id + "`) | " + G.Get<int>(type, "level") + " | " + G.Get<int>(type, "price") + " | " + When("rozsądny 90 min") + " | " + When("30 min dziennie")
                    + " | " + When("aktywny 135 min") + " | " + When("oszczędny 135 min") + " | " + When("rozrzutny 135 min") + " |\n");
            }
            var problems = All.SelectMany(p => p.After.Notes).Distinct().ToArray();
            if (problems.Length > 0) { md.Append("\nUwagi symulatora:\n\n"); foreach (var n in problems.Take(20)) md.Append("- " + n + "\n"); }
            return md.ToString();
        }

        public static string Csv()
        {
            var text = new StringBuilder("przebieg;wersja;gracz;urzadza;dzien;min_gry;monety;stopien;bez_celu_mapa;cele_szuflady;bez_celu_z_szuflada;ozdoby_w_ogrodzie;wydane_na_ozdoby;miejsca\n");
            foreach (var p in All)
                foreach (var sim in new[] { p.Before, p.After })
                    for (int day = 1; day <= Days; day++)
                    {
                        var r = EndOfDay(sim, day);
                        text.Append(string.Join(";", p.Label, p.BuildName, p.Player.Name, sim.Decorate ? 1 : 0, day, r.ActiveMinutes, r.Coins, r.Level, r.IdleCoins, r.DecorTargets, r.IdleWithDecor, r.DecorPlaced, r.DecorCoins, r.MapBought)).Append('\n');
                    }
            return text.ToString();
        }
    }
}
