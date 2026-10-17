#!/usr/bin/env python3
"""Deterministyczna budowa r13 na danych r8. Bez zmian W1/v3 i oryginałów.

Python/Pillow przygotowuje dane i powierzchnie; C# W2FarmGenerator tworzy natywne
obiekty sceny/prefabu. Bez AI, pakietów, Unity, losowego stanu globalnego i sekretów.
"""
import copy
import hashlib
import json
import math
import random
import re
from collections import defaultdict
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
DATA = HERE / 'Composition'
ART = ROOT / 'Assets/Scenes/W2/Generated'
SEED = 72026
PPU = 48
CLUSTERS = [('gaj',3.6),('krzak',5.4),('laka_kwiatowa',7.5),('rabata_kwiatowa',6.0),('kamien',4.4)]
# Low planting islands between groves/parcel approaches, in the unchanged phone
# projection. They break large empty lawns without a continuous wall of trees.
UNDERGROWTH = [(470,355),(470,950),(580,1880),(980,640),
               (380,1660),(620,2260),(30,1200)]


def read(p):
    return json.loads(p.read_text())


def write(p, value):
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')


def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


def project(p):
    return ((p[0] - p[1]) / 2, -(p[0] + p[1]) / 4)


def inverse(p):
    return (p[0] - 2*p[1], -2*p[1] - p[0])


def center(o):
    return (o['x'] + o['w']/2, o['y'] + o['h']/2)


def visual_box(o, entries):
    e=entries[o['rejestr']];x0,y0,x1,y1=e['alfa_px'];w,h=e['rozmiar_px']
    upp=e['skala']['wzgledem_domu']*4.4/(x1-x0+1)
    ax,ay=project(o.get('stopy',center(o)))
    return (ax+(x0-e['pivot'][0]*w)*upp,ay+(h-y1-1-e['pivot'][1]*h)*upp,
            ax+(x1+1-e['pivot'][0]*w)*upp,ay+(h-y0-e['pivot'][1]*h)*upp)


class Space:
    """Spatial index of actual bases and road widths, with independent reservations."""
    def __init__(self):
        self.cells = defaultdict(list)

    @staticmethod
    def cells_of(b):
        return ((x, y) for x in range(math.floor(b[0]), math.floor(b[2])+1)
                for y in range(math.floor(b[1]), math.floor(b[3])+1))

    def add(self, b):
        for cell in self.cells_of(b):
            self.cells[cell].append(b)

    def free(self, b):
        return not any(b[0] < a[2]+.045 and b[2] > a[0]-.045
                       and b[1] < a[3]+.045 and b[3] > a[1]-.045
                       for cell in self.cells_of(b) for a in self.cells[cell])


def normalize(value):
    if isinstance(value, str):
        return value.replace('/workspace/wt-w4-assets/', '')
    if isinstance(value, dict):
        return {k: normalize(v) for k, v in value.items()}
    if isinstance(value, list):
        return [normalize(v) for v in value]
    return value


