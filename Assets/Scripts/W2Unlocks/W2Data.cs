using System;
using System.Runtime.Serialization;
using Ember.Onboarding;

namespace Ember.W2Unlocks
{
    [Serializable, DataContract]
    public sealed class ResourceAmount
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public int amount;
    }

    [Serializable, DataContract]
    public sealed class Resources
    {
        [DataMember(IsRequired = true)] public int coins;
        [DataMember(IsRequired = true)] public int xp;
        [DataMember(IsRequired = true)] public ResourceAmount[] materials = Array.Empty<ResourceAmount>();
    }

    [Serializable, DataContract]
    public sealed class W2Definition
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public string kind;
        [DataMember(IsRequired = true)] public string systemId;
        [DataMember(IsRequired = true)] public string[] objectIds;
        [DataMember(IsRequired = true)] public int level;
        [DataMember(IsRequired = true)] public int visibleFromLevel;
        [DataMember(IsRequired = true)] public int chapter;
        [DataMember(IsRequired = true)] public Resources cost;
        [DataMember(IsRequired = true)] public Resources reward;
        [DataMember(IsRequired = true)] public int durationSeconds;
        [DataMember(IsRequired = true)] public int earliestDay;
        [DataMember(IsRequired = true)] public string[] dependencies;
        [DataMember(IsRequired = true)] public bool requiresReadySystem;
        [DataMember(IsRequired = true)] public int bedsAfterPurchase;
    }

    [Serializable, DataContract]
    public sealed class W2EventDefinition
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public string systemId;
        [DataMember(IsRequired = true)] public string kind;
        [DataMember(IsRequired = true)] public int earliestDay;
        [DataMember(IsRequired = true)] public long earliestActiveSeconds;
        [DataMember(IsRequired = true)] public int level;
        [DataMember(IsRequired = true)] public string[] dependencies;
    }

    [Serializable, DataContract]
    public sealed class W2Catalog
    {
        [DataMember(IsRequired = true)] public int schemaVersion;
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public int introductionGapSeconds;
        [DataMember(IsRequired = true)] public int maxNoveltiesFirstWeek;
        [DataMember(IsRequired = true)] public W2Definition[] entries;
        [DataMember(IsRequired = true)] public W2EventDefinition[] events;
    }

    public enum ObstacleState { Untouched, Clearing, Ready, Claimed }
    public enum SignState { Hidden, Locked, Soon, Buyable, InProgress, Unlocked }
    public enum W2Block { None, Hidden, Level, Dependencies, Chapter, SystemNotReady, Day, PreviewRequired, ActiveTime, Goal, Funds, Pending, AlreadyDone, ClockRange }
    public enum WalletApplyResult { Applied, AlreadyApplied, Rejected }

    // Apply must atomically persist resources AND an ID+payload receipt. Retrying an ID with
    // a different payload is an error. Rejected means NO side effects. No price calculation here.
    public interface IW2Wallet
    {
        bool CanAfford(Resources cost);
        WalletApplyResult Apply(W2Transaction transaction);
    }

    // True attests that buying the entry has a working gameplay effect. Default: previews only.
    public interface IW2SystemReadiness { bool IsReady(string systemId); }
    public sealed class PreviewOnlySystems : IW2SystemReadiness { public bool IsReady(string systemId) => false; }

    public sealed class SignView
    {
        public SignState state;
        public W2Block block;
        public string text;
        public bool canAfford;
        public Resources cost;
    }

    [Serializable, DataContract]
    public sealed class W2Transaction
    {
        [DataMember(IsRequired = true)] public string operationId;
        [DataMember(IsRequired = true)] public string requestId;
        [DataMember(IsRequired = true)] public string targetId;
        [DataMember(IsRequired = true)] public string action;
        [DataMember(IsRequired = true)] public long preparedUtcSeconds;
        [DataMember(IsRequired = true)] public Resources debit;
        [DataMember(IsRequired = true)] public Resources credit;
    }

    [Serializable, DataContract]
    public sealed class ObstacleProgressDto
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public long startedUtcSeconds;
        [DataMember(IsRequired = true)] public long readyUtcSeconds;
        [DataMember(IsRequired = true)] public bool claimed;
    }

    [Serializable, DataContract]
    public sealed class PreviewDto
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember(IsRequired = true)] public long activeSeconds;
        [DataMember(IsRequired = true)] public long utcSeconds;
    }

    [Serializable, DataContract]
    public sealed class W2StateDto
    {
        [DataMember(IsRequired = true)] public int schemaVersion = 1;
        [DataMember(IsRequired = true)] public string catalogId;
        [DataMember(IsRequired = true)] public int highestLevel = 1;
        [DataMember(IsRequired = true)] public int highestChapter;
        [DataMember(IsRequired = true)] public string[] purchasedIds = Array.Empty<string>();
        [DataMember(IsRequired = true)] public string[] completedEventIds = Array.Empty<string>();
        [DataMember(IsRequired = true)] public PreviewDto[] previews = Array.Empty<PreviewDto>();
        [DataMember(IsRequired = true)] public ObstacleProgressDto[] obstacles = Array.Empty<ObstacleProgressDto>();
        [DataMember(IsRequired = true)] public W2Transaction[] receipts = Array.Empty<W2Transaction>();
        [DataMember(IsRequired = true)] public W2Transaction pending;
        [DataMember(IsRequired = true)] public OnboardingStateDto onboarding;
        [DataMember(IsRequired = true)] public SharedGoalDto goals;
    }
}
