#!/usr/bin/env python3
"""CLI offline: python3 Tools/Polish/polish.py --scene W2 --render png --out dir."""
from __future__ import annotations

import argparse
import io
import json
import math
import sys
import tempfile
from collections import Counter
from dataclasses import asdict
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0,str(Path(__file__).resolve().parents[2]))

from PIL import Image

from Tools.Polish.data import Camera, UnityScene, load_scene, read_json, provenance, project, read_bytes
from Tools.Polish.detectors import ground, repetition
from Tools.Polish.palette import compare, draw_palettes, GROUPS
from Tools.Polish.visuals import overlays, zoom_sheets

REPO=Path(__file__).resolve().parents[2]


def positive(value):
    number=float(value)
    if not math.isfinite(number) or number<=0:
        raise argparse.ArgumentTypeError("Wartość musi być dodatnia i skończona")
    return number


def parser():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--scene",choices=["W1","W2"],required=True)
    p.add_argument("--render",type=Path,required=True)
    p.add_argument("--out",type=Path,required=True,help="Nowy katalog; istniejące wyniki nie są nadpisywane")
    p.add_argument("--root",type=Path,help="Repo źródłowe; domyślnie /workspace/wt-w2-budowa lub wt-w1-r4")
    p.add_argument("--plan",type=Path)
    p.add_argument("--registry",type=Path)
    p.add_argument("--scene-file",type=Path,help="Zapisana scena Unity W2, tylko odczyt")
    p.add_argument("--build",type=Path,help="Manifest W2 (m.in. pliki masek cieni)")
    p.add_argument("--asset-overlay",type=Path,help="Kopia dowodowa Assets: pierwszeństwo plików z tej kopii, reszta z --root")
    p.add_argument("--measurements",type=Path,help="W1 renderchek.json")
    p.add_argument("--data",type=Path,help="Znormalizowany eksport JSON; pomija adaptery planu/Unity")
    p.add_argument("--camera",type=Path,help='JSON {"center":[x,y],"ortho":liczba}; Y świata w górę')
    p.add_argument("--view",choices=["start","calosc","dzialka"],help="Domyślnie z nazwy PNG")
    p.add_argument("--reference",type=Path,action="append",help="Plik lub katalog referencji; można powtarzać")
    p.add_argument("--masks",type=Path,help="Katalog grass.png, roads.png, objects.png: białe piksele wybierają kategorię")
    p.add_argument("--radius",type=positive,default=3.,help="Promień sąsiedztwa w jednostkach świata")
    p.add_argument("--similarity",type=float,default=.96,help="Próg podobieństwa wycinków [0,1]")
    p.add_argument("--contact-tolerance",type=positive,default=.06,help="Tolerancja kontaktu w jednostkach świata")
    p.add_argument("--tile",type=int,default=256,help="Bok kadru źródłowego dla arkuszy 2×/3×")
    p.add_argument("--source-note",default="",help="Informacja o rewizji renderu i danych")
    return p


def references(args):
    roots=args.reference or [Path('/workspace/koordynacja/t52-delivery/ArtDirection/References'),REPO/'Docs/Plan/Referencje/js-top1']
    found=[]
    for root in roots:
        if not root.exists():
            raise ValueError("Brak referencji: "+str(root))
        if root.is_file():
            found.append(root)
        else:
            # Domyślny katalog JS: tylko after-*.png, jak w zleceniu.
            files=root.rglob('after-*.png') if not args.reference and root.name=='js-top1' else root.rglob('*')
            found.extend(p for p in files if p.is_file() and p.suffix.lower() in ['.png','.jpg','.jpeg','.jfif','.webp'])
    return sorted(set(p.resolve() for p in found))


