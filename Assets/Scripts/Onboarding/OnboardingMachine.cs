using System;
using System.Collections.Generic;
using System.Linq;

namespace Ember.Onboarding
{
    /// <summary>
    /// Deterministic guidance over committed garden facts. It neither grows crops nor spends money.
    /// Persist ExportState, garden counters and the reward receipt ledger in one existing save.
    /// </summary>
    public sealed partial class OnboardingMachine
    {
        const long DaySeconds = 86400;
        const long LastSupportedUtcSecond = 253402300799;
        readonly OnboardingProgram program;
        readonly OnboardingConfig config;
        readonly OnboardingStateDto state;

        OnboardingMachine(OnboardingProgram program, OnboardingConfig config, OnboardingStateDto state)
        {
            this.program = Clone(program);
            this.config = Clone(config);
            OnboardingValidation.Definitions(this.program, this.config);
            this.state = Clone(state);
            ValidateState();
        }

        public static OnboardingMachine Create(OnboardingProgram program, OnboardingConfig config, long utcSeconds)
        {
            ValidUtc(utcSeconds);
            OnboardingValidation.Definitions(program, config);
            var state = new OnboardingStateDto
            {
                schemaVersion = 1, programId = program.id, configId = config.id,
                startedUtcSeconds = utcSeconds, lastObservedUtcSeconds = utcSeconds,
                activeSeconds = 0, nextStepIndex = 0, activeStepId = "",
                activeStepStartedAt = -1, previousCompletedAt = -1, lastIntroductionAt = 0,
                completedStepIds = Array.Empty<string>(), skippedStepIds = Array.Empty<string>(),
                previewedSystemIds = Array.Empty<string>(), introducedSystemIds = program.baselineSystems.ToArray(),
                hintDismissals = Array.Empty<HintDismissal>(), claimedRewardIds = Array.Empty<string>(),
                pendingRewards = new[] { MakeReward(program.id, "start", "start", config) }
            };
            return new OnboardingMachine(program, config, state);
        }

        public static OnboardingMachine Restore(OnboardingProgram program, OnboardingConfig config, OnboardingStateDto saved)
        {
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            if (saved.schemaVersion > 1) throw new NotSupportedException("Samouczek pochodzi z nowszej wersji. Zachowaj plik.");
            return new OnboardingMachine(program, config, saved);
        }

        public bool Finished => state.nextStepIndex == program.steps.Length;
        public long ActiveSeconds => state.activeSeconds;
        public int Day => (int)((state.lastObservedUtcSeconds - state.startedUtcSeconds) / DaySeconds) + 1;
        public OnboardingStateDto ExportState() => Clone(state);
        public OnboardingStep ActiveStep => state.activeStepId.Length == 0 ? null : Clone(program.steps[state.nextStepIndex]);

        public bool IsSystemAvailable(string id)
        {
            if (!program.baselineSystems.Contains(id) && !program.lockedSystems.Contains(id))
                throw new ArgumentException("Nieznany system: " + id);
            return state.introducedSystemIds.Contains(id);
        }

        /// <param name="foregroundSeconds">Explicit active time since the last observation; zero on resume.
        /// Never pass the offline wall-clock interval as foreground time.</param>
        public OnboardingUpdate Advance(long utcSeconds, long foregroundSeconds, OnboardingFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            facts.Validate();
            ObserveTime(utcSeconds, foregroundSeconds);
            var result = new OnboardingUpdate();
            if (SharedGoalBlocksTutorial) { result.wait = OnboardingWait.ExternalGoal; return result; }
            if (Finished) { result.wait = OnboardingWait.Finished; return result; }
            var step = program.steps[state.nextStepIndex];
            if (state.activeStepId.Length == 0)
            {
                result.wait = Eligibility(step);
                if (result.wait != OnboardingWait.None) return result;
                state.activeStepId = step.id;
                state.activeStepStartedAt = state.activeSeconds;
                if (step.unlockSystemId.Length > 0)
                {
                    state.introducedSystemIds = Append(state.introducedSystemIds, step.unlockSystemId);
                    state.lastIntroductionAt = state.activeSeconds;
                    result.unlockedSystemId = step.unlockSystemId;
                }
            }
            if (facts.Value(step.metric) >= step.target || state.guidanceDisabled && IsInformational(step.metric))
            {
                Complete(step, false, result);
                return result; // At most ONE step can finish per call, including a late return.
            }
            result.activeStepId = step.id;
            result.showHint = !state.guidanceDisabled &&
                state.activeSeconds - state.activeStepStartedAt >= config.hintIdleSeconds &&
                DismissalCount(step.id) < config.hintDismissalLimit;
            return result;
        }

