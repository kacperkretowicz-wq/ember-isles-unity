#!/usr/bin/env python3
"""Offline alpha/base, terrain, neighbour and locked-market regression gate (no Unity)."""
import argparse
import copy
import importlib.util
import json
import math
from pathlib import Path
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Tools/SceneLoop/Composition'
_spec=importlib.util.spec_from_file_location('placement_r8',ROOT/'Tools/SceneLoop/placement-r8.py')
placement=importlib.util.module_from_spec(_spec);_spec.loader.exec_module(placement)

def units(e, entries):
    q=entries[e['skala']['jak_asset']] if 'jak_asset' in e['skala'] else e
    s=q['skala'];house=entries['dom'];b=house['alfa_px'];house_h=4.4*(b[3]-b[1]+1)/(b[2]-b[0]+1)
    return s['wzgledem_domu']*(house_h/(q['alfa_px'][3]-q['alfa_px'][1]+1) if s['wymiar']=='wysokosc' else 4.4/(q['alfa_px'][2]-q['alfa_px'][0]+1))

def contact_mask(e, entries):
    """Same pixel-space union, padding, SmoothStep and cast steps as W1GroundContact.Apply."""
    c=e['kontakt_r8'];upp=units(e,entries);pad=math.ceil(.18/upp);w,h=e['rozmiar_px'];alpha=np.zeros((h+2*pad,w+2*pad),dtype=np.float32)
    radius=c['promien_u']/upp;off=np.array(c['offset_u'])/upp;cast=np.array(c['rzut_u'])/upp
    for sx,sy in c['probki']:
        for t in range(5):
            x,y=np.array([sx+pad,sy+pad])+off+cast*t/4;rx=radius*(1+t*.1);ry=radius*.7
            x0=max(0,math.floor(x-rx));x1=min(alpha.shape[1],math.ceil(x+rx)+1)
            y0=max(0,math.floor(y-ry));y1=min(alpha.shape[0],math.ceil(y+ry)+1)
            if x1<=x0 or y1<=y0:continue
            yy,xx=np.mgrid[y0:y1,x0:x1];r=np.hypot((xx-x)/rx,(yy-y)/ry);v=np.clip((r-.35)/.65,0,1)
            a=(1-v*v*(3-2*v))*(1-t*.1)
            alpha[y0:y1,x0:x1]=np.maximum(alpha[y0:y1,x0:x1],a)
    return alpha,pad

