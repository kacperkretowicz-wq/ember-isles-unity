// Przegląd kandydatów straganu na 6 seedach (SYMULACJA_STRAGAN.md §6). Nie jest testem odbioru: uruchamia go tylko
// Tools/Tempo/run-stall-sweep.sh (kopia źródeł w katalogu tymczasowym), Unity go nie kompiluje.
using System;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    public class StallSeedSweepTests
    {
        static object T(string name, int lot, double minutes, int budget) => G.New("GardenStallTuning", name, new[] { 2, 4, 6, 10 }, lot, minutes, budget);

        [Test]
        public void StallCandidatesOnSixSeeds()
        {
            var candidates = new[]
            {
                T("H60/10/20", 10, 20, 60), T("H60/12/20", 12, 20, 60), T("H60/15/20", 15, 20, 60), T("H60/20/20", 20, 20, 60),
                T("H60/10/15", 10, 15, 60), T("H60/15/15", 15, 15, 60), T("H50/15/20", 15, 20, 50), T("H70/15/20", 15, 20, 70),
            };
            var seeds = CoreStallTuningTests.Seeds;
            var players = CoreMapUnlockSimulationTests.Players;
            var reasonable = players.First(p => p.Name == "rozsądny 90 min");
            var keyPlayers = players.Where(p => p.Strategy == SimStrategy.Greedy && p.Name != "1 h dziennie").ToArray();
            var before = seeds.ToDictionary(s => s, s => keyPlayers.ToDictionary(p => p.Name, p => new GardenSim("przed", p.Strategy, p.Sessions, 7, build: "Plan10", seed: s).Run()));
            foreach (var c in candidates)
            {
                string name = G.Get<string>(c, "name");
                var moments = new System.Collections.Generic.List<string>(); int bad = 0; long soldR = 0; var ratios = new System.Collections.Generic.List<double>();
                var buys = new System.Collections.Generic.List<string>(); var coins = new System.Collections.Generic.List<string>(); int low = 0; int lv5late = 0;
                foreach (var s in seeds)
                    foreach (var p in keyPlayers)
                    {
                        var sim = new GardenSim(name, p.Strategy, p.Sessions, 7, sales: SimSales.Stall, build: "Plan10", stallTuning: c, pacePlaces: true, seed: s).Run();
                        var v = CoreTempoTests.Violations(new CoreTempoTests.Variant(p.Name, sim, p.Reasonable, p.MaxBeds));
                        ratios.Add((double)sim.SoldCoins / before[s][p.Name].SoldCoins);
                        low += sim.LowCoinMinutes;
                        if (p.Reasonable)
                        {
                            moments.Add(CoreTempoTests.Moments(sim, sim.TutorialDoneMinute, CoreTempoTests.FirstHours).Length.ToString());
                            if (v.Count > 0) bad++;
                            soldR += sim.SoldCoins;
                            buys.Add(string.Join("+", sim.MapEvents.Where(e => e.What == "kupiono").Select(e => "D" + e.Day)));
                            coins.Add(CoreTempoTests.EndOfDay(sim, 3).Coins + "/" + CoreTempoTests.EndOfDay(sim, 7).Coins);
                            if (CoreTempoTests.DayOf(sim, "level5") > 3) lv5late++;
                        }
                        else if (v.Count > 0) Console.WriteLine("   " + name + " seed " + s + " " + p.Name + ": " + string.Join("; ", v));
                    }
                Console.WriteLine(name + " | chwile rozs.: " + string.Join(",", moments) + " | seedy z naruszeniem: " + bad + " | sprzedaż rozs. śr. " + soldR / seeds.Length
                    + " | po/przed min-max " + ratios.Min().ToString("0.00") + "-" + ratios.Max().ToString("0.00") + " | min<10 suma " + low + " | zakupy rozs. " + string.Join(" ", buys) + " | monety D3/D7 rozs. " + string.Join(" ", coins) + " | poz5>D3: " + lv5late);
            }
        }
    }
}
