#!/usr/bin/env python3
"""Independent checks of the W2 construction contract, geometry and derivatives."""
import argparse
import colorsys
import hashlib
import json
import math
from collections import Counter,defaultdict
from pathlib import Path

from PIL import Image
from prepare import HERE, ROOT, DATA, compose, center, project, read, sha, write, CLUSTERS, visual_box, normalize


def topology(paths):
    segments=[(tuple(round(float(c),5) for c in a),tuple(round(float(c),5) for c in b))
              for p in paths for a,b in zip(p['punkty'],p['punkty'][1:])]
    nodes={q for s in segments for q in s};hs=[s for s in segments if s[0][1]==s[1][1]];vs=[s for s in segments if s[0][0]==s[1][0]]
    for a,b in hs:
        for c,d in vs:
            if min(a[0],b[0])<=c[0]<=max(a[0],b[0]) and min(c[1],d[1])<=a[1]<=max(c[1],d[1]):nodes.add((c[0],a[1]))
    xx=defaultdict(set);yy=defaultdict(set)
    for x,y in nodes:xx[x].add(y);yy[y].add(x)
    edges=set()
    for a,b in hs:
        cuts=sorted(x for x in yy[a[1]] if min(a[0],b[0])<=x<=max(a[0],b[0]))
        edges.update(((c,a[1]),(d,a[1])) for c,d in zip(cuts,cuts[1:]))
    for a,b in vs:
        cuts=sorted(y for y in xx[a[0]] if min(a[1],b[1])<=y<=max(a[1],b[1]))
        edges.update(((a[0],c),(a[0],d)) for c,d in zip(cuts,cuts[1:]))
    adjacent=defaultdict(set)
    for a,b in edges:adjacent[a].add(b);adjacent[b].add(a)
    seen=set();parts=0
    for q in adjacent:
        if q in seen:continue
        parts+=1;stack=[q];seen.add(q)
        while stack:
            for n in adjacent[stack.pop()]-seen:seen.add(n);stack.append(n)
    counts={n:len(v) for n,v in adjacent.items()};leaves=[n for n,d in counts.items() if d==1]
    while leaves:
        n=leaves.pop();counts[n]=0
        for other in adjacent[n]:
            if counts[other]>0:
                counts[other]-=1
                if counts[other]==1:leaves.append(other)
    return {'nodes':len(adjacent),'edges':len(edges),'components':parts,'cycles':len(edges)-len(adjacent)+parts,
            'cycle_nodes':[n for n,d in counts.items() if d>1]}


