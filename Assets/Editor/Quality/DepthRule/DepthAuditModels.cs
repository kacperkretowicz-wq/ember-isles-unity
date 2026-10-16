using System;

namespace Ember.Quality.DepthRule
{
    public enum DepthCodeClassification
    {
        ZGodne,
        FormulaY,
        Stala,
        Wzgledne,
        Inne
    }

    [Serializable]
    public sealed class DepthCodeFinding
    {
        public string path;
        public int line;
        public string property;
        public string assignmentOperator;
        public string expression;
        public string normalizedExpression;
        public string classification;
        public string key;
    }

    [Serializable]
    public sealed class DepthYamlFinding
    {
        public string path;
        public string fileId;
        public string componentType;
        public string gameObjectFileId;
        public string gameObjectName;
        public string property;
        public string value;
        public string key;
    }

    [Serializable]
    public sealed class DepthAuditSummary
    {
        public int codeCount;
        public int yamlCount;
        public int newViolationCount;
    }

    [Serializable]
    public sealed class DepthAuditReport
    {
        public int schema = 1;
        public string generatedUtc;
        public string projectRoot;
        public string baselinePath;
        public DepthAuditSummary summary = new DepthAuditSummary();
        public DepthCodeFinding[] codeFindings = Array.Empty<DepthCodeFinding>();
        public DepthYamlFinding[] yamlFindings = Array.Empty<DepthYamlFinding>();
    }

    public sealed class DepthBaselineComparison
    {
        public readonly DepthCodeFinding[] NewCodeFindings;
        public readonly DepthYamlFinding[] NewYamlFindings;

        public DepthBaselineComparison(
            DepthCodeFinding[] newCodeFindings,
            DepthYamlFinding[] newYamlFindings)
        {
            NewCodeFindings = newCodeFindings ?? Array.Empty<DepthCodeFinding>();
            NewYamlFindings = newYamlFindings ?? Array.Empty<DepthYamlFinding>();
        }

        public int NewCount => NewCodeFindings.Length + NewYamlFindings.Length;
    }

    public sealed class DepthAuditRun
    {
        public readonly DepthAuditReport Report;
        public readonly DepthBaselineComparison Comparison;

        public DepthAuditRun(DepthAuditReport report, DepthBaselineComparison comparison)
        {
            Report = report;
            Comparison = comparison;
        }
    }

    public sealed class DepthAuditInputException : Exception
    {
        public DepthAuditInputException(string message) : base(message)
        {
        }

        public DepthAuditInputException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