def west_road(plan):
    """Bend the west trunk between its junctions, retaining every attachment.

    No hidden visual spline: the returned axis-aligned points are used by the
    C# graph, collisions and the baked surface alike. Fixed bases veto a bend.
    """
    paths=plan['layout_ogrodu']['sciezki']
    road=next(p for p in paths if p['id']=='P7-zachod-laka')
    ends=[q for p in paths if p is not road for q in (p['punkty'][0],p['punkty'][-1])]
    # Some branch endpoints land inside a long collinear segment, rather than
    # on an original vertex. Split those first, exactly as the C# parser does.
    points=[road['punkty'][0]]
    for a,b in zip(road['punkty'],road['punkty'][1:]):
        cuts=[q for q in ends if abs(math.dist(a,q)+math.dist(q,b)-math.dist(a,b))<1e-7]
        for q in sorted([*cuts,b],key=lambda q:math.dist(a,q)):
            if math.dist(points[-1],q)>1e-7:points.append(q)
    junctions={0,len(points)-1}
    for i,q in enumerate(points):
        if any(math.dist(q,e)<1e-4 for e in ends):junctions.add(i)
    blocked=Space()
    for o in plan['layout_ogrodu']['obiekty']:
        if o['typ'] in ('granica','roslina','npc') or o.get('rola_slotu') in ('gaj','krzak','laka_kwiatowa'):continue
        blocked.add((o['x'],o['y'],o['x']+o['w'],o['y']+o['h']))
    half=road['szerokosc_kafelki']/2+.04
    def safe(candidate):
        return all(blocked.free((min(a[0],b[0])-half,min(a[1],b[1])-half,
                                 max(a[0],b[0])+half,max(a[1],b[1])+half))
                   for a,b in zip(candidate,candidate[1:]))
    result=[];changes=[]
    anchors=sorted(junctions)
    for start,end in zip(anchors,anchors[1:]):
        source=points[start:end+1];world=[project(p) for p in source]
        distance=[0]
        for a,b in zip(world,world[1:]):distance.append(distance[-1]+math.dist(a,b))
        best=source;amplitude_used=0
        if distance[-1]>6:
            for amplitude in (-2.6,2.6,-2.0,2.0,-1.5,1.5,-1.0,1.0):
                if abs(amplitude)>distance[-1]*.30:continue
                targets=[]
                for q,w,t in zip(source,world,distance):
                    dx=amplitude*math.sin(math.pi*t/distance[-1])**2
                    v=inverse((w[0]+dx,w[1]))
                    targets.append([round(v[0]*8)/8,round(v[1]*8)/8])
                targets[0]=source[0];targets[-1]=source[-1]
                candidate=[targets[0]]
                for q in targets[1:]:
                    for axis in (0,1):
                        nxt=list(candidate[-1]);nxt[axis]=q[axis]
                        if nxt!=candidate[-1]:candidate.append(nxt)
                if safe(candidate):best=candidate;amplitude_used=amplitude;break
        changes.append({'from':source[0],'to':source[-1],'bend_world_u':amplitude_used})
        result.extend(best if not result else best[1:])
    # Merge collinear runs without changing any occupied area or endpoints.
    clean=[]
    for q in result:
        while len(clean)>1 and ((clean[-2][0]==clean[-1][0]==q[0]) or (clean[-2][1]==clean[-1][1]==q[1])):
            clean.pop()
        if not clean or clean[-1]!=q:clean.append(q)
    road['punkty']=clean;road['w2_zachodnie_zakrety']=changes
    if not any(abs(c['bend_world_u'])>=1.5 for c in changes):
        raise RuntimeError('Brak bezkolizyjnego, czytelnego zakrętu zachodniej drogi')


