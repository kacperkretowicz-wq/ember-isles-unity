using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Ember.Onboarding;

namespace Ember.W2Unlocks.Tests
{
    // The same fixtures run in EditMode and in the offline NUnit runner.
    public static class W2TestData
    {
        public const long Epoch = 1792134000;
        public static string DataFile(string name)
        {
            string beside = Path.Combine(AppContext.BaseDirectory, "Data", name);
            if (File.Exists(beside)) return beside;
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, "Docs", "Plan", "PLAN_PRODUKCJI", "dane", name);
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException(name);
        }
        public static W2Catalog Catalog() => OnboardingJson.Read<W2Catalog>(File.ReadAllText(DataFile("w2/catalog-r8.json")));
        public static OnboardingProgram Program() => OnboardingJson.Read<OnboardingProgram>(File.ReadAllText(DataFile("samouczek-3-dni.json")));
        public static OnboardingConfig Config() => OnboardingJson.Read<OnboardingConfig>(File.ReadAllText(DataFile("samouczek-konfiguracja.json")));
        public static OnboardingFacts Facts() => new OnboardingFacts { welcomeRead = true, expansionInspected = true,
            dayOneRead = true, dayTwoRead = true, finishRead = true, giftPlanted = 1, giftWatered = 1,
            giftHarvested = 1, giftSold = 1, ordinaryPlanted = 6, ordinaryWatered = 6, ordinaryHarvested = 6, ordinarySold = 6, beds = 8 };
        public static OnboardingMachine Tutorial(int prefix = 16)
        {
            var p = Program(); var m = OnboardingMachine.Create(p, Config(), Epoch);
            for (int i = 0; m.ExportState().nextStepIndex < prefix && i < 1000; i++)
            {
                var s = m.ExportState();
                long now = Math.Max(s.lastObservedUtcSeconds + 60, Epoch + (p.steps[s.nextStepIndex].day - 1L) * 86400);
                m.Advance(now, 60, Facts());
            }
            if (m.ExportState().nextStepIndex != prefix) throw new InvalidOperationException("Nieosiągalny prefiks testowy.");
            return m;
        }
        public static W2Machine Restore(W2StateDto state, IW2SystemReadiness readiness = null) =>
            W2Machine.Restore(Catalog(), Program(), Config(), OnboardingJson.Read<W2StateDto>(OnboardingJson.Write(state)), readiness);
    }

    public sealed class TestReadiness : IW2SystemReadiness
    {
        public bool IsReady(string systemId) => true; // Test double only; production defaults to no future systems.
    }

    public sealed class TestWallet : IW2Wallet
    {
        public int coins = 100000, xp;
        public readonly Dictionary<string, int> materials = new Dictionary<string, int>();
        public readonly Dictionary<string, string> receipts = new Dictionary<string, string>();
        public bool throwAfterApplyOnce, reject;
        public bool CanAfford(Resources cost) => coins >= cost.coins && cost.materials.All(m => materials.TryGetValue(m.id, out int n) && n >= m.amount);
        public WalletApplyResult Apply(W2Transaction transaction)
        {
            string payload = OnboardingJson.Write(transaction);
            if (receipts.TryGetValue(transaction.operationId, out string prior))
            {
                if (payload != prior) throw new InvalidOperationException("ID z innym payloadem.");
                return WalletApplyResult.AlreadyApplied;
            }
            if (reject || !CanAfford(transaction.debit)) return WalletApplyResult.Rejected;
            coins += transaction.credit.coins - transaction.debit.coins;
            xp += transaction.credit.xp;
            foreach (var amount in transaction.debit.materials)
                materials[amount.id] -= amount.amount;
            foreach (var amount in transaction.credit.materials)
                materials[amount.id] = (materials.TryGetValue(amount.id, out int n) ? n : 0) + amount.amount;
            receipts.Add(transaction.operationId, payload);
            if (throwAfterApplyOnce) { throwAfterApplyOnce = false; throw new IOException("Symulowane przerwanie po trwałym paragonie."); }
            return WalletApplyResult.Applied;
        }
    }

    [TestFixture]
    public sealed class W2MachineTests
    {
        W2Catalog catalog;
        TestWallet wallet;
        W2Machine machine;

        [SetUp] public void SetUp()
        {
            catalog = W2TestData.Catalog(); wallet = new TestWallet();
            machine = W2Machine.Create(catalog, W2TestData.Tutorial());
            machine.Observe(machine.Onboarding.UtcSeconds, 0, 99, 99);
        }

        void Advance(int seconds) => machine.Observe(machine.Onboarding.UtcSeconds + seconds, seconds, 99, 99);
        void Day(int day) => machine.Observe(Math.Max(machine.Onboarding.UtcSeconds, W2TestData.Epoch + (day - 1L) * 86400), 0, 99, 99);
        void BuyPair()
        {
            Day(3); Advance(600);
            Assert.That(machine.PreparePurchase("para-08", "pair", wallet), Is.EqualTo(W2Block.None));
            Assert.That(machine.ApplyPending(wallet), Is.EqualTo(WalletApplyResult.Applied));
        }
        string Obstacle(string type = "krzak") => catalog.entries.First(d => d.kind == "obstacle" && d.id.EndsWith(type, StringComparison.Ordinal)).id;
        void EnableClearing()
        {
            BuyPair(); machine.Preview(Obstacle()); Advance(600); Day(8);
            Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.None));
        }
        void Start(string id)
        {
            machine.Preview(id); Advance(600);
            Assert.That(machine.PrepareClearing(id, "start:" + id, wallet), Is.EqualTo(W2Block.None));
            machine.ApplyPending(wallet);
        }
        void Reload() => machine = W2TestData.Restore(machine.ExportState());

        [Test] public void R8Contains49Purchases50ObstaclesAndAllNineBedPairs()
        {
            Assert.That(catalog.entries.Count(d => d.kind != "obstacle"), Is.EqualTo(49));
            Assert.That(catalog.entries.Count(d => d.kind == "obstacle"), Is.EqualTo(50));
            Assert.That(catalog.entries.Count(d => d.id.EndsWith("krzak", StringComparison.Ordinal)), Is.EqualTo(20));
            Assert.That(catalog.entries.Count(d => d.id.EndsWith("kamien", StringComparison.Ordinal)), Is.EqualTo(20));
            Assert.That(catalog.entries.Count(d => d.id.EndsWith("drzewo", StringComparison.Ordinal)), Is.EqualTo(10));
            Assert.That(catalog.entries.Where(d => d.kind == "para").Sum(d => d.cost.coins), Is.EqualTo(1800));
            Assert.That(catalog.entries.Single(d => d.id == "para-24").objectIds, Is.EqualTo(new[] { "W8-23", "W8-24" }));
        }

        [Test] public void PurchaseRequiresD3DespiteTutorialMakingExpansionAvailableInD2()
        {
            var tutorial = W2TestData.Tutorial(10);
            tutorial.Advance(W2TestData.Epoch + 86400, 600, new OnboardingFacts { beds = 6 });
            machine = W2Machine.Create(catalog, tutorial); machine.Observe(tutorial.UtcSeconds, 0, 1);
            Assert.That(tutorial.ActiveStep.metric, Is.EqualTo("beds"));
            Assert.That(machine.PreparePurchase("para-08", "early", wallet), Is.EqualTo(W2Block.Day));
            Assert.That(tutorial.DeferOptionalStep(), Is.True);
            Assert.That(wallet.receipts, Is.Empty);
        }

        [Test] public void OfflineDoesNotPurchaseOrPayAndSnapshotCannotMutateState()
        {
            int before = wallet.coins;
            Day(7);
            Assert.That(machine.PurchasedIds, Is.Empty);
            Assert.That(wallet.coins, Is.EqualTo(before));
            var copy = machine.ExportState(); copy.purchasedIds = new[] { "para-08" };
            Assert.That(machine.PurchasedIds, Is.Empty);
        }

        [Test] public void BuyingIsExplicitDataPricedAndDoubleTapsCannotDebitTwice()
        {
            int before = wallet.coins; BuyPair();
            int cost = catalog.entries.Single(d => d.id == "para-08").cost.coins;
            Assert.That(wallet.coins, Is.EqualTo(before - cost));
            Assert.That(machine.BedsAfterPurchases, Is.EqualTo(8));
            Assert.That(machine.PreparePurchase("para-08", "pair", wallet), Is.EqualTo(W2Block.AlreadyDone));
            Assert.That(machine.PreparePurchase("para-08", "another", wallet), Is.EqualTo(W2Block.AlreadyDone));
            Reload(); Assert.That(machine.IsPurchased("para-08"), Is.True);
            Assert.That(machine.GetSign("para-08", wallet).state, Is.EqualTo(SignState.Unlocked));
        }

        [Test] public void NoCoinsDoesNotReserveAGoalOrChargeAnything()
        {
            wallet.coins = 0; Advance(600);
            Assert.That(machine.PreparePurchase("para-08", "poor", wallet), Is.EqualTo(W2Block.Funds));
            Assert.That(machine.Onboarding.ExternalGoalId, Is.Empty);
            Assert.That(machine.Pending, Is.Null);
            Assert.That(machine.GetSign("para-08", wallet).canAfford, Is.False);
        }

        [TestCase("w2-X7-01")] [TestCase("w2-X7-11")] [TestCase("w2-X7-12")]
        [TestCase("szklarnia-1")] [TestCase("dom-2")] [TestCase("parcela-2")] [TestCase("w2-K")]
        public void UnimplementedSystemsStaySoonEvenWithUnlimitedMoneyAndLevel(string id)
        {
            Day(8); machine.Preview(id); Advance(600);
            Assert.That(machine.PreparePurchase(id, "future", wallet), Is.EqualTo(W2Block.SystemNotReady));
            Assert.That(machine.GetSign(id, wallet).state, Is.EqualTo(SignState.Soon));
            Assert.That(machine.GetSign(id, wallet).text, Is.EqualTo("Wkrótce"));
            Assert.That(wallet.receipts, Is.Empty);
        }

        [Test] public void LandSignsShowLevelBeforeSystemReadinessAndNeverSayForSale()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial());
            var sign = machine.GetSign("w2-X7-11", wallet);
            Assert.That(sign.state, Is.EqualTo(SignState.Locked));
            Assert.That(sign.text, Is.EqualTo("Od stopnia 7"));
            Assert.That(machine.GetSign("dom-2", wallet).state, Is.EqualTo(SignState.Hidden));
        }

        [Test] public void ReadyFutureLandCanBePurchasedOnlyAfterPreviewAndActiveGap()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial(), new TestReadiness());
            Day(8); machine.Observe(machine.Onboarding.UtcSeconds, 0, 7);
            Assert.That(machine.PreparePurchase("w2-X7-11", "buy-land", wallet), Is.EqualTo(W2Block.PreviewRequired));
            machine.Preview("w2-X7-11");
            machine.Observe(machine.Onboarding.UtcSeconds + 86400, 0, 7);
            Assert.That(machine.PreparePurchase("w2-X7-11", "buy-land", wallet), Is.EqualTo(W2Block.ActiveTime));
            Advance(600);
            var sign = machine.GetSign("w2-X7-11", wallet);
            Assert.That(sign.state, Is.EqualTo(SignState.Buyable));
            int before = wallet.coins;
            Assert.That(machine.PreparePurchase("w2-X7-11", "buy-land", wallet), Is.EqualTo(W2Block.None));
            machine.ApplyPending(wallet);
            Assert.That(wallet.coins, Is.EqualTo(before - catalog.entries.Single(e => e.id == "w2-X7-11").cost.coins));
            machine = W2TestData.Restore(machine.ExportState(), new TestReadiness());
            Assert.That(machine.IsPurchased("w2-X7-11"), Is.True);
        }

        [Test] public void ParcelRequiresLevelDependenciesAndAllMaterialsAtomically()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial(), new TestReadiness());
            machine.Observe(W2TestData.Epoch + 7 * 86400, 0, 7);
            Assert.That(machine.PreparePurchase("parcela-2", "parcel", wallet), Is.EqualTo(W2Block.Level));
            machine.Observe(machine.Onboarding.UtcSeconds, 0, 13);
            Assert.That(machine.PreparePurchase("parcela-3", "parcel3", wallet), Is.EqualTo(W2Block.Dependencies));
            machine.Preview("parcela-2"); Advance(600);
            Assert.That(machine.PreparePurchase("parcela-2", "parcel", wallet), Is.EqualTo(W2Block.Funds));
            foreach (var m in catalog.entries.Single(d => d.id == "parcela-2").cost.materials) wallet.materials[m.id] = m.amount;
            int before = wallet.coins;
            Assert.That(machine.PreparePurchase("parcela-2", "parcel", wallet), Is.EqualTo(W2Block.None));
            machine.ApplyPending(wallet);
            Assert.That(wallet.materials.Values.Sum(), Is.Zero);
            Assert.That(wallet.coins, Is.LessThan(before));
            Reload();
        }

        [Test] public void WeekOneBudgetIsSharedWithTutorialAndCannotBeBypassedByLevel99()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial(), new TestReadiness());
            machine.Observe(machine.Onboarding.UtcSeconds, 0, 99);
            machine.Preview("w2-X7-11"); Advance(600);
            Assert.That(machine.PreparePurchase("w2-X7-11", "fourth", wallet), Is.EqualTo(W2Block.Goal));
            Assert.That(machine.Onboarding.FirstWeekIntroductionCount, Is.EqualTo(3));
        }

        [TestCase("krzak")] [TestCase("drzewo")] [TestCase("kamien")]
        public void ObstacleMaturesOfflineButPaysOnlyOnExplicitClaimExactlyOnce(string type)
        {
            EnableClearing(); string id = Obstacle(type); var definition = catalog.entries.Single(e => e.id == id);
            int before = wallet.coins; Start(id);
            Assert.That(wallet.coins, Is.EqualTo(before - definition.cost.coins));
            Assert.That(machine.GetObstacleState(id), Is.EqualTo(ObstacleState.Clearing));
            Assert.That(machine.PrepareClaim(id, "early-claim"), Is.EqualTo(W2Block.ActiveTime));
            long now = machine.Onboarding.UtcSeconds;
            machine.Observe(now + definition.durationSeconds - 1, 0, 99);
            Assert.That(machine.GetObstacleState(id), Is.EqualTo(ObstacleState.Clearing));
            machine.Observe(now + definition.durationSeconds, 0, 99);
            Assert.That(machine.GetObstacleState(id), Is.EqualTo(ObstacleState.Ready));
            Assert.That(wallet.xp, Is.Zero); Assert.That(wallet.materials, Is.Empty);
            Reload(); Assert.That(machine.GetObstacleState(id), Is.EqualTo(ObstacleState.Ready));
            Assert.That(machine.PrepareClaim(id, "claim"), Is.EqualTo(W2Block.None));
            Reload(); machine.ApplyPending(wallet); Reload();
            Assert.That(machine.GetObstacleState(id), Is.EqualTo(ObstacleState.Claimed));
            Assert.That(wallet.xp, Is.EqualTo(definition.reward.xp));
            Assert.That(wallet.materials.Values.Sum(), Is.EqualTo(definition.reward.materials.Sum(m => m.amount)));
            Assert.That(machine.PrepareClaim(id, "claim"), Is.EqualTo(W2Block.AlreadyDone));
            Assert.That(machine.PrepareClaim(id, "claim-again"), Is.EqualTo(W2Block.AlreadyDone));
            Assert.That(machine.PrepareClearing(id, "again", wallet), Is.EqualTo(W2Block.AlreadyDone));
        }

        [Test] public void ClearingCannotBeIntroducedBeforeDayEightOrWithoutFirstPair()
        {
            Day(7); Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.Day));
            Assert.That(machine.PrepareClearing(Obstacle(), "early", wallet), Is.EqualTo(W2Block.Dependencies));
            Day(8); Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.Dependencies));
        }

        [Test] public void SecondObstacleCannotCreateAnotherGoalWhileFirstWaitsForClaim()
        {
            EnableClearing(); Start(Obstacle());
            string other = Obstacle("drzewo"); machine.Preview(other); Advance(600);
            Assert.That(machine.PrepareClearing(other, "second", wallet), Is.EqualTo(W2Block.Goal));
            Assert.That(machine.Onboarding.Advance(machine.Onboarding.UtcSeconds, 0, W2TestData.Facts()).wait, Is.EqualTo(OnboardingWait.ExternalGoal));
            Reload(); Assert.That(machine.Onboarding.ExternalGoalId, Is.Not.Empty);
        }

        [Test] public void TutorialAndW2ShareTheSameOptionalExpansionGoal()
        {
            var tutorial = W2TestData.Tutorial(10);
            tutorial.Advance(W2TestData.Epoch + 2 * 86400, 600, new OnboardingFacts { beds = 6 });
            machine = W2Machine.Create(catalog, tutorial); machine.Observe(tutorial.UtcSeconds, 0, 1);
            Assert.That(machine.PreparePurchase("para-08", "shared", wallet), Is.EqualTo(W2Block.None));
            Reload(); Assert.That(machine.Onboarding.ActiveStep.metric, Is.EqualTo("beds"));
            machine.ApplyPending(wallet);
            var result = machine.Onboarding.Advance(machine.Onboarding.UtcSeconds, 0, new OnboardingFacts { beds = 8 });
            Assert.That(result.completedStepId, Is.EqualTo("s11_para_lub_pozniej"));
            Assert.That(machine.Onboarding.ExternalGoalId, Is.Empty);
        }

        [Test] public void TutorialKeepsPriorityEvenBetweenItsSteps()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial(1), new TestReadiness());
            Day(8); machine.Preview("w2-X7-11"); Advance(600);
            Assert.That(machine.PreparePurchase("w2-X7-11", "steal", wallet), Is.EqualTo(W2Block.Goal));
        }

        [Test] public void NewMechanicNeedsTenActiveMinutesAfterPreviousIntroduction()
        {
            BuyPair(); machine.Preview(Obstacle()); Day(8);
            Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.PreviewRequired));
            Advance(599); Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.PreviewRequired));
            Advance(1); Assert.That(machine.IntroduceClearing(), Is.EqualTo(W2Block.None));
        }

        [Test] public void PendingPurchaseIsStableAcrossReplayAndRejectsRequestIdCollision()
        {
            Advance(600);
            Assert.That(machine.PreparePurchase("para-08", "same", wallet), Is.EqualTo(W2Block.None));
            string before = OnboardingJson.Write(machine.Pending);
            Reload(); Assert.That(machine.PreparePurchase("para-08", "same", wallet), Is.EqualTo(W2Block.None));
            Assert.That(OnboardingJson.Write(machine.Pending), Is.EqualTo(before));
            Assert.Throws<ArgumentException>(() => machine.PreparePurchase("para-10", "same", wallet));
            Assert.That(machine.PreparePurchase("para-10", "new", wallet), Is.EqualTo(W2Block.Pending));
        }

        [TestCase("purchase")] [TestCase("clear")] [TestCase("claim")]
        public void CrashAfterWalletAppliedBeforeAcknowledgementReplaysOneEffect(string action)
        {
            string id;
            if (action == "purchase") { Advance(600); id = "para-08"; machine.PreparePurchase(id, "crash", wallet); }
            else
            {
                EnableClearing(); id = Obstacle();
                if (action == "clear") { machine.Preview(id); Advance(600); machine.PrepareClearing(id, "crash", wallet); }
                else { Start(id); Advance(60); machine.PrepareClaim(id, "crash"); }
            }
            var saved = machine.ExportState(); wallet.throwAfterApplyOnce = true;
            Assert.Throws<IOException>(() => machine.ApplyPending(wallet));
            int balance = wallet.coins, xp = wallet.xp;
            machine = W2TestData.Restore(saved);
            Assert.That(machine.ApplyPending(wallet), Is.EqualTo(WalletApplyResult.AlreadyApplied));
            Assert.That(wallet.coins, Is.EqualTo(balance)); Assert.That(wallet.xp, Is.EqualTo(xp));
            Reload(); Assert.That(machine.Pending, Is.Null);
        }

        [Test] public void DefinitiveWalletRejectionReleasesUnpaidGoalAndAllowsExplicitRetry()
        {
            Advance(600); machine.PreparePurchase("para-08", "reject", wallet); wallet.reject = true;
            Assert.That(machine.ApplyPending(wallet), Is.EqualTo(WalletApplyResult.Rejected));
            Assert.That(machine.PurchasedIds, Is.Empty); Reload(); Assert.That(machine.Pending, Is.Null);
            Assert.That(machine.Onboarding.ExternalGoalId, Is.Empty);
            wallet.reject = false;
            Assert.That(machine.PreparePurchase("para-08", "reject", wallet), Is.EqualTo(W2Block.None));
            machine.ApplyPending(wallet); Assert.That(machine.IsPurchased("para-08"), Is.True);
        }

        [Test] public void BackwardsClockNeverRewindsTimersAndOfflineDoesNotAdvanceActiveTime()
        {
            EnableClearing(); Start(Obstacle()); var saved = machine.ExportState();
            machine.Observe(machine.Onboarding.UtcSeconds - 3600, 0, 1);
            Assert.That(machine.Onboarding.UtcSeconds, Is.EqualTo(saved.onboarding.lastObservedUtcSeconds));
            machine.Observe(machine.Onboarding.UtcSeconds + 86400, 0, 1);
            Assert.That(machine.Onboarding.ActiveSeconds, Is.EqualTo(saved.onboarding.activeSeconds));
            Assert.That(machine.GetObstacleState(Obstacle()), Is.EqualTo(ObstacleState.Ready));
            Assert.That(wallet.xp, Is.Zero); Reload();
        }

        [TestCase(-1)] [TestCase(2)] public void InvalidClockDeltaCannotPartiallyMutateState(long delta)
        {
            string before = OnboardingJson.Write(machine.ExportState());
            Assert.Throws<ArgumentOutOfRangeException>(() => machine.Observe(machine.Onboarding.UtcSeconds + 1, delta, 100));
            Assert.That(OnboardingJson.Write(machine.ExportState()), Is.EqualTo(before));
        }

        [TestCase("version")] [TestCase("catalog")] [TestCase("purchase")] [TestCase("events")]
        [TestCase("preview")] [TestCase("null")] [TestCase("goal")] [TestCase("clock")]
        public void CorruptedOrNewerSaveIsRejectedWithoutMutatingInput(string kind)
        {
            var saved = machine.ExportState();
            switch (kind)
            {
                case "version": saved.schemaVersion = 2; break;
                case "catalog": saved.catalogId = "other"; break;
                case "purchase": saved.purchasedIds = new[] { "para-08" }; break;
                case "events": saved.completedEventIds = new[] { "oczyszczanie" }; break;
                case "preview": saved.previews = new[] { new PreviewDto { id = "bad", activeSeconds = 0, utcSeconds = W2TestData.Epoch } }; break;
                case "null": saved.obstacles = null; break;
                case "goal": saved.goals.activeGoalId = "bad"; break;
                case "clock": saved.onboarding.lastObservedUtcSeconds = 0; break;
            }
            string before = OnboardingJson.Write(saved);
            Assert.That(() => W2TestData.Restore(saved), Throws.Exception);
            Assert.That(OnboardingJson.Write(saved), Is.EqualTo(before));
        }

        [TestCase("coins")] [TestCase("reward")] [TestCase("duplicate")] [TestCase("timer")]
        [TestCase("claim")] [TestCase("missing-receipt")] [TestCase("pending-type")]
        public void TamperedProcessAndTransactionLedgerAreRejected(string kind)
        {
            EnableClearing(); Start(Obstacle()); var saved = machine.ExportState();
            switch (kind)
            {
                case "coins": saved.receipts[0].debit.coins++; break;
                case "reward": saved.receipts[0].credit.xp = 999; break;
                case "duplicate": saved.receipts = saved.receipts.Concat(new[] { saved.receipts[0] }).ToArray(); break;
                case "timer": saved.obstacles[0].readyUtcSeconds--; break;
                case "claim": saved.obstacles[0].claimed = true; break;
                case "missing-receipt": saved.receipts = saved.receipts.Take(1).ToArray(); break;
                case "pending-type": saved.pending = new W2Transaction { action = "claim", targetId = "para-08" }; break;
            }
            Assert.That(() => W2TestData.Restore(saved), Throws.Exception);
        }

        [Test] public void EmptyBrokenAndMissingFieldJsonIsRejectedWithoutReset()
        {
            Assert.Throws<FormatException>(() => OnboardingJson.Read<W2StateDto>("{}"));
            Assert.Throws<FormatException>(() => OnboardingJson.Read<W2StateDto>("{bad"));
            Assert.Throws<FormatException>(() => OnboardingJson.Read<W2StateDto>(""));
        }

        [Test] public void AllNinePairsFollowR8DatesAndDependenciesAndReach24BedsFor1800Coins()
        {
            BuyPair(); machine.Preview(Obstacle()); Advance(600); Day(8); machine.IntroduceClearing();
            foreach (var pair in catalog.entries.Where(d => d.kind == "para" && d.id != "para-08"))
            {
                Assert.That(machine.PreparePurchase(pair.id, pair.id, wallet), Is.Not.EqualTo(W2Block.None));
                Day(pair.earliestDay); Advance(600);
                Assert.That(machine.PreparePurchase(pair.id, pair.id, wallet), Is.EqualTo(W2Block.None), pair.id);
                machine.ApplyPending(wallet); Reload();
            }
            Assert.That(machine.BedsAfterPurchases, Is.EqualTo(24));
            Assert.That(wallet.coins, Is.EqualTo(100000 - 1800));
            Assert.That(machine.PurchasedIds.Length, Is.EqualTo(9));
        }

        [Test] public void FinishedObstacleDoesNotBlockNextKnownClearingByANewMechanicCooldown()
        {
            EnableClearing(); string first = Obstacle(), second = Obstacle("kamien");
            machine.Preview(second); Start(first); Advance(30);
            machine.PrepareClaim(first, "first-claim"); machine.ApplyPending(wallet);
            Assert.That(machine.PrepareClearing(second, "next", wallet), Is.EqualTo(W2Block.None));
            machine.ApplyPending(wallet); Reload();
            Assert.That(machine.GetObstacleState(second), Is.EqualTo(ObstacleState.Clearing));
        }

        [Test] public void InvalidUpperClockCannotTurnDurationIntoImmediateFreeCompletion()
        {
            EnableClearing(); string id = Obstacle("drzewo"); machine.Preview(id); Advance(600);
            machine.Observe(253402300790, 0, 99);
            Assert.That(machine.PrepareClearing(id, "end-of-time", wallet), Is.EqualTo(W2Block.ClockRange));
            Assert.That(machine.Pending, Is.Null); Assert.That(machine.Onboarding.ExternalGoalId, Is.Empty);
        }

        [Test] public void DirectSharedGoalCannotInterruptTutorialOrBurnGapOffline()
        {
            var tutorial = W2TestData.Tutorial(1);
            Assert.That(tutorial.CanBeginSharedGoal("next", "new-system"), Is.EqualTo(SharedGoalWait.Tutorial));
            tutorial = W2TestData.Tutorial();
            tutorial.ObserveTime(tutorial.UtcSeconds + 7 * 86400, 0);
            Assert.That(tutorial.CanBeginSharedGoal("next", "new-system"), Is.EqualTo(SharedGoalWait.IntroductionGap));
            tutorial.ObserveTime(tutorial.UtcSeconds + 600, 600);
            Assert.That(tutorial.TryBeginSharedGoal("next", "new-system"), Is.True);
            Assert.That(tutorial.CanBeginSharedGoal("other", "other-system"), Is.EqualTo(SharedGoalWait.OtherGoal));
            var restored = OnboardingMachine.Restore(W2TestData.Program(), W2TestData.Config(), tutorial.ExportState());
            restored.RestoreSharedGoals(tutorial.ExportSharedGoals());
            Assert.That(restored.Advance(restored.UtcSeconds, 0, W2TestData.Facts()).wait, Is.EqualTo(OnboardingWait.ExternalGoal));
            Assert.That(restored.CompleteSharedGoal("next"), Is.True);
            Assert.That(restored.CompleteSharedGoal("next"), Is.False);
        }

        [Test] public void LevelZeroRemainsUnagreedEvenIfAnAdapterClaimsSystemReadiness()
        {
            machine = W2Machine.Create(catalog, W2TestData.Tutorial(), new TestReadiness());
            Day(8); machine.Preview("w2-K"); Advance(600);
            Assert.That(machine.PreparePurchase("w2-K", "unagreed", wallet), Is.EqualTo(W2Block.SystemNotReady));
            Assert.That(wallet.receipts, Is.Empty);
        }

        [Test] public void RejectedClaimKeepsReadyObstacleAndRewardCanBeRetriedExplicitly()
        {
            EnableClearing(); Start(Obstacle()); Advance(30);
            machine.PrepareClaim(Obstacle(), "reward-rejected"); wallet.reject = true;
            Assert.That(machine.ApplyPending(wallet), Is.EqualTo(WalletApplyResult.Rejected)); Reload();
            Assert.That(machine.GetObstacleState(Obstacle()), Is.EqualTo(ObstacleState.Ready));
            Assert.That(machine.Onboarding.ExternalGoalId, Is.Not.Empty);
            Assert.That(machine.Pending, Is.Null); Assert.That(wallet.xp, Is.Zero);
            wallet.reject = false; machine.PrepareClaim(Obstacle(), "reward-retry"); machine.ApplyPending(wallet);
            Reload(); Assert.That(machine.GetObstacleState(Obstacle()), Is.EqualTo(ObstacleState.Claimed));
        }

        [TestCase("cycle")] [TestCase("negative-cost")] [TestCase("unknown-dependency")]
        [TestCase("duplicate-id")] [TestCase("gap")] [TestCase("budget")]
        public void InvalidCatalogCannotCreateAnUnreachableOrUnsafeWorld(string kind)
        {
            switch (kind)
            {
                case "cycle": catalog.entries[0].dependencies = new[] { "para-10" }; break;
                case "negative-cost": catalog.entries[0].cost.coins = -1; break;
                case "unknown-dependency": catalog.entries[0].dependencies = new[] { "unknown" }; break;
                case "duplicate-id": catalog.entries[1].id = catalog.entries[0].id; break;
                case "gap": catalog.introductionGapSeconds = 599; break;
                case "budget": catalog.maxNoveltiesFirstWeek = 4; break;
            }
            Assert.Throws<FormatException>(() => W2Machine.Create(catalog, W2TestData.Tutorial()));
        }
    }
}
