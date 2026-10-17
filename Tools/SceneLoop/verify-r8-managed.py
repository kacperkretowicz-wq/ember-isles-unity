#!/usr/bin/env python3
"""Compile with Unity's saved assembly response files; never start the Editor.

Requires Library/Bee from an existing compilation. Missing/stale inputs fail
instead of silently substituting a broader set of references.
"""
from pathlib import Path
import argparse
import hashlib
import json
import os
import subprocess

cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument('--out', required=True)
cli.add_argument('--unity-data', default='/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data')
cli.add_argument('--bee-dir', help='Directory containing the three saved .rsp/.rsp2 pairs')
cli.add_argument('--meadow', action='store_true', help='Export r9 ground pixels using the actual managed C# sampler')
args = cli.parse_args()
root = Path(__file__).resolve().parents[2]
u = Path(args.unity_data).resolve()
out = Path(args.out).resolve()
out.mkdir(parents=True, exist_ok=True)
asmdefs = [root / p for p in (
    'Assets/Editor/SceneBuild/Ember.SceneBuild.Editor.asmdef',
    'Assets/Tests/EditMode/SceneBuild/Ember.SceneBuild.Tests.asmdef',
    'Assets/Editor/W1ReviewQA/W1ReviewQA.asmdef',
)]
names = [json.loads(p.read_text())['name'] for p in asmdefs]
candidates = ([Path(args.bee_dir).resolve()] if args.bee_dir else sorted(
    (root / 'Library/Bee/artifacts').glob('*.dag'), key=lambda p: p.stat().st_mtime, reverse=True))
bee = next((p for p in candidates if all((p / (n + '.rsp')).is_file() and
           (p / (n + '.rsp2')).is_file() for n in names)), None)
if bee is None:
    raise SystemExit('Missing saved Unity response files; no broad-reference fallback is permitted')
compiler = [str(u / 'DotNetSdk/dotnet'), 'exec',
            str(u / 'DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll'), '/nostdlib', '/noconfig']
env = os.environ.copy()
env.update(DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1',
           DOTNET_CLI_HOME=str(out / 'dotnet-home'))
commands = []
audit = {'unity_started': False, 'bee_dir': str(bee), 'assemblies': []}


def run(name, command):
    commands.append(command)
    (out / 'commands.json').write_text(json.dumps(commands, indent=2) + '\n')
    result = subprocess.run(command, cwd=root, env=env, capture_output=True, text=True)
    (out / (name + '.log')).write_text(result.stdout + result.stderr)
    if result.returncode:
        raise SystemExit(result.stdout + result.stderr)
    print('PASS', name, flush=True)


def rewrite(lines, name, sources=None, extra_refs=(), library=True):
    rewritten = []
    for line in lines:
        if line.startswith(('-out:', '-refout:', '-target:')):
            continue
        if sources is not None and line.strip('"').endswith('.cs'):
            continue
        # Dependents use the freshly compiled Editor reference; all other
        # references, defines, analyzers and compiler options stay identical.
        if line.startswith('-r:') and Path(line[3:].strip('"')).name == 'Ember.SceneBuild.Editor.ref.dll':
            line = '-r:"' + str(out / 'Ember.SceneBuild.Editor.ref.dll') + '"'
        rewritten.append(line)
    rewritten += ['-target:' + ('library' if library else 'exe'), '-out:"' + str(out / name) + '"']
    if library:
        rewritten.append('-refout:"' + str(out / name.replace('.dll', '.ref.dll')) + '"')
    rewritten += ['-r:"' + str(p) + '"' for p in extra_refs]
    if sources is not None:
        rewritten += ['"' + str(p) + '"' for p in sources]
    rsp = out / (name + '.rsp')
    rsp.write_text('\n'.join(rewritten) + '\n')
    return rsp


