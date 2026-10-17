"""Heurystyki kontaktu i powtarzalności; pomiary nie są odbiorem artystycznym."""
from __future__ import annotations

import hashlib
from collections import defaultdict
from pathlib import Path

import numpy as np
from PIL import Image

from .data import rgba
from .contact import contact_gaps


def intersection(a, b):
    return max(0., min(a[2], b[2])-max(a[0], b[0])) * max(0., min(a[3], b[3])-max(a[1], b[1]))


def area(a):
    return max(0., a[2]-a[0]) * max(0., a[3]-a[1])


def distance_to_segment(p, a, b):
    p, a, b = np.asarray(p), np.asarray(a), np.asarray(b)
    v = b-a
    t = np.clip(np.dot(p-a, v)/max(float(np.dot(v, v)), 1e-20), 0, 1)
    return float(np.linalg.norm(p-(a+t*v)))


def segment_rect_distance(a,b,rect):
    """Odległość w siatce logicznej; działa także dla odcinków ukośnych."""
    a,b=np.asarray(a,dtype=float),np.asarray(b,dtype=float)
    l,t,r,bot=rect;low=np.array([l,t]);high=np.array([r,bot]);delta=b-a
    enter,leave=0.,1.
    for axis in range(2):
        if abs(delta[axis])<1e-12:
            if a[axis]<low[axis] or a[axis]>high[axis]:break
        else:
            u,v=sorted([(low[axis]-a[axis])/delta[axis],(high[axis]-a[axis])/delta[axis]])
            enter=max(enter,u);leave=min(leave,v)
            if enter>leave:break
    else:
        return 0.
    corners=[[l,t],[r,t],[r,bot],[l,bot]]
    return min([distance_to_segment(p,a,b) for p in corners]+
               [float(np.linalg.norm(p-np.clip(p,low,high))) for p in [a,b]])


def _shadow_support(points, shadow, tolerance):
    points = np.asarray(points)
    offsets = np.array([[0,0]] + [[np.cos(a)*tolerance*r, np.sin(a)*tolerance*r]
                                 for r in [.5, 1] for a in np.linspace(0,2*np.pi,16,endpoint=False)])
    samples = points[:,None,:] + offsets
    if shadow.get("asset") and shadow.get("matrix"):
        inv = np.linalg.inv(shadow["matrix"])
        coords = np.concatenate([samples, np.ones((*samples.shape[:2],1))],axis=2) @ inv.T
        xy = np.floor(coords[:,:,:2]).astype(int)
        alpha = rgba(shadow["asset"])[:,:,3]
        x,y = xy[:,:,0],xy[:,:,1]
        inside = (x>=0)&(y>=0)&(x<alpha.shape[1])&(y<alpha.shape[0])
        found = np.zeros(inside.shape,dtype=bool)
        found[inside] = alpha[y[inside],x[inside]]>=16
        method = "alpha silhouette sampled at base, threshold 16/255"
    elif shadow.get("bounds"):
        l,b,r,t = shadow["bounds"]
        rx,ry = max((r-l)/2,1e-9),max((t-b)/2,1e-9)
        found = ((samples[:,:,0]-(l+r)/2)/rx)**2 + ((samples[:,:,1]-(b+t)/2)/ry)**2 <= 1
        method = "ellipse from bounds; approximation"
    else:
        return None, "unavailable"
    return float(found.any(axis=1).mean()), method