def compose():
    from layout_r9 import arrange, obstacles
    plan = normalize(read(HERE/'Source/r8/PLAN-r8.json'))
    entrance_source=copy.deepcopy(next(o for o in plan['layout_ogrodu']['obiekty'] if o['id']=='W7-drogowskaz'))
    registry = normalize(read(HERE/'Source/r8/rejestr-r8.json'))
    plan['katalog_odblokowan']=normalize(read(HERE/'Source/r8/katalog-odblokowan-r8.json'))
    plan['harmonogram_odblokowan']=read(HERE/'Source/r8/harmonogram-r8.json')
    west_road(plan)
    parcel_moves=arrange(plan,registry)
    objects = plan['layout_ogrodu']['obiekty']
    ids = {o['id']: o for o in objects}
    lots = [o for o in objects if o['typ'] == 'odblokowanie']
    # A continuous ground silhouette makes every parcel legible even where r7
    # fence artwork has gaps. Reservations and their approach graph stay intact.
    for lot in lots:
        lot['w2_obrys'] = {'ciagly': True, 'wypelnienie': '#91B16C',
                            'krawedz': '#6B8051', 'grubosc_u': .045}
    ids['S']['rezerwacja_W4'] = {'footprint': [1.8, 1.2], 'front': '+y',
                                'droga': 'P01', 'dojscie': 'P-stall',
                                'brama_klientow': 'G-SW'}
    # These two foreground silhouettes cover the west stall in Camera.Render.
    # Keep the stall, its client, roads and protected objects at their r7 positions.
    for item_id,x,y in [('W',4.2,17.0),('DB15',7.41,16.71)]:
        o=ids[item_id];o['x'],o['y']=x,y
        o['sortowanie']['kotwica']=list(center(o))
    removable=obstacles(plan,registry)
    # Replace ten trees and twenty shrubs with the r8 clearing silhouettes;
    # preserve the displaced originals in metadata, never delete source art.
    substituted=[]
    for obstacle in removable:
        role={'drzewo':'gaj','krzak':'krzak'}.get(obstacle['rodzaj_przeszkody'])
        if role is None:continue
        source=min((o for o in objects if o.get('rola_slotu')==role),
                   key=lambda o:(math.dist(project(center(o)),project(center(obstacle))),o['id']))
        obstacle['zastepuje_dekoracje']=source['id'];substituted.append(source);objects.remove(source)
    plan['w2_odlozone'].extend(substituted)
    # Add to the existing fourteen groves, using only registered original art.
    # Stable IDs and a local RNG make this independent of editor/random state.
    additions=[]
    groups=[(g['id'],[('gaj',1),('krzak',3),('rabata_kwiatowa',2)])
            for g in plan['krajobraz_r8']['gaje']]
    groups += [(f'PODSZYT-W2-{i:02}',[('krzak',12),('laka_kwiatowa',20),('rabata_kwiatowa',6)])
               for i in range(1,len(UNDERGROWTH)+1)]
    for gi,(group,counts) in enumerate(groups,1):
        for role,count in counts:
            templates=sorted((o for o in objects if o.get('rola_slotu')==role),key=lambda o:o['id'])
            if role=='rabata_kwiatowa':
                templates=sorted((o for o in objects if o.get('rejestr')=='w2-24'),key=lambda o:o['id'])
            for index in range(count):
                o=copy.deepcopy(templates[(gi+index)%len(templates)])
                o.update(id=f'W2-Z-{gi:02}-{role}-{index+1:02}',nazwa=role.replace('_',' '),
                         rola_slotu=role,rola_dekoracji='krajobraz',gaj=group,w2_dosadzenie=True)
                o.pop('parent',None)
                o['sortowanie']['tie_break']=o['id']
                additions.append(o)
    objects.extend(additions)
    plan['w2_budowa'] = {'kontrakt': 'W2-r7-zachod', 'seed': SEED,
        'source_sha256': sha(HERE/'Source/r8/PLAN-r8.json'),
        'oddzielna_scena': 'Assets/Scenes/W2/W2Farma.unity',
        'poprawki': ['ciągłe obrysy 20 łąk', 'zwarta zieleń z prześwitami',
                     'W4 przy zachodniej drodze poza osią domu',
                     'asymetryczne działki i przebudowane dojścia bez kolizji'],
        'dosadzenia': [o['id'] for o in additions], 'cel_pustej_trawy_pct': [45,60],
        'runda':9,'parcel_moves':parcel_moves,'poziomy':'unikalne, według odległości od domu; nie niżej niż katalog r8',
        'wydanie': False, 'ekonomia': 'harmonogram r8; działki Soon, bez aktywności i zakupów'}
    # A construction authorization applies only to this new scene. The original
    # plan's apply_allowed/unity_allowed remain false, with their meaning intact.
    moving = sorted((o for o in objects if o.get('rola_slotu') in
                     dict(CLUSTERS)), key=lambda o: o['id'])
    moving_ids = {o['id'] for o in moving}
    space = Space()
    signs=Space();entries={e['id']:e for e in registry['assety']}
    for o in objects:
        if str(o.get('asset','')).endswith('/lock-sign.png') or o in removable:
            a,b,c,d=visual_box(o,entries)
            signs.add((a-.16,b-(.5 if o in removable else .12),c+.16,d+.12))
    for o in objects:
        if o['id'] not in moving_ids and o['typ'] not in ('granica', 'roslina'):
            space.add((o['x'], o['y'], o['x']+o['w'], o['y']+o['h']))
    space.add((-.7, -.7, 20.7, 20.7))
    for p in plan['layout_ogrodu']['sciezki']:
        hw = p['szerokosc_kafelki']/2 + .12
        for a, b in zip(p['punkty'], p['punkty'][1:]):
            space.add((min(a[0],b[0])-hw, min(a[1],b[1])-hw,
                       max(a[0],b[0])+hw, max(a[1],b[1])+hw))
    groves = plan['krajobraz_r8']['gaje']
    centres = {g['id']: tuple(sum(project(center(ids[i]))[k]
                       for i in g['obiekty'])/len(g['obiekty']) for k in (0,1))
               for g in groves}
    left,top,right,_=plan['definicja_kadru']['granice_rzutowane_XY_u']
    pixel_u=(right-left)/1080
    centres.update({f'PODSZYT-W2-{i:02}':(left+x*pixel_u,-top-y*pixel_u)
                    for i,(x,y) in enumerate(UNDERGROWTH,1)})
    plan['w2_budowa']['kepy_podszytu']={k:list(v) for k,v in centres.items() if k.startswith('PODSZYT')}
    rng = random.Random(SEED)
    moves = []
    # Trees first, then undergrowth and meadow clumps. Each grove keeps an open
    # east-facing wedge; the rest of the map has broad uninterrupted clearings.
    for role, radius in CLUSTERS:
        for o in [x for x in moving if x['rola_slotu'] == role]:
            before = center(o)
            group = o.get('gaj') or min(centres, key=lambda g:
                math.dist(project(before), centres[g]))
            cx, cy = centres[group]
            for attempt in range(6000):
                angle = rng.uniform(.48, 2*math.pi-.48)
                distance = radius * (.65 if group.startswith('PODSZYT') else 1) * math.sqrt(rng.random())
                wx, wy = cx+math.cos(angle)*distance, cy+math.sin(angle)*distance*.8
                x, y = inverse((wx,wy))
                b = (x-o['w']/2, y-o['h']/2, x+o['w']/2, y+o['h']/2)
                candidate=dict(o,x=b[0],y=b[1])
                if space.free(b) and signs.free(visual_box(candidate,entries)):
                    o['x'], o['y'] = round(b[0],5), round(b[1],5)
                    # Use the rounded position for the spatial index and sorting.
                    x,y = center(o)
                    space.add((o['x'],o['y'],o['x']+o['w'],o['y']+o['h']))
                    o['sortowanie']['kotwica'] = [x,y]
                    o['gaj_w2'] = group
                    moves.append({'id':o['id'],'przed':list(before),'po':[x,y],'gaj':group})
                    break
            else:
                raise RuntimeError('Brak miejsca w zwartym gaju: '+o['id'])
    # Entrance markers can reuse the same art without being parcel signs.
    # Repair only their actual overlaps after planting, preserving the accepted
    # distribution and RNG sequence of all unaffected plants.
    all_signs=Space()
    for o in objects:
        if str(o.get('asset','')).endswith('/lock-sign.png'):
            a,b,c,d=visual_box(o,entries);all_signs.add((a-.12,b-.12,c+.12,d+.12))
    for o in moving:
        if all_signs.free(visual_box(o,entries)):continue
        group=o['gaj_w2'];cx,cy=centres[group];radius=dict(CLUSTERS)[o['rola_slotu']]
        repair_rng=random.Random(f'{SEED}:sign-clearance:{o["id"]}')
        for attempt in range(6000):
            angle=repair_rng.uniform(.48,2*math.pi-.48)
            distance=radius*(.65 if group.startswith('PODSZYT') else 1)*math.sqrt(repair_rng.random())
            x,y=inverse((cx+math.cos(angle)*distance,cy+math.sin(angle)*distance*.8))
            candidate=dict(o,x=round(x-o['w']/2,5),y=round(y-o['h']/2,5))
            b=(candidate['x'],candidate['y'],candidate['x']+o['w'],candidate['y']+o['h'])
            if not space.free(b) or not all_signs.free(visual_box(candidate,entries)):continue
            o.update(x=candidate['x'],y=candidate['y']);space.add(b)
            o['sortowanie']['kotwica']=list(center(o))
            next(m for m in moves if m['id']==o['id'])['po']=list(center(o))
            break
        else:raise RuntimeError('Brak miejsca poza rysunkiem tabliczki: '+o['id'])
    # r10: move only S and its own spur AFTER the deterministic r9 planting.
    # Other object positions and the main roads remain identical to r9.
    from layout_r9 import translate, route, trim_attachment
    stall=ids['S'];translate(stall,-12.75-stall['x'],-stall['y'])
    stall['podejscie']=stall['klient']=[-11.85,1.6]
    stall['rezerwacja_W4']['droga']='P7-zachod-laka'
    spur=next(p for p in plan['layout_ogrodu']['sciezki'] if p['id']=='P-stall')
    spur['punkty']=route([-10,2.75],stall['klient'],objects,spur['szerokosc_kafelki'])
    trim_attachment(spur,[p for p in plan['layout_ogrodu']['sciezki'] if p is not spur])
    # r11: W7-drogowskaz is an entrance waymarker remnant reusing lock-sign.png;
    # No unlock catalogue/schedule entry exists. Its own approach loses its
    # only target when the marker is removed; archive both, after planting so
    # the accepted RNG sequence and every other object/path stay unchanged.
    drogowskaz=ids['W7-drogowskaz']
    objects.remove(drogowskaz)
    plan['w2_odlozone'].append(entrance_source)
    entrance_path=next(p for p in plan['layout_ogrodu']['sciezki'] if p['id']=='P7-wjazd-zachodni')
    plan['w2_odlozone_sciezki']=[copy.deepcopy(entrance_path)]
    plan['layout_ogrodu']['sciezki'].remove(entrance_path)
    plan['w2_budowa'].update(runda=11,poziomy='kolejno według odległości w kratkach od środka rdzenia (10,10); minima i harmonogram r8 zachowane')
    from layout_r12 import refine
    refine(plan, registry)
    from layout_r13 import refine as zone_layout
    zone_layout(plan, registry)
    moves=[{'id':o['id'],'po':list(center(o)),'strefa':o.get('strefa')} for o in plan['layout_ogrodu']['obiekty'] if o.get('strefa')]
    return plan, registry, moves