        // Use when closing/resuming: recording time must not open a goal or grant a system.
        public void ObserveTime(long utcSeconds, long foregroundSeconds)
        {
            ValidUtc(utcSeconds);
            long now = Math.Max(utcSeconds, state.lastObservedUtcSeconds);
            if (foregroundSeconds < 0 || foregroundSeconds > now - state.lastObservedUtcSeconds)
                throw new ArgumentOutOfRangeException(nameof(foregroundSeconds), "Czas aktywny musi mieścić się w upływie UTC.");
            // Validate all input before mutating; a backwards clock never rolls progress back.
            state.activeSeconds += foregroundSeconds;
            state.lastObservedUtcSeconds = now;
        }

        OnboardingWait Eligibility(OnboardingStep step)
        {
            if (SharedGoalBlocksTutorial) return OnboardingWait.ExternalGoal;
            if (Day < step.day) return OnboardingWait.Day;
            if (state.activeSeconds < step.earliestActiveSeconds ||
                (state.previousCompletedAt >= 0 && state.activeSeconds - state.previousCompletedAt < step.delayAfterPreviousSeconds))
                return OnboardingWait.ActiveTime;
            if (step.previewSystemId.Length > 0 || step.unlockSystemId.Length > 0)
            {
                if (state.activeSeconds - state.lastIntroductionAt < config.introductionGapSeconds)
                    return OnboardingWait.IntroductionGap;
            }
            if (step.unlockSystemId.Length > 0)
            {
                if (!state.previewedSystemIds.Contains(step.unlockSystemId)) return OnboardingWait.PreviewRequired;
                if (Day <= 7 && SharedIntroductionCount >= config.maxSystemsFirstWeek)
                    return OnboardingWait.WeekBudget;
            }
            return OnboardingWait.None;
        }

        // "Później" is available only for an already eligible, active optional goal.
        // It never grants that goal's reward or simulates a purchase.
        public bool DeferOptionalStep()
        {
            if (state.activeStepId.Length == 0) return false;
            var step = program.steps[state.nextStepIndex];
            if (!step.optional) return false;
            Complete(step, true, new OnboardingUpdate());
            return true;
        }

        public void SetGuidanceDisabled(bool disabled) { state.guidanceDisabled = disabled; }

        static bool IsInformational(string metric) => metric == "welcome_read" || metric == "day_one_read" ||
            metric == "day_two_read" || metric == "finish_read";

        public void DismissHint()
        {
            if (state.activeStepId.Length == 0) return;
            var item = state.hintDismissals.FirstOrDefault(h => h.stepId == state.activeStepId);
            if (item == null)
            {
                item = new HintDismissal { stepId = state.activeStepId, count = 0 };
                state.hintDismissals = state.hintDismissals.Concat(new[] { item }).ToArray();
            }
            item.count = Math.Min(config.hintDismissalLimit, item.count + 1);
        }

        // The host first applies the intent using operationId idempotently, then acknowledges it.
        // A crash before acknowledgement intentionally leaves the SAME intent for safe retry.
        public bool AcknowledgeReward(string operationId)
        {
            if (state.claimedRewardIds.Contains(operationId)) return false;
            if (!state.pendingRewards.Any(r => r.operationId == operationId))
                throw new ArgumentException("Nie ma takiej oczekującej nagrody.");
            state.pendingRewards = state.pendingRewards.Where(r => r.operationId != operationId).ToArray();
            state.claimedRewardIds = Append(state.claimedRewardIds, operationId);
            return true;
        }

        void Complete(OnboardingStep step, bool skipped, OnboardingUpdate result)
        {
            state.completedStepIds = Append(state.completedStepIds, step.id);
            if (skipped) state.skippedStepIds = Append(state.skippedStepIds, step.id);
            if (!skipped && step.rewardKey != "none")
                state.pendingRewards = state.pendingRewards.Concat(new[] { MakeReward(program.id, step.id, step.rewardKey, config) }).ToArray();
            if (!skipped && step.previewSystemId.Length > 0)
            {
                state.previewedSystemIds = Append(state.previewedSystemIds, step.previewSystemId);
                state.lastIntroductionAt = state.activeSeconds;
                result.previewedSystemId = step.previewSystemId;
            }
            state.nextStepIndex++;
            state.activeStepId = "";
            state.activeStepStartedAt = -1;
            state.previousCompletedAt = state.activeSeconds;
            result.completedStepId = step.id;
        }

        int DismissalCount(string id) => state.hintDismissals.FirstOrDefault(h => h.stepId == id)?.count ?? 0;
        static T Clone<T>(T value) => OnboardingJson.Read<T>(OnboardingJson.Write(value));
        static string[] Append(string[] values, string value) => values.Concat(new[] { value }).ToArray();

        internal static RewardIntent MakeReward(string programId, string stepId, string rewardKey, OnboardingConfig config)
        {
            var reward = config.rewards.Single(r => r.key == rewardKey);
            return new RewardIntent
            {
                operationId = "onboarding:" + programId + ":" + stepId, rewardKey = rewardKey,
                coins = stepId == "start" ? config.coins.startingCoins : 0,
                giftSeeds = reward.giftSeeds, ordinarySeeds = reward.ordinarySeeds, water = reward.water
            };
        }

