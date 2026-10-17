#!/usr/bin/env python3
"""W1-r9 derivative of the accepted r8e data; no Unity or source asset edits."""
import copy
import hashlib
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Tools/SceneLoop/Composition'


def prepare():
    plan = json.loads((OUT/'w1-r8.plan.json').read_text())
    registry = json.loads((OUT/'w1-r8.registry.json').read_text())
    entries = {e['id']: e for e in registry['assety']}
    objects = {o['id']: o for o in plan['layout_ogrodu']['obiekty']}
    # Retain the original objects and sprite; field boundaries use the existing rails.
    for id in ['R7-rabaty-obrzeza-05', 'R7-rabaty-obrzeza-06']:
        objects[id].update(rysuj=False, powod_ukrycia_r9='Jedna rodzina żerdzi na granicy pól; sztachety odłożone')
    entries['fundament']['styl']['prezentacja'] = 'niewidoczna'
    entries['fundament']['uwagi_r9'] = 'Rezerwacja logiczna zachowana; bez wypełnienia, kresek i kołków w obrazie gry.'
    entries['trawa']['styl'].update(wariacja_r9=True, amplituda_r9=7, kolor='#B0CA83', kolor_poza='#A8C17E')

    bench = copy.deepcopy(entries['lawka'])
    bench.update(id='r9-lawka', nazwa='Ławka przy dojściu do ganku', typy=['dekoracja'],
                 sprite='Assets/ImportedEmber/decorations_bench_default.png',
                 rola_mebla='odpoczynek_przy_sciezce',
                 zrodlo_statusu='W1-r9: istniejący decorations_bench_default.png; identyczny raster, ta sama skala i kontakt co G05')
    registry['assety'].append(bench)
    entries[bench['id']] = bench
    flower = copy.deepcopy(entries['r8-donica-kremowa'])
    path = 'Assets/ImportedEmber/flowering.png'
    im = Image.open(ROOT/path).convert('RGBA')
    x0, y0, x1, y1 = im.getchannel('A').getbbox()
    upp = .42/(x1-x0)
    bottoms = []
    for x in range(im.width):
        box = im.getchannel('A').crop((x, 0, x+1, im.height)).point(lambda v: 255 if v>=128 else 0).getbbox()
        if box: bottoms.append([x, im.height-box[3]])
    low = min(y for x, y in bottoms)
    band = max(8, round((y1-y0)*.24))
    flower.update(id='r9-kwiaty-brzeg', nazwa='Drobne kwiaty przy ścieżce', sprite=path,
                  rozmiar_px=list(im.size), alfa_px=[x0,y0,x1-1,y1-1], podstawa=[.48,.48],
                  skala={'wymiar':'szerokosc','wzgledem_domu':.42/4.4},
                  pivot=[.5,(im.height-y1+.48*.65/2/upp)/im.height],
                  sha256=hashlib.sha256((ROOT/path).read_bytes()).hexdigest(),
                  zrodlo_statusu='W1-r9: istniejący flowering.png, pełny oryginał bez twarzy',
                  kontakt_r8=dict(dol_px=low,pas_px=band,offset_u=[0,0],promien_u=.035,
                                  rzut_u=[.055,-.035],alfa=.265,probki=[p for p in bottoms if p[1]<=low+band]))
    registry['assety'].append(flower)
    entries[flower['id']] = flower
    for id, rid, x, y, name in [
        ('R9-ganek-donica-lewa','r8-donica-rozowa',6.45,8.75,'Donica przy lewym boku ganku'),
        ('R9-ganek-donica-prawa','r8-donica-kremowa',11.25,10.1,'Donica przy prawym boku ganku'),
        ('R9-ganek-lawka','r9-lawka',11.4,11.55,'Ławka przy dojściu do domu'),
        ('R9-sciezka-kwiaty-01','r9-kwiaty-brzeg',10.4,10.35,'Kwiaty przy dojściu do ganku'),
        ('R9-sciezka-kwiaty-02','r9-kwiaty-brzeg',11.7,15.4,'Kwiaty obok alejki rabat')]:
        e = entries[rid]
        plan['layout_ogrodu']['obiekty'].append(dict(id=id,typ='dekoracja',nazwa=name,rejestr=rid,
            x=x,y=y,w=e['podstawa'][0],h=e['podstawa'][1],stan='start',strefa='ganek' if 'ganek' in id else 'sciezka'))
    # This strip leaves before the C03/C04 pair is bought, like temporary planting.
    plan['layout_ogrodu']['obiekty'][-1]['do_zakupu'] = 5
    plan['status'] = 'W1-r9: spójne płoty, niewidoczne rezerwacje, ciepła łąka i detale przy domu; odbiór Unity oczekuje'
    plan['zmiany_W1_r9'] = dict(baza='w1-r8 / odbiór r8e',rezerwacje='Dane i odblokowania zachowane; brak geometrii znaczników',
        ploty='Żerdzie na granicy pól; dwa ozdobne przęsła zachowane jako rysuj=false',
        chronione='Mapa v3, rdzeń, ścieżki, kamera, oryginały i importery bez zmian',
        detale='Istniejące donice, ławka i flowering; kontakt_r8 oraz Y-sort',unity='Nie uruchamiano')
    for suffix, data in [('plan',plan),('registry',registry)]:
        (OUT/f'w1-r9.{suffix}.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
    print('Prepared W1-r9; r8 and originals retained')


if __name__ == '__main__': prepare()
