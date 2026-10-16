"""Functional W2 landscape: named habitats, open lawns, a furnished west market.

All coordinates are projected through the unchanged phone. Source art/importers,
protected core, parcel positions and unlock economy are immutable. Displaced
records are archived in the plan; no asset is deleted.
"""
import copy
import math
import random
import re
from PIL import Image
from layout_r12 import NATURE, ground_box, box, overlap, roads


def refine(plan, registry):
    from prepare import ROOT, center, project, inverse, visual_box, sha
    from layout_r9 import translate
    objects=plan['layout_ogrodu']['obiekty'];ids={o['id']:o for o in objects}
    entries={e['id']:e for e in registry['assety']}
    left,top,right,_=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(right-left)
    def tile(px,py):return inverse((left+px/k,-top-py/k))
    def pixel(q):
        x,y=project(q);return (x-left)*k,(-y-top)*k
    def at(o,q):
        o['x'],o['y']=round(q[0]-o['w']/2,5),round(q[1]-o['h']/2,5)
        o['sortowanie']['kotwica']=list(center(o));o['sortowanie']['tie_break']=o['id']
        return o
    # Reuse original, world-scale assets, never contact-sheet/UI crops.
    def register(key,path,scale,base,pivot=None):
        src=ROOT/path;im=Image.open(src).convert('RGBA');w,h=im.size
        a,b,c,d=im.getchannel('A').point(lambda v:255 if v>=16 else 0).getbbox()
        e=copy.deepcopy(entries['w2-21']);e.update(id=key,nazwa=key,sprite=path,
            rozmiar_px=[w,h],alfa_px=[a,b,c-1,d-1],podstawa=base,
            pivot=pivot or [.5,(h-d)/h],guid=re.search(r'^guid: (\w+)',(ROOT/(path+'.meta')).read_text(),re.M)[1],
            zrodlo_statusu='R13: istniejący asset świata, do odbioru wyglądu; bez modyfikacji oryginału',
            pochodzenie_r13={'asset':path,'sha256':sha(src),'licencja':'repo — zasoby właściciela (D12/D19)','nowa_generacja':False})
        e['skala']['wzgledem_domu']=scale
        registry['assety'].append(e);entries[key]=e
    register('r13-crate','Assets/ImportedEmber/decorations_harvest_crate_default.png',.24,[.70,.50])
    register('r13-seeds','Assets/ImportedEmber/decorations_seed_chest_default.png',.24,[.65,.50])
    register('r13-pot','Assets/ImportedEmber/decorations_planter_default.png',.14,[.40,.40])
    register('r13-vendor','Assets/ImportedEmber/a5-zdzislaw-whole.png',.17,[.30,.30])
    register('r13-conifer','Assets/ImportedEmber/conifer.png',.25,[.28,.28])
    # A separate derived registry entry gives the same owned bench its park
    # purpose; original furniture contracts and importer stay immutable.
    from prepare import ART, sprite_meta
    park_path=ART/'park-bench-r13.png'
    park_path.write_bytes((ROOT/'Assets/ImportedEmber/bench.png').read_bytes())
    sprite_meta(park_path,100)
    register('r13-park-bench',str(park_path.relative_to(ROOT)),.22,[1.04,.51],entries['w2-6']['pivot'])
    from r13_assets import reeds
    register('r13-rush',reeds(),.17,[.38,.38])
    entries['r13-rush']['pochodzenie_r13'].update(nowa_generacja=False,zrodlo='Tools/SceneLoop/W2/reeds-r13.svg',metoda='proceduralna geometria wektorowa; zgoda r13 22:44, 0 kredytów')
    template=next(o for o in objects if o.get('rola_slotu')=='krzak')
    def new(item_id,key,role,zone):
        e=entries[key];o=copy.deepcopy(template)
        for field in ('parent','w_rezerwacji','gaj','gaj_w2','wariant_r12_zrodlo','podejscie','stopy'):
            o.pop(field,None)
        o.update(id=item_id,nazwa=role.replace('_',' '),typ='mebel' if key in ('w2-5','w2-6') else 'dekoracja',asset=e['sprite'],rejestr=key,
            w=e['podstawa'][0],h=e['podstawa'][1],szerokosc_D=e['skala']['wzgledem_domu'],
            rola_slotu=role,rola_dekoracji='krajobraz',strefa=zone,w2_dosadzenie=True,chroniony=False)
        return o
    # Keep the entire 20x20 core byte-for-byte; archive the uniform scatter,
    # including decorative trees in locked lots (they were not removable).
    removed=[o for o in objects if (o.get('rola_slotu') in NATURE and not o.get('oczyszczanie')
        and not (0<=center(o)[0]<=20 and 0<=center(o)[1]<=20)) or o['id'].startswith('TARG-')]
    plan['w2_odlozone'].extend(copy.deepcopy(removed))
    removed_ids={o['id'] for o in removed};objects[:]=[o for o in objects if o['id'] not in removed_ids]
    for lot in [o for o in objects if o['typ']=='odblokowanie']:
        lot['r13_sloty_zrodlowe']=copy.deepcopy(lot['sloty'])
        lot['sloty']=[i for i in lot['sloty'] if i not in removed_ids]
        if 'drzewa' in lot:lot['drzewa']=[i for i in lot['drzewa'] if i not in removed_ids]
    paths=plan['layout_ogrodu']['sciezki']
    plan['w2_odlozone_sciezki'].extend(copy.deepcopy([p for p in paths if p['id'].startswith('P-targ-')]))
    paths[:]=[p for p in paths if not p['id'].startswith('P-targ-')]
    # An actual paved surface, separately measured as occupied (bake_roads).
    market_pixels=[[100,800],[335,760],[460,868],[340,975],[100,890],[100,800]]
    ids['S']['strefa']='TARG-W2'
    market=plan['strefa_targu'];market.update(wielokat=[list(tile(*q)) for q in market_pixels],
        podloze='#D8C28F',pokrycie='utwardzony plac: unia alf z drogami, bez doliczania cieni',
        sprzedawca='TARG-sprzedawca',towar=['TARG-skrzynka-1','TARG-skrzynka-2'],nasiona='TARG-nasiona',
        funkcja='Duży osobny targ: sprzedaż, nasiona i odpoczynek przy zachodniej drodze, L2 przed działkami.')
    sign=copy.deepcopy(ids['TARG-lock']);at(sign,tile(203,937));sign['strefa']='TARG-W2';objects.append(sign)
    equipment=[('TARG-lawka','w2-6','wyposazenie_targu',260,808),
        ('TARG-stol','w2-5','wyposazenie_targu',215,843),
        ('TARG-sprzedawca','r13-vendor','sprzedawca_targu',208,842),
        ('TARG-skrzynka-1','r13-crate','towar_targu',366,903),
        ('TARG-skrzynka-2','r13-crate','towar_targu',410,866),
        ('TARG-nasiona','r13-seeds','nasiona_targu',365,825),
        ('TARG-donica-1','r13-pot','kwiaty_targu',174,841),
        ('TARG-donica-2','r13-pot','kwiaty_targu',357,942)]
    for item_id,key,role,px,py in equipment:
        o=at(new(item_id,key,role,'TARG-W2'),tile(px,py));objects.append(o)
    bench=next(o for o in objects if o['id']=='TARG-lawka')
    table=next(o for o in objects if o['id']=='TARG-stol')
    at(table,[center(bench)[0],bench['y']+bench['h']+.1+table['h']/2])
    market['wyposazenie']=[o[0] for o in equipment]
    # The existing customer spur still reaches the front of S. Optional seats
    # have explicit, short branches in the same road graph, never a loop.
    furniture={o['id']:o for o in objects if o['id'] in ('TARG-lawka','TARG-stol')}
    from layout_r9 import attach, trim_attachment
    for item_id in ('TARG-lawka','TARG-stol'):
        o=furniture[item_id];o['podejscie']=[o['x']-.18,center(o)[1]]
        path={'id':'P-'+item_id.lower(),'szerokosc_kafelki':.20,'typ':'dojscie'}
        attach(path,o['podejscie'],paths,objects);trim_attachment(path,paths);paths.append(path)
    # Explicit habitats: only two meadow islands; orchard rows in one place.
    zones=[{'id':'RDZEN','typ':'farma','box':[0,0,20,20]},
        {'id':'SAD','typ':'sad','origin':[-14.5,-14.5],'rows':5,'columns':6,'spacing':2.25},
        {'id':'LAKA-N','typ':'laka','center_px':[480,175],'radius_px':[125,105]},
        {'id':'LAKA-S','typ':'laka','center_px':[455,1915],'radius_px':[170,185]},
        {'id':'POLANA-N','typ':'polana','center_px':[620,355],'radius_px':[100,60]},
        {'id':'POLANA-S','typ':'polana','center_px':[560,1470],'radius_px':[100,65]},
        {'id':'LAS-W','typ':'las','side':'west'}, {'id':'LAS-E','typ':'las','side':'east'}]
    ponds=[o for o in objects if o.get('rola_slotu')=='staw_ozdobny']
    for o in ponds:
        o['strefa']=o['id'];zones.append({'id':o['id'],'typ':'staw','center_px':list(pixel(center(o))),
            'polana_radius_px':[142,108],'max_krzewy':0})
    plan['strefy_r13']=zones
    fixed=[o for o in objects if not o.get('oczyszczanie') and o.get('rola_slotu') not in NATURE
        and o['typ'] not in ('granica','roslina')]
    lots=[o for o in objects if o['typ']=='odblokowanie']
    fences=[box(o) for o in objects if o.get('rola_slotu')=='plot_dzialki']
    blocked=[box(o) for o in fixed if o.get('rola_slotu') not in ('plot_dzialki','tabliczka_lock_sign','tabliczka_targu')]
    blocked.extend([(-.7,-.7,20.7,20.7)])
    # Conservative ground area around the pond, even for taller decorations.
    placed=[(ground_box(o,entries),box(o)) for o in objects if o.get('rola_slotu')=='kwiaty_targu' or o in ponds]
    ribbons=roads(plan,.10)
    signs=[visual_box(o,entries) for o in objects if o.get('asset','').endswith('/lock-sign.png') or o['id']=='S']
    def in_market(q):
        x,y=pixel(q);inside=False
        for a,b in zip(market_pixels,market_pixels[1:]):
            if (a[1]>y)!=(b[1]>y) and x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0]:inside=not inside
        return inside
    def safe(o,parent=None,pond_details=False):
        gb=ground_box(o,entries);base=box(o);vb=visual_box(o,entries)
        if in_market(center(o)) or any(in_market((x,y)) for x in (gb[0],gb[2]) for y in (gb[1],gb[3])):return False
        if any(overlap(gb,b) or overlap(base,b) for b in ribbons):return False
        if any((overlap(gb,b) or overlap(base,b)) and b!=(box(parent) if parent else None) for b in blocked):return False
        if any(overlap(gb,g,.05) or overlap(base,b,.05) for g,b in placed):return False
        if any(overlap(gb,f,.08) for f in fences) or any(overlap(vb,s,.12) for s in signs):return False
        px,py=pixel(center(o))
        if not pond_details and any(((px-z['center_px'][0])/z['polana_radius_px'][0])**2+
            ((py-z['center_px'][1])/z['polana_radius_px'][1])**2<1 for z in zones if z['typ']=='staw'):return False
        if any(((px-z['center_px'][0])/z['radius_px'][0])**2+((py-z['center_px'][1])/z['radius_px'][1])**2<1 for z in zones if z['typ']=='polana'):return False
        return True
    def keep(o):
        placed.append((ground_box(o,entries),box(o)));objects.append(o)
    # Exactly the 50 original clearing records, now consciously inside their
    # named parcels, clear of signs/fences. No additional decorative trees there.
    obstacles=[o for o in objects if o.get('oczyszczanie')];objects[:]=[o for o in objects if not o.get('oczyszczanie')]
    for o in sorted(obstacles,key=lambda o:o['id']):
        lot=ids[o['przy_dzialce']];rng=random.Random('r13-obstacle:'+o['id'])
        for attempt in range(20000):
            q=[rng.uniform(lot['x']+.65,lot['x']+lot['w']-.65),rng.uniform(lot['y']+.65,lot['y']+lot['h']-.65)]
            at(o,q);gb=ground_box(o,entries)
            if gb[0]<lot['x']+.4 or gb[2]>lot['x']+lot['w']-.4 or gb[1]<lot['y']+.4 or gb[3]>lot['y']+lot['h']-.4:continue
            if not safe(o,lot,True):continue
            o.pop('w_rezerwacji',None)
            o.update(strefa=lot['id'],rola_dekoracji='dzialka',
                funkcja_r13='Czytelna przeszkoda do usunięcia przed zagospodarowaniem działki')
            keep(o);break
        else:raise RuntimeError('r13 obstacle has no safe parcel base: '+o['id'])
    # Calm shoreline: rushes/rocks/one bench, with the rest of the ellipse clear.
    for pond in ponds:
        px,py=pixel(center(pond))
        details=[('r13-park-bench','lawka_stawu',-100,28),('r13-rush','trzciny_stawu',-76,-60),
            ('r13-rush','trzciny_stawu',76,-55),('w2-21','kamien_stawu',84,45)]
        for i,(key,role,dx,dy) in enumerate(details):
            o=new(f'{pond["id"]}-oprawa-{i}',key,role,pond['id']);rng=random.Random(o['id'])
            for attempt in range(3000):
                q=tile(px+dx+rng.uniform(-30,30),py+dy+rng.uniform(-24,24));at(o,q)
                if safe(o,pond_details=True):keep(o);break
            else:raise RuntimeError('r13 shoreline '+o['id'])
    # Fruit species live exclusively here; grid positions are exact, rows can
    # have gaps for existing parcel approaches but never random relocation.
    orchard=next(z for z in zones if z['id']=='SAD');members=[]
    for row in range(orchard['rows']):
        for col in range(orchard['columns']):
            key='w2-22' if row%2 else 'w2-26';o=new(f'R13-SAD-{row}-{col}',key,'drzewo_sadu','SAD')
            at(o,[orchard['origin'][0]+col*orchard['spacing'],orchard['origin'][1]+row*orchard['spacing']])
            if not safe(o):continue
            o.update(rzad=row,kolumna=col);keep(o);members.append(o['id'])
    orchard['obiekty']=members
    # Flower carpets are only two coherent patches, with a limited palette in
    # each. There are no isolated flower stamps in the intervening lawns.
    for zone in [z for z in zones if z['typ']=='laka']:
        rng=random.Random(zone['id']);cx,cy=zone['center_px'];rx,ry=zone['radius_px'];members=[]
        for index in range(220):
            key='r6-asset-28' if zone['id']=='LAKA-N' else 'r6-asset-29'
            o=new(f'R13-{zone["id"]}-{index:03}',key,'laka_kwiatowa',zone['id'])
            for attempt in range(180):
                x,y=rng.uniform(-1,1),rng.uniform(-1,1)
                if x*x+y*y>1:continue
                at(o,tile(cx+x*rx,cy+y*ry))
                if safe(o):keep(o);members.append(o['id']);break
        zone['obiekty']=members
    # Irregular forest belts, denser at the frame edge, no flowers or fruit
    # trees. A stratified lattice prevents a repeated radial grove motif.
    rng=random.Random('r13-forest')
    for side in ('W','E'):
        zone=next(z for z in zones if z['id']=='LAS-'+side);members=[]
        for iy,py in enumerate(range(-55,2430,37)):
            for ix,edge in enumerate(range(-65,267,36)):
                # A few deep bays around the core and ponds, otherwise continuous.
                limit=220+36*math.sin(py/173)+22*math.sin(py/81)
                if 1030<py<1360:limit=138
                if edge>limit:continue
                if edge>160 and rng.random()<.36:continue
                px=edge if side=='W' else 1080-edge
                px+=rng.uniform(-9,9);yy=py+rng.uniform(-9,9)
                key='r13-conifer' if rng.random() < (.55 if side=='W' and py>1400 else .22) else 'w2-19'
                o=new(f'R13-LAS-{side}-{iy:02}-{ix:02}',key,'gaj',zone['id']);at(o,tile(px,yy))
                if safe(o):keep(o);members.append(o['id'])
        zone['obiekty']=members
    # Shrubs belong to the forest floor, rocks to its verge. Their spacing is
    # driven by accepted forest trees, not uniform random map-wide scattering.
    for side in ('W','E'):
        trees=[o for o in objects if o.get('strefa')=='LAS-'+side and o.get('rola_slotu')=='gaj']
        rng=random.Random('r13-understory:'+side)
        for index,tree in enumerate(trees[::3]):
            px,py=pixel(center(tree));key='w2-20' if index%3 else 'r7-asset-34'
            o=new(f'R13-PODSZYT-{side}-{index:03}',key,'krzak','LAS-'+side)
            for attempt in range(25):
                at(o,tile(px+rng.uniform(-30,30),py+rng.uniform(12,30)))
                if safe(o):keep(o);break
    plan['status']='W2 budowa r13 na źródłach r8: strefy, polany i duży zachodni targ L2; bez akceptacji wyglądu i bez aktywnej ekonomii.'
    plan['w2_budowa'].update(runda=13,strefy=[z['id'] for z in zones],
        zalozenie_r13='las tylko skraje, jeden sad w rzędach, dwie łąki, polany i spokojne stawy; wszystkie stare rekordy zachowane w archiwum',
        dosadzenia=[o['id'] for o in objects if o.get('w2_dosadzenie')])
    # Keep metadata free of obsolete claims about fourteen radial groves.
    plan['w2_budowa'].pop('kepy_podszytu',None)
    return plan
