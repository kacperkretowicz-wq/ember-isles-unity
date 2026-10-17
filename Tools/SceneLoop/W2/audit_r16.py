#!/usr/bin/env python3
"""Reviewable r16 PIL prediction, beside historical Unity r15c and repo art."""
import argparse
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from prepare import ROOT, DATA, read, write
from preview import preview
from quality_r16 import measure

REGIONS={'laka-N':(280,15,690,295),'laka-S':(285,1820,740,2125),
         'targ':(55,735,515,1030),'srodek-N':(290,520,740,735),
         'srodek-S':(325,1435,650,1820),'dol-mapy':(365,2125,690,2340),
         'rdzen':(100,990,995,1380),'zbiory-N':(285,510,490,660),
         'zbiory-S':(430,2090,660,2285),'miedza-N':(540,35,740,180),'staw-N':(310,355,670,620),'staw-S':(525,1570,900,1865),'pasieka':(540,1460,880,1650)}
REFS=['ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif',
      'Docs/Plan/Referencje/T52/07-owner-ref.jpg',
      'Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06/after-stragan.png']


def run(out):
    out.mkdir(parents=True,exist_ok=True);preview(out/'podglad-PIL.png')
    before=Image.open('/workspace/koordynacja/review/w2-budowa/odbior-r15c/telefon.png').convert('RGB')
    after=Image.open(out/'podglad-PIL-bez-nakladki.png').convert('RGB')
    after.resize((360,780),Image.Resampling.LANCZOS).save(out/'telefon-360-PIL.png')
    font=ImageFont.truetype(str(ROOT/'Assets/Fonts/Baloo2-Bold.ttf'),22)
    for name,rect in REGIONS.items():
        for zoom in (2,3):
            size=((rect[2]-rect[0])*zoom,(rect[3]-rect[1])*zoom)
            a=before.crop(rect).resize(size);b=after.crop(rect).resize(size)
            im=Image.new('RGB',(size[0]*2+16,size[1]+42),'#fcf0d8');d=ImageDraw.Draw(im)
            im.paste(a,(0,42));im.paste(b,(size[0]+16,42))
            d.text((10,5),'PRZED r15c — Unity (historia)',font=font,fill='#5c3d2e')
            d.text((size[0]+26,5),'PO r16 — PIL, bez Unity',font=font,fill='#5c3d2e')
            im.save(out/f'compare-{name}-{zoom}x.png')
    for i,path in enumerate(REFS,1):
        ref=Image.open(ROOT/path).convert('RGB');ref.thumbnail((900,1500));phone=after.copy();phone.thumbnail((900,1500))
        im=Image.new('RGB',(phone.width+ref.width+20,1540),'#fcf0d8');d=ImageDraw.Draw(im)
        im.paste(phone,(0,40));im.paste(ref,(phone.width+20,40))
        d.text((8,5),'r16 — PIL, bez Unity',font=font,fill='#5c3d2e')
        d.text((phone.width+28,5),'Wzorzec repo',font=font,fill='#5c3d2e');im.save(out/f'compare-ref-{i:02}.png')
    findings,metrics=measure(read(DATA/'w2.plan.json'),read(DATA/'w2.registry.json'))
    write(out/'naturalnosc.json',{'pass':not findings,'FAIL':len(findings),'findings':findings,'metrics':metrics})
    write(out/'pochodzenie-kadrow.json',{'before':'odbior-r15c/telefon.png; historical Unity',
        'after':'current plan PIL prediction; not Unity','regions':REGIONS,'zooms':[2,3],'references':REFS})


if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('out',type=Path);run(p.parse_args().out)
