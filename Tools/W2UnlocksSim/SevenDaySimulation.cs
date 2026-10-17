using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Ember.Onboarding;
using Ember.OnboardingSim;
using Ember.W2Unlocks;
using Ember.W2Unlocks.Tests;
using NUnit.Framework;

namespace Ember.W2UnlocksSim
{
    internal sealed class WeekResult
    {
        public int minutesPerDay { get; set; }
        public string variant { get; set; }
        public bool tutorialFinished { get; set; }
        public bool stuck { get; set; }
        public int maxConcurrentGoals { get; set; }
        public int maxRevealsInTenActiveMinutes { get; set; }
        public int systemsFirstWeek { get; set; }
        public List<long> r8NoveltyActiveSeconds { get; set; } = new List<long> { 0 };
        public long minR8NoveltyGapSeconds { get; set; }
        public int maxR8NoveltiesInTenActiveMinutes { get; set; }
        public int clearedObstacles { get; set; }
        public int coins { get; set; }
        public int salesRevenue { get; set; }
        public int expansionCost { get; set; }
        public int beds { get; set; }
        public int offlineIncome { get; set; }
        public long activeSeconds { get; set; }
        public string[] purchases { get; set; }
        public List<string> events { get; set; } = new List<string>();
        public List<int> coinsAtDayEnd { get; set; } = new List<int>();
    }