def sprite_meta(path, ppu, pivot=(.5,.5)):
    """New derivatives only. Existing meta files are immutable."""
    meta = Path(str(path)+'.meta')
    guid = hashlib.md5(('ember-w2:'+str(path.relative_to(ROOT))).encode()).hexdigest()
    if meta.exists():
        assert re.search(r'^guid: (\w+)', meta.read_text(), re.M)[1] == guid
        return
    meta.write_text(f'''fileFormatVersion: 2
guid: {guid}
TextureImporter:
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureType: 8
  textureShape: 1
  alphaIsTransparency: 1
  alphaSource: 1
  spriteMode: 1
  spritePixelsToUnits: {ppu}
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: {pivot[0]}, y: {pivot[1]}}}
  maxTextureSize: 8192
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  textureCompression: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: {guid}
    internalID: 0
    secondaryTextures: []
    nameFileIdTable: {{}}
''')


def bake_roads(plan):
    paths = plan['layout_ogrodu']['sciezki']
    all_points = [project(p) for path in paths for p in path['punkty']]
    left = math.floor(min(x for x,y in all_points)-2)
    right = math.ceil(max(x for x,y in all_points)+2)
    bottom = math.floor(min(y for x,y in all_points)-2)
    top = math.ceil(max(y for x,y in all_points)+2)
    size = ((right-left)*PPU, (top-bottom)*PPU)
    narrow=Image.new('L',size);wide=Image.new('L',size)
    degrees = defaultdict(int)
    for p in paths:
        for a,b in zip(p['punkty'],p['punkty'][1:]):
            degrees[tuple(a)] += 1; degrees[tuple(b)] += 1
    def pixel(p):
        x,y = project(p)
        return ((x-left)*PPU,(top-y)*PPU)
    for p in paths:
        if p.get('nawierzchnia_r16')=='kamienie w trawie':continue
        hw = p['szerokosc_kafelki']/2
        draw=ImageDraw.Draw(wide if p['szerokosc_kafelki']>.6 else narrow)
        for a,b in zip(p['punkty'],p['punkty'][1:]):
            dx,dy = b[0]-a[0],b[1]-a[1]; length=math.hypot(dx,dy)
            ux,uy = dx/length,dy/length
            ea = hw if degrees[tuple(a)]>1 else 0
            eb = hw if degrees[tuple(b)]>1 else 0
            aa = (a[0]-ux*ea,a[1]-uy*ea);bb=(b[0]+ux*eb,b[1]+uy*eb)
            corners=[(aa[0]-uy*hw,aa[1]+ux*hw),(bb[0]-uy*hw,bb[1]+ux*hw),
                     (bb[0]+uy*hw,bb[1]-ux*hw),(aa[0]+uy*hw,aa[1]-ux*hw)]
            draw.polygon([pixel(q) for q in corners], fill=255)
    # The market is a physical paved surface in the coverage union, not grass tint.
    ImageDraw.Draw(wide).polygon([pixel(q) for q in plan['strefa_targu']['wielokat']], fill=255)
    # R7 calls for a shared soft outer edge at the full phone's scale, not a
    # staircase of .125-tile corners. The centre/width of the ribbon is unchanged.
    mask=ImageChops.lighter(wide.filter(ImageFilter.GaussianBlur(3.0)),
                           narrow.filter(ImageFilter.GaussianBlur(.75)))
    # Reuse the actual interior colours/texture of the owned path sprite. One
    # union mask and shared outer rim: no dark ladder of overlapping tile edges.
    src_path = ROOT/'Assets/ImportedEmber/decorations_path_default.png'
    source = Image.open(src_path).convert('RGB')
    sw,sh = source.size
    patch = source.crop((sw*.40,sh*.40,sw*.60,sh*.60)).resize((64,64))
    texture = Image.new('RGBA',size)
    for y in range(0,size[1],64):
        for x in range(0,size[0],64): texture.paste(patch,(x,y))
    inner=mask.filter(ImageFilter.MinFilter(3))
    rim=ImageChops.subtract(mask,inner)
    texture.paste((136,112,75,255),(0,0),rim)
    plaza=Image.new('L',size);ImageDraw.Draw(plaza).polygon([pixel(q) for q in plan['strefa_targu']['wielokat']],fill=255)
    paving=Image.new('RGBA',size,'#D8C28F');pd=ImageDraw.Draw(paving)
    bounds=plaza.getbbox();rng=random.Random('r13-market-paving')
    for row,y in enumerate(range(bounds[1]-18,bounds[3]+18,18)):
        for x in range(bounds[0]-36,bounds[2]+36,36):
            xx=x+(18 if row%2 else 0);colour=rng.choice(['#D8C28F','#DECBA0','#D3BD8D','#DCC79B'])
            pd.polygon([(xx,y),(xx+18,y+9),(xx,y+18),(xx-18,y+9)],fill=colour,outline='#BDA778')
    texture.paste(paving,(0,0),plaza)
    texture.putalpha(mask)
    from layout_r16 import paint_stones
    paint_stones(plan,texture,mask,pixel,PPU)
    path=ART/'roads.png';texture.save(path);sprite_meta(path,PPU)
    return {'asset':str(path.relative_to(ROOT)),'center':[(left+right)/2,(bottom+top)/2],
            'size_u':[right-left,top-bottom],'ppu':PPU,'sha256':sha(path),
            'source':str(src_path.relative_to(ROOT)), 'source_sha256':sha(src_path),
            'geometry':'te same osie, szerokości i przedłużenia węzłów co PlanLogicValidator'}


