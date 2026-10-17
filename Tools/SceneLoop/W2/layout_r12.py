"""Close-view quality pass. Existing artwork only; all transforms are W2 instances."""
import copy
import math
import random

NATURE = {'gaj','krzak','laka_kwiatowa','rabata_kwiatowa','kamien','przeszkoda_do_oczyszczenia','drzewo_sadu','soliter','kwietnik_rozwidlenia','drogowskaz','drzewo_zagajnika','miedza','snop_zboza','skrzynia_zbiorow','podszyt_laki','krzew_kwitnacy_laki','pasieka_rezerwa'}


def overlap(a,b,pad=0):
    return a[0]<b[2]+pad and a[2]>b[0]-pad and a[1]<b[3]+pad and a[3]>b[1]-pad


def box(o):
    return o['x'],o['y'],o['x']+o['w'],o['y']+o['h']


def ground_box(o, entries):
    """Conservative contact area, distinct from an upright tree's canopy."""
    from prepare import center, project, inverse, visual_box
    e=entries[o['rejestr']];a,b,c,d=visual_box(o,entries)
    if e.get('dolne_18_alfa_r14'):
        x,y=center(o);q=e['dolne_18_alfa_r14'];return (x+q[0],y+q[1],x+q[2],y+q[3])
    role=o.get('rola_slotu');wide=role in {'laka_kwiatowa','rabata_kwiatowa','staw_ozdobny','kwiaty_targu','kwietnik_rozwidlenia','krzew_kwitnacy_laki','podszyt_laki'}
    radius=(c-a)*(.44 if wide else .10 if role in {'gaj','drzewo_sadu','soliter','drzewo_zagajnika'} or o.get('rodzaj_przeszkody')=='drzewo' else .22)
    depth=(d-b)*(.20 if wide else .055)
    cx=(a+c)/2;cy=b+depth
    pts=[inverse((cx+sx*radius,cy+sy*depth)) for sx in (-1,1) for sy in (-1,1)]
    return min(q[0] for q in pts),min(q[1] for q in pts),max(q[0] for q in pts),max(q[1] for q in pts)


def roads(plan,pad=.08):
    return [(min(a[0],b[0])-p['szerokosc_kafelki']/2-pad,
             min(a[1],b[1])-p['szerokosc_kafelki']/2-pad,
             max(a[0],b[0])+p['szerokosc_kafelki']/2+pad,
             max(a[1],b[1])+p['szerokosc_kafelki']/2+pad)
            for p in plan['layout_ogrodu']['sciezki'] for a,b in zip(p['punkty'],p['punkty'][1:])]