def ground(scene, tolerance=.06, overlap_threshold=.3):
    objects = [o for o in scene["objects"] if o.get("active", True)]
    findings, rows, diagnostics = [], [], []
    terrain = scene.get("terrain")
    grid = scene.get("grid", {"tile_width":1,"tile_height":.5})
    def logical(p):
        x,y=p
        return np.array([x/grid["tile_width"]-y/grid["tile_height"],
                         -x/grid["tile_width"]-y/grid["tile_height"]])
    paths=[]
    for path in scene.get('paths',[]):
        pts=np.asarray(path.get('punkty',[]),dtype=float).reshape(-1,2)
        if len(pts)<2:continue
        a,b=pts[:-1],pts[1:];v=b-a
        width=path.get('szerokosc_kafelki',0)
        paths.append((path.get('id'),a,b,v,np.maximum((v*v).sum(axis=1),1e-20),
                      np.minimum(a,b)-width/2,np.maximum(a,b)+width/2,width/2))
    for o in objects:
        l,b,r,t=o["bounds"];height=max(t-b,1e-9)
        points=np.array(o.get("profile") or [[(l+r)/2,b]])
        low=points[points[:,1]<=b+.18*height]
        low=low if len(low) else points
        base=np.median(low,axis=0)
        pivot_gap=float(np.linalg.norm(np.array(o["position"])-base))
        row={"id":o["id"],"base_world":base.tolist(),"position_world":o["position"],
             "pivot":o.get("pivot"),"bounds_world":o["bounds"],"pivot_base_distance_u":pivot_gap,
             "pivot_vertical_fraction":float((o["position"][1]-b)/height),
             "base_method":"lower alpha envelope, lowest 18% of visible height" if o.get("profile") else "bounds bottom (approximation)",
             "source":o.get("source"),"shadow_support":None}
        def issue(rule, **kwargs):
            findings.append({"rule":rule,"ids":[o["id"]],"world":base.tolist(),"confidence":"candidate",**kwargs})
        container = o.get('ground_container', o.get('type') in {'odblokowanie','granica','obrys','rezerwa'})
        contact_expected = not container and not (o.get('type') == 'brama' and not o.get('sprite'))
        row['contact_expected'] = contact_expected
        if container:
            row['shadow_method'] = 'not applicable: logical ground container'
            rows.append(row)
            continue
        if o.get("pivot") and abs(row["pivot_vertical_fraction"])>.15:
            record = {"rule":"pivot_above_base","ids":[o['id']],"world":base.tolist(),
                      "value":row['pivot_vertical_fraction']}
            if o.get('anchor_kind') == 'srodek_podstawy':
                diagnostics.append({**record,'reason':'registered isometric base center'})
            else:
                issue("pivot_above_base",value=row["pivot_vertical_fraction"])
        s=o.get("shadow")
        if s and s.get("active",True):
            row["shadow_center_offset_u"]=(np.array(s["center"])-base).tolist()
            if s.get("contact"):
                row["shadow_contact_offset_u"]=(np.array(s["contact"])-base).tolist()
            support,method=_shadow_support(low,s,tolerance)
            method += '; lowest 18% of alpha height'
            row.update(shadow_support=support,shadow_method=method)
            contact = contact_gaps(o, s)
            row['contact_check'] = contact
            if contact and contact['status'] == 'MEASURED' and contact['gaps']:
                issue('shadow_contact_gap', coverage=contact['coverage'], gaps=contact['gaps'],
                      method=contact['method'], note='Brak cienia u podstawy: ciągła luka >4 px sprite’a.')
            if support is not None and support<.60:
                issue("shadow_detached",value=support,method=method)
            elif support is None or (contact and contact['status'] == 'UNMEASURABLE'):
                if o.get('sprite'):
                    issue('shadow_unmeasurable',note='Brak maski/bounds lub kryjącej sylwetki do pomiaru kontaktu.')
                else:
                    diagnostics.append({'rule':'shadow_unmeasurable','ids':[o['id']],
                                        'reason':'procedural mesh needs an isolated alpha export; no contact verdict'})
        elif contact_expected:
            issue("shadow_missing",note="Brak aktywnego cienia w danych; obiekty płaskie/proceduralne mogą go nie wymagać.")
        foot=o.get("footprint")
        if terrain and foot and intersection(foot,terrain)<area(foot)-1e-8:
            issue("outside_terrain",footprint=foot,terrain=terrain)
        # Kontakt dolnej części sprite'a; kopuła drzewa nie jest przeszkodą drogową.
        lp=logical(base)
        logical_low=np.array([logical(p) for p in low])
        cmin,cmax=logical_low.min(axis=0),logical_low.max(axis=0)
        for pid,a,bb,v,length2,smin,smax,radius in paths:
            # Broad phase jest istotny dla W2: >1500 krótkich odcinków dróg.
            selected=np.flatnonzero(np.all(smax>=cmin,axis=1)&np.all(smin<=cmax,axis=1))
            hit=False
            if len(selected):
                diff=logical_low[:,None,:]-a[selected][None,:,:]
                t0=np.clip((diff*v[selected]).sum(axis=2)/length2[selected],0,1)
                distances=np.linalg.norm(diff-t0[:,:,None]*v[selected],axis=2)
                hit=bool(np.any(distances<radius))
            foot_hit=False
            if foot:
                selected=np.flatnonzero(np.all(smax>=foot[:2],axis=1)&np.all(smin<=foot[2:],axis=1))
                inset=min(.15,.15*min(foot[2]-foot[0],foot[3]-foot[1]))
                inner=[foot[0]+inset,foot[1]+inset,foot[2]-inset,foot[3]-inset]
                foot_hit=any(segment_rect_distance(a[j],bb[j],inner)<=1e-9 for j in selected)
            passable=o.get('path_passable',o.get('type') in {'brama','npc'})
            if not passable and ((foot_hit and hit) or (hit and not foot)):
                issue("base_on_path",path_id=pid,logical_base=lp.tolist())
            elif foot_hit and not passable:
                issue('footprint_on_path',path_id=pid,note='Oś drogi wchodzi we wnętrze rezerwacji gruntu.')
            elif hit:
                diagnostics.append({'rule':'base_on_path','ids':[o['id']],'path_id':pid,
                                    'reason':'gate or autonomous NPC on path' if passable else 'silhouette only; road does not enter ground footprint'})
        rows.append(row)
    for i,a in enumerate(objects):
        for b in objects[i+1:]:
            if a.get("parent")==b["id"] or b.get("parent")==a["id"]:
                continue
            if any(o.get('ground_container',o.get('type') in {'odblokowanie','granica','obrys','rezerwa'}) for o in [a,b]):
                continue
            fa,fb=a.get("footprint"),b.get("footprint")
            fraction=intersection(fa,fb)/max(min(area(fa),area(fb)),1e-9) if fa and fb else 0
            visual=intersection(a["bounds"],b["bounds"])/max(min(area(a["bounds"]),area(b["bounds"])),1e-9)
            if fraction>.15 or visual>overlap_threshold:
                record={"rule":"footprints_overlap" if fraction>.15 else "sprite_bounds_overlap",
                                 "ids":[a["id"],b["id"]],"world":a["position"],
                                 "footprint_fraction":fraction,"bounds_fraction":visual,
                                 "confidence":"candidate"}
                if fraction>.15:
                    findings.append(record)
                else:
                    diagnostics.append({**record,'reason':'projected bounds alone do not prove a ground collision'})
    # One shared sprite/shadow defect can affect many instances. Keep every ID
    # and its row, while presenting a single actionable asset finding.
    grouped={}; compact=[]
    by_id={o['id']:o for o in objects}
    for finding in findings:
        if finding['rule'] != 'shadow_contact_gap':
            compact.append(finding)
            continue
        o=by_id[finding['ids'][0]];s=o['shadow']
        relative=np.linalg.inv(s['matrix']) @ np.asarray(o['matrix'])
        key=(o['sprite'],s['asset'],tuple(np.round(relative,6).flat),
             tuple(s.get('tint',[1,1,1,1])),str(finding['gaps']))
        if key in grouped:
            grouped[key]['ids'].extend(finding['ids'])
        else:
            grouped[key]=finding;compact.append(finding)
    for finding in compact:
        finding['instances']=len(finding['ids'])
    return {"parameters":{"contact_tolerance_u":tolerance,"min_shadow_support":.60,"bounds_overlap_fraction":overlap_threshold,
                          'footprint_overlap_fraction':.15,'path_inset_fraction':.15,'path_inset_max_tiles':.15},
            "objects":rows,"findings":compact,"diagnostics":diagnostics,"status":"REVIEW_REQUIRED"}


