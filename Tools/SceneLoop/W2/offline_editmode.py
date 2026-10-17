#!/usr/bin/env python3
"""Execute extracted data/alpha NUnit bodies; this never builds a Unity scene.

JsonUtility and scene lookups use explicit adapters. Projection and alpha bounds
are the real managed production methods. Engine tests stay with the coordinator.
"""
import argparse
import os
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[3]
UNITY=Path('/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data')
NAMES=['AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed',
    'R14RejectsIdenticalNearestMeadowSources',
    'R15RejectsConfettiScale','R15RejectsEmptyInterior','R15RejectsUnlockedSecondStall',
    'R16LandscapeGeometryPasses','R16RejectsPavingAgainstParcelTen','R16RejectsSolitaryMeadowPawns',
    'R16RejectsBareShoreline','R16RejectsActiveApiaryAndWrongDistanceLevel']


def method(source,name):
    start=source.index('    [Test] public void '+name+'()');brace=source.index('{',start)
    depth=1;end=brace+1
    while depth:
        if source[end]=='{':depth+=1
        elif source[end]=='}':depth-=1
        end+=1
    return source[start:end]


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);parser.add_argument('--bin',required=True,type=Path)
    args=parser.parse_args();out=args.out.resolve();out.mkdir(parents=True,exist_ok=True);binary=args.bin.resolve()
    fixture=r'''
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Ember.SceneBuild;
using Ember.W2Farm;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
abstract class OfflineFixture
{
    public sealed class ObjectSnapshot {
        public string id=null,asset=null,gaj_w2=null,rola_slotu=null,strefa=null;
        public bool chroniony=false,w2_dosadzenie=false;
        public double x=0,y=0,w=0,h=0;
    }
    public sealed class Item { public string id,sourceAsset,removalKind,registryId; public Vector2 anchor;public bool locked; }
    public sealed class Build {public Item[] Items;public AssetRegistry Registry;}
    protected static class W2LayoutValidator {
        public static Bounds Visible(Item item,AssetRegistry registry)=>PlanSceneBuilder.AlphaBounds(registry,registry.Get(item.registryId),item.anchor);
    }
    public Build built;public ObjectSnapshot[] original,current;
    public OfflineFixture(){Reset();}
    static ObjectSnapshot[] Load(string path)=>JObject.Parse(File.ReadAllText(path).Replace("/workspace/wt-w4-assets/",""))["layout_ogrodu"]["obiekty"].ToObject<ObjectSnapshot[]>();
    protected ObjectSnapshot[] Objects(string path)=>path.Contains("PLAN-r8")?original:current;
    public void Reset() {
        original=Load("Tools/SceneLoop/W2/Source/r8/PLAN-r8.json");current=Load(W2FarmGenerator.Data+"w2.plan.json");
        var registry=AssetRegistry.Parse(File.ReadAllText(W2FarmGenerator.Data+"w2.registry.json"));
        var plan=ScenePlan.Parse(File.ReadAllText(W2FarmGenerator.Data+"w2.plan.json"));
        built=new Build {Registry=registry,Items=plan.Objects.Where(o=>o.Draw||o.Type=="roslina"||o.Type=="odblokowanie").Select(o=> {
            var e=registry.Get(o.Registry);var anchor=e?.Anchor=="stopy"?o.Feet:o.BaseCenter;
            return new Item {id=o.Id,sourceAsset=o.Asset,registryId=o.Registry,removalKind=(string)o.Raw["rodzaj_przeszkody"],
                anchor=W2FarmGenerator.Project(anchor.X,anchor.Y),locked=(bool?)o.Raw["zablokowany"]==true||o.State=="zamkniete"};
        }).ToArray()};
    }
}
'''
    tests=(ROOT/'Assets/Tests/EditMode/W2Farm/W2FarmGeneratorTests.cs').read_text()
    fixture+='sealed class Current: OfflineFixture {\n'+'\n'.join(method(tests,n) for n in NAMES)+'\n}\n'
    fixture+=r'''
static class Run {
    static readonly List<object> Cases=new List<object>();static int failed;
    static void Case(string name,Action action,string expected=null) {
        string message=null;bool ok;
        try {action();ok=expected==null;}
        catch(AssertionException ex){message=ex.Message;ok=expected!=null&&message.Contains(expected);}
        catch(Exception ex){message=ex.ToString();ok=false;}
        if(!ok)failed++;Cases.Add(new{name,pass=ok,message});Console.WriteLine((ok?"PASS ":"FAIL ")+name+(message==null?"":"\n"+message));
    }
    static int Main(string[] args) {
        var now=new Current();
'''
    for name in NAMES:fixture+=f'        now.Reset();Case("{name}",now.{name});\n'
    fixture+=r'''
        now.Reset();now.current.First(o=>o.w2_dosadzenie&&o.id.StartsWith("R16-")).id="R99-nieznane";
        Case("unknown addition rejected",now.AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed,"R99-nieznane nieznane dosadzenie");
        now.Reset();var core=now.current.First(o=>o.chroniony);core.x+=1;
        Case("core drift rejected",now.AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed,core.id+" x");
        now.Reset();var nature=now.built.Items.First(i=>now.current.Any(o=>o.id==i.id&&o.strefa=="LAKA-N"));
        var sign=now.built.Items.First(i=>i.sourceAsset?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true&&i.id.StartsWith("X7-",StringComparison.Ordinal));
        nature.anchor=sign.anchor;
        Case("covered parcel sign rejected",now.AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed,nature.id+" zasłania ");
        now.Reset();now.built.Items.First(i=>i.removalKind=="drzewo").removalKind="kamien";
        Case("50 obstacle contract still enforced",now.AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed,"Expected: 10");
        File.WriteAllText(args[0],JsonConvert.SerializeObject(new{PASS=Cases.Count-failed,FAIL=failed,method="offline extracted NUnit assertions; data/alpha adapters; no Unity scene",cases=Cases},Formatting.Indented)+"\n");
        return failed==0?0:1;
    }
}
'''
    source=out/'ExtractedAssertions.cs';source.write_text(fixture)
    nunit=next((ROOT/'Library/PackageCache').glob('**/nunit.framework.dll'))
    refs=[*binary.glob('*.dll'),UNITY/'Managed/Newtonsoft.Json.dll',UNITY/'Managed/UnityEngine/UnityEngine.CoreModule.dll',UNITY/'MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll',nunit]
    mono=UNITY/'MonoBleedingEdge/bin/mono';exe=out/'ExtractedAssertions.exe'
    subprocess.run([str(mono),str(UNITY/'MonoBleedingEdge/lib/mono/4.5/csc.exe'),'-nologo','-langversion:9','-target:exe','-r:System.Core.dll','-out:'+str(exe)]+['-r:'+str(p) for p in refs]+[str(source)],check=True,cwd=ROOT)
    env=dict(os.environ);env['MONO_PATH']=os.pathsep.join(map(str,[binary,UNITY/'Managed/UnityEngine',UNITY/'Managed',nunit.parent]))
    subprocess.run([str(mono),str(exe),str(out/'assertions.json')],check=True,cwd=ROOT,env=env)


if __name__=='__main__':main()
