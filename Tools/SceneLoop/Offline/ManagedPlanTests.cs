using System;using System.Linq;using System.Reflection;using NUnit.Framework;
class PlanTests {
 static int Main(){int pass=0,fail=0;foreach(var t in new[]{typeof(PlanLogicValidatorTests),typeof(W1GroundingTests)}) {var obj=Activator.CreateInstance(t);
 foreach(var m in t.GetMethods().Where(m=>!m.Name.StartsWith("LayoutValidator"))){
  var cases=m.GetCustomAttributes(typeof(TestCaseAttribute),true).Cast<TestCaseAttribute>().ToArray();
  var args=cases.Length>0?cases.Select(c=>c.Arguments):m.IsDefined(typeof(TestAttribute),true)?new[]{new object[0]}:new object[0][];
  foreach(var a in args){try{m.Invoke(obj,a);pass++;Console.WriteLine("PASS "+m.Name+" "+string.Join(",",a));}catch(TargetInvocationException e){fail++;Console.WriteLine("FAIL "+m.Name+" "+e.InnerException);}}
 }
 } Console.WriteLine(pass+" PASS / "+fail+" FAIL (managed plan tests, NOT Unity EditMode)");return fail;
 }}
