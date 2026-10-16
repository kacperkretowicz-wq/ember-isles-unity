#!/usr/bin/env python3
"""W1-r7 from retained r6: west selling bay and grouped border planting. No v3 edits."""
import copy
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Tools/SceneLoop/Composition'
plan = json.loads((OUT / 'w1-r6.plan.json').read_text())
registry = json.loads((OUT / 'w1-r6.registry.json').read_text())
layout = plan['layout_ogrodu']
objects = {o['id']: o for o in layout['obiekty']}
paths = {p['id']: p for p in layout['sciezki']}
layout['stragan_strona'] = 'zachod'
# Scene envelope includes border landscape; G10 remains the same 20x20 farm.
layout.update(w=26, h=26, zakres='Działka G10 20×20 + dekoracyjne otoczenie do 26×26; bez nowych slotów upraw')
objects['G03'].update(x=7.8, y=11.4, wejscie=[8.8, 12.6], klient=[8.8, 12.95])
objects['G03']['rezerwacja_W4'].update(
    droga='P01', brama_klientow='NW', dojscie='P05',
    zrodlo='W1-r7: decyzja koordynatora 16.10, zachodnia droga jak W2 PLAN-r7; pełny raster W4 L1')
# Make room for the counter and the customer; keep every protected object fixed.
for name in ['P01', 'P04', 'P07']:
    paths[name]['punkty'] = [[x, 13.3 if y == 12.2 else y] for x, y in paths[name]['punkty']]
paths['P05']['punkty'] = [[8.8, 13.3], [8.8, 12.95], [8.8, 12.9]]
next(b for b in layout['zatoki_npc'] if b['id'] == 'W1')['stopy'] = [5.5, 12.95]
for route in layout['ruch_npc']['trasy']:
    if route['id'] == 'Basia':
        route['sprzedaz'] = ['BAS', 'P01', 'P05', 'STR']
    elif route['id'] in ['Marek', 'klienci']:
        route['wejscie'] = ['NW', 'P01', 'P05', 'STR']

# An original world fence sprite, at its own measured scale. No importer changes.
fence = copy.deepcopy(next(e for e in registry['assety'] if e['id'] == 'w4-krzew'))
fence_path = 'Assets/ImportedEmber/Inbox/Props/fence-straight_2x-c378933525cf.png'
im = Image.open(ROOT / fence_path)
x0, y0, x1, y1 = im.getchannel('A').getbbox()
height = .15
house_height = 4.4 * 442 / 496
upp = height * house_height / (y1-y0)
fence.update(id='r7-plot', nazwa='Niski płot przy rabatach obrzeża', sprite=fence_path,
             rozmiar_px=list(im.size), alfa_px=[x0,y0,x1-1,y1-1], podstawa=[.28,1.2],
             pivot=[.5, (im.height-y1+1.48*.65/4/upp)/im.height],
             skala={'wymiar':'wysokosc','wzgledem_domu':height},
             zrodlo_statusu='Istniejący oryginał ImportedEmber; zlecenie W1-r7, odbiór kadru oczekuje',
             uwagi='Pełne przęsło, bez odbicia i wycinania; niski płot grupy nasadzeń W1-r7.')
# The diagonal fence's lowest post is left of the canvas centre. Cast from that
# contact toward the right/down, covering the full projected base, not its crown.
fence['cien']['przesuniecie'] = [-.14, .10]
registry['assety'] = [fence if e.get('sprite') == fence_path else e for e in registry['assety']]

def deco(id, reg, x, y, group):
    e = next(e for e in registry['assety'] if e['id'] == reg)
    w, h = e['podstawa']
    layout['obiekty'].append(dict(id=id,typ='dekoracja',nazwa=reg,rejestr=reg,
        x=x,y=y,w=w,h=h,stan='start',wazny=False,gaj=group,
        zrodlo='W1-r7: zwarte nasadzenia z prześwitami przy prawym/dolnym obrzeżu; poza rezerwacjami'))

# Irregular groups of crowns, with open lanes between the groups. Coordinates are
# explicit so that render and all ten purchase-stage lints use the identical layout.
groups = {
    'gaj-prawy': [
        ('w4-drzewo',22.05,10.25),('w4-drzewo',20.55,11.55),
        ('w4-drzewo',22.15,14.25),('w4-drzewo',22.,12.8),
        ('w4-krzew',18.95,11.55),('w4-krzew',20.6,10.3),
        ('w4-krzew',19.15,14.25)],
    'gaj-dolny-prawy': [
        ('w4-drzewo',22.25,16.5),('w4-drzewo',23.4,18.1),
        ('w4-drzewo',21.7,18.75),('w4-krzew',21.,17.),
        ('w4-krzew',20.25,18.4),('w4-krzew',22.,20.2)],
    'gaj-dolny': [
        ('w4-drzewo',20.35,22.25),('w4-drzewo',18.85,23.6),
        ('w4-krzew',16.1,22.4),('w4-krzew',17.4,22.4),
        ('w4-krzew',20.3,23.85)],
    'rabaty-obrzeza': [
        ('w4-kwietnik',20.3,14.6),('w4-kwietnik',20.35,8.7),
        ('w4-kwietnik',16.1,20.4),('w4-kwietnik',17.8,20.4),
        ('r7-plot',19.6,20.4),('r7-plot',19.6,21.65)]}
for group, entries in groups.items():
    for i,(reg,x,y) in enumerate(entries,1):
        deco(f'R7-{group}-{i:02}',reg,x,y,group)
plan['status'] = 'W1-r7: stragan przy zachodniej drodze, pełne grządki w kadrze i grupy nasadzeń; niezapisany podgląd, v3 nietknięta'
plan['zmiany_W1_r7'] = dict(baza='w1-r6 (zachowana)',stragan='zachod / NW / P01 / P05, jak strona W2 PLAN-r7',
    chronione='6 rabat i stół bez zmian',gaje={g:[o['id'] for o in layout['obiekty'] if o.get('gaj')==g] for g in groups})
for name,data in [('w1-r7.plan.json',plan),('w1-r7.registry.json',registry)]:
    (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print('W1-r7 prepared; r6, v3 and source artwork retained')
