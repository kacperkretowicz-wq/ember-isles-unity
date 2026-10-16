"""Natural W2 habitats. Owned sprites, derived registry scales, local RNG only.

Sampling is continuous (no cells/rings); density follows a lobed meadow or a
receding woodland edge. Neighbour exclusion uses source art, not variant IDs.
"""
import copy
import math
import random


def lower_band(entry):
    """Logical offsets of the real lower 18% alpha, including low branches/legs."""
    from prepare import ROOT
    from PIL import Image
    alpha=Image.open(ROOT/entry['sprite']).convert('RGBA').getchannel('A').point(lambda v:255 if v>=16 else 0)
    w,h=alpha.size;x0,y0,x1,y1=entry['alfa_px'];u=entry['skala']['wzgledem_domu']*4.4/(x1-x0+1)
    pts=[]
    for x in range(x0,x1+1):
        box=alpha.crop((x,0,x+1,h)).getbbox()
        if box and box[3]-.5>=y1+1-.18*(y1-y0+1):
            wx=(x+.5-entry['pivot'][0]*w)*u;wy=(h-box[3]+.5-entry['pivot'][1]*h)*u
            pts.append((wx-2*wy,-2*wy-wx))
    return [min(p[0] for p in pts),min(p[1] for p in pts),max(p[0] for p in pts),max(p[1] for p in pts)]


def variants(registry, entries):
    from prepare import ROOT,ART,sprite_meta,sha
    families=[('flower',f'w2-{i}',[.027,.043,.061]) for i in (11,12,14,15)]
    families += [('tuft',key,[.095,.14,.19]) for key in ('r6-asset-28','r6-asset-29')]
    families += [('tree',key,[.215,.28,.35]) for key in ('w2-19','r13-conifer','w2-22','w2-26')]
    families += [('shrub',key,[.12,.17,.22]) for key in ('w2-20','r7-asset-34','r7-asset-35')]
    for family,source,sizes in families:
        for i,size in enumerate(sizes):
            e=copy.deepcopy(entries[source]);key=f'r14-{source}-{i}'
            factor=size/e['skala']['wzgledem_domu']
            original=ROOT/e['sprite'];path=ART/(key+'.png')
            path.write_bytes(original.read_bytes());sprite_meta(path,100)
            e.update(id=key,nazwa=key,rodzina_r14=family,gatunek_r14=source,
                oryginal_r14=e['sprite'],sprite=str(path.relative_to(ROOT)),
                guid=__import__('hashlib').md5(('ember-w2:'+str(path.relative_to(ROOT))).encode()).hexdigest(),
                pochodzenie_r14={'source':str(original.relative_to(ROOT)),'sha256':sha(original),
                    'method':'kopia bajtowa, różna skala tylko we wpisie W2; oryginał/importer bez zapisu','licencja':'repo właściciela D12/D19','kredyty':0},
                podstawa=[round(v*factor,5) for v in e['podstawa']],
                zrodlo_statusu='R14: istniejący oryginał, lokalna skala W2, do odbioru wyglądu')
            e['skala']['wzgledem_domu']=size
            if family=='tree':
                # The actual lower alpha envelope also includes low branches.
                # Keep the whole lower 18% clear, as measured by Polish, rather
                # than checking just a narrow theoretical trunk rectangle.
                e['dolne_18_alfa_r14']=lower_band(e)
            registry['assety'].append(e);entries[key]=e


def boundary(angle,phase=0):
    # All lobes stay inside the original ellipse; its boundary is an envelope,
    # never a row of flower stamps. Off-centre bays break the circular outline.
    return .78+.12*math.sin(3*angle+phase)+.07*math.cos(5*angle-phase)