def _identity(o, hashes):
    sprite=o.get("sprite","")
    if not sprite:
        return 'unknown-sprite:'+o['id']
    if sprite not in hashes:
        p=Path(sprite)
        hashes[sprite]=hashlib.sha256(p.read_bytes()).hexdigest() if p.is_file() else sprite
    return hashes[sprite]


def repetition(scene, image, radius=3., similarity=.96, cluster_quantum=.15):
    objects=[o for o in scene["objects"] if o.get("active",True)]
    camera=scene["camera"]
    hashes={}
    keys=[(_identity(o,hashes),tuple(np.round(o.get("tint",[1]*4),2)),
           tuple(np.round(o.get("scale",[1,1]),3))) for o in objects]
    positions=np.array([o["position"] for o in objects]).reshape(-1,2)
    neighbours=[];signatures=defaultdict(list)
    for i,a in enumerate(objects):
        delta=positions-positions[i]
        dist=np.linalg.norm(delta,axis=1)
        close=np.flatnonzero((dist>1e-9)&(dist<=radius))
        for j in close:
            if j>i and keys[i]==keys[j]:
                neighbours.append({"ids":[a["id"],objects[j]["id"]],"distance_u":float(dist[j]),"world":a["position"]})
        local=sorted(close,key=lambda j:dist[j])[:8]
        if len(local)>=2:
            # Sygnatura jest niezmiennicza na translację, zachowuje obrót i wariant.
            sig=tuple(sorted([(str(keys[i]),0,0)]+[(str(keys[j]),*np.rint(delta[j]/cluster_quantum).astype(int)) for j in local]))
            signatures[sig].append(i)
    clusters=[]
    for ids in signatures.values():
        # Niezależne kopie; nachodzące okna tego samego skupiska odrzucamy.
        selected=[]
        for i in ids:
            if all(np.linalg.norm(positions[i]-positions[j])>radius*2 for j in selected):
                selected.append(i)
        if len(selected)>1:
            clusters.append({"centers":[objects[i]["id"] for i in selected],
                             "world":[objects[i]["position"] for i in selected],"min_members":3})
    # Wycinki z całego PNG, niezależne od sprite ID; dodatkowo regularne okna
    # wykrywają powtórzenia w renderze także przy niepełnych danych sceny.
    crops=[];descriptors=[]
    def add_crop(ident, rect, kind):
        l,t,r,b=map(int,rect)
        if r-l<10 or b-t<10 or l<0 or t<0 or r>image.width or b>image.height:
            return
        patch=image.crop((l,t,r,b)).convert("RGB").resize((12,12),Image.Resampling.BILINEAR)
        a=np.array(patch,dtype=np.float32)/255
        if float(np.std(a,axis=(0,1)).mean())<.035:
            return # Jednolita trawa/UI nie stanowi interesującego powtórzenia.
        crops.append({"id":ident,"rect_px":[l,t,r,b],"kind":kind,"aspect":(r-l)/(b-t)})
        descriptors.append(a.reshape(-1))
    for o in objects:
        add_crop(o["id"],camera.rect(o["bounds"]),"object")
    tile=max(32,min(image.size)//8)
    for y in range(0,image.height-tile+1,tile):
        for x in range(0,image.width-tile+1,tile):
            add_crop(f"tile-{x}-{y}",[x,y,x+tile,y+tile],"tile")
    visual=[]
    if descriptors:
        descriptors=np.asarray(descriptors)
        for i,crop in enumerate(crops):
            scores=1-np.abs(descriptors[i+1:]-descriptors[i]).mean(axis=1)
            for j0 in np.flatnonzero(scores>=similarity):
                j=i+1+int(j0);other=crops[j]
                if crop["kind"]!=other["kind"] or abs(np.log(crop["aspect"]/other["aspect"]))>.12:
                    continue
                if intersection(crop["rect_px"],other["rect_px"])>0:
                    continue
                visual.append({"ids":[crop["id"],other["id"]],"rects_px":[crop["rect_px"],other["rect_px"]],
                               "similarity":float(scores[j0]),"kind":crop["kind"]})
    return {"parameters":{"radius_u":radius,"similarity":similarity,"cluster_quantum_u":cluster_quantum},
            "identical_neighbours":neighbours,"copied_clusters":clusters,"image_pairs":visual,
            "image_crops_tested":len(crops),"method":"sprite SHA256+tint+scale; translated neighbourhoods; RGB patch MAE",
            "status":"REVIEW_REQUIRED","note":"Regularne rabaty/płot i celowe nasadzenia również trafiają do kandydatów."}
