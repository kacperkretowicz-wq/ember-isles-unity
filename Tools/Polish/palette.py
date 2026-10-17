"""Palety ważone powierzchnią, sRGB D65 → Lab, odległość CIE76."""
from __future__ import annotations

from pathlib import Path
import io

import numpy as np
from PIL import Image, ImageDraw

from .data import rgba, provenance, project, read_bytes

GROUPS = ("grass", "roads", "objects")


def lab(rgb):
    x = np.asarray(rgb, dtype=float)/255
    linear = np.where(x<=.04045, x/12.92, ((x+.055)/1.055)**2.4)
    xyz = linear @ np.array([[.4124564,.3575761,.1804375],
                             [.2126729,.7151522,.0721750],
                             [.0193339,.1191920,.9503041]]).T
    xyz /= np.array([.95047,1,1.08883])
    f = np.where(xyz>(6/29)**3,np.cbrt(xyz),xyz/(3*(6/29)**2)+4/29)
    return np.stack([116*f[...,1]-16,500*(f[...,0]-f[...,1]),200*(f[...,1]-f[...,2])],axis=-1)


def delta_e(a, b):
    return np.linalg.norm(lab(a)-lab(b),axis=-1)


def colour_masks(array):
    rgb=array[:,:,:3].astype(float)/255
    r,g,b=rgb[:,:,0],rgb[:,:,1],rgb[:,:,2]
    valid=array[:,:,3]>=16
    grass=valid & (g>r*.98) & (g>b*1.16) & (g>.22) & ((g-b)>.09)
    roads=valid & ~grass & (r>g*.98) & (g>b*1.10) & (r>.5) & (g>.38) & ((r-g)<.25)
    return {"grass":grass,"roads":roads,"objects":valid & ~grass & ~roads}


def _raster_object(mask, o, camera):
    if not o.get("active",True):
        return
    bounds=camera.rect(o["bounds"])
    l,t,r,b=[int(v) for v in [np.floor(bounds[0]),np.floor(bounds[1]),np.ceil(bounds[2]),np.ceil(bounds[3])]]
    l,t,r,b=max(l,0),max(t,0),min(r,camera.width),min(b,camera.height)
    if l>=r or t>=b:
        return
    if o.get("matrix") and o.get("sprite") and Path(o["sprite"]).is_file():
        a=rgba(o["sprite"])[:,:,3]
        yy,xx=np.mgrid[t:b,l:r]
        wx=camera.center[0]+(xx+.5-camera.width/2)/camera.ppu
        wy=camera.center[1]-(yy+.5-camera.height/2)/camera.ppu
        inv=np.linalg.inv(o["matrix"])
        sx=np.floor(inv[0,0]*wx+inv[0,1]*wy+inv[0,2]).astype(int)
        sy=np.floor(inv[1,0]*wx+inv[1,1]*wy+inv[1,2]).astype(int)
        valid=(sx>=0)&(sy>=0)&(sx<a.shape[1])&(sy<a.shape[0])
        part=np.zeros(valid.shape,bool);part[valid]=a[sy[valid],sx[valid]]>=16
        mask[t:b,l:r] |= part
    else:
        mask[t:b,l:r]=True


