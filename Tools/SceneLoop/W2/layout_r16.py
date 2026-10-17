"""R16: actual flower groups, shoreline walks and a dormant pollinator nook.

Only W2 instances/derived registry entries change. Existing parcel boundaries,
locks, obstacle records, core and camera stay in place.
"""
import math
import random


def equipment_in_phone(plan, o, entries):
    """Reserve the full artwork's 24 px margin, as the scene validator does."""
    from prepare import visual_box
    left, top, right, bottom = plan['definicja_kadru']['granice_rzutowane_XY_u']
    pad = (right-left)*24/1080
    a, b, c, d = visual_box(o, entries)
    return a >= left+pad and c <= right-pad and b >= -bottom+pad and d <= -top-pad


def variants(register,entries):
    from prepare import ROOT, ART, sprite_meta, sha
    for source in ['w2-11','w2-12','w2-14','w2-15','r6-asset-28','r6-asset-29']:
        for i,scale in enumerate([.12,.155,.19] if source.startswith('w2-') else [.16,.20,.24]):
            key=f'r16-{source}-{i}';path=ART/(key+'.png');path.write_bytes((ROOT/entries[source]['sprite']).read_bytes());sprite_meta(path,100)
            factor=scale/entries[source]['skala']['wzgledem_domu']
            register(key,str(path.relative_to(ROOT)),scale,[v*factor for v in entries[source]['podstawa']])
            entries[key].update(oryginal_r14=entries[source]['sprite'],gatunek_r15=source,
                pochodzenie_r16={'source':entries[source]['sprite'],'sha256':sha(ROOT/entries[source]['sprite']),'method':'byte-identical owned art; W2 scale only','credits':0})
    for key, source, scale, base in [
        ('r16-small-white', 'w2-11', .075, [.14,.14]),
        ('r16-small-blue', 'w2-15', .065, [.14,.14]),
        ('r16-grass', 'Assets/ImportedEmber/Inbox/Props/bd-grass-tuft_2x-85b5138d5071.png', .09, [.18,.18]),
        ('r16-flowering-shrub', 'estate_w7-tr-2-wild_rose_bush-summer', .34, [.55,.50]),
        ('r16-hive', 'decorations_beehive_default', .32, [.85,.75])]:
        source_path=entries[source]['sprite'] if source in entries else source if source.endswith('.png') else f'Assets/ImportedEmber/{source}.png'
        path=ART/(key+'.png');path.write_bytes((ROOT/source_path).read_bytes())
        sprite_meta(path,100)
        register(key,str(path.relative_to(ROOT)),scale,base)
        entries[key]['pochodzenie_r16']={'source':source_path,'sha256':sha(ROOT/source_path),'method':'byte-identical owned art; W2 scale only','credits':0}