def inputs(args, size):
    view=args.view or ('calosc' if 'calosc' in args.render.stem.lower() else 'dzialka' if 'dzialka' in args.render.stem.lower() else 'start')
    if args.data:
        scene=read_json(args.data)
        spec=read_json(args.camera) if args.camera else scene['camera']
        scene['camera']=Camera(tuple(spec['center']),spec['ortho'],*size,str(args.camera or args.data))
        scene.setdefault('warnings',[]);scene.setdefault('sources',[])
        scene['sources'].append(provenance(args.data))
        validate(scene)
        return scene
    root=args.root or Path('/workspace/wt-w2-budowa' if args.scene=='W2' else '/workspace/wt-w1-r4')
    measurements=args.measurements or args.render.parent/'renderchek.json'
    measured=read_json(measurements) if measurements.is_file() and args.scene=='W1' else None
    if args.scene=='W2':
        base=root/'Tools/SceneLoop/W2/Composition'
        plan=args.plan or base/'w2.plan.json';registry=args.registry or base/'w2.registry.json'
        scene_file=args.scene_file or root/'Assets/Scenes/W2/W2Farma.unity'
        build=args.build or base/'build.json'
        camera=UnityScene(scene_file).camera(size)
    else:
        if measured is None:
            raise ValueError('Dla W1 wskaż --measurements renderchek.json albo użyj --data z kamerą')
        plan=args.plan or root/measured['plan'];registry=args.registry or root/measured['rejestr']
        frame=measured['kadr_'+view]
        camera=Camera(tuple(frame['srodek']),frame['ortho'],*size,str(measurements)+':kadr_'+view)
        scene_file=build=None
    if args.camera:
        spec=read_json(args.camera)
        camera=Camera(tuple(spec['center']),spec['ortho'],*size,str(args.camera))
    scene=load_scene(root,plan,registry,camera,scene_file,build,measurements if measured else None,args.asset_overlay)
    if args.scene=='W2' and view=='calosc' and not args.camera:
        # Dokładny algorytm W2ReviewRunner.ReviewScenes: bounds wszystkich
        # aktywnych itemów, dla działek footprint, z marginesem 1.2u.
        boxes=[]
        for o in scene['objects']:
            if not o.get('active',True):
                continue
            if o['type']=='odblokowanie' and o.get('footprint'):
                x,y,r,b=o['footprint'];pts=[project(xx,yy) for xx in [x,r] for yy in [y,b]]
                boxes.append([min(p[0] for p in pts),min(p[1] for p in pts),max(p[0] for p in pts),max(p[1] for p in pts)])
            elif not o.get('sprite'):
                x,y=o['position'];boxes.append([x-.5,y-.5,x+.5,y+.5])
            else:
                boxes.append(o['bounds'])
        if not boxes:
            raise ValueError('Brak obiektów do rekonstrukcji kadru Całość')
        l,b,r,t=min(v[0] for v in boxes),min(v[1] for v in boxes),max(v[2] for v in boxes),max(v[3] for v in boxes)
        scene['camera']=Camera(((l+r)/2,(b+t)/2),max((t-b)/2,(r-l)/(size[0]/size[1])/2)+1.2,*size,'reconstructed W2ReviewRunner bounds + 1.2u')
        scene['warnings'].append('Kamera Całość zrekonstruowana ze sceny; użyj --camera dla kadru innej rewizji.')
    if args.camera:
        scene['sources'].append(provenance(args.camera))
    validate(scene)
    return scene


def validate(scene):
    ids=set()
    for o in scene['objects']:
        if o['id'] in ids:
            raise ValueError('Powtórzony id obiektu: '+o['id'])
        ids.add(o['id'])
        for field in ['position','bounds']:
            if not all(math.isfinite(v) for v in o[field]):
                raise ValueError('Niepoprawna geometria '+o['id']+': '+field)
        l,b,r,t=o['bounds']
        if r<l or t<b:
            raise ValueError('Odwrócone bounds: '+o['id'])


def write_json(path, value):
    path.write_text(json.dumps(value,ensure_ascii=False,indent=2,allow_nan=False)+'\n',encoding='utf-8')