def masks_for_render(array, scene, mask_dir=None):
    sources=[]
    if mask_dir:
        masks={}
        for group in GROUPS:
            p=Path(mask_dir)/(group+".png")
            with Image.open(p) as im:
                if im.size != (array.shape[1],array.shape[0]):
                    raise ValueError("Maska ma inne wymiary: "+str(p))
                masks[group]=np.asarray(im.convert("L"))>127
            sources.append(provenance(p))
        if np.any(sum(m.astype(int) for m in masks.values())>1):
            raise ValueError("Maski kategorii nachodzą na siebie")
        return masks,"explicit masks",sources
    masks=colour_masks(array)
    if scene:
        obj=np.zeros(array.shape[:2],bool)
        for o in scene["objects"]:
            _raster_object(obj,o,scene["camera"])
        road=np.zeros(array.shape[:2],bool)
        if scene.get('surfaces',{}).get('roads'):
            _raster_object(road,scene['surfaces']['roads'],scene['camera'])
        else:
            # Korytarze w logicznej siatce, rzutowane tą samą kamerą co obiekty.
            rm=Image.new('L',(array.shape[1],array.shape[0]));rd=ImageDraw.Draw(rm)
            grid=scene.get('grid',{'tile_width':1,'tile_height':.5})
            def px(p):return tuple(scene['camera'].pixel(project(*p,grid['tile_width'],grid['tile_height'])))
            for path in scene.get('paths',[]):
                pts=path.get('punkty',[]);radius=path.get('szerokosc_kafelki',0)/2
                for a,b in zip(pts,pts[1:]):
                    a,b=np.array(a),np.array(b);v=b-a;n=np.linalg.norm(v)
                    if n:
                        normal=np.array([-v[1],v[0]])*radius/n
                        rd.polygon([px(a+normal),px(b+normal),px(b-normal),px(a-normal)],fill=255)
                for a in pts:
                    rd.polygon([px(np.array(a)+radius*np.array([np.cos(t),np.sin(t)])) for t in np.linspace(0,2*np.pi,16,endpoint=False)],fill=255)
            road=np.array(rm)>0
        valid=array[:,:,3]>=16
        masks={'objects':obj&valid,'roads':road&~obj&valid,'grass':valid&~obj&~road}
        return masks,"objects: projected alpha/bounds; roads: projected generated alpha or plan corridors; grass: remaining visible pixels",sources
    return masks,"colour heuristic; UI and object colours can contaminate categories",sources


