#!/usr/bin/env python3
"""Independent close-view contact/terrain/road/fence/market lint; no Unity."""
import argparse
import csv
import json
import math
from pathlib import Path
from PIL import Image
from prepare import ROOT, DATA, center, project, visual_box, read, write
from layout_r12 import NATURE, ground_box, roads, overlap, box


def inspect(plan,registry,manifest):
    entries={e['id']:e for e in registry['assety']};objects=plan['layout_ogrodu']['obiekty']
    ids={o['id']:o for o in objects};rb=roads(plan,.02);findings=[]
    def fail(rule,o,detail):
        x,y=center(o);wx,wy=project((x,y))
        left,top,right,bottom=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(right-left)
        px,py=(wx-left)*k,(-wy-top)*k
        findings.append({'rule':rule,'id':o['id'],'xy':[x,y],'world':[wx,wy],
            'phone_px':[round(px,1),round(py,1)],'frame':f'{int(py//390)+1}-{int(px//360)+1}', 'detail':detail})
    bases={};supports={}
    for key,e in entries.items():
        if not e.get('sprite') or not e.get('do_sceny') or key=='stragan-archiwalny-r6':continue
        alpha=Image.open(ROOT/e['sprite']).convert('RGBA').getchannel('A')
        solid=alpha.point(lambda v:255 if v>=128 else 0).getbbox();w,h=alpha.size
        u=e['skala']['wzgledem_domu']*4.4/(e['alfa_px'][2]-e['alfa_px'][0]+1)
        bases[key]=(solid,h,u)
        if key in ('r7-asset-32','r7-asset-33'):
            xx=[round(w*.15),round(w*.85)]
            yy=[max(y for y in range(h) if alpha.getpixel((x,y))>=128) for x in xx]
            supports[key]=math.hypot((sum(xx)/2-e['pivot'][0]*w)*u,(sum(yy)/2-(1-e['pivot'][1])*h)*u)
    for o in objects:
        if o['typ'] in ('granica','odblokowanie','roslina') or not o.get('rysuj',True):continue
        e=entries[o['rejestr']];spec=manifest['shadows'].get(e['id'])
        if not spec:
            fail('brak_kontaktu',o,'Brak maski cienia');continue
        solid,h,u=bases[e['id']];bottom=(h-solid[3]-e['pivot'][1]*h)*u
        offset=abs(spec['contact'][1]-bottom)
        if offset>.035:fail('lewitacja_offset',o,f'Cień–dolna krawędź alfy: {offset:.4f} u > 0.035')
        a=Image.open(ROOT/spec['asset']).getchannel('A');cx,cy=spec['center'];sw,sh=spec['size_u'];x,y=spec['contact']
        px=round((x-cx+sw/2)/sw*a.width);py=round((cy+sh/2-y)/sh*a.height)
        if not (0<=px<a.width and 0<=py<a.height) or a.getpixel((px,py))<128:
            fail('brak_kontaktu',o,'Brak zwartej alfy cienia pod dolnym punktem podstawy')
        if o.get('rola_slotu') in NATURE or o.get('rola_slotu') in ('staw_ozdobny','kwiaty_targu','lawka_stawu','trzciny_stawu','kamien_stawu','wyposazenie_targu','sprzedawca_targu','towar_targu','nasiona_targu','rezerwa_targu'):
            gb=ground_box(o,entries)
            if any(overlap(gb,b) or overlap(box(o),b) for b in rb):fail('natura_na_drodze',o,'Kontakt lub podstawa przecina wstęgę drogi')
            for f in objects:
                if f.get('rola_slotu')=='plot_dzialki' and overlap(gb,box(f),.04):
                    fail('natura_w_plocie',o,f"Kontakt przecina płot {f['id']}")
        if o.get('rola_slotu')=='plot_dzialki':
            lot=ids[o['parent']];x,y=center(o)
            d=min(abs(y-lot['y']),abs(y-lot['y']-lot['h'])) if o['w']>o['h'] else min(abs(x-lot['x']),abs(x-lot['x']-lot['w']))
            if d>.001:fail('plot_poza_krawedzia',o,f'Oś płotu {d:.5f} kratki poza krawędzią')
            if supports.get(e['id'],math.inf)>.035:fail('plot_pivot',o,'Podpory ilustracji przesunięte względem osi przęsła')
        # The real rendered ground rectangle, not the camera or an imaginary map.
        if manifest.get('ground'):
            g=manifest['ground'];a,b,c,d=visual_box(o,entries);gx,gy=g['center'];gw,gh=g['size_u']
            if a<gx-gw/2 or c>gx+gw/2 or b<gy-gh/2 or d>gy+gh/2:
                fail('poza_terenem',o,'Widoczna alfa poza generowaną warstwą podłoża')
    nature=[o for o in objects if o.get('rola_slotu') in NATURE or o.get('rola_slotu') in ('staw_ozdobny','kwiaty_targu','lawka_stawu','trzciny_stawu','kamien_stawu','wyposazenie_targu','sprzedawca_targu','towar_targu','nasiona_targu','rezerwa_targu')]
    contacts=[ground_box(o,entries) for o in nature]
    for i,o in enumerate(nature):
        for j in range(i+1,len(nature)):
            if overlap(contacts[i],contacts[j]) or overlap(box(o),box(nature[j])):
                fail('nakladanie_podstaw',o,'Wspólny kontakt/podstawa z '+nature[j]['id'])
    market=plan.get('strefa_targu');stall=ids['S'];bad=[]
    if not market:bad.append('brak strefy')
    else:
        poly=market.get('wielokat',[])
        if len(poly)<4 or (max(q[0] for q in poly)-min(q[0] for q in poly))*(max(q[1] for q in poly)-min(q[1] for q in poly))<25:bad.append('plac za mały')
        if not market.get('zablokowana_od_startu') or market.get('poziom')!=2:bad.append('blokada/poziom')
        if not any(p['id']==market.get('dojscie') and math.dist(p['punkty'][-1],stall['klient'])<.01 for p in plan['layout_ogrodu']['sciezki']):bad.append('brak dojścia do klienta')
        sign=ids.get(market.get('tabliczka'))
        if not sign or sign.get('parent')!='S' or not sign.get('zablokowany'):bad.append('brak kłódki')
    if stall.get('od_poziomu')!=2 or not stall.get('zablokowany') or stall.get('dostepny_w_starcie'):bad.append('stragan dostępny od startu')
    if bad:fail('targ',stall,', '.join(bad))
    return findings


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);parser.add_argument('--before',type=Path)
    args=parser.parse_args();base=args.before or ROOT
    p=read(base/'Tools/SceneLoop/W2/Composition/w2.plan.json');r=read(base/'Tools/SceneLoop/W2/Composition/w2.registry.json');m=read(base/'Tools/SceneLoop/W2/Composition/build.json')
    # Historical shadow PNGs are copied under before/; use their actual pixels.
    if args.before:
        for v in m['shadows'].values():v['asset']=str(args.before/v['asset'])
    f=inspect(p,r,m);write(args.out,{'method':'offline alpha/geometry lint; not Unity','pass':not f,'FAIL':len(f),'findings':f})
    with args.out.with_suffix('.csv').open('w') as file:
        w=csv.DictWriter(file,fieldnames=['rule','id','xy','world','phone_px','frame','detail']);w.writeheader();w.writerows(f)
    print(len(f),'FAIL',args.out)
    return bool(f)

if __name__=='__main__':raise SystemExit(main())
