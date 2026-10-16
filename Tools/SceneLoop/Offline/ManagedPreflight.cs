using System;using System.IO;using System.Linq;using System.Collections.Generic;using Newtonsoft.Json;using UnityEngine;using Ember.SceneBuild;
class Preflight {
 static int Main(string[] args){
 var reg=AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath));var plan=ScenePlan.Parse(File.ReadAllText(W1StartComposition.PlanPath));
 var grid=new Ember.SceneBuild.Grid{Width=reg.TileWidth,Height=reg.TileHeight};var all=new List<BuiltObject>();
 foreach(var o in plan.Objects.Where(o=>o.Draw)){
  var resolved=reg.Resolve(o,AssetGate.GeometryW1);var e=resolved.Entry;if(e==null||!e.IsSprite)continue;
  var anchor=PlanSceneBuilder.W(grid,e.Anchor=="stopy"?o.Feet:o.BaseCenter);
  all.Add(new BuiltObject{Id=o.Id,Type=o.Type,RegistryId=e.Id,Anchor=anchor,Visual=PlanSceneBuilder.AlphaBounds(reg,e,anchor)});
 }
 foreach(var o in plan.Objects.Where(o=>PlanSceneRules.ShowsClosedSpot(plan,o))) { var a=PlanSceneBuilder.W(grid,o.X,o.Y+o.H);var b=PlanSceneBuilder.W(grid,o.X+o.W,o.Y);var top=PlanSceneBuilder.W(grid,o.X,o.Y);var bottom=PlanSceneBuilder.W(grid,o.X+o.W,o.Y+o.H); all.Add(new BuiltObject {Id=o.Id,Type=o.Type,Anchor=PlanSceneBuilder.W(grid,o.BaseCenter),Visual=new Bounds(new Vector3((a.x+b.x)/2,(top.y+bottom.y)/2,0),new Vector3(b.x-a.x,top.y-bottom.y,0))});}
 var required=all.Where(o=>o.Id=="R8-targ-klodka"||new[]{"budynek","grzadka","mebel","npc"}.Contains(o.Type)).ToList();var frame=W1StartComposition.Frame(required,.18f);
 float half=frame.size*1080/2340;int fail=0;
 foreach(var o in required){bool pass=o.Visual.min.x>=frame.center.x-half&&o.Visual.max.x<=frame.center.x+half&&o.Visual.min.y>=frame.center.y-frame.size+2*frame.size*W1LoopRunner.SafeBottom&&o.Visual.max.y<=frame.center.y+frame.size-2*frame.size*W1LoopRunner.SafeTop;
  Console.WriteLine((pass?"PASS ":"FAIL ")+o.Id+" in phone safe band");if(!pass)fail++;
 }
 var house=all.Single(o=>o.Id=="G01");float scale=house.Visual.size.x*2340/(2*frame.size)/778;
 Console.WriteLine("House mockup scale "+scale);if(scale<.98||scale>1.02)fail++;
 var report=PlanLogicValidator.Validate(File.ReadAllText(W1StartComposition.PlanPath),reg);Console.WriteLine(report.ToText());File.WriteAllText(Path.Combine(args[0],"PlanLogicValidator.json"),report.ToJson());if(!report.Pass)fail++;
 var payload=new{source="Managed C# only; NOT Unity Camera.Render or EditMode",center=new[]{frame.center.x,frame.center.y},size=frame.size,scale,fail,objects=all.Select(o=>new{o.Id,o.Type,o.RegistryId,anchor=new[]{o.Anchor.x,o.Anchor.y},bounds=new[]{o.Visual.min.x,o.Visual.min.y,o.Visual.max.x,o.Visual.max.y}})};
 File.WriteAllText(Path.Combine(args[0],"preflight.json"),JsonConvert.SerializeObject(payload,Formatting.Indented));return fail;
 }}
