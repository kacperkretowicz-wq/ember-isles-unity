#!/usr/bin/env python3
"""W1-r5: roadside selling bay from retained r4; canonical v3 stays read-only."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Tools/SceneLoop/Composition'
plan = json.loads((OUT / 'w1-r4.plan.json').read_text())
registry = json.loads((OUT / 'w1-r4.registry.json').read_text())
layout = plan['layout_ogrodu']
# Retain the single bush displaced by the new selling footprint, beside its tree.
next(o for o in layout['obiekty'] if o['id'] == 'W431')['x'] = 9.
stall = next(o for o in layout['obiekty'] if o['id'] == 'G03')
stall.update(x=10., y=3.4, wejscie=[11., 4.6], klient=[11., 5.2],
             status_assetu='Tymczasowy wariant centralnej lady; docelowy asset W4 oczekuje',
             rezerwacja_W4={'footprint': [2., 1.2], 'front': '+y', 'droga': 'P09',
                            'brama_klientow': 'NE', 'dojscie': 'P05',
                            'zrodlo': 'Decyzja Kacpra 16.10 13:14; miejsce przy drodze do Okolicy'})
next(p for p in layout['sciezki'] if p['id'] == 'P05').update(
    punkty=[[12.5, 5.2], [11., 5.2], [11., 4.85]], szerokosc_kafelki=.52)
next(b for b in layout['zatoki_npc'] if b['id'] == 'W1')['stopy'] = [12.5, 4.7]
for route in layout['ruch_npc']['trasy']:
    if route['id'] == 'Basia':
        route['sprzedaz'] = ['BAS', 'P01', 'P09', 'P05', 'STR']
    elif route['id'] in ('Marek', 'klienci'):
        route['wejscie'] = ['NE', 'P09', 'P05', 'STR']
entry = next(a for a in registry['assety'] if a['id'] == 'stragan')
entry['zrodlo_statusu'] = 'Decyzja Kacpra 16.10 13:14: tymczasowy asset do wymiany w W4, miejsce przy drodze klientów'
entry['uwagi'] += ' W1-r5: zachowane podstawa 2×1,2, skala 0,41 domu i front +y; nowy W4 ma pasować do rezerwacji G03.'
plan['status'] = 'W1-r5: stragan przy drodze klientów; pochodny niezapisany podgląd, v3 nietknięta'
for name, data in [('w1-r5.plan.json', plan), ('w1-r5.registry.json', registry)]:
    (OUT / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n')
print('Prepared W1-r5 roadside preview only')