    internal static class SevenDaySimulation
    {
        internal static WeekResult Simulate(int minutes, bool zeroResources = false)
        {
            if (!new[] { 15, 45, 90, 135 }.Contains(minutes)) throw new ArgumentOutOfRangeException(nameof(minutes));
            var catalog = W2TestData.Catalog(); var program = W2TestData.Program(); var config = W2TestData.Config();
            var tutorial = OnboardingMachine.Create(program, config, W2TestData.Epoch);
            var machine = W2Machine.Create(catalog, tutorial);
            var world = new SimulationWorld(config); world.ApplyRewards(tutorial);
            if (zeroResources) { world.coins = 0; world.ordinarySeeds = 0; world.water = 0; }
            int startingCoins = world.coins;
            var wallet = new TestWallet { coins = world.coins };
            var result = new WeekResult { minutesPerDay = minutes, variant = zeroResources ? "zero_zasobow" : "start" };
            var reveals = new List<long>();
            long now = W2TestData.Epoch;
            Action<string> log = message => result.events.Add(Label(now) + ": " + message);
            world.report = log;
            log("6 pustych grządek; uprawa i stragan działają, 2 systemy bazowe; saldo " + world.coins);
            int sessions = minutes == 15 ? 1 : 3, length = minutes / sessions * 60;
            var noted = new HashSet<string>();
            bool tradeIntroductionRecorded = false;
            for (int day = 0; day < 7; day++)
            {
                for (int session = 0; session < sessions; session++)
                {
                    long start = W2TestData.Epoch + day * 86400L + session * 6 * 3600;
                    machine = W2TestData.Restore(machine.ExportState()); tutorial = machine.Onboarding;
                    int beforeOffline = world.coins;
                    machine.Observe(start, 0, 1); // No invented XP-to-level conversion. First pair requires L1.
                    result.offlineIncome += world.coins - beforeOffline;
                    for (int offset = 0; offset < length; offset += 30)
                    {
                        now = start + offset;
                        var update = tutorial.Advance(now, now - tutorial.UtcSeconds, world.facts);
                        Record(update, tutorial, result, reveals, log);
                        world.ApplyRewards(tutorial);
                        machine.Observe(now, 0, 1);
                        if (!tradeIntroductionRecorded && machine.ExportState().completedEventIds.Contains("tutorial-stragan"))
                        {
                            tradeIntroductionRecorded = true;
                            result.r8NoveltyActiveSeconds.Add(tutorial.ActiveSeconds);
                            log("wprowadzenie handlu r8 po co najmniej 10 aktywnych minutach; stragan działał od startu");
                        }
                        var active = tutorial.ActiveStep;
                        bool acted = false;
                        if (active != null && active.metric == "beds")
                        {
                            acted = Buy(machine, wallet, world, result, log);
                            if (!acted)
                            {
                                var reason = machine.PreparePurchase("para-08", "week-first-pair", wallet);
                                if (noted.Add("defer:" + reason)) log("opcjonalny zakup odłożony: " + reason + "; darmowa uprawa pozostaje dostępna");
                                acted = tutorial.DeferOptionalStep();
                            }
                        }
                        else if (active != null) acted = world.Act(active, now, tutorial);
                        if (!acted)
                        {
                            // Once the tutorial has finished it yields the SAME goal slot to W2.
                            acted = tutorial.Finished && !machine.IsPurchased("para-08") && Buy(machine, wallet, world, result, log);
                            if (!acted) world.Routine(now);
                        }
                        if (!world.HasFreeProgressPath(now)) result.stuck = true;
                        CountGoals(machine, result);
                        var after = tutorial.Advance(now, 0, world.facts);
                        Record(after, tutorial, result, reveals, log);
                        world.ApplyRewards(tutorial);
                        machine.Observe(now, 0, 1);
                        wallet.coins = world.coins;
                        // Deliberate early calls exercise purchase APIs, not only the selector.
                        var obstacle = catalog.entries.First(d => d.kind == "obstacle");
                        if (machine.PrepareClearing(obstacle.id, "early-obstacle", wallet) == W2Block.None)
                            throw new InvalidOperationException("Oczyszczanie weszło do tygodnia 1.");
                        if (machine.PreparePurchase("w2-X7-11", "early-market", wallet) == W2Block.None)
                            throw new InvalidOperationException("Sprzedaż niedziałającego targu.");
                        if (update.completedStepId.Length > 0 || after.completedStepId.Length > 0)
                        { machine = W2TestData.Restore(machine.ExportState()); tutorial = machine.Onboarding; }
                    }
                    now = start + length;
                    machine.Observe(now, 30, 1);
                }
                result.coinsAtDayEnd.Add(world.coins);
                now = W2TestData.Epoch + day * 86400L + (sessions - 1) * 6 * 3600 + length;
                log("koniec D" + (day + 1) + ": " + world.coins + " monet; " + world.facts.beds + " grządek; " + world.totalRevenue + " przychodu ze sprzedaży narastająco");
            }
            var state = machine.ExportState();
            result.tutorialFinished = tutorial.Finished;
            result.stuck |= !tutorial.Finished;
            result.systemsFirstWeek = tutorial.FirstWeekIntroductionCount;
            result.clearedObstacles = state.obstacles.Count(o => o.claimed);
            result.purchases = machine.PurchasedIds;
            result.coins = world.coins; result.salesRevenue = world.totalRevenue;
            result.expansionCost = world.expansionSpending; result.beds = world.facts.beds;
            result.activeSeconds = tutorial.ActiveSeconds;
            result.minR8NoveltyGapSeconds = result.r8NoveltyActiveSeconds.Zip(result.r8NoveltyActiveSeconds.Skip(1), (a, b) => b - a).DefaultIfEmpty(0).Min();
            result.maxR8NoveltiesInTenActiveMinutes = result.r8NoveltyActiveSeconds.Select(t =>
                result.r8NoveltyActiveSeconds.Count(other => other <= t && t - other < 600)).DefaultIfEmpty(0).Max();
            if (world.coins != startingCoins + world.totalRevenue - world.seedSpending - world.expansionSpending)
                throw new InvalidOperationException("Bilans nie zgadza się co do monety.");
            return result;
        }

        static bool Buy(W2Machine machine, TestWallet wallet, SimulationWorld world, WeekResult result, Action<string> log)
        {
            wallet.coins = world.coins;
            if (machine.PreparePurchase("para-08", "week-first-pair", wallet) != W2Block.None) return false;
            CountGoals(machine, result);
            // Round-trip the prepared intent BEFORE applying the wallet, as required by the host contract.
            var staged = W2TestData.Restore(machine.ExportState());
            if (OnboardingJson.Write(staged.Pending) != OnboardingJson.Write(machine.Pending)) throw new InvalidOperationException("Zmiana intencji po restarcie.");
            int before = wallet.coins;
            machine.ApplyPending(wallet);
            world.coins = wallet.coins;
            world.expansionSpending += before - wallet.coins;
            world.ApplyExternalExpansion(machine.BedsAfterPurchases);
            result.r8NoveltyActiveSeconds.Add(machine.Onboarding.ActiveSeconds);
            log("KUPIONO para-08 [A1+A2], koszt " + (before - wallet.coins) + ", saldo " + world.coins + "; 8 grządek dostępnych");
            return true;
        }

