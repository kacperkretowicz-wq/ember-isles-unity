#!/usr/bin/env python3
"""Deterministic r8 derivative. Originals/importers, v3 and r7 remain untouched."""
import copy
import hashlib
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Tools/SceneLoop/Composition'

def prepare():
    plan = json.loads((OUT/'w1-r7.plan.json').read_text())
    reg = json.loads((OUT/'w1-r7.registry.json').read_text())
    entries = {e['id']: e for e in reg['assety']}
    layout = plan['layout_ogrodu']
    objects = {o['id']: o for o in layout['obiekty']}
    house_h = 4.4 * 442 / 496
    def add(id, path, width, base, family):
        e = copy.deepcopy(entries['w4-kwietnik'])
        im = Image.open(ROOT/path).convert('RGBA')
        x0,y0,x1,y1 = im.getchannel('A').getbbox()
        upp = width/(x1-x0)
        e.update(id=id,nazwa=id,sprite=path,rozmiar_px=list(im.size),alfa_px=[x0,y0,x1-1,y1-1],
                 podstawa=base,pivot=[.5,(im.height-y1+(sum(base)/4*.65)/upp)/im.height],
                 skala={'wymiar':'szerokosc','wzgledem_domu':width/4.4},
                 zrodlo_statusu='W1-r8, istniejący oryginał; odbiór wizualny oczekuje',
                 uwagi='Oryginał świata bez twarzy; kwalifikacja wizualna r8. Bez ikon i zmian importera.',
                 rodzina=family,sha256=hashlib.sha256((ROOT/path).read_bytes()).hexdigest())
        reg['assety'].append(e);entries[id]=e
    add('r8-laka-chlodna','Assets/ImportedEmber/Inbox/Props/bd-meadow-cool_2x-1cf639d77280.png',1.18,[1.25,1.25],'kwietna')
    add('r8-laka-ciepla','Assets/ImportedEmber/Inbox/Props/bd-meadow-warm_2x-2b9d371aaaae.png',1.35,[1.4,1.4],'kwietna')
    add('r8-donica-rozowa','Assets/ImportedEmber/decorations_planter_default.png',.66,[.65,.65],'kwietna')
    add('r8-donica-kremowa','Assets/ImportedEmber/decorations_planter_sage.png',.60,[.6,.6],'kwietna')
    add('r8-jablon','Assets/ImportedEmber/estate_a5-03p2-apple-summer.png',1.78,[1.1,1.1],'sad')
    add('r8-roza-krzew','Assets/ImportedEmber/estate_w7-tr-2-wild_rose_bush-summer.png',1.10,[.9,.9],'krzew')
    add('r8-klodka','Assets/ImportedEmber/Inbox/Props/lock-sign.png',.88,[.5,.5],'targ')
    # Keep the original stone bed, with distinct original species/shapes between repeats.
    entries['w4-kwietnik']['rodzina']='kwietna'
    choices={
        'W403':('r8-donica-rozowa',3.35,8.8), 'W405':('r8-donica-kremowa',6.8,.9),
        'W407':('r8-laka-chlodna',2.28,1.3), 'W408':('w4-kwietnik',4.30,1.16),
        'W409':('r8-donica-rozowa',2.38,3.58), 'W410':('r8-laka-ciepla',4.38,3.44),
        'W411':('r8-laka-ciepla',1.25,12.28), 'W412':('r8-laka-chlodna',3.30,12.18),
        'W413':('w4-kwietnik',1.18,14.28), 'W414':('r8-donica-rozowa',3.8,14.85),
        # r8d: the complete stone bed cannot clear the raised fence inside G09
        # with its original scale/pivot. Place it in the adjacent planting field,
        # clear of P07/P04 and removed before future beds are purchased.
        'W418':('r8-laka-chlodna',14.30,18.32), 'W419':('w4-kwietnik',10.80,13.75),
        'R7-rabaty-obrzeza-01':('r8-laka-ciepla',20.3,14.6),
        'R7-rabaty-obrzeza-02':('r8-donica-kremowa',20.65,9.0),
        'R7-rabaty-obrzeza-03':('r8-donica-rozowa',16.25,20.6),
        'R7-rabaty-obrzeza-04':('r8-laka-chlodna',18.08,20.61)}
    for id,(rid,x,y) in choices.items():
        o=objects[id];o.update(rejestr=rid,x=x,y=y,w=entries[rid]['podstawa'][0],h=entries[rid]['podstawa'][1])
    objects['W419'].pop('w_rezerwacji') # No longer occupies the G09 reservation.
    # Move only the offending tree along the screen vertical, preserving its size
    # and the rest of the grove; the whole canopy clears both fence rails.
    objects['R7-gaj-dolny-01'].update(x=22.35,y=24.25)
    # Orchards behind the house and the east fence; woodland remains outside the farm.
    for id in ['W401','W424','W427','W430']:
        objects[id]['rejestr']='r8-jablon'
    for id in ['W406','W425','W428','R7-gaj-prawy-05','R7-gaj-dolny-04']:
        objects[id]['rejestr']='r8-roza-krzew'
    # A small asymmetry in each outer grouping, never in the protected core.
    objects['R7-gaj-dolny-04']['y']=22.72
    market=objects['G03']
    market.update(nazwa='Stragan — zamknięty plac targowy',typ='odblokowanie',stan='zamkniete',
                  x=7.1,y=10.95,w=4.2,h=1.7,wejscie=[8.8,12.65],klient=[8.8,12.95],
                  asset_po_otwarciu=market.pop('asset'),poziom=1,
                  odblokowanie={'etap':'wczesny_samouczek','system':'T13/T14','stan_start':'Locked','zakup_w_W1':False})
    market['rezerwacja_W4'].update(footprint=[4.2,1.7],zrodlo='Decyzja Kacpra 22:39: duży zamknięty plac, W4 zachowany jako przyszły asset')
    layout['obiekty'].append(dict(id='R8-targ-klodka',typ='dekoracja',nazwa='Tabliczka kłódki placu targowego',
        rejestr='r8-klodka',x=8.55,y=12.02,w=.5,h=.5,stan='start',wazny=True,w_rezerwacji='G03',strefa='targ'))
    layout['strefy_W1_r8']=[
        dict(id='rdzen',opis='Dom, sześć oryginalnych grządek, stół i Basia — chronione'),
        dict(id='sad',opis='Jabłonie za domem oraz przy wschodnim płocie'),
        dict(id='laka',opis='Nieregularne grupy bylin, róż i donic przy dojściach i rezerwach'),
        dict(id='targ',obiekt='G03',opis='Zamknięty plac przy zachodniej drodze; kłódka od startu'),
        dict(id='dzialki',obiekty=['G08','G09'],opis='Miejsca na szklarnię i nowe uprawy; ozdoby ustępują po zakupie'),
        dict(id='staw',opis='Istniejąca strefa mapy v3 poza kadrem W1; bez zmiany jej położenia')]
    for o in layout['obiekty']:
        if o['typ']=='dekoracja' and 'strefa' not in o:
            rid=o.get('rejestr','')
            o['strefa']='sad' if rid=='r8-jablon' else 'laka' if entries.get(rid,{}).get('rodzina')=='kwietna' else 'obrzeze'
    entries['trawa']['styl'].update(kolor='#B0CA83',kolor_poza='#A8C17E',wariacja_r8=True)
    # Shared, explicit grounding contract: original alpha bottom, no changes to pivots.
    for e in reg['assety']:
        if not(e.get('sprite') and e.get('do_sceny') and e.get('rola')=='swiat'):continue
        im=Image.open(ROOT/e['sprite']).convert('RGBA');a=im.getchannel('A')
        bottoms=[]
        for x in range(im.width):
            col=a.crop((x,0,x+1,im.height));bbox=col.point(lambda v:255 if v>=128 else 0).getbbox()
            if bbox:bottoms.append([x,im.height-bbox[3]])
        low=min(y for x,y in bottoms)
        # Only basal contours, excluding upper foliage/eaves: measured in source pixels.
        band=max(8,round((e['alfa_px'][3]-e['alfa_px'][1]+1)*.24))
        samples=[b for b in bottoms if b[1]<=low+band]
        e['kontakt_r8']={'dol_px':low,'pas_px':band,'offset_u':[0,0],'promien_u':.035,
                          'rzut_u':[.055,-.035],'alfa':.265,'probki':samples}
    plan['status']='W1-r8: różnorodne strefy i kontakt alfy z gruntem; zamknięty plac targowy, podgląd bez Unity'
    plan['zmiany_W1_r8']={'baza':'w1-r7, zachowana','decyzje':'Kacper 22:36–22:44',
        'chronione':'v3, rdzeń i źródła/importery W4 bez zmian','targ':'Zastępuje gotowy stragan tylko w pochodnym podglądzie W1; system odblokowania T13/T14',
        'bramka_wygladu':'FAIL kontaktu/lewitacji => NIE; nowy render Unity oczekuje'}
    for name,data in [('w1-r8.plan.json',plan),('w1-r8.registry.json',reg)]:
        (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
    print('Prepared W1-r8; original sources retained')

if __name__=='__main__':prepare()
