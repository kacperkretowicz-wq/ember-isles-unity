using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ember.Onboarding.Tests
{
    [TestFixture]
    public sealed class OnboardingMachineTests
    {
        const long Epoch = 1792134000;
        OnboardingProgram program;
        OnboardingConfig config;

        [SetUp]
        public void SetUp()
        {
            program = OnboardingJson.Read<OnboardingProgram>(File.ReadAllText(DataFile("samouczek-3-dni.json")));
            config = OnboardingJson.Read<OnboardingConfig>(File.ReadAllText(DataFile("samouczek-konfiguracja.json")));
        }

        [Test]
        public void CanonicalDataLoadsAndCsvContainsExactlyTheSameSteps()
        {
            Assert.That(program.steps.Length, Is.EqualTo(16));
            var lines = File.ReadAllLines(DataFile("samouczek-3-dni.csv"), Encoding.UTF8);
            var columns = CsvRow(lines[0].TrimStart('\uFEFF'));
            Assert.That(lines.Length, Is.EqualTo(program.steps.Length + 1));
            for (int i = 0; i < program.steps.Length; i++)
            {
                var values = CsvRow(lines[i + 1]);
                Assert.That(values.Length, Is.EqualTo(columns.Length));
                for (int c = 0; c < columns.Length; c++)
                {
                    object expected = typeof(OnboardingStep).GetField(columns[c]).GetValue(program.steps[i]);
                    Assert.That(values[c], Is.EqualTo(expected is bool ? expected.ToString().ToLowerInvariant() : expected.ToString()),
                        program.steps[i].id + ":" + columns[c]);
                }
            }
        }

        [Test]
        public void NewProfileHasTwoUsableBaselineSystemsAndOnlyOneStartIntent()
        {
            var machine = Create();
            Assert.That(machine.IsSystemAvailable("cultivation"), Is.True);
            Assert.That(machine.IsSystemAvailable("stall"), Is.True);
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
            Assert.That(machine.ExportState().pendingRewards.Length, Is.EqualTo(1));
            var grant = machine.ExportState().pendingRewards[0];
            Assert.That(grant.coins, Is.EqualTo(config.coins.startingCoins));
            Assert.That(grant.giftSeeds + grant.ordinarySeeds, Is.EqualTo(config.initialBeds));
        }

        [Test]
        public void EachCallCanCompleteOnlyOneGoalEvenWithAllFactsAlreadyTrue()
        {
            var machine = Create();
            var update = machine.Advance(Epoch, 0, AllFacts());
            Assert.That(update.completedStepId, Is.EqualTo(program.steps[0].id));
            Assert.That(update.activeStepId, Is.Empty);
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(1));
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
        }

        [Test]
        public void AClickWithoutCommittedGardenFactsNeverFinishesPlanting()
        {
            var machine = Prefix(1);
            var facts = new OnboardingFacts { welcomeRead = true, beds = 6 };
            var update = Tick(machine, 0, facts);
            Assert.That(update.activeStepId, Is.EqualTo("s02_posadz"));
            for (int i = 0; i < 10; i++) Tick(machine, 1, facts);
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(1));
        }

        [Test]
        public void GiftAndOrdinaryTimingAreSeparateParametersAndReloadDoesNotReissueGift()
        {
            var machine = Prefix(4);
            var saved = machine.ExportState();
            machine = Reload(machine);
            Assert.That(config.giftGrowSeconds, Is.EqualTo(25));
            Assert.That(config.ordinaryGrowSeconds, Is.EqualTo(900));
            Assert.That(machine.ExportState().pendingRewards.Single(r => r.rewardKey == "start").giftSeeds, Is.EqualTo(1));
            Assert.That(machine.ExportState().completedStepIds, Is.EqualTo(saved.completedStepIds));
            Assert.That(machine.ExportState().pendingRewards.Length, Is.EqualTo(saved.pendingRewards.Length));
        }

        [Test]
        public void PreviewWaitsTenActiveMinutesAfterReplanting()
        {
            var machine = Prefix(6);
            var update = Tick(machine, 599, AllFacts());
            Assert.That(update.wait, Is.EqualTo(OnboardingWait.ActiveTime));
            Assert.That(machine.ExportState().previewedSystemIds, Is.Empty);
            update = Tick(machine, 1, AllFacts());
            Assert.That(update.previewedSystemId, Is.EqualTo("plot_expansion"));
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
        }

        [Test]
        public void DayTwoUsesAgeOfGardenInsteadOfMidnight()
        {
            var machine = Prefix(10);
            Tick(machine, 600, new OnboardingFacts { beds = 6 });
            var state = machine.ExportState();
            var update = machine.Advance(Epoch + 86399, 0, new OnboardingFacts { beds = 6 });
            Assert.That(update.wait, Is.EqualTo(OnboardingWait.Day));
            update = machine.Advance(Epoch + 86400, 0, new OnboardingFacts { beds = 6 });
            Assert.That(update.unlockedSystemId, Is.EqualTo("plot_expansion"));
            Assert.That(machine.ActiveSeconds, Is.EqualTo(state.activeSeconds));
            Assert.That(machine.Day, Is.EqualTo(2));
        }

        [Test]
        public void OfflineTimeCannotBurnTheSpacingBetweenPreviewAndUnlock()
        {
            var machine = Prefix(7);
            Tick(machine, 0, AllFacts());
            Tick(machine, 0, AllFacts());
            Tick(machine, 0, AllFacts());
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(10));
            var update = machine.Advance(Epoch + 86400, 0, new OnboardingFacts { beds = 6 });
            Assert.That(update.wait, Is.EqualTo(OnboardingWait.IntroductionGap));
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
            update = Tick(machine, 600, new OnboardingFacts { beds = 6 });
            Assert.That(update.unlockedSystemId, Is.EqualTo("plot_expansion"));
        }

        [Test]
        public void ZeroCoinsCannotBlockOnboardingBecauseThePurchaseCanBeDeferred()
        {
            config.coins.startingCoins = 0;
            var machine = Prefix(10);
            Tick(machine, 600, new OnboardingFacts { beds = 6 });
            machine.Advance(Epoch + 86400, 0, new OnboardingFacts { beds = 6 });
            int rewardCount = machine.ExportState().pendingRewards.Length;
            Assert.That(machine.DeferOptionalStep(), Is.True);
            Assert.That(machine.ExportState().skippedStepIds, Is.EqualTo(new[] { "s11_para_lub_pozniej" }));
            Assert.That(machine.ExportState().pendingRewards.Length, Is.EqualTo(rewardCount));
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.True);
            Assert.That(Reload(machine).ExportState().skippedStepIds, Is.EqualTo(machine.ExportState().skippedStepIds));
        }

        [Test]
        public void MandatoryGoalsAndTimeGatesCannotBeSkipped()
        {
            var machine = Create();
            Assert.That(machine.DeferOptionalStep(), Is.False);
            machine.Advance(Epoch, 0, new OnboardingFacts { beds = 6 });
            Assert.That(machine.DeferOptionalStep(), Is.False);
            machine = Prefix(10);
            Assert.That(machine.DeferOptionalStep(), Is.False);
        }

        [Test]
        public void HiddenGuidanceDoesNotFakeAnActionOrUnlockAFutureSystem()
        {
            var machine = Create();
            machine.SetGuidanceDisabled(true);
            Tick(machine, 600, new OnboardingFacts { beds = 6 });
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(1)); // Only the informational welcome is omitted.
            Tick(machine, 0, new OnboardingFacts { beds = 6 });
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(1)); // Actual planting is still required.
            Assert.That(Reload(machine).ExportState().guidanceDisabled, Is.True);
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
        }

        [Test]
        public void HintsUseForegroundTimeAndTwoDismissalsSurviveRestart()
        {
            var machine = Create();
            Tick(machine, 0, new OnboardingFacts());
            var update = machine.Advance(Epoch + 3600, 0, new OnboardingFacts());
            Assert.That(update.showHint, Is.False);
            Assert.That(Tick(machine, 20, new OnboardingFacts()).showHint, Is.True);
            machine.DismissHint(); machine.DismissHint(); machine.DismissHint();
            machine = Reload(machine);
            Assert.That(Tick(machine, 20, new OnboardingFacts()).showHint, Is.False);
            Assert.That(machine.ActiveStep.hint, Is.Not.Empty); // Manual Pomoc still has its text.
        }

        [Test]
        public void RewardIntentUsesStableIdAcrossCrashBetweenApplyingAndAcknowledging()
        {
            var machine = Prefix(5);
            var applied = new HashSet<string>();
            int wallet = 0, seeds = 0;
            Action apply = () =>
            {
                foreach (var intent in machine.ExportState().pendingRewards)
                    if (applied.Add(intent.operationId)) { wallet += intent.coins; seeds += intent.ordinarySeeds; }
            };
            apply(); // Host's receipt ledger and wallet commit, process stops before acknowledgment.
            machine = Reload(machine);
            apply();
            Assert.That(wallet, Is.EqualTo(config.coins.startingCoins));
            Assert.That(seeds, Is.EqualTo(6));
            foreach (var intent in machine.ExportState().pendingRewards)
            {
                Assert.That(machine.AcknowledgeReward(intent.operationId), Is.True);
                Assert.That(machine.AcknowledgeReward(intent.operationId), Is.False);
            }
            Assert.That(Reload(machine).ExportState().pendingRewards, Is.Empty);
        }

        [Test]
        public void UnknownRewardAcknowledgmentIsRejectedWithoutMutation()
        {
            var machine = Create();
            string before = OnboardingJson.Write(machine.ExportState());
            Assert.Throws<ArgumentException>(() => machine.AcknowledgeReward("nieznana"));
            Assert.That(OnboardingJson.Write(machine.ExportState()), Is.EqualTo(before));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(9)]
        [TestCase(10)] [TestCase(11)] [TestCase(12)] [TestCase(13)] [TestCase(14)] [TestCase(15)] [TestCase(16)]
        public void EveryCompletedPrefixResumesWithTheSameState(int count)
        {
            var machine = Prefix(count);
            string before = OnboardingJson.Write(machine.ExportState());
            Assert.That(OnboardingJson.Write(Reload(machine).ExportState()), Is.EqualTo(before));
        }

        [Test]
        public void RestartOfAnActiveGoalRetainsItsIdentityAndIdleTime()
        {
            var machine = Prefix(1);
            Tick(machine, 0, new OnboardingFacts());
            Tick(machine, 10, new OnboardingFacts());
            string before = OnboardingJson.Write(machine.ExportState());
            machine = Reload(machine);
            Assert.That(OnboardingJson.Write(machine.ExportState()), Is.EqualTo(before));
            Assert.That(Tick(machine, 10, new OnboardingFacts()).showHint, Is.True);
        }

        [Test]
        public void HarvestingBeforeTheWaterHintNeverLeavesAnImpossibleGoal()
        {
            var machine = Prefix(2);
            var update = Tick(machine, 0, new OnboardingFacts { giftPlanted = 1, giftHarvested = 1 });
            Assert.That(update.completedStepId, Is.EqualTo("s03_podlej"));
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(3));
        }

        [Test]
        public void AnEarlierOrdinaryCycleSatisfiesTheFirstCycleLessonsWithoutFakingGiftFacts()
        {
            var machine = Prefix(1);
            var facts = new OnboardingFacts { ordinaryPlanted = 1, ordinaryWatered = 1, ordinaryHarvested = 1, ordinarySold = 1 };
            for (int i = 0; i < 4; i++) Tick(machine, 0, facts);
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(5));
            Assert.That(facts.giftPlanted, Is.Zero);
            Assert.That(machine.ExportState().pendingRewards.Count(r => r.rewardKey == "replant"), Is.EqualTo(1));
        }

        [Test]
        public void RecordingTimeOnPauseOrResumeCannotActivateTheNextGoal()
        {
            var machine = Prefix(10);
            machine.ObserveTime(Epoch + 7 * 86400, 0);
            Assert.That(machine.ActiveStep, Is.Null);
            Assert.That(machine.IsSystemAvailable("plot_expansion"), Is.False);
            Assert.That(Reload(machine).ExportState().nextStepIndex, Is.EqualTo(10));
        }

        [Test]
        public void ReturningAfterSevenDaysDoesNotCreateACascadeOrOfflineIncome()
        {
            var machine = Create();
            var update = machine.Advance(Epoch + 7 * 86400, 0, AllFacts());
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(1));
            Assert.That(machine.ActiveSeconds, Is.Zero);
            Assert.That(update.unlockedSystemId, Is.Empty);
            Assert.That(machine.ExportState().pendingRewards.Length, Is.EqualTo(1));
        }

        [Test]
        public void BackwardsClockDoesNotUndoTimeOrReplayAReward()
        {
            var machine = Prefix(5);
            var before = machine.ExportState();
            machine.Advance(before.lastObservedUtcSeconds - 3600, 0, new OnboardingFacts());
            var after = machine.ExportState();
            Assert.That(after.lastObservedUtcSeconds, Is.EqualTo(before.lastObservedUtcSeconds));
            Assert.That(after.activeSeconds, Is.EqualTo(before.activeSeconds));
            Assert.That(after.pendingRewards.Length, Is.EqualTo(before.pendingRewards.Length));
        }

        [TestCase(-1)] [TestCase(2)]
        public void InvalidForegroundDeltaIsRejectedAtomically(long delta)
        {
            var machine = Create();
            string before = OnboardingJson.Write(machine.ExportState());
            Assert.Throws<ArgumentOutOfRangeException>(() => machine.Advance(Epoch + 1, delta, new OnboardingFacts()));
            Assert.That(OnboardingJson.Write(machine.ExportState()), Is.EqualTo(before));
        }

        [Test]
        public void NegativeFactsAreRejectedBeforeAnyTimeMutation()
        {
            var machine = Create();
            string before = OnboardingJson.Write(machine.ExportState());
            Assert.Throws<ArgumentException>(() => machine.Advance(Epoch + 1, 1, new OnboardingFacts { giftPlanted = -1 }));
            Assert.That(OnboardingJson.Write(machine.ExportState()), Is.EqualTo(before));
        }

        [Test]
        public void FutureSaveIsRejectedAndTheInputDtoIsPreserved()
        {
            var save = Create().ExportState(); save.schemaVersion = 2;
            string before = OnboardingJson.Write(save);
            Assert.Throws<NotSupportedException>(() => OnboardingMachine.Restore(program, config, save));
            Assert.That(OnboardingJson.Write(save), Is.EqualTo(before));
        }

        [TestCase("prefix")] [TestCase("cursor")] [TestCase("active")] [TestCase("clock")]
        [TestCase("preview")] [TestCase("introduced")] [TestCase("duplicate_reward")]
        [TestCase("reward_amount")] [TestCase("missing_array")] [TestCase("config")]
        public void CorruptStateIsRejectedInsteadOfResettingTheGarden(string kind)
        {
            var save = Create().ExportState();
            switch (kind)
            {
                case "prefix": save.completedStepIds = new[] { "obcy" }; break;
                case "cursor": save.nextStepIndex = 200; break;
                case "active": save.activeStepId = "s02_posadz"; break;
                case "clock": save.activeSeconds = 500; break;
                case "preview": save.previewedSystemIds = new[] { "plot_expansion" }; break;
                case "introduced": save.introducedSystemIds = new[] { "cultivation", "stall", "plot_expansion" }; break;
                case "duplicate_reward": save.claimedRewardIds = new[] { save.pendingRewards[0].operationId }; break;
                case "reward_amount": save.pendingRewards[0].coins++; break;
                case "missing_array": save.hintDismissals = null; break;
                case "config": save.configId = "nieznana"; break;
            }
            Assert.Throws<FormatException>(() => OnboardingMachine.Restore(program, config, save));
        }

        [Test]
        public void MissingRequiredDtoFieldsAndBrokenJsonAreRejected()
        {
            Assert.Throws<FormatException>(() => OnboardingJson.Read<OnboardingStateDto>("{}"));
            Assert.Throws<FormatException>(() => OnboardingJson.Read<OnboardingStateDto>("{zly json"));
        }

        [Test]
        public void CallerCannotMutateTheMachineThroughDefinitionsOrAnExportedDto()
        {
            var machine = Create();
            program.steps[0].goal = "zmieniony";
            config.coins.startingCoins++;
            var copy = machine.ExportState(); copy.nextStepIndex = 16;
            Tick(machine, 0, new OnboardingFacts());
            var step = machine.ActiveStep; step.goal = "zmieniony";
            Assert.That(machine.ActiveStep.goal, Is.EqualTo("Poznaj swój ogród"));
            Assert.That(machine.ExportState().nextStepIndex, Is.Zero);
        }

        [TestCase("no_preview")] [TestCase("same_step_preview")] [TestCase("short_gap")]
        [TestCase("notifications")] [TestCase("optin")] [TestCase("unknown_metric")]
        [TestCase("duplicate_id")] [TestCase("reward")] [TestCase("day_order")]
        public void InvalidProgramAndPolicyAreRejectedBeforeStarting(string kind)
        {
            switch (kind)
            {
                case "no_preview": program.steps[6].previewSystemId = ""; break;
                case "same_step_preview": program.steps[6].previewSystemId = ""; program.steps[10].previewSystemId = "plot_expansion"; break;
                case "short_gap": config.introductionGapSeconds = 599; break;
                case "notifications": config.notificationDailyLimit = 3; break;
                case "optin": config.notificationsDefaultOptIn = true; break;
                case "unknown_metric": program.steps[0].metric = "klik"; break;
                case "duplicate_id": program.steps[1].id = program.steps[0].id; break;
                case "reward": program.steps[0].rewardKey = "nieznana"; break;
                case "day_order": program.steps[10].day = 0; break;
            }
            Assert.That(() => Create(), Throws.Exception);
        }

        [Test]
        public void FourthSystemInTheFirstWeekIsRejected()
        {
            program.steps[11].previewSystemId = "neighbor_requests";
            program.steps[13].unlockSystemId = "neighbor_requests";
            Assert.Throws<FormatException>(() => Create());
        }

        [Test]
        public void FinishingAllStepsIsStableOnSubsequentTicksAndReload()
        {
            var machine = Prefix(16);
            Assert.That(machine.Finished, Is.True);
            int count = machine.ExportState().pendingRewards.Length;
            Assert.That(Tick(machine, 600, AllFacts()).wait, Is.EqualTo(OnboardingWait.Finished));
            Assert.That(Reload(machine).Finished, Is.True);
            Assert.That(machine.ExportState().pendingRewards.Length, Is.EqualTo(count));
        }

        OnboardingMachine Create() => OnboardingMachine.Create(program, config, Epoch);
        OnboardingMachine Reload(OnboardingMachine machine) => OnboardingMachine.Restore(program, config,
            OnboardingJson.Read<OnboardingStateDto>(OnboardingJson.Write(machine.ExportState())));
        static OnboardingUpdate Tick(OnboardingMachine machine, long delta, OnboardingFacts facts) =>
            machine.Advance(machine.ExportState().lastObservedUtcSeconds + delta, delta, facts);

        OnboardingMachine Prefix(int count)
        {
            var machine = Create();
            for (int attempts = 0; machine.ExportState().nextStepIndex < count && attempts < 1000; attempts++)
            {
                var save = machine.ExportState();
                long earliest = Epoch + (program.steps[save.nextStepIndex].day - 1L) * 86400;
                machine.Advance(Math.Max(save.lastObservedUtcSeconds + 60, earliest), 60, AllFacts());
            }
            Assert.That(machine.ExportState().nextStepIndex, Is.EqualTo(count));
            return machine;
        }

        static OnboardingFacts AllFacts() => new OnboardingFacts
        {
            welcomeRead = true, expansionInspected = true, dayOneRead = true, dayTwoRead = true, finishRead = true,
            giftPlanted = 1, giftWatered = 1, giftHarvested = 1, giftSold = 1,
            ordinaryPlanted = 6, ordinaryWatered = 6, ordinaryHarvested = 6, ordinarySold = 6, beds = 8
        };

        static string DataFile(string name)
        {
            var fromEnvironment = Environment.GetEnvironmentVariable("ONBOARDING_DATA_DIR");
            if (!string.IsNullOrEmpty(fromEnvironment)) return Path.Combine(fromEnvironment, name);
            string besideTool = Path.Combine(AppContext.BaseDirectory, "Data", name);
            if (File.Exists(besideTool)) return besideTool;
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "Docs", "Plan", "PLAN_PRODUKCJI", "dane", name);
                if (File.Exists(candidate)) return candidate;
            }
            throw new FileNotFoundException("Nie znaleziono danych samouczka: " + name);
        }

        static string[] CsvRow(string row)
        {
            var values = new List<string>(); var current = new StringBuilder(); bool quoted = false;
            for (int i = 0; i < row.Length; i++)
            {
                if (row[i] == '"')
                {
                    if (quoted && i + 1 < row.Length && row[i + 1] == '"') { current.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (row[i] == ';' && !quoted) { values.Add(current.ToString()); current.Clear(); }
                else current.Append(row[i]);
            }
            values.Add(current.ToString()); return values.ToArray();
        }
    }
}
