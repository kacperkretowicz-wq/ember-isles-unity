"""Source-alpha placement checks for the two objects rejected in r8d; no Unity.

The geometry helpers accept any sprite. The gate covers the reviewed objects
against the entire perimeter and all neighbouring flowers/trees. Other r8
planting is unchanged; this does not certify every historical fence overlap.
"""
from functools import lru_cache
from pathlib import Path
import math

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
REVIEWED = ('W419', 'R7-gaj-dolny-01')


@lru_cache(maxsize=None)
def source_alpha(path):
    return np.asarray(Image.open(ROOT / path).convert('RGBA'))[:, :, 3]


def entry(obj, entries):
    return entries.get(obj.get('rejestr')) or next(
        (e for e in entries.values() if obj.get('asset') and e.get('sprite') == obj['asset']), None)


def anchor(obj, e, grid):
    x, y = obj['x'] + obj['w'] / 2, obj['y'] + obj['h'] / 2
    if e['kotwica'] == 'stopy':
        x, y = obj.get('stopy', obj.get('prog', [x, obj['y'] + obj['h']]))
    return np.array([(x - y) * grid['tile_width'] / 2,
                     -(x + y) * grid['tile_height'] / 2])


def silhouette(obj, e, entries, grid, units, basal=False):
    alpha = source_alpha(e['sprite'])
    if basal:
        # Use the measured basal band, including the stone rim, not just the pivot.
        h = alpha.shape[0]
        ys = np.where(alpha>=128)[0]
        lower = h-1-int(ys.max()) + max(8,round((e['alfa_px'][3]-e['alfa_px'][1]+1)*.24))
        alpha = np.where((h - 1 - np.arange(h))[:, None] <= lower, alpha, 0)
    u = units(e, entries)
    return alpha, u, anchor(obj, e, grid)


def alpha_points(obj, e, entries, grid, units):
    alpha, u, at = silhouette(obj, e, entries, grid, units)
    sy, sx = np.where(alpha > 0)  # Include filtered edges, not only opaque centres.
    h, w = alpha.shape
    points = at + np.column_stack(((sx + .5 - e['pivot'][0] * w) * u,
                                  (h - sy - .5 - e['pivot'][1] * h) * u))
    return points, u / math.sqrt(2)  # Conservative source-pixel corner radius.


def fence_lines(plan, reg, entries, units):
    """PlanCore's unit perimeter/gate gaps + PlanSceneBuilder's rail/post widths."""
    garden, grid = plan['layout_ogrodu'], reg['siatka']
    boundary = next(o for o in garden['obiekty'] if o['typ']=='granica')
    style = entries['plot']['styl']
    house = entries[reg['odniesienie']['asset']]
    house_h = (house['alfa_px'][3] - house['alfa_px'][1] + 1) * units(house, entries)
    post_h = style['wysokosc_slupka_dom'] * house_h
    rail_radius = (style['grubosc_belki_kafelki'] * grid['tile_width'] + .012) / 2
    post_radius = (style['szerokosc_slupka_kafelki'] * grid['tile_width'] + .016) / 2
    gates = [o for o in garden['obiekty'] if o['typ'] == 'brama']
    def world(x, y):
        return np.array([(x-y)*grid['tile_width']/2, -(x+y)*grid['tile_height']/2])
    lines = []
    runs = []
    for a,b in zip(boundary['wierzcholki'],boundary['wierzcholki'][1:]):
        count = math.ceil(math.dist(a,b)*4)
        for i in range(count):
            start = tuple(a[j]+(b[j]-a[j])*i/count for j in (0,1))
            end = tuple(a[j]+(b[j]-a[j])*(i+1)/count for j in (0,1))
            mx, my = (start[0]+end[0])/2, (start[1]+end[1])/2
            if any(math.dist((mx,my),o.get('stopy',o.get('prog',
                       [o['x']+o['w']/2,o['y']+o['h']]))) < max(o['w'],o['h'])/2+.001
                   for o in gates):
                continue
            if runs and runs[-1][-1]==start:
                runs[-1].append(end)
            else:
                runs.append([start,end])
    if len(runs)>1 and runs[-1][-1]==runs[0][0]:
        runs[-1].extend(runs[0][1:]);runs.pop(0)
    posts = set()
    for run in runs:
        corners = [run[0]]
        for a,b,c in zip(run,run[1:],run[2:]):
            if abs((b[0]-a[0])*(c[1]-b[1])-(b[1]-a[1])*(c[0]-b[0]))>1e-9:
                corners.append(b)
        corners.append(run[-1])
        for a,b in zip(corners,corners[1:]):
            count = max(1,round(math.dist(a,b)/style['rozstaw_kafelki']))
            posts.update(tuple(a[j]+(b[j]-a[j])*i/count for j in (0,1)) for i in range(count+1))
            for height in [0] + [h*post_h for h in style['belki']]:
                up = np.array([0,height])
                lines.append((world(*a)+up,world(*b)+up,rail_radius))
    for p in posts:
        at = world(*p)
        lines.append((at, at + [0,post_h], post_radius))
    for gate in gates:
        gs = entries[gate['rejestr']]['styl']
        half = gs.get('szerokosc_otworu_kafelki',1)/2
        x,y = gate.get('stopy',gate.get('prog',[gate['x']+gate['w']/2,gate['y']+gate['h']]))
        along_x = abs(y-boundary['y'])<1e-6 or abs(y-boundary['y']-boundary['h'])<1e-6
        for side in (-1,1):
            at = world(x+side*half if along_x else x,y if along_x else y+side*half)
            height = gs.get('wysokosc_slupka_dom',.11)*house_h
            radius = (gs.get('szerokosc_slupka_kafelki',.09)*grid['tile_width']+.016)/2
            lines.append((at,at+[0,height],radius))
    return lines


