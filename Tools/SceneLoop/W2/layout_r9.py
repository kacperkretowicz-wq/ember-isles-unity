"""W2-only parcel arrangement and r8 contracts. No scene or importer writes."""
import copy
import heapq
import math


# Independent offsets in PHONE pixels, not a mirrored north/south template.
# Sizes, pivots, PPU, the core and the phone camera remain unchanged.
OFFSETS = [(55, 10), (-35, 32), (-65, 40), (25, -70), (-100, 30),
           (110, 10), (-30, -20), (-65, -32), (20, 30), (90, -50),
           (110, 70), (-30, 20), (-70, -15), (40, -25), (100, -80),
           (90, 5), (-90, 60), (-100, -20), (100, -90), (-90, 25)]


def translate(o, dx, dy):
    o['x'] += dx; o['y'] += dy
    for key in ('stopy', 'podejscie', 'klient'):
        if o.get(key): o[key] = [o[key][0]+dx, o[key][1]+dy]
    if o.get('sortowanie', {}).get('kotwica'):
        o['sortowanie']['kotwica'] = [v+d for v,d in zip(o['sortowanie']['kotwica'], (dx,dy))]
    if o.get('wielokat'):
        o['wielokat'] = [[x+dx,y+dy] for x,y in o['wielokat']]
    if isinstance(o.get('tabliczka'), dict):
        q=o['tabliczka']['pozycja'];o['tabliczka']['pozycja']=[q[0]+dx,q[1]+dy]


def route(a, b, objects, width):
    """Shortest orthogonal visibility route around real bases + ribbon width.

    Coordinates include exact endpoints, so approaches never get snapped away
    from the graph. Every returned segment is also the rendered road geometry.
    """
    margin=width/2+.075
    left,right=min(a[0],b[0])-8,max(a[0],b[0])+8
    top,bottom=min(a[1],b[1])-8,max(a[1],b[1])+8
    # Outer approaches cannot use the inner farm as a shortcut. Gates sit on
    # the perimeter, so this also preserves their exact attachment points.
    boxes=[(.1,.1,19.9,19.9)]
    for o in objects:
        if o['typ'] in ('granica','roslina','npc','brama') or o.get('rola_slotu') in (
                'gaj','krzak','laka_kwiatowa','rabata_kwiatowa','kamien','przeszkoda_do_oczyszczenia'):continue
        rect=(o['x']-margin,o['y']-margin,o['x']+o['w']+margin,o['y']+o['h']+margin)
        if rect[0]<right and rect[2]>left and rect[1]<bottom and rect[3]>top:boxes.append(rect)
    xs=sorted({a[0],b[0],left,right,*[v for r in boxes for v in (r[0]-.002,r[2]+.002)]})
    ys=sorted({a[1],b[1],top,bottom,*[v for r in boxes for v in (r[1]-.002,r[3]+.002)]})
    start=(xs.index(a[0]),ys.index(a[1]));end=(xs.index(b[0]),ys.index(b[1]))
    queue=[(0,0,start)];dist={start:0};parent={}
    while queue:
        _,cost,node=heapq.heappop(queue)
        if cost!=dist[node]:continue
        if node==end:break
        i,j=node;x,y=xs[i],ys[j]
        for ii,jj in ((i-1,j),(i+1,j),(i,j-1),(i,j+1)):
            if not (0<=ii<len(xs) and 0<=jj<len(ys)):continue
            xx,yy=xs[ii],ys[jj]
            if any(min(x,xx)<r[2] and max(x,xx)>r[0] and min(y,yy)<r[3] and max(y,yy)>r[1] for r in boxes):continue
            new=cost+abs(xx-x)+abs(yy-y);other=(ii,jj)
            if new>=dist.get(other,math.inf):continue
            dist[other]=new;parent[other]=node
            heapq.heappush(queue,(new+abs(xx-b[0])+abs(yy-b[1]),new,other))
    else:raise RuntimeError(f'Brak dojścia W2: {a} → {b}')
    points=[];node=end
    while True:
        points.append([xs[node[0]],ys[node[1]]])
        if node==start:break
        node=parent[node]
    result=[]
    for q in reversed(points):
        while len(result)>1 and (result[-2][0]==result[-1][0]==q[0] or result[-2][1]==result[-1][1]==q[1]):result.pop()
        result.append(q)
    return result


