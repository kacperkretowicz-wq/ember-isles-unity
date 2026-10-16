"""Small code-native vector prop: cattails, in the house/coop palette.

The vector commands below are the source of truth; Pillow rasterizes the same
simple polygons/lines at 4x. No AI, packages, edits to originals or painted sheets.
"""
from pathlib import Path
from PIL import Image, ImageDraw


def reeds():
    from prepare import ART, sprite_meta, HERE
    shapes=[('ellipse',(30,190,166,224),'#789556',None,0)]
    for x,y,lean in [(61,67,-9),(99,35,7),(133,83,13)]:
        shapes.extend([('line',[(x-lean,204),(x,y+20)],'#5c3d2e',None,7),
            ('line',[(x-lean-1,202),(x-1,y+20)],'#728c49',None,3),
            ('round',(x-7,y-25,x+7,y+24),'#997047','#5c3d2e',3),
            ('line',[(x-3,y-18),(x-3,y+14)],'#c69c60',None,2)])
    for points in [[(79,211),(38,127),(53,142),(91,211)],[(91,214),(130,117),(132,143),(104,211)],
        [(56,207),(28,157),(45,165),(67,210)],[(116,210),(164,152),(154,179),(131,212)]]:
        shapes.append(('polygon',points,'#88a957','#5c3d2e',2))
    size=256;scale=3;im=Image.new('RGBA',(192*scale,size*scale));d=ImageDraw.Draw(im);svg=[]
    def coords(q):
        return tuple(v*scale for v in q) if isinstance(q[0],int) else [(x*scale,y*scale) for x,y in q]
    for kind,q,fill,outline,width in shapes:
        qq=coords(q)
        if kind=='ellipse':d.ellipse(qq,fill=fill)
        elif kind=='line':d.line(qq,fill=fill,width=width*scale)
        elif kind=='round':d.rounded_rectangle(qq,radius=7*scale,fill=fill,outline=outline,width=width*scale)
        else:d.polygon(qq,fill=fill);d.line(qq+[qq[0]],fill=outline,width=width*scale)
        attr=f'fill="{fill}" stroke="{outline or "none"}" stroke-width="{width}"'
        if kind=='ellipse':
            x,y,a,b=q;svg.append(f'<ellipse cx="{(x+a)/2}" cy="{(y+b)/2}" rx="{(a-x)/2}" ry="{(b-y)/2}" {attr}/>')
        elif kind=='round':
            x,y,a,b=q;svg.append(f'<rect x="{x}" y="{y}" width="{a-x}" height="{b-y}" rx="7" {attr}/>')
        else:
            points=' '.join(f'{x},{y}' for x,y in q)
            svg.append(f'<{ "polyline" if kind=="line" else "polygon"} points="{points}" '+
                (f'fill="none" stroke="{fill}" stroke-width="{width}"' if kind=='line' else attr)+'/>' )
    source=HERE/'reeds-r13.svg'
    text='<svg xmlns="http://www.w3.org/2000/svg" width="192" height="256" viewBox="0 0 192 256">\n'+'\n'.join(svg)+'\n</svg>\n'
    if source.exists() and source.read_text()!=text:raise RuntimeError('Vector source differs from its raster commands')
    if not source.exists():source.write_text(text)
    path=ART/'reeds-r13.png';im.resize((192,256),Image.Resampling.LANCZOS).save(path);sprite_meta(path,100)
    return str(path.relative_to(HERE.parents[2]))