inputs = {}
for asmdef, name in zip(asmdefs, names):
    definition = json.loads(asmdef.read_text())
    rsp, rsp2 = (bee / (name + suffix) for suffix in ('.rsp', '.rsp2'))
    lines = rsp.read_text().splitlines() + rsp2.read_text().splitlines()
    sources = [line.strip('"') for line in lines if line.strip('"').endswith('.cs')]
    expected = []
    for source in asmdef.parent.rglob('*.cs'):
        owner = next(p for p in source.parents if list(p.glob('*.asmdef')))
        if owner == asmdef.parent:
            expected.append(str(source.relative_to(root)))
    assert set(sources) == set(expected), (name, 'stale source list', set(sources) ^ set(expected))
    references = [line[3:].strip('"') for line in lines if line.startswith('-r:')]
    for ref in references:
        assert (root / ref).is_file(), 'Missing reference: ' + ref
    # Unity.Newtonsoft.Json in asmdef becomes the package's precompiled DLL.
    has_newtonsoft = any(Path(r).name == 'Newtonsoft.Json.dll' for r in references)
    assert has_newtonsoft == ('Unity.Newtonsoft.Json' in definition['references']), name
    for ref in definition['references']:
        filename = 'Newtonsoft.Json.dll' if ref == 'Unity.Newtonsoft.Json' else ref + '.ref.dll'
        assert any(Path(r).name == filename for r in references), (name, 'stale references', ref)
    (out / (name + '.original.rsp')).write_bytes(rsp.read_bytes())
    (out / (name + '.original.rsp2')).write_bytes(rsp2.read_bytes())
    inputs[name] = lines
    audit['assemblies'].append({'asmdef': str(asmdef.relative_to(root)), 'definition': definition,
        'sources': sources, 'references': references, 'newtonsoft_reference': has_newtonsoft,
        'source_sha256': {p: hashlib.sha256((root / p).read_bytes()).hexdigest() for p in sources}})
    (out / 'assembly-inputs.json').write_text(json.dumps(audit, indent=2) + '\n')
    run(name + '.compile', compiler + ['@' + str(rewrite(lines, name + '.dll'))])

# The review template is an alternative source for the same assembly, not an
# additional class in Assets. Check it separately against W1ReviewQA's inputs.
template = out / 'W1ReviewQuality.template.cs'
template.write_bytes((root / 'Tools/SceneLoop/W1ReviewQuality.cs.template').read_bytes())
rsp = rewrite(inputs['W1ReviewQA'], 'W1ReviewQA.Template.dll', [template])
run('W1ReviewQA.Template.compile', compiler + ['@' + str(rsp)])

# Load tests from the strictly compiled assembly instead of recompiling them
# with the Editor's broader references for the standalone runner.
helpers = [
    ('Preflight', 'ManagedPreflight.cs', names[0], [out / 'Ember.SceneBuild.Editor.dll']),
    ('PlanTests', 'ManagedPlanTests.cs', names[1], [out / 'Ember.SceneBuild.Tests.dll']),
]
if args.meadow:
    helpers.append(('Meadow', 'ManagedMeadow.cs', names[0], [out / 'Ember.SceneBuild.Editor.dll']))
for name, source, assembly, extra in helpers:
    rsp = rewrite(inputs[assembly], name + '.exe', [root / 'Tools/SceneLoop/Offline' / source], extra, False)
    run(name + '.compile', compiler + ['@' + str(rsp)])

runtime_dirs = [out, u / 'Managed', u / 'Managed/UnityEngine', root / 'Library/ScriptAssemblies']
for record in audit['assemblies']:
    for ref in record['references']:
        if Path(ref).name in ('Newtonsoft.Json.dll', 'nunit.framework.dll'):
            runtime_dirs.insert(1, (root / ref).parent)
env['MONO_PATH'] = ':'.join(dict.fromkeys(map(str, runtime_dirs)))
for name in [h[0] for h in helpers]:
    run(name, [str(u / 'MonoBleedingEdge/bin/mono'), str(out / (name + '.exe')), str(out)])
    print((out / (name + '.log')).read_text().splitlines()[-1])
