using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Ember.W2UnlocksSim
{
    internal static class Program
    {
        static int Main(string[] args)
        {
            try
            {
                string output = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.GetFullPath("Tools/W2UnlocksSim/Results");
                Directory.CreateDirectory(output);
                if (args.Length > 0 && args[0] == "--simulate") return SevenDaySimulation.Run(output);
                if (args.Length == 0 || args[0] != "--test") return 2;
                var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
                runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
                var result = runner.Run(TestListener.NULL, TestFilter.Empty);
                File.WriteAllText(Path.Combine(output, "nunit-results.xml"), result.ToXml(true).OuterXml);
                Print(result);
                Console.WriteLine("NUnit: " + result.PassCount + " PASS, " + result.FailCount + " FAIL, " + result.SkipCount + " SKIP, " + result.InconclusiveCount + " INCONCLUSIVE");
                return result.PassCount > 0 && result.FailCount == 0 && result.SkipCount == 0 && result.InconclusiveCount == 0 ? 0 : 1;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }
        static void Print(ITestResult result)
        {
            if (result.HasChildren) { foreach (var child in result.Children) Print(child); return; }
            Console.WriteLine(result.ResultState.Status + " " + result.FullName);
            if (result.ResultState.Status != TestStatus.Passed) Console.Error.WriteLine(result.Message + "\n" + result.StackTrace);
        }
    }
}
