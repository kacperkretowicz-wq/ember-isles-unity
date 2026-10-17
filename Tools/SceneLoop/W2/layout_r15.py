"""R15: readable flower clumps and purposeful groups between the parcels.

Uses owned source art at world scale. All placement goes through the same
contact/road/parcel reservations as the forest; the protected core is untouched.
"""
import copy
import math
import random


def variants(registry, entries, register):
    from prepare import ROOT, ART, sprite_meta, sha
    families=[(key,[.155,.19,.23]) for key in ('w2-11','w2-12','w2-14','w2-15')]
    families += [(key,[.24,.30,.35]) for key in ('r6-asset-28','r6-asset-29')]
    for source,sizes in families:
        for i,size in enumerate(sizes):
            e=copy.deepcopy(entries[source]);key=f'r15-{source}-{i}'
            factor=size/e['skala']['wzgledem_domu'];original=ROOT/e['sprite'];path=ART/(key+'.png')
            path.write_bytes(original.read_bytes());sprite_meta(path,100)
            e.update(id=key,nazwa=key,sprite=str(path.relative_to(ROOT)),
                guid=__import__('hashlib').md5(('ember-w2:'+str(path.relative_to(ROOT))).encode()).hexdigest(),
                oryginal_r14=entries[source]['sprite'],gatunek_r15=source,
                podstawa=[round(v*factor,5) for v in e['podstawa']],
                pochodzenie_r15={'source':entries[source]['sprite'],'sha256':sha(original),
                    'method':'byte-identical owned art; W2 clump scale only','licencja':'D12/D19','kredyty':0})
            e['skala']['wzgledem_domu']=size;registry['assety'].append(e);entries[key]=e
    register('r15-sheaf','Assets/ImportedEmber/decorations_wheat_sheaf_default.png',.20,[.55,.55])
    register('r15-pot-sage','Assets/ImportedEmber/decorations_planter_sage.png',.14,[.4,.4])
    register('r15-seeds','Assets/ImportedEmber/decorations_seed_chest_variant.png',.24,[.65,.50])
    fence=ART/'field-fence-r15.png';fence.write_bytes((ROOT/'Assets/ImportedEmber/decorations_fence_default.png').read_bytes());sprite_meta(fence,100)
    register('r15-fence',str(fence.relative_to(ROOT)),.24,[1.20,.16])
    entries['r15-fence']['pochodzenie_r13'].update(source='Assets/ImportedEmber/decorations_fence_default.png',
        method='byte-identical owned art; W2 field boundary scale only')
    from r15_assets import basket
    register('r15-basket',basket(),.17,[.50,.40])
    entries['r15-basket']['pochodzenie_r13'].update(
        zrodlo='Tools/SceneLoop/W2/basket-r15.svg',metoda='własna geometria wektorowa; bez AI i kredytów')


def meadows(plan, entries, new, at, tile, safe, keep):
    from layout_r14 import boundary
    for zone in [z for z in plan['strefy_r13'] if z['typ']=='laka']:
        rng=random.Random('r15-clumps:'+zone['id']);cx,cy=zone['center_px'];rx,ry=zone['radius_px']
        points=[];members=[];phase=0 if zone['id']=='LAKA-N' else 1.3
        sources=['r6-asset-28','r6-asset-29','w2-11','w2-12','w2-14','w2-15']
        for attempt in range(16000):
            # A dense main patch with two loose satellite clumps keeps the
            # lobed boundary readable; do not pack every remaining gap.
            core_count=18
            if len(members)>=20:break
            x,y=rng.uniform(-1,1),rng.uniform(-1,1);rho=math.hypot(x,y)
            if rho>boundary(math.atan2(y,x),phase):continue
            if len(members)<core_count and rho>.65:continue
            if len(members)>=core_count and rho<.72:continue
            if rng.random()>.04+.96*math.exp(-4*rho*rho):continue
            px,py=cx+x*rx,cy+y*ry
            neighbours=sorted(points,key=lambda v:math.hypot(px-v[0],py-v[1]))
            if len(members)>=core_count and neighbours and math.hypot(px-neighbours[0][0],py-neighbours[0][1])<55:continue
            # Also protect older points whose nearest neighbour would change.
            near=[v[2] for v in neighbours if math.hypot(px-v[0],py-v[1])<38]
            counts={s:sum(entries[o['rejestr']]['gatunek_r15']==s for _,_,o in points) for s in sources}
            available=[s for s in sources if not any(entries[o['rejestr']]['gatunek_r15']==s for o in near)]
            if not available:continue
            # Keep trying every species when a larger clump no longer fits.
            # Always picking the rarest source stalls on one occupied footprint.
            source=rng.choices(available,[1/(1+counts[s]) for s in available])[0]
            key=f'r15-{source}-{rng.randrange(3)}'
            o=new(f'R15-{zone["id"]}-{len(members):03}',key,'laka_kwiatowa',zone['id']);at(o,tile(px,py))
            if not safe(o):continue
            o.update(kepa_r15=True,gatunek_r15=source,funkcja_r15='czytelna kępa łąki, bez drobin')
            keep(o);members.append(o['id']);points.append((px,py,o))
        if len(members)<20:raise RuntimeError('Too few readable clumps: '+zone['id'])
        zone.update(obiekty=members,phase_r14=phase,obrys_r14='nieregularne zatoki i płaty',
            gestosc_r14='gęsty środek i luźne kępy przy brzegu; wyłącznie czytelne kępy',
            skala_r15='bukiety 0,155–0,23 D; skupiska łąkowe 0,24–0,35 D')


