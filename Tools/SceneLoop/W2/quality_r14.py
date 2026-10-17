#!/usr/bin/env python3
"""Independent r14 regressions in immutable phone pixels; no Unity required."""
import argparse
import math
import statistics
from collections import Counter
from pathlib import Path
from PIL import Image
from prepare import ROOT,DATA,center,project,inverse,visual_box,read,write


def furniture_path_contacts(plan,entries):
    """Independent lower-alpha samples, in logical tiles, against real paths."""
    hits=[]
    for o in plan['layout_ogrodu']['obiekty']:
        if o['id'] not in ('TARG-lawka','TARG-stol'):continue
        e=entries[o['rejestr']];alpha=Image.open(ROOT/e['sprite']).convert('RGBA').getchannel('A').point(lambda v:255 if v>=16 else 0)
        w,h=alpha.size;x0,y0,x1,y1=e['alfa_px'];u=e['skala']['wzgledem_domu']*4.4/(x1-x0+1);anchor=project(center(o));points=[]
        for i in range(48):
            x=round(x0+(x1-x0)*i/47);column=alpha.crop((x,0,x+1,h)).getbbox()
            if column and column[3]-.5>=y1+1-.18*(y1-y0+1):
                points.append(inverse((anchor[0]+(x+.5-e['pivot'][0]*w)*u,anchor[1]+(h-column[3]+.5-e['pivot'][1]*h)*u)))
        for path in plan['layout_ogrodu']['sciezki']:
            radius=path['szerokosc_kafelki']/2
            for a,b in zip(path['punkty'],path['punkty'][1:]):
                selected=[q for q in points if min(a[0],b[0])-radius<=q[0]<=max(a[0],b[0])+radius and min(a[1],b[1])-radius<=q[1]<=max(a[1],b[1])+radius]
                vx,vy=b[0]-a[0],b[1]-a[1];length=max(vx*vx+vy*vy,1e-20)
                for q in selected:
                    t=max(0,min(1,((q[0]-a[0])*vx+(q[1]-a[1])*vy)/length))
                    if math.dist(q,[a[0]+t*vx,a[1]+t*vy])<radius:
                        hits.append([o['id'],path['id']]);break
                else:continue
                break
    return hits


def intersects(a,b):
    """Closed simple polygons, including containment and crossing edges."""
    def cross(p,q,r):return (q[0]-p[0])*(r[1]-p[1])-(q[1]-p[1])*(r[0]-p[0])
    def on(p,q,r):return abs(cross(p,q,r))<1e-6 and min(p[0],q[0])-1e-6<=r[0]<=max(p[0],q[0])+1e-6 and min(p[1],q[1])-1e-6<=r[1]<=max(p[1],q[1])+1e-6
    def inside(p,poly):
        result=False
        for u,v in zip(poly,poly[1:]+poly[:1]):
            if on(u,v,p):return True
            if (u[1]>p[1])!=(v[1]>p[1]) and p[0]<(v[0]-u[0])*(p[1]-u[1])/(v[1]-u[1])+u[0]:result=not result
        return result
    for u,v in zip(a,a[1:]+a[:1]):
        for s,t in zip(b,b[1:]+b[:1]):
            if cross(u,v,s)*cross(u,v,t)<0 and cross(s,t,u)*cross(s,t,v)<0:return True
            if any((on(u,v,s),on(u,v,t),on(s,t,u),on(s,t,v))):return True
    return inside(a[0],b) or inside(b[0],a)


