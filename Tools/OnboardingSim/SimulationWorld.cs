using System;
using System.Collections.Generic;
using System.Linq;
using Ember.Onboarding;

namespace Ember.OnboardingSim
{
    // Deliberately small input model for the tutorial, NOT a replacement for GardenStall.
    // One action per 30 seconds; fixed one-item yield; actual sale/expansion prices are parameters.
    internal sealed class SimulationWorld
    {
        internal sealed class Crop
        {
            internal bool gift, watered;
            internal long readyAt;
        }

        readonly OnboardingConfig config;
        readonly List<Crop> beds = new List<Crop>();
        readonly HashSet<string> rewardReceipts = new HashSet<string>(StringComparer.Ordinal);
        internal readonly OnboardingFacts facts = new OnboardingFacts();
        internal int coins, ordinarySeeds, giftSeeds, water, giftStock, ordinaryStock;
        internal int totalRevenue, expansionSpending, seedSpending, wellDraws;
        internal bool expansionDeferred;
        internal long nextOrdinarySaleAt;
        internal Action<string> report = delegate { };

        internal SimulationWorld(OnboardingConfig config)
        {
            this.config = config;
            for (int i = 0; i < config.initialBeds; i++) beds.Add(null);
            facts.beds = beds.Count;
        }

        internal void ApplyRewards(OnboardingMachine machine)
        {
            foreach (var reward in machine.ExportState().pendingRewards)
            {
                if (rewardReceipts.Add(reward.operationId))
                {
                    coins += reward.coins; giftSeeds += reward.giftSeeds;
                    ordinarySeeds += reward.ordinarySeeds; water += reward.water;
                }
                machine.AcknowledgeReward(reward.operationId);
            }
        }

        internal bool Act(OnboardingStep step, long now, OnboardingMachine machine)
        {
            switch (step.metric)
            {
                case "welcome_read": facts.welcomeRead = true; return true;
                case "gift_planted": return Plant(now, true);
                case "first_planted": return giftSeeds > 0 ? Plant(now, true) : Plant(now, false);
                case "gift_watered": return Water(true);
                case "first_watered_or_harvested": return Water(true) || Water(false);
                case "gift_harvested": return Harvest(now, true);
                case "first_harvested": return Harvest(now, true) || Harvest(now, false);
                case "gift_sold": return Sell(now, true);
                case "first_sold": return Sell(now, true) || Sell(now, false);
                case "ordinary_planted": return Plant(now, false);
                case "expansion_inspected": facts.expansionInspected = true; return true;
                case "ordinary_harvested": return Harvest(now, false);
                case "ordinary_sold": return Sell(now, false);
                case "ordinary_watered": return Water(false);
                case "day_one_read": facts.dayOneRead = true; return true;
                case "day_two_read": facts.dayTwoRead = true; return true;
                case "finish_read": facts.finishRead = true; return true;
                case "beds":
                    if (coins < config.coins.modelFirstPairCost)
                    {
                        expansionDeferred = machine.DeferOptionalStep();
                        report("rozbudowa_odlozona: brak monet; darmowa pętla pozostaje dostępna");
                        return expansionDeferred;
                    }
                    coins -= config.coins.modelFirstPairCost;
                    expansionSpending += config.coins.modelFirstPairCost;
                    beds.Add(null); beds.Add(null); facts.beds = beds.Count;
                    report("zakupiono_i_udostepniono_parę_grządek");
                    return true;
                default: throw new ArgumentException("Nieobsługiwany cel modelu: " + step.metric);
            }
        }

        internal bool Routine(long now)
        {
            if (facts.giftSold == 0) return false;
            // A single active action, never a background/offline harvest or sale.
            return Harvest(now, false) || Sell(now, false) || Water(false) || Plant(now, false);
        }

        // Other offline scenarios can use their real purchase rules instead of the legacy model price.
        internal void ApplyExternalExpansion(int count)
        {
            if (count < beds.Count) throw new ArgumentOutOfRangeException(nameof(count));
            while (beds.Count < count) beds.Add(null);
            facts.beds = beds.Count;
        }

        internal bool HasFreeProgressPath(long now)
        {
            return beds.Any(c => c != null) || ordinaryStock > 0 || giftStock > 0 ||
                ordinarySeeds > 0 || config.coins.modelDaisySeedCost == 0 || coins >= config.coins.modelDaisySeedCost ||
                giftSeeds > 0;
        }

        bool Plant(long now, bool gift)
        {
            int empty = beds.FindIndex(c => c == null);
            if (empty < 0) return false;
            if (gift)
            {
                if (giftSeeds < 1 || facts.giftPlanted > 0) return false;
                giftSeeds--; facts.giftPlanted++;
            }
            else
            {
                if (ordinarySeeds < 1)
                {
                    if (coins < config.coins.modelDaisySeedCost) return false;
                    coins -= config.coins.modelDaisySeedCost;
                    seedSpending += config.coins.modelDaisySeedCost;
                }
                else ordinarySeeds--;
                facts.ordinaryPlanted++;
            }
            beds[empty] = new Crop { gift = gift, readyAt = now + (gift ? config.giftGrowSeconds : config.ordinaryGrowSeconds) };
            return true;
        }

        bool Water(bool gift)
        {
            var crop = beds.FirstOrDefault(c => c != null && c.gift == gift && !c.watered);
            if (crop == null) return false;
            if (water < 1)
            {
                // A separate free action. The model assumes the well is ready; no growth bonus.
                water += config.initialBeds; wellDraws++; return true;
            }
            water--; crop.watered = true;
            if (gift) facts.giftWatered++; else facts.ordinaryWatered++;
            return true;
        }

        bool Harvest(long now, bool gift)
        {
            int index = beds.FindIndex(c => c != null && c.gift == gift && c.watered && now >= c.readyAt);
            if (index < 0) return false;
            beds[index] = null;
            if (gift) { giftStock++; facts.giftHarvested++; }
            else { ordinaryStock++; facts.ordinaryHarvested++; }
            return true;
        }

        bool Sell(long now, bool gift)
        {
            if (gift ? giftStock < 1 : ordinaryStock < 1 || now < nextOrdinarySaleAt) return false;
            if (gift) { giftStock--; facts.giftSold++; }
            else { ordinaryStock--; facts.ordinarySold++; nextOrdinarySaleAt = now + config.modelSaleIntervalSeconds; }
            coins += config.coins.modelDaisyUnitQuote;
            totalRevenue += config.coins.modelDaisyUnitQuote;
            return true;
        }
    }
}
