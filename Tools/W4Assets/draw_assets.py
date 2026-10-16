#!/usr/bin/env python3
"""Deterministic W4 originals. Pillow only; no API, model, credits or packages.

Run from any directory: python3 Tools/W4Assets/draw_assets.py --review <directory>
Object and shadow share a 512x512 canvas and a ground-centre pivot. Ground
projection is exactly 2:1; the existing W1 grid is deliberately not modified.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import random
import re
import uuid

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
COOP = ROOT / 'Assets/ImportedEmber/estate_a5-04-pen-chicken.png'
HOUSE = ROOT / 'Assets/ImportedEmber/Inbox/House/whole_2x-fdcd8e9f8f5e.png'
SIZE, SS = 512, 3
INK = '#5c3d2e'
RNG = random.Random(41016)
SAMPLES = {}


def sample(name, path, target):
    im = Image.open(path).convert('RGBA')
    candidates = [(p[:3], i) for i, p in enumerate(im.getdata()) if p[3] == 255]
    rgb, index = min(candidates, key=lambda q: sum((a-b)**2 for a,b in zip(q[0], target)))
    value = '#%02x%02x%02x' % rgb
    SAMPLES[name] = {'color': value, 'reference': str(path.relative_to(ROOT)),
                     'pixel_top_left': [index % im.width, index // im.width]}
    return value


CREAM = sample('cream', COOP, (252, 239, 208))
CREAM_SHADE = sample('cream_shade', COOP, (231, 204, 166))
WOOD = sample('wood', COOP, (211, 155, 108))
WOOD_LIGHT = sample('wood_light', COOP, (239, 191, 139))
WOOD_DARK = sample('wood_dark', COOP, (162, 106, 68))
GRAIN = sample('grain', COOP, (184, 124, 81))
TERRA = sample('terracotta', COOP, (238, 142, 86))
TERRA_LIGHT = sample('terracotta_light', COOP, (249, 168, 111))
TERRA_SHADE = sample('terracotta_shade', COOP, (205, 113, 66))
SAGE = sample('sage', HOUSE, (128, 160, 96))
SAGE_LIGHT = sample('sage_light', HOUSE, (171, 192, 126))
SAGE_DARK = sample('sage_dark', HOUSE, (89, 121, 66))


class Canvas:
    def __init__(self):
        self.im = Image.new('RGBA', (SIZE*SS, SIZE*SS))
        self.d = ImageDraw.Draw(self.im)

    def poly(self, points, color, width=2.4, outline=INK):
        pts = [(round(x*SS), round(y*SS)) for x,y in points]
        self.d.polygon(pts, fill=color)
        if outline and width:
            self.d.line(pts + pts[:1], fill=outline, width=max(1,round(width*SS)), joint='curve')

    def line(self, points, color=INK, width=1.3):
        self.d.line([(round(x*SS),round(y*SS)) for x,y in points], fill=color,
                    width=max(1,round(width*SS)), joint='curve')

    def ellipse(self, box, color, width=1.6, outline=INK):
        self.d.ellipse(tuple(round(v*SS) for v in box),fill=color,
                       outline=outline if width else None,width=max(1,round(width*SS)))

    def finish(self):
        result = self.im.resize((SIZE,SIZE), Image.Resampling.LANCZOS)
        # A restrained, deterministic painted wash; keep the exact contour colour.
        # This is drawn at asset scale, so small previews do not acquire speckle.
        wash_rng=random.Random(20410)
        wash=Image.frombytes('L',(32,32),bytes(wash_rng.randrange(64,193) for _ in range(1024)))
        wash=wash.resize((SIZE,SIZE),Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(2))
        pixels=[]
        for index,(red,green,blue,alpha) in enumerate(result.getdata()):
            if not alpha:
                pixels.append((0,0,0,0));continue
            contour=abs(red-92)+abs(green-61)+abs(blue-46)<30
            delta=0 if contour else (wash.getpixel((index%SIZE,index//SIZE))-128)*.075
            pixels.append(tuple(max(0,min(255,round(v+delta))) for v in (red,green,blue))+(alpha,))
        result.putdata(pixels)
        return result


def p(x,y,z=0):
    return (52 + 125*(x+y), 348 + 62.5*(x-y) - 90*z)


def plane(c, corners, color, width=2.4, outline=INK):
    c.poly([p(*v) for v in corners],color,width,outline)


def beam(c,x,y,z0,z1,thickness=.075):
    t=thickness
    plane(c,[(x-t,y-t,z0),(x+t,y-t,z0),(x+t,y-t,z1),(x-t,y-t,z1)],WOOD,2.6)
    plane(c,[(x+t,y-t,z0),(x+t,y+t,z0),(x+t,y+t,z1),(x+t,y-t,z1)],WOOD_DARK,2.2)
    plane(c,[(x-t,y-t,z1),(x+t,y-t,z1),(x+t,y+t,z1),(x-t,y+t,z1)],WOOD_LIGHT,1.6)
    c.line([p(x-.027,y-.076,z0+.06),p(x-.027,y-.076,z1-.06)],WOOD_LIGHT,1.2)


def rail(c,a,b,width=7):
    c.line([p(*a),p(*b)],INK,width+3.5)
    c.line([p(*a),p(*b)],WOOD,width)
    c.line([p(a[0],a[1],a[2]+.016),p(b[0],b[1],b[2]+.016)],WOOD_LIGHT,1.4)


def crate(c,x,y,kind):
    w,h,z=.55,.62,.91
    # Dark interior and a low back rim. Produce sits inside, with front boards over it.
    plane(c,[(x,y,z),(x+w,y,z),(x+w,y+h,z),(x,y+h,z)],WOOD_DARK,2)
    for yy in [y+h,y]:
        plane(c,[(x,yy,z),(x+w,yy,z),(x+w,yy,z+.12),(x,yy,z+.12)],WOOD,1.8)
    plane(c,[(x+w,y,z),(x+w,y+h,z),(x+w,y+h,z+.12),(x+w,y,z+.12)],GRAIN,1.6)
    for row in range(3):
        for col in range(3):
            xx=x+.10+col*.16+RNG.uniform(-.018,.018)
            yy=y+.10+row*.17+RNG.uniform(-.025,.025)
            cx,cy=p(xx,yy,1.06)
            if kind=='carrot':
                c.poly([(cx-5,cy-4),(cx+6,cy-1),(cx+2,cy+14),(cx-2,cy+13)],TERRA,1.5)
                c.line([(cx-1,cy),(cx-3,cy+10)],TERRA_LIGHT,1.7)
                c.line([(cx+2,cy+5),(cx+4,cy+5)],TERRA_SHADE,1)
                for dx,dy in [(-5,-8),(0,-11),(5,-6)]:
                    c.line([(cx,cy-3),(cx+dx,cy+dy)],SAGE_DARK,2.5)
                    c.line([(cx,cy-4),(cx+dx,cy+dy)],SAGE_LIGHT,1)
            elif kind=='tomato':
                c.ellipse((cx-7,cy-7,cx+8,cy+6),TERRA_SHADE,1.5)
                c.ellipse((cx-6,cy-7,cx+6,cy+4),TERRA,0)
                c.ellipse((cx-4,cy-5,cx,cy-2),TERRA_LIGHT,0)
                c.line([(cx-4,cy-6),(cx,cy-8),(cx+4,cy-5),(cx,cy-7),(cx-1,cy-3)],SAGE_DARK,1.5)
            else:
                for dx,dy,r,color in [(-4,0,7,SAGE_DARK),(4,-1,8,SAGE),(0,-5,8,SAGE_LIGHT)]:
                    c.ellipse((cx+dx-r,cy+dy-r,cx+dx+r,cy+dy+r),color,1.3,outline=SAGE_DARK)
                c.line([(cx-4,cy+2),(cx-3,cy-4),(cx+1,cy-7)],SAGE,1)
                c.line([(cx+3,cy+2),(cx+5,cy-4)],SAGE_DARK,1)
    for za,zb in [(z+.01,z+.055),(z+.075,z+.15)]:
        plane(c,[(x,y-.02,za),(x+w,y-.02,za),(x+w,y-.02,zb),(x,y-.02,zb)],WOOD_LIGHT,1.5)
        c.line([p(x+.06,y-.025,za+.022),p(x+w-.05,y-.025,za+.022)],GRAIN,.8)
    for xx in [x+.025,x+w-.025]:
        plane(c,[(xx-.018,y-.025,z),(xx+.018,y-.025,z),(xx+.018,y-.025,z+.17),(xx-.018,y-.025,z+.17)],WOOD,1.2)
        cx,cy=p(xx,y-.026,z+.11);c.ellipse((cx-1,cy-1,cx+1,cy+1),INK,0)


def stall():
    c=Canvas()
    # Four supports, cross brace and shelf: a modest wooden L1 stand, no side props.
    for x in [.06,1.94]: beam(c,x,1.10,0,2.52)
    rail(c,(.09,1.09,.30),(1.91,1.09,.73),5)
    rail(c,(.09,1.09,.73),(1.91,1.09,.30),5)
    plane(c,[(0,.04,.24),(2,.04,.24),(2,1.12,.24),(0,1.12,.24)],WOOD_DARK)
    for i in range(8):
        x=i*.25
        plane(c,[(x,.04,.24),(x+.25,.04,.24),(x+.25,1.12,.24),(x,1.12,.24)],WOOD,1)
    # Side, front staves and counter rim.
    plane(c,[(2,.04,.26),(2,1.12,.26),(2,1.12,.87),(2,.04,.87)],WOOD_DARK)
    for i in range(10):
        x=i*.2
        color=WOOD_LIGHT if i%3==0 else WOOD
        plane(c,[(x,.015,.29),(x+.2,.015,.29),(x+.2,.015,.84),(x,.015,.84)],color,1.4)
        c.line([p(x+.05,.007,.35),p(x+.045,.007,.73)],GRAIN,.75)
        if i in [1,4,8]:
            cx,cy=p(x+.13,.005,.51)
            c.ellipse((cx-2,cy-4,cx+2,cy+4),GRAIN,.8,outline=WOOD_DARK)
    for za,zb in [(.27,.33),(.80,.88)]:
        plane(c,[(-.04,-.04,za),(2.04,-.04,za),(2.04,-.04,zb),(-.04,-.04,zb)],WOOD_LIGHT,2)
    plane(c,[(-.07,-.09,.90),(2.07,-.09,.90),(2.07,1.18,.90),(-.07,1.18,.90)],WOOD_LIGHT,2.8)
    for i in range(1,5):
        yy=-.09+i*1.27/5
        c.line([p(-.04,yy,.90),p(2.04,yy,.90)],GRAIN,1)
    for x,kind in [(.07,'tomato'),(.73,'carrot'),(1.39,'lettuce')]:
        crate(c,x,.29,kind)
    for x in [.06,1.94]: beam(c,x,.035,0,2.30)
    rail(c,(.06,.035,1.48),(.06,.39,2.20),6)
    rail(c,(1.94,.035,1.48),(1.94,.39,2.20),6)
    # Continuous striped awning, sloping toward the customer, with sewn scallops.
    xa,xb,ya,yb=-.13,2.13,-.15,1.30
    n=10
    for i in range(n):
        a=xa+(xb-xa)*i/n;b=xa+(xb-xa)*(i+1)/n
        color=CREAM if i%2 else TERRA
        light=CREAM if i%2 else TERRA_LIGHT
        shade=CREAM_SHADE if i%2 else TERRA_SHADE
        def roof(x,y):
            t=(y-ya)/(yb-ya)
            return p(x,y,2.30+.22*t-.045*math.sin(math.pi*t))
        pts=[roof(x,y) for x,y in [(a,ya),(b,ya),(b,yb),(a,yb)]]
        c.poly(pts,color,0)
        # Broad warm highlights and a narrow shaded fold, using only sampled colours.
        c.poly([roof(a+.025,ya+.04),roof(a+.065,ya+.04),roof(a+.065,yb-.03),roof(a+.025,yb-.03)],light,0)
        c.poly([roof(b-.027,ya),roof(b,ya),roof(b,yb),roof(b-.027,yb)],shade,0)
        edgeA,edgeB=roof(a,ya),roof(b,ya)
        scallop=[edgeA,edgeB,(edgeB[0],edgeB[1]+10)]
        for step in range(9):
            t=step/8
            scallop.append((edgeB[0]*(1-t)+edgeA[0]*t,
                            edgeB[1]*(1-t)+edgeA[1]*t+10+7*math.sin(math.pi*t)))
        c.poly(scallop,color,1.5)
        c.line([roof(a,ya+.04),roof(a,yb-.02)],GRAIN if i%2 else TERRA_SHADE,.65)
    c.line([p(xa,yb,2.52),p(xb,yb,2.52)],INK,3)
    c.line([p(xa,yb,2.53),p(xb,yb,2.53)],WOOD_LIGHT,1.2)
    c.line([p(xa,ya,2.30),p(xa,yb,2.52)],INK,2.6)
    c.line([p(xb,ya,2.30),p(xb,yb,2.52)],INK,2.6)
    c.line([p(xa,ya,2.30),p(xb,ya,2.30)],INK,2.4)
    return c.finish()


def lock_sign():
    c=Canvas()
    # Upright front plane follows the same 1:2 ground-axis slope as the stall.
    def q(u,v): return (73+u,98+.5*u+v)
    def face(points,color,width=2.5): c.poly([q(u,v) for u,v in points],color,width)
    face([(142,124),(164,124),(164,291),(153,302),(142,289)],WOOD_DARK)
    face([(135,120),(153,120),(153,295),(145,301),(135,290)],WOOD)
    c.line([q(140,166),q(140,285)],WOOD_LIGHT,2)
    # Back thickness and three warm planks with a calm blank number field at right.
    boundary=[(-4,7),(292,7),(301,21),(301,142),(289,153),(-4,153),(-12,141),(-12,22)]
    face([(u+9,v-5) for u,v in boundary],WOOD_DARK,3)
    face(boundary,WOOD_LIGHT,3.2)
    for v0,v1 in [(12,53),(55,99),(101,145)]:
        face([(-5,v0),(292,v0),(292,v1),(-5,v1)],CREAM_SHADE,1)
    # Grain remains outside the number field, so dynamic digits can stay legible.
    for u,v,length in [(5,25,35),(9,117,40),(9,134,31),(225,23,51),(244,127,34)]:
        c.line([q(u,v),q(u+length*.5,v-1.5),q(u+length,v)],GRAIN,.95)
    for u,v in [(2,17),(282,17),(2,135),(282,135)]:
        cx,cy=q(u,v);c.ellipse((cx-3,cy-3,cx+3,cy+3),WOOD_DARK,1.2)
        c.line([(cx-1,cy-1.5),(cx+1,cy+1.5)],CREAM,1)
    # Large forged shackle and ochre lock, on the left of the empty panel.
    shackle=[]
    for i in range(31):
        t=math.pi + math.pi*i/30
        shackle.append(q(64+28*math.cos(t),48+30*math.sin(t)))
    c.line([q(36,72),q(36,48)]+shackle+[q(92,72)],INK,12)
    c.line([q(36,72),q(36,48)]+shackle+[q(92,72)],CREAM_SHADE,7)
    c.line([q(36,64),q(36,48)]+shackle[:16],CREAM,2)
    face([(25,65),(104,65),(108,73),(108,123),(101,130),(25,130),(19,122),(19,74)],WOOD_DARK,2.7)
    face([(20,64),(99,64),(103,72),(103,120),(96,127),(20,127),(14,119),(14,73)],WOOD_LIGHT,2.7)
    face([(22,70),(95,70),(95,79),(22,79)],CREAM_SHADE,0)
    cx,cy=q(58,94);c.ellipse((cx-6,cy-6,cx+6,cy+6),INK,0)
    face([(55,96),(61,96),(64,110),(52,110)],INK,0)
    return c.finish()


def shadow(kind):
    im=Image.new('L',(SIZE*SS,SIZE*SS));d=ImageDraw.Draw(im)
    if kind=='stall':
        points=[p(-.1,-.09),p(2.07,-.09),p(2.13,1.13),p(-.1,1.13)]
        points=[(x+10,y+8) for x,y in points]
        d.polygon([(round(x*SS),round(y*SS)) for x,y in points],fill=57)
        for x,y in [p(.06,.035),p(1.94,.035),p(.06,1.10),p(1.94,1.10)]:
            d.ellipse(((x-14)*SS,(y-5)*SS,(x+21)*SS,(y+13)*SS),fill=69)
        blur=3
    else:
        d.ellipse((183*SS,455*SS,302*SS,490*SS),fill=62)
        d.ellipse((200*SS,472*SS,250*SS,488*SS),fill=70)
        blur=4
    im=im.filter(ImageFilter.GaussianBlur(blur*SS)).resize((SIZE,SIZE),Image.Resampling.LANCZOS)
    rgba=Image.new('RGBA',(SIZE,SIZE),'#4a4026');rgba.putalpha(im)
    rgba.putdata([px if px[3] else (0,0,0,0) for px in rgba.getdata()])
    return rgba


def metadata(path,pivot):
    # Same serialized TextureImporter as neighbouring Inbox buildings; IDs unique and stable.
    template=(ROOT/'Assets/ImportedEmber/Inbox/Buildings/w7-stall-l2_2x-567b5be232a1.png.meta').read_text()
    rel=str(path.relative_to(ROOT));name=path.stem
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'ember-unity/w4/'+rel).hex
    sid=uuid.uuid5(uuid.NAMESPACE_URL,'ember-unity/w4/sprite/'+rel).hex
    internal=int(sid[:15],16)
    template=re.sub(r'^guid: .*',f'guid: {guid}',template,flags=re.M)
    template=template.replace('w7-stall-l2_2x-567b5be232a1_0',name+'_0')
    template=template.replace('1249642257364269329',str(internal))
    template=re.sub(r'spriteID: [0-9a-f]+','spriteID: '+sid,template)
    template=re.sub(r'spritePivot: .*',f'spritePivot: {{x: {pivot[0]:.8f}, y: {pivot[1]:.8f}}}',template)
    template=template.replace('width: 272','width: 512').replace('height: 272','height: 512')
    template=template.replace('  userData: ','  userData: W4 procedural Pillow; ground 2:1; source Tools/W4Assets/manifest.json')
    Path(str(path)+'.meta').write_text(template)
    return guid


def previews(review,assets):
    review.mkdir(parents=True,exist_ok=True)
    fontpath='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    font=ImageFont.truetype(fontpath,18);small=ImageFont.truetype(fontpath,14)
    for kind,title in [('stall','Stragan L1 — bez beczek'),('sign','Tabliczka z kłódką — pole liczby puste')]:
        sheet=Image.new('RGBA',(1520,640),'#efe7d5');d=ImageDraw.Draw(sheet)
        d.text((24,18),title,fill=INK,font=font)
        refs=[('Kurnik / oryginał',Image.open(COOP).convert('RGBA'),None),
              ('Dom W1-r5 / oryginalny sprite',Image.open(HOUSE).convert('RGBA'),None),
              ('Nowy asset + osobny cień',assets[kind],assets[kind+'_shadow'])]
        for i,(label,obj,sh) in enumerate(refs):
            x=20+i*500
            # Checkerboard makes actual alpha visible; no baked background.
            for yy in range(80,580,20):
                for xx in range(x,x+480,20):
                    d.rectangle((xx,yy,xx+19,yy+19),fill='#ddd8c8' if ((xx-x)//20+yy//20)%2 else '#f7f0df')
            if sh:
                combined=Image.alpha_composite(sh,obj);combined.thumbnail((470,470))
            else:
                combined=obj.copy();combined.thumbnail((470,470))
            sheet.alpha_composite(combined,(x+(480-combined.width)//2,84+(480-combined.height)//2))
            d.text((x+4,598),label,fill=INK,font=small)
        sheet.convert('RGB').save(review/f'podglad-{kind}.png')
    # Additional preview keeps the specified W1 final render as direct reference.
    final=Path('/workspace/koordynacja/review/w1-r5/final/w1-start.png')
    if final.exists():
        im=Image.open(final).convert('RGBA');im.thumbnail((480,1000))
        sheet=Image.new('RGBA',(1040,1080),'#efe7d5');d=ImageDraw.Draw(sheet)
        sheet.alpha_composite(im,(20,50));d.text((20,15),'W1-r5 / historyczny render',fill=INK,font=font)
        for key,y in [('stall',40),('sign',540)]:
            combined=Image.alpha_composite(assets[key+'_shadow'],assets[key]);combined.thumbnail((480,480))
            sheet.alpha_composite(combined,(540,y))
        sheet.convert('RGB').save(review/'podglad-render-w1.png')


def main():
    cli=argparse.ArgumentParser();cli.add_argument('--review',type=Path,required=True);args=cli.parse_args()
    assets={'stall':stall(),'sign':lock_sign(),'stall_shadow':shadow('stall'),'sign_shadow':shadow('sign')}
    # Centre of each ground footprint, bottom-left normalized convention.
    pivot_stall=(252/512,1-373/512);pivot_sign=(222/512,1-480/512)
    destinations={'stall':('Buildings/w4-stall-l1.png',pivot_stall),
                  'stall_shadow':('Buildings/w4-stall-l1_shadow.png',pivot_stall),
                  'sign':('Props/lock-sign.png',pivot_sign),
                  'sign_shadow':('Props/lock-sign_shadow.png',pivot_sign)}
    manifest={'method':'Procedural Python/Pillow, deterministic seed 41016; no generative AI',
              'credits_spent':0,'outline':INK,'ground_projection':'2:1, dx=125 dy=62.5',
              'references':{str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in [COOP,HOUSE]},
              'palette':SAMPLES,'license_status':'Autorski rysunek proceduralny w projekcie właściciela; referencje z repo, bez zewnętrznych materiałów',
              'assets':[],'number_field':{'canvas':'Props/lock-sign.png','polygon_top_left':[[200,199],[342,270],[342,324],[200,253]],'text':'empty'}}
    for key,(rel,pivot) in destinations.items():
        path=ROOT/'Assets/ImportedEmber/Inbox'/rel;path.parent.mkdir(exist_ok=True,parents=True)
        assets[key].save(path);guid=metadata(path,pivot)
        manifest['assets'].append({'path':str(path.relative_to(ROOT)),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                                  'guid':guid,'size':[512,512],'alpha_bbox_top_left':assets[key].getchannel('A').getbbox(),
                                  'pivot':pivot,'max_alpha':assets[key].getchannel('A').getextrema()[1],
                                  'shadow':key.endswith('_shadow')})
    (ROOT/'Tools/W4Assets/manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
    previews(args.review,assets)
    print(json.dumps(manifest['assets'],indent=2))


if __name__=='__main__':main()
