#!/usr/bin/env python3
"""Reproducible 3x grid, full-map preview and coordinate inventory. No Unity."""
import argparse
from collections import Counter,defaultdict
from pathlib import Path
from PIL import Image,ImageDraw
from prepare import DATA,read,write
from preview import projection,preview
from quality_r12 import inspect


def grid(out,phase,name,source):
    im=Image.open(source).convert('RGB');w,h=im.size
    for row in range(6):
        sheet=Image.new('RGB',(2160,3560),'#fff0cf');d=ImageDraw.Draw(sheet)
        d.text((10,12),f'R11 Unity / R12 PIL — {name}, rząd {row+1}, kadry 3x',fill='#5c3d2e')
        for col in range(3):
            box=(col*w//3,row*h//6,(col+1)*w//3,(row+1)*h//6)
            crop=im.crop(box).resize(((box[2]-box[0])*3,(box[3]-box[1])*3),Image.Resampling.NEAREST)
            path=out/phase/name/f'{row+1}-{col+1}.png';path.parent.mkdir(parents=True,exist_ok=True);crop.save(path)
            if phase=='po':
                sheet.paste(Image.open(out/'przed'/name/path.name),(0,50+col*1170))
                sheet.paste(crop,(1080,50+col*1170))
        if phase=='po':sheet.save(out/f'compare-{name}-rzad-{row+1}.jpg',quality=93)


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);parser.add_argument('--r11',type=Path,required=True)
    args=parser.parse_args();out=args.out;out.mkdir(parents=True,exist_ok=True)
    for name in ('telefon','calosc'):grid(out,'przed',name,args.r11/(name+'.png'))
    preview(out/'po-PIL.png')
    for name,file in [('telefon','po-PIL-bez-nakladki.png'),('calosc','po-PIL-calosc.png')]:grid(out,'po',name,out/file)
    source=read(out/'przed-usterki.json');grouped=defaultdict(list)
    for f in source['findings']:grouped[f['id']].append(f)
    lines=['# R12 — inwentarz usterek wejścia r11','',
        'Wejście: rzeczywiste telefon.png i calosc.png z odbior-r11. Siatka 3×6, każde zbliżenie 3×. '
        'XY = kratki planu; piksele dotyczą telefonu 1080×2340. Kadry poza 1–6/1–3 są poza telefonem, ale są w Całości. '
        'Pomiary obrysów alfy są konserwatywną kontrolą kontaktu; ogląd kadrów potwierdza problem wspólnego owalu cienia i ciasnych kęp. '
        'Nie są to niezależne wizualne diagnozy: ten sam błąd generatora dotyczy wielu instancji.','',
        str(dict(Counter(f['rule'] for f in source['findings']))),'',
        '| ID | XY | piksele telefonu | kadr telefonu | znalezione problemy |','|---|---|---|---|---|']
    for name,findings in sorted(grouped.items()):
        f=findings[0];desc='; '.join(dict.fromkeys(x['rule']+': '+x['detail'] for x in findings))
        lines.append(f"| {name} | {f['xy'][0]:.3f}, {f['xy'][1]:.3f} | {f['phone_px']} | {f['frame']} | {desc} |")
    (out/'LISTA_OBIEKTOW.md').write_text('\n'.join(lines)+'\n')
    for name,box in [('rdzen',(170,1000,910,1390)),('targ',(40,770,430,1020)),('staw-polnoc',(310,350,650,620)),('staw-poludnie',(485,1610,825,1840))]:
        pair=Image.new('RGB',((box[2]-box[0])*6,(box[3]-box[1])*3+32),'#fff0cf');d=ImageDraw.Draw(pair)
        for path,x,label in [(args.r11/'telefon.png',0,'R11 Unity'),(out/'po-PIL-bez-nakladki.png',(box[2]-box[0])*3,'R12 PIL')]:
            a=Image.open(path).crop(box).resize(((box[2]-box[0])*3,(box[3]-box[1])*3));pair.paste(a,(x,32));d.text((x+8,8),label,fill='#5c3d2e')
        pair.save(out/f'compare-{name}.png')
    p=read(DATA/'w2.plan.json');r=read(DATA/'w2.registry.json');m=read(DATA/'build.json');findings=inspect(p,r,m)
    write(out/'po-lint.json',{'method':'offline alpha/geometry lint; not Unity','pass':not findings,'FAIL':len(findings),'findings':findings})
    print('36 before + 36 after zoom crops; 12 complete grid comparisons; coordinate inventory; no Unity')

if __name__=='__main__':main()
