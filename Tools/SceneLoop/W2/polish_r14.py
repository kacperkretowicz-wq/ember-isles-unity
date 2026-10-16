#!/usr/bin/env python3
"""Export the current generator to Polish; never mix r14 plans with r13 YAML.

This is a PIL/plan prediction, not an export from Unity. The unchanged saved
scene and its procedural core fence must still be tested by the coordinator.
"""
import argparse
from dataclasses import asdict
import json
from pathlib import Path
import subprocess
import sys
from PIL import Image
from prepare import ROOT, DATA, read, project, center, sha


def export(out,tool_root):
    sys.path.insert(0,str(tool_root))
    from Tools.Polish.data import load_scene,Camera
    p=read(DATA/'w2.plan.json');b=read(DATA/'build.json')
    l,t,r,bottom=p['definicja_kadru']['granice_rzutowane_XY_u']
    camera=Camera(((l+r)/2,-(t+bottom)/2),(bottom-t)/2,1080,2340,'immutable W2 phone from plan')
    scene=load_scene(ROOT,DATA/'w2.plan.json',DATA/'w2.registry.json',camera,build_path=DATA/'build.json')
    scene['camera']=asdict(camera)
    records={o['id']:o for o in p['layout_ogrodu']['obiekty']}
    for o in scene['objects']:
        record=records[o['id']];spec=b['shadows'].get(o.get('registry_id'))
        o['source']='r14 generator prediction; not serialized Unity scene'
        if not spec or not o.get('sprite'):continue
        x,y=project(record.get('stopy',center(record)));cx,cy=spec['center'];sw,sh=spec['size_u']
        path=ROOT/spec['asset'];w,h=Image.open(path).size
        o['shadow']={'center':[x+cx,y+cy],'active':True,'asset':str(path),
            'contact':[x+spec['contact'][0],y+spec['contact'][1]],
            'bounds':[x+cx-sw/2,y+cy-sh/2,x+cx+sw/2,y+cy+sh/2],
            'matrix':[[sw/w,0,x+cx-sw/2],[0,-sh/h,y+cy+sh/2],[0,0,1]],
            'source':'generator shadow mask and predicted transform'}
    scene['warnings'].extend(['PIL/plan r14 only. No new Unity render, scene, prefab or LayoutValidator execution.',
        'Procedural core fence meshes are not exported; the core and YAML are hash protected.'])
    out.mkdir(parents=True,exist_ok=True)
    path=out/'r14-polish-input.json';path.write_text(json.dumps(scene,ensure_ascii=False,indent=2)+'\n')
    return path


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path)
    parser.add_argument('--render',required=True,type=Path)
    parser.add_argument('--tool-root',type=Path,default=Path('/workspace/wt-narzedzia'))
    args=parser.parse_args();path=export(args.out,args.tool_root)
    subprocess.run([sys.executable,str(args.tool_root/'Tools/Polish/polish.py'),'--scene','W2',
        '--data',str(path),'--render',str(args.render),'--out',str(args.out/'polerka-r14-plan'),
        '--reference',str(ROOT/'Docs/Plan/Referencje/T52/07-owner-ref.jpg'),
        '--reference',str(ROOT/'ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg'),
        '--source-note','r14: spójne dane generatora i PIL. Prognoza, bez Unity. R13 YAML celowo osobno.'],check=True)


if __name__=='__main__':main()
