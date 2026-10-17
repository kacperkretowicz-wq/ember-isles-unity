"""Independent geometric acceptance of r16; works on actual alpha/positions."""
import argparse
import math
from pathlib import Path
from prepare import DATA,read,write,center,project,inverse,visual_box
from quality_r14 import measure as previous,intersects

PHONE_EQUIPMENT_ROLES={'lawka_stawu','trzciny_stawu','kamien_stawu','soliter',
    'kwietnik_rozwidlenia','drogowskaz','drzewo_zagajnika','miedza','snop_zboza',
    'skrzynia_zbiorow','podszyt_laki','krzew_kwitnacy_laki','pasieka_rezerwa'}


def polygon_distance(a,b):
    if intersects(a,b):return 0
    def point_segment(p,u,v):
        dx,dy=v[0]-u[0],v[1]-u[1];n=dx*dx+dy*dy
        t=max(0,min(1,((p[0]-u[0])*dx+(p[1]-u[1])*dy)/n)) if n else 0
        return math.dist(p,(u[0]+t*dx,u[1]+t*dy))
    return min(point_segment(p,u,v) for one,two in [(a,b),(b,a)] for p in one for u,v in zip(two,two[1:]+two[:1]))


def components(points):
    remaining=set(range(len(points)));groups=[]
    while remaining:
        todo=[remaining.pop()];group=[]
        while todo:
            i=todo.pop();group.append(i)
            near={j for j in remaining if math.dist(points[i],points[j])<=40}
            remaining-=near;todo.extend(near)
        groups.append(group)
    return groups


def measure(plan,registry):
    findings,metrics=previous(plan,registry);objects=plan['layout_ogrodu']['obiekty'];ids={o['id']:o for o in objects}
    entries={e['id']:e for e in registry['assety']};frame=plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(frame[2]-frame[0])
    def pixel(o):
        x,y=project(center(o));return ((x-frame[0])*k,(-y-frame[1])*k)
    def check(rule,ok,detail):
        if not ok:findings.append({'rule':rule,'detail':detail})
    equipment=[]
    for o in objects:
        if o.get('strefa')!='TARG-W2' and o.get('rola_slotu') not in PHONE_EQUIPMENT_ROLES:continue
        a,b,c,d=visual_box(o,entries)
        bounds=[(a-frame[0])*k,(-d-frame[1])*k,(c-frame[0])*k,(-b-frame[1])*k]
        margin=min(bounds[0],bounds[1],1080-bounds[2],2340-bounds[3])
        equipment.append({'id':o['id'],'bounds_px':bounds,'margin_px':margin})
        check('r16_wyposazenie_kadr',margin>=24,f'{o["id"]}: full alpha {bounds}, margin {margin:.4f} px; ≥24 px')
    metrics['r16_equipment_phone']=equipment
    poly=plan['strefa_targu']['wielokat'];lot=ids['X7-09'];sign=ids['X7-09-lock']
    a,b,c,d=visual_box(sign,entries);sign_poly=[inverse(q) for q in [(a,b),(c,b),(c,d),(a,d)]]
    gap=polygon_distance(poly,lot['wielokat']);sign_gap=polygon_distance(poly,sign_poly)
    metrics['r16_market_gap']={'parcel_tiles':gap,'sign_alpha_tiles':sign_gap}
    check('r16_targ_odstep',gap>=1 and sign_gap>=1,f'parcel {gap:.4f}, full sign alpha {sign_gap:.4f}; ≥1 tile each')
    for zone in [z for z in plan['strefy_r13'] if z['typ']=='laka']:
        flowers=[o for o in objects if o.get('strefa')==zone['id'] and o.get('rola_slotu')=='laka_kwiatowa']
        groups=components([pixel(o) for o in flowers]);sizes=sorted(map(len,groups))
        fillers=[o for o in objects if o.get('strefa')==zone['id'] and o.get('rola_slotu')=='podszyt_laki']
        shrubs=[o for o in objects if o.get('strefa')==zone['id'] and o.get('rola_slotu')=='krzew_kwitnacy_laki']
        metrics[zone['id']]['r16_actual_groups']=sizes
        check('r16_kepy_3_7',len(groups)>=4 and all(3<=n<=7 for n in sizes),f'{zone["id"]}: actual components at 40 px: {sizes}')
        check('r16_drobne_krzewy',len(fillers)>=10 and len(shrubs)>=2,f'{zone["id"]}: {len(fillers)} small flowers/grass, {len(shrubs)} large flowering shrubs')
    for pond_id in ('STAW-1','STAW-2'):
        pond=ids[pond_id];x,y=pixel(pond);detail=[o for o in objects if o.get('strefa')==pond_id]
        bank={side:{role:sum(o.get('rola_slotu')==role and (pixel(o)[0]<x)==(side=='left') for o in detail)
            for role in ('trzciny_stawu','kamien_stawu')} for side in ('left','right')}
        metrics[pond_id]={'banks':bank}
        check('r16_staw_obie_strony',all(all(n>=1 for n in roles.values()) for roles in bank.values()),pond_id+': '+str(bank))
        path=next(p for p in plan['layout_ogrodu']['sciezki'] if p['id']=='P-r14-'+pond_id.lower())
        check('r16_staw_kamienie',path.get('nawierzchnia_r16')=='kamienie w trawie',pond_id)
    places=plan.get('miejsca_r16',[])
    check('r16_miejsca',1<=len(places)<=2,'one or two distance-ranked dormant places')
    for place in places:
        o=ids.get(place['id'],{});parent=ids.get(place['dzialka'],{})
        check('r16_miejsce_blokada',o.get('zablokowany') is True and o.get('aktywny_w_starcie') is False and
            o.get('dostepny_w_starcie') is False and o.get('parent')==parent.get('id') and
            place.get('tabliczka')==parent.get('znacznik') and o.get('od_poziomu')==parent.get('poziom_propozycja_W7')==place['poziom'],place['id'])
    return findings,metrics


def inspect(plan,registry):return measure(plan,registry)[0]


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);args=parser.parse_args()
    f,m=measure(read(DATA/'w2.plan.json'),read(DATA/'w2.registry.json'))
    write(args.out,{'pass':not f,'FAIL':len(f),'findings':f,'metrics':m,'method':'offline alpha geometry, not Unity'})
    print(len(f),'FAIL',args.out);raise SystemExit(bool(f))