def fence_gap(obj, e, plan, reg, entries, units, lines=None):
    points, pixel_radius = alpha_points(obj, e, entries, reg['siatka'], units)
    gap = math.inf
    for a, b, radius in lines if lines is not None else fence_lines(plan,reg,entries,units):
        direction = b-a
        relative = points-a
        t = np.clip(np.sum(relative*direction,axis=1)/np.dot(direction,direction),0,1)
        gap = min(gap, float(np.linalg.norm(relative-t[:,None]*direction,axis=1).min())
                  - radius - pixel_radius)
    # Perpendicular screen distance for one grid step across either fence edge.
    w, h = reg['siatka']['tile_width'], reg['siatka']['tile_height']
    return gap / (w*h/math.hypot(w,h))


def overlap(a, ae, b, be, entries, grid, units, basal=False):
    """Opaque source silhouettes at 320 px/u, independent of painter order."""
    masks = []
    for obj, e, base in [(a,ae,False), (b,be,basal)]:
        alpha,u,at = silhouette(obj,e,entries,grid,units,base)
        h,w = alpha.shape
        mask = Image.fromarray(alpha).resize((max(1,round(w*u*320)),max(1,round(h*u*320))),
                                             Image.Resampling.BILINEAR)
        pos = np.rint((at+[-e['pivot'][0]*w*u,(1-e['pivot'][1])*h*u])*[320,-320]).astype(int)
        masks.append((np.asarray(mask)>128,pos))
    (am,(ax,ay)),(bm,(bx,by)) = masks
    x0,y0 = max(ax,bx),max(ay,by)
    x1,y1 = min(ax+am.shape[1],bx+bm.shape[1]),min(ay+am.shape[0],by+bm.shape[0])
    return 0 if x1<=x0 or y1<=y0 else int(np.sum(
        am[y0-ay:y1-ay,x0-ax:x1-ax] & bm[y0-by:y1-by,x0-bx:x1-bx]))


def audit(plan, reg, units):
    entries = {e['id']:e for e in reg['assety']}
    objects = {o['id']:o for o in plan['layout_ogrodu']['obiekty']}
    drawn = [(o,entry(o,entries)) for o in objects.values()
             if o.get('rysuj') is not False and o.get('osobny_sprite') is not False
             and o.get('stan') not in ('zamkniete','ukryta')]
    drawn = [(o,e) for o,e in drawn if e and e.get('sprite')]
    checks = []
    def check(rule,id,ok,detail):
        checks.append(dict(rule=rule,id=id,pass_=bool(ok),detail=detail))
    lines = fence_lines(plan,reg,entries,units)
    for id in REVIEWED:
        obj = objects.get(id)
        e = entry(obj,entries) if obj else None
        present = bool(e and e.get('sprite') and any(o['id']==id for o,_ in drawn))
        check('placement_present',id,present,'reviewed object must remain visible')
        if not present:
            continue
        gap = fence_gap(obj,e,plan,reg,entries,units,lines)
        check('fence_clearance',id,gap>=.3,dict(gap_tiles=round(gap,6),minimum_tiles=.3,
              geometry='full nonzero alpha vs perimeter, raised rails, outlines and posts'))
    bed = objects.get('W419')
    boundary = next(o for o in objects.values() if o['typ']=='granica')
    check('bed_inside_garden','W419',bed is not None and bed['x']>=boundary['x']+.3 and bed['y']>=boundary['y']+.3 and
          bed['x']+bed['w']<=boundary['x']+boundary['w']-.3 and
          bed['y']+bed['h']<=boundary['y']+boundary['h']-.3,'complete physical base inside fence')
    flowers = [(o,e) for o,e in drawn if e.get('rodzina')=='kwietna']
    trees = [(o,e) for o,e in drawn if e['id'] in ('w4-drzewo','r8-jablon')]
    for tree,te in trees:
        for flower,fe in flowers:
            if tree['id'] not in REVIEWED and flower['id'] not in REVIEWED:
                continue
            pixels = overlap(tree,te,flower,fe,entries,reg['siatka'],units,basal=True)
            check('canopy_bed_base',tree['id']+'/'+flower['id'],pixels==0,
                  dict(overlap_px=pixels,pixels_per_unit=320))
    return checks
