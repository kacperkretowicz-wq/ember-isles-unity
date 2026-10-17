#!/usr/bin/env python3
"""Review projection from ORIGINAL sprites and the r8 contract. NOT a Unity render.

Uses managed preflight camera geometry, continuous ground, path UVs, measured
basal alpha contact and Y order. Engine filtering, lighting and UI remain unverified.
"""
import argparse
import importlib.util
import json
import math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('grounding',ROOT/'Tools/SceneLoop/grounding-r8.py');g=importlib.util.module_from_spec(spec);spec.loader.exec_module(g)
FONT='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'

def project(out,plan_path=None,registry_path=None,reference=None,label='r8',meadow=None):
    p=json.loads((plan_path or ROOT/'Tools/SceneLoop/Composition/w1-r8.plan.json').read_text());r=json.loads((registry_path or ROOT/'Tools/SceneLoop/Composition/w1-r8.registry.json').read_text());entries={e['id']:e for e in r['assety']};obs=p['layout_ogrodu']['obiekty']
    proof=json.loads((out/'compile/preflight.json').read_text());byid={o['Id']:o for o in proof['objects']};cached={}
    raw_segments=[]
    for path in p['layout_ogrodu']['sciezki']:
        if path.get('od_zakupu',0)>0:continue
        for a,b in zip(path['punkty'],path['punkty'][1:]):raw_segments.append((tuple(a),tuple(b),path['szerokosc_kafelki']))
    raw_segments.extend([((0,10.5),(-3,10.5),1),((14.5,0),(14.5,-3),1),((20,8.5),(23,8.5),1),((13.5,20),(13.5,23),1)])
    ends={v for a,b,w in raw_segments for v in [a,b]}
    for a,b,w in raw_segments:
        for c,d,v in raw_segments:
            if a[0]==b[0] and c[1]==d[1] and min(a[1],b[1])<=c[1]<=max(a[1],b[1]) and min(c[0],d[0])<=a[0]<=max(c[0],d[0]):ends.add((a[0],c[1]))
    segments=[]
    for a,b,w in raw_segments:
        length=math.dist(a,b);vx=(b[0]-a[0])/length;vy=(b[1]-a[1])/length
        ts=sorted({(x-a[0])*vx+(y-a[1])*vy for x,y in ends if abs((x-a[0])*vy-(y-a[1])*vx)<1e-6 and -1e-6<=(x-a[0])*vx+(y-a[1])*vy<=length+1e-6})
        for t,v in zip(ts,ts[1:]):segments.append(((a[0]+vx*t,a[1]+vy*t),(a[0]+vx*v,a[1]+vy*v),w))
    degree={v:sum(v==a or v==b for a,b,w in segments) for v in {v for a,b,w in segments for v in [a,b]}}
    grass=entries['trawa']['styl'];inside=np.array(Image.new('RGB',(1,1),grass['kolor']))[0,0];outside=np.array(Image.new('RGB',(1,1),grass['kolor_poza']))[0,0]
    for name,W,H,cx,cy,size in [('w1-start',1080,2340,*proof['center'],proof['size']),('w1-dzialka',1800,1200,0,-6.5,8),('w1-calosc',1080,2340,0,-6.5,23*2340/1080/2)]:
        pp=H/(2*size)
        def screen(wx,wy):return ((wx-cx)*pp+W/2,(cy-wy)*pp+H/2)
        def grid(x,y):return screen((x-y)/2,-(x+y)*.325)
        yy,xx=np.mgrid[0:H,0:W];wx=(xx+.5-W/2)/pp+cx;wy=cy-(yy+.5-H/2)/pp;gx=wx-wy/.65;gy=-wx-wy/.65
        tx=np.clip(np.rint((wx/30+.5)*1023),0,1023).astype(np.int64);ty=np.clip(np.rint(((wy+8.45)/22+.5)*767),0,767).astype(np.int64)
        ux=(tx/1023-.5)*30;uy=(ty/767-.5)*22-8.45
        n=np.sin(ux*.83+np.sin(uy*.54))*np.cos(uy*.77+ux*.31);delta=np.rint(n*4)
        seed=(tx.astype(np.uint32)*np.uint32(374761393)+ty.astype(np.uint32)*np.uint32(668265263));seed=(seed^(seed>>13))*np.uint32(1274126177)
        tuft=np.where((seed%521<3)&(tx%3==0),-5,0)
        colors=np.where(((gx>=0)&(gx<=20)&(gy>=0)&(gy<=20))[:,:,None],inside,outside).astype(np.float32)
        if meadow:
            raster=np.array(Image.open(meadow).convert('RGB'));mh,mw=raster.shape[:2]
            sx=np.clip(np.rint((wx/30+.5)*(mw-1)),0,mw-1).astype(int)
            sy=np.clip(np.rint((.5-(wy+8.45)/22)*(mh-1)),0,mh-1).astype(int)
            covered=(np.abs(wx)<=15)&(np.abs(wy+8.45)<=11)
            colors=np.where(covered[:,:,None],raster[sy,sx],colors)
        else: colors+=delta[:,:,None]*np.array([1,1,.6])+tuft[:,:,None]
        im=Image.fromarray(np.uint8(np.clip(colors,0,255))).convert('RGBA')
        draw=ImageDraw.Draw(im)
        # Ground marks (procedural reserved places).
        for o in obs:
            if o.get('stan')!='zamkniete':continue
            if entries['fundament']['styl'].get('prezentacja')=='niewidoczna':continue
            x,y,w,h=[o[k] for k in ['x','y','w','h']];corners=[(x,y),(x+w,y),(x+w,y+h),(x,y+h)]
            draw.polygon([grid(*a) for a in corners],fill='#D6C99E' if o['id']=='G03' else '#C4D696')
            for a,b in zip(corners,corners[1:]+corners[:1]):
                length=math.dist(a,b)
                for t in np.arange(0,length,.60):
                    t1=min(length,t+.35);draw.line([grid(a[0]+(b[0]-a[0])*v/length,a[1]+(b[1]-a[1])*v/length) for v in [t,t1]],fill='#9C7A50',width=max(1,round(.045*pp)))
        distance=np.full((H,W),1e6,dtype=np.float32)
        for a,b,w in segments:
            length=math.dist(a,b);ux=(b[0]-a[0])/length;uy=(b[1]-a[1])/length;dx=gx-a[0];dy=gy-a[1];t=dx*ux+dy*uy;v=np.abs(-dx*uy+dy*ux);hw=w/2
            d=np.maximum(v-hw,np.maximum(-(hw if degree[a]>1 else 0)-t,t-length-(hw if degree[b]>1 else 0)))
            np.minimum(distance,d,out=distance)
        stone=np.array(Image.open(ROOT/'Assets/ImportedEmber/stone.png').convert('RGBA'));sh,sw=stone.shape[:2]
        # Unity reads source texture pixels bottom-up.
        sx=np.int32(np.mod(gx/2.4,1)*sw)%sw;sy=sh-1-np.int32(np.mod(gy/2.4,1)*sh)%sh;path=stone[sy,sx].copy();path[:,:,3]=np.uint8(np.clip((.016-distance)/.024,0,1)*255)
        im.alpha_composite(Image.fromarray(path))
        def sprite(e):
            if e['id'] not in cached:
                a=Image.open(ROOT/e['sprite']).convert('RGBA');alpha,pad=g.contact_mask(e,entries);rgba=np.zeros((*alpha.shape,4),dtype=np.uint8);rgba[:,:,:3]=[66,71,38];rgba[:,:,3]=np.uint8(np.flipud(alpha)*e['kontakt_r8']['alfa']*255);cached[e['id']]=(a,Image.fromarray(rgba),pad)
            return cached[e['id']]
        def paste(src,at):im.alpha_composite(src,(round(at[0]),round(at[1])))
        # All basal shadows on the same ground plane.
        for o in obs:
            if o['id'] not in byid:continue
            q=byid[o['id']];e=entries.get(q.get('RegistryId'))
            if not e or not e.get('sprite'):continue
            a,shadow,pad=sprite(e);upp=g.units(e,entries);scale=upp*pp;x,y=screen(*q['anchor']);w,h=e['rozmiar_px'];sw0,sh0=shadow.size
            shadow=shadow.resize((max(1,round(sw0*scale)),max(1,round(sh0*scale))),Image.Resampling.BILINEAR)
            paste(shadow,(x-(e['pivot'][0]*w+pad)*scale,y-((1-e['pivot'][1])*h+pad)*scale))
        layers=[]
        def standing_line(a,b,color,width,foot):layers.append((foot,'line',(a,b,color,width)))
        def post(x,y,h=.24):
            wx0,wy0=(x-y)/2,-(x+y)*.325;sx,sy=screen(wx0,wy0)
            d=ImageDraw.Draw(im);d.ellipse((sx-.04*pp,sy-.025*pp,sx+.06*pp,sy+.025*pp),fill='#879664')
            standing_line((sx,sy),(sx,sy-h*pp),'#5C3D2E',max(1,round(.07*pp)),wy0)
            standing_line((sx,sy-.01*pp),(sx,sy-h*pp),'#AD7B4C',max(1,round(.045*pp)),wy0-.00001)
        for a,b in [((0,0),(20,0)),((20,0),(20,20)),((20,20),(0,20)),((0,20),(0,0))]:
            for t in range(20):
                x=a[0]+(b[0]-a[0])*t/20;y=a[1]+(b[1]-a[1])*t/20
                nx=a[0]+(b[0]-a[0])*(t+1)/20;ny=a[1]+(b[1]-a[1])*(t+1)/20
                if (y==0 and 14<=x<15) or (x==0 and 10<=y<11) or (x==20 and 8<=y<9) or (y==20 and 13<=x<14):continue
                post(x,y,.31);ax,ay=grid(x,y);bx,by=grid(nx,ny);foot=-max(x+y,nx+ny)*.325
                for h in [.13,.24]:standing_line((ax,ay-h*pp),(bx,by-h*pp),'#AD7B4C',max(1,round(.025*pp)),foot)
        for o in obs:
            if o.get('stan')=='zamkniete' and entries['fundament']['styl'].get('prezentacja')!='niewidoczna':
                for a in [(o['x'],o['y']),(o['x']+o['w'],o['y']),(o['x']+o['w'],o['y']+o['h']),(o['x'],o['y']+o['h'])]:post(*a,.18)
            if o['id'] not in byid:continue
            q=byid[o['id']];e=entries.get(q.get('RegistryId'))
            if not e or not e.get('sprite'):continue
            foot=q['anchor'][1]+(e['kontakt_r8']['dol_px']-e['pivot'][1]*e['rozmiar_px'][1])*g.units(e,entries)
            layers.append((foot,'sprite',(o,q,e)))
        for foot,kind,data in sorted(layers,key=lambda v:-v[0]):
            if kind=='line':a,b,col,width=data;ImageDraw.Draw(im).line((a,b),fill=col,width=width);continue
            o,q,e=data;upp=g.units(e,entries);scale=upp*pp;x,y=screen(*q['anchor'])
            if o['typ']=='grzadka':
                soil=entries['grzadka-ziemia'];src=Image.open(ROOT/soil['sprite']).convert('RGBA');src=src.resize((max(1,round(src.width*scale)),max(1,round(src.height*scale))),Image.Resampling.LANCZOS);paste(src,(x-soil['pivot'][0]*soil['rozmiar_px'][0]*scale,y-(1-soil['pivot'][1])*soil['rozmiar_px'][1]*scale))
            src=sprite(e)[0];src=src.resize((max(1,round(src.width*scale)),max(1,round(src.height*scale))),Image.Resampling.LANCZOS);paste(src,(x-e['pivot'][0]*e['rozmiar_px'][0]*scale,y-(1-e['pivot'][1])*e['rozmiar_px'][1]*scale))
        draw=ImageDraw.Draw(im);draw.rectangle((0,0,W,44),fill='#734a32');draw.text((12,9),f'PROJEKCJA OFFLINE W1-{label} — NIE RENDER UNITY',font=ImageFont.truetype(FONT,19),fill='white')
        after=out/'po';after.mkdir(exist_ok=True);im.convert('RGB').save(after/(name+'.png'))
        # Preserve all quadrants at 2x, for inspection of every frame.
        for j,box in enumerate([(0,44,W//2,H//2),(W//2,44,W,H//2),(0,H//2,W//2,H),(W//2,H//2,W,H)],1):
            im.crop(box).resize(((box[2]-box[0])*2,(box[3]-box[1])*2)).convert('RGB').save(after/f'{name}-zoom2-{j}.png')
        before=Image.open((reference or out.parent/'odbior/po-merge-2000/final')/(name+'.png')).convert('RGB');comparison=Image.new('RGB',(W*2,H+45),'#faf2dc');comparison.paste(before,(0,45));comparison.paste(im.convert('RGB'),(W,45));dd=ImageDraw.Draw(comparison);dd.text((15,10),'PRZED: zachowany render Unity',font=ImageFont.truetype(FONT,20),fill='#5c3d2e');dd.text((W+15,10),f'PO: projekcja {label}, Unity nieuruchomione',font=ImageFont.truetype(FONT,20),fill='#5c3d2e');comparison.save(out/f'compare-{name}-{label}.png')
        print('Projected',name)

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--out',required=True)
    for key in ['plan','registry','reference','meadow']:cli.add_argument('--'+key,type=Path)
    cli.add_argument('--label',default='r8');args=cli.parse_args()
    project(Path(args.out),args.plan,args.registry,args.reference,args.label,args.meadow)
