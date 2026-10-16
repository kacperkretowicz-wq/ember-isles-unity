"""Code-native blank wooden arrows. Vector source and its raster derivative."""
from PIL import Image, ImageDraw


def waymarker():
    from prepare import ART,HERE,ROOT,sprite_meta
    shapes=[([(88,75),(105,75),(105,236),(88,236)],'#af8053'),
        ([(25,24),(144,35),(178,62),(140,79),(25,65)],'#e4c18a'),
        ([(164,87),(55,102),(22,129),(59,145),(164,128)],'#d5ad74')]
    im=Image.new('RGBA',(600,780));d=ImageDraw.Draw(im);svg=[]
    for points,fill in shapes:
        q=[(x*3,y*3) for x,y in points];d.polygon(q,fill=fill);d.line(q+[q[0]],fill='#5c3d2e',width=8)
        svg.append('<polygon points="'+' '.join(f'{x},{y}' for x,y in points)+f'" fill="{fill}" stroke="#5c3d2e" stroke-width="2.7"/>')
    text='<svg xmlns="http://www.w3.org/2000/svg" width="200" height="260" viewBox="0 0 200 260">\n'+'\n'.join(svg)+'\n</svg>\n'
    source=HERE/'waymarker-r14.svg'
    if source.exists() and source.read_text()!=text:raise RuntimeError('Waymarker vector/raster differ')
    if not source.exists():source.write_text(text)
    path=ART/'waymarker-r14.png';im.resize((200,260),Image.Resampling.LANCZOS).save(path);sprite_meta(path,100)
    return str(path.relative_to(ROOT))