        static void ValidUtc(long value)
        {
            if (value < 0 || value > LastSupportedUtcSecond) throw new ArgumentOutOfRangeException(nameof(value));
        }

        void ValidateState()
        {
            if (state.schemaVersion != 1 || state.programId != program.id || state.configId != config.id)
                throw new FormatException("Niezgodna wersja stanu, programu lub konfiguracji. Wymagana jawna migracja.");
            ValidUtc(state.startedUtcSeconds);
            ValidUtc(state.lastObservedUtcSeconds);
            if (state.lastObservedUtcSeconds < state.startedUtcSeconds || state.activeSeconds < 0 ||
                state.activeSeconds > state.lastObservedUtcSeconds - state.startedUtcSeconds ||
                state.nextStepIndex < 0 || state.nextStepIndex > program.steps.Length || state.activeStepId == null ||
                state.lastIntroductionAt < 0 || state.lastIntroductionAt > state.activeSeconds ||
                state.previousCompletedAt < -1 || state.previousCompletedAt > state.activeSeconds)
                throw new FormatException("Niespójny zegar lub kursor samouczka.");

            OnboardingValidation.Unique(state.completedStepIds, "ukończone kroki");
            OnboardingValidation.Unique(state.skippedStepIds, "pominięte kroki");
            OnboardingValidation.Unique(state.previewedSystemIds, "zapowiedzi");
            OnboardingValidation.Unique(state.introducedSystemIds, "systemy");
            OnboardingValidation.Unique(state.claimedRewardIds, "nagrody");
            var prefix = program.steps.Take(state.nextStepIndex).ToArray();
            if (!state.completedStepIds.SequenceEqual(prefix.Select(s => s.id)) ||
                state.skippedStepIds.Any(id => !prefix.Any(s => s.id == id && s.optional)) ||
                (state.nextStepIndex == 0) != (state.previousCompletedAt == -1))
                throw new FormatException("Postęp nie jest prawidłowym prefiksem programu.");

            bool active = state.activeStepId.Length > 0;
            if (active && (Finished || state.activeStepId != program.steps[state.nextStepIndex].id ||
                state.activeStepStartedAt < 0 || state.activeStepStartedAt > state.activeSeconds ||
                state.activeStepStartedAt < state.previousCompletedAt) ||
                !active && state.activeStepStartedAt != -1)
                throw new FormatException("Niespójny aktywny cel.");
            if (prefix.Any(s => s.day > Day) || active && (program.steps[state.nextStepIndex].day > Day ||
                state.activeStepStartedAt < program.steps[state.nextStepIndex].earliestActiveSeconds ||
                state.previousCompletedAt >= 0 && state.activeStepStartedAt - state.previousCompletedAt < program.steps[state.nextStepIndex].delayAfterPreviousSeconds))
                throw new FormatException("Cel zapisany przed spełnieniem jego bramki czasu.");

            var previews = prefix.Where(s => !state.skippedStepIds.Contains(s.id) && s.previewSystemId.Length > 0).Select(s => s.previewSystemId);
            var introduced = program.baselineSystems.Concat(prefix.Where(s => s.unlockSystemId.Length > 0).Select(s => s.unlockSystemId));
            if (active && program.steps[state.nextStepIndex].unlockSystemId.Length > 0)
                introduced = introduced.Concat(new[] { program.steps[state.nextStepIndex].unlockSystemId });
            if (!state.previewedSystemIds.SequenceEqual(previews) || !state.introducedSystemIds.SequenceEqual(introduced))
                throw new FormatException("System ujawniony bez właściwego wcześniejszego kroku.");

            if (state.hintDismissals == null || state.hintDismissals.Any(h => h == null || h.count < 0 || h.count > config.hintDismissalLimit ||
                !prefix.Any(s => s.id == h.stepId) && h.stepId != state.activeStepId) ||
                state.hintDismissals.Select(h => h.stepId).Distinct().Count() != state.hintDismissals.Length)
                throw new FormatException("Niepoprawny zapis podpowiedzi.");

            var expectedRewards = new List<RewardIntent> { MakeReward(program.id, "start", "start", config) };
            expectedRewards.AddRange(prefix.Where(s => s.rewardKey != "none" && !state.skippedStepIds.Contains(s.id))
                .Select(s => MakeReward(program.id, s.id, s.rewardKey, config)));
            if (state.pendingRewards == null || state.pendingRewards.Any(r => r == null))
                throw new FormatException("Brak kolejki nagród.");
            var actualIds = state.pendingRewards.Select(r => r.operationId).Concat(state.claimedRewardIds).ToArray();
            OnboardingValidation.Unique(actualIds, "rejestr nagród");
            if (!new HashSet<string>(actualIds).SetEquals(expectedRewards.Select(r => r.operationId)) ||
                state.pendingRewards.Any(r => !expectedRewards.Any(e => OnboardingJson.Write(e) == OnboardingJson.Write(r))))
                throw new FormatException("Niepoprawne lub zdublowane zlecenia nagród.");
        }
    }
}