def bake_ground(plan,roads):
    """Allowed W2 ground layer: warm sage, soft tones, worn market apron.

    This is surface colour only, never included in occupied/grass coverage.
    """
    cx,cy=roads['center'];hw,hh=[v/2+6 for v in roads['size_u']]
    entries={e['id']:e for e in read(DATA/'w2.registry.json')['assety']}
    for o in plan['layout_ogrodu']['obiekty']:
        if o.get('rejestr') not in entries or not o.get('rysuj',True):continue
        a,b,c,d=visual_box(o,entries);hw=max(hw,abs(a-cx)+1,abs(c-cx)+1);hh=max(hh,abs(b-cy)+1,abs(d-cy)+1)
    boxes=[visual_box(o,entries) for o in plan['layout_ogrodu']['obiekty'] if o.get('rejestr') in entries and o.get('rysuj',True) and o['typ']!='roslina']
    x0=min(b[0] for b in boxes);x1=max(b[2] for b in boxes);y0=min(b[1] for b in boxes);y1=max(b[3] for b in boxes)
    whole_h=max((y1-y0)/2,(x1-x0)/(2*1080/2340))+1.2
    hw=max(hw,abs((x0+x1)/2-cx)+whole_h*1080/2340+1)
    hh=max(hh,abs((y0+y1)/2-cy)+whole_h+1)
    w,h=round(hw*2*16),round(hh*2*16)
    rng=random.Random('W2-ground-r12')
    small=Image.new('L',(37,79));small.putdata([rng.randrange(90,166) for _ in range(37*79)])
    noise=small.resize((w,h),Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(24))
    im=Image.merge('RGB',tuple(noise.point(lambda v,base=base:round(base+(v-128)*.10)) for base in (168,199,115))).convert('RGBA')
    def pixel(q):
        x,y=project(q);return ((x-cx+hw)*16,(cy+hh-y)*16)
    # Irregular, translucent patches merge planting beds into the common soil.
    patch=Image.new('RGBA',(w,h));d=ImageDraw.Draw(patch)
    for o in plan['layout_ogrodu']['obiekty']:
        role=o.get('rola_slotu')
        if role not in ('gaj','staw_ozdobny'):continue
        x,y=pixel(center(o));rx=18 if role=='gaj' else 35;ry=rx*.45
        d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=(119,153,85,22 if role=='gaj' else 45))
    patch=patch.filter(ImageFilter.GaussianBlur(7));im=Image.alpha_composite(im,patch)
    d=ImageDraw.Draw(im)
    # Market paving is baked with roads and counted as occupied.
    # Sparse blades, small and low contrast; not uniform decorations.
    for _ in range(3500):
        x=rng.randrange(w);y=rng.randrange(h)
        d.line((x-1,y+1,x,y-1,x+1,y+1),fill=(151,183,100,255),width=1)
    path=ART/'ground-r12.png';im.save(path);sprite_meta(path,16)
    return {'asset':str(path.relative_to(ROOT)),'center':[cx,cy],'size_u':[hw*2,hh*2],
        'sha256':sha(path),'base':'#A8C773','coverage':False,'seed':'W2-ground-r12'}


