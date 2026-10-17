"""Adaptery plan/rejestr i odczyt serializowanej sceny Unity (bez Unity/PyYAML)."""
from __future__ import annotations

import hashlib
import io
import json
import math
import re
from dataclasses import dataclass
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image

READ_HASHES = {}


def read_bytes(path):
    p=Path(path).resolve();raw=p.read_bytes();sha=hashlib.sha256(raw).hexdigest()
    if str(p) in READ_HASHES and READ_HASHES[str(p)]!=sha:
        raise ValueError('Wejście zmieniło się podczas analizy: '+str(p))
    READ_HASHES[str(p)]=sha
    return raw


def read_json(path):
    return json.loads(read_bytes(path).decode('utf-8-sig'))


def provenance(path):
    p = Path(path)
    return {"path": str(p.resolve()), "sha256": hashlib.sha256(read_bytes(p)).hexdigest()}


def project(x, y, tile_width=1., tile_height=.5):
    return np.array([(x-y)*tile_width/2, -(x+y)*tile_height/2], dtype=float)


def unproject(x, y):
    return np.array([x - 2 * y, -x - 2 * y])


@dataclass
class Camera:
    center: tuple
    ortho: float
    width: int
    height: int
    source: str = "explicit"

    def __post_init__(self):
        if self.ortho <= 0 or not math.isfinite(self.ortho):
            raise ValueError("Rozmiar ortho musi być dodatni i skończony")

    @property
    def ppu(self):
        return self.height / (2 * self.ortho)

    def pixel(self, point):
        x, y = point
        return [self.width / 2 + (x - self.center[0]) * self.ppu,
                self.height / 2 - (y - self.center[1]) * self.ppu]

    def rect(self, bounds):
        l, b, r, t = bounds
        return self.pixel([l, t]) + self.pixel([r, b])


@lru_cache(maxsize=256)
def rgba(path):
    with Image.open(io.BytesIO(read_bytes(path))) as im:
        return np.array(im.convert("RGBA"))


def profile(path, matrix, max_samples=48):
    """Dolny profil alfy; macierz odwzorowuje piksele PNG (Y w dół) na świat."""
    alpha = rgba(str(path))[:, :, 3] >= 16
    valid = np.flatnonzero(alpha.any(axis=0))
    if not len(valid):
        return []
    xs = valid[np.linspace(0, len(valid) - 1, min(max_samples, len(valid))).astype(int)]
    ys = alpha.shape[0] - 1 - np.argmax(alpha[::-1, xs], axis=0)
    return (np.column_stack([xs + .5, ys + .5, np.ones(len(xs))]) @ matrix.T)[:, :2].tolist()


def bounds_from_matrix(rect, matrix):
    x0, y0, x1, y1 = rect
    corners = np.array([[x0, y0, 1], [x1, y0, 1], [x1, y1, 1], [x0, y1, 1]]) @ matrix.T
    return [float(corners[:, 0].min()), float(corners[:, 1].min()),
            float(corners[:, 0].max()), float(corners[:, 1].max())]


def sprite_matrix(position, pivot, size, upp):
    w, h = size
    return np.array([[upp, 0, position[0] - pivot[0] * w * upp],
                     [0, -upp, position[1] + (1 - pivot[1]) * h * upp], [0, 0, 1.]])


def _field(body, key, default=None):
    # Whitespace must not consume the next YAML field after an empty value.
    m = re.search(r"^  " + re.escape(key) + r":[ \t]*([^\n]*)", body, re.M)
    return m.group(1).strip() if m else default


def _vector(value, names="xy", defaults=None):
    values = dict(re.findall(r"([xyzwrgba]):\s*([-+.\deE]+)", value or ""))
    defaults = defaults or [0] * len(names)
    return np.array([float(values.get(k, v)) for k, v in zip(names, defaults)])


def _ref(value):
    m = re.search(r"fileID:\s*(-?\d+)", value or "")
    return int(m.group(1)) if m else 0