        static void CountGoals(W2Machine machine, WeekResult result)
        {
            var step = machine.Onboarding.ActiveStep;
            int goals = step == null ? 0 : 1;
            if (machine.Onboarding.ExternalGoalId.Length > 0 && !(step?.unlockSystemId == "plot_expansion" &&
                machine.Onboarding.ExternalGoalId == "w2:purchase:para-08")) goals++;
            result.maxConcurrentGoals = Math.Max(result.maxConcurrentGoals, goals);
        }

        static void Record(OnboardingUpdate update, OnboardingMachine machine, WeekResult result, List<long> reveals, Action<string> log)
        {
            if (update.completedStepId.Length > 0) log("ukończono " + update.completedStepId);
            if (update.previewedSystemId.Length > 0) log("zapowiedź zablokowanej rozbudowy " + update.previewedSystemId);
            if (update.unlockedSystemId.Length > 0) log("samouczek udostępnia funkcję " + update.unlockedSystemId + "; zakup sprawdza dodatkowo r8/D3");
            int count = (update.previewedSystemId.Length > 0 ? 1 : 0) + (update.unlockedSystemId.Length > 0 ? 1 : 0);
            for (int i = 0; i < count; i++) reveals.Add(machine.ActiveSeconds);
            result.maxRevealsInTenActiveMinutes = Math.Max(result.maxRevealsInTenActiveMinutes,
                reveals.Count(t => machine.ActiveSeconds - t < 600));
        }

        internal static bool Passed(WeekResult r) => r.tutorialFinished && !r.stuck && r.maxConcurrentGoals <= 1 &&
            r.maxRevealsInTenActiveMinutes <= 1 && r.systemsFirstWeek <= 3 && r.clearedObstacles == 0 &&
            r.r8NoveltyActiveSeconds.Count == 3 && r.minR8NoveltyGapSeconds >= 600 && r.maxR8NoveltiesInTenActiveMinutes <= 1 &&
            r.offlineIncome == 0 && r.coins >= 0 && r.activeSeconds == r.minutesPerDay * 60L * 7 &&
            r.purchases.All(id => id == "para-08");