def habitats(plan,entries,new,at,tile,pixel,safe,keep):
    from prepare import center
    zones=plan['strefy_r13'];objects=plan['layout_ogrodu']['obiekty']
    def choose(rng,family,neighbours,weights=None):
        sources=sorted({e['gatunek_r14'] for e in entries.values() if e.get('rodzina_r14')==family})
        excluded={entries[o['rejestr']].get('oryginal_r14',entries[o['rejestr']]['sprite']) for o in neighbours}
        available=[s for s in sources if entries[s]['sprite'] not in excluded] or sources
        source=rng.choices(available,[weights.get(s,1) for s in available] if weights else None)[0]
        return rng.choice([key for key,e in entries.items() if e.get('gatunek_r14')==source])
    for zone in [z for z in zones if z['typ']=='laka']:
        rng=random.Random('r14-meadow:'+zone['id']);cx,cy=zone['center_px'];rx,ry=zone['radius_px']
        phase=0 if zone['id']=='LAKA-N' else 1.3;members=[];points=[]
        zone.update(obrys_r14='zatoki i nieregularne płaty',phase_r14=phase,
            gestosc_r14='gęsty środek, rzadki brzeg; drobne kwiaty pomiędzy kępami')
        for attempt in range(6500):
            if len(members)>=125:break
            x,y=rng.uniform(-1,1),rng.uniform(-1,1);rho=math.hypot(x,y)
            if rho>boundary(math.atan2(y,x),phase):continue
            if rng.random()>.06+.94*math.exp(-3.7*rho*rho):continue
            # A few connected patches separated by grassy pockets, rather
            # than uniform blue-noise packing over a solid circular carpet.
            patch=max(math.exp(-((x-a)**2+(y-b)**2)/.065) for a,b in [(-.26,-.19),(.20,.05),(-.05,.35)])
            if rng.random()>.18+.82*patch:continue
            px,py=cx+x*rx,cy+y*ry
            neighbours=sorted(points,key=lambda v:math.hypot(v[0]-px,v[1]-py))
            near=[v[2] for v in neighbours[:3] if math.hypot(v[0]-px,v[1]-py)<25]
            # Include existing flowers for which this candidate would become
            # the nearest neighbour, even if they are not its nearest three.
            for v in neighbours[3:]:
                distance=math.hypot(v[0]-px,v[1]-py)
                if distance>25:break
                old=min((math.hypot(v[0]-q[0],v[1]-q[1]) for q in points if q is not v),default=math.inf)
                if distance<old:near.append(v[2])
            family='tuft' if rng.random()<.24 else 'flower'
            key=choose(rng,family,near,{'w2-11':3,'w2-15':3,'w2-14':2,'w2-12':1})
            # No identical source among nearby neighbours, including different
            # size variants. Rejection, not merely an ornamental colour tint.
            if any(entries[o['rejestr']].get('oryginal_r14',entries[o['rejestr']]['sprite'])==entries[key]['oryginal_r14'] for o in near):continue
            o=new(f'R14-{zone["id"]}-{len(members):03}',key,'laka_kwiatowa',zone['id'])
            at(o,tile(px,py))
            if not safe(o):continue
            o.update(gatunek_r14=entries[key]['gatunek_r14'],drobny_kwiat_r14=family=='flower')
            keep(o);members.append(o['id']);points.append((px,py,o))
        if len(members)<50:raise RuntimeError('Too few natural meadow flowers: '+zone['id'])
        zone['obiekty']=members
    for side in ('W','E'):
        rng=random.Random('r14-forest:'+side);zone=next(z for z in zones if z['id']=='LAS-'+side)
        members=[];points=[]
        # Random hard-core sampling with variable distances and a falling
        # acceptance probability; there is no hidden lattice beneath the jitter.
        for attempt in range(18000):
            if len(members)>=490:break
            edge,py=rng.uniform(-65,290),rng.uniform(-55,2430)
            limit=210+40*math.sin(py/147)+27*math.cos(py/69)
            if 1030<py<1360:limit=125+20*math.sin(py/85)
            if edge>limit:continue
            if edge>110 and rng.random()>(.74 if edge<175 else .26):continue
            px=edge if side=='W' else 1080-edge
            nearest=sorted(points,key=lambda v:math.hypot(v[0]-px,v[1]-py))[:2]
            if nearest and math.hypot(nearest[0][0]-px,nearest[0][1]-py)<rng.uniform(17,28):continue
            near=[v[2] for v in nearest if math.hypot(v[0]-px,v[1]-py)<42]
            key=choose(rng,'tree',near,{'w2-19':4,'r13-conifer':3,'w2-22':1,'w2-26':1})
            o=new(f'R14-LAS-{side}-{len(members):03}',key,'gaj',zone['id']);at(o,tile(px,py))
            if not safe(o):continue
            o['gatunek_r14']=entries[key]['gatunek_r14'];keep(o)
            points.append((px,py,o));members.append(o['id'])
        zone.update(obiekty=members,metoda_r14='ciągłe losowanie z wykluczeniem sąsiedztwa, nieregularna krawędź')
        # Small shrubs occur at the inner woodland edge and beside outliers.
        edge_trees=[v for v in points if (v[0] if side=='W' else 1080-v[0])>100]
        for index,(px,py,tree) in enumerate(edge_trees):
            key=choose(rng,'shrub',[])
            o=new(f'R14-PODSZYT-{side}-{index:03}',key,'krzak',zone['id'])
            for attempt in range(35):
                at(o,tile(px+rng.uniform(-23,23),py+rng.uniform(9,35)))
                if safe(o):keep(o);break
    plan['w2_budowa']['naturalnosc_r14']='mieszane źródła/rozmiary, brak siatki i identycznych bliskich sąsiadów łąk; las z zatokami i podszytem'


def accents(plan,entries,new,at,tile,pixel,safe,keep,register):
    """A few purposeful landmarks; the rest of each clearing stays open."""
    from prepare import center
    targets=[('soliter-N','r14-w2-19-2','soliter','POLANA-N',615,355),
        ('kamien-N','w2-21','kamien','POLANA-N',622,393),
        ('soliter-S','r14-w2-22-1','soliter','POLANA-S',604,1500),
        ('kamien-S','w2-21','kamien','POLANA-S',567,1517),
        ('kwietnik-N','r14-r6-asset-29-1','kwietnik_rozwidlenia','ROZWIDLENIA',575,380),
        ('kwietnik-S','r14-r6-asset-28-1','kwietnik_rozwidlenia','ROZWIDLENIA',445,1485)]
    records=[]
    for name,key,role,zone,px,py in targets:
        o=new('R14-'+name,key,role,zone);rng=random.Random(o['id'])
        for attempt in range(1500):
            at(o,tile(px+rng.uniform(-22,22),py+rng.uniform(-17,17)))
            if safe(o,lawn_accent=True):
                o['funkcja_r14']='soliter na skraju polany' if role=='soliter' else 'akcent przy rozwidleniu / miejscu odpoczynku'
                keep(o);records.append(o['id']);break
        else:raise RuntimeError('No safe clearing accent: '+name)
    from r14_assets import waymarker
    register('r14-waymarker',waymarker(),.16,[.25,.25])
    o=new('R14-drogowskaz','r14-waymarker','drogowskaz','ROZWIDLENIA')
    rng=random.Random(o['id'])
    for attempt in range(1500):
        at(o,tile(343+rng.uniform(-22,22),506+rng.uniform(-20,20)))
        if safe(o,lawn_accent=True):
            o['funkcja_r14']='wskazuje krótkie dojście do północnego stawu; bez tekstu i kłódki'
            keep(o);records.append(o['id']);break
    else:raise RuntimeError('No safe pond waymarker')
    plan['akcenty_r14']=records