def meadows(plan, entries, new, at, tile, safe, keep):
    """Sample whole groups transactionally, rather than spacing solitary stamps."""
    from prepare import center, project
    from layout_r12 import ground_box, box, overlap
    from layout_r14 import boundary
    frame=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(frame[2]-frame[0])
    def px(o):
        x,y=project(center(o));return ((x-frame[0])*k,(-y-frame[1])*k)
    for zone in [z for z in plan['strefy_r13'] if z['typ']=='laka']:
        rng=random.Random('r16-groups:'+zone['id']);cx,cy=zone['center_px'];rx,ry=zone['radius_px']
        points=[];members=[];groups=[]
        # Unequal groups, bent silhouettes, wide grass channels between groups.
        targets=[(-.32,-.22,4),(.25,-.28,5),(-.03,.22,4),(.46,.30,4),
                 (-.56,.33,3),(.05,-.73,4)]
        if zone['id']=='LAKA-S':targets[-1]=(-.73,-.20,4)
        sources=['w2-11','w2-12','w2-14','w2-15','r6-asset-28','r6-asset-29']
        for gi,(gx,gy,count) in enumerate(targets):
            group_id=f'R16-{zone["id"]}-grupa-{gi:02}'
            for trial in range(160):
                batch=[];hx=cx+gx*rx+rng.uniform(-32,32);hy=cy+gy*ry+rng.uniform(-22,22)
                if trial>24:
                    hx=cx+rng.uniform(-.8,.8)*rx;hy=cy+rng.uniform(-.8,.8)*ry
                for attempt in range(150):
                    if len(batch)==count:break
                    radius=rng.uniform(4,52 if gi in (1,3) else 30);angle=rng.uniform(0,2*math.pi)
                    x=hx+math.cos(angle)*radius;y=hy+math.sin(angle)*radius*.8
                    if math.hypot((x-cx)/rx,(y-cy)/ry)>boundary(math.atan2((y-cy)/ry,(x-cx)/rx)):continue
                    if any(math.dist((x,y),px(o))<=43 for o in points):continue
                    if batch and min(math.dist((x,y),px(o)) for o in batch)>39:continue
                    if gi in (1,3) and any(math.dist((x,y),px(o))<34.5 for o in batch):continue
                    neighbours=[o for o in batch if math.dist((x,y),px(o))<38]
                    available=[s for s in sources if all(entries[o['rejestr']].get('gatunek_r15')!=s for o in neighbours)]
                    if not available:continue
                    if gi in (0,4):available=[s for s in available if s.startswith('w2-')]
                    if not available:continue
                    source=rng.choice(available);variant=0 if gi in (0,4) else rng.choice([1,2])
                    o=at(new(f'R16-{zone["id"]}-{len(members)+len(batch):03}',f'r16-{source}-{variant}',
                        'laka_kwiatowa',zone['id']),tile(x,y))
                    if not safe(o):continue
                    if any(overlap(ground_box(o,entries),ground_box(b,entries),.04) or overlap(box(o),box(b),.04) for b in batch):continue
                    o.update(grupa_r16=group_id,kepa_r15=True,gatunek_r15=source)
                    batch.append(o)
                if len(batch)==count:break
            else:
                if gi==len(targets)-1 and len(members)>=20:continue
                raise RuntimeError('No flower group: '+group_id+' count '+str(len(batch)))
            for o in batch:keep(o);members.append(o['id']);points.append(o)
            groups.append({'id':group_id,'obiekty':[o['id'] for o in batch]})
        shrubs=[]
        for gi,(dx,dy) in enumerate([(-.65,.10),(.43,-.08)]):
            for attempt in range(7000):
                o=at(new(f'R16-{zone["id"]}-krzew-{gi}','r16-flowering-shrub','krzew_kwitnacy_laki',zone['id']),
                    tile(cx+dx*rx+rng.uniform(-60,60),cy+dy*ry+rng.uniform(-50,50)))
                if attempt>300:at(o,tile(cx+rng.uniform(-.85,.85)*rx,cy+rng.uniform(-.85,.85)*ry))
                xx,yy=px(o)
                if math.hypot((xx-cx)/rx,(yy-cy)/ry)>.96:continue
                if equipment_in_phone(plan,o,entries) and safe(o):keep(o);shrubs.append(o['id']);break
            else:raise RuntimeError('No flowering shrub: '+zone['id'])
        fillers=[]
        for gi,g in enumerate(groups):
            q=px(points[sum(len(a['obiekty']) for a in groups[:gi])])
            for j,key in enumerate(['r16-small-white','r16-grass','r16-small-blue']):
                for attempt in range(300):
                    o=at(new(f'R16-{zone["id"]}-drobne-{gi}-{j}',key,'podszyt_laki',zone['id']),
                        tile(q[0]+rng.uniform(-38,38),q[1]+rng.uniform(-24,28)))
                    x,y=px(o)
                    if math.hypot((x-cx)/rx,(y-cy)/ry)>.94 or not equipment_in_phone(plan,o,entries) or not safe(o):continue
                    o['grupa_r16']=g['id'];keep(o);fillers.append(o['id']);break
        zone.update(obiekty=members,grupy_r16=groups,drobne_r16=fillers,krzewy_r16=shrubs,
            phase_r14=0,obrys_r14='nieregularne grupy 3–7 z kanałami trawy',
            gestosc_r14='gęstszy środek, mniejsze i większe grupy, drobne kwiaty i krzewy')


