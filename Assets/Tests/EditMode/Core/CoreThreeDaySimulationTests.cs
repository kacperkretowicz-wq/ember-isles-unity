using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Symulacja 3 pierwszych dni (decyzja 19:48 p.4): wykrywacz softlocków, martwych odblokowań i złych stanów.
    public class CoreThreeDaySimulationTests
    {
        // Typowy dzień: rano, w południe, po pracy, wieczorem (~2 h 15 min gry dziennie).
        public static SimSession[] Daily => new[] { new SimSession(8, 45), new SimSession(12, 20), new SimSession(16, 30), new SimSession(20, 40) };
        // Gracz wraca po 8 h przerwy: dwie sesje po 30 min.
        public static SimSession[] AfterEightHours => new[] { new SimSession(8, 30), new SimSession(16, 30) };

        static GardenSim[] variants;
        public static GardenSim[] Variants => variants ?? (variants = new[]
        {
            new GardenSim("zachłanny", SimStrategy.Greedy, Daily).Run(),
            new GardenSim("oszczędny", SimStrategy.Saver, Daily).Run(),
            new GardenSim("rozrzutny", SimStrategy.Spender, Daily).Run(),
            new GardenSim("powrót po 8 h", SimStrategy.Greedy, AfterEightHours).Run(),
            new GardenSim("start wg planu (P2)", SimStrategy.Greedy, Daily, startUnlocked: new[] { "daisy" }).Run(),
            new GardenSim("klikacz (P6, P9)", SimStrategy.Clicker, Daily).Run(),
        });

        [Test]
        public void NoVariantSoftlocksGoesNegativeDuplicatesOrUnlocksDeadContent()
        {
            foreach (var sim in Variants)
            {
                Assert.That(sim.Problems, Is.Empty, sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(20)));
                Assert.That(sim.SoftlockMinutes, Is.EqualTo(0), sim.Name);
            }
        }

        [Test]
        public void EveryVariantFinishesTheTutorialSaleAndKeepsPlaying()
        {
            foreach (var sim in Variants)
            {
                Assert.That(sim.FirstAt("tutorialSale"), Is.Not.EqualTo("—"), sim.Name + ": brak pierwszej sprzedaży Basi");
                Assert.That(G.Get<string>(G.Get(sim.Save, "tutorial"), "step"), Is.EqualTo("done"), sim.Name);
                var perDay = Enumerable.Range(1, 3).Select(day => sim.Rows.Where(r => r.Day == day).Max(r => r.Harvests)).ToArray();
                Assert.That(perDay[0], Is.GreaterThan(0), sim.Name);
                Assert.That(perDay[1], Is.GreaterThan(perDay[0]), sim.Name + ": dzień 2 bez zbiorów");
                Assert.That(perDay[2], Is.GreaterThan(perDay[1]), sim.Name + ": dzień 3 bez zbiorów");
            }
        }

        [Test]
        public void DetectorCatchesARealSoftlock()
        {
            var sim = new GardenSim("sztuczny softlock", SimStrategy.Greedy, Daily);
            G.Set(sim.Save, "unlockedSpecies", new[] { "rose" });
            G.Set(sim.Save, "coins", 0);
            Assert.That(sim.Softlocked(), Is.True, "brak monet na różę, brak plonów, pusto na rabatach");
            G.Set(sim.Save, "coins", 35);
            Assert.That(sim.Softlocked(), Is.False);
        }

        [Test]
        public void SimulationIsDeterministic()
        {
            var again = new GardenSim("zachłanny", SimStrategy.Greedy, Daily).Run();
            Assert.That(Csv(new[] { again }), Is.EqualTo(Csv(new[] { Variants[0] })));
        }

        [Test]
        public void WritesTheHourlyReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-3-dni.csv"), Csv(Variants), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-3-dni-tabele.md"), Markdown(Variants), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-3-dni.csv")), Is.True);
        }

        public static string Csv(IEnumerable<GardenSim> sims)
        {
            var text = new StringBuilder("wariant;godzina;zegar;minuty_gry;monety;punkty_madrosci;poziom;odkryte_gatunki;nowe_odkrycia;rabaty;wolne_rabaty;posadzone;dojrzale;plony_w_koszyku;nasiona;zbiory;sprzedaz_monet;prosby_haliny;rozdzial\n");
            foreach (var sim in sims)
                foreach (var r in sim.Rows)
                    text.Append(string.Join(";", r.Variant, r.Hour, r.Clock, r.ActiveMinutes, r.Coins, r.Points, r.Level, r.Unlocked, r.NewUnlocks, r.Beds, r.EmptyBeds, r.Planted, r.Ripe, r.Basket, r.Seeds, r.Harvests, r.SoldCoins, r.Orders, r.Chapter + 1)).Append('\n');
            return text.ToString();
        }

        static string Markdown(IEnumerable<GardenSim> sims)
        {
            var md = new StringBuilder();
            md.Append("| Wariant | Minuty gry | Monety D1/D2/D3 | Poziom D3 | Punkty D3 | Rabaty D3 | Zbiory D3 | Sprzedaż | Prośby | Rozdziały | Pierwsza para | Poziom 2 / 3 / 5 | Dotknięcia |\n|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---|---|---:|\n");
            foreach (var sim in sims)
            {
                var end = sim.Rows.Last();
                string coins = string.Join(" / ", new[] { 24, 48, 72 }.Select(h => sim.Rows.First(r => r.Hour == h).Coins));
                md.Append("| " + sim.Name + " | " + end.ActiveMinutes + " | " + coins + " | " + end.Level + " | " + end.Points + " | " + end.Beds + " | " + end.Harvests + " | " + end.SoldCoins + " | " + end.Orders + " | " + sim.StoryClaims
                    + " | " + sim.FirstAt("expand8") + " | " + sim.FirstAt("level2") + " · " + sim.FirstAt("level3") + " · " + sim.FirstAt("level5") + " | " + sim.TapCount + " |\n");
            }
            foreach (var sim in sims)
            {
                md.Append("\n### " + sim.Name + "\n\n");
                md.Append("Zdarzenia:\n\n");
                foreach (var e in sim.Events) md.Append("- " + e + "\n");
                if (sim.Notes.Count > 0) { md.Append("\nUwagi:\n\n"); foreach (var n in sim.Notes.Distinct()) md.Append("- " + n + "\n"); }
                if (sim.Problems.Count > 0) { md.Append("\nPROBLEMY:\n\n"); foreach (var p in sim.Problems.Take(30)) md.Append("- " + p + "\n"); }
                md.Append("\n| Godz. | Zegar | Min. gry | Monety | Punkty | Poziom | Odkryte | Nowe | Rabaty | Wolne | Dojrzałe | Koszyk | Nasiona | Zbiory | Sprzedaż | Prośby | Rozdział |\n|---:|---|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|\n");
                foreach (var r in sim.Rows)
                    md.Append("| " + r.Hour + " | " + r.Clock + " | " + r.ActiveMinutes + " | " + r.Coins + " | " + r.Points + " | " + r.Level + " | " + r.Unlocked + " | " + r.NewUnlocks + " | " + r.Beds + " | " + r.EmptyBeds + " | " + r.Ripe + " | " + r.Basket + " | " + r.Seeds + " | " + r.Harvests + " | " + r.SoldCoins + " | " + r.Orders + " | " + (r.Chapter + 1) + " |\n");
            }
            return md.ToString();
        }
    }
}
