#!/usr/bin/env python3
"""Reproducible W1-r4 preview, from the retained r3 inputs; never changes v3 or source artwork."""
import json
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Tools/SceneLoop/Composition'
p=json.loads((OUT/'w1-r3.plan.json').read_text())
r=json.loads((OUT/'w1-r3.registry.json').read_text())
l=p['layout_ogrodu']; by={o['id']:o for o in l['obiekty']}
# Reach the illustrated porch boards (source pixel about 150,377), rather than the abstract base corner.
by['G01']['wejscie']=[9.85,9.59]
for path in l['sciezki']:
 path['szerokosc_kafelki']=.82
 if path['id']=='P02': path['punkty']=[[5.5,10.5],[7.1,10.5],[7.1,10.02],[9.85,10.02],[9.85,9.59]]
 # This aisle fits between the unchanged table and six protected beds.
 if path['id']=='P01':path['szerokosc_kafelki']=.62
 if path['id']=='P11':path['szerokosc_kafelki']=.52
 for point in path['punkty']:
  if point[1]==10:point[1]=10.055
# Tight reservation, identical centre and unchanged sprite scale/pivot.
by['G05'].update(x=13.98,y=7.945,w=1.04,h=.51)
# Full, existing world drawings. No icon assembly, PNG edits, new importers or generated art.
house=next(a for a in r['assety'] if a['id']=='dom')
grid=r['siatka']; house_w=r['odniesienie']['szerokosc_kafelki']*grid['tile_width']
house_h=house_w*(house['alfa_px'][3]-house['alfa_px'][1]+1)/(house['alfa_px'][2]-house['alfa_px'][0]+1)
def asset(id,path,basis,height):
 im=Image.open(ROOT/path).convert('RGBA'); box=im.getchannel('A').getbbox(); x0,y0,x1,y1=box
 upp=height*house_h/(y1-y0)
 # Base front at the lowest opaque row; retain the complete picture and its lighting.
 pivot_y=(im.height-y1+(sum(basis)*grid['tile_height']/4)/upp)/im.height
 a=dict(id=id,nazwa=id,sprite=path,rola='swiat',do_sceny=True,status='zatwierdzony',
 zrodlo_statusu='Istniejący oryginał repo; zlecenie właściciela W1-r4 16.10.2026; odbiór całego kadru oczekuje',
 typy=['dekoracja'],rozmiar_px=list(im.size),alfa_px=[x0,y0,x1-1,y1-1],
 skala=dict(wymiar='wysokosc',wzgledem_domu=height),pivot=[.5,pivot_y],kotwica='srodek_podstawy',podstawa=basis,
 cien=dict(tryb='podstawa',szerokosc=1.08,wysokosc=1.,przesuniecie=[.12,.10]),warstwa='World',ysort=True,
 uwagi='Pełny sprite świata, bez przerysowania; ozdoba podglądu W1-r4.')
 r['assety'].append(a)
asset('w4-drzewo','Assets/ImportedEmber/gold-tree.png',[1.1,1.1],.60)
asset('w4-krzew','Assets/ImportedEmber/gold-bush.png',[.9,.9],.21)
asset('w4-glaz','Assets/ImportedEmber/decorations_stone_default.png',[.65,.65],.15)
asset('w4-kwietnik','Assets/ImportedEmber/decorations_stone_bed_variant.png',[1.6,1.6],.24)
def deco(id,reg,x,y,until=None,reservation=None):
 e=next(a for a in r['assety'] if a['id']==reg);w,h=e['podstawa']
 o=dict(id=id,typ='dekoracja',nazwa=reg,rejestr=reg,x=x,y=y,w=w,h=h,stan='start',wazny=False,
 zrodlo='W1-r4: zagospodarowanie zachodnich pól i obrzeża, decyzja właściciela 16.10')
 if until:o['do_zakupu']=until
 if reservation:o['w_rezerwacji']=reservation
 l['obiekty'].append(o)
# Upper west pocket, clear of G08's greenhouse reservation and of P02/P03.
deco('W401','w4-drzewo',1.15,6.5)
deco('W402','w4-krzew',2.85,7.2)
deco('W403','w4-kwietnik',3.1,8.3)
deco('W404','w4-glaz',1.1,8.6)
deco('W405','w4-kwietnik',6.,1.2)
deco('W406','w4-krzew',6.2,3.1)
# The marked empty parcels also show real, removable garden artwork. Their reservation
# remains solid to paths/NPC; only contained decorative placeholders may share that ground.
deco('W407','w4-kwietnik',2.2,1.2,reservation='G08')
deco('W408','w4-kwietnik',4.2,1.2,reservation='G08')
deco('W409','w4-kwietnik',2.2,3.2,reservation='G08')
deco('W410','w4-kwietnik',4.2,3.2,reservation='G08')
deco('W418','w4-kwietnik',14.2,18.2,1,'G09')
deco('W419','w4-kwietnik',16.2,18.2,1,'G09')
# Lower west pocket: decoration slots return to the bought bed pair at its actual purchase.
deco('W411','w4-kwietnik',1.2,12.2,2)
deco('W412','w4-kwietnik',3.2,12.2,2)
deco('W413','w4-kwietnik',1.2,14.2,1)
deco('W414','w4-kwietnik',3.2,14.2,1)
deco('W415','w4-drzewo',1.4,16.3,3)
deco('W416','w4-krzew',3.25,16.4,3)
deco('W417','w4-glaz',4.1,17.35,3)
# Permanent border planting outside every future 24-bed reservation and every gate.
for id,reg,x,y in [
 ('W421','w4-drzewo',7.6,18.9),('W422','w4-krzew',9.2,19.0),('W423','w4-glaz',10.6,19.0),
 ('W424','w4-drzewo',18.65,3.0),('W425','w4-krzew',18.85,4.7),('W426','w4-glaz',18.85,6.2),
 ('W427','w4-drzewo',.75,4.8),('W428','w4-krzew',18.85,15.25),('W429','w4-glaz',18.85,16.7),
 ('W430','w4-drzewo',9.8,1.3),('W431','w4-krzew',9.8,3.2)]:deco(id,reg,x,y)
p['status']='W1-r4: pochodny niezapisany podgląd; mapa v3 i kanoniczne PlanSceny nietknięte'
for name,data in [('w1-r4.plan.json',p),('w1-r4.registry.json',r)]:
 (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print('Prepared W1-r4 preview only')
