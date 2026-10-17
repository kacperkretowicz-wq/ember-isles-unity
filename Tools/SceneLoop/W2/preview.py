#!/usr/bin/env python3
"""PIL projection for reviewing data, explicitly NOT a Unity acceptance render."""
import argparse
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFont
from prepare import ROOT, DATA, read, project, center, write, visual_box


def projection(whole=False):
    p=read(DATA/'w2.plan.json');r=read(DATA/'w2.registry.json');m=read(DATA/'build.json')
    objects=p['layout_ogrodu']['obiekty'];reg={e['id']:e for e in r['assety']}
    levels=read(DATA/'level-numbers.json')['levels']
    lots={o['id']:o for o in objects if o['typ']=='odblokowanie'}
    bounds=p['definicja_kadru']['granice_rzutowane_XY_u'];left,ytop,right,ybottom=bounds
    if whole:
        boxes=[visual_box(o,reg) for o in objects if o.get('rejestr') in reg and o.get('rysuj',True) and o['typ']!='roslina']
        points=[project(q) for o in lots.values() for q in o['wielokat']]
        x0=min([b[0] for b in boxes]+[p[0] for p in points]);x1=max([b[2] for b in boxes]+[p[0] for p in points])
        y0=min([b[1] for b in boxes]+[p[1] for p in points]);y1=max([b[3] for b in boxes]+[p[1] for p in points])
        hh=max((y1-y0)/2,(x1-x0)/(2*1080/2340))+1.2;hw=hh*1080/2340
        cx,cy=(x0+x1)/2,(y0+y1)/2;left,ytop,right,ybottom=cx-hw,-cy-hh,cx+hw,-cy+hh
    k=1080/(right-left)
    def xy(w):return ((w[0]-left)*k,(-w[1]-ytop)*k)
    image=Image.new('RGBA',(1080,2340),(172,210,118,255));d=ImageDraw.Draw(image)
    coverage=Image.new('L',image.size)
    def occupy(im,x,y):
        clip=(max(0,x),max(0,y),min(1080,x+im.width),min(2340,y+im.height))
        if clip[2]<=clip[0] or clip[3]<=clip[1]:return
        alpha=im.getchannel('A').crop((clip[0]-x,clip[1]-y,clip[2]-x,clip[3]-y))
        coverage.paste(ImageChops.lighter(coverage.crop(clip),alpha),clip)
    def stamp(path,pos,size,target=image):
        im=Image.open(ROOT/path).convert('RGBA').resize((max(1,round(size[0]*k)),max(1,round(size[1]*k))),Image.Resampling.LANCZOS)
        px,py=xy(pos);box=(round(px-im.width/2),round(py-im.height/2))
        target.alpha_composite(im,box)
        occupy(im,*box)
    if 'ground' in m:
        g=m['ground'];stamp(g['asset'],g['center'],g['size_u'])
        coverage=Image.new('L',image.size)  # Ground is never occupied.
    d=ImageDraw.Draw(image)
    for lot in [o for o in objects if o['typ']=='odblokowanie']:
        polygon=[xy(project(q)) for q in lot['wielokat']]
        d.polygon(polygon,fill='#91B16C');d.line(polygon,fill='#6B8051',width=2)
    road=m['roads'];stamp(road['asset'],road['center'],road['size_u'])
    visible=[o for o in objects if o['typ'] not in ('granica','odblokowanie','roslina') and o.get('rysuj',True)]
    for o in visible:
        e=reg[o['rejestr']];s=m['shadows'][e['id']];anchor=project(o.get('stopy',center(o)))
        im=Image.open(ROOT/s['asset']).getchannel('A').resize((max(1,round(s['size_u'][0]*k)),max(1,round(s['size_u'][1]*k))),Image.Resampling.LANCZOS)
        px,py=xy((anchor[0]+s['center'][0],anchor[1]+s['center'][1]));x,y=round(px-im.width/2),round(py-im.height/2)
        clip=(max(0,x),max(0,y),min(1080,x+im.width),min(2340,y+im.height))
        if clip[2]<=clip[0] or clip[3]<=clip[1]:continue
        mask=im.crop((clip[0]-x,clip[1]-y,clip[2]-x,clip[3]-y))
        crop=image.crop(clip);factor=Image.new('RGBA',crop.size,(161,158,176,255))
        dark=ImageChops.multiply(crop,factor);image.paste(Image.composite(dark,crop,mask),clip)
    # Static depth mirrors the runtime SortingGroup base; alpha canvas is aligned
    # from registry pivots, without changing source importer metadata.
    for o in sorted(visible,key=lambda o:(-project(o.get('stopy',center(o)))[1],o['id'])):
        e=reg[o['rejestr']];x0,y0,x1,y1=e['alfa_px'];upp=e['skala']['wzgledem_domu']*4.4/(x1-x0+1)
        anchor=project(o.get('stopy',center(o)));ax,ay=xy(anchor)
        layers=o.get('warstwy_sprite')
        artwork=layers if layers else ([o['ziemia']] if o.get('ziemia') else [])+[e['sprite']]
        for path in artwork:
            src=Image.open(ROOT/path).convert('RGBA');w,h=src.size
            im=src.resize((max(1,round(w*upp*k)),max(1,round(h*upp*k))),Image.Resampling.LANCZOS)
            box=(round(ax-e['pivot'][0]*im.width),round(ay-(1-e['pivot'][1])*im.height))
            image.alpha_composite(im,box);occupy(im,*box)
        if o.get('rola_slotu') in ('tabliczka_lock_sign','tabliczka_targu'):
            number=levels[str(2 if o.get('rola_slotu')=='tabliczka_targu' else lots[o['parent']]['poziom_propozycja_W7'])]
            src=Image.open(ROOT/number['asset']).convert('RGBA')
            im=src.resize((max(1,round(src.width*upp*k)),max(1,round(src.height*upp*k))),Image.Resampling.LANCZOS)
            box=(round(ax-e['pivot'][0]*im.width),round(ay-(1-e['pivot'][1])*im.height))
            image.alpha_composite(im,box)  # Numerals never occupy grass in the measurement.
    return image,coverage


def density(coverage):
    occupied=sum(coverage.histogram()[16:]);empty=100*(1-occupied/(1080*2340))
    return {'method':'projekcja PIL; nie Unity','frame':[1080,2340],
        'empty_grass_pct':empty,'occupied_alpha_pixels':occupied,'pass':45<=empty<=60,
        'note':'Unia alf ≥16/255: bez cieni, tintów łąk, tekstu i proceduralnego płotu rdzenia. Stały kadr i zoom; cel 45–60%.'}


def preview(out):
    image,coverage=projection()
    out.parent.mkdir(parents=True,exist_ok=True)
    image.convert('RGB').save(out.with_name(out.stem+'-bez-nakladki.png'))
    whole,_=projection(whole=True);whole.convert('RGB').save(out.with_name(out.stem+'-calosc.png'))
    d=ImageDraw.Draw(image)
    font=ImageFont.truetype(str(ROOT/'Assets/Fonts/Baloo2-Bold.ttf'),20)
    d.rounded_rectangle((12,12,790,61),radius=10,fill='#FFF0CF',outline='#5C3D2E',width=2)
    d.text((24,20),'W2 • projekcja PIL danych • NIE render Unity',font=font,fill='#5C3D2E')
    out.parent.mkdir(parents=True,exist_ok=True);image.convert('RGB').save(out)
    write(out.with_suffix('.json'),density(coverage))
    coverage.save(out.with_name(out.stem+'-pokrycie.png'))
    print('PIL projection only:',out)


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);preview(parser.parse_args().out)
