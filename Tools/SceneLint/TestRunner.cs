// Uruchamia testy [Test] walidatora bez Unity (NUnit z instalacji Unity, refleksja).
using System; using System.Linq; using System.Reflection;
static class Runner { static int Main(string[] a){ int pass=0,fail=0;
  foreach(var t in Assembly.GetExecutingAssembly().GetTypes().Where(t=>t.Name.EndsWith("Tests")))
  foreach(var m in t.GetMethods().Where(m=>m.GetCustomAttributes().Any(x=>x.GetType().Name=="TestAttribute"))){
    try{ m.Invoke(Activator.CreateInstance(t),null); pass++; Console.WriteLine("PASS "+t.Name+"."+m.Name);}
    catch(TargetInvocationException e){ fail++; Console.WriteLine("FAIL "+t.Name+"."+m.Name+": "+e.InnerException.Message.Split('\n')[0]); } }
  Console.WriteLine($"{pass} passed, {fail} failed"); return fail; } }