def bake_shadows(registry):
    """Contact follows the real lower alpha edge, including legs and ground rims.

    A pond/meadow is on the ground: no tall-object oval and no long cast.
    Source pixels, importers and pivots remain immutable.
    """
    result={}
    flat={'r13-rush','r13-crate','r13-seeds','w2-9','w2-21','w2-23','w2-24','w2-25','r6-asset-27','r6-asset-28','r6-asset-29','r7-asset-32','r7-asset-33'}
    trunks={'w2-19','w2-22','w2-26','w2-20','r7-asset-34','r7-asset-35'}
    for e in registry['assety']:
        if not e.get('sprite') or not e.get('do_sceny') or e['id']=='stragan-archiwalny-r6':continue
        w,h=e['rozmiar_px'];x0,y0,x1,y1=e['alfa_px']
        upp=e['skala'].get('wzgledem_domu',1)*4.4/(x1-x0+1)
        vh=(y1-y0+1)*upp
        alpha=Image.open(ROOT/e['sprite']).convert('RGBA').getchannel('A')
        # Alpha contour sampled from the original, never its transparent canvas.
        profile=[]
        for x in range(x0,x1+1):
            ys=[y for y in range(y0,y1+1) if alpha.getpixel((x,y))>=128]
            if not ys:continue
            y=max(ys)
            if e['id'] in trunks and y<y1-(y1-y0)*.12:continue
            profile.append(((x+.5-e['pivot'][0]*w)*upp,(h-y-1-e['pivot'][1]*h)*upp))
        if not profile:raise RuntimeError('No solid contact edge: '+e['id'])
        lowest=min(y for x,y in profile)
        bottom=[x for x,y in profile if y<=lowest+2*upp]
        mid=sum(bottom)/len(bottom)
        contact=list(min(profile,key=lambda q:abs(q[0]-mid) if q[1]<=lowest+upp else math.inf))
        is_flat=e['id'] in flat or e.get('rodzina_r14') in ('flower','tuft')
        cast=(vh*(.025 if is_flat else .22),-vh*(.025 if is_flat else .22)*.35)
        pad=.09;left=min(x for x,y in profile)-pad;right=max(x for x,y in profile)+cast[0]+pad
        bottom=min(y for x,y in profile)+cast[1]-pad;top=max(y for x,y in profile)+pad
        scale=128/(right-left);size=(128,max(16,math.ceil((top-bottom)*scale)))
        bottom=top-size[1]/scale  # Pixel-to-world transform is exact in both axes.
        im=Image.new('L',size);d=ImageDraw.Draw(im)
        def pixel(q):return ((q[0]-left)*scale,(top-q[1])*scale)
        width=max(2,round(.035*scale))
        for q in profile:
            d.line([pixel(q),pixel((q[0]+cast[0],q[1]+cast[1]))],fill=150,width=width)
        im=im.filter(ImageFilter.GaussianBlur(max(.6,.025*scale)))
        d=ImageDraw.Draw(im)
        for q in profile:
            px,py=pixel(q);d.ellipse((px-1,py-1,px+1,py+1),fill=255)
        px,py=map(round,pixel(contact));d.ellipse((px-2,py-2,px+2,py+2),fill=255)
        rgba=Image.new('RGBA',size,(255,255,255));rgba.putalpha(im)
        path=ART/('shadow-'+e['id']+'.png');rgba.save(path)
        sprite_meta(path,scale)
        result[e['id']]={'asset':str(path.relative_to(ROOT)),
            'center':[(left+right)/2,(bottom+top)/2], 'size_u':[right-left,top-bottom],
            'contact':contact,'profile_samples':len(profile),'cast':list(cast),'height_u':vh,
            'grounded':True,'contact_alpha_min':128,'flat':is_flat,'darkening':.38,
            'multiply_rgb':[.63,.62,.69],'source':e['sprite'],'sha256':sha(path)}
    return result


