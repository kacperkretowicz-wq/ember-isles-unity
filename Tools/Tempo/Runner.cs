using System; using System.Linq; using System.Reflection;
static class Runner
{
    static int Main(string[] args)
    {
        string filter = args.Length > 0 ? args[0] : "";
        int pass = 0, fail = 0, skip = 0;
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.Namespace == "Ogrodek.Tests.Core" && t.Name.EndsWith("Tests")).OrderBy(t => t.Name))
        {
            var setup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "SetUpAttribute"));
            var teardown = type.GetMethods().FirstOrDefault(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TearDownAttribute"));
            foreach (var method in type.GetMethods())
            {
                var attrs = method.GetCustomAttributes().ToArray();
                bool test = attrs.Any(a => a.GetType().Name == "TestAttribute");
                var cases = attrs.Where(a => a.GetType().Name == "TestCaseAttribute").ToArray();
                if (!test && cases.Length == 0) continue;
                string name = type.Name + "." + method.Name;
                if (filter.Length > 0 && !name.Contains(filter)) continue;
                if (attrs.Any(a => a.GetType().Name == "IgnoreAttribute")) { skip++; Console.WriteLine("SKIP " + name); continue; }
                if (attrs.Any(a => a.GetType().Name == "UnityOnlyAttribute")) { skip++; continue; }
                var argSets = cases.Length == 0 ? new object[][] { null } : cases.Select(c => (object[])c.GetType().GetProperty("Arguments").GetValue(c)).ToArray();
                foreach (var argSet in argSets)
                {
                    string label = name + (argSet == null ? "" : "(" + string.Join(",", argSet) + ")");
                    var instance = Activator.CreateInstance(type);
                    try
                    {
                        setup?.Invoke(instance, null);
                        method.Invoke(instance, argSet);
                        teardown?.Invoke(instance, null);
                        pass++; Console.WriteLine("PASS " + label);
                    }
                    catch (TargetInvocationException e)
                    {
                        var inner = e.InnerException;
                        if (inner != null && inner.GetType().Name == "IgnoreException") { skip++; Console.WriteLine("SKIP " + label + ": " + inner.Message); continue; }
                        if (inner != null && inner.GetType().Name == "InconclusiveException") { skip++; Console.WriteLine("INCONCLUSIVE " + label + ": " + inner.Message); continue; }
                        fail++; Console.WriteLine("FAIL " + label + ": " + inner?.GetType().Name + ": " + inner?.Message + "\n" + inner?.StackTrace?.Split('\n').Take(4).Aggregate("", (a, b) => a + b + "\n"));
                    }
                }
            }
        }
        Console.WriteLine($"{pass} passed, {fail} failed, {skip} skipped");
        return pass + fail == 0 ? 2 : fail;
    }
}
