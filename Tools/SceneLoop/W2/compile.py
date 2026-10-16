#!/usr/bin/env python3
"""Compile W2 against local Unity 6 assemblies without starting the Editor."""
import argparse
import json
import os
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[3]


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path)
    parser.add_argument('--rules',action='store_true',help='Execute pure C# regression checks, without Unity')
    parser.add_argument('--unity-data',type=Path,default=Path('/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data'))
    args=parser.parse_args();out=args.out.resolve();out.mkdir(parents=True,exist_ok=True)
    u=args.unity_data;mono=u/'MonoBleedingEdge/bin/mono';csc=u/'MonoBleedingEdge/lib/mono/4.5/csc.exe'
    common=[str(mono),str(csc),'-nologo','-langversion:9','-target:library','-nowarn:1701,1702',
        '-r:'+str(u/'MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll'),'-r:System.Core.dll']
    refs=[*sorted((u/'Managed/UnityEngine').glob('UnityEngine*.dll')),
          *sorted((u/'Managed/UnityEngine').glob('UnityEditor*.dll'))]
    common += ['-r:'+str(p) for p in refs]
    produced={}
    def compile(name,paths,extra=(),json_plugin=False):
        definition=json.loads((ROOT/Path(paths[0]).parent/(name+'.asmdef')).read_text())
        dependencies=[]
        for dependency in definition.get('references',[]):
            if dependency=='Unity.Newtonsoft.Json':continue # Historical entry; this is a precompiled DLL.
            dependencies.append(produced[dependency])
        # The Editor auto-references its existing JSON plugin; the Unity test
        # assembly does not. Never lend tests this DLL or transitive assemblies.
        if json_plugin:
            if 'TestAssemblies' in definition.get('optionalUnityReferences',[]):
                raise RuntimeError('Testy muszą kompilować się bez pluginu JSON.')
            dependencies.append(u/'Managed/Newtonsoft.Json.dll')
        sources=sorted({p for path in paths for p in ROOT.glob(path)})
        cmd=common+['-r:'+str(p) for p in [*dependencies,*extra]]+['-out:'+str(out/(name+'.dll'))]+[str(p) for p in sources]
        subprocess.run(cmd,check=True,cwd=ROOT);produced[name]=out/(name+'.dll');print('PASS compile',name,flush=True)
    compile('Ember.SceneBuild.Runtime',['Assets/Scripts/Ember/SceneBuild/*.cs'])
    compile('Ember.Quality.DepthRule',['Assets/Editor/Quality/DepthRule/DepthRule.cs','Assets/Editor/Quality/DepthRule/SceneDepth.cs'])
    compile('Ember.SceneBuild.Editor',['Assets/Editor/SceneBuild/*.cs'],json_plugin=True)
    compile('Ember.W2Farm.Runtime',['Assets/Scripts/Ember/W2Farm/*.cs'])
    compile('Ember.W2Farm.Editor',['Assets/Editor/W2Farm/*.cs'],json_plugin=True)
    nunit=next(u.glob('**/nunit.framework.dll'),None)
    if nunit is None:
        nunit=next((ROOT/'Library/PackageCache').glob('**/nunit.framework.dll'),None)
    if nunit is None:raise RuntimeError('Brak istniejącego NUnit. Nie instalowano pakietów.')
    compile('Ember.W2Farm.Tests',['Assets/Tests/EditMode/W2Farm/*.cs'],[nunit])
    print('Kompilacja 6 assemblies PASS. Nie uruchamiano Editora Unity, EditMode ani renderu.',flush=True)
    if args.rules:
        exe=out/'W2RulesTests.exe'
        subprocess.run([x for x in common if x!='-target:library']+['-target:exe','-out:'+str(exe),
            '-r:'+str(u/'Managed/Newtonsoft.Json.dll')]+
            ['-r:'+str(p) for p in produced.values()]+[str(ROOT/'Tools/SceneLoop/W2/RulesTests.cs')],check=True,cwd=ROOT)
        env=dict(os.environ);env['MONO_PATH']=os.pathsep.join(map(str,[out,u/'Managed/UnityEngine',u/'Managed']))
        subprocess.run([str(mono),str(exe),str(out/'rules.json')],check=True,cwd=ROOT,env=env)


if __name__=='__main__':main()
