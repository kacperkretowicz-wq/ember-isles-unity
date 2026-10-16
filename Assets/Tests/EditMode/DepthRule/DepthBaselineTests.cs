using NUnit.Framework;

namespace Ember.Quality.DepthRule.Tests
{
    public class DepthBaselineTests
    {
        [Test]
        public void SameStateHasNoNewFindings()
        {
            var baseline = Report(CodeFinding(12));
            var current = Report(CodeFinding(12));

            var comparison = DepthBaseline.Compare(current, baseline);

            Assert.That(comparison.NewCount, Is.Zero);
        }

        [Test]
        public void AddedFindingIsNew()
        {
            var baseline = Report(CodeFinding(12));
            var current = Report(
                CodeFinding(12),
                new DepthCodeFinding
                {
                    path = "Assets/Scripts/New.cs",
                    line = 3,
                    normalizedExpression = "sortingOrder=17",
                    key = "code|Assets/Scripts/New.cs|sortingOrder=17"
                });

            var comparison = DepthBaseline.Compare(current, baseline);

            Assert.That(comparison.NewCount, Is.EqualTo(1));
            Assert.That(comparison.NewCodeFindings[0].path, Is.EqualTo("Assets/Scripts/New.cs"));
        }

        [Test]
        public void MovedLineIsNotNew()
        {
            var baseline = Report(CodeFinding(12));
            var current = Report(CodeFinding(80));

            var comparison = DepthBaseline.Compare(current, baseline);

            Assert.That(comparison.NewCount, Is.Zero);
        }

        [Test]
        public void InvalidBaselineHasReadablePolishError()
        {
            var error = Assert.Throws<DepthAuditInputException>(
                () => DepthBaseline.Parse("{\"schema\":1}", "zepsuty.json"));

            Assert.That(
                error.Message,
                Does.Contain("Nieprawidłowy baseline")
                    .And.Contain("zepsuty.json")
                    .And.Contain("wymaganych pól"));
        }

        static DepthAuditReport Report(params DepthCodeFinding[] findings)
        {
            return new DepthAuditReport
            {
                codeFindings = findings,
                yamlFindings = new DepthYamlFinding[0]
            };
        }

        static DepthCodeFinding CodeFinding(int line)
        {
            return new DepthCodeFinding
            {
                path = "Assets/Scripts/Existing.cs",
                line = line,
                normalizedExpression = "sortingOrder=12",
                key = "code|Assets/Scripts/Existing.cs|sortingOrder=12"
            };
        }
    }
}
