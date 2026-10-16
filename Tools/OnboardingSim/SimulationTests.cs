using System;
using System.Linq;
using NUnit.Framework;
using Ember.Onboarding;

namespace Ember.OnboardingSim
{
    // Offline-only tests of the input model; shared EditMode tests live under Assets/Tests.
    [TestFixture]
    public sealed class SimulationTests
    {
        [TestCase(15, false)] [TestCase(45, false)] [TestCase(90, false)]
        [TestCase(15, true)] [TestCase(45, true)] [TestCase(90, true)]
        public void ThreeDaysFinishWithNoSoftlockAndNoConcurrentNewInformation(int minutes, bool zeroResources)
        {
            var result = ThreeDaySimulation.Simulate(minutes, zeroResources);
            Assert.That(ThreeDaySimulation.Passed(result), Is.True);
            Assert.That(result.activeSeconds, Is.EqualTo(minutes * 60 * 3));
            Assert.That(result.events.Any(e => e.Contains("zapowiedź zablokowanego")), Is.True);
            int preview = result.events.FindIndex(e => e.Contains("zapowiedź zablokowanego"));
            int unlocked = result.events.FindIndex(e => e.Contains("dostępna funkcja"));
            Assert.That(unlocked, Is.GreaterThan(preview));
        }

        [Test]
        public void GiftCanBeHarvestedOnlyAfterItsTimerAndCannotBePlantedTwice()
        {
            var program = SimulationData.ReadProgram(); var config = SimulationData.ReadConfig();
            var machine = OnboardingMachine.Create(program, config, 1000);
            var world = new SimulationWorld(config); world.ApplyRewards(machine);
            Assert.That(world.Act(program.steps[1], 1000, machine), Is.True);
            Assert.That(world.Act(program.steps[2], 1000, machine), Is.True);
            Assert.That(world.Act(program.steps[3], 1024, machine), Is.False);
            Assert.That(world.Act(program.steps[3], 1025, machine), Is.True);
            Assert.That(world.Act(new OnboardingStep { metric = "gift_planted" }, 1025, machine), Is.False);
            Assert.That(world.facts.giftHarvested, Is.EqualTo(1));
        }

        [Test]
        public void OrdinaryCropKeepsItsFifteenMinuteTimerAndDoesNotSellOffline()
        {
            var program = SimulationData.ReadProgram(); var config = SimulationData.ReadConfig();
            var machine = OnboardingMachine.Create(program, config, 1000);
            var world = new SimulationWorld(config); world.ApplyRewards(machine);
            Assert.That(world.Act(program.steps[5], 1000, machine), Is.True);
            Assert.That(world.Act(program.steps[11], 1000, machine), Is.True);
            Assert.That(world.Act(program.steps[7], 1899, machine), Is.False);
            machine.ObserveTime(1000 + 86400, 0);
            Assert.That(world.facts.ordinaryHarvested, Is.Zero);
            Assert.That(world.ordinaryStock, Is.Zero);
            Assert.That(world.coins, Is.EqualTo(config.coins.startingCoins));
            Assert.That(world.Act(program.steps[7], 1000 + 86400, machine), Is.True);
            Assert.That(world.ordinaryStock, Is.EqualTo(1));
            Assert.That(world.coins, Is.EqualTo(config.coins.startingCoins));
        }
    }
}
