using System;
using System.Linq;
using Ember.Onboarding;

namespace Ember.W2Unlocks
{
    /// <summary>Plain C# rules. The host saves this envelope together with the wallet and its receipts.
    /// Prepare -> persist -> ApplyPending -> persist -> presentation. All calls belong to one game thread.</summary>
    public sealed partial class W2Machine
    {
        readonly W2Catalog catalog;
        readonly W2StateDto state;
        readonly IW2SystemReadiness readiness;
        public OnboardingMachine Onboarding { get; }

        W2Machine(W2Catalog catalog, OnboardingMachine onboarding, W2StateDto state, IW2SystemReadiness readiness)
        {
            this.catalog = Copy(catalog);
            ValidateCatalog(this.catalog);
            this.state = Copy(state);
            this.readiness = readiness ?? new PreviewOnlySystems();
            Onboarding = onboarding ?? throw new ArgumentNullException(nameof(onboarding));
            ValidateState();
        }

        public static W2Machine Create(W2Catalog catalog, OnboardingMachine onboarding, IW2SystemReadiness readiness = null)
        {
            if (catalog == null || onboarding == null) throw new ArgumentNullException();
            if (onboarding.ExternalGoalId.Length > 0 || onboarding.ExportSharedGoals().introductions.Length > 0)
                throw new ArgumentException("Nowe W2 wymaga nieużytego rejestru celów W2.");
            return new W2Machine(catalog, onboarding, new W2StateDto { catalogId = catalog.id,
                onboarding = onboarding.ExportState(), goals = onboarding.ExportSharedGoals() }, readiness);
        }

        public static W2Machine Restore(W2Catalog catalog, OnboardingProgram program, OnboardingConfig config,
            W2StateDto saved, IW2SystemReadiness readiness = null)
        {
            if (saved == null) throw new FormatException("Brak stanu W2; zachowaj źródło i spróbuj kopii zapasowej.");
            if (saved.schemaVersion > 1) throw new NotSupportedException("Nowszy zapis W2; nie nadpisuj go.");
            var onboarding = OnboardingMachine.Restore(program, config, saved.onboarding);
            onboarding.RestoreSharedGoals(saved.goals);
            return new W2Machine(catalog, onboarding, saved, readiness);
        }

        public W2StateDto ExportState()
        {
            var copy = Copy(state);
            copy.onboarding = Onboarding.ExportState();
            copy.goals = Onboarding.ExportSharedGoals();
            return copy;
        }

        public void Observe(long utcSeconds, long foregroundSeconds, int level, int chapter = 0)
        {
            if (level < 1 || chapter < 0) throw new ArgumentOutOfRangeException();
            Onboarding.ObserveTime(utcSeconds, foregroundSeconds);
            state.highestLevel = Math.Max(state.highestLevel, level);
            state.highestChapter = Math.Max(state.highestChapter, chapter);
            SyncTutorialEvents();
        }

        void SyncTutorialEvents()
        {
            var saved = Onboarding.ExportState();
            if (saved.completedStepIds.Contains("s02_posadz")) AddEvent("tutorial-uprawa");
            var trade = catalog.events.Single(e => e.id == "tutorial-stragan");
            if (saved.completedStepIds.Contains("s05_sprzedaj") && Onboarding.ActiveSeconds >= trade.earliestActiveSeconds &&
                trade.dependencies.All(Completed)) AddEvent(trade.id);
        }

        public bool IsPurchased(string id) { Definition(id); return state.purchasedIds.Contains(id); }
        public int BedsAfterPurchases => catalog.entries.Where(e => state.purchasedIds.Contains(e.id))
            .Select(e => e.bedsAfterPurchase).DefaultIfEmpty(0).Max();
        public W2Transaction Pending => state.pending == null ? null : Copy(state.pending);
        public string[] PurchasedIds => state.purchasedIds.ToArray();

        public ObstacleState GetObstacleState(string id)
        {
            if (Definition(id).kind != "obstacle") throw new ArgumentException("To nie przeszkoda.");
            var progress = state.obstacles.SingleOrDefault(o => o.id == id);
            if (progress == null) return ObstacleState.Untouched;
            if (progress.claimed) return ObstacleState.Claimed;
            return Onboarding.UtcSeconds >= progress.readyUtcSeconds ? ObstacleState.Ready : ObstacleState.Clearing;
        }

        public bool Preview(string id)
        {
            var definition = Definition(id);
            if (state.highestLevel < definition.visibleFromLevel || state.previews.Any(p => p.id == id)) return false;
            state.previews = state.previews.Concat(new[] { new PreviewDto { id = id,
                activeSeconds = Onboarding.ActiveSeconds, utcSeconds = Onboarding.UtcSeconds } }).ToArray();
            return true; // Presentation acknowledged the previously locked object; this never opens another goal.
        }

