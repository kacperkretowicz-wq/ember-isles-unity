using System;
using System.Collections.Generic;
using System.Linq;
using Ember.Onboarding;

namespace Ember.W2Unlocks
{
    public sealed partial class W2Machine
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new FormatException(message);
        }

        static void Unique(IEnumerable<string> values, string field)
        {
            Require(values != null, "Brak: " + field);
            var array = values.ToArray();
            Require(array.All(v => !string.IsNullOrWhiteSpace(v)) && array.Distinct().Count() == array.Length,
                "Niepoprawne lub powtórzone ID: " + field);
        }

        static void ValidateResources(Resources value)
        {
            Require(value != null && value.coins >= 0 && value.xp >= 0 && value.materials != null &&
                value.materials.All(m => m != null && m.amount > 0), "Niepoprawne zasoby.");
            Unique(value.materials.Select(m => m.id), "materiały");
        }

        static void ValidateCatalog(W2Catalog c)
        {
            Require(c != null && c.schemaVersion == 1 && !string.IsNullOrWhiteSpace(c.id) &&
                c.introductionGapSeconds >= 600 && c.maxNoveltiesFirstWeek >= 2 && c.maxNoveltiesFirstWeek <= 3 &&
                c.entries != null && c.events != null && c.entries.All(e => e != null) && c.events.All(e => e != null), "Niepoprawny katalog W2.");
            Unique(c.entries.Select(e => e.id), "katalog");
            Unique(c.events.Select(e => e.id), "wydarzenia");
            var allIds = new HashSet<string>(c.entries.Select(e => e.id).Concat(c.events.Select(e => e.id)));
            foreach (var d in c.entries)
            {
                Require(new[] { "para", "parcela", "budynek", "miejsce", "dzialka", "obstacle" }.Contains(d.kind) &&
                    !string.IsNullOrWhiteSpace(d.systemId) && d.level >= 0 && d.visibleFromLevel >= 1 &&
                    (d.level == 0 || d.visibleFromLevel <= d.level) && d.chapter >= 0 && d.durationSeconds >= 0 &&
                    d.earliestDay >= 1 && d.bedsAfterPurchase >= 0 && d.objectIds != null, "Niepoprawna definicja: " + d.id);
                Unique(d.objectIds, "obiekty " + d.id);
                Require(d.objectIds.Length > 0 && (d.kind == "obstacle") == (d.durationSeconds > 0), "Brak obiektu lub czasu przeszkody.");
                ValidateResources(d.cost); ValidateResources(d.reward);
                Require(d.cost.xp == 0 && (d.kind == "obstacle" ||
                    d.reward.coins == 0 && d.reward.xp == 0 && d.reward.materials.Length == 0), "Zakup nie może produkować dochodu.");
                Unique(d.dependencies, "zależności " + d.id);
                Require(d.dependencies.All(id => allIds.Contains(id) && id != d.id), "Nieznana zależność: " + d.id);
            }
            foreach (var e in c.events)
            {
                Require(e.earliestDay >= 1 && e.earliestActiveSeconds >= 0 && e.level >= 1 &&
                    !string.IsNullOrWhiteSpace(e.systemId) && !string.IsNullOrWhiteSpace(e.kind), "Niepoprawne wydarzenie.");
                Unique(e.dependencies, "zależności wydarzenia");
                Require(e.dependencies.All(id => allIds.Contains(id) && id != e.id), "Nieznana zależność wydarzenia.");
            }
            foreach (var id in new[] { "tutorial-uprawa", "tutorial-stragan", "oczyszczanie" })
                Require(c.events.Any(e => e.id == id), "Brak wydarzenia: " + id);
            var visiting = new HashSet<string>(); var visited = new HashSet<string>();
            Action<string> visit = null;
            visit = id =>
            {
                if (visited.Contains(id)) return;
                Require(visiting.Add(id), "Cykl zależności: " + id);
                foreach (var dep in c.entries.Where(e => e.id == id).SelectMany(e => e.dependencies)
                    .Concat(c.events.Where(e => e.id == id).SelectMany(e => e.dependencies)).Distinct()) visit(dep);
                visiting.Remove(id); visited.Add(id);
            };
            foreach (var id in allIds) visit(id);
        }

        void ValidateState()
        {
            Require(state.schemaVersion == 1 && state.catalogId == catalog.id, "Niezgodna wersja lub katalog. Wymagana jawna migracja.");
            Require(Onboarding.IntroductionGapSeconds == catalog.introductionGapSeconds &&
                Onboarding.MaxSystemsFirstWeek == catalog.maxNoveltiesFirstWeek, "Samouczek i W2 wymagają jednej polityki tempa.");
            Require(state.highestLevel >= 1 && state.highestChapter >= 0 && state.obstacles != null &&
                state.previews != null && state.receipts != null && state.obstacles.All(o => o != null) &&
                state.previews.All(p => p != null) && state.receipts.All(t => t != null), "Niekompletny zapis W2.");
            Unique(state.purchasedIds, "zakupy"); Unique(state.completedEventIds, "wydarzenia ukończone");
            Unique(state.obstacles.Select(o => o.id), "przeszkody"); Unique(state.previews.Select(p => p.id), "zapowiedzi");
            foreach (var id in state.purchasedIds)
            {
                var d = Definition(id);
                Require(d.kind != "obstacle" && d.level > 0 && d.dependencies.All(Completed) && Onboarding.Day >= d.earliestDay &&
                    state.highestLevel >= d.level && state.highestChapter >= d.chapter, "Zakup bez spełnionych warunków: " + id);
            }
            foreach (var id in state.completedEventIds)
            {
                var e = catalog.events.SingleOrDefault(x => x.id == id);
                Require(e != null && e.dependencies.All(Completed) && Onboarding.Day >= e.earliestDay &&
                    Onboarding.ActiveSeconds >= e.earliestActiveSeconds && state.highestLevel >= e.level,
                    "Wydarzenie przed spełnieniem warunków: " + id);
                if (catalog.entries.Any(d => d.id == id)) Require(state.purchasedIds.Contains(id), "Wydarzenie zakupu bez zakupu.");
            }
            var tutorial = Onboarding.ExportState();
            Require(!state.completedEventIds.Contains("tutorial-uprawa") || tutorial.completedStepIds.Contains("s02_posadz"), "Uprawa bez faktu samouczka.");
            Require(!state.completedEventIds.Contains("tutorial-stragan") || tutorial.completedStepIds.Contains("s05_sprzedaj"), "Handel bez faktu samouczka.");
            foreach (var p in state.previews)
            {
                Definition(p.id);
                Require(p.activeSeconds >= 0 && p.activeSeconds <= Onboarding.ActiveSeconds && p.utcSeconds >= Onboarding.StartedUtcSeconds &&
                    p.utcSeconds <= Onboarding.UtcSeconds && p.activeSeconds <= p.utcSeconds - Onboarding.StartedUtcSeconds, "Niepoprawny czas zapowiedzi.");
            }
            foreach (var o in state.obstacles)
            {
                var d = Definition(o.id);
                Require(d.kind == "obstacle" && d.dependencies.All(Completed) &&
                    o.startedUtcSeconds >= Onboarding.StartedUtcSeconds + (d.earliestDay - 1L) * 86400 &&
                    o.startedUtcSeconds <= Onboarding.UtcSeconds && o.startedUtcSeconds <= 253402300799 - d.durationSeconds &&
                    o.readyUtcSeconds == o.startedUtcSeconds + d.durationSeconds &&
                    (!o.claimed || o.readyUtcSeconds <= Onboarding.UtcSeconds), "Niepoprawny proces przeszkody.");
            }
            var transactions = state.receipts.Concat(state.pending == null ? Array.Empty<W2Transaction>() : new[] { state.pending }).ToArray();
            Unique(transactions.Select(t => t.requestId), "żądania"); Unique(transactions.Select(t => t.operationId), "transakcje");
            foreach (var t in transactions)
            {
                var d = Definition(t.targetId);
                Require(t.action == "purchase" && d.kind != "obstacle" || (t.action == "clear" || t.action == "claim") && d.kind == "obstacle", "Niezgodny typ transakcji.");
                ValidateResources(t.debit); ValidateResources(t.credit);
                Require(t.operationId == OperationId(t.targetId, t.action) && t.requestId.Length <= 200 &&
                    t.preparedUtcSeconds >= Onboarding.StartedUtcSeconds && t.preparedUtcSeconds <= Onboarding.UtcSeconds &&
                    Same(t.debit, t.action == "claim" ? new Resources() : d.cost) &&
                    Same(t.credit, t.action == "claim" ? d.reward : new Resources()), "Uszkodzony paragon lub kwota transakcji.");
                Require(t.preparedUtcSeconds >= Onboarding.StartedUtcSeconds + (d.earliestDay - 1L) * 86400,
                    "Transakcja przygotowana przed terminem r8.");
            }
            foreach (var d in catalog.entries)
            {
                bool purchase = state.purchasedIds.Contains(d.id);
                var obstacle = state.obstacles.SingleOrDefault(o => o.id == d.id);
                Require(purchase == HasReceipt(d.id, "purchase") && (obstacle != null) == HasReceipt(d.id, "clear") &&
                    (obstacle != null && obstacle.claimed) == HasReceipt(d.id, "claim"), "Stan nie zgadza się z paragonami: " + d.id);
                if (purchase && catalog.events.Any(e => e.id == d.id))
                    Require(state.completedEventIds.Contains(d.id), "Brak wydarzenia zakupu.");
            }
            if (state.pending != null)
            {
                var t = state.pending;
                Require(t.action == "claim" ? GetObstacleState(t.targetId) == ObstacleState.Ready :
                    t.action == "clear" ? GetObstacleState(t.targetId) == ObstacleState.Untouched : !state.purchasedIds.Contains(t.targetId), "Transakcja już zakończona.");
                if (t.action != "claim")
                {
                    var d = Definition(t.targetId);
                    Require(d.level > 0 && d.dependencies.All(Completed) && state.highestLevel >= d.level && Onboarding.Day >= d.earliestDay &&
                        state.highestChapter >= d.chapter && (d.kind == "para" && Onboarding.WasSystemPreviewed("plot_expansion") ||
                        state.previews.Any(p => p.id == d.id && Onboarding.ActiveSeconds - p.activeSeconds >= catalog.introductionGapSeconds)), "Transakcja przed warunkami.");
                }
            }
            var open = state.obstacles.Where(o => !o.claimed).Select(o => GoalId(o.id, "clear"))
                .Concat(state.pending != null && state.pending.action != "claim" ? new[] { GoalId(state.pending.targetId, state.pending.action) } : Array.Empty<string>()).Distinct().ToArray();
            Require(open.Length <= 1 && Onboarding.ExternalGoalId == open.SingleOrDefault() + "", "Niespójny wspólny aktywny cel.");
            var goals = Onboarding.ExportSharedGoals();
            foreach (var goal in goals.introductions)
                Require(goal.goalId == "w2:event:oczyszczanie" && goal.systemId == "oczyszczanie" &&
                    goal.day >= catalog.events.Single(e => e.id == "oczyszczanie").earliestDay && state.completedEventIds.Contains("oczyszczanie") ||
                    transactions.Any(t => t.action != "claim" && GoalId(t.targetId, t.action) == goal.goalId &&
                        goal.day >= Definition(t.targetId).earliestDay && SharedSystem(Definition(t.targetId)) == goal.systemId), "Cel bez transakcji lub przed terminem.");
            foreach (var t in transactions.Where(t => t.action != "claim"))
                Require(goals.introductions.Any(g => g.goalId == GoalId(t.targetId, t.action)), "Transakcja poza wspólnym prowadzeniem.");
            Require(!state.completedEventIds.Contains("oczyszczanie") || goals.introductions.Any(g => g.goalId == "w2:event:oczyszczanie"), "Oczyszczanie bez wprowadzenia.");
        }

        bool HasReceipt(string id, string action) => state.receipts.Any(t => t.targetId == id && t.action == action);
        static bool Same(Resources a, Resources b) => a.coins == b.coins && a.xp == b.xp &&
            a.materials.Length == b.materials.Length && a.materials.All(m => b.materials.Any(n => n.id == m.id && n.amount == m.amount));
    }
}
