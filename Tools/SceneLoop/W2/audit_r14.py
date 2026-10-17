#!/usr/bin/env python3
"""Phone crops at exact 2x/3x; historical Unity r13 vs current PIL r14."""
import argparse
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from prepare import ROOT,write
from preview import preview

REGIONS={'laka-polnoc':(330,25,615,255),'laka-poludnie':(330,1850,690,2090),
    'las-zachod':(0,240,285,635),'las-wschod':(790,1450,1080,1880),
    'targ':(45,745,490,1015),'polana-polnoc':(530,270,725,435),
    'polana-poludnie':(440,1370,690,1565),'staw-polnoc':(300,365,610,565),
    'staw-poludnie':(540,1625,840,1850),'rdzen':(110,1005,965,1395)}


def run(out,iteration=4):
    out.mkdir(parents=True,exist_ok=True);stem=f'iteracja-{iteration}-pil';preview(out/(stem+'.png'))
    before=Image.open('/workspace/koordynacja/review/w2-budowa/odbior-r13/telefon.png').convert('RGB')
    after=Image.open(out/(stem+'-bez-nakladki.png')).convert('RGB')
    font=ImageFont.truetype(str(ROOT/'Assets/Fonts/Baloo2-Bold.ttf'),22)
    for name,rect in REGIONS.items():
        for zoom in (2,3):
            size=((rect[2]-rect[0])*zoom,(rect[3]-rect[1])*zoom)
            a=before.crop(rect).resize(size);b=after.crop(rect).resize(size)
            a.save(out/f'przed-{name}-{zoom}x.png');b.save(out/f'po-{name}-{zoom}x.png')
            im=Image.new('RGB',(size[0]*2+16,size[1]+42),'#fcf0d8');d=ImageDraw.Draw(im)
            im.paste(a,(0,42));im.paste(b,(size[0]+16,42))
            d.text((10,5),'PRZED r13 — Unity (historia)',font=font,fill='#5c3d2e')
            d.text((size[0]+26,5),'PO r14 — PIL, bez Unity',font=font,fill='#5c3d2e')
            im.save(out/f'compare-r14-{name}-{zoom}x.png')
    refs=['ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif',
          'Docs/Plan/Referencje/T52/07-owner-ref.jpg',
          'Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/after-stragan.png']
    for i,path in enumerate(refs,1):
        ref=Image.open(ROOT/path).convert('RGB');ref.thumbnail((900,1500));phone=after.copy();phone.thumbnail((900,1500))
        im=Image.new('RGB',(phone.width+ref.width+20,1540),'#fcf0d8');d=ImageDraw.Draw(im)
        im.paste(phone,(0,40));im.paste(ref,(phone.width+20,40))
        d.text((8,5),'r14 — PIL, bez Unity',font=font,fill='#5c3d2e')
        d.text((phone.width+28,5),'Wzorzec repo',font=font,fill='#5c3d2e');im.save(out/f'compare-ref-r14-{i:02}.png')
    write(out/'kadry-r14.json',{'before':'historical Unity r13','after':'r14 PIL only','regions':REGIONS,'zoom':[2,3],'references':refs})


if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('out',type=Path);p.add_argument('--iteration',type=int,default=4);a=p.parse_args();run(a.out,a.iteration)