class UnityScene:
    """Odczyt subsetu YAML: GameObject/Transform/SpriteRenderer/W2SceneItem/Camera.

    Nie ładuje prefabu, skryptów ani YAML tags. Rotacje 3D i stripped transforms
    odrzuca jawnie, zamiast produkować pozornie poprawne pomiary.
    """
    def __init__(self, path):
        self.path = Path(path)
        raw=read_bytes(self.path)
        self.source={"path":str(self.path.resolve()),"sha256":hashlib.sha256(raw).hexdigest()}
        self.blocks = {}
        for match in re.finditer(r"^--- !u!(\d+) &(-?\d+)([^\n]*)\n(.*?)(?=^--- !u!|\Z)",
                                 raw.decode('utf-8-sig'), re.M | re.S):
            kind, ident, flags, body = match.groups()
            if "stripped" in flags:
                raise ValueError("Scena z stripped prefab: potrzebny eksport JSON")
            self.blocks[int(ident)] = (int(kind), body)
        self.transforms = { _ref(_field(b, "m_GameObject")): ident
                            for ident, (k, b) in self.blocks.items() if k == 4 }

    @lru_cache(maxsize=None)
    def transform(self, ident):
        if ident == 0:
            return np.eye(3), True
        _, b = self.blocks[ident]
        p = _vector(_field(b, "m_LocalPosition"))
        s = _vector(_field(b, "m_LocalScale"), defaults=[1, 1])
        q = _vector(_field(b, "m_LocalRotation"), "xyzw", [0, 0, 0, 1])
        if abs(q[0]) + abs(q[1]) > 1e-5:
            raise ValueError("Rotacja 3D: potrzebny eksport rzutowanych bounds")
        angle = 2 * math.atan2(q[2], q[3])
        c, sn = math.cos(angle), math.sin(angle)
        local = np.array([[c*s[0], -sn*s[1], p[0]], [sn*s[0], c*s[1], p[1]], [0, 0, 1.]])
        parent, active = self.transform(_ref(_field(b, "m_Father")))
        go = self.blocks[_ref(_field(b, "m_GameObject"))][1]
        return parent @ local, active and _field(go, "m_IsActive", "1") != "0"

    def component_transform(self, ident):
        _, b = self.blocks[ident]
        return self.transform(self.transforms[_ref(_field(b, "m_GameObject"))])

    def camera(self, size):
        cams = [(i, b) for i, (k, b) in self.blocks.items() if k == 20 and _field(b, "orthographic") == "1"]
        if len(cams) != 1:
            raise ValueError("Nie można wybrać kamery sceny; podaj --camera")
        ident, b = cams[0]
        m, _ = self.component_transform(ident)
        return Camera(tuple(m[:2, 2]), float(_field(b, "orthographic size")), *size,
                      str(self.path) + ":Camera")

    def items(self):
        for ident, (kind, b) in self.blocks.items():
            if kind == 114 and "Ember.W2Farm.W2SceneItem" in b:
                yield ident, b

    def visual(self, ident, asset):
        _, b = self.blocks[ident]
        world, active = self.component_transform(ident)
        meta = read_bytes(str(asset)+'.meta').decode('utf-8-sig')
        ppu = re.search(r"^  spritePixelsToUnits:\s*([\d.eE+-]+)", meta, re.M)
        pivot = re.search(r"^  spritePivot:\s*(\{[^}]+\})", meta, re.M)
        mode = re.search(r"^  spriteMode:\s*(\d+)", meta, re.M)
        if mode and mode.group(1) != "1":
            raise ValueError("Sprite sheet nieobsługiwany bez eksportu JSON: " + str(asset))
        if not ppu or not pivot:
            raise ValueError("Brak PPU/pivot w meta: " + str(asset))
        im = rgba(str(asset)); size = [im.shape[1], im.shape[0]]
        local = sprite_matrix([0, 0], _vector(pivot.group(1)), size, 1/float(ppu.group(1)))
        matrix = world @ local
        alpha = Image.fromarray(im[:, :, 3]).point(lambda x: 255 if x >= 16 else 0).getbbox()
        if alpha is None:
            raise ValueError("Pusta alfa: " + str(asset))
        return {"bounds": bounds_from_matrix(alpha, matrix), "matrix": matrix.tolist(),
                "profile": profile(asset, matrix), "active": active and _field(b, "m_Enabled", "1") != "0",
                "tint": _vector(_field(b, "m_Color"), "rgba", [1, 1, 1, 1]).tolist(),
                "scale": [float(np.linalg.norm(world[:2, j])) for j in range(2)]}


