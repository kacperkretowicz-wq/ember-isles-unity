"""Small code-native wicker basket; SVG is the editable source, no AI call."""
from PIL import Image, ImageDraw


def basket():
    from prepare import ART,HERE,ROOT,sprite_meta
    svg='''<svg xmlns="http://www.w3.org/2000/svg" width="160" height="150" viewBox="0 0 160 150">
<path d="M37 69 C28 1 126 1 123 69" fill="none" stroke="#5c3d2e" stroke-width="12"/>
<path d="M37 69 C28 1 126 1 123 69" fill="none" stroke="#d7ad70" stroke-width="6"/>
<ellipse cx="80" cy="75" rx="63" ry="26" fill="#79583e" stroke="#5c3d2e" stroke-width="4"/>
<ellipse cx="48" cy="66" rx="17" ry="15" fill="#dfa258" stroke="#5c3d2e" stroke-width="3"/>
<ellipse cx="79" cy="61" rx="18" ry="16" fill="#c5c56e" stroke="#5c3d2e" stroke-width="3"/>
<ellipse cx="110" cy="69" rx="16" ry="15" fill="#c77658" stroke="#5c3d2e" stroke-width="3"/>
<path d="M18 76 Q80 101 142 76 L132 122 Q80 148 28 122 Z" fill="#c59b64" stroke="#5c3d2e" stroke-width="4"/>
<path d="M24 91 Q80 115 137 91 M27 104 Q80 128 134 104 M30 117 Q80 140 130 117 M46 88 L50 131 M69 94 L70 136 M92 94 L91 136 M115 88 L112 131" fill="none" stroke="#967149" stroke-width="3"/>
</svg>
'''
    source=HERE/'basket-r15.svg'
    if source.exists() and source.read_text()!=svg:raise RuntimeError('Basket source changed')
    if not source.exists():source.write_text(svg)
    # The same vector geometry at 3x, downsampled for the existing sprite pipeline.
    im=Image.new('RGBA',(480,450));d=ImageDraw.Draw(im)
    def line(points,fill,width):d.line([(round(x*3),round(y*3)) for x,y in points],fill=fill,width=width*3,joint='curve')
    arc=[(80+43*__import__('math').cos(a),69+53*__import__('math').sin(a)) for a in [__import__('math').pi+i*__import__('math').pi/60 for i in range(61)]]
    line(arc,'#5c3d2e',12);line(arc,'#d7ad70',6)
    for bounds,fill in [((17,49,143,101),'#79583e'),((31,51,65,81),'#dfa258'),((61,45,97,77),'#c5c56e'),((94,54,126,84),'#c77658')]:
        d.ellipse(tuple(v*3 for v in bounds),fill=fill,outline='#5c3d2e',width=9)
    outline=[(18,76),(48,87),(80,93),(112,87),(142,76),(132,122),(106,133),(80,138),(54,133),(28,122)]
    d.polygon([(x*3,y*3) for x,y in outline],fill='#c59b64');line(outline+[outline[0]],'#5c3d2e',4)
    for y in (91,104,117):line([(24+(y-91)*.23,y),(52,y+9),(80,y+13),(108,y+9),(137-(y-91)*.23,y)],'#967149',3)
    for x in (46,69,92,115):line([(x,88 if x in (46,115) else 94),(x+(3 if x<80 else -3),131 if x in (46,115) else 136)],'#967149',3)
    path=ART/'basket-r15.png';im.resize((160,150),Image.Resampling.LANCZOS).save(path);sprite_meta(path,100)
    return str(path.relative_to(ROOT))