def verify():
    p=read(DATA/'w2.plan.json');r=read(DATA/'w2.registry.json');m=read(DATA/'build.json')
    source=normalize(read(HERE/'Source/r8/PLAN-r8.json'));objects=p['layout_ogrodu']['obiekty'];ids={o['id']:o for o in objects}
    checks=[]
    def check(name,ok,detail=''):
        checks.append({'id':name,'pass':bool(ok),'detail':detail})
    pp,rr,moves=compose()
    check('deterministic composition',pp==p and rr==r and moves==m['moves'])
    check('source plan pinned',sha(HERE/'Source/r8/PLAN-r8.json')==m['source_plan_sha256'])
    check('source registry pinned',sha(HERE/'Source/r8/rejestr-r8.json')==m['source_registry_sha256'])
    for name,spec in read(HERE/'Source/r8/pochodzenie.json').items():
        check('pinned r8 '+name,sha(HERE/'Source/r8'/name)==spec['sha256'] and sha(Path(spec['source']))==spec['sha256'])
    check('composition hashes',sha(DATA/'w2.plan.json')==m['plan_sha256'] and sha(DATA/'w2.registry.json')==m['registry_sha256'])
    source_ids={o['id'] for o in source['layout_ogrodu']['obiekty']}
    archived={o['id'] for o in p['w2_odlozone']}
    check('all r8 identities retained or archived',source_ids<={o['id'] for o in objects}|archived)
    added=[o for o in objects if o['id'] not in source_ids]
    check('only explicit landscape additions',len(added)==356 and len(objects)<=1310 and all((o.get('w2_dosadzenie') and o['typ']=='dekoracja') or o['id'] in {'TARG-lock','TARG-lawka','TARG-stol','TARG-kwiaty-1','TARG-kwiaty-2','TARG-kwiaty-3'} for o in added))
    original={o['id']:o for o in source['layout_ogrodu']['obiekty']}
    check('protected core unchanged',all(all(o.get(k)==original[o['id']].get(k) for k in ('x','y','w','h','asset','chroniony')) for o in objects if o.get('chroniony')))
    check('GH archived with exact source geometry',any(o['id']=='GH' and all(o.get(k)==original['GH'].get(k) for k in ('x','y','w','h','asset')) for o in p['w2_odlozone']) and 'GH' not in ids)
    check('30 landscape replacements and remnants archived',len(archived)==32 and len([o for o in objects if o.get('zastepuje_dekoracje')])==30)
    check('remnant W7-drogowskaz archived exactly',original['W7-drogowskaz'] in p['w2_odlozone'] and 'W7-drogowskaz' not in ids)
    check('r8 schedule exact',p['harmonogram_odblokowan']==read(HERE/'Source/r8/harmonogram-r8.json'))
    check('r8 bed catalogue exact',p['rabaty_katalog']==source['rabaty_katalog'])
    newpaths=p['layout_ogrodu']['sciezki']
    check('no degenerate roads',all(a!=b and (a[0]==b[0] or a[1]==b[1]) for path in newpaths for a,b in zip(path['punkty'],path['punkty'][1:])))
    beds=[o for o in objects if o['typ']=='grzadka'];flowers=[o for o in objects if o['typ']=='roslina']
    check('24 beds / 6 protected',len(beds)==24 and sum(bool(o.get('chroniony')) for o in beds)==6)
    check('36 protected flower layers inactive',len(flowers)==36 and all(o['chroniony'] and o['stan']=='ukryta' and not o['osobny_sprite'] for o in flowers))
    check('Basia table retained',ids['T']['chroniony'] and center(ids['T'])==center(original['T']))
    lots=[o for o in objects if o['typ']=='odblokowanie']
    signs=[o for o in objects if o.get('rola_slotu')=='tabliczka_lock_sign']
    check('20 continuous readable parcels',len(lots)==20 and all(o['w2_obrys']['ciagly'] and o['w2_obrys']['wypelnienie']=='#91B16C' for o in lots))
    check('one W4 sign per parcel',len(signs)==20 and Counter(o['parent'] for o in signs)==Counter({o['id']:1 for o in lots}))
    numbers=read(DATA/'level-numbers.json')
    check('level typography provenance',sha(ROOT/numbers['font'])==numbers['font_sha256'] and
          sha(ROOT/numbers['board'])==numbers['board_sha256'])
    check('only proposed parcel numbers',set(numbers['levels'])=={'2'}|{str(o['poziom_propozycja_W7']) for o in lots})
    for level,spec in numbers['levels'].items():
        image=Image.open(ROOT/spec['asset']).convert('RGBA');alpha=image.getchannel('A');box=alpha.getbbox()
        occupied=[(x,y) for y in range(512) for x in range(512) if alpha.getpixel((x,y))]
        check('small number on board '+level,sha(ROOT/spec['asset'])==spec['sha256'] and image.size==(512,512) and
              list(box)==spec['alpha_bbox_px'] and box[2]-box[0]<=100 and box[3]-box[1]<=100 and
              all(205<=x<=350 and 95<=y-.5*x<=194 for x,y in occupied),str(box))
    entries={e['id']:e for e in r['assety']}
    def intersects(a,b):return a[0]<b[2] and a[2]>b[0] and a[1]<b[3] and a[3]>b[1]
    all_signs=[o for o in objects if str(o.get('asset','')).endswith('/lock-sign.png')]
    occluded=[(o['id'],s['id']) for o in objects if o.get('gaj_w2') for s in all_signs
              if intersects(visual_box(o,entries),visual_box(s,entries))]
    check('all 20 W4 parcel silhouettes clear of landscape',len(all_signs)==21 and not occluded,str(occluded))
    lot_ids={l['id']:l for l in lots}
    check('every lock sign has number and parcel',len(all_signs)==21 and all(
        o.get('rola_slotu')=='tabliczka_lock_sign' and o.get('zablokowany') and
        o.get('parent') in lot_ids and
        lot_ids[o['parent']]['tabliczka']['id']==o['id'] and
        lot_ids[o['parent']]['tabliczka']['poziom']==lot_ids[o['parent']]['poziom_propozycja_W7']>0 and
        str(lot_ids[o['parent']]['poziom_propozycja_W7']) in numbers['levels'] and
        len(lot_ids[o['parent']]['wielokat'])>=4 and lot_ids[o['parent']]['w2_obrys']['ciagly'] and
        any(f.get('parent')==o['parent'] and f.get('rola_slotu')=='plot_dzialki' for f in objects)
        for o in all_signs if o.get('rola_slotu')!='tabliczka_targu'))
    left,top,right,bottom=p['definicja_kadru']['granice_rzutowane_XY_u'];pad=(right-left)*18/1080
    for o in objects:
        if o['typ']=='odblokowanie':
            points=[project(q) for q in o['wielokat']];box=(min(x for x,y in points),min(y for x,y in points),max(x for x,y in points),max(y for x,y in points))
        elif o.get('rola_slotu')=='plot_dzialki' or o in all_signs:box=visual_box(o,entries)
        else:continue
        a,b,c,d=box
        check('full phone + 18px '+o['id'],a>=left+pad and c<=right-pad and b>=-bottom+pad and d<=-top-pad,str(box))
    ordered=sorted(lots,key=lambda o:(math.dist(center(o),(10,10)),o['id']))
    levels=[o['poziom_propozycja_W7'] for o in ordered]
    check('unique increasing levels',len(set(levels))==20 and all(a<b for a,b in zip(levels,levels[1:])),str([(o['id'],o['poziom_propozycja_W7']) for o in ordered]))
    check('catalogue consistent',all(next(e for e in p['katalog_odblokowan']['wpisy'] if e.get('w2')==o['id'])['stopien']==o['poziom_propozycja_W7']>=o['poziom_r8'] for o in lots))
    obstacles=[o for o in objects if o.get('oczyszczanie')]
    check('50 obstacles r8',len(obstacles)==50 and Counter(o['rodzaj_przeszkody'] for o in obstacles)=={'drzewo':10,'krzak':20,'kamien':20} and all(o['oczyszczanie']==original[o['id']]['oczyszczanie'] and o['oznaczenie_kosztu']==str(o['oczyszczanie']['koszt']['monety']) for o in obstacles))
    check('stall locked until tutorial L2',ids['S']['od_poziomu']==2 and ids['S']['stan_odblokowania']=='Locked' and ids['S']['zablokowany'] and not ids['S']['dostepny_w_starcie'])
    stall=ids['S'];stall_box=visual_box(stall,entries);stall_y=project(center(stall))[1]
    blockers=[o['id'] for o in objects if o['id']!='S' and o.get('rejestr') in entries and entries[o['rejestr']].get('sprite')
              and o['typ']!='roslina' and o.get('rysuj',True) and project(o.get('stopy',center(o)))[1]<stall_y
              and intersects(stall_box,visual_box(o,entries))]
    check('no foreground sprite bounds cover west stall',not blockers,str(blockers))
    check('no activity before unlock',all(o['zablokowany'] and o['stan']=='zamkniete' and not any(o['aktywnosc_przed_odblokowaniem'].values()) for o in lots))
    check('no barn art',not any('barn' in o.get('asset','').lower() for o in objects))
    # Screen-space cluster radius is a visual constraint beyond base collisions.
    groups=Counter(o.get('gaj_w2') for o in objects if o.get('rola_slotu')=='gaj')
    check('14 compact groves / removable tree substitution',len(groups)==14 and sum(groups.values())==115 and all(4<=n<=13 for n in groups.values()))
    source_centres={g['id']:tuple(sum(project(center(original[i]))[k] for i in g['obiekty'])/len(g['obiekty']) for k in (0,1)) for g in p['krajobraz_r8']['gaje']}
    source_centres.update({k:tuple(v) for k,v in p['w2_budowa']['kepy_podszytu'].items()})
    check('seven low planting islands',len(p['w2_budowa']['kepy_podszytu'])==7)
    # R12 replaces identical radial clumps/open wedges with independent,
    # contact-safe planting. Require real species diversity and bounded spread.
    for role,radius in CLUSTERS:
        members=[o for o in objects if o.get('rola_slotu')==role]
        distances=[math.dist(project(center(o)),source_centres[o['gaj_w2']]) for o in members]
        check('bounded natural spread '+role,max(distances)<radius+14.1,str(max(distances)))
        if role in ('gaj','krzak','laka_kwiatowa'):
            check('mixed existing variants '+role,len({o['rejestr'] for o in members})>=3)
    from quality_r12 import inspect
    quality=inspect(p,r,m)
    check('r12 contact/terrain/roads/fences/market',not quality,str(quality[:3]))
    s,h=ids['S'],ids['G01'];sx,sy=project(center(s));hx,hy=project(center(h))
    check('west stall separated from house',s['x']+s['w']<h['x'] and sx<hx-2.2 and math.dist((sx,sy),(hx,hy))>=2*4.4)
    def segment_distance(q,a,b):
        q,a,b=project(q),project(a),project(b);vx,vy=b[0]-a[0],b[1]-a[1]
        t=max(0,min(1,((q[0]-a[0])*vx+(q[1]-a[1])*vy)/(vx*vx+vy*vy)))
        return math.dist(q,(a[0]+t*vx,a[1]+t*vy))
    west=next(path for path in newpaths if path['id']=='P7-zachod-laka')['punkty']
    distance=min(segment_distance(s['klient'],a,b) for a,b in zip(west,west[1:]))
    check('west stall close to road and facing it',distance<=4.4/4 and s['klient'][1]>s['y']+s['h'] and s['rezerwacja_W4']['droga']=='P7-zachod-laka',str(distance))
    check('west stall owned W4 asset',s['asset']=='Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png' and s['rezerwacja_W4']['brama_klientow']=='G-SW')
    # Different road curvature/length, no parallel or mirrored pair of trunks.
    paths={o['id']:o for o in p['layout_ogrodu']['sciezki']}
    a=paths['P7-zachod-laka']['punkty'];b=paths['P7-polnoc-sad']['punkty']
    def signature(points):
        projected=[project(q) for q in points]
        length=sum(math.dist(x,y) for x,y in zip(projected,projected[1:]))
        return length,projected
    la,aa=signature(a);lb,bb=signature(b)
    check('asymmetric northern roads',abs(la-lb)>.5 and len(a)!=len(b),f'lengths {la:.3f} / {lb:.3f} u; vertices {len(a)} / {len(b)}')
    graph=topology(newpaths)
    check('one road network / zero cycles',graph['components']==1 and graph['cycles']==0,str(graph))
    # Exact source-guid/alpha contracts; no icon or contact-sheet substitution.
    for e in r['assety']:
        if not e.get('sprite') or not e.get('do_sceny'):continue
        asset=ROOT/e['sprite'];meta=Path(str(asset)+'.meta')
        check('asset '+e['id'],asset.is_file() and meta.is_file() and ('guid: '+e['guid']) in meta.read_text())
    for rel,provenance in read(HERE/'w4-provenance.json').items():
        check('W4 copy '+rel,sha(ROOT/rel)==provenance['sha256'] and sha(Path(provenance['source']))==provenance['sha256'])
    for key,spec in m['shadows'].items():
        image=Image.open(ROOT/spec['asset']);alpha=image.getchannel('A');cx,cy=spec['center'];w,h=spec['size_u'];x,y=spec['contact']
        px=int((x-cx+w/2)/w*image.width);py=int((cy+h/2-y)/h*image.height)
        check('shadow '+key,sha(ROOT/spec['asset'])==spec['sha256'] and alpha.getpixel((px,py))>=180 and
              abs(spec['cast'][0]/spec['height_u']-(.025 if spec['flat'] else .22))<1e-8 and spec['cast'][1]<0)
    grass=[172/255,210/255,118/255];shadow=[v*f for v,f in zip(grass,[.63,.62,.69])]
    gh,gs,gv=colorsys.rgb_to_hsv(*grass);sh,ss,sv=colorsys.rgb_to_hsv(*shadow)
    check('POMIARY shadow colour',abs(gh-sh)*360<=10 and .31<=1-sv/gv<=.43 and .10<=1-ss/gs<=.25,
          f'delta H {abs(gh-sh)*360:.3f}°, V -{(1-sv/gv)*100:.3f}%, S -{(1-ss/gs)*100:.3f}%')
    check('roads derivative',sha(ROOT/m['roads']['asset'])==m['roads']['sha256'] and sha(ROOT/m['roads']['source'])==m['roads']['source_sha256'])
    from preview import projection, density
    _,coverage=projection();grass=density(coverage)
    check('empty grass 45-60 percent',grass['pass'],str(grass))
    provenance=read(HERE/'Validation/POCHODZENIE.json')
    for rel,digest in provenance['pliki'].items():
        overlay=provenance.get('lokalne_poprawki_r10',{}).get(rel)
        if overlay:
            check('r10 overlay origin '+rel,overlay['upstream_sha256']==digest)
            digest=overlay['sha256']
        check('pinned validator '+rel,sha(HERE/'Validation'/rel)==digest)
    return checks


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);args=parser.parse_args()
    checks=verify();result={'pass':all(c['pass'] for c in checks),'PASS':sum(c['pass'] for c in checks),'FAIL':sum(not c['pass'] for c in checks),'checks':checks}
    write(args.out,result);print(f'W2 dane / geometria / cienie: {result["PASS"]} PASS / {result["FAIL"]} FAIL')
    for c in checks:
        if not c['pass']:print('FAIL',c)
    raise SystemExit(not result['pass'])


if __name__=='__main__':main()