def refine(plan, registry):
    from prepare import center, project, inverse, visual_box
    from layout_r9 import translate
    objects=plan['layout_ogrodu']['obiekty'];ids={o['id']:o for o in objects}
    entries={e['id']:e for e in registry['assety']}
    # The plaza is deliberately larger than the stall, with a clear customer apron.
    # Existing western spur is retained; no parcel/minimum/distance changes.
    s=ids['S'];s.update(zablokowany=True,od_poziomu=2,dostepny_w_starcie=False,
        aktywny_w_starcie=False,stan_odblokowania='Locked',etykieta='',
        gospodarka='Odblokowanie w samouczku na poziomie 2, przed działkami; sprzedaż wszystkim klientom.')
    plan['strefa_targu']={'id':'TARG-W2','wielokat':[[-18.9,-3.2],[-10.1,-3.2],[-10.1,3.2],[-18.9,3.2],[-18.9,-3.2]],
        'stragan':'S','dojscie':'P-stall','droga':'P7-zachod-laka','poziom':2,
        'zablokowana_od_startu':True,'samouczek':'pierwsza_sprzedaz','tabliczka':'TARG-lock',
        'podloze':'#D8C28F','funkcja':'Osobny plac sprzedaży i odpoczynku, otwarty front od zachodniej drogi.'}
    sign=copy.deepcopy(next(o for o in objects if o.get('rola_slotu')=='tabliczka_lock_sign'))
    sign.update(id='TARG-lock',nazwa='Kłódka placu targowego',parent='S',rola_slotu='tabliczka_targu',x=-18,y=2.55,
        podejscie=list(s['klient']),w2_dosadzenie=False)
    sign['sortowanie']['kotwica']=list(center(sign));sign['sortowanie']['tie_break']=sign['id'];objects.append(sign)
    # A matching bench/table set from the registry, facing each other, away
    # from the stall/customer lane. The original Basia furniture is untouched.
    for original,item_id,x,y in [('B','TARG-lawka',-15.3,-1.5),('T','TARG-stol',-15.21,-.59)]:
        item=copy.deepcopy(ids[original]);translate(item,x-item['x'],y-item['y'])
        item.update(id=item_id,nazwa='Miejsce odpoczynku na targu',chroniony=False,
                    rola_slotu='wyposazenie_targu',strefa='TARG-W2',w2_dosadzenie=False)
        item['sortowanie']['tie_break']=item_id
        item['podejscie']=[-15.55,-1.245] if original=='B' else [-14.78,.9]
        objects.append(item)
    plan['layout_ogrodu']['sciezki'].append({'id':'P-targ-stolik','punkty':[list(s['klient']),[-14.78,1.6],[-14.78,.9]],
        'szerokosc_kafelki':.35,'typ':'dojscie','nazwa':'Przejście przez plac do stolika'})
    plan['layout_ogrodu']['sciezki'].append({'id':'P-targ-lawka','punkty':[[-14.78,1.6],[-15.65,1.6],[-15.65,-1.245],[-15.55,-1.245]],'szerokosc_kafelki':.2,'typ':'dojscie'})
    for i,(x,y) in enumerate([(-18.1,-2.4),(-16.6,.1),(-16.6,2.1)],1):
        item=copy.deepcopy(ids['DF01']);translate(item,x-item['x'],y-item['y'])
        item.update(id=f'TARG-kwiaty-{i}',rola_slotu='kwiaty_targu',strefa='TARG-W2',chroniony=False,w2_dosadzenie=False)
        item['sortowanie']['tie_break']=item['id'];objects.append(item)
    plan['strefa_targu']['wyposazenie']=['TARG-lawka','TARG-stol','TARG-kwiaty-1','TARG-kwiaty-2','TARG-kwiaty-3']
    # Bottom midpoint of the two support posts, only in this derived registry.
    # Source importer and protected core pivots remain untouched.
    entries['r7-asset-33']['pivot_r8']=entries['r7-asset-33']['pivot']
    entries['r7-asset-33']['pivot']=[.5,.258]
    # Align logical fence axes precisely with the parcel boundary. The source PNG
    # stays intact; the derived registry anchors the midpoint of its posts.
    for o in objects:
        if o.get('rola_slotu')!='plot_dzialki':continue
        lot=ids[o['parent']]
        axis=0 if o['w']>o['h'] else 1
        if axis==0:
            line=min((lot['y'],lot['y']+lot['h']),key=lambda y:abs(y-center(o)[1]))
            o['y']=line-o['h']/2
        else:
            line=min((lot['x'],lot['x']+lot['w']),key=lambda x:abs(x-center(o)[0]))
            o['x']=line-o['w']/2
        o['sortowanie']['kotwica']=list(center(o))
    # Existing species variants, uneven local mixtures; no mirroring of lighting.
    for o in objects:
        role=o.get('rola_slotu');rng=random.Random('r12-species:'+o['id'])
        if role=='gaj':choices=['w2-19','w2-22','w2-26'];weights=[6,2,2]
        elif role=='krzak':choices=['w2-20','r7-asset-34','r7-asset-35'];weights=[6,2,2]
        elif role=='laka_kwiatowa':
            group=o.get('gaj_w2','');warm=sum(map(ord,group))%3!=0
            choices=['r6-asset-28','r6-asset-29','w2-20'];weights=[2,5,3] if warm else [5,2,3]
        else:continue
        e=entries[rng.choices(choices,weights)[0]]
        # Keep object identity; the instance base matches the selected existing variant.
        before=center(o)
        o['wariant_r12_zrodlo']=o['rejestr'];o['rejestr']=e['id'];o['asset']=e['sprite'];o['szerokosc_D']=e['skala']['wzgledem_domu']
        o['w'],o['h']=e['podstawa'];o['x'],o['y']=before[0]-o['w']/2,before[1]-o['h']/2
    # Exclude the entire protected core, parcels, contact areas, roads and sign
    # silhouettes. Relocate only landscape; retain the protected objects verbatim.
    fixed=[o for o in objects if o.get('rola_slotu') not in NATURE and o['typ'] not in ('granica','roslina')]
    blocked=[box(o) for o in fixed if o.get('rola_slotu') not in ('plot_dzialki','tabliczka_lock_sign','tabliczka_targu')]
    blocked += [ground_box(o,entries) for o in fixed if o.get('rola_slotu') in ('staw_ozdobny','kwiaty_targu')]
    blocked += [(-.7,-.7,20.7,20.7),(-19.3,-3.6,-9.7,3.6)]
    rb=roads(plan,.14)
    signs=[visual_box(o,entries) for o in objects if o.get('asset','').endswith('/lock-sign.png') or o['id']=='S']
    nature=[o for o in objects if o.get('rola_slotu') in NATURE and not (0<=center(o)[0]<=20 and 0<=center(o)[1]<=20)]
    # Orchard trees must remain inside their own parcel, at least 0.45 tiles from fence.
    placed=[];changes=[]
    for o in sorted(nature,key=lambda o:(0 if o.get('rola_slotu')=='drzewo_sadu' else 1 if o.get('oczyszczanie') else 2,o['id'])):
        before=center(o);rng=random.Random('r12-space:'+o['id']);cx,cy=project(before)
        parent=ids.get(o.get('parent'));orchard=o.get('rola_slotu')=='drzewo_sadu'
        for attempt in range(18000):
            if attempt==0:candidate=copy.deepcopy(o)
            else:
                radius=min(14, .35+attempt/180)*math.sqrt(rng.random());angle=rng.random()*math.tau
                x,y=inverse((cx+math.cos(angle)*radius,cy+math.sin(angle)*radius*.75))
                candidate=dict(o,x=round(x-o['w']/2,5),y=round(y-o['h']/2,5))
            gb=ground_box(candidate,entries);base=box(candidate);vb=visual_box(candidate,entries)
            if orchard:
                inside=gb[0]>=parent['x']+.45 and gb[2]<=parent['x']+parent['w']-.45 and gb[1]>=parent['y']+.45 and gb[3]<=parent['y']+parent['h']-.45
                if not inside:continue
            if any(overlap(gb,b) or overlap(base,b) for b in rb):continue
            if any(overlap(gb,b) or overlap(base,b) for b in blocked if not (orchard and b==box(parent))):continue
            if any(overlap(gb,b,.03) or overlap(base,b,.03) for b in placed):continue
            if any(overlap(vb,b,.10) for b in signs):continue
            # No lower silhouette can cross a fence even where its logical base is tiny.
            if any(overlap(gb,box(f),.08) for f in fixed if f.get('rola_slotu')=='plot_dzialki'):continue
            o.update(x=candidate['x'],y=candidate['y']);o['sortowanie']['kotwica']=list(center(o));placed.append(gb)
            if math.dist(before,center(o))>.001:changes.append({'id':o['id'],'przed':list(before),'po':list(center(o))})
            break
        else:raise RuntimeError('r12: no safe contact area for '+o['id'])
    plan['w2_budowa'].update(runda=12,przesuniecia_r12=changes,
        strefy=['rdzeń chroniony','sady na zamkniętych parcelach','zróżnicowane skraje lasu','łąki z polanami','stawy w podszycie','zachodni plac targowy'])
    return changes