def repair_trunk(path, objects):
    """Detour only runs now blocked by a moved parcel; keep free curves."""
    width=path['szerokosc_kafelki'];m=width/2+.075
    boxes=[(o['x']-m,o['y']-m,o['x']+o['w']+m,o['y']+o['h']+m)
           for o in objects if o['typ'] not in ('granica','roslina','npc','brama') and
           o.get('rola_slotu') not in ('gaj','krzak','laka_kwiatowa','rabata_kwiatowa','kamien','przeszkoda_do_oczyszczenia')]
    boxes.append((.1,.1,19.9,19.9))
    def clear(a,b):
        return not any(min(a[0],b[0])<r[2] and max(a[0],b[0])>r[0] and
                       min(a[1],b[1])<r[3] and max(a[1],b[1])>r[1] for r in boxes)
    source=path['punkty'];result=[source[0]];i=0
    while i<len(source)-1:
        if clear(source[i],source[i+1]):result.append(source[i+1]);i+=1;continue
        j=i+1
        while j<len(source)-1 and not clear(source[j],source[j]):j+=1
        result.extend(route(result[-1],source[j],objects,width)[1:]);i=j
    path['punkty']=result


def attach(path, target, trunks, objects):
    from prepare import project
    candidates=[]
    for trunk in trunks:
        for a,b in zip(trunk['punkty'],trunk['punkty'][1:]):
            # Perpendicular foot in XY plus both endpoints, all exact on-road.
            t=max(0,min(1,((target[0]-a[0])*(b[0]-a[0])+(target[1]-a[1])*(b[1]-a[1]))/(math.dist(a,b)**2)))
            candidates.extend([a,b,[a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])]])
    candidates=sorted({tuple(q) for q in candidates},key=lambda q:math.dist(project(q),project(target)))
    for q in candidates[:200]:
        try:points=route(q,target,objects,path['szerokosc_kafelki'])
        except RuntimeError:continue
        path['punkty']=points;return
    raise RuntimeError('Nie można podłączyć '+path['id'])


def crossings(a,b,c,d):
    """All exact intersections, including ends of collinear overlaps."""
    def on(p,u,v):return min(u[0],v[0])-1e-7<=p[0]<=max(u[0],v[0])+1e-7 and min(u[1],v[1])-1e-7<=p[1]<=max(u[1],v[1])+1e-7
    points=[p for p in (a,b,c,d) if on(p,a,b) and on(p,c,d)]
    if a[0]==b[0] and c[1]==d[1]:
        q=(a[0],c[1])
        if on(q,a,b) and on(q,c,d):points.append(q)
    if a[1]==b[1] and c[0]==d[0]:
        q=(c[0],a[1])
        if on(q,a,b) and on(q,c,d):points.append(q)
    return points


def erase_loops(path):
    points=[tuple(round(v,5) for v in q) for q in path['punkty']];segments=list(zip(points,points[1:]));walk=[]
    for a,b in segments:
        cuts={a,b}
        for c,d in segments:cuts.update(crossings(a,b,c,d))
        for q in sorted(cuts,key=lambda q:math.dist(a,q)):
            if walk and q==walk[-1]:continue
            if q in walk:walk=walk[:walk.index(q)+1]
            else:walk.append(q)
    path['punkty']=[list(q) for q in walk]


def trim_attachment(path,network):
    points=path['punkty'];last=None
    for i,(a,b) in enumerate(zip(points,points[1:])):
        intersections=[q for other in network for c,d in zip(other['punkty'],other['punkty'][1:]) for q in crossings(a,b,c,d)]
        if intersections:last=(i,max(intersections,key=lambda q:math.dist(a,q)))
    if last:
        i,q=last;path['punkty']=[list(q)]+[p for p in points[i+1:] if math.dist(q,p)>1e-7]


