#!/usr/bin/env python3
"""Explicit W1 review composition, derived from read-only canonical inputs; never applies a scene."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Tools/SceneLoop/Composition'
p=json.loads((ROOT/'Docs/Plan/PlanSceny/ogrod.plan.json').read_text())
r=json.loads((ROOT/'Docs/Plan/PlanSceny/assety.json').read_text())
l=p['layout_ogrodu'];by={o['id']:o for o in l['obiekty']}
def shift(o,dx,dy):
 o['x']+=dx;o['y']+=dy
 for k in ['wejscie','podejscie','stopy','klient']:
  if k in o:o[k]=[o[k][0]+dx,o[k][1]+dy]
# Move the house 97 px left at the unchanged sprite scale. Re-seat the craft group.
shift(by['G01'],-.55,.55);shift(by['G02'],-.55,.55)
# The path centre stops half its width outside the house footprint, flush with the front door.
by['G01']['wejscie']=[8.95,9.82]
by['G03'].update(x=8.0,y=10.6,w=2.,h=1.2,wejscie=[9.,11.8],klient=[9.,12.1])
by['G04'].update(x=13.8,y=8.8,podejscie=[14.3,9.8])
by['G05'].update(x=13.5,y=7.7,podejscie=[15.5,8.2])
by['G06'].update(x=12.9,y=8.995,podejscie=[13.205,9.605])
by['G07'].update(x=14.9,y=9.75,stopy=[15.2,10.05])
# All six protected sprite scales and the grid spacing stay identical. Translate the preview block up 0.4u.
for o in l['obiekty']:
 if o['id'].startswith('A') and o['typ']=='grzadka':shift(o,-.62,-.62)
for o in l['obiekty']:
 if o['id'].startswith('C') and o['typ']=='grzadka':shift(o,-1.,0.)
# The near pair marker sits along the lower-left edge of the visible block, as in the v3 start collage.
by['G09'].update(x=14.,y=18.,podejscie=[13.5,18.])
paths=[]
def path(id,pts,w=.52,stage=0):paths.append(dict(id=id,typ='sciezka',szerokosc_kafelki=w,punkty=pts,od_zakupu=stage))
path('P01',[[0,10.5],[5.5,10.5],[5.5,12.2],[12.88,12.2],[12.88,10],[17.88,10],[17.88,8.5],[20,8.5]])
# P02 reaches the door without placing its 0.52-tile ribbon under G01.
path('P02',[[5.5,10.5],[7.1,10.5],[7.1,9.82],[8.95,9.82]])
# P03 terminates at the greenhouse unlock marker.
path('P03',[[5.5,10.5],[5.5,5.5],[4,5.5],[4,5]])
path('P04',[[5.5,12.2],[5.5,18.5],[13.5,18.5],[13.5,20]])
path('P05',[[9,12.2],[9,11.8]])
path('P07',[[12.88,12.2],[12.88,16.88],[17.88,16.88],[17.88,10]])
# P08 reaches the lower pair marker and connects to P04.
path('P08',[[12.88,16.88],[13.5,16.88],[13.5,18.5]])
path('P09',[[12.88,10],[12.5,10],[12.5,.5],[14.5,.5],[14.5,0]])
path('P11',[[14.3,10],[14.3,9.76]])
path('P12',[[17.88,8.5],[17.88,8.2],[15.5,8.2]])
path('P14',[[5.5,11.5],[.5,11.5],[.5,18.5],[5.5,18.5]])
path('P15',[[5.5,13.5],[12.88,13.5]],stage=4)
path('P16',[[14.5,.5],[17.5,.5],[17.5,8.2]],stage=7)
l['sciezki']=paths
# Waiting slots use existing connected ground, with no purposeless extra spurs.
l['odnogi_zatok']=[]
for b in l['zatoki_npc']:
 b['stopy']={'W1':[6.7,10.05],'W2':[5.5,10.5],'W3':[18.5,8.5]}[b['id']]
l['nakladki'][0].update(tekst='Szklarnia · Poziom 5 · 420')
l['nakladki'][1].update(tekst='Para · 40',kotwica=[14.,18.])
# P13 was removed with the redundant spur. Basia now uses the connected main path.
basia=next(t for t in l['ruch_npc']['trasy'] if t['id']=='Basia')
basia['wejscie']=['NE','P09','P01','BAS']
basia['sprzedaz']=['BAS','P01','J','P04','P05','STR']
p['status']='W1-r3: niezapisany podgląd; kopia pochodna, kanoniczna mapa v3 i PlanSceny nietknięte'
# The runtime variant masks two lateral accessories from the original illustration, without editing its PNG/importer.
# Metadata describes the retained illustration and the new reserved footprint.
for a in r['assety']:
 if a['id']=='stragan':
  a.update(podstawa=[2.,1.2],alfa_px=[34,4,409,375],uwagi='W1-r3: centralna lada i markiza; maska bocznych dodatków w W1SpriteVariants; oryginał tylko do odczytu.',zrodlo_statusu='Decyzja Kacpra 16.10; wariant maskowany w niezapisanym podglądzie, odbiór wizualny oczekuje')
  a['pivot']=[.481,.355]
  a['cien']['szerokosc']=1.1
 for k in ['uwagi','status_assetu']:
  if a['id']=='stragan' and k in a and 'beczk' in a[k].lower():raise ValueError('ambiguous metadata')
OUT.mkdir(exist_ok=True)
for name,data in [('w1-r3.plan.json',p),('w1-r3.registry.json',r)]:
 (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print('Prepared derived preview only:',OUT)