        public SignView GetSign(string id, IW2Wallet wallet)
        {
            var d = Definition(id);
            var view = new SignView { cost = Copy(d.cost), canAfford = wallet != null && wallet.CanAfford(Copy(d.cost)) };
            if (state.purchasedIds.Contains(id) || d.kind == "obstacle" && GetObstacleState(id) == ObstacleState.Claimed)
                { view.state = SignState.Unlocked; view.text = d.kind == "obstacle" ? "Usunięte" : "Kupione"; return view; }
            if (d.kind == "obstacle" && GetObstacleState(id) != ObstacleState.Untouched || state.pending?.targetId == id)
                { view.state = SignState.InProgress; view.text = d.kind == "obstacle" && GetObstacleState(id) == ObstacleState.Ready ? "Gotowe do odbioru" : "W trakcie"; return view; }
            view.block = Eligibility(d);
            if (view.block == W2Block.Hidden) { view.state = SignState.Hidden; view.text = ""; }
            else if (view.block == W2Block.Level) { view.state = SignState.Locked; view.text = "Od stopnia " + d.level; }
            else if (view.block == W2Block.None || view.block == W2Block.PreviewRequired || view.block == W2Block.ActiveTime || view.block == W2Block.Goal)
            {
                view.state = SignState.Buyable;
                view.text = d.cost.coins + " monet" + (d.cost.materials.Length > 0 ? " + " +
                    string.Join(", ", d.cost.materials.Select(m => m.amount + " " + m.id)) : "");
            }
            else { view.state = SignState.Soon; view.text = "Wkrótce"; }
            return view;
        }

        public W2Block IntroduceClearing()
        {
            const string id = "oczyszczanie";
            if (state.completedEventIds.Contains(id)) return W2Block.AlreadyDone;
            var e = catalog.events.Single(x => x.id == id);
            if (Onboarding.Day < e.earliestDay) return W2Block.Day;
            if (state.highestLevel < e.level) return W2Block.Level;
            if (!e.dependencies.All(Completed)) return W2Block.Dependencies;
            if (!state.previews.Any(p => Definition(p.id).kind == "obstacle" &&
                Onboarding.ActiveSeconds - p.activeSeconds >= catalog.introductionGapSeconds)) return W2Block.PreviewRequired;
            if (!Onboarding.TryBeginSharedGoal("w2:event:" + id, id)) return W2Block.Goal;
            AddEvent(id);
            Onboarding.CompleteSharedGoal("w2:event:" + id);
            return W2Block.None;
        }

        public W2Block PreparePurchase(string id, string requestId, IW2Wallet wallet) => Prepare(id, requestId, "purchase", wallet);
        public W2Block PrepareClearing(string id, string requestId, IW2Wallet wallet) => Prepare(id, requestId, "clear", wallet);
        public W2Block PrepareClaim(string id, string requestId) => Prepare(id, requestId, "claim", null);

        W2Block Prepare(string id, string requestId, string action, IW2Wallet wallet)
        {
            var d = Definition(id);
            if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 200) throw new ArgumentException("Brak poprawnego ID żądania.");
            if ((action == "purchase") == (d.kind == "obstacle")) throw new ArgumentException("Niewłaściwa akcja dla obiektu.");
            var existing = state.receipts.Concat(state.pending == null ? Array.Empty<W2Transaction>() : new[] { state.pending })
                .SingleOrDefault(t => t.requestId == requestId);
            if (existing != null)
            {
                if (existing.targetId != id || existing.action != action) throw new ArgumentException("ID żądania użyte do innej akcji.");
                return existing == state.pending ? W2Block.None : W2Block.AlreadyDone;
            }
            if (state.pending != null) return W2Block.Pending;
            if (action == "claim")
            {
                if (GetObstacleState(id) == ObstacleState.Claimed) return W2Block.AlreadyDone;
                if (GetObstacleState(id) != ObstacleState.Ready) return W2Block.ActiveTime;
            }
            else
            {
                if (state.purchasedIds.Contains(id) || d.kind == "obstacle" && GetObstacleState(id) != ObstacleState.Untouched)
                    return W2Block.AlreadyDone;
                var blocked = Eligibility(d);
                if (blocked != W2Block.None) return blocked;
                if (action == "clear" && Onboarding.UtcSeconds > 253402300799 - d.durationSeconds) return W2Block.ClockRange;
                if (wallet == null) throw new ArgumentNullException(nameof(wallet));
                if (!wallet.CanAfford(Copy(d.cost))) return W2Block.Funds;
                if (!Onboarding.TryBeginSharedGoal(GoalId(id, action), SharedSystem(d), TutorialSystem(d))) return W2Block.Goal;
            }
            state.pending = new W2Transaction { operationId = OperationId(id, action), requestId = requestId, targetId = id,
                action = action, preparedUtcSeconds = Onboarding.UtcSeconds, debit = action == "claim" ? new Resources() : Copy(d.cost),
                credit = action == "claim" ? Copy(d.reward) : new Resources() };
            return W2Block.None;
        }