def arrange(plan, registry):
    from prepare import center, project, inverse, visual_box
    objects=plan['layout_ogrodu']['obiekty'];paths=plan['layout_ogrodu']['sciezki']
    lots=[o for o in objects if o['typ']=='odblokowanie']
    entries={e['id']:e for e in registry['assety']}
    left,top,right,bottom=plan['definicja_kadru']['granice_rzutowane_XY_u'];ppu=1080/(right-left)
    # The arched GH silhouette was mistaken for a covered wagon. Keep its full
    # source record in the manifest, but emit no GH artwork/shadow in the core.
    greenhouse=next(o for o in objects if o['id']=='GH')
    plan['w2_odlozone']=[copy.deepcopy(greenhouse)]
    objects.remove(greenhouse)
    movements=[];targets={o['id']:list(o['podejscie']) for o in lots}
    for lot,(px,py) in zip(sorted(lots,key=lambda o:o['id']),OFFSETS):
        old=copy.deepcopy(lot['podejscie']);before=list(center(lot))
        dx,dy=inverse((px/ppu,-py/ppu))
        members=[o for o in objects if o is lot or o.get('parent')==lot['id'] or o.get('w_rezerwacji')==lot['id']]
        for o in members:translate(o,dx,dy)
        # Frame protection includes the entire physical fence AND sign alpha,
        # not just the reservation rectangle or the marker's small base.
        boxes=[visual_box(o,entries) for o in members if o.get('rejestr') in entries]
        corners=[project(q) for q in lot['wielokat']]
        boxes.append((min(x for x,y in corners),min(y for x,y in corners),max(x for x,y in corners),max(y for x,y in corners)))
        pad=20/ppu
        wx=max(0,left+pad-min(b[0] for b in boxes))-max(0,max(b[2] for b in boxes)-(right-pad))
        wy=max(0,-bottom+pad-min(b[1] for b in boxes))-max(0,max(b[3] for b in boxes)-(-top-pad))
        extra=inverse((wx,wy))
        for o in members:translate(o,*extra)
        movements.append({'id':lot['id'],'before':before,'after':list(center(lot))})
    for lot in sorted(lots,key=lambda o:o['id']):
        old=targets[lot['id']]
        branch=next((p for p in paths if p['id']=='P7-do-'+lot['id']),None)
        if branch is not None:
            continue  # Attach after all four trunks have been repaired.
        else:
            trunk=next(p for p in paths if math.dist(p['punkty'][-1],old)<1e-4)
            points=trunk['punkty']
            # Do not leave the old target as a dead end or retrace the trunk.
            points.pop()
            while len(points)>2 and math.dist(project(points[-1]),project(lot['podejscie']))<3:points.pop()
            points.extend(route(points[-1],lot['podejscie'],objects,trunk['szerokosc_kafelki'])[1:])
    # Entrance waymarker is also subject to the full-phone rule.
    for o in objects:
        if o.get('rola_slotu')=='tabliczka_lock_sign' or not str(o.get('asset','')).endswith('/lock-sign.png'):continue
        a,b,c,d=visual_box(o,entries)
        translate(o,*inverse((max(0,left+20/ppu-a)-max(0,c-right+20/ppu),0)))
    trunks=[p for p in paths if p['id'] in ('P7-zachod-laka','P7-polnoc-sad','P7-poludnie-pola','P7-wschod-warsztat')]
    for trunk in trunks:repair_trunk(trunk,objects)
    for trunk in trunks:erase_loops(trunk)
    network=list(trunks)
    for lot in sorted(lots,key=lambda o:o['id']):
        branch=next((p for p in paths if p['id']=='P7-do-'+lot['id']),None)
        if branch is not None:
            attach(branch,lot['podejscie'],trunks,objects);trim_attachment(branch,network);erase_loops(branch);network.append(branch)
    entrance=next(o for o in objects if o['id']=='W7-drogowskaz')
    attach(next(p for p in paths if p['id']=='P7-wjazd-zachodni'),entrance['podejscie'],trunks,objects)
    # GH is deferred. Its old spur supplied the bench/table junctions, so
    # retain the shared trunk and remove only the final unused leaf.
    ghpath=next(p for p in paths if p['id']=='P-greenhouse')
    ghpath['punkty']=ghpath['punkty'][:-1]
    # r8 excludes every W2 lot from purchase while its system is Soon. Unique
    # proposed levels may therefore be raised without advancing any schedule
    # event, lowering any catalogue minimum, or enabling a purchase.
    # Ground distance in logical tiles from the protected 20x20 core centre.
    # The isometric projection compresses one axis and reverses parcel order.
    hc=(10,10);previous=0
    catalogue={e['w2']:e for e in plan['katalog_odblokowan']['wpisy'] if e['rodzaj']=='dzialka'}
    for lot in sorted(lots,key=lambda o:(math.dist(center(o),hc),o['id'])):
        source_level=catalogue[lot['id']]['stopien'];level=max(source_level,previous+1);previous=level
        lot['poziom_r8']=source_level;lot['poziom_propozycja_W7']=level
        lot['od_poziomu']=f'{level} — propozycja r10';lot['odleglosc_rdzenia_D']=math.dist(center(lot),hc)/4
        lot['tabliczka'].update(poziom=level,tekst_zablokowane=f'Od stopnia {level}')
        for entry in plan['odblokowania']:
            if entry['id']==lot['id']:entry['poziom_propozycja_W7']=level
        catalogue[lot['id']].update(stopien=level,stopien_r8=source_level)
        catalogue[lot['id']]['tabliczka']['Locked']=f'Od stopnia {level}'
    return movements


