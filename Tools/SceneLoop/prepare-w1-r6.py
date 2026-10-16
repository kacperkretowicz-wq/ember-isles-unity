#!/usr/bin/env python3
"""Rebuild only the W4 roadside preview from retained r5 and copied W4 originals."""
import json
from pathlib import Path
import re
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Tools/SceneLoop/Composition'
plan=json.loads((OUT/'w1-r5.plan.json').read_text())
registry=json.loads((OUT/'w1-r5.registry.json').read_text())
asset='Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png'
im=Image.open(ROOT/asset)
x0,y0,x1,y1=im.getchannel('A').getbbox()
meta=Path(str(ROOT/asset)+'.meta').read_text()
pivot=[float(n) for n in re.search(r'spritePivot: \{x: ([\d.]+), y: ([\d.]+)\}',meta).groups()]
stall=next(o for o in plan['layout_ogrodu']['obiekty'] if o['id']=='G03')
stall.update(x=10.08,y=2.4,asset=asset,wejscie=[11.08,3.6],klient=[11.08,4.2],
             status_assetu='W4 L1 proceduralny; odbiór wizualny właściciela oczekuje')
stall['rezerwacja_W4']['zrodlo']='Zlecenie właściciela W4 16.10: pełna widoczność nowego straganu przy P09; pochodna kompozycja W1'
next(p for p in plan['layout_ogrodu']['sciezki'] if p['id']=='P05')['punkty']=[[12.5,4.2],[11.08,4.2],[11.08,3.85]]
next(b for b in plan['layout_ogrodu']['zatoki_npc'] if b['id']=='W1')['stopy']=[12.5,3.7]
entry=next(e for e in registry['assety'] if e['id']=='stragan')
entry.update(nazwa='Stragan W4 L1 (markiza i trzy skrzynki warzyw)',sprite=asset,
             rozmiar_px=list(im.size),pivot=pivot,alfa_px=[x0,y0,x1-1,y1-1],
             zrodlo_statusu='Zlecenie właściciela W4 16.10; nowy autorski raster proceduralny, odbiór właściciela oczekuje',
             uwagi='Pełny oryginalny raster W4 L1; bez przycinania alfy wariantem W1-r3. Podstawa 2×1,2, front +y; skala 0,41 domu. Osobny cień o wspólnym płótnie/pivocie.',
             cien_asset=asset.replace('.png','_shadow.png'))
plan['status']='W1-r6: nowy stragan W4 przy P09, bez przesłonięcia przez dom; pochodny niezapisany podgląd, v3 nietknięta'
for name,data in [('w1-r6.plan.json',plan),('w1-r6.registry.json',registry)]:
    (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
print('Prepared W1-r6 W4 preview only; canonical v3 and r5 retained')
