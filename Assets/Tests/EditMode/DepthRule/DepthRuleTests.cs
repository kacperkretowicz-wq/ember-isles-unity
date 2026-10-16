using NUnit.Framework;
using UnityEngine;
using DepthCalculator = Ember.Quality.DepthRule.DepthRule;

namespace Ember.Quality.DepthRule.Tests
{
    public class DepthRuleTests
    {
        [TestCase(-3f, 0f)]
        [TestCase(-1.25f, 0.18f)]
        [TestCase(0f, 0f)]
        [TestCase(2.75f, -0.12f)]
        public void ActorMatchesCozyWorldDepthFormula(float y, float footOffset)
        {
            var expected = 5000 -
                           Mathf.RoundToInt(
                               (y + footOffset) /
                               Mathf.Sin(.72f) *
                               100f);

            Assert.That(
                DepthCalculator.Order(y, DepthBand.Actor, footOffset),
                Is.EqualTo(expected));
        }

        [Test]
        public void BandsHaveFixedOrderAtSameY()
        {
            const float y = 1.25f;
            var ground = DepthCalculator.Order(y, DepthBand.Ground);
            var shadow = DepthCalculator.Order(y, DepthBand.Shadow);
            var back = DepthCalculator.Order(y, DepthBand.Back);
            var actor = DepthCalculator.Order(y, DepthBand.Actor);
            var front = DepthCalculator.Order(y, DepthBand.Front);
            var fx = DepthCalculator.Order(y, DepthBand.Fx);
            var ui = DepthCalculator.Order(y, DepthBand.Ui);

            Assert.That(ground, Is.LessThan(shadow));
            Assert.That(shadow, Is.LessThan(back));
            Assert.That(back, Is.LessThan(actor));
            Assert.That(actor, Is.LessThan(front));
            Assert.That(front, Is.LessThan(fx));
            Assert.That(fx, Is.LessThan(ui));
        }

        [Test]
        public void OrderIsMonotonicWhenYIncreases()
        {
            var previous = DepthCalculator.Order(-5f, DepthBand.Actor);
            for (var step = 1; step <= 1000; step++)
            {
                var current = DepthCalculator.Order(-5f + step * .01f, DepthBand.Actor);
                Assert.That(current, Is.LessThanOrEqualTo(previous), "krok " + step);
                previous = current;
            }
        }

        [Test]
        public void AdjacentDeclaredYStepsDoNotOverlapBands()
        {
            for (var step = -100; step <= 100; step++)
            {
                var nearY = step * DepthCalculator.DeclaredYResolution;
                var farY = nearY + DepthCalculator.DeclaredYResolution;
                var lowestNear = DepthCalculator.Order(nearY, DepthBand.Ground);
                var highestFar = DepthCalculator.Order(farY, DepthBand.Ui);

                Assert.That(
                    highestFar,
                    Is.LessThan(lowestNear),
                    "y " + nearY + " i " + farY);
            }
        }
    }
}