def audit(plan, reg, pixels=True):
    entries={e['id']:e for e in reg['assety']};checks=[];cache={}
    def check(rule,id,ok,detail=''):checks.append(dict(rule=rule,id=id,pass_=bool(ok),detail=detail))
    flowers=[]
    for o in plan['layout_ogrodu']['obiekty']:
        if o.get('rysuj') is False or o.get('stan') in ['zamkniete','ukryta'] or o.get('osobny_sprite') is False:continue
        e=entries.get(o.get('rejestr')) or next((e for e in entries.values() if e.get('sprite')==o.get('asset') and o.get('asset')),None)
        if not e or not e.get('sprite'):continue
        c=e.get('kontakt_r8');id=o['id'];check('contact_present',id,bool(c) and bool(e.get('cien')))
        if not c:continue
        check('contact_offset',id,len(c.get('offset_u',[]))==2 and max(map(abs,c['offset_u']))<=.015)
        check('contact_opacity',id,.12<=c.get('alfa',0)<=.28 and .02<=c.get('promien_u',0)<=.06)
        check('cast_connected',id,len(c.get('rzut_u',[]))==2 and abs(c['rzut_u'][0])<=.08 and abs(c['rzut_u'][1])<=.06)
        check('ysort',id,e.get('ysort') is True)
        upp=units(e,entries);foot=(c['dol_px']-e['pivot'][1]*e['rozmiar_px'][1])*upp
        expected=0 if e['kotwica']=='stopy' else -sum(e['podstawa'])/4*.65
        check('ground_pivot',id,-.2<=foot-expected<=.12,round(foot-expected,5))
        check('terrain',id,o['x']>=0 and o['y']>=0 and o['x']+o['w']<=plan['layout_ogrodu']['w'] and o['y']+o['h']<=plan['layout_ogrodu']['h'])
        if pixels:
            if e['id'] not in cache:
                im=np.array(Image.open(ROOT/e['sprite']).convert('RGBA'));a=im[:,:,3]>=128
                bottoms=[[x,int(im.shape[0]-1-np.where(a[:,x])[0][-1])] for x in range(im.shape[1]) if a[:,x].any()]
                low=min(y for x,y in bottoms);expected_samples=[p for p in bottoms if p[1]<=low+c['pas_px']]
                exact=expected_samples==c['probki'] and low==c['dol_px']
                if c['probki'] and c.get('promien_u',0)>0:
                    mask,pad=contact_mask(e,entries)
                    hits=[mask[y+pad,x+pad]*c['alfa']>=.12 for x,y in expected_samples]
                    coverage=sum(hits)/len(hits)
                else:coverage=0
                cache[e['id']]=(exact,coverage)
            exact,coverage=cache[e['id']];check('source_alpha',id,exact);check('contact_coverage',id,coverage>=.98,coverage)
        if e.get('rodzina')=='kwietna':flowers.append((o,e))
    for i,(a,ae) in enumerate(flowers):
        for b,be in flowers[i+1:]:
            dist=math.hypot(a['x']+a['w']/2-b['x']-b['w']/2,a['y']+a['h']/2-b['y']-b['h']/2)
            dx=a['x']+a['w']/2-b['x']-b['w']/2;dy=a['y']+a['h']/2-b['y']-b['h']/2
            projected=math.hypot((dx-dy)/2,(dx+dy)*.325)
            visual_width=lambda e:(e['alfa_px'][2]-e['alfa_px'][0]+1)*units(e,entries)
            if dist<=2.6 or projected<=(visual_width(ae)+visual_width(be))/2+.6:check('neighbours',a['id']+'/'+b['id'],ae['sprite']!=be['sprite'])
    # Inspect opaque source silhouettes too: disjoint plan bases can still hide a pot.
    if pixels:
        masks=[]
        for o,e in flowers:
            a=Image.open(ROOT/e['sprite']).getchannel('A');scale=units(e,entries)*160
            a=a.resize((max(1,round(a.width*scale)),max(1,round(a.height*scale))))
            x=(o['x']+o['w']/2-o['y']-o['h']/2)/2;y=-(o['x']+o['w']/2+o['y']+o['h']/2)*.325
            at=(round(x*160-e['pivot'][0]*a.width),round(-y*160-(1-e['pivot'][1])*a.height))
            masks.append((o['id'],np.array(a)>128,at))
        for i,(id,a,(ax,ay)) in enumerate(masks):
            for jd,b,(bx,by) in masks[i+1:]:
                x0=max(ax,bx);y0=max(ay,by);x1=min(ax+a.shape[1],bx+b.shape[1]);y1=min(ay+a.shape[0],by+b.shape[0]);overlap=0
                if x1>x0 and y1>y0:overlap=int(np.sum(a[y0-ay:y1-ay,x0-ax:x1-ax]&b[y0-by:y1-by,x0-bx:x1-bx]))
                check('flower_silhouettes',id+'/'+jd,overlap<=4,overlap)
    if pixels:checks.extend(placement.audit(plan,reg,units))
    market=next(o for o in plan['layout_ogrodu']['obiekty'] if o['id']=='G03')
    check('locked_market','G03',market['stan']=='zamkniete' and market['typ']=='odblokowanie' and market['w']>=4 and market['w']*market['h']>=7 and not market.get('asset') and market.get('asset_po_otwarciu') and market['odblokowanie']['etap']=='wczesny_samouczek')
    check('market_lock','G03',any(o.get('rejestr')=='r8-klodka' and o.get('w_rezerwacji')=='G03' and o.get('rysuj') is not False for o in plan['layout_ogrodu']['obiekty']))
    return checks

