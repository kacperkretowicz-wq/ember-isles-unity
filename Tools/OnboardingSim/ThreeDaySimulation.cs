using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ember.Onboarding;

namespace Ember.OnboardingSim
{
    internal sealed class SimulationResult
    {
        public int minutesPerDay { get; set; }
        public string scenario { get; set; }
        public bool completed { get; set; }
        public string completedAt { get; set; }
        public bool everStuck { get; set; }
        public int maxActiveGoals { get; set; }
        public int maxNewSystemsPerUpdate { get; set; }
        public int maxNewSystemsInTenActiveMinutes { get; set; }
        public int introducedSystemsFirstWeek { get; set; }
        public int coinsAtEnd { get; set; }
        public int bedsAtEnd { get; set; }
        public int offlineIncome { get; set; }
        public int ordinaryHarvests { get; set; }
        public int ordinarySales { get; set; }
        public bool expansionDeferred { get; set; }
        public int wellDraws { get; set; }
        public int pendingRewardIntents { get; set; }
        public long activeSeconds { get; set; }
        public List<string> events { get; set; } = new List<string>();
        public Dictionary<string, int> waitingSeconds { get; set; } = new Dictionary<string, int>();
    }

    internal static class ThreeDaySimulation
    {
        const int TickSeconds = 30;
        static readonly long Epoch = new DateTimeOffset(2026, 10, 16, 7, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        internal static int Run(string output)
        {
            var results = new List<SimulationResult>();
            foreach (bool zeroResources in new[] { false, true })
                foreach (int minutes in new[] { 15, 45, 90 }) results.Add(Simulate(minutes, zeroResources));
            var report = new StringBuilder();
            report.AppendLine("# Symulacja samouczka D1–D3 — nowy wynik, 16.10.2026");
            report.AppendLine();
            report.AppendLine("Deterministyczny model prowadzenia; bez Unity. Stan początkowy z samouczek-konfiguracja.json. " +
                "Profile: 15 = 1×15 min o 09:00; 45 = 3×15 min o 09/15/21; 90 = 3×30 min o 09/15/21. " +
                "Dzień to kolejne 24 h wieku ogrodu. Jedna akcja co 30 s; jedna sztuka plonu na zbiór. " +
                "Wzrost trwa offline, zbiór i sprzedaż wyłącznie w sesji. Restart DTO przy każdym zakończeniu kroku i między sesjami.");
            report.AppendLine();
            report.AppendLine("To nie jest prognoza balansu ani walidacja kolejki klientek z PR#48. " +
                "Model przyjmuje gotową darmową studnię, brak stresu, brak limitu magazynu i klienta co " +
                SimulationData.ReadConfig().modelSaleIntervalSeconds + " s. Cen produkcyjnych nie odczytuje ani nie zapisuje. " +
                "Wariant zerowych zasobów zeruje monety, zwykłe nasiona i wodę po przydziale; zachowuje jedyny kupon prezentu. " +
                "Powrót bez zasobów sprawdza darmową stokrotkę, studnię i Później.");
            report.AppendLine();
            report.AppendLine("| Profil | Wariant | Koniec prowadzenia | Utknął | Maks. celów | Nowe systemy/wywołanie | Systemy łącznie | Monety* | Grządki | Rozbudowa odłożona |");
            report.AppendLine("|---:|---|---|---|---:|---:|---:|---:|---:|---|");
            foreach (var result in results)
                report.AppendLine("| " + result.minutesPerDay + " | " + result.scenario + " | " + result.completedAt + " | " +
                    (result.everStuck ? "TAK" : "nie") + " | " + result.maxActiveGoals + " | " + result.maxNewSystemsPerUpdate + " | " +
                    result.introducedSystemsFirstWeek + " | " + result.coinsAtEnd + " | " + result.bedsAtEnd + " | " +
                    (result.expansionDeferred ? "tak" : "nie") + " |");
            report.AppendLine();
            report.AppendLine("*Monety są wyłącznie wynikiem modelowych cen wejściowych; nie prognozą istniejącej ekonomii.");
            report.AppendLine();
            report.AppendLine("Utknął = brak ścieżki do obowiązkowego celu po uwzględnieniu timera, darmowej uprawy/studni i Później, " +
                "albo nieukończenie prowadzenia w dostępnych sesjach trzech dni. Oczekiwanie na D2/D3, wzrost i odstęp aktywny " +
                "jest raportowane osobno. W tej próbie brak nieskończonej blokady nie dowodzi braku wszystkich softlocków w grze.");
            foreach (var result in results)
            {
                report.AppendLine(); report.AppendLine("## " + result.minutesPerDay + " min/dzień — " + result.scenario);
                report.AppendLine();
                foreach (var entry in result.events) report.AppendLine("- " + entry);
                report.AppendLine();
                report.AppendLine("Oczekiwanie w aktywnych sesjach [s]: " + string.Join(", ", result.waitingSeconds.Select(k => k.Key + "=" + k.Value)) + ".");
                report.AppendLine("Dochód offline: " + result.offlineIncome + "; oczekujące intencje nagród: " + result.pendingRewardIntents +
                    "; maks. nowych systemów w przesuwanym oknie 10 aktywnych minut: " + result.maxNewSystemsInTenActiveMinutes + ".");
            }
            File.WriteAllText(Path.Combine(output, "symulacja-3-dni.md"), report.ToString());
            File.WriteAllText(Path.Combine(output, "symulacja-3-dni.json"), JsonSerializer.Serialize(new
            {
                schemaVersion = 1, source = "nowe uruchomienie czystego C#; bez Unity",
                programSha256 = HashData("samouczek-3-dni.json"), configSha256 = HashData("samouczek-konfiguracja.json"), results
            }, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(Path.Combine(output, "symulacja-zdarzenia.csv"), "profil;wariant;zdarzenie\n" +
                string.Join("\n", results.SelectMany(r => r.events.Select(e => r.minutesPerDay + ";" + r.scenario + ";\"" + e.Replace("\"", "\"\"") + "\""))) + "\n");
            foreach (var result in results)
                Console.WriteLine(result.minutesPerDay + " min/dzień " + result.scenario + ": ukończony=" + result.completed +
                    ", " + result.completedAt + ", utknął=" + result.everStuck + ", cele=" + result.maxActiveGoals +
                    ", nowe/raz=" + result.maxNewSystemsPerUpdate + ", systemy=" + result.introducedSystemsFirstWeek + ", offline=" + result.offlineIncome);
            return results.All(Passed) ? 0 : 1;
        }

        internal static bool Passed(SimulationResult r) => r.completed && !r.everStuck && r.maxActiveGoals <= 1 &&
            r.maxNewSystemsPerUpdate <= 1 && r.maxNewSystemsInTenActiveMinutes <= 1 &&
            r.introducedSystemsFirstWeek <= 3 && r.offlineIncome == 0 && r.pendingRewardIntents == 0;

        internal static SimulationResult Simulate(int minutesPerDay, bool zeroResources)
        {
            if (minutesPerDay != 15 && minutesPerDay != 45 && minutesPerDay != 90) throw new ArgumentOutOfRangeException(nameof(minutesPerDay));
            var program = SimulationData.ReadProgram(); var config = SimulationData.ReadConfig();
            var machine = OnboardingMachine.Create(program, config, Epoch);
            var world = new SimulationWorld(config); world.ApplyRewards(machine);
            var result = new SimulationResult { minutesPerDay = minutesPerDay, scenario = zeroResources ? "zero_zasobow" : "start" };
            int startingCoins = world.coins;
            if (zeroResources) { world.coins = 0; world.ordinarySeeds = 0; world.water = 0; startingCoins = 0; }
            result.events.Add("D1 09:00: uprawa i stragan dostępne od startu; 6 pustych grządek");
            var introductionTimes = new List<long>();
            long currentUtc = Epoch;
            world.report = e => result.events.Add(Label(currentUtc) + ": " + e);
            int sessions = minutesPerDay == 15 ? 1 : 3;
            int length = minutesPerDay / sessions * 60;
            for (int day = 0; day < 3; day++)
            {
                for (int session = 0; session < sessions; session++)
                {
                    long start = Epoch + day * 86400L + session * 6 * 3600;
                    // Only the tutorial DTO is round-tripped. Model crop/receipt state remains the authoritative host state.
                    machine = Restart(machine, program, config);
                    int beforeOffline = world.coins;
                    machine.ObserveTime(start, 0);
                    result.offlineIncome += world.coins - beforeOffline;
                    for (int offset = 0; offset < length; offset += TickSeconds)
                    {
                        currentUtc = start + offset;
                        long delta = currentUtc - machine.ExportState().lastObservedUtcSeconds;
                        var update = machine.Advance(currentUtc, delta, world.facts);
                        Record(update, machine, result, introductionTimes, currentUtc);
                        world.ApplyRewards(machine);
                        var active = machine.ActiveStep;
                        result.maxActiveGoals = Math.Max(result.maxActiveGoals, active == null ? 0 : 1);
                        if (active != null)
                        {
                            bool performed = world.Act(active, currentUtc, machine);
                            if (!performed)
                            {
                                if (!world.HasFreeProgressPath(currentUtc)) result.everStuck = true;
                                world.Routine(currentUtc);
                                CountWaiting(result, "warunek_lub_wzrost");
                            }
                            if (machine.ExportState().skippedStepIds.Contains(active.id))
                                result.events.Add(Label(currentUtc) + ": pominięto opcjonalny zakup " + active.id);
                            var after = machine.Advance(currentUtc, 0, world.facts);
                            Record(after, machine, result, introductionTimes, currentUtc);
                            world.ApplyRewards(machine);
                        }
                        else
                        {
                            world.Routine(currentUtc);
                            if (update.wait != OnboardingWait.None && update.wait != OnboardingWait.Finished)
                                CountWaiting(result, update.wait.ToString());
                        }
                        if (machine.Finished && result.completedAt == null) result.completedAt = Label(currentUtc);
                        // Restart after every completion tests replay of completed steps and reward acknowledgements.
                        machine = Restart(machine, program, config);
                    }
                    currentUtc = start + length;
                    machine.ObserveTime(currentUtc, TickSeconds); // Closing the app: time only, no garden action.
                }
            }
            result.completed = machine.Finished;
            result.completedAt = result.completedAt ?? "nieukończony";
            result.everStuck |= !result.completed;
            result.coinsAtEnd = world.coins; result.bedsAtEnd = world.facts.beds;
            result.expansionDeferred = world.expansionDeferred; result.ordinaryHarvests = world.facts.ordinaryHarvested;
            result.ordinarySales = world.facts.ordinarySold; result.wellDraws = world.wellDraws;
            result.introducedSystemsFirstWeek = machine.ExportState().introducedSystemIds.Length;
            result.activeSeconds = machine.ActiveSeconds; result.pendingRewardIntents = machine.ExportState().pendingRewards.Length;
            if (world.coins != startingCoins + world.totalRevenue - world.expansionSpending - world.seedSpending)
                throw new InvalidOperationException("Bilans modelu nie zgadza się co do monety.");
            if (result.activeSeconds != minutesPerDay * 60L * 3)
                throw new InvalidOperationException("Model naliczył inny czas aktywny niż profil.");
            return result;
        }

        static void Record(OnboardingUpdate update, OnboardingMachine machine, SimulationResult result, List<long> times, long now)
        {
            if (update.completedStepId.Length > 0) result.events.Add(Label(now) + ": ukończono " + update.completedStepId);
            if (update.previewedSystemId.Length > 0) result.events.Add(Label(now) + ": zapowiedź zablokowanego obiektu " + update.previewedSystemId);
            int count = (update.unlockedSystemId.Length > 0 ? 1 : 0) + (update.previewedSystemId.Length > 0 ? 1 : 0);
            result.maxNewSystemsPerUpdate = Math.Max(result.maxNewSystemsPerUpdate, count);
            if (count == 0) return;
            times.Add(machine.ActiveSeconds);
            result.maxNewSystemsInTenActiveMinutes = Math.Max(result.maxNewSystemsInTenActiveMinutes,
                times.Count(t => machine.ActiveSeconds - t < 600));
            if (update.unlockedSystemId.Length > 0)
                result.events.Add(Label(now) + ": dostępna funkcja " + update.unlockedSystemId + " (nie oznacza zakupu)");
        }

        static void CountWaiting(SimulationResult result, string reason)
        {
            if (!result.waitingSeconds.ContainsKey(reason)) result.waitingSeconds[reason] = 0;
            result.waitingSeconds[reason] += TickSeconds;
        }

        static OnboardingMachine Restart(OnboardingMachine machine, OnboardingProgram program, OnboardingConfig config) =>
            OnboardingMachine.Restore(program, config, OnboardingJson.Read<OnboardingStateDto>(OnboardingJson.Write(machine.ExportState())));
        static string Label(long now) => "D" + ((now - Epoch) / 86400 + 1) + " " +
            DateTimeOffset.FromUnixTimeSeconds(now).ToOffset(TimeSpan.FromHours(2)).ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        static string HashData(string name) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(SimulationData.DirectoryPath, name)))).ToLowerInvariant();
    }
}