def obstacles(plan, registry):
    """Place exactly r8's 50 obstacles, substituting nearby landscape later."""
    from prepare import Space, center, project, inverse, visual_box
    import random
    objects=plan['layout_ogrodu']['obiekty'];entries={e['id']:e for e in registry['assety']}
    lots={o['id']:o for o in objects if o['typ']=='odblokowanie'}
    moving=[o for o in objects if o.get('rola_slotu')=='przeszkoda_do_oczyszczenia']
    space=Space();signs=Space()
    for o in objects:
        if str(o.get('asset','')).endswith('/lock-sign.png'):
            a,b,c,d=visual_box(o,entries);signs.add((a-.15,b-.15,c+.15,d+.15))
        if o in moving or o['typ'] in ('granica','roslina') or o.get('rola_slotu') in ('gaj','krzak','laka_kwiatowa','rabata_kwiatowa'):continue
        space.add((o['x']-.04,o['y']-.04,o['x']+o['w']+.04,o['y']+o['h']+.04))
    space.add((-.7,-.7,20.7,20.7))
    for p in plan['layout_ogrodu']['sciezki']:
        half=p['szerokosc_kafelki']/2+.12
        for a,b in zip(p['punkty'],p['punkty'][1:]):space.add((min(a[0],b[0])-half,min(a[1],b[1])-half,max(a[0],b[0])+half,max(a[1],b[1])+half))
    left,top,right,bottom=plan['definicja_kadru']['granice_rzutowane_XY_u'];rng=random.Random(92026)
    for o in moving:
        lot=lots[o['przy_dzialce']];cx,cy=project(center(lot))
        for _ in range(9000):
            angle=rng.uniform(0,2*math.pi);radius=rng.uniform(2.3,4.5)
            x,y=inverse((cx+math.cos(angle)*radius,cy+math.sin(angle)*radius*.72))
            candidate=dict(o,x=x-o['w']/2,y=y-o['h']/2);b=visual_box(candidate,entries)
            # Reserve the badge below the obstacle as well as its artwork.
            box=(b[0]-.16,b[1]-.40,b[2]+.16,b[3])
            base=(candidate['x'],candidate['y'],candidate['x']+o['w'],candidate['y']+o['h'])
            if not (left+.4<box[0]<box[2]<right-.4 and -bottom+.4<box[1]<box[3]<-top-.4):continue
            if not space.free(base) or not signs.free(box) or math.dist((x,y),lot['podejscie'])<2.5:continue
            o.update(x=round(candidate['x'],5),y=round(candidate['y'],5));o['sortowanie']['kotwica']=list(center(o))
            o['oznaczenie_kosztu']=f"{o['oczyszczanie']['koszt']['monety']}"
            space.add(base);signs.add(box);break
        else:raise RuntimeError('Brak miejsca na przeszkodę '+o['id'])
    return moving
