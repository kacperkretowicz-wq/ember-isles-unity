#!/usr/bin/env python3
"""Comparable 3x crops of historical Unity r12c and the explicitly offline r13.

This generates evidence only; it never starts an Editor or claims Unity PASS.
"""
import argparse
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from prepare import read,write,DATA,ROOT,center,project,visual_box
from preview import preview

REGIONS={'targ':(65,725,510,1005),'sad':(330,610,775,965),'laka-polnoc':(280,0,685,285),
    'staw-polnoc':(310,365,655,635),'las-prawy':(795,300,1080,720),
    'rdzen':(110,1005,965,1395),'polana':(290,1375,765,1540),
    'staw-poludnie':(505,1610,880,1855),'laka-poludnie':(245,1680,705,2115)}


def run(out,before):
    out.mkdir(parents=True,exist_ok=True);preview(out/'po-pil.png')
    a=Image.open(before/'telefon.png').convert('RGB');b=Image.open(out/'po-pil-bez-nakladki.png').convert('RGB')
    font=ImageFont.truetype(str(ROOT/'Assets/Fonts/Baloo2-Bold.ttf'),24)
    for name,rect in REGIONS.items():
        aa=a.crop(rect).resize(((rect[2]-rect[0])*3,(rect[3]-rect[1])*3))
        bb=b.crop(rect).resize(aa.size)
        aa.save(out/f'przed-{name}-3x.png');bb.save(out/f'po-{name}-3x.png')
        im=Image.new('RGB',(aa.width*2+16,aa.height+45),'#fcf0d8');d=ImageDraw.Draw(im)
        im.paste(aa,(0,45));im.paste(bb,(aa.width+16,45))
        d.text((10,5),'PRZED: r12c, historyczny render Unity',font=font,fill='#5c3d2e')
        d.text((aa.width+26,5),'PO: r13, projekcja PIL — bez Unity',font=font,fill='#5c3d2e')
        im.save(out/f'compare-r13-{name}-3x.png')
    # Honest reference comparisons: no crops/palette from non-repo copies.
    refs=[ROOT/'ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif',
          ROOT/'ArtDirection/References/ui_kawaii_dialogue_1791276325973.jpg',
          ROOT/'Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/after-stragan.png']
    for i,p in enumerate(refs,1):
        ref=Image.open(p).convert('RGB');ref.thumbnail((900,1500));phone=b.copy();phone.thumbnail((900,1500))
        im=Image.new('RGB',(phone.width+ref.width+20,1540),'#fcf0d8');im.paste(phone,(0,40));im.paste(ref,(phone.width+20,40))
        d=ImageDraw.Draw(im);d.text((8,5),'r13 — PIL, nie Unity',font=font,fill='#5c3d2e');d.text((phone.width+28,5),'Referencja z repo',font=font,fill='#5c3d2e')
        im.save(out/f'compare-ref-{i:02}.png')
    p=read(DATA/'w2.plan.json');r=read(DATA/'w2.registry.json');reg={e['id']:e for e in r['assety']}
    left,top,right,_=p['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(right-left)
    records=[]
    for o in p['layout_ogrodu']['obiekty']:
        if o.get('strefa'):
            x,y=project(center(o));records.append({'id':o['id'],'zone':o['strefa'],'role':o.get('rola_slotu'),
                'tile':list(center(o)),'phone_px':[(x-left)*k,(-y-top)*k],
                'alpha_world':visual_box(o,reg) if o.get('rejestr') in reg else None})
    write(out/'kadry-r13.json',{'before':'historyczny render Unity r12c','after':'PIL, bez Unity','zoom':3,'regions':REGIONS,'objects':records})

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('out',type=Path);p.add_argument('--before',type=Path,default=Path('/workspace/koordynacja/review/w2-budowa/odbior-r12c'));a=p.parse_args();run(a.out,a.before)
