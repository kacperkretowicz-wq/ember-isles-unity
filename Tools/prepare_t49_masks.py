"""Freeze T06 deferred entries and pinned mask metadata; read-only source Git.

Pillow decodes PNG containers only. Conversion and tint remain Ember.TintMask.
No Unity asset, T06 report, checkout or source repository is modified.
"""
import argparse
import hashlib
import io
import json
import subprocess
from pathlib import Path
from PIL import Image

def sha(data):
    return hashlib.sha256(data).hexdigest()

def prepare(repo, project):
    cache = project / 'Library/T49Sources'
    cache.mkdir(parents=True, exist_ok=True)
    source = json.loads((project / 'Docs/AssetImport/t06-source-manifest.json').read_text(encoding='utf-8'))
    def blob(commit, path):
        return subprocess.check_output(['git', '-c', f'safe.directory={repo.as_posix()}', '-C', str(repo), 'show', f'{commit}:{path}'], stderr=subprocess.PIPE)
    rows = []
    for entry in source['entries']:
        if entry.get('importResult') != 'deferred-T49':
            continue
        row = dict(assetId=entry['assetId'], sourcePath=entry['sourcePath'], commit=entry['commit'], sourceRepo=entry['sourceRepo'], sourceSha256=entry['sha256'], licenseStatus=entry['licenseStatus'])
        try:
            raw = (project / 'Library/T06Sources' / entry['originalCachePath']).read_bytes()
            if sha(raw) != entry['sha256']:
                raise ValueError('T06 original hash mismatch')
            if entry['format'] == '.rgba':
                companion = entry['sourcePath'][:-5] + '.png'
                container = blob(entry['commit'], companion)
                image = Image.open(io.BytesIO(container)).convert('RGBA')
                pixels = image.tobytes()
                if len(raw) != image.width * image.height * 4:
                    raise ValueError('Pinned RGBA size differs from companion PNG IHDR')
                row.update(companionPixelsMatch=pixels == raw, warning='' if pixels == raw else 'Pinned PNG and RGBA pixels differ; raw original retained, visual review required')
                pixels = raw
                row.update(metadataSource=companion, metadataSha256=sha(container), contract='RGBA8 tightly packed top-down; dimensions from pinned companion PNG IHDR; original RGBA bytes preserved')
            else:
                original = Image.open(io.BytesIO(raw))
                row['sourceMode'] = original.mode
                image = original.convert('RGBA')
                pixels = image.tobytes()
                row.update(metadataSource=entry['sourcePath'] + ':IHDR', metadataSha256=sha(raw), contract='PNG stored data; RGB expands to RGBA with opaque A; no color transform')
            width, height = image.size
            digest = sha(pixels)
            path = cache / (digest + '.rgba')
            if not path.exists():
                path.write_bytes(pixels)
            row.update(width=width, height=height, stride=width*4, channels=4, colorSpace='linear-data', alphaIsVisibility=False, payloadSha256=digest, cachePath=path.name, status='ready')
        except Exception as error:
            row.update(status='blocked', error=str(error))
        rows.append(row)
    report = dict(schema=1, sourceReportSha256=sha((project / 'Docs/AssetImport/t06-source-manifest.json').read_bytes()), contractSource='src/world/sprite25/TintMaskMaterial.js + decodeTintMask.js (pinned ef5bec0); A is weight, sprite alpha separate', entries=rows)
    out = project / 'Docs/Evidence/T49/source-manifest.json'
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    # Pinned originals for an off-scene GPU preview, never added to the garden.
    commit = 'ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff'
    preview = cache / 'Preview'
    preview.mkdir(exist_ok=True)
    tree = subprocess.check_output(['git', '-c', f'safe.directory={repo.as_posix()}', '-C', str(repo), 'ls-tree', '-r', '--name-only', commit], text=True).splitlines()
    greenhouse = next(p for p in tree if '/w7-buildings/' in p and 'greenhouse' in p and p.endswith('@2x.webp'))
    specimens = [('plant', 'ember-isles/public/assets/sprites/plants/rose/ready@2x.webp', 'ember-isles/public/assets/sprites/plants/rose/ready.mask@2x.png'),
                 ('house', 'ember-isles/public/assets/sprites/house-l2-default/whole@2x.webp', 'ember-isles/public/assets/sprites/house-l2-default/whole.tint@2x.png'),
                 ('greenhouse', greenhouse, None)]
    references = []
    for name, base, mask in specimens:
        for kind, path in [('base', base), ('mask', mask)]:
            if path is None:
                continue
            original = blob(commit, path)
            image = Image.open(io.BytesIO(original)).convert('RGBA')
            image.save(preview / f'{name}-{kind}.png')
            references.append(dict(family=name, kind=kind, commit=commit, sourcePath=path, sourceSha256=sha(original), previewSha256=sha((preview / f'{name}-{kind}.png').read_bytes())))
    (project / 'Docs/Evidence/T49/preview-sources.json').write_text(json.dumps(references, indent=2)+'\n', encoding='utf-8')
    print(json.dumps(dict(entries=len(rows), ready=sum(r['status']=='ready' for r in rows), blocked=[r for r in rows if r['status']!='ready'])))

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--repo', type=Path, required=True)
    parser.add_argument('--project', type=Path, default=Path.cwd())
    args = parser.parse_args()
    prepare(args.repo.resolve(), args.project.resolve())