        internal static int Run(string output)
        {
            var results = new List<WeekResult>();
            foreach (bool zero in new[] { false, true }) foreach (int minutes in new[] { 15, 45, 90, 135 }) results.Add(Simulate(minutes, zero));
            File.WriteAllText(Path.Combine(output, "symulacja-7-dni.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            var report = new StringBuilder("# Symulacja W2, D1–D7\n\n");
            report.AppendLine("Nowy deterministyczny wynik czystego C#. Profile 15 = 1×15 min; 45/90/135 = 3×15/30/45 min, w odstępach 6 h. Jedna czynność co 30 s. Zegar UTC, dzień = 24 h wieku ogrodu. Powrót nie dodaje aktywnego czasu. Portfel i przychód używają modelu z Tools/OnboardingSim; ceny W2 wyłącznie z catalog-r8.json. Stan W2 i samouczka jest odtwarzany między sesjami, po krokach i przy intencji zakupu. Model upraw/paragonów portfela pozostaje w pamięci. To nie jest test dysku ani prognoza ekonomii PR #48/gałęzi Claude.");
            report.AppendLine();
            report.AppendLine("Model minimalnego plonu 1, darmowej stokrotki, gotowej studni, bez stresu i pojemności magazynu. Wycena i odstęp sprzedaży są niezmienionymi wejściami samouczek-konfiguracja.json. Poziom pozostaje L1: nie wymyślamy przelicznika XP z aktywnych minut. Wariant zero zeruje monety, zwykłe nasiona i wodę, zachowując pierwszy prezent. Ceny produkcyjne nie są zmieniane.");
            report.AppendLine();
            report.AppendLine("| Min/dzień | Wariant | Utknął | Cele max | Systemy D1–D7 | Monety D7 | Zakupy | Oczyszczone | Offline monety |");
            report.AppendLine("|---:|---|---|---:|---:|---:|---|---:|---:|");
            foreach (var r in results)
            {
                report.AppendLine($"| {r.minutesPerDay} | {r.variant} | {(r.stuck ? "TAK" : "nie")} | {r.maxConcurrentGoals} | {r.systemsFirstWeek} | {r.coins} | {string.Join(", ", r.purchases)} | {r.clearedObstacles} | {r.offlineIncome} |");
                Console.WriteLine($"{r.minutesPerDay} {r.variant}: {(Passed(r) ? "PASS" : "FAIL")}; saldo={r.coins}; zakupy={string.Join(",", r.purchases)}; cele={r.maxConcurrentGoals}; systemy={r.systemsFirstWeek}");
            }
            report.AppendLine();
            report.AppendLine("Brak oczyszczania w tym raporcie jest wymaganym wynikiem r8: mechanika zaczyna się od D8. Testy osobno sprawdzają D8 i pełny cykl krzaka, kamienia i drzewa. Brak zakupu przy braku monet nie oznacza utknięcia: samouczek ma Później i darmową uprawę. Utknął = brak darmowej ścieżki w modelu lub nieukończone prowadzenie po siedmiu dniach. Progi czasu, poziomu i niedziałającego systemu są oczekiwaniem, nie softlockiem.");
            foreach (var r in results)
            {
                report.AppendLine($"\n## {r.minutesPerDay} min/dzień, {r.variant}\n");
                report.AppendLine("Salda na koniec D1…D7: " + string.Join(", ", r.coinsAtDayEnd) + ". Przychód " + r.salesRevenue + ", zakup W2 " + r.expansionCost + ".");
                report.AppendLine("Trzy wprowadzenia r8 [aktywne sekundy]: " + string.Join(", ", r.r8NoveltyActiveSeconds) +
                    "; minimalny odstęp " + r.minR8NoveltyGapSeconds + " s; maks. nowości w przesuwanym oknie 600 s: " + r.maxR8NoveltiesInTenActiveMinutes +
                    ". Osobno zapowiedź/udostępnienie funkcji #55: maks. " + r.maxRevealsInTenActiveMinutes + " w takim oknie.");
                report.AppendLine();
                foreach (var e in r.events) report.AppendLine("- " + e);
            }
            File.WriteAllText(Path.Combine(output, "symulacja-7-dni.md"), report.ToString());
            File.WriteAllText(Path.Combine(output, "zdarzenia.csv"), "profil;wariant;zdarzenie\n" + string.Join("\n",
                results.SelectMany(r => r.events.Select(e => r.minutesPerDay + ";" + r.variant + ";\"" + e.Replace("\"", "\"\"") + "\""))) + "\n");
            return results.All(Passed) ? 0 : 1;
        }

        static string Label(long now) => "D" + ((now - W2TestData.Epoch) / 86400 + 1) + " +" +
            ((now - W2TestData.Epoch) % 86400 / 60) + " min " + ((now - W2TestData.Epoch) % 60) + " s";
    }

    [TestFixture]
    public sealed class SevenDaySimulationTests
    {
        [TestCase(15, false)] [TestCase(45, false)] [TestCase(90, false)] [TestCase(135, false)]
        [TestCase(15, true)] [TestCase(45, true)] [TestCase(90, true)] [TestCase(135, true)]
        public void SevenDaysHaveOneGoalAtMostThreeSystemsAndNoOfflineIncome(int minutes, bool zero)
        {
            var result = SevenDaySimulation.Simulate(minutes, zero);
            Assert.That(SevenDaySimulation.Passed(result), Is.True);
            Assert.That(result.purchases, Is.EqualTo(new[] { "para-08" }));
            Assert.That(result.events.Single(e => e.Contains("KUPIONO")).StartsWith("D1 ") ||
                result.events.Single(e => e.Contains("KUPIONO")).StartsWith("D2 "), Is.False);
        }
    }
}
