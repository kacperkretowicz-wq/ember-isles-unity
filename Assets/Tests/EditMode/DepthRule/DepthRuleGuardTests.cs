using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Ember.Quality.DepthRule.Tests
{
    public class DepthRuleGuardTests
    {
        [Test]
        public void ProjectHasNoNewManualDepthAssignments()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var baselinePath = Path.Combine(
                root,
                "Assets",
                "Editor",
                "Quality",
                "DepthRule",
                "depth-baseline.json");
            var current = DepthAudit.ScanProject(root);
            var baseline = DepthBaseline.Load(baselinePath);
            var comparison = DepthBaseline.Compare(current, baseline);

            Assert.That(comparison.NewCount, Is.Zero, GuardMessage(comparison));
        }

        static string GuardMessage(DepthBaselineComparison comparison)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Wykryto nowe ręczne ustawienie głębi spoza baseline.");
            foreach (var finding in comparison.NewCodeFindings.Take(20))
                builder.Append("- ").Append(finding.path).Append(':').Append(finding.line)
                    .Append(": ").AppendLine(finding.normalizedExpression);
            foreach (var finding in comparison.NewYamlFindings.Take(20))
                builder.Append("- ").Append(finding.path).Append(", fileID ")
                    .Append(finding.fileId).Append(": ").Append(finding.property)
                    .Append(" = ").AppendLine(finding.value);
            builder.AppendLine(
                "Kod powinien wywoływać Ember.Quality.DepthRule.DepthRule.Order(yStóp, pasmo, footOffset).");
            builder.AppendLine(
                "Nie ustawiaj ręcznie sortingOrder ani warstwy sortowania w scenie lub prefabie.");
            builder.AppendLine(
                "Jeśli dług jest świadomie zaakceptowany, uruchom CLI audytu, przejrzyj raport.md,");
            builder.AppendLine(
                "a dopiero potem skopiuj depth-audit.json do Assets/Editor/Quality/DepthRule/depth-baseline.json.");
            return builder.ToString();
        }
    }
}