def apiary(plan,entries,new,at,tile,pixel,safe,keep):
    """Reuse an existing distance-ranked parcel and its lock; no new economy."""
    from prepare import center,visual_box
    from layout_r12 import ground_box
    objects=plan['layout_ogrodu']['obiekty'];lot=next(o for o in objects if o['id']=='X7-14')
    rng=random.Random('r16-apiary');o=new('R16-pasieka','r16-hive','pasieka_rezerwa',lot['id'])
    for attempt in range(10000):
        at(o,[rng.uniform(lot['x']+.9,lot['x']+lot['w']-.9),rng.uniform(lot['y']+.9,lot['y']+lot['h']-.9)])
        a,b,c,d=ground_box(o,entries)
        if a<lot['x']+.25 or c>lot['x']+lot['w']-.25 or b<lot['y']+.25 or d>lot['y']+lot['h']-.25:continue
        if equipment_in_phone(plan,o,entries) and safe(o,parent=lot,lawn_accent=True):break
    else:raise RuntimeError('No safe dormant hive')
    o.update(typ='budynek',parent=lot['id'],zablokowany=True,stan_odblokowania='Locked',
        aktywny_w_starcie=False,dostepny_w_starcie=False,od_poziomu=lot['poziom_propozycja_W7'],
        funkcja_r16='Zamknięty ul w przyszłym sadzie; bez produkcji, zakupu i zmiany katalogu r8')
    entries['r16-hive']['typy']=['budynek']
    # The rendered contact extends beyond the nominal hive footprint. Reserve
    # an approach outside both, including the routing ribbon's safety margin.
    a,b,c,d=ground_box(o,entries)
    o['podejscie']=[min(o['x'],a)-.30,(b+d)/2]
    keep(o);lot['sloty'].append(o['id'])
    from layout_r9 import attach,trim_attachment
    blockers=[b for b in objects if b['id']!=lot['id']]
    for b in objects:
        if b.get('rejestr') in entries and b['typ'] not in ('granica','roslina','odblokowanie'):
            a,c,d,e=ground_box(b,entries)
            blockers.append({'id':b['id']+'-kontakt','typ':'dekoracja','x':a,'y':c,'w':d-a,'h':e-c})
    paths=plan['layout_ogrodu']['sciezki']
    path={'id':'P-r16-pasieka','szerokosc_kafelki':.20,'typ':'dojscie','cel':o['id']}
    attach(path,o['podejscie'],paths,blockers);trim_attachment(path,paths);paths.append(path)
    plan['miejsca_r16']=[{'id':o['id'],'dzialka':lot['id'],'tabliczka':lot['znacznik'],
        'poziom':lot['poziom_propozycja_W7'],'funkcja':'pasieka w przyszłym sadzie; wizualna rezerwa'}]


def stone_walks(plan):
    for path in plan['layout_ogrodu']['sciezki']:
        if path['id'].startswith('P-r14-staw-'):
            path['nawierzchnia_r16']='kamienie w trawie'


def paint_stones(plan,texture,mask,pixel,ppu):
    """Bake a walkable stepping-stone surface on the same reserved road axes."""
    from PIL import Image,ImageDraw,ImageChops
    stone_mask=Image.new('L',mask.size);sd=ImageDraw.Draw(stone_mask);td=ImageDraw.Draw(texture)
    # The existing narrow ribbon reserves feet access; replace its sand by
    # individual paving stones, and preserve the union of other road surfaces.
    for path in plan['layout_ogrodu']['sciezki']:
        if path.get('nawierzchnia_r16')!='kamienie w trawie':continue
        rng=random.Random(path['id'])
        for a,b in zip(path['punkty'],path['punkty'][1:]):
            length=math.dist(a,b)
            n=max(1,math.ceil(length/.34))
            for i in range(n):
                t=(i+.5)/n;q=[a[j]+(b[j]-a[j])*t for j in (0,1)];x,y=pixel(q)
                w=ppu*path['szerokosc_kafelki']*.42;h=w*.56
                poly=[(x-w,y),(x-w*.45,y-h),(x+w*.55,y-h*.8),(x+w,y+h*.2),(x+w*.3,y+h),(x-w*.7,y+h*.8)]
                sd.polygon(poly,fill=255);td.polygon(poly,fill=rng.choice(['#C6C5AD','#D2CDB9','#BABEA4']),outline='#868D72')
    texture.putalpha(ImageChops.lighter(mask,stone_mask))