def landmarks(plan,entries,new,at,tile,pixel,safe,keep):
    zones=plan['strefy_r13'];groups=[]
    from prepare import visual_box
    from layout_r12 import ground_box,box,overlap
    def fits(o):
        a,b,c,d=visual_box(o,entries)
        # Convert the two world-space alpha corners through the fixed camera.
        from prepare import inverse
        left,bottom=pixel(inverse((a,b)));right,top=pixel(inverse((c,d)))
        return 24<=left and right<=1056 and 24<=top and bottom<=2316
    def place(group, name, key, role, px, py, spread=18):
        o=new('R15-'+name,key,role,group);rng=random.Random(o['id'])
        for attempt in range(900):
            at(o,tile(px+rng.uniform(-spread,spread),py+rng.uniform(-spread,spread)))
            if fits(o) and safe(o,lawn_accent=True):
                o['funkcja_r15']=group;keep(o);return o['id']
        raise RuntimeError('No safe landmark: '+name)
    # Distinct small woodland, separate from the exact rows of the original orchard.
    for group,targets in [
        ('ZAGAJNIK-S',[(445,1565),(505,1560),(552,1580),(415,1615),(475,1620),(535,1640),
                       (398,1665),(455,1680),(510,1695),(380,1720),(430,1735),(485,1740)]),
        ('ZAGAJNIK-N',[(440,611),(495,624),(548,619),(592,648),(476,670)])]:
        members=[]
        for i,(px,py) in enumerate(targets):
            key=['r14-w2-19-2','r14-r13-conifer-2','r14-w2-26-2','r14-w2-22-1'][i%4]
            members.append(place(group,group+f'-{i:02}',key,'drzewo_zagajnika',px,py,24))
        zones.append({'id':group,'typ':'zagajnik','obiekty':members})
        groups.append({'id':group,'funkcja':'mieszany zagajnik pomiędzy działkami','obiekty':members})
    # Harvest waiting areas and low field boundaries, deliberately grouped.
    for group,px,py in [('MIEDZA-N',650,95),('ZBIORY-S',565,2190),('ZBIORY-N',350,580)]:
        targets=[('plot-1','r15-fence','miedza',-48,12),
                 ('plot-2','r15-fence','miedza',-6,33),
                 ('snop','r15-sheaf','snop_zboza',36,38),
                 ('skrzynia','r13-crate','skrzynia_zbiorow',-24,-15)]
        rng=random.Random(group)
        # Move a complete harvest nook together, keeping fence sections aligned.
        for attempt in range(1800):
            dx,dy=rng.uniform(-35,35),rng.uniform(-28,28);items=[]
            for name,key,role,x,y in targets:
                o=at(new('R15-'+group+'-'+name,key,role,group),tile(px+x+dx,py+y+dy))
                if not fits(o) or not safe(o,lawn_accent=True):break
                if any(overlap(ground_box(o,entries),ground_box(other,entries)) or overlap(box(o),box(other)) for other in items):break
                o['funkcja_r15']=group;items.append(o)
            if len(items)==len(targets):break
        else:raise RuntimeError('No safe harvest group: '+group)
        for o in items:keep(o)
        members=[o['id'] for o in items]
        groups.append({'id':group,'funkcja':'miedza i odłożone zbiory przy działkach','obiekty':members})
    # A shade tree and a flower bed frame each existing pond walk, outside the calm shoreline.
    for group,px,py in [('SPACER-N',610,605),('SPACER-S',550,1800),('SOLITER-S',590,2250)]:
        members=[place(group,group+'-drzewo','r14-w2-19-2','soliter',px,py,65),
                 place(group,group+'-kwiaty','w2-24','kwietnik_rozwidlenia',px-43,py+28,60)]
        groups.append({'id':group,'funkcja':'cień i kwietnik przy dojściu / granicy pól','obiekty':members})
    plan['grupy_r15']=groups