def main():
    cli=argparse.ArgumentParser();cli.add_argument('--out',required=True)
    cli.add_argument('--plan',type=Path,default=BASE/'w1-r8.plan.json')
    cli.add_argument('--registry',type=Path,default=BASE/'w1-r8.registry.json')
    args=cli.parse_args();out=Path(args.out);out.mkdir(parents=True,exist_ok=True)
    plan=json.loads(args.plan.read_text());reg=json.loads(args.registry.read_text())
    checks=audit(plan,reg);(out/'grounding.json').write_text(json.dumps(checks,ensure_ascii=False,indent=2)+'\n')
    cases=[]
    for name,rid,key,value,rule in [
        ('shadow_x','w4-kwietnik','offset_u',[.4,0],'contact_offset'),('shadow_y','w4-kwietnik','offset_u',[0,.3],'contact_offset'),
        ('missing_shadow','w4-kwietnik','alfa',0,'contact_opacity'),('no_base','w4-kwietnik','probki',[],'contact_coverage'),
        ('cast_far','w4-kwietnik','rzut_u',[.7,-.3],'cast_connected')]:
        r=copy.deepcopy(reg);next(e for e in r['assety'] if e['id']==rid)['kontakt_r8'][key]=value
        cases.append(dict(name=name,caught=any(not c['pass_'] and c['rule']==rule for c in audit(plan,r))))
    for name in ['raised_pivot','outside_terrain','clone','ready_market','no_lock','missing_profile']:
        p=copy.deepcopy(plan);r=copy.deepcopy(reg);objects={o['id']:o for o in p['layout_ogrodu']['obiekty']};entries={e['id']:e for e in r['assety']}
        if name=='raised_pivot':entries['r8-laka-chlodna']['pivot'][1]-=.25;rule='ground_pivot'
        if name=='outside_terrain':objects['W403']['x']=-100;rule='terrain'
        if name=='clone':objects['W407']['rejestr']='w4-kwietnik';rule='neighbours'
        if name=='ready_market':objects['G03']['stan']='start';rule='locked_market'
        if name=='no_lock':objects['R8-targ-klodka']['rysuj']=False;rule='market_lock'
        if name=='missing_profile':entries['w4-kwietnik'].pop('kontakt_r8');rule='contact_present'
        cases.append(dict(name=name,caught=any(not c['pass_'] and c['rule']==rule for c in audit(p,r))))
    for name,id,xy,rule in [
        ('r8d_bed_on_raised_fence','W419',(16.14,18.02),'fence_clearance'),
        ('r8d_tree_on_fence','R7-gaj-dolny-01',(20.35,22.25),'fence_clearance'),
        ('fence_left','W419',(-.8,8),'fence_clearance'),
        ('fence_right','W419',(19,8),'fence_clearance'),
        ('fence_top','W419',(8,-.8),'fence_clearance'),
        ('canopy_over_stone_base','R7-gaj-dolny-01',(12.8,15.75),'canopy_bed_base')]:
        p=copy.deepcopy(plan);next(o for o in p['layout_ogrodu']['obiekty'] if o['id']==id).update(x=xy[0],y=xy[1])
        cases.append(dict(name=name,caught=any(not c['pass_'] and c['rule']==rule for c in placement.audit(p,reg,units))))
    (out/'grounding-regressions.json').write_text(json.dumps(cases,indent=2)+'\n')
    failed=[c for c in checks if not c['pass_']];print(f'Grounding/variety/market: {len(checks)-len(failed)} PASS / {len(failed)} FAIL; negative regressions: {sum(c["caught"] for c in cases)}/{len(cases)}')
    for c in failed:print(c)
    return int(bool(failed) or not all(c['caught'] for c in cases))

if __name__=='__main__':raise SystemExit(main())