def measure(plan,registry):
    objects=plan['layout_ogrodu']['obiekty'];entries={e['id']:e for e in registry['assety']}
    ids={o['id']:o for o in objects};zones=plan.get('strefy_r13',[]);findings=[];metrics={}
    l,t,r,_=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(r-l)
    def px(q):
        x,y=project(q);return [(x-l)*k,(-y-t)*k]
    def point(o):return px(center(o))
    def source(o):
        e=entries[o['rejestr']];return e.get('oryginal_r14',e['sprite'])
    def check(rule,ok,detail):
        if not ok:findings.append({'rule':rule,'detail':detail})
    def alpha(o,pad=0):
        a,b,c,d=visual_box(o,entries);a,c=(a-l)*k,(c-l)*k;b,d=(-d-t)*k,(-b-t)*k
        return [[a-pad,b-pad],[c+pad,b-pad],[c+pad,d+pad],[a-pad,d+pad]]
    for z in [z for z in zones if z['typ']=='laka']:
        flowers=[o for o in objects if o.get('strefa')==z['id'] and o.get('rola_slotu')=='laka_kwiatowa']
        points=[point(o) for o in flowers];distances=[];same=[]
        for i,p in enumerate(points):
            if len(points)<2:continue
            j=min((j for j in range(len(points)) if j!=i),key=lambda j:math.dist(p,points[j]))
            distance=math.dist(p,points[j]);distances.append(distance)
            if distance<=25 and source(flowers[i])==source(flowers[j]):same.append([flowers[i]['id'],flowers[j]['id']])
        cv=statistics.pstdev(distances)/statistics.mean(distances) if distances else 0
        rho=[math.hypot((p[0]-z['center_px'][0])/z['radius_px'][0],(p[1]-z['center_px'][1])/z['radius_px'][1]) for p in points]
        inner=sum(v<=.55 for v in rho);outer=len(rho)-inner
        density=(inner/.55**2)/(max(1,outer)/(1-.55**2))
        species=Counter(source(o) for o in flowers)
        widths=[entries[o['rejestr']]['skala']['wzgledem_domu']*4.4*k for o in flowers]
        metrics[z['id']]={'count':len(flowers),'nearest_spacing_cv':cv,'identical_nearest_pairs':same,
            'species':len(species),'central_density_ratio':density,'tiny_flowers':sum(v<=9 for v in widths),
            'min_width_px':min(widths,default=0),'max_width_px':max(widths,default=0)}
        check('laka_odstepy',20<=len(flowers)<=45 and cv>=.24,f'{z["id"]}: {len(flowers)} clumps; nearest-distance CV {cv:.4f}; expected ≥0.24')
        check('laka_sasiedzi',not same,f'{z["id"]}: identical nearest sources {same[:8]}')
        check('laka_gestosc',density>=1.5,f'{z["id"]}: centre/edge density {density:.3f}; expected ≥1.5')
        check('laka_gatunki',len(species)>=5 and max(species.values(),default=0)<=len(flowers)*.45,f'{z["id"]}: source counts {dict(species)}')
        check('laka_skala',bool(widths) and min(widths)>=20 and statistics.median(widths)>=26 and max(widths)<=70 and len(set(round(v,2) for v in widths))>=4,f'{z["id"]}: readable clumps 20–70 px; median ≥26; ≥4 sizes')
    for side in ('LAS-W','LAS-E'):
        trees=[o for o in objects if o.get('strefa')==side and o.get('rola_slotu')=='gaj']
        species=Counter(entries[o['rejestr']].get('gatunek_r14',o['rejestr']) for o in trees)
        sizes=[entries[o['rejestr']]['skala']['wzgledem_domu'] for o in trees]
        points=[point(o) for o in trees]
        edges=[max([p[0] if side=='LAS-W' else 1080-p[0] for p in points if y<=p[1]<y+100],default=0) for y in range(0,2300,100)]
        shrubs=[o for o in objects if o.get('strefa')==side and o.get('rola_slotu')=='krzak' and 100<min(point(o)[0],1080-point(o)[0])<295]
        metrics[side]={'trees':len(trees),'species':dict(species),'sizes':sorted(set(sizes)),
            'edge_depth_std_px':statistics.pstdev(edges),'edge_shrubs':len(shrubs),'outliers':sum(min(p[0],1080-p[0])>220 for p in points)}
        check('las_gatunki',len(species)>=4 and min(species.values(),default=0)>=len(trees)*.04,f'{side}: {dict(species)}')
        check('las_rozmiary',len(set(sizes))>=3 and max(sizes,default=0)>=1.45*min(sizes,default=1),f'{side}: sizes {set(sizes)}')
        check('las_krawedz',statistics.pstdev(edges)>=22 and sum(min(p[0],1080-p[0])>220 for p in points)>=3,f'{side}: edge {edges}')
        check('las_podszyt',len(shrubs)>=12,f'{side}: {len(shrubs)} shrubs at edge')
    poly=[px(q) for q in plan.get('strefa_targu',{}).get('wielokat',[])]
    check('targ_calosc_kadr',bool(poly) and all(36<=x<=1044 and 36<=y<=2304 for x,y in poly),'whole paving requires 36 px phone margin')
    for lot in [o for o in objects if o['typ']=='odblokowanie']:
        check('targ_poza_dzialka',not intersects(poly,[px(q) for q in lot['wielokat']]),'paving intersects '+lot['id'])
        sign=ids.get(lot['id']+'-lock')
        if sign:check('targ_poza_tabliczka',not intersects(poly,alpha(sign,24)),'paving within 24 px of sign '+sign['id'])
    market=[o for o in objects if o.get('strefa')=='TARG-W2'];sx,sy=point(ids['S'])
    xs=[q[0] for q in poly];ys=[q[1] for q in poly]
    goods=[point(o) for o in market if o.get('rola_slotu')=='towar_targu']
    check('targ_uklad',abs(sx-(min(xs)+max(xs))/2)<.2*(max(xs)-min(xs)) and sy<=min(ys)+.48*(max(ys)-min(ys)) and
        len(goods)>=2 and min(q[0] for q in goods)<sx-50 and max(q[0] for q in goods)>sx+50,'rear-centred stall; goods on both sides')
    sign=ids['TARG-lock'];entry=plan['strefa_targu'].get('wejscie_px',[math.inf,math.inf])
    check('targ_2_wejscie',math.dist(point(sign),entry)<=65 and not intersects(alpha(sign,8),alpha(ids['X7-09-lock'],8)),'2 at entry, separate from parcel 10 board')
    check('targ_tabliczka_stoisko',not intersects(alpha(sign),alpha(ids['S'])),'entrance board must not cover the stall')
    for o in market:
        check('targ_sprzet_kadr',all(36<=x<=1044 and 36<=y<=2304 for x,y in alpha(o)),o['id'])
        for lot in [o for o in objects if o['typ']=='odblokowanie']:
            if (s:=ids.get(lot['id']+'-lock')):check('targ_sprzet_tabliczka',not intersects(alpha(o,4),alpha(s,4)),o['id']+' / '+s['id'])
    accents=[o for o in objects if o['id'] in plan.get('akcenty_r14',[])]
    roles=Counter(o.get('rola_slotu') for o in accents)
    check('polany_akcenty',6<=len(accents)<=8 and roles['soliter']==2 and roles['drogowskaz']==1 and roles['kwietnik_rozwidlenia']==2,str(roles))
    for pond in ('STAW-1','STAW-2'):
        bench=ids[pond+'-oprawa-0'];path=next((p for p in plan['layout_ogrodu']['sciezki'] if p['id']=='P-r14-'+pond.lower()),None)
        check('staw_dojscie',path is not None and math.dist(path['punkty'][-1],bench.get('podejscie',[math.inf,math.inf]))<.01,pond)
    metrics['market']={'polygon_phone_px':poly,'stall_phone_px':[sx,sy],'entry_phone_px':entry,'sign_phone_px':point(sign)}
    foot_hits=furniture_path_contacts(plan,entries)
    metrics['market']['feet_on_paths']=foot_hits
    check('targ_nogi_na_drodze',not foot_hits,'actual furniture feet intersect paths: '+str(foot_hits))
    groups=plan.get('grupy_r15',[]);group_ids={i for g in groups for i in g['obiekty']}
    interior=[o for o in objects if o['id'] in group_ids]
    trees=[o for o in interior if o.get('rola_slotu')=='drzewo_zagajnika']
    check('srodek_strefy',len(groups)>=8 and group_ids<=ids.keys() and len(trees)>=15 and
        sum(point(o)[1]>1450 for o in trees)>=10 and any(point(o)[1]<700 for o in trees),'purposeful interior groups with north and south woodland')
    check('srodek_zbiory',sum(o.get('rola_slotu')=='miedza' for o in interior)>=6 and
        sum(o.get('rola_slotu')=='snop_zboza' for o in interior)>=3 and
        sum(o.get('rola_slotu')=='skrzynia_zbiorow' for o in interior)>=3,'field boundaries and harvest stations')
    check('srodek_kadr',all(all(24<=x<=1056 and 24<=y<=2316 for x,y in alpha(o)) for o in interior),'all interior artwork fits phone')
    reserve=ids.get('TARG-rezerwa',{})
    check('targ_rezerwa',reserve.get('zablokowany') is True and reserve.get('stan_odblokowania')=='Locked' and
        reserve.get('aktywny_w_starcie') is False,'second stall reserved, without active sales')
    pots=[point(o) for o in market if o.get('rola_slotu')=='kwiaty_targu']
    check('targ_zycie',sum(o.get('rejestr')=='r15-basket' for o in market)>=2 and len(goods)>=4 and
        len(pots)>=3 and any(q[0]<entry[0] for q in pots) and any(q[0]>entry[0] for q in pots),'baskets, vegetables and flower pots on both sides of entrance')
    return findings,metrics


def inspect(plan,registry):return measure(plan,registry)[0]


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);args=parser.parse_args()
    f,m=measure(read(DATA/'w2.plan.json'),read(DATA/'w2.registry.json'))
    write(args.out,{'pass':not f,'FAIL':len(f),'method':'independent offline geometry; not Unity','findings':f,'metrics':m})
    print(len(f),'FAIL',args.out);raise SystemExit(bool(f))
