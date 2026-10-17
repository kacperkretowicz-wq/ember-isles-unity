using System;
using System.Linq;
using System.Runtime.Serialization;

namespace Ember.Onboarding
{
    [Serializable, DataContract]
    public sealed class SharedGoalDto
    {
        [DataMember(IsRequired = true)] public int schemaVersion = 1;
        [DataMember(IsRequired = true)] public string activeGoalId = "";
        [DataMember(IsRequired = true)] public string tutorialSystemId = "";
        [DataMember(IsRequired = true)] public GoalIntroductionDto[] introductions = Array.Empty<GoalIntroductionDto>();
    }

    [Serializable, DataContract]
    public sealed class GoalIntroductionDto
    {
        [DataMember(IsRequired = true)] public string goalId;
        [DataMember(IsRequired = true)] public string systemId;
        [DataMember(IsRequired = true)] public long activeSeconds;
        [DataMember(IsRequired = true)] public int day;
    }

    public enum SharedGoalWait { None, Tutorial, OtherGoal, IntroductionGap, WeekBudget }

    // This extends the tutorial's goal owner and clock. W2 must persist BOTH exports in one envelope.
    public sealed partial class OnboardingMachine
    {
        SharedGoalDto sharedGoals = new SharedGoalDto();
        bool SharedGoalBlocksTutorial => sharedGoals.activeGoalId.Length > 0 &&
            (ActiveStep == null || ActiveStep.unlockSystemId != sharedGoals.tutorialSystemId);
        int SharedIntroductionCount => state.introducedSystemIds.Concat(sharedGoals.introductions
            .Where(i => i.day <= 7).Select(i => i.systemId)).Distinct().Count();

        public long UtcSeconds => state.lastObservedUtcSeconds;
        public long StartedUtcSeconds => state.startedUtcSeconds;
        public int IntroductionGapSeconds => config.introductionGapSeconds;
        public int MaxSystemsFirstWeek => config.maxSystemsFirstWeek;
        public string ExternalGoalId => sharedGoals.activeGoalId;
        public int FirstWeekIntroductionCount => SharedIntroductionCount;
        public SharedGoalDto ExportSharedGoals() => Clone(sharedGoals);

        public void RestoreSharedGoals(SharedGoalDto saved)
        {
            if (saved == null) throw new FormatException("Brak wspólnego rejestru celów.");
            if (saved.schemaVersion > 1) throw new NotSupportedException("Nowszy rejestr celów; zachowaj zapis.");
            var copy = Clone(saved);
            if (copy.schemaVersion != 1 || copy.activeGoalId == null || copy.tutorialSystemId == null ||
                copy.introductions == null || copy.introductions.Any(i => i == null || string.IsNullOrWhiteSpace(i.goalId) ||
                string.IsNullOrWhiteSpace(i.systemId) || i.activeSeconds < 0 || i.activeSeconds > state.activeSeconds ||
                i.day < 1 || i.day > Day) || copy.introductions.Select(i => i.goalId).Distinct().Count() != copy.introductions.Length ||
                copy.introductions.Zip(copy.introductions.Skip(1), (a, b) => b.activeSeconds < a.activeSeconds || b.day < a.day).Any(b => b) ||
                copy.activeGoalId.Length > 0 && !copy.introductions.Any(i => i.goalId == copy.activeGoalId) ||
                copy.activeGoalId.Length == 0 && copy.tutorialSystemId.Length > 0 ||
                copy.introductions.Any(i => i.activeSeconds > state.lastIntroductionAt))
                throw new FormatException("Niespójny wspólny cel lub zegar.");
            if (copy.activeGoalId.Length > 0 && ActiveStep != null &&
                (copy.tutorialSystemId.Length == 0 || copy.tutorialSystemId != ActiveStep.unlockSystemId))
                throw new FormatException("Dwa różne aktywne cele.");
            if (state.introducedSystemIds.Concat(copy.introductions.Where(i => i.day <= 7).Select(i => i.systemId))
                .Distinct().Count() > config.maxSystemsFirstWeek && Day <= 7)
                throw new FormatException("Przekroczony wspólny budżet nowości.");
            sharedGoals = copy;
        }

        public bool WasSystemPreviewed(string id) => state.previewedSystemIds.Contains(id);

        public SharedGoalWait CanBeginSharedGoal(string goalId, string systemId, string tutorialSystemId = "")
        {
            if (string.IsNullOrWhiteSpace(goalId) || string.IsNullOrWhiteSpace(systemId) || tutorialSystemId == null)
                throw new ArgumentException("Cel i system muszą mieć ID.");
            if (sharedGoals.activeGoalId.Length > 0)
                return sharedGoals.activeGoalId == goalId ? SharedGoalWait.None : SharedGoalWait.OtherGoal;
            bool sameTutorialGoal = ActiveStep != null && tutorialSystemId.Length > 0 &&
                ActiveStep.unlockSystemId == tutorialSystemId;
            if (!Finished && !sameTutorialGoal) return SharedGoalWait.Tutorial;
            bool knownExternalSystem = state.introducedSystemIds.Contains(systemId) || sharedGoals.introductions.Any(i => i.systemId == systemId);
            if (!sameTutorialGoal && !knownExternalSystem && state.activeSeconds - state.lastIntroductionAt < config.introductionGapSeconds)
                return SharedGoalWait.IntroductionGap;
            if (Day <= 7 && !state.introducedSystemIds.Contains(systemId) &&
                !sharedGoals.introductions.Any(i => i.systemId == systemId) && SharedIntroductionCount >= config.maxSystemsFirstWeek)
                return SharedGoalWait.WeekBudget;
            return SharedGoalWait.None;
        }

        public bool TryBeginSharedGoal(string goalId, string systemId, string tutorialSystemId = "")
        {
            if (CanBeginSharedGoal(goalId, systemId, tutorialSystemId) != SharedGoalWait.None) return false;
            if (sharedGoals.activeGoalId == goalId) return true;
            if (sharedGoals.introductions.Any(i => i.goalId == goalId))
                throw new InvalidOperationException("Zakończony cel nie może zacząć się ponownie.");
            sharedGoals.activeGoalId = goalId;
            sharedGoals.tutorialSystemId = tutorialSystemId;
            sharedGoals.introductions = sharedGoals.introductions.Concat(new[] { new GoalIntroductionDto
            { goalId = goalId, systemId = systemId, activeSeconds = ActiveSeconds, day = Day } }).ToArray();
            state.lastIntroductionAt = state.activeSeconds;
            return true;
        }

        public bool CompleteSharedGoal(string goalId)
        {
            if (sharedGoals.activeGoalId != goalId) return false;
            sharedGoals.activeGoalId = "";
            sharedGoals.tutorialSystemId = "";
            return true;
        }

        // Only the transaction owner may call this, after a definitive NO-SIDE-EFFECT rejection.
        // Keep the conservative introduction clock; removing a rejected reservation cannot burn time.
        public void ReleaseRejectedSharedGoal(string goalId)
        {
            if (sharedGoals.activeGoalId != goalId || sharedGoals.introductions.LastOrDefault()?.goalId != goalId)
                throw new InvalidOperationException("To nie bieżąca niezatwierdzona rezerwacja.");
            sharedGoals.activeGoalId = "";
            sharedGoals.tutorialSystemId = "";
            sharedGoals.introductions = sharedGoals.introductions.Take(sharedGoals.introductions.Length - 1).ToArray();
        }
    }
}