def load_scene(root, plan_path, registry_path, camera, scene_path=None, build_path=None, measurements=None, asset_overlay=None):
    root = Path(root)
    def asset_path(relative):
        overlay=Path(asset_overlay)/relative if asset_overlay else None
        return overlay if overlay and overlay.is_file() else root/relative
    plan, registry = read_json(plan_path), read_json(registry_path)
    entries = {e["id"]: e for e in registry["assety"]}
    layout = plan["layout_ogrodu"]
    house = entries[registry["odniesienie"]["asset"]]
    house_width = registry["odniesienie"]["szerokosc_kafelki"] * registry["siatka"]["tile_width"]
    ha = house["alfa_px"]
    house_height = house_width * (ha[3]-ha[1]+1)/(ha[2]-ha[0]+1)
    warnings, objects = [], []

    def upp(e, trail=()):
        if e["id"] in trail:
            raise ValueError("Cykl skali rejestru")
        scale = e["skala"]
        like = scale.get("jak_asset")
        if like:
            return upp(entries[like], trail + (e["id"],))
        a = e["alfa_px"]
        return scale["wzgledem_domu"] * (house_height/(a[3]-a[1]+1) if scale["wymiar"] == "wysokosc" else house_width/(a[2]-a[0]+1))

    for o in layout["obiekty"]:
        rid = o.get("rejestr")
        # W1: rejestr ma mapowanie id obiektów i typów.
        if not rid:
            choices = [e for e in entries.values() if o["id"] in e.get("obiekty", [])]
            if not choices:
                choices = [e for e in entries.values() if e.get("sprite") == o.get("asset") and e.get("sprite")]
            if not choices:
                choices = [e for e in entries.values() if o.get("typ") in e.get("typy", [])]
            rid = choices[0]["id"] if len(choices) == 1 else None
        e = entries.get(rid)
        if o.get("osobny_sprite") is False:
            continue
        anchor = o.get("stopy") if e and e.get("kotwica") == "stopy" else None
        anchor = anchor or [o["x"]+o["w"]/2, o["y"]+o["h"]/2]
        pos = project(*anchor, registry["siatka"]["tile_width"], registry["siatka"]["tile_height"])
        if not e or not e.get("sprite"):
            corners=[project(x,y,registry["siatka"]["tile_width"],registry["siatka"]["tile_height"])
                     for x in [o["x"],o["x"]+o["w"]] for y in [o["y"],o["y"]+o["h"]]]
            corners=np.asarray(corners)
            objects.append({"id":o["id"],"type":o.get("typ"),"role":o.get("rola_slotu", ""),
                            "parent":o.get("parent"),"group":o.get("gaj_w2"),"registry_id":rid,
                            "sprite":"","position":pos.tolist(),"pivot":None,"profile":[],
                            "bounds":[*corners.min(axis=0),*corners.max(axis=0)],
                            "tint":[1,1,1,1],"scale":[1,1],"active":True,"shadow":None,
                            "footprint":[o["x"],o["y"],o["x"]+o["w"],o["y"]+o["h"]],"source":"procedural plan footprint"})
            continue
        matrix = sprite_matrix(pos, e["pivot"], e["rozmiar_px"], upp(e))
        a = e["alfa_px"]
        asset = asset_path(e["sprite"])
        points = profile(asset, matrix) if asset.is_file() else []
        objects.append({"id": o["id"], "type": o.get("typ"), "role": o.get("rola_slotu", ""),
                        "parent": o.get("parent"), "group": o.get("gaj_w2"), "registry_id": rid,
                        "sprite": str(asset), "position": pos.tolist(), "pivot": e["pivot"],
                        "bounds": bounds_from_matrix([a[0],a[1],a[2]+1,a[3]+1], matrix),
                        "profile": points, "matrix": matrix.tolist(), "tint": [1,1,1,1],
                        "scale": [upp(e), upp(e)], "footprint": [o["x"],o["y"],o["x"]+o["w"],o["y"]+o["h"]],
                        "active": o.get("typ") != "roslina", "source": "plan+registry", "shadow": None})
    # Preserve semantic data separately from the projected silhouette. A parcel
    # outline contains obstacles by design; a gate spans a path by design.
    planned = {o['id']: o for o in layout['obiekty']}
    for o in objects:
        spec = planned[o['id']]
        o['ground_container'] = o['type'] in {'odblokowanie', 'granica', 'obrys', 'rezerwa'}
        o['path_passable'] = o['type'] in {'brama', 'npc'}
        o['approach'] = spec.get('podejscie') or spec.get('wejscie')
        o['anchor_kind'] = entries.get(o.get('registry_id'), {}).get('kotwica')
    scene = UnityScene(scene_path) if scene_path else None
    sources = [provenance(plan_path), provenance(registry_path)]
    build = read_json(build_path) if build_path else {}
    if build_path:
        sources.append(provenance(build_path))
    if scene:
        sources.append(scene.source)
        indexed = {o["id"]: o for o in objects}
        seen = set()
        scene_only=0
        generated=0
        for ident, b in scene.items():
            oid = _field(b, "id")
            if oid not in indexed:
                # Scena może być starsza od edytowanego planu. Nie pomijamy
                # zapisanych rendererów tylko dlatego, że ich ID zniknął z planu.
                rid=_field(b,'registryId');entry=entries.get(rid,{})
                asset=_field(b,'sourceAsset','')
                o={"id":oid,"registry_id":rid,"type":_field(b,'kind'),"role":"","parent":None,
                   "group":_field(b,'landscapeGroup'),"sprite":str(asset_path(asset)) if asset else '',
                   "position":[0,0],"bounds":[0,0,0,0],"pivot":entry.get('pivot'),
                   "profile":[],"active":True,"tint":[1,1,1,1],"scale":[1,1],"shadow":None}
                # The builder expands BOUND into independent fence spans. Keep
                # their contact checks, but do not call these off-plan objects.
                if o['type'] == 'plot_rdzenia' and 'BOUND' in planned:
                    o['parent'] = 'BOUND'
                    o['generated_from'] = 'BOUND'
                    generated += 1
                elif scene.component_transform(ident)[1]:
                    scene_only += 1
                indexed[oid]=o;objects.append(o)
            seen.add(oid)
            o = indexed[oid]
            fp=re.search(r"^  footprint:\n(.*?)(?=^  \w|\Z)",b,re.M|re.S)
            if fp:
                vals=dict(re.findall(r"^    (x|y|width|height):\s*([-+.\deE]+)",fp.group(1),re.M))
                x,y,w,h=(float(vals[k]) for k in ['x','y','width','height'])
                o['footprint']=[x,y,x+w,y+h]
            o['registry_id']=_field(b,'registryId',o['registry_id'])
            o['type']=_field(b,'kind',o['type'])
            matrix, active = scene.component_transform(ident)
            o["position"] = matrix[:2, 2].tolist()
            o["source"] = "serialized Unity scene + sprite alpha"
            visual = _ref(_field(b, "visual"))
            if visual and o["sprite"]:
                actual_asset = asset_path(_field(b, "sourceAsset")) if _field(b,"sourceAsset") else Path(o['sprite'])
                try:
                    o.update(scene.visual(visual, actual_asset))
                    o["sprite"] = str(actual_asset)
                except (OSError, ValueError) as exc:
                    warnings.append(f"{oid}: {exc}; geometria planu")
            elif not visual:
                x,y=o['position'];o['bounds']=[x-.5,y-.5,x+.5,y+.5]
            o["active"] = active and o["active"]
            sid = _ref(_field(b, "contactShadow"))
            spec = build.get("shadows", {}).get(o["registry_id"], {})
            if sid:
                sm, sa = scene.component_transform(sid)
                shadow = {"center": sm[:2, 2].tolist(), "active": sa,
                          "contact": _vector(_field(b, "shadowContact")).tolist(),
                          "source": "serialized shadow transform"}
                if spec.get("asset"):
                    sp = asset_path(spec["asset"])
                    try:
                        sv = scene.visual(sid, sp)
                        shadow.update({k: sv[k] for k in ["matrix", "bounds", "active", "tint"]})
                        shadow["asset"] = str(sp)
                    except (ValueError, OSError) as exc:
                        warnings.append(f"{oid} cień: {exc}")
                o["shadow"] = shadow
        for o in objects:
            if o["id"] not in seen:
                o["active"] = False
        if scene_only:
            warnings.append(f'{scene_only} obiektów sceny nie występuje w bieżącym planie: analizowane według zapisanej sceny; drogi pochodzą z planu.')
        if generated:
            warnings.append(f'{generated} przęseł wygenerowanych z BOUND: elementy planu, kontrola kontaktu zachowana.')
        warnings.append("Scena odczytana bez Unity; zgodność rewizji renderu i sceny wymaga manifestu źródłowego.")
    elif measurements:
        m = read_json(measurements)
        sources.append(provenance(measurements))
        indexed = {o["id"]: o for o in objects}
        start = m["kadr_start"]
        mc = Camera(tuple(start["srodek"]), start["ortho"], 1080, 2340)
        def world(point):
            return [mc.center[0]+(point[0]-mc.width/2)/mc.ppu, mc.center[1]-(point[1]-mc.height/2)/mc.ppu]
        def rect(r):
            x,y,w,h=r
            l,t=world([x,y]);rr,b=world([x+w,y+h])
            return [l,b,rr,t]
        seen = set()
        for rec in m["obiekty"]:
            oid = rec["Id"]
            if oid not in indexed:
                warnings.append(f"{oid}: pomiar bez mapowania w rejestrze")
                continue
            seen.add(oid);o=indexed[oid]
            newpos = np.array(world(rec["px"])); delta=newpos-np.array(o["position"])
            o["profile"] = (np.asarray(o["profile"])+delta).tolist() if o["profile"] else []
            if o.get('matrix'):
                mat=np.array(o["matrix"]);mat[:2,2]+=delta;o["matrix"]=mat.tolist()
            o.update(position=newpos.tolist(),bounds=rect(rec["bounds_px"]),source="renderchek measured bounds/anchor")
            if rec.get("shadow_px") and rec.get("ShadowAlpha", 0)>0:
                sb=rect(rec["shadow_px"])
                o["shadow"]={"bounds":sb,"center":[(sb[0]+sb[2])/2,(sb[1]+sb[3])/2],"active":True,
                             "source":"renderchek shadow bounds (ellipse approximation)"}
        for o in objects:
            o["active"] = o["id"] in seen
        warnings.append("Cienie W1: przybliżenie elipsą z mierzonych bounds; bez izolowanej alfy nie dowodzi kontaktu.")
    surfaces={}
    road_spec=build.get('roads',{})
    if road_spec.get('asset'):
        rp=asset_path(road_spec['asset'])
        if rp.is_file():
            arr=rgba(str(rp));w,h=arr.shape[1],arr.shape[0]
            sx,sy=road_spec['size_u'];cx,cy=road_spec['center']
            matrix=[[sx/w,0,cx-sx/2],[0,-sy/h,cy+sy/2],[0,0,1]]
            surfaces['roads']={'sprite':str(rp),'matrix':matrix,'bounds':[cx-sx/2,cy-sy/2,cx+sx/2,cy+sy/2],'active':True}
    return {"objects": objects, "paths": layout.get("sciezki", []), "grid":registry["siatka"], 'surfaces':surfaces,
            "terrain": [layout["x"],layout["y"],layout["x"]+layout["w"],layout["y"]+layout["h"]],
            "camera": camera, "sources": sources, "warnings": warnings}
