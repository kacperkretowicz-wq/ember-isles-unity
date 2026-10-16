using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Strojenie straganu (Docs/Plan/MODEL_STRAGANU.md, Docs/Tests/SYMULACJA_STRAGAN.md). „Przed” = przebiegi #53
    // (CoreMapUnlockSimulationTests: koszyk bez limitu i kolejka klientek #48). „Po” = gra po zmianie: kupcy przy straganie
    // (GardenStallDemand, GardenStallTuning.Default) i tempo miejsc z zegarem (GardenMapUnlocks.PlaceGapHours).
    // Ten sam seed, te same sesje i ci sami gracze co #48/#53; strażnik tempa z #48 bez zmian.
    public class CoreStallTuningTests
    {
        public const int Days = 7;
        public static object Tuning(string name, int[] places, int lot, double minutes) => G.New("GardenStallTuning", name, places, lot, minutes);
        public static object Tuning(string name, int[] places, int lot, double minutes, int budget) => G.New("GardenStallTuning", name, places, lot, minutes, budget);
        public static object Default => G.StaticField("GardenStallTuning", "Default");
        static string NameOf(object tuning) => G.Get<string>(tuning, "name");
        static int Lot(object tuning) => G.Get<int>(tuning, "lotSize");
        static double Arrival(object tuning) => G.Get<double>(tuning, "arrivalMinutes");
        static int[] Places(object tuning) => (int[])G.Get(tuning, "PlacesByHouse");

        // Kandydaci przeglądu (miejsca dom L1/L2, sztuk w partii, minut do kolejnego kupca). Domyślny = wybrany na danych.
        public static object[] Candidates => candidates ?? (candidates = new[]
        {
            Tuning("D: partia 10 szt., co 15 min", new[] { 2, 4, 6, 10 }, 10, 15),
            Tuning("D30: partia 10 szt., co 30 min", new[] { 2, 4, 6, 10 }, 10, 30),
            Tuning("H40: 10 szt. i 40 monet, co 15 min", new[] { 2, 4, 6, 10 }, 10, 15, 40),
            Tuning("H50: 10 szt. i 50 monet, co 20 min", new[] { 2, 4, 6, 10 }, 10, 20, 50),
            Tuning("H60: 10 szt. i 60 monet, co 20 min (wybrany)", new[] { 2, 4, 6, 10 }, 10, 20, 60),
            Tuning("H60/22: 10 szt. i 60 monet, co 22 min", new[] { 2, 4, 6, 10 }, 10, 22, 60),
            Tuning("H70: 10 szt. i 70 monet, co 20 min", new[] { 2, 4, 6, 10 }, 10, 20, 70),
            Tuning("H60/1: 1/2 miejsca, 10 szt. i 60 monet, co 20 min", new[] { 1, 2, 3, 5 }, 10, 20, 60),
        });
        static object[] candidates;

        public sealed class Run
        {
            public readonly string Build, BuildName, Variant; public readonly CoreMapUnlockSimulationTests.Player Player; public readonly GardenSim Sim; public readonly object Tuning;
            public Run(string build, string buildName, string variant, CoreMapUnlockSimulationTests.Player player, GardenSim sim, object tuning)
            { Build = build; BuildName = buildName; Variant = variant; Player = player; Sim = sim; Tuning = tuning; }
            public CoreTempoTests.Variant TempoVariant => new CoreTempoTests.Variant(Sim.Name, Sim, Player.Reasonable, Player.MaxBeds);
        }

        static GardenSim Simulate(string name, CoreMapUnlockSimulationTests.Player p, string build, object tuning, int startCoins = 120) =>
            new GardenSim(name, p.Strategy, p.Sessions, Days, sales: SimSales.Stall, build: build, stallTuning: tuning, pacePlaces: true, startCoins: startCoins).Run();

        // „Po”: wszystkie profile wersji × gracze #53 z domyślnym strojeniem.
        static Run[] after, sweep, start55;
        public static Run[] After => after ?? (after = CoreMapUnlockSimulationTests.Builds.SelectMany(b => CoreMapUnlockSimulationTests.Players.Select(p =>
            new Run(b.id, b.name, "po", p, Simulate("po, " + b.name + ": " + p.Name, p, b.id, Default), Default))).ToArray());

        // Przegląd kandydatów: plan 1.0 i plan 1.0 + W2, wszyscy gracze.
        public static Run[] Sweep => sweep ?? (sweep = Candidates.SelectMany(t => new[] { ("Plan10", "plan 1.0"), ("PlanW2", "plan 1.0 + W2") }.SelectMany(b =>
            CoreMapUnlockSimulationTests.Players.Select(p => new Run(b.Item1, b.Item2, NameOf(t), p, Simulate(NameOf(t) + ", " + b.Item2 + ": " + p.Name, p, b.Item1, t), t)))).ToArray());

        // Start uszczuplony z draftu PR #55 (12 monet zamiast 120; stokrotka i tak kosztuje 0). Halina i pary jak w #53 — rozbieżności w raporcie.
        public static Run[] Start55 => start55 ?? (start55 = new[] { ("Today", "gra dziś"), ("Plan10", "plan 1.0") }.SelectMany(b =>
            CoreMapUnlockSimulationTests.Players.Where(p => p.Strategy == SimStrategy.Greedy).Select(p =>
                new Run(b.Item1, b.Item2, "start #55", p, Simulate("start #55 (12 monet), " + b.Item2 + ": " + p.Name, p, b.Item1, Default, 12), Default))).ToArray());

        static IEnumerable<Run> AllAfter => After.Concat(Start55);
        static SimRow EndOfDay(GardenSim sim, int day) => CoreTempoTests.EndOfDay(sim, day);
        static IEnumerable<SimMapEvent> Bought(GardenSim sim) => sim.MapEvents.Where(e => e.What == "kupiono");
        public static int PlacesInWeekOne(GardenSim sim) => Bought(sim).Count(e => e.Day <= 7);
        public static long Income(GardenSim sim) => CoreMapUnlockSimulationTests.Income(sim);
        public static double HalinaShare(GardenSim sim) => CoreMapUnlockSimulationTests.HalinaShare(sim);

        // ---------- testy ----------

        [Test]
        public void TunedRunsHaveNoSoftlockAndCoinsBalance()
        {
            foreach (var run in AllAfter.Concat(Sweep))
            {
                var sim = run.Sim;
                Assert.That(sim.Problems, Is.Empty, sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(20)));
                Assert.That(sim.SoftlockMinutes, Is.Zero, sim.Name);
                Assert.That(sim.TutorialDoneMinute, Is.GreaterThanOrEqualTo(0), sim.Name);
                SimRow previous = null;
                foreach (var row in sim.Rows)
                {
                    Assert.That(row.Coins, Is.EqualTo(sim.StartCoins + row.SoldCoins + row.OrderCoins + row.StoryCoins + row.LevelCoins + row.RabbitCoins - row.SeedCoins - row.PairCoins - row.UnlockCoins), sim.Name + ": bilans godz. " + row.Hour);
                    if (previous != null && previous.ActiveMinutes == row.ActiveMinutes)
                        Assert.That((row.Coins, row.MapBought, row.SoldCoins), Is.EqualTo((previous.Coins, previous.MapBought, previous.SoldCoins)), sim.Name + ": offline nic się nie sprzedaje i nie kupuje");
                    previous = row;
                }
            }
        }

        [Test]
        public void WritesTheStallReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-stragan.csv"), Csv(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-stragan-tabele.md"), Report(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-stragan-tabele.md")), Is.True);
        }

        // ---------- raport ----------

        static string Days4(GardenSim sim, Func<SimRow, int> value) => string.Join(" / ", new[] { 1, 3, 5, 7 }.Select(d => value(EndOfDay(sim, d))));
        static string Purchases(GardenSim sim) { var b = Bought(sim).Select(e => e.Id + " D" + e.Day).ToArray(); return b.Length == 0 ? "—" : string.Join(", ", b); }
        static string Pct(double value) => (100 * value).ToString("0", CultureInfo.InvariantCulture) + "%";

        public static string Row(string label, string build, string player, GardenSim sim)
        {
            var violations = CoreTempoTests.Violations(new CoreTempoTests.Variant(sim.Name, sim, player.StartsWith("rozsądny", StringComparison.Ordinal), player.Contains("135") ? CoreTempoTests.Week1MaxBeds + 2 : CoreTempoTests.Week1MaxBeds));
            return "| " + label + " | " + build + " | " + player + " | " + Days4(sim, r => r.Coins) + " | " + EndOfDay(sim, 3).IdleCoins + " / " + EndOfDay(sim, 7).IdleCoins
                + " | " + sim.SoldCoins + " (" + sim.StallPieces + " szt. / " + sim.StallLots + " partii) | " + Purchases(sim) + " | " + PlacesInWeekOne(sim) + " | " + EndOfDay(sim, 7).Basket + " / " + sim.MaxBasket
                + " | " + sim.FulfilledOrders + " / " + sim.OrderCoins + " / " + Pct(HalinaShare(sim)) + " | " + sim.LowCoinMinutes + " | " + EndOfDay(sim, 7).Level + " / " + EndOfDay(sim, 7).Beds
                + " | " + sim.SoftlockMinutes + " | " + CoreTempoTests.DayOf(sim, "level5") + " | " + sim.SeedCoins + " | " + string.Join(", ", sim.PlantedBySpecies.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + " " + x.Value)) + " | " + (violations.Count == 0 ? "brak" : string.Join("; ", violations)) + " |";
        }

        const string Header = "| Wariant | Profil | Gracz | Monety D1/D3/D5/D7 | Bez celu D3/D7 | Sprzedaż (tydz.) | Zakupy (dzień) | Miejsca w tyg. 1 | Koszyk D7 / maks. | Halina: prośby / monety / udział | Min. < 10 monet | Stopień / rabaty D7 | Softlock (min) | Poziom 5 (dzień) | Nasiona (monety) | Najczęściej sadzone | Naruszenia tempa |\n|---|---|---|---|---|---:|---|---:|---|---|---:|---|---:|---:|---:|---|---|\n";

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("## Przegląd kandydatów (plan 1.0 i plan 1.0 + W2)\n\n").Append(Header);
            foreach (var run in Sweep) md.Append(Row(run.Variant, run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Po strojeniu — wszystkie profile (" + NameOf(Default) + ")\n\n").Append(Header);
            foreach (var run in After) md.Append(Row("po", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Przed — #53 (koszyk bez limitu) i kolejka klientek #48\n\n").Append(Header);
            foreach (var run in CoreMapUnlockSimulationTests.Runs) md.Append(Row("przed: koszyk", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            foreach (var run in CoreMapUnlockSimulationTests.Customers) md.Append(Row("przed: klientki #48", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Start uszczuplony z PR #55 (12 monet)\n\n").Append(Header);
            foreach (var run in Start55) md.Append(Row("start #55", run.BuildName, run.Player.Name, run.Sim)).Append('\n');
            md.Append("\n## Chwile z 3+ nowościami (bez awansów) do 180 min gry\n\n");
            foreach (var run in AllAfter.Concat(Sweep))
                foreach (var group in run.Sim.Novelties.Where(n => n.Kind != "poziom" && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Where(g => g.Count() >= 3))
                    md.Append("- " + run.Sim.Name + ": " + group.Key + " min (" + group.First().Clock + "): " + string.Join(", ", group.Select(n => n.Kind + " " + n.Id)) + "\n");
            md.Append("\n## Nowości rozsądnego gracza do 180 min gry (plan 1.0)\n\n");
            foreach (var run in Sweep.Concat(After).Where(r => r.Build == "Plan10" && r.Player.Reasonable))
            {
                int start = run.Sim.TutorialDoneMinute;
                md.Append("- " + run.Sim.Name + " (" + CoreTempoTests.Moments(run.Sim, start, CoreTempoTests.FirstHours).Length + " chwil): "
                    + string.Join("; ", run.Sim.Novelties.Where(n => n.ActiveMinute > start && n.ActiveMinute <= CoreTempoTests.FirstHours).GroupBy(n => n.ActiveMinute).Select(g => g.Key + ": " + string.Join(", ", g.Select(n => n.Kind + " " + n.Id))))).Append('\n');
            }
            md.Append("\n## Zdarzenia mapy — po strojeniu\n");
            foreach (var run in AllAfter)
            {
                md.Append("\n### " + run.Sim.Name + "\n\n");
                var events = run.Sim.MapEvents.Where(e => e.What == "kupiono" || e.What == "oferta").ToList();
                if (events.Count == 0) md.Append("- brak zakupów miejsc\n");
                foreach (var e in events) md.Append("- " + e.Clock + " (" + e.ActiveMinute + " min gry, stopień " + e.Level + ", monety " + e.Coins + "): " + (e.What == "kupiono" ? "kupiono " : "Halina proponuje ") + e.Id + "\n");
            }
            return md.ToString();
        }

        public static string Csv()
        {
            var text = new StringBuilder("wariant;profil_wersji;gracz;dzien;minuty_gry;monety;bez_celu;sprzedaz_monet;prosby_haliny;monety_halina;koszyk;poziom;rabaty;kupione_miejsca;wydane_na_miejsca;cel_haliny\n");
            foreach (var run in AllAfter.Concat(Sweep))
                for (int day = 1; day <= Days; day++)
                {
                    var r = EndOfDay(run.Sim, day);
                    text.Append(string.Join(";", run.Variant, run.BuildName, run.Player.Name, day, r.ActiveMinutes, r.Coins, r.IdleCoins, r.SoldCoins, r.Orders, r.OrderCoins, r.Basket, r.Level, r.Beds, r.MapBought, r.UnlockCoins, r.Goal)).Append('\n');
                }
            return text.ToString();
        }
    }
}