        public WalletApplyResult ApplyPending(IW2Wallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (state.pending == null) throw new InvalidOperationException("Nie ma przygotowanej transakcji.");
            var t = state.pending;
            if (t.action == "clear" && Onboarding.UtcSeconds > 253402300799 - Definition(t.targetId).durationSeconds)
                throw new InvalidOperationException("Zegar poza zakresem rozpoczęcia procesu. Zachowaj oczekującą transakcję.");
            var applied = wallet.Apply(Copy(t)); // Exception leaves the SAME pending transaction for replay.
            if (applied == WalletApplyResult.Rejected)
            {
                // A definitive rejection has no wallet effect. Release an unpaid reservation so
                // missing materials cannot lock the goal slot needed to obtain those materials.
                if (t.action != "claim") Onboarding.ReleaseRejectedSharedGoal(GoalId(t.targetId, t.action));
                state.pending = null;
                return applied;
            }
            if (applied != WalletApplyResult.Applied && applied != WalletApplyResult.AlreadyApplied)
                throw new InvalidOperationException("Nieznany wynik portfela; zachowaj intencję.");
            if (t.action == "purchase")
            {
                state.purchasedIds = state.purchasedIds.Concat(new[] { t.targetId }).ToArray();
                if (catalog.events.Any(e => e.id == t.targetId)) AddEvent(t.targetId);
                Onboarding.CompleteSharedGoal(GoalId(t.targetId, t.action));
            }
            else if (t.action == "clear")
            {
                long start = Onboarding.UtcSeconds;
                state.obstacles = state.obstacles.Concat(new[] { new ObstacleProgressDto { id = t.targetId,
                    startedUtcSeconds = start, readyUtcSeconds = start + Definition(t.targetId).durationSeconds } }).ToArray();
            }
            else
            {
                state.obstacles.Single(o => o.id == t.targetId).claimed = true;
                Onboarding.CompleteSharedGoal(GoalId(t.targetId, "clear"));
            }
            state.receipts = state.receipts.Concat(new[] { Copy(t) }).ToArray();
            state.pending = null;
            return applied;
        }

        W2Block Eligibility(W2Definition d)
        {
            if (state.highestLevel < d.visibleFromLevel) return W2Block.Hidden;
            if (d.level == 0) return W2Block.SystemNotReady; // r8: threshold not agreed, never a free level-zero unlock.
            if (state.highestLevel < d.level) return W2Block.Level;
            if (!d.dependencies.All(Completed)) return W2Block.Dependencies;
            if (state.highestChapter < d.chapter) return W2Block.Chapter;
            if (d.requiresReadySystem && !readiness.IsReady(d.systemId)) return W2Block.SystemNotReady;
            if (Onboarding.Day < d.earliestDay) return W2Block.Day;
            bool tutorialPreview = d.kind == "para" && Onboarding.WasSystemPreviewed("plot_expansion");
            var preview = state.previews.SingleOrDefault(p => p.id == d.id);
            if (!tutorialPreview && preview == null) return W2Block.PreviewRequired;
            if (!tutorialPreview && Onboarding.ActiveSeconds - preview.activeSeconds < catalog.introductionGapSeconds)
                return W2Block.ActiveTime;
            if (state.pending != null) return W2Block.Pending;
            return Onboarding.CanBeginSharedGoal(GoalId(d.id, d.kind == "obstacle" ? "clear" : "purchase"),
                SharedSystem(d), TutorialSystem(d)) == SharedGoalWait.None ? W2Block.None : W2Block.Goal;
        }

        bool Completed(string id) => state.purchasedIds.Contains(id) || state.completedEventIds.Contains(id);
        void AddEvent(string id)
        {
            if (!state.completedEventIds.Contains(id)) state.completedEventIds = state.completedEventIds.Concat(new[] { id }).ToArray();
        }
        W2Definition Definition(string id) => catalog.entries.SingleOrDefault(e => e.id == id) ?? throw new ArgumentException("Nieznane ID W2: " + id);
        static string SharedSystem(W2Definition d) => d.kind == "para" ? "plot_expansion" : d.systemId;
        static string TutorialSystem(W2Definition d) => d.id == "para-08" ? "plot_expansion" : "";
        static string GoalId(string id, string action) => "w2:" + action + ":" + id;
        string OperationId(string id, string action) => "w2:" + catalog.id + ":" + action + ":" + id;
        static T Copy<T>(T value) => OnboardingJson.Read<T>(OnboardingJson.Write(value));
    }
}