def bake_level_numbers(plan,registry):
    """Only digits, baked on the W4 board's unchanged 512px canvas.

    Keep them inside the wood to the right of the padlock. This is typography
    from the existing font, without a dynamic TextMesh/font atlas in the scene.
    Level values remain proposals in the source plan, not economy approval.
    """
    font_path=ROOT/'Assets/Fonts/Baloo2-Bold.ttf'
    sign_path=ROOT/'Assets/ImportedEmber/Inbox/Props/lock-sign.png'
    sign=next(e for e in registry['assety'] if e.get('sprite')==str(sign_path.relative_to(ROOT)))
    font=ImageFont.truetype(str(font_path),96)
    levels=sorted({2}|{o['poziom_propozycja_W7'] for o in plan['layout_ogrodu']['obiekty'] if o['typ']=='odblokowanie'})
    result={}
    for level in levels:
        glyph=Image.new('RGBA',(256,192))
        ImageDraw.Draw(glyph).text((12,12),str(level),font=font,fill='#5C3D2E')
        glyph=glyph.crop(glyph.getbbox())
        glyph=glyph.resize((round(glyph.width*56/glyph.height),56),Image.Resampling.LANCZOS)
        glyph=glyph.rotate(-math.degrees(math.atan(.5)),resample=Image.Resampling.BICUBIC,expand=True)
        image=Image.new('RGBA',(512,512));image.alpha_composite(glyph,(278-glyph.width//2,278-glyph.height//2))
        path=ART/f'level-{level}.png';image.save(path);sprite_meta(path,100,tuple(sign['pivot']))
        result[str(level)]={'asset':str(path.relative_to(ROOT)),'sha256':sha(path),'alpha_bbox_px':list(image.getbbox())}
    write(DATA/'level-numbers.json',{'font':str(font_path.relative_to(ROOT)),'font_sha256':sha(font_path),
          'board':str(sign_path.relative_to(ROOT)),'board_sha256':sha(sign_path),'canvas':[512,512],
          'centre_px':[278,278],'glyph_height_px':56,'levels':result,
          'note':'Unikalny proponowany poziom r10 na desce W4; minimum katalogu r8, odległość w kratkach od środka rdzenia; brak nazw, L i gwiazdki.'})


def bake_costs():
    font=ImageFont.truetype(str(ROOT/'Assets/Fonts/Baloo2-Bold.ttf'),56)
    for cost in (15,25,35):
        im=Image.new('RGBA',(144,80));d=ImageDraw.Draw(im)
        d.rounded_rectangle((2,2,141,77),radius=18,fill='#FFF0CF',outline='#5C3D2E',width=4)
        d.text((72,36),f'−{cost}',font=font,anchor='mm',fill='#5C3D2E')
        path=ART/f'cost-{cost}.png';im.save(path);sprite_meta(path,100)


def main():
    ART.mkdir(parents=True,exist_ok=True)
    p,r,moves=compose()
    write(DATA/'w2.plan.json',p);write(DATA/'w2.registry.json',r)
    roads=bake_roads(p);ground=bake_ground(p,roads);shadows=bake_shadows(r)
    bake_level_numbers(p,r)
    # Old cost PNGs remain as archived derivatives; no labels are generated.
    manifest={'seed':SEED,'source_plan_sha256':sha(HERE/'Source/r8/PLAN-r8.json'),
              'source_registry_sha256':sha(HERE/'Source/r8/rejestr-r8.json'),
              'plan_sha256':sha(DATA/'w2.plan.json'),'registry_sha256':sha(DATA/'w2.registry.json'),
              'roads':roads,'ground':ground,'shadows':shadows,'moves':moves,
              'shadow_reference':'/workspace/hayday/POMIARY.md §11',
              'r8_inputs':read(HERE/'Source/r8/pochodzenie.json'),
              'notes':'W2 r16 na r8: grupy 3–7 kwiatów, przezroczyste kępy trawy, krzewy kwitnące, kamienne dojścia do stawów i zamknięty ul przy kłódce L15, plac odsunięty od działki 10;  czytelne kępy dwóch łąk, sad w rzędach, dwa zagajniki, miedze ze zbiorami, spokojne stawy i lasy na skrajach; targ Locked L2 ze sprzedawcą, koszami, donicami i drugim zablokowanym stoiskiem. Kontakt dolnej alfy, bez kolizji podstaw/dróg; W1/v3 i kamera bez zmian. Bez Unity i akceptacji wyglądu.'}
    write(DATA/'build.json',manifest)
    print(f'W2: {len(p["layout_ogrodu"]["obiekty"])} rekordów, {len(moves)} przesunięć zieleni, {len(shadows)} masek cieni')


if __name__=='__main__': main()
