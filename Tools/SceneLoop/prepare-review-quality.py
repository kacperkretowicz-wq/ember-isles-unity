#!/usr/bin/env python3
"""Stage exact QA tools via git show, without merging their branches. Outputs are disposable copies."""
import hashlib
import json
import shutil
import subprocess
import sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(sys.argv[1]).resolve()
BASE = 'f9164e96290ff851769cabfcb6e26f1ed54a0a31'
TOOLS = {'ShadowContact': 'aef395777d079c86c4f1012f1c9a1bbe56845d7a',
         'ZoomSheet': '8a022d086c5ff907b70ef565f674f57fb238ca58',
         'DepthRule': 'db7cd5ca06c09adeef221f4fa99d21583f59d0d1'}

def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT)

def write_new(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists() and path.read_bytes() != data:
        raise SystemExit(f'Refusing to overwrite different file: {path}')
    path.write_bytes(data)

OUT.mkdir(parents=True, exist_ok=True)
manifest = []
for folder, sha in TOOLS.items():
    prefix = 'Assets/Editor/Quality/' + folder
    for name in git('ls-tree', '-r', '--name-only', sha, prefix).decode().splitlines():
        data = git('show', f'{sha}:{name}')
        write_new(ROOT / name, data)
        write_new(OUT / 'tool-sources' / name, data)
        manifest.append({'path': name, 'commit': sha, 'sha256': hashlib.sha256(data).hexdigest()})
write_new(OUT / 'tool-sources.json', json.dumps(manifest, indent=2).encode())
qa = ROOT / 'Assets/Editor/W1ReviewQA'
write_new(qa / 'W1ReviewQuality.cs', (ROOT / 'Tools/SceneLoop/W1ReviewQuality.cs.template').read_bytes())
write_new(qa / 'W1ReviewQA.asmdef', json.dumps({'name': 'W1ReviewQA', 'includePlatforms': ['Editor'],
    'references': ['Ember.SceneBuild.Editor', 'Ember.SceneBuild.Runtime', 'Unity.Newtonsoft.Json',
                   'Ember.Quality.ShadowContact', 'Ember.Quality.ZoomSheet', 'Ember.Quality.DepthRule']}).encode())
# DepthRule scans only code/YAML under Assets. Snapshot exactly those sources from the pre-r2 commit.
for name in git('ls-tree', '-r', '--name-only', BASE, 'Assets').decode().splitlines():
    if Path(name).suffix in ('.cs', '.unity', '.prefab'):
        write_new(OUT / 'source-before' / name, git('show', f'{BASE}:{name}'))
# Keep historical renders separate from the new measurements.
for name in ('w1-start.png', 'w1-calosc.png', 'renderchek.json'):
    write_new(OUT / 'before' / name, (ROOT / 'Docs/Evidence/W1' / name).read_bytes())
write_new(OUT / 'before/raport-before.py', git('show', f'{BASE}:Tools/SceneLoop/raport.py'))
ref = ROOT / 'Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png'
Image.open(ref).convert('RGBA').resize((1080, 2340)).save(OUT / 'reference-1080x2340.png')
print(f'Staged {len(manifest)} exact tool files; QA harness and pre-r2 source snapshot in {OUT}')
