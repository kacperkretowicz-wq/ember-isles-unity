using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ember.Quality.DepthRule
{
    public static class DepthRuleCli
    {
        public static void Run()
        {
            var exitCode = 2;
            try
            {
                var arguments = CommandLineArguments.Parse(Environment.GetCommandLineArgs());
                var root = arguments.Value("-drRoot") ?? DefaultProjectRoot();
                var output = arguments.Required("-drOut");
                var baseline = arguments.Value("-drBaseline") ?? DefaultBaseline(root);
                var run = DepthAudit.Run(root, output, baseline);
                exitCode = run.Comparison.NewCount == 0 ? 0 : 1;
                Debug.Log(
                    "DEPTH_AUDIT " + (exitCode == 0 ? "PASS" : "NOWE_NARUSZENIA") +
                    "; kod=" + run.Report.summary.codeCount +
                    "; yaml=" + run.Report.summary.yamlCount +
                    "; nowe=" + run.Comparison.NewCount +
                    "; raport=" + Path.GetFullPath(output));
            }
            catch (Exception exception)
            {
                Debug.LogError("DEPTH_AUDIT BŁĄD_WEJŚCIA: " + exception.Message);
                Debug.LogException(exception);
                exitCode = 2;
            }
            EditorApplication.Exit(exitCode);
        }

        internal static string DefaultProjectRoot()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }

        internal static string DefaultBaseline(string projectRoot)
        {
            return Path.Combine(
                Path.GetFullPath(projectRoot),
                "Assets",
                "Editor",
                "Quality",
                "DepthRule",
                "depth-baseline.json");
        }

        sealed class CommandLineArguments
        {
            readonly Dictionary<string, string> values =
                new Dictionary<string, string>(StringComparer.Ordinal);

            public static CommandLineArguments Parse(string[] arguments)
            {
                var parsed = new CommandLineArguments();
                var known = new HashSet<string>(StringComparer.Ordinal)
                {
                    "-drOut", "-drRoot", "-drBaseline"
                };
                for (var index = 0; index < arguments.Length; index++)
                {
                    if (!known.Contains(arguments[index])) continue;
                    if (index + 1 >= arguments.Length ||
                        arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new DepthAuditInputException(
                            "Brak wartości argumentu " + arguments[index]);
                    parsed.values[arguments[index]] = arguments[++index];
                }
                return parsed;
            }

            public string Value(string name)
            {
                string value;
                return values.TryGetValue(name, out value) ? value : null;
            }

            public string Required(string name)
            {
                var value = Value(name);
                if (string.IsNullOrWhiteSpace(value))
                    throw new DepthAuditInputException("Wymagany argument " + name);
                return value;
            }
        }
    }

    public static class DepthRuleMenu
    {
        const string MenuPath = "Tools/Ember/Quality/Depth Audit";

        [MenuItem(MenuPath)]
        public static void Run()
        {
            try
            {
                var root = DepthRuleCli.DefaultProjectRoot();
                var output = Path.Combine(root, "Library", "DepthRule");
                var run = DepthAudit.Run(
                    root,
                    output,
                    DepthRuleCli.DefaultBaseline(root));
                EditorUtility.RevealInFinder(Path.Combine(output, "raport.md"));
                EditorUtility.DisplayDialog(
                    "Depth Audit",
                    "Kod: " + run.Report.summary.codeCount +
                    "\nSceny i prefaby: " + run.Report.summary.yamlCount +
                    "\nNowe poza baseline: " + run.Comparison.NewCount +
                    "\n" + output,
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Depth Audit", exception.Message, "OK");
            }
        }
    }
}