def clusters(pixels, k=6):
    if not len(pixels):
        return {"colors":[],"weights":[],"histogram":{},"pixels":0}
    # Histogram 16³; wszystkie piksele mają wagę, bez losowego próbkowania.
    bins=np.asarray(pixels,dtype=np.uint8)//16
    codes=bins[:,0].astype(int)*256+bins[:,1].astype(int)*16+bins[:,2]
    counts=np.bincount(codes,minlength=4096)
    codes=np.flatnonzero(counts)
    weights=counts[codes].astype(float)
    colors=np.stack([codes//256,(codes//16)%16,codes%16],axis=1)*16+7.5
    labs=lab(colors)
    centers=[int(np.argmax(weights))]
    for _ in range(min(k,len(colors))-1):
        dist=((labs[:,None,:]-labs[centers][None,:,:])**2).sum(axis=2).min(axis=1)
        centers.append(int(np.argmax(dist*weights)))
    center=labs[centers].copy()
    for _ in range(12):
        labels=((labs[:,None,:]-center[None,:,:])**2).sum(axis=2).argmin(axis=1)
        updated=np.array([np.average(labs[labels==j],weights=weights[labels==j],axis=0)
                          if np.any(labels==j) else center[j] for j in range(len(center))])
        if np.allclose(updated,center,atol=.01):
            break
        center=updated
    result=[]
    for j in range(len(center)):
        selected=labels==j
        if selected.any():
            result.append((float(weights[selected].sum()/weights.sum()),
                           np.average(colors[selected],weights=weights[selected],axis=0).tolist()))
    result.sort(reverse=True)
    return {"colors":[v[1] for v in result],"weights":[v[0] for v in result],
            "histogram":{str(c):float(w/weights.sum()) for c,w in zip(codes,weights)},"pixels":len(pixels)}


def palette_distance(a, b):
    if not a["colors"] or not b["colors"]:
        return None
    distances=np.linalg.norm(lab(a["colors"])[:,None,:]-lab(b["colors"])[None,:,:],axis=2)
    return float((np.dot(distances.min(axis=1),a["weights"])+np.dot(distances.min(axis=0),b["weights"]))/2)


def histogram_distance(a,b):
    keys=set(a["histogram"])|set(b["histogram"])
    return sum(abs(a["histogram"].get(k,0)-b["histogram"].get(k,0)) for k in keys)/2


def compare(image, refs, scene=None, mask_dir=None):
    array=np.array(image.convert("RGBA"))
    masks,method,mask_sources=masks_for_render(array,scene,mask_dir)
    valid=array[:,:,3]>=16
    masks={g:m&valid for g,m in masks.items()}
    candidate={g:clusters(array[:,:,:3][m]) for g,m in masks.items()}
    references=[]
    skipped=[]
    for path in refs:
        try:
            with Image.open(io.BytesIO(read_bytes(path))) as im:
                im.thumbnail((768,768))
                arr=np.array(im.convert("RGBA"))
            rm=colour_masks(arr)
            references.append({"source":provenance(path),"groups":{g:clusters(arr[:,:,:3][rm[g]]) for g in GROUPS}})
        except (OSError,ValueError) as exc:
            skipped.append({"path":str(path),"reason":str(exc)})
    groups={}
    heat=np.zeros(array.shape[:2],np.float32)
    for g in GROUPS:
        comparisons=[]
        for ref in references:
            p=ref["groups"][g]
            de=palette_distance(candidate[g],p)
            if de is not None:
                comparisons.append({"path":ref["source"]["path"],"delta_e76":de,
                                    "histogram_total_variation":histogram_distance(candidate[g],p),"palette":p})
        comparisons.sort(key=lambda c:c["delta_e76"])
        entry={"render":candidate[g],"references":comparisons,"best_reference":None,"tint_suggestion":None}
        if comparisons:
            best=comparisons[0];entry["best_reference"]=best["path"]
            source=np.average(candidate[g]["colors"],weights=candidate[g]["weights"],axis=0)
            target=np.average(best["palette"]["colors"],weights=best["palette"]["weights"],axis=0)
            tint=np.clip(target/np.maximum(source,1),.8,1.2)
            entry["tint_suggestion"]={"rgb_multiplier":tint.tolist(),"centroid_before_rgb":source.tolist(),
                                       "centroid_target_rgb":target.tolist(),
                                       "centroid_delta_e_before":float(delta_e(source,target)),
                                       "centroid_delta_e_after":float(delta_e(np.clip(source*tint,0,255),target)),
                                       "note":"Propozycja ±20% w sRGB, do A/B; nie jest kalibracją światła ani automatycznym przemalowaniem."}
            pix=array[:,:,:3][masks[g]]
            # Bounded chunks to avoid allocating millions × K × Lab channels.
            values=np.empty(len(pix),np.float32);ref_labs=lab(best["palette"]["colors"])
            for start in range(0,len(pix),50000):
                values[start:start+50000]=np.linalg.norm(lab(pix[start:start+50000])[:,None,:]-ref_labs[None,:,:],axis=2).min(axis=1)
            heat[masks[g]]=values
        groups[g]=entry
    return {"metric":"CIE76 (Euclidean CIELAB, sRGB D65), symmetric weighted nearest clusters",
            "segmentation":method,"mask_sources":mask_sources,"groups":groups,
            "reference_sources":[r["source"] for r in references],"skipped_references":skipped,
            "limitations":["Referencje dzielone kolorem: liście mogą trafić do trawy, drewno do dróg, UI do obiektów.",
                           "Najbliższa paleta jest wskazówką; zestaw referencji zawiera różne sceny i UI."]},heat,masks


def draw_palettes(report, path):
    board=Image.new("RGB",(1100,3*170+35),"#eee5d8")
    draw=ImageDraw.Draw(board)
    for i,g in enumerate(GROUPS):
        row=report["groups"][g];y=35+i*170
        draw.text((10,y),g+" | render",fill="black")
        best=row["references"][0] if row["references"] else None
        if best:
            draw.text((10,y+80),f"ref {Path(best['path']).name[:70]} | dE76={best['delta_e76']:.2f}",fill="black")
        for palette,dy in [(row["render"],20), (best["palette"] if best else {"colors":[],"weights":[]},100)]:
            x=10
            for c,w in zip(palette["colors"],palette["weights"]):
                width=max(1,int(w*1080));draw.rectangle((x,y+dy,x+width,y+dy+45),fill=tuple(int(v) for v in c));x+=width
    board.save(path)
