using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Ember.Onboarding;

namespace Ember.OnboardingSim
{
    internal static class Program
    {
        static int Main(string[] args)
        {
            try
            {
                string output = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.GetFullPath("Tools/OnboardingSim/Results");
                Directory.CreateDirectory(output);
                if (args.Length > 0 && args[0] == "--test") return Test(output);
                if (args.Length > 0 && args[0] == "--simulate") return ThreeDaySimulation.Run(output);
                Console.Error.WriteLine("Użycie: --test [katalog] albo --simulate [katalog]");
                return 2;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }

        static int Test(string output)
        {
            // NUnit's own execution pipeline handles TestCase, SetUp, TearDown and assertions.
            var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
            var result = runner.Run(TestListener.NULL, TestFilter.Empty);
            File.WriteAllText(Path.Combine(output, "nunit-results.xml"), result.ToXml(true).OuterXml);
            PrintLeaves(result);
            Console.WriteLine("NUnit: " + result.PassCount + " PASS, " + result.FailCount + " FAIL, " +
                result.SkipCount + " SKIP, " + result.InconclusiveCount + " INCONCLUSIVE");
            return result.PassCount > 0 && result.FailCount == 0 && result.SkipCount == 0 && result.InconclusiveCount == 0 ? 0 : 1;
        }

        static void PrintLeaves(ITestResult result)
        {
            if (result.HasChildren) { foreach (var child in result.Children) PrintLeaves(child); return; }
            Console.WriteLine(result.ResultState.Status + " " + result.FullName);
            if (result.ResultState.Status != TestStatus.Passed) Console.Error.WriteLine(result.Message + "\n" + result.StackTrace);
        }
    }

    internal static class SimulationData
    {
        internal static string DirectoryPath => Path.Combine(AppContext.BaseDirectory, "Data");
        internal static OnboardingProgram ReadProgram() => OnboardingJson.Read<OnboardingProgram>(
            File.ReadAllText(Path.Combine(DirectoryPath, "samouczek-3-dni.json")));
        internal static OnboardingConfig ReadConfig() => OnboardingJson.Read<OnboardingConfig>(
            File.ReadAllText(Path.Combine(DirectoryPath, "samouczek-konfiguracja.json")));
    }
}
