#!/usr/bin/env python3
"""Independent functional-zone audit, with measured phone coordinates; no Unity."""
import argparse
from collections import Counter
from pathlib import Path
from prepare import read,write,DATA,center,project,visual_box
from layout_r12 import box,overlap


def inspect(plan,registry):
    objects=plan['layout_ogrodu']['obiekty'];entries={e['id']:e for e in registry['assety']}
    ids={o['id']:o for o in objects};zones=plan.get('strefy_r13',[]);findings=[]
    left,top,right,_=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(right-left)
    def px(o):
        x,y=project(center(o));return (x-left)*k,(-y-top)*k
    def fail(rule,item,detail):findings.append({'rule':rule,'id':item.get('id','mapa'),'detail':detail})
    def core(o):return 0<=o['x'] and o['x']+o['w']<=20 and 0<=o['y'] and o['y']+o['h']<=20
    def ellipse(o,z,r='radius_px'):
        q=px(o);return sum(((q[i]-z['center_px'][i])/z[r][i])**2 for i in (0,1))<=1.0001
    if Counter(z['typ'] for z in zones)!={'farma':1,'sad':1,'laka':2,'polana':2,'las':2,'staw':2,'zagajnik':2}:fail('strefy',{},'Niepełny podział funkcji')
    planting=[o for o in objects if not core(o) and o.get('rola_slotu') in {'gaj','krzak','drzewo_sadu','laka_kwiatowa','rabata_kwiatowa'}]
    for o in planting:
        z=next((z for z in zones if z['id']==o.get('strefa')),None)
        if not z:fail('przypisanie_strefy',o,'Nasadzenie poza jawną strefą');continue
        role=o['rola_slotu']
        if role in {'laka_kwiatowa','rabata_kwiatowa'} and (z['typ']!='laka' or not ellipse(o,z)):fail('rozsyp_kwiatow',o,'Kwiaty poza dwiema łąkami')
        if role=='drzewo_sadu':
            if z['typ']!='sad' or o.get('parent') or any(abs(center(o)[i]-z['origin'][i]-o.get(('kolumna','rzad')[i],-100)*z['spacing'])>.001 for i in (0,1)):
                fail('rzedy_sadu',o,'Drzewo poza jednym sadem albo poza rzędem')
        if role in {'gaj','krzak'} and (z['typ']!='las' or min(px(o)[0],1080-px(o)[0])>295):fail('las_na_polanie',o,'Las/podszyt poza skrajami')
        for lawn in [z for z in zones if z['typ']=='polana']:
            if ellipse(o,lawn):fail('polana',o,'Nasadzenie na spokojnej polanie')
        for pond in [z for z in zones if z['typ']=='staw']:
            if ellipse(o,pond,'polana_radius_px'):fail('gaszcz_stawu',o,'Nasadzenie w spokojnym otoczeniu wody')
    for z in [z for z in zones if z['typ']=='staw']:
        roles=Counter(o.get('rola_slotu') for o in objects if o.get('strefa')==z['id'])
        if not (roles['trzciny_stawu']>=2 and roles['lawka_stawu']==1 and roles['kamien_stawu']>=1):fail('oprawa_stawu',z,'Brak trzcin/kamienia/ławki')
    for lot in [o for o in objects if o['typ']=='odblokowanie']:
        for o in objects:
            if o.get('rola_slotu') not in {'gaj','krzak','drzewo_sadu','przeszkoda_do_oczyszczenia'}:continue
            if overlap(box(o),box(lot)) and (not o.get('oczyszczanie') or o.get('przy_dzialce')!=lot['id']):fail('przeszkody_dzialek',o,'Przypadkowe nasadzenie wewnątrz działki '+lot['id'])
    market=plan.get('strefa_targu',{});poly=market.get('wielokat',[])
    area=abs(sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(poly,poly[1:])))/2
    if area<110:fail('duzy_targ',market,f'Plac ma tylko {area:.2f} kratek²')
    equipment=[o for o in objects if o.get('strefa')=='TARG-W2']
    roles=Counter(o.get('rola_slotu') for o in equipment)
    if not (roles['sprzedawca_targu']==1 and roles['towar_targu']>=2 and roles['nasiona_targu']>=1 and roles['wyposazenie_targu']>=2 and roles['kwiaty_targu']>=2):
        fail('wyposazenie_targu',market,'Brak sprzedawcy/towaru/nasion/mebli/donic')
    for o in equipment:
        a,b,c,d=visual_box(o,entries)
        if min((a-left)*k,(right-c)*k,(-d-top)*k,2340-(-b-top)*k)<24:fail('kadr_targu',o,'Alfa wyposażenia za blisko krawędzi telefonu')
    vendor=next((o for o in equipment if o.get('rola_slotu')=='sprzedawca_targu'),None)
    if vendor and any(o is not vendor and overlap(visual_box(vendor,entries),visual_box(o,entries)) for o in equipment):
        fail('sprzedawca_przesloniety',vendor,'Alfa sprzedawcy nachodzi na wyposażenie')
    for a in equipment:
        for b in equipment:
            if a['id']<b['id'] and overlap(box(a),box(b)):fail('podstawy_targu',a,'Wspólna podstawa z '+b['id'])
    return findings


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);args=parser.parse_args()
    p=read(DATA/'w2.plan.json');r=read(DATA/'w2.registry.json');f=inspect(p,r)
    write(args.out,{'pass':not f,'FAIL':len(f),'method':'offline functional zone audit; not Unity','findings':f,
        'zones':p.get('strefy_r13'),'counts':dict(Counter(o.get('strefa','rdzen/infrastruktura') for o in p['layout_ogrodu']['obiekty']))})
    print(len(f),'FAIL',args.out);return bool(f)

if __name__=='__main__':raise SystemExit(main())
