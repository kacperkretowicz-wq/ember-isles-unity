#!/usr/bin/env python3
"""Export the offline projection's actual alpha shadows for Polish --data (not engine measurements)."""
import argparse
from dataclasses import asdict
import importlib.util
import json
from pathlib import Path
import sys
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]


def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--out',required=True,type=Path)
    cli.add_argument('--polish-tools',type=Path,default=Path('/workspace/wt-narzedzia/Tools/Polish'))
    args=cli.parse_args();out=args.out.resolve();out.mkdir(parents=True,exist_ok=True)
    sys.path.insert(0,str(args.polish_tools))
    from data import Camera, load_scene, sprite_matrix, provenance
    spec=importlib.util.spec_from_file_location('grounding',ROOT/'Tools/SceneLoop/grounding-r8.py')
    g=importlib.util.module_from_spec(spec);spec.loader.exec_module(g)
    plan=ROOT/'Tools/SceneLoop/Composition/w1-r9.plan.json'
    registry=ROOT/'Tools/SceneLoop/Composition/w1-r9.registry.json'
    proof_path=out/'compile/preflight.json';proof=json.loads(proof_path.read_text())
    camera=Camera(tuple(proof['center']),proof['size'],1080,2340,'Managed C# preflight; NOT Unity')
    scene=load_scene(ROOT,plan,registry,camera)
    byid={o['Id']:o for o in proof['objects']}
    entries={e['id']:e for e in json.loads(registry.read_text())['assety']}
    cache={};shadow_dir=out/'projection-shadows';shadow_dir.mkdir(exist_ok=True)
    for o in scene['objects']:
        q=byid.get(o['id']);e=entries.get(o['registry_id'])
        o['active']=bool(q and e and e.get('sprite'))
        if not o['active']: continue
        anchor=q['anchor'];upp=g.units(e,entries)
        matrix=sprite_matrix(anchor,e['pivot'],e['rozmiar_px'],upp)
        o['position']=anchor;o['matrix']=matrix.tolist();o['bounds']=q['bounds']
        if e['id'] not in cache:
            alpha,pad=g.contact_mask(e,entries)
            rgba=np.zeros((*alpha.shape,4),dtype=np.uint8);rgba[:,:,:3]=[66,71,38]
            rgba[:,:,3]=np.uint8(np.flipud(alpha)*e['kontakt_r8']['alfa']*255)
            path=shadow_dir/(e['id']+'.png');Image.fromarray(rgba).save(path)
            cache[e['id']]=(path,pad,alpha.shape)
        path,pad,(h,w)=cache[e['id']]
        m=matrix.copy();m[0,2]-=pad*upp;m[1,2]+=pad*upp
        left,top=m[:2,2];bounds=[float(left),float(top-h*upp),float(left+w*upp),float(top)]
        o['shadow']=dict(asset=str(path),matrix=m.tolist(),bounds=bounds,
                         center=[(bounds[0]+bounds[2])/2,(bounds[1]+bounds[3])/2],active=True,
                         source='Offline kontakt_r8 alpha, not an engine shadow measurement')
    scene['camera']=asdict(camera)
    scene['sources'].append(provenance(proof_path))
    scene['warnings'].append('Offline sprite projection and C# ground sampler; NOT Unity render/EditMode/LayoutValidator. Invisible reservations excluded from artwork only; plan collision validation remains separate.')
    (out/'polish-scene.json').write_text(json.dumps(scene,ensure_ascii=False,indent=2)+'\n')
    print('Exported exact offline alpha shadows for Polish:',sum(o['active'] for o in scene['objects']),'active sprites')


if __name__=='__main__':main()
