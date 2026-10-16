"""Maski pomiarów, nakładki i pełne arkusze kontaktowe 2×/3×."""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

COLORS={"shadow_detached":"#f04444","shadow_missing":"#ff9b36","pivot_above_base":"#bd62f6",
        "outside_terrain":"#ff40b0","base_on_path":"#ffdc38","footprints_overlap":"#ee4848",
        "sprite_bounds_overlap":"#ffb75a","footprint_on_path":"#d8ce25","shadow_unmeasurable":"#d78a48"}


def heat_image(values, path):
    # Stała skala [0,1]; zero jest przezroczyste (nie miesza pustych pól z alarmami).
    v=np.clip(values,0,1)
    arr=np.zeros((*v.shape,4),np.uint8)
    arr[:,:,0]=255;arr[:,:,1]=(220*(1-v)).astype(np.uint8)
    arr[:,:,3]=(v*75).astype(np.uint8)
    result=Image.fromarray(arr)
    result.save(path)
    return result


def overlays(image, scene, ground, repeats, palette_heat, out):
    camera=scene["camera"]
    mask=Image.new("RGBA",image.size,(0,0,0,0));draw=ImageDraw.Draw(mask)
    objects={o["id"]:o for o in scene["objects"]}
    for f in ground["findings"]:
        color=COLORS[f["rule"]]
        for oid in f["ids"]:
            if oid not in objects:
                continue
            rect=camera.rect(objects[oid]["bounds"])
            if rect[2]<0 or rect[3]<0 or rect[0]>=image.width or rect[1]>=image.height:
                continue
            draw.rectangle(rect,outline=color,width=2)
        x,y=camera.pixel(f["world"])
        draw.ellipse((x-4,y-4,x+4,y+4),fill=color)
    mask.save(out/"ground-mask.png")
    legend=Image.new("RGB",(950,35+len(COLORS)*26),"#eee5d8");ld=ImageDraw.Draw(legend)
    for i,(rule,color) in enumerate(COLORS.items()):
        ld.rectangle((10,12+i*26,28,28+i*26),fill=color);ld.text((40,12+i*26),rule,fill="black")
    legend.save(out/"legend.png")
    heat=np.zeros((image.height,image.width),np.float32)
    def paint(rect, value=1):
        l,t,r,b=rect
        l,t,r,b=max(0,int(l)),max(0,int(t)),min(image.width,int(r)+1),min(image.height,int(b)+1)
        if r>l and b>t:
            heat[t:b,l:r]+=value
    for pair in repeats["identical_neighbours"]:
        for oid in pair["ids"]:
            paint(camera.rect(objects[oid]["bounds"]),.15)
    for group in repeats["copied_clusters"]:
        for oid in group["centers"]:
            paint(camera.rect(objects[oid]["bounds"]),.5)
    for pair in repeats["image_pairs"]:
        for rect in pair["rects_px"]:
            paint(rect,.2)
    rep=heat_image(heat,out/"repetition-heatmap.png")
    pal=heat_image(palette_heat/30,out/"palette-heatmap.png")
    annotated=Image.alpha_composite(image.convert("RGBA"),rep)
    annotated=Image.alpha_composite(annotated,pal)
    annotated=Image.alpha_composite(annotated,mask)
    d=ImageDraw.Draw(annotated)
    labelled={oid for f in ground['findings'] if f['rule'] in ['shadow_detached','outside_terrain','base_on_path'] for oid in f['ids']}
    for o in objects.values():
        x,y=camera.pixel(o["position"])
        if o['id'] in labelled and o.get("active",True) and 0<=x<image.width and 0<=y<image.height:
            d.text((x+3,y),o["id"],fill="white",stroke_width=1,stroke_fill="#332822")
    annotated.convert("RGB").save(out/"annotated.png")
    return annotated.convert("RGB")


def zoom_sheets(image, annotated, out, tile=256):
    """Każdy piksel źródła w jednym kadrze; powiększenia zachowują rzeczywiste 2×/3×.

    Arkusz jest podzielony na strony po 12 kadrów, aby nie tworzyć gigantycznych
    PNG. Osobny indeks ma miniatury wszystkich kadrów i ich współrzędne.
    """
    tiles=[]
    for y in range(0,image.height,tile):
        for x in range(0,image.width,tile):
            tiles.append({"number":len(tiles)+1,"rect_px":[x,y,min(x+tile,image.width),min(y+tile,image.height)]})
    outputs=[]
    for zoom in [2,3]:
        dest=out/f"zoom-{zoom}x";dest.mkdir()
        cellw,cellh=tile*zoom,tile*zoom+30
        for start in range(0,len(tiles),12):
            subset=tiles[start:start+12]
            board=Image.new("RGB",(cellw*3,cellh*((len(subset)+2)//3)),"#eee5d8")
            draw=ImageDraw.Draw(board)
            for i,entry in enumerate(subset):
                rect=entry["rect_px"];crop=annotated.crop(rect)
                crop=crop.resize((crop.width*zoom,crop.height*zoom),Image.Resampling.NEAREST)
                x,y=i%3*cellw,i//3*cellh
                board.paste(crop,(x,y+30))
                draw.text((x+5,y+7),f"#{entry['number']:03d} | {zoom}x | {rect}",fill="black")
            name=f"zoom-{zoom}x/page-{start//12+1:02d}.png"
            board.save(out/name);outputs.append(name)
    # Arkusz orientacyjny, bez skalowania oryginalnego renderu na dysku.
    thumbw=180;thumbh=210
    board=Image.new("RGB",(thumbw*5,thumbh*((len(tiles)+4)//5)),"#eee5d8")
    draw=ImageDraw.Draw(board)
    for i,entry in enumerate(tiles):
        crop=annotated.crop(entry["rect_px"]);crop.thumbnail((176,176))
        x,y=i%5*thumbw,i//5*thumbh
        board.paste(crop,(x,y+26));draw.text((x+4,y+7),f"#{entry['number']:03d}",fill="black")
    board.save(out/"contact-sheet.png")
    return {"tiles":tiles,"pages":outputs,"tile_source_px":tile,"zooms":[2,3],
            "overlays":"ground + repetition heat + palette dE76/30; legend.png; bez odbioru jakości"}
