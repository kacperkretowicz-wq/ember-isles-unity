using System;
using System.Collections.Generic;
using System.Linq;

namespace Ember.Onboarding
{
    internal static class OnboardingValidation
    {
        internal static void Unique(string[] values, string name)
        {
            if (values == null || values.Any(string.IsNullOrWhiteSpace) || values.Distinct(StringComparer.Ordinal).Count() != values.Length)
                throw new FormatException("Niepoprawna lista: " + name);
        }

        internal static void Definitions(OnboardingProgram program, OnboardingConfig config)
        {
            if (program == null || config == null) throw new ArgumentNullException("program/config");
            if (program.schemaVersion != 1 || config.schemaVersion != 1 || string.IsNullOrWhiteSpace(program.id) ||
                string.IsNullOrWhiteSpace(config.id) || program.configId != config.id)
                throw new FormatException("Nieobsługiwany lub niezgodny program/konfiguracja.");
            if (config.initialBeds != 6 || config.giftGrowSeconds <= 0 || config.ordinaryGrowSeconds <= config.giftGrowSeconds ||
                config.introductionGapSeconds < 600 || config.maxSystemsFirstWeek < 2 || config.maxSystemsFirstWeek > 3 ||
                config.hintIdleSeconds <= 0 || config.hintDismissalLimit <= 0 || config.notificationDailyLimit < 0 ||
                config.notificationDailyLimit > 2 || config.notificationsDefaultOptIn || config.modelSaleIntervalSeconds < 0 ||
                config.coins == null || config.coins.startingCoins < 0 || config.coins.modelDaisySeedCost < 0 ||
                config.coins.modelDaisyUnitQuote < 0 || config.coins.modelFirstPairCost < 0)
                throw new FormatException("Konfiguracja narusza zasady startu, tempa lub zgód.");

            Unique(program.baselineSystems, "rdzeń startowy");
            Unique(program.lockedSystems, "zablokowane obiekty");
            if (program.baselineSystems.Intersect(program.lockedSystems).Any() || program.baselineSystems.Length > config.maxSystemsFirstWeek)
                throw new FormatException("Sprzeczne systemy startowe i zablokowane.");
            if (config.rewards == null || config.rewards.Any(r => r == null || r.giftSeeds < 0 || r.ordinarySeeds < 0 || r.water < 0))
                throw new FormatException("Niepoprawne definicje nagród.");
            Unique(config.rewards.Select(r => r.key).ToArray(), "klucze nagród");
            if (!config.rewards.Any(r => r.key == "start")) throw new FormatException("Brak przydziału startowego.");
            if (program.steps == null || program.steps.Length == 0 || program.steps.Any(s => s == null))
                throw new FormatException("Brak kroków.");
            Unique(program.steps.Select(s => s.id).ToArray(), "identyfikatory kroków");
            var previewed = new HashSet<string>(StringComparer.Ordinal);
            var unlocked = new HashSet<string>(program.baselineSystems, StringComparer.Ordinal);
            var firstWeek = new HashSet<string>(program.baselineSystems, StringComparer.Ordinal);
            int previousDay = 1;
            var facts = new OnboardingFacts();
            foreach (var step in program.steps)
            {
                if (step.id == "start" || step.day < previousDay || step.day > 3 || step.earliestActiveSeconds < 0 ||
                    step.delayAfterPreviousSeconds < 0 || step.target <= 0 || string.IsNullOrWhiteSpace(step.goal) ||
                    string.IsNullOrWhiteSpace(step.trigger) || string.IsNullOrWhiteSpace(step.hint) || step.previewSystemId == null ||
                    step.unlockSystemId == null || step.rewardKey == null || step.rewardDescription == null || step.reveals == null ||
                    (step.rewardKey != "none" && !config.rewards.Any(r => r.key == step.rewardKey)) || step.rewardKey == "start")
                    throw new FormatException("Niepoprawny krok: " + step.id);
                if (step.previewSystemId.Length > 0 && step.unlockSystemId.Length > 0)
                    throw new FormatException("Jedna nowa informacja naraz: " + step.id);
                facts.Value(step.metric); // Reject typos rather than leaving an unreachable goal.
                previousDay = step.day;
                if (step.unlockSystemId.Length > 0)
                {
                    if (!program.lockedSystems.Contains(step.unlockSystemId) || !previewed.Contains(step.unlockSystemId) || !unlocked.Add(step.unlockSystemId))
                        throw new FormatException("Odblokowanie wymaga wcześniejszej osobnej zapowiedzi: " + step.id);
                    firstWeek.Add(step.unlockSystemId);
                }
                if (step.previewSystemId.Length > 0 && (!program.lockedSystems.Contains(step.previewSystemId) ||
                    step.optional || !previewed.Add(step.previewSystemId) || unlocked.Contains(step.previewSystemId)))
                    throw new FormatException("Niepoprawna zapowiedź: " + step.id);
            }
            if (firstWeek.Count > config.maxSystemsFirstWeek)
                throw new FormatException("Za dużo nowych systemów w pierwszym tygodniu.");
        }
    }
}