def run(args):
    if args.out.exists():
        raise ValueError('Katalog wyników już istnieje; wskaż nowy --out: '+str(args.out))
    if not 0<=args.similarity<=1 or not math.isfinite(args.similarity) or not 32<=args.tile<=1024:
        raise ValueError('--similarity: [0,1]; --tile: [32,1024]')
    with Image.open(io.BytesIO(read_bytes(args.render))) as original:
        image=original.convert('RGBA')
    scene=inputs(args,image.size)
    refs=references(args)
    if not refs:
        raise ValueError('Brak plików referencyjnych')
    contact=ground(scene,args.contact_tolerance)
    repeats=repetition(scene,image,args.radius,args.similarity)
    pal,heat,masks=compare(image,refs,scene,args.masks)
    args.out.parent.mkdir(parents=True,exist_ok=True)
    # Publikacja całego zestawu po zakończeniu; TemporaryDirectory nie dotyka wejść.
    with tempfile.TemporaryDirectory(prefix='.polish-',dir=args.out.parent) as tmp:
        out=Path(tmp)/'result';out.mkdir()
        write_json(out/'ground.json',contact);write_json(out/'repetition.json',repeats);write_json(out/'palette.json',pal)
        draw_palettes(pal,out/'palette-strips.png')
        annotated=overlays(image,scene,contact,repeats,heat,out)
        frames=zoom_sheets(image,annotated,out,args.tile);write_json(out/'frames.json',frames)
        for g in GROUPS:
            Image.fromarray(masks[g].astype('uint8')*255).save(out/f'mask-{g}.png')
        normalized={**scene,'camera':asdict(scene['camera'])}
        write_json(out/'scene-data.json',normalized)
        assets=set()
        for o in scene['objects']:
            for asset in [o.get('sprite'),(o.get('shadow') or {}).get('asset')]:
                if asset and Path(asset).is_file():
                    assets.add(Path(asset))
                    meta=Path(asset+'.meta')
                    if meta.is_file(): assets.add(meta)
        for surface in scene.get('surfaces',{}).values():
            assets.add(Path(surface['sprite']))
        manifest={'schema_version':1,'scene':args.scene,'status':'REVIEW_REQUIRED',
                  'source_note':args.source_note,'render':provenance(args.render),
                  'render_size':list(image.size),'camera':asdict(scene['camera']),
                  'sources':scene['sources'],'assets':[provenance(p) for p in sorted(assets)],
                  'warnings':scene['warnings']+pal['limitations'],
                  'counts':{'active_objects':sum(o.get('active',True) for o in scene['objects']),
                            'ground':dict(Counter(f['rule'] for f in contact['findings'])),
                            'ground_instances':sum(f.get('instances',len(f['ids'])) for f in contact['findings']),
                            'ground_diagnostics':dict(Counter(f['rule'] for f in contact.get('diagnostics',[]))),
                            'identical_neighbours':len(repeats['identical_neighbours']),
                            'copied_clusters':len(repeats['copied_clusters']),
                            'image_pairs':len(repeats['image_pairs']),'references':len(pal['reference_sources'])},
                  'parameters':{'radius_u':args.radius,'similarity':args.similarity,'contact_tolerance_u':args.contact_tolerance,'tile':args.tile},
                  'unity_started':False,'scene_modified':False}
        manifest['tool_sources']=[provenance(p) for p in sorted(Path(__file__).parent.glob('*.py'))]
        used=[*scene['sources'],*manifest['assets'],manifest['render'],*pal['reference_sources'],*pal['mask_sources']]
        for source in used:
            if provenance(source['path'])['sha256']!=source['sha256']:
                raise ValueError('Wejście zmieniło się podczas analizy: '+source['path'])
        manifest['outputs']=[{'file':str(p.relative_to(out)),**provenance(p)} for p in sorted(out.rglob('*')) if p.is_file()]
        # Ścieżki tymczasowe nie są częścią dowodu; pozostaje ścieżka docelowa.
        for entry in manifest['outputs']:entry['path']=str((args.out/entry['file']).resolve())
        summary=['Polerka '+args.scene+' — kandydaci do oceny okiem','',
                 'Render: '+str(args.render.resolve()),args.source_note,'',
                 'Obiekty: '+str(manifest['counts']['active_objects']),
                 'Kontakt: '+json.dumps(manifest['counts']['ground'],ensure_ascii=False),
                 'Powtórzenia: '+str(manifest['counts']['identical_neighbours'])+' par danych, '+str(manifest['counts']['copied_clusters'])+' układów, '+str(manifest['counts']['image_pairs'])+' par obrazu.',
                 'Otwórz annotated.png, contact-sheet.png, zoom-2x/, zoom-3x/, palette-strips.png i legend.png.','',
                 'Ograniczenia:']+manifest['warnings']
        (out/'RAPORT.txt').write_text('\n'.join(summary)+'\n',encoding='utf-8')
        manifest['outputs'].append({'file':'RAPORT.txt','path':str((args.out/'RAPORT.txt').resolve()),
                                   'sha256':provenance(out/'RAPORT.txt')['sha256']})
        write_json(out/'manifest.json',manifest)
        out.rename(args.out)
    return manifest['counts']


def main(argv=None):
    p=parser();args=p.parse_args(argv)
    try:
        result=run(args)
    except (ValueError,OSError,KeyError) as exc:
        p.exit(2,'Błąd polerki: '+str(exc)+'\n')
    print(json.dumps({'out':str(args.out),'counts':result},ensure_ascii=False))
    return 0


if __name__=='__main__':
    raise SystemExit(main())
