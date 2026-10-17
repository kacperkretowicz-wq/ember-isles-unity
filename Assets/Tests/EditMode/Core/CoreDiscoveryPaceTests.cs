using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // T24 — tempo odkryć gatunków (Kacper 16.10 23:40 pkt 5–6, Docs/Tests/SYMULACJA_ODKRYCIA.md):
    // najwyżej 2 nowe gatunki w jednej chwili, a strażnik tempa #48 trzyma ≥ 8 chwil z nowością w pierwszych 3 h
    // u każdego gracza i na każdym seedzie. Reguła: GardenProgressionRules.PaceDiscoveries; progi: GardenEconomyModel.DiscoveryLevels.
    public class CoreDiscoveryPaceTests
    {
        const double Minute = 60000d, Hour = 3600000d;
        static int MaxAtOnce => (int)G.StaticField("GardenProgressionRules", "MaxSpeciesAtOnce");
        static double Gap => (double)G.StaticField("GardenProgressionRules", "SpeciesGapMinutes");

        // Zapis na wskazanym stopniu Mądrości z daną liczbą zbiorów; celebrated = stopień już uczczony (bez awansu i prezentów).
        // Rzodkiewka (próg 0) jest już odkryta — jak w grze po pierwszym sprawdzeniu postępu.
        static object SaveAt(int level, int harvests, int celebrated)
        {
            var save = Saves.EmptyStart();
            G.Call("GardenProgressionRules", "Advance", save);
            Assert.That((string[])G.Get(save, "unlockedSpecies"), Does.Contain("radish"));
            G.Set(save, "wisdom", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points"));
            G.Set(save, "carePoints", 0);
            G.Set(save, "harvests", harvests);
            G.Call("GardenProgressionRules", "Ensure", save);
            G.Set(G.Get(save, "progression"), "celebrated", celebrated);
            Assert.That(Saves.Level(save), Is.EqualTo(level));
            return save;
        }
        static string[] Advance(object save, double at) => (string[])G.Get(G.Call("GardenProgressionRules", "Advance", save, at), "species");
        static string[] Unlocked(object save) => (string[])G.Get(save, "unlockedSpecies");
        static int Waiting(object save) => (int)G.Call("GardenProgressionRules", "WaitingDiscoveries", save);

        [Test]
        public void LongBreakRevealsAtMostTwoAndTheRestWaitsTenMinutesEach()
        {
            // Po nocy offline: 200 zbiorów i stopień 4 bez awansu — gotowych jest kilkanaście gatunków naraz.
            var save = SaveAt(4, 200, 4);
            double t = Saves.Now;
            int ready = Waiting(save);
            Assert.That(ready, Is.GreaterThanOrEqualTo(10), "kolejka po długiej przerwie");
            var first = Advance(save, t);
            Assert.That(first.Length, Is.EqualTo(1), "bez awansu i prezentu: jeden gatunek z kolejki");
            Assert.That(first[0], Is.EqualTo("chives"), "kolejka w kolejności planu: najniższy próg zbiorów (szczypiorek 16)");
            Assert.That(Advance(save, t + 30000), Is.Empty, "ta sama chwila — nic więcej");
            Assert.That(Advance(save, t + (Gap - 1) * Minute), Is.Empty, "przed upływem przerwy kolejka czeka");
            Assert.That(Advance(save, t + Gap * Minute).Length, Is.EqualTo(1), "po przerwie kolejny gatunek");
            Assert.That(Waiting(save), Is.EqualTo(ready - 2));
            // Bez zegara (katalog, testy reguł, dowody) — wszystko naraz, jak przed T24.
            var catalog = Advance(save, double.NaN);
            Assert.That(catalog.Length, Is.EqualTo(ready - 2));
            Assert.That(Waiting(save), Is.Zero);
        }

        [Test]
        public void LevelGiftComesWithItsLevelUpAndKeepsTheLimitOfTwo()
        {
            // Stopień 1 → 2 z prezentem bazylii (Gift(2)), chwilę po odkryciu z kolejki: bazylia przychodzi z awansem, sadzonka od razu rośnie.
            var save = SaveAt(1, 40, 1);
            double t = Saves.Now;
            Assert.That(Advance(save, t), Is.EqualTo(new[] { "chives" }));
            G.Set(save, "wisdom", 30); // próg stopnia 2
            var levelUp = G.Call("GardenProgressionRules", "Advance", save, t + 2 * Minute);
            var species = (string[])G.Get(levelUp, "species");
            Assert.That(G.Get<int>(levelUp, "level"), Is.EqualTo(2));
            Assert.That((string[])G.Get(levelUp, "giftSpecies"), Is.EqualTo(new[] { "basil" }));
            Assert.That(species, Does.Contain("basil"), "gatunek z prezentu odkryty razem z awansem (bez czekania 10 min)");
            Assert.That(species.Length, Is.LessThanOrEqualTo(MaxAtOnce));
            Assert.That(species, Is.EqualTo(new[] { "cucumber", "basil" }), "awans otwiera kolejkę: prezent + jeden z kolejki = 2");
            Assert.That(Unlocked(save), Does.Contain("basil"));
            // Ta sama chwila: limit 2 wyczerpany, kolejka czeka.
            Assert.That(Advance(save, t + 2 * Minute + 1000), Is.Empty);
        }

        [Test]
        public void ThreeLevelsAtOnceStillRevealTwo()
        {
            // Nagroda rozdziału może przeskoczyć kilka stopni naraz (1 → 4): prezenty bazylia i cynia + kolejka. Najwyżej 2 w tej chwili.
            var save = SaveAt(1, 100, 1);
            G.Set(save, "wisdom", 135); // stopień 4
            var change = G.Call("GardenProgressionRules", "Advance", save, Saves.Now);
            var species = (string[])G.Get(change, "species");
            Assert.That(species.Length, Is.EqualTo(MaxAtOnce));
            Assert.That(species, Is.EquivalentTo(new[] { "basil", "zinnia" }), "oba prezenty awansów, kolejka czeka");
            Assert.That((string[])G.Get(change, "giftSpecies"), Is.EquivalentTo(new[] { "basil", "zinnia" }));
        }

        [Test]
        public void ClockBackOrOldSaveNeverBlocksDiscoveries()
        {
            var save = SaveAt(3, 100, 3);
            double t = Saves.Now;
            Assert.That(Advance(save, t).Length, Is.EqualTo(1));
            // Zegar cofnięty o dobę: chwila odkrycia „z przyszłości” liczy się od teraz, nie blokuje odkryć na dobę.
            Assert.That(Advance(save, t - 24 * Hour).Length, Is.EqualTo(1));
            // Stary zapis bez pól tempa (JsonUtility = 0): kolejne odkrycie od razu.
            var old = SaveAt(3, 100, 3);
            G.Set(G.Get(old, "progression"), "speciesAtMs", 0d);
            G.Set(G.Get(old, "progression"), "speciesInMoment", 0);
            Assert.That(Advance(old, t).Length, Is.EqualTo(1));
            // Zły zegar: nie zgaduje — katalog bez tempa (gra i tak podaje NowMs()).
            Assert.That(Advance(SaveAt(3, 100, 3), double.PositiveInfinity).Length, Is.GreaterThan(2));
        }

        [Test]
        public void EarlySpeciesHaveASecondWayThroughLevelThree()
        {
            // Gracz sadzący długie uprawy: 14 zbiorów na stopniu 3. Przed zmianą czekała tylko mięta i koper; teraz też sałata, aksamitka,
            // żonkil i rumianek (progi zbiorów bez zmian: 32/40/52/60).
            var levelThree = Advance(SaveAt(3, 14, 3), double.NaN);
            var levelTwo = Advance(SaveAt(2, 14, 2), double.NaN);
            Assert.That(levelTwo, Is.EqualTo(new[] { "basil" }), "na stopniu 2: tylko bazylia (prezent stopnia 2); reszta wymaga progu zbiorów");
            Assert.That(levelThree.Except(levelTwo), Is.EquivalentTo(new[] { "lettuce", "marigold", "chamomile", "mint", "daffodil", "dill" }));
            foreach (var id in new[] { "lettuce", "marigold", "daffodil", "chamomile" })
                Assert.That(G.Get<int>(G.Call("GardenProgressionRules", "EffectiveSpecies", id), "level"), Is.EqualTo(3), id);
        }

        // ---------- odbiór na symulacji 7 dni (jak #58): wszystkie wersje gry × gracze × seedy × start 120/12 monet ----------

        public static readonly int[] StartCoins = { 120, 12 };
        public sealed class Run
        {
            public readonly string Build, BuildName; public readonly CoreMapUnlockSimulationTests.Player Player; public readonly uint Seed; public readonly int Coins; public readonly GardenSim Sim;
            public Run(string build, string buildName, CoreMapUnlockSimulationTests.Player player, uint seed, int coins, GardenSim sim) { Build = build; BuildName = buildName; Player = player; Seed = seed; Coins = coins; Sim = sim; }
            public CoreTempoTests.Variant Variant => new CoreTempoTests.Variant(Sim.Name, Sim, Player.Reasonable, Player.MaxBeds);
            public int Start => Math.Max(0, Sim.TutorialDoneMinute);
            public int Moments => CoreTempoTests.Moments(Sim, Start, CoreTempoTests.FirstHours).Length;
        }

        static GardenSim Simulate(string build, CoreMapUnlockSimulationTests.Player p, uint seed, int coins, bool pace) =>
            new GardenSim((pace ? "" : "przed: ") + build + ", " + p.Name + ", seed " + seed + ", start " + coins, p.Strategy, p.Sessions, CoreStallTuningTests.Days,
                sales: SimSales.Stall, build: build, pacePlaces: true, startCoins: coins, seed: seed, paceDiscoveries: pace).Run();

        static Run[] after, before;
        // „Po”: gra z tempem odkryć — 4 wersje × 6 graczy × 6 seedów × 2 starty = 288 przebiegów.
        public static Run[] After => after ?? (after = CoreMapUnlockSimulationTests.Builds.SelectMany(b => CoreMapUnlockSimulationTests.Players.SelectMany(p =>
            CoreStallTuningTests.Seeds.SelectMany(seed => StartCoins.Select(coins => new Run(b.id, b.name, p, seed, coins, Simulate(b.id, p, seed, coins, true)))))).ToArray());
        // „Przed” (#58): plan 1.0, 6 graczy × 6 seedów, start 120.
        public static Run[] Before => before ?? (before = CoreMapUnlockSimulationTests.Players.SelectMany(p =>
            CoreStallTuningTests.Seeds.Select(seed => new Run("Plan10", "plan 1.0", p, seed, 120, Simulate("Plan10", p, seed, 120, false)))).ToArray());

        [Test]
        public void EveryPlayerOnEverySeedKeepsTheTempo()
        {
            var problems = new List<string>();
            foreach (var run in After)
            {
                var sim = run.Sim;
                if (sim.Problems.Count > 0 || sim.SoftlockMinutes > 0) problems.Add(sim.Name + ": " + string.Join("; ", sim.Problems.Take(3)) + " softlock " + sim.SoftlockMinutes);
                // Pełny strażnik #48 (z dopiskami T24: ≥ 8 chwil u każdego gracza, ≤ 2 gatunki naraz przez cały tydzień).
                problems.AddRange(CoreTempoTests.Violations(run.Variant));
                if (run.Moments < CoreTempoTests.MinMoments) problems.Add(sim.Name + ": " + run.Moments + " chwil w 3 h");
                if (CoreTempoTests.SpeciesAtOnce(sim) > MaxAtOnce) problems.Add(sim.Name + ": " + CoreTempoTests.SpeciesAtOnce(sim) + " gatunki naraz");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems.Take(30)));
            Assert.That(After.Length, Is.EqualTo(4 * 6 * 6 * 2));
        }

        [Test]
        public void RevealsAreTenMinutesApartUnlessALevelUpBringsThem()
        {
            // Z kolejki najwcześniej co SpeciesGapMinutes zegara (przerwa między sesjami też się liczy); wyjątek: awans (prezent
            // i otwarcie kolejki) — to i tak chwila z nowością.
            foreach (var run in After.Where(r => r.Seed == CoreStallTuningTests.Seeds[0]))
            {
                var moments = run.Sim.Novelties.Where(n => n.Kind == "gatunek").GroupBy(n => n.ActiveMinute).Select(g => (minute: g.Key, clock: ClockMinutes(g.First().Clock))).ToList();
                var levels = new HashSet<int>(run.Sim.Novelties.Where(n => n.Kind == "poziom").Select(n => n.ActiveMinute));
                for (int i = 1; i < moments.Count; i++)
                    if (moments[i].clock - moments[i - 1].clock < Gap && !levels.Contains(moments[i].minute))
                        Assert.Fail(run.Sim.Name + ": odkrycia w " + moments[i - 1].minute + " i " + moments[i].minute + " min gry bez awansu");
            }
        }

        // „D3 13:05” → minuty zegara od startu symulacji.
        static int ClockMinutes(string clock)
        {
            int day = int.Parse(clock.Substring(1, clock.IndexOf(' ') - 1), CultureInfo.InvariantCulture);
            var time = clock.Substring(clock.IndexOf(' ') + 1).Split(':');
            return (day - 1) * 1440 + int.Parse(time[0], CultureInfo.InvariantCulture) * 60 + int.Parse(time[1], CultureInfo.InvariantCulture);
        }

        [Test]
        public void BeforeTheChangeBurstsAndThinHoursWereReal()
        {
            // Wzorzec „przed” (#58) pokazuje problem, który naprawiamy — inaczej strażnik nic by nie dowodził.
            Assert.That(Before.Any(r => CoreTempoTests.SpeciesAtOnce(r.Sim) >= 3), Is.True, "przed: zbieg 3+ gatunków naraz");
            Assert.That(Before.Any(r => r.Moments < CoreTempoTests.MinMoments), Is.True, "przed: gracze z < 8 chwilami w 3 h");
            var known = Before.First(r => r.Player.Name == "rozrzutny 135 min" && r.Seed == CoreStallTuningTests.Seeds[0]).Sim;
            var burst = known.Novelties.Where(n => n.Kind == "gatunek").GroupBy(n => n.ActiveMinute).OrderByDescending(g => g.Count()).First();
            Assert.That(burst.Select(n => n.Id).OrderBy(id => id, StringComparer.Ordinal), Is.EqualTo(new[] { "chives", "dill", "mint" }), "zbieg z #58 (65. min gry)");
            // Po zmianie ten sam gracz dostaje je po kolei.
            var now = After.First(r => r.Build == "Plan10" && r.Player.Name == "rozrzutny 135 min" && r.Seed == CoreStallTuningTests.Seeds[0] && r.Coins == 120).Sim;
            Assert.That(CoreTempoTests.SpeciesAtOnce(now), Is.LessThanOrEqualTo(MaxAtOnce));
        }

        [Test]
        public void PacingDoesNotSlowTheWeek()
        {
            // Tempo odkryć rozkłada gatunki, nie hamuje rozwoju: stopień 5 rozsądnego gracza w dniu 3 na każdym seedzie (#58),
            // pod koniec tygodnia wszystkie gatunki z dróg „ALBO stopień 3” są odkryte.
            foreach (var run in After.Where(r => r.Player.Reasonable && r.Coins == 120 && r.Build == "Plan10"))
            {
                Assert.That(CoreTempoTests.DayOf(run.Sim, "level5"), Is.EqualTo(3), run.Sim.Name);
                var unlocked = (string[])G.Get(run.Sim.Save, "unlockedSpecies");
                Assert.That(unlocked, Is.SupersetOf(new[] { "lettuce", "marigold", "daffodil", "chamomile", "mint", "dill" }), run.Sim.Name);
            }
        }

        [Test]
        public void WritesTheDiscoveryReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-odkrycia-tabele.md"), Report(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-odkrycia.csv"), Csv(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-odkrycia-tabele.md")), Is.True);
        }

        static string Timeline(Run run) => string.Join("; ", run.Sim.Novelties.Where(n => n.ActiveMinute > run.Start && n.ActiveMinute <= CoreTempoTests.FirstHours)
            .GroupBy(n => n.ActiveMinute).Select(g => g.Key + ": " + string.Join(", ", g.Select(n => n.Kind + " " + n.Id))));

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("## Podsumowanie po zmianie (4 wersje gry × 6 seedów × start 120/12 monet)\n\n| Gracz | Start | Przebiegi | Chwile w 3 h: min–maks | Chwile w 1. h: maks | Gatunki naraz: maks | Naruszenia strażnika | Stopień 5 (dni) | Monety D7 (średnio) |\n|---|---:|---:|---|---:|---:|---:|---|---:|\n");
            foreach (var group in After.GroupBy(r => (r.Player.Name, r.Coins)))
            {
                var runs = group.ToArray();
                md.Append("| " + group.Key.Name + " | " + group.Key.Coins + " | " + runs.Length + " | " + runs.Min(r => r.Moments) + "–" + runs.Max(r => r.Moments)
                    + " | " + runs.Max(r => CoreTempoTests.Moments(r.Sim, r.Start, r.Start + 60).Length) + " | " + runs.Max(r => CoreTempoTests.SpeciesAtOnce(r.Sim))
                    + " | " + runs.Sum(r => CoreTempoTests.Violations(r.Variant).Count) + " | " + string.Join(", ", runs.Select(r => CoreTempoTests.DayOf(r.Sim, "level5")).Distinct().OrderBy(d => d).Select(d => d == int.MaxValue ? "—" : "D" + d))
                    + " | " + (int)runs.Average(r => CoreTempoTests.EndOfDay(r.Sim, CoreStallTuningTests.Days).Coins) + " |\n");
            }
            md.Append("\n## Przed → po (plan 1.0, start 120 monet)\n\n| Gracz | Seed | Chwile w 3 h: przed → po | Gatunki naraz: przed → po | Zbiegi 3+ gatunków przed |\n|---|---:|---|---|---|\n");
            foreach (var b in Before)
            {
                var a = After.First(r => r.Build == "Plan10" && r.Coins == 120 && r.Player.Name == b.Player.Name && r.Seed == b.Seed);
                var bursts = b.Sim.Novelties.Where(n => n.Kind == "gatunek").GroupBy(n => n.ActiveMinute).Where(g => g.Count() >= 3)
                    .Select(g => g.Key + " min: " + string.Join(", ", g.Select(n => n.Id))).ToArray();
                md.Append("| " + b.Player.Name + " | " + b.Seed + " | " + b.Moments + " → " + a.Moments + " | " + CoreTempoTests.SpeciesAtOnce(b.Sim) + " → " + CoreTempoTests.SpeciesAtOnce(a.Sim)
                    + " | " + (bursts.Length == 0 ? "—" : string.Join("; ", bursts)) + " |\n");
            }
            md.Append("\n## Nowości do 180 min gry, główny seed (plan 1.0, start 120): przed / po\n\n");
            foreach (var b in Before.Where(r => r.Seed == CoreStallTuningTests.Seeds[0]))
            {
                var a = After.First(r => r.Build == "Plan10" && r.Coins == 120 && r.Player.Name == b.Player.Name && r.Seed == b.Seed);
                md.Append("- **" + b.Player.Name + "** — przed (" + b.Moments + " chwil): " + Timeline(b) + "\n  - po (" + a.Moments + " chwil): " + Timeline(a) + "\n");
            }
            md.Append("\n## Najmniej chwil po zmianie (każdy gracz, wszystkie wersje i seedy)\n\n");
            foreach (var group in After.GroupBy(r => r.Player.Name))
            {
                var worst = group.OrderBy(r => r.Moments).ThenBy(r => r.Sim.Name, StringComparer.Ordinal).First();
                md.Append("- " + worst.Sim.Name + " (" + worst.Moments + " chwil): " + Timeline(worst) + "\n");
            }
            return md.ToString();
        }

        public static string Csv()
        {
            var text = new StringBuilder("wariant;wersja;gracz;seed;start_monet;chwile_3h;chwile_1h;gatunki_naraz_maks;naruszenia;poziom5_dzien;monety_d7;odkryte_d7\n");
            foreach (var r in Before.Concat(After))
                text.Append(string.Join(";", r.Sim.PaceDiscoveries ? "po" : "przed", r.BuildName, r.Player.Name, r.Seed.ToString(CultureInfo.InvariantCulture), r.Coins, r.Moments,
                    CoreTempoTests.Moments(r.Sim, r.Start, r.Start + 60).Length, CoreTempoTests.SpeciesAtOnce(r.Sim), CoreTempoTests.Violations(r.Variant).Count,
                    CoreTempoTests.DayOf(r.Sim, "level5") == int.MaxValue ? "—" : CoreTempoTests.DayOf(r.Sim, "level5").ToString(CultureInfo.InvariantCulture),
                    CoreTempoTests.EndOfDay(r.Sim, CoreStallTuningTests.Days).Coins, CoreTempoTests.EndOfDay(r.Sim, CoreStallTuningTests.Days).Unlocked)).Append('\n');
            return text.ToString();
        }
    }
}
