"""Odczyt metadanych; nie importuje ani nie modyfikuje zasobów gry."""
from pathlib import Path
from collections import defaultdict
import csv, hashlib, json, struct, subprocess

BASE = Path(__file__).resolve().parents[2]
OUT = BASE / 'PLAN_PRODUKCJI' / 'dane'
UNITY = Path(r'C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity')
WEB = UNITY / 'source-snapshot' / 'ember-isles'
OUT.mkdir(exist_ok=True)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def git(p,*args):
    r=subprocess.run(['git','-c',f'safe.directory={p}','-C',str(p),*args],capture_output=True,text=True,encoding='utf-8')
    return r.stdout.strip() if r.returncode==0 else 'nieustalone'
def write_csv(name, rows, fields):
    with (OUT/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=fields,delimiter=';');w.writeheader();w.writerows(rows)
sources=list(BASE.glob('*.md'))+[p for d in ['referencje wizualne','ikony i assety do użycia'] for p in (BASE/d).glob('*') if p.is_file()]
sources=[p for p in sources if p.name!='00_ZACZNIJ_TUTAJ.md' and p.name!='AGENTS.md']
rows=[dict(path=str(p.relative_to(BASE)),bytes=p.stat().st_size,sha256=sha(p)) for p in sources]
write_csv('materialy-wejsciowe.csv',rows,['path','bytes','sha256'])
unity_png=[p for folder in ['ImportedEmber','Art'] for p in (UNITY/'Assets'/folder).rglob('*.png')]
by_hash=defaultdict(list)
for p in unity_png: by_hash[sha(p)].append(p.as_posix())
images=[]
for p in unity_png:
    b=p.read_bytes();w,h=struct.unpack('>II',b[16:24]);color=b[25]
    images.append(dict(path=str(p.relative_to(UNITY)),width=w,height=h,png_color_type=color,sha256=sha(p),status='istnieje-do-poprawy',reason='istnieje na dysku; osobna ocena obrazu, licencji i przydatności; brak automatycznego PASS'))
write_csv('unity-png.csv',images,list(images[0]))
families=[('ikony-sprite25','public/assets/icons/sprite25'),('ui-kit','public/assets/ui/kit'),('ui-kronika','public/assets/sprites/ui-u4-01'),('pogoda','public/assets/sprites/weather'),('dom','public/assets/sprites/house'),('dekoracje','public/assets/sprites/w7-or-1'),('dekoracje','public/assets/sprites/w7-or-2'),('dekoracje','public/assets/sprites/w7-or-3'),('budynki','public/assets/sprites/w7-buildings'),('mapa','public/assets/sprites/w1-map'),('zwierzeta','public/assets/sprites/w7-an-1'),('audio','public/assets/audio'),('audio-touch','audio/touch')]
assets=[];seen=set()
# Rejestr celowo dotyczy przypiętego snapshotu. Dodatkowy klon ma osobny,
# późniejszy audyt; nie mieszamy jego ruchomej zawartości z tym punktem odniesienia.
for origin,root in [('snapshot-ef5bec062',WEB)]:
    for family,rel in families:
        folder=root/rel
        if not folder.exists():continue
        for p in sorted(folder.rglob('*')):
            if not p.is_file() or p.suffix.lower() not in ['.png','.webp','.mp3','.wav','.ogg']:continue
            key=(origin,str(p.relative_to(root)))
            if key in seen:continue
            seen.add(key);h=sha(p)
            assets.append(dict(family=family,origin=origin,path=str(p.relative_to(root)),sha256=h,exact_unity_matches=' | '.join(by_hash.get(h,[])),status='istnieje-do-poprawy',next_action='ocena i import istniejącego oryginału; nie generować zamiennika',license_status='do-weryfikacji'))
write_csv('kandydaci-do-importu.csv',assets,['family','origin','path','sha256','exact_unity_matches','status','next_action','license_status'])
state={'date':'2026-10-14','unityRoot':str(UNITY),'unityGitRoot':git(UNITY,'rev-parse','--show-toplevel'),'unityBranch':git(UNITY,'branch','--show-current'),'unityHead':git(UNITY,'rev-parse','HEAD'),'dirtyEntries':len(git(UNITY,'status','--porcelain').splitlines()),'unityPng':len(unity_png),'unityCs':len(list((UNITY/'Assets').rglob('*.cs'))),'unityAnimations':len(list((UNITY/'Assets').rglob('*.anim'))),'unityControllers':len(list((UNITY/'Assets').rglob('*.controller'))),'sourceCandidates':len(assets),'sourceHashes':{str(p.relative_to(UNITY)):sha(p) for p in [UNITY/'ProjectSettings/ProjectVersion.txt',UNITY/'Packages/manifest.json',UNITY/'ProjectSettings/GraphicsSettings.asset',UNITY/'Assets/Scenes/MojOgrodekSprite.unity',UNITY/'AGENTS.md',UNITY/'UNITY_RULES.md',UNITY/'Assets/Scripts/NativeGarden.cs',UNITY/'Assets/Scripts/GardenSaveRepository.cs']},'scope':'odczyt plików; bez uruchamiania Unity, testów i importów'}
(OUT/'stan-odczytu.json').write_text(json.dumps(state,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in state.items() if k!='sourceHashes'},ensure_ascii=False))
