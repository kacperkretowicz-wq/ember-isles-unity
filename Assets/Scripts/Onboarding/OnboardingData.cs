using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Ember.Onboarding
{
    // Public fields keep the DTO usable by Unity serializers as well as the offline tool.
    [Serializable, DataContract]
    public sealed class OnboardingProgram
    {
        [DataMember(IsRequired = true)] public int schemaVersion;
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public string configId;
        [DataMember(IsRequired = true)] public string[] baselineSystems;
        [DataMember(IsRequired = true)] public string[] lockedSystems;
        [DataMember(IsRequired = true)] public OnboardingStep[] steps;
    }

    [Serializable, DataContract]
    public sealed class OnboardingStep
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public int day;
        [DataMember(IsRequired = true)] public long earliestActiveSeconds;
        [DataMember(IsRequired = true)] public long delayAfterPreviousSeconds;
        [DataMember(IsRequired = true)] public string metric;
        [DataMember(IsRequired = true)] public int target;
        [DataMember(IsRequired = true)] public string goal;
        [DataMember(IsRequired = true)] public string trigger;
        [DataMember(IsRequired = true)] public string hint;
        [DataMember(IsRequired = true)] public string rewardKey;
        [DataMember(IsRequired = true)] public string rewardDescription;
        [DataMember(IsRequired = true)] public string previewSystemId;
        [DataMember(IsRequired = true)] public string unlockSystemId;
        [DataMember(IsRequired = true)] public string reveals;
        [DataMember(IsRequired = true)] public bool optional;
    }

    [Serializable, DataContract]
    public sealed class OnboardingConfig
    {
        [DataMember(IsRequired = true)] public int schemaVersion;
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public int initialBeds;
        [DataMember(IsRequired = true)] public int giftGrowSeconds;
        [DataMember(IsRequired = true)] public int ordinaryGrowSeconds;
        [DataMember(IsRequired = true)] public int introductionGapSeconds;
        [DataMember(IsRequired = true)] public int maxSystemsFirstWeek;
        [DataMember(IsRequired = true)] public int hintIdleSeconds;
        [DataMember(IsRequired = true)] public int hintDismissalLimit;
        [DataMember(IsRequired = true)] public int notificationDailyLimit;
        [DataMember(IsRequired = true)] public bool notificationsDefaultOptIn;
        [DataMember(IsRequired = true)] public CoinParameters coins;
        [DataMember(IsRequired = true)] public RewardDefinition[] rewards;
        [DataMember(IsRequired = true)] public int modelSaleIntervalSeconds;
        [DataMember(IsRequired = true)] public string status;
        [DataMember(IsRequired = true)] public string economySource;
    }

    [Serializable, DataContract]
    public sealed class CoinParameters
    {
        [DataMember(IsRequired = true)] public int startingCoins;
        // These three values are inputs to the SIMULATOR, never runtime price overrides.
        [DataMember(IsRequired = true)] public int modelDaisySeedCost;
        [DataMember(IsRequired = true)] public int modelDaisyUnitQuote;
        [DataMember(IsRequired = true)] public int modelFirstPairCost;
    }

    [Serializable, DataContract]
    public sealed class RewardDefinition
    {
        [DataMember(IsRequired = true)] public string key;
        [DataMember(IsRequired = true)] public int giftSeeds;
        [DataMember(IsRequired = true)] public int ordinarySeeds;
        [DataMember(IsRequired = true)] public int water;
    }

    [Serializable, DataContract]
    public sealed class RewardIntent
    {
        [DataMember(IsRequired = true)] public string operationId;
        [DataMember(IsRequired = true)] public string rewardKey;
        [DataMember(IsRequired = true)] public int coins;
        [DataMember(IsRequired = true)] public int giftSeeds;
        [DataMember(IsRequired = true)] public int ordinarySeeds;
        [DataMember(IsRequired = true)] public int water;
    }

    [Serializable, DataContract]
    public sealed class HintDismissal
    {
        [DataMember(IsRequired = true)] public string stepId;
        [DataMember(IsRequired = true)] public int count;
    }

    [Serializable, DataContract]
    public sealed class OnboardingStateDto
    {
        [DataMember(IsRequired = true)] public int schemaVersion;
        [DataMember(IsRequired = true)] public string programId;
        [DataMember(IsRequired = true)] public string configId;
        [DataMember(IsRequired = true)] public long startedUtcSeconds;
        [DataMember(IsRequired = true)] public long lastObservedUtcSeconds;
        [DataMember(IsRequired = true)] public long activeSeconds;
        [DataMember(IsRequired = true)] public int nextStepIndex;
        [DataMember(IsRequired = true)] public string activeStepId;
        [DataMember(IsRequired = true)] public long activeStepStartedAt;
        [DataMember(IsRequired = true)] public long previousCompletedAt;
        [DataMember(IsRequired = true)] public long lastIntroductionAt;
        [DataMember(IsRequired = true)] public bool guidanceDisabled;
        [DataMember(IsRequired = true)] public string[] completedStepIds;
        [DataMember(IsRequired = true)] public string[] skippedStepIds;
        [DataMember(IsRequired = true)] public string[] previewedSystemIds;
        [DataMember(IsRequired = true)] public string[] introducedSystemIds;
        [DataMember(IsRequired = true)] public HintDismissal[] hintDismissals;
        [DataMember(IsRequired = true)] public RewardIntent[] pendingRewards;
        [DataMember(IsRequired = true)] public string[] claimedRewardIds;
    }

    // Monotonic, committed counters supplied by the garden's existing transaction owner.
    // They belong in the SAME save envelope as OnboardingStateDto; these are not UI clicks.
    public sealed class OnboardingFacts
    {
        public int giftPlanted, giftWatered, giftHarvested, giftSold;
        public int ordinaryPlanted, ordinaryWatered, ordinaryHarvested, ordinarySold;
        public int beds;
        public bool welcomeRead, expansionInspected, dayOneRead, dayTwoRead, finishRead;

        public int Value(string metric)
        {
            switch (metric)
            {
                case "welcome_read": return welcomeRead ? 1 : 0;
                case "gift_planted": return giftPlanted;
                case "gift_watered": return giftWatered;
                case "gift_harvested": return giftHarvested;
                case "gift_sold": return giftSold;
                // Free play may precede a hint. Never ask to water a crop already harvested.
                case "first_planted": return Math.Max(giftPlanted, ordinaryPlanted);
                case "first_watered_or_harvested": return Math.Max(Math.Max(giftWatered, ordinaryWatered), Math.Max(giftHarvested, ordinaryHarvested));
                case "first_harvested": return Math.Max(giftHarvested, ordinaryHarvested);
                case "first_sold": return Math.Max(giftSold, ordinarySold);
                case "ordinary_planted": return ordinaryPlanted;
                case "ordinary_watered": return ordinaryWatered;
                case "ordinary_harvested": return ordinaryHarvested;
                case "ordinary_sold": return ordinarySold;
                case "beds": return beds;
                case "expansion_inspected": return expansionInspected ? 1 : 0;
                case "day_one_read": return dayOneRead ? 1 : 0;
                case "day_two_read": return dayTwoRead ? 1 : 0;
                case "finish_read": return finishRead ? 1 : 0;
                default: throw new ArgumentException("Nieznany warunek: " + metric);
            }
        }

        internal void Validate()
        {
            if (giftPlanted < 0 || giftWatered < 0 || giftHarvested < 0 || giftSold < 0 ||
                ordinaryPlanted < 0 || ordinaryWatered < 0 || ordinaryHarvested < 0 || ordinarySold < 0 || beds < 0)
                throw new ArgumentException("Liczniki zatwierdzonych działań nie mogą być ujemne.");
        }
    }

    public enum OnboardingWait { None, Day, ActiveTime, IntroductionGap, PreviewRequired, WeekBudget, Finished, ExternalGoal }

    public sealed class OnboardingUpdate
    {
        public string activeStepId = "";
        public string completedStepId = "";
        public string previewedSystemId = "";
        public string unlockedSystemId = "";
        public OnboardingWait wait;
        public bool showHint;
    }

    // BCL only. No UnityEngine, NuGet serializer or storage path is required.
    public static class OnboardingJson
    {
        public static T Read<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Pusty JSON samouczka.");
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
            }
            catch (SerializationException error) { throw new FormatException("Niepoprawny JSON samouczka.", error); }
        }

        public static string Write<T>(T value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(T)).WriteObject(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
    }
}
