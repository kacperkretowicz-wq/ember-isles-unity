"""Reguły zgodności z C# PlanLogicValidator (L1–L13) dla SceneLogicLint.

Port geometrii z Assets/Editor/SceneBuild/PlanLogicValidator.cs + PlanCore.cs + AssetRegistry.cs
(gałąź claude/w1-petla, fdd24a8). Te same progi co w C#: JoinU=0,08 u, EndU=0,18 u, ReachU=0,30 u,
marginesy 0,02 / 0,05 / 0,12 kratki. Jednostka u = odległość na ekranie po rzucie izometrycznym
z rejestru (siatka tile_width / tile_height; domyślnie 1 i 0,65 jak w C#).

Działa dla planów schema_version 2 (format, który czyta C#). Każdy wpis ma pole "cs" =
[kod reguły C#, Id C#] — dokładnie tak, jak C# podpisuje swój FAIL — żeby run_corpus.py mógł
automatycznie pokazać rozjazd C# ↔ lint.
"""
import math
import kontrakt_straganu as KS  # kontrakt straganu z ustaleń Kacpra 16.10
from collections import defaultdict

JOIN_U, END_U, REACH_U = 0.08, 0.18, 0.30


def _f(v):
    return ("%.2f" % v).rstrip("0").rstrip(".") if isinstance(v, float) else str(v)


def _k(p):
    return (round(p[0], 6), round(p[1], 6))


def _num(v, d=0.0):
    try:
        x = float(v)
    except (TypeError, ValueError):
        return d
    return x


# ---------------- rejestr (AssetRegistry.cs) ----------------
class Rejestr:
    def __init__(self, raw):
        self.raw = raw or {}
        s = self.raw.get("siatka") or {}
        self.tw = _num(s.get("tile_width"), 1.0) or 1.0
        self.th = _num(s.get("tile_height"), 0.65) or 0.65
        self.pelny = "siatka" in self.raw and "assety" in self.raw  # format C# (schema rejestru 1)
        self.ikony = list(self.raw.get("wzorce_ikon", []))
        self.wpisy = []
        for a in self.raw.get("assety", []):
            e = dict(a)
            e["_sprite"] = bool(a.get("sprite"))
            e["_bw"] = e["_bh"] = 0.0
            # C#: podstawa parsowana tylko dla sprite'ów świata do sceny
            if e["_sprite"] and a.get("rola") == "swiat" and a.get("do_sceny") and isinstance(a.get("podstawa"), list) and len(a["podstawa"]) == 2:
                e["_bw"], e["_bh"] = float(a["podstawa"][0]), float(a["podstawa"][1])
            self.wpisy.append(e)
        od = self.raw.get("odniesienie") or {}
        self.ref_id = od.get("asset")
        self.house_w = _num(od.get("szerokosc_kafelki"), 0) * self.tw

    def get(self, i):
        return next((e for e in self.wpisy if e.get("id") == i), None) if i else None

    def by_sprite(self, p):
        return next((e for e in self.wpisy if p and e.get("sprite") == p), None)

    def resolve(self, o):
        """(wpis, błąd, ostrzeżenie) jak AssetRegistry.Resolve(o, GeometryW1)."""
        label = o["id"] + (" (" + o["nazwa"] + ")" if o.get("nazwa") else "")
        asset = o["raw"].get("asset")
        if asset and any(asset.startswith(p) for p in self.ikony):
            return None, label + ": asset jest ikoną/UI (" + asset + ") — zakaz L10, nie do sceny", None
        reg = o["raw"].get("rejestr")
        e = self.get(reg) if reg is not None else self.by_sprite(asset)
        if e is None and reg is None and not asset:
            e = next((x for x in self.wpisy if x.get("rola") == "proceduralny" and o["typ"] in (x.get("typy") or [])), None)
        if e is None:
            return None, label + ": brak wpisu w rejestrze assetów dla '" + str(reg or asset or o["typ"]) + "' — budowa odmówiona", None
        rola = e.get("rola")
        if rola in ("ikona", "ui") or not e.get("do_sceny"):
            return e, label + ": wpis '" + e["id"] + "' ma rolę " + str(rola) + ("" if e.get("do_sceny") else ", do_sceny=false") + " — NIE do sceny (L10)", None
        if e.get("status") == "odrzucony":
            return e, label + ": asset '" + e["id"] + "' odrzucony (" + str(e.get("zrodlo_statusu")) + ")", None
        typy = e.get("typy") or []
        if typy and o["typ"] not in typy:
            return e, label + ": asset '" + e["id"] + "' nie służy do typu '" + o["typ"] + "'", None
        if e.get("status") == "warunkowy":
            return e, None, label + ": asset '" + e["id"] + "' warunkowy — dopuszczony wyłącznie w odbiorze geometrii W1"
        return e, None, None

    # skala (UnitsPerPixel)
    def _alpha(self, e):
        a = e.get("alfa_px") or [0, 0, 0, 0]
        return a[2] - a[0] + 1, a[3] - a[1] + 1

    def upp(self, e):
        sk = e.get("skala") or {}
        if sk.get("jak_asset"):
            like = self.get(sk["jak_asset"])
            return self.upp(like) if like and like is not e else None
        aw, ah = self._alpha(e)
        if aw <= 0 or ah <= 0:
            return None
        house = self.get(self.ref_id)
        if sk.get("wymiar") == "wysokosc":
            if not house:
                return None
            hw, hh = self._alpha(house)
            return _num(sk.get("wzgledem_domu")) * self.house_w * hh / hw / ah
        return _num(sk.get("wzgledem_domu")) * self.house_w / aw

    def vis_w(self, e):
        u = self.upp(e); return None if u is None else u * self._alpha(e)[0]

    def vis_h(self, e):
        u = self.upp(e); return None if u is None else u * self._alpha(e)[1]

    def house_h(self):
        h = self.get(self.ref_id)
        if not h:
            return None
        hw, hh = self._alpha(h)
        return self.house_w * hh / hw


# ---------------- plan (PlanCore.cs) ----------------
def _draw(raw, etap):
    st = raw.get("stan")
    return (raw.get("rysuj") is not False and raw.get("osobny_sprite") is not False and raw.get("typ") != "granica"
            and st != "zamkniete" and (st != "ukryta" or _num(raw.get("zakup"), 0) <= etap))


def _feet(raw):
    if isinstance(raw.get("stopy"), list):
        return tuple(raw["stopy"])
    if isinstance(raw.get("prog"), list):
        return tuple(raw["prog"])
    x, y, w, h = _num(raw.get("x")), _num(raw.get("y")), _num(raw.get("w"), 1), _num(raw.get("h"), 1)
    return (x + w / 2, y + h)


def _on_seg(p, a, b):
    L = math.dist(a, b)
    return abs(math.dist(a, p) + math.dist(p, b) - L) < 1e-7


def _split(paths):
    verts = []
    for s in paths:
        verts += [s["A"], s["B"]]
    for a in paths:
        for b in paths:
            dx, dy = a["B"][0] - a["A"][0], a["B"][1] - a["A"][1]
            ex, ey = b["B"][0] - b["A"][0], b["B"][1] - b["A"][1]
            cr = dx * ey - dy * ex
            if abs(cr) < 1e-9:
                continue
            qx, qy = b["A"][0] - a["A"][0], b["A"][1] - a["A"][1]
            t = (qx * ey - qy * ex) / cr
            u = (qx * dy - qy * dx) / cr
            if 0 <= t <= 1 and 0 <= u <= 1:
                verts.append((a["A"][0] + dx * t, a["A"][1] + dy * t))
    uniq = {}
    for v in verts:
        uniq.setdefault(_k(v), v)
    ends = list(uniq.values())
    out = []
    for s in paths:
        cuts = sorted([p for p in ends if _on_seg(p, s["A"], s["B"])], key=lambda p: math.dist(s["A"], p))
        for i in range(1, len(cuts)):
            out.append({"id": s["id"] + "/" + str(i), "pid": s["pid"], "A": cuts[i - 1], "B": cuts[i], "w": s["w"]})
    return out


class _Body:
    __slots__ = ("o", "e", "x0", "y0", "x1", "y1", "blocks")

    def contains(self, x, y, m=0.0):
        return self.x0 - m < x < self.x1 + m and self.y0 - m < y < self.y1 + m

    def overlaps(self, x0, y0, x1, y1, eps=1e-6):
        return x0 < self.x1 - eps and x1 > self.x0 + eps and y0 < self.y1 - eps and y1 > self.y0 + eps

    @property
    def cx(self):
        return (self.x0 + self.x1) / 2

    @property
    def cy(self):
        return (self.y0 + self.y1) / 2


def sprawdz(plan, rejestr, etap, R):
    """Dopisuje do raportu R wpisy reguł zgodności z C#. Zwraca liczbę dopisanych BŁĘDÓW."""
    n0 = len(R.bledy)
    L = plan.get("layout_ogrodu", {})
    reg = Rejestr(rejestr)

    def fail(regula, cs_rule, cs_id, msg, xy=None, obiekt=None, **extra):
        R.blad(regula, msg, [round(xy[0], 3), round(xy[1], 3)] if xy else None, obiekt)
        R.wpisy[-1]["cs"] = [cs_rule, cs_id]
        R.wpisy[-1].update(extra)

    def warn(regula, msg, obiekt=None):
        R.ostrz(regula, msg, None, obiekt)

    # ---- obiekty ----
    objs, ids = [], set()
    for raw in L.get("obiekty", []):
        oid = raw.get("id")
        if not oid or oid in ids:
            fail("dane", "parse", str(oid), "Obiekt bez id albo powtórzone id: %s (C# odmówi wczytania planu)." % oid, obiekt=oid)
            continue
        ids.add(oid)
        if "do_zakupu" in raw and etap >= _num(raw.get("do_zakupu"), 0):
            continue  # ozdoba ustąpiła zakupowi (ScenePlan.Parse jej nie wczyta)
        o = {"id": oid, "typ": raw.get("typ"), "nazwa": raw.get("nazwa") or "", "x": _num(raw.get("x")), "y": _num(raw.get("y")),
             "w": _num(raw.get("w"), 1), "h": _num(raw.get("h"), 1), "raw": raw, "feet": _feet(raw), "draw": _draw(raw, etap)}
        objs.append(o)
    objs.sort(key=lambda o: o["id"])  # C#: plan.Objects sortowane po Id (Ordinal) — FirstOrDefault zależy od kolejności
    byid = {o["id"]: o for o in objs}

    def closed_spot(o):
        if o["draw"] or o["raw"].get("stan") != "zamkniete" or o["typ"] not in ("odblokowanie", "obrys"):
            return False
        sl = o["raw"].get("sloty") or []
        if not sl:
            return True
        return not all(s in byid and byid[s]["draw"] for s in sl)

    # ---- ścieżki ----
    raw_paths = []
    for s in L.get("sciezki", []):
        if _num(s.get("od_zakupu"), 0) > etap:
            continue
        pts = s.get("punkty") or []
        w = s.get("szerokosc_kafelki")
        if w is None and s.get("szerokosc") is not None:
            warn("dane", "Ścieżka %s ma 'szerokosc' zamiast 'szerokosc_kafelki' — C# odmówi wczytania planu (Invalid path); liczę z 'szerokosc'." % s.get("id"))
            w = s.get("szerokosc")
        if len(pts) < 2 or _num(w, 0) <= 0:
            fail("dane", "parse", str(s.get("id")), "Ścieżka %s: mniej niż 2 punkty albo brak dodatniej szerokości (C#: Invalid path)." % s.get("id"), obiekt=s.get("id"))
            continue
        for i in range(1, len(pts)):
            a, b = tuple(pts[i - 1]), tuple(pts[i])
            if math.dist(a, b) < 1e-7:
                fail("dane", "parse", s["id"], "Ścieżka %s: odcinek zerowej długości w %s (C#: Zero-length edge)." % (s["id"], a), a, s["id"])
                continue
            raw_paths.append({"id": s["id"] + "/" + str(i), "pid": s["id"], "A": a, "B": b, "w": float(w)})
    paths = _split(raw_paths)
    deg = defaultdict(int)
    for s in paths:
        deg[_k(s["A"])] += 1; deg[_k(s["B"])] += 1
    boundary = next((o for o in objs if o["typ"] == "granica"), None)
    if boundary is not None and any(k not in boundary["raw"] for k in ("x", "y", "w", "h")):
        fail("dane", "parse", boundary["id"], "Granica %s nie ma x/y/w/h — C# przyjmie (0,0) 1x1 i źle policzy płot, bramy i stopy. Uzupełnij obrys granicy; dalej liczę z obrysu wierzchołków płotu." % boundary["id"], obiekt=boundary["id"])
        wv = boundary["raw"].get("wierzcholki") or []
        if wv:
            xs = [v[0] for v in wv]; ys = [v[1] for v in wv]
            boundary = dict(boundary, x=min(xs), y=min(ys), w=max(xs) - min(xs), h=max(ys) - min(ys))
        else:
            boundary = dict(boundary, x=_num(L.get("x")), y=_num(L.get("y")), w=_num(L.get("w"), 1), h=_num(L.get("h"), 1))

    # ---- L10 / L7: assety i zakazy startu ----
    resolved = {}
    if reg.pelny:
        for o in objs:
            if not o["draw"]:
                continue
            e, err, wrn = reg.resolve(o)
            resolved[o["id"]] = e
            if err:
                fail("asset_rejestr", "L10", o["id"], err, (o["x"] + o["w"] / 2, o["y"] + o["h"] / 2), o["id"])
            elif wrn and etap == 0:
                warn("asset_rejestr", wrn, o["id"])
    else:
        for o in objs:
            if o["draw"] and rejestr:
                resolved[o["id"]] = reg.by_sprite(o["raw"].get("asset")) or reg.get(o["raw"].get("rejestr"))
    start = L.get("rysowanie_startu") or {}
    for zak in ("zwierzeta", "album", "ikona_pogody"):  # beczka_osobno ma już stara reguła stragan_beczki
        if start.get(zak) is True:
            fail("start_zakazane", "L7", "rysowanie_startu", "rysowanie_startu.%s = true — start nie może mieć: %s." % (zak, zak), obiekt="rysowanie_startu")
    for o in objs:
        if o["draw"] and o["typ"] in ("zwierze", "gracz", "pies"):
            fail("start_zakazane", "L7", o["id"], "%s %s: obiekt zakazany na starcie (zwierzę/postać gracza)." % (o["id"], o["nazwa"]), (o["x"], o["y"]), o["id"])

    # ---- podstawy (BuildBodies) ----
    bodies = []
    for o in objs:
        if o["typ"] in ("granica", "rezerwa", "podobszar"):
            continue
        cs = closed_spot(o)
        if not o["draw"] and not cs:
            continue
        e = resolved.get(o["id"]) if o["draw"] else None
        b = _Body(); b.o = o; b.e = e; b.blocks = o["typ"] not in ("npc", "brama")
        if e is not None and e["_sprite"] and e["_bw"] > 0:
            ax, ay = o["feet"] if e.get("kotwica") == "stopy" else (o["x"] + o["w"] / 2, o["y"] + o["h"] / 2)
            b.x0, b.x1, b.y0, b.y1 = ax - e["_bw"] / 2, ax + e["_bw"] / 2, ay - e["_bh"] / 2, ay + e["_bh"] / 2
            if o["typ"] != "npc" and (e["_bw"] > o["w"] + 1e-6 or e["_bh"] > o["h"] + 1e-6):
                fail("podstawa_wieksza", "L9", o["id"], "%s %s: narysowana podstawa %gx%g z rejestru większa niż rezerwacja planu %gx%g (obiekt wyjdzie poza swoje miejsce)." % (o["id"], o["nazwa"], e["_bw"], e["_bh"], o["w"], o["h"]), (ax, ay), o["id"])
            elif o["typ"] not in ("npc", "brama") and (o["w"] - e["_bw"] > 1.01 or o["h"] - e["_bh"] > 1.01):
                warn("podstawa_wieksza", "%s: rezerwacja planu %gx%g dużo większa niż rysunek %gx%g." % (o["id"], o["w"], o["h"], e["_bw"], e["_bh"]), o["id"])
        else:
            b.x0, b.x1, b.y0, b.y1 = o["x"], o["x"] + o["w"], o["y"], o["y"] + o["h"]
        bodies.append(b)
    # rezerwacje: tymczasowa ozdoba w swoim zamkniętym miejscu (w_rezerwacji) nie jest kolizją — tak jak C#
    def reserved(child, parent):
        return (child.o["typ"] == "dekoracja" and child.o["raw"].get("w_rezerwacji") == parent.o["id"]
                and parent.o["raw"].get("stan") == "zamkniete" and parent.o["typ"] in ("odblokowanie", "obrys")
                and child.x0 >= parent.x0 - 1e-6 and child.y0 >= parent.y0 - 1e-6
                and child.x1 <= parent.x1 + 1e-6 and child.y1 <= parent.y1 + 1e-6)
    for child in bodies:
        name = child.o["raw"].get("w_rezerwacji")
        if name is None:
            continue
        parent = next((b for b in bodies if b.o["id"] == name), None)
        if parent is None or not reserved(child, parent):
            fail("rezerwacja_dekoracji", "L3", child.o["id"] + " rezerwacja", "%s: ozdoba z w_rezerwacji = %s leży poza swoim zamkniętym miejscem (albo miejsce nie istnieje / nie jest zamknięte)." % (child.o["id"], name), (child.cx, child.cy), child.o["id"])
    blocking = [b for b in bodies if b.blocks]

    # ---- wstęgi (BuildRibbons) ----
    ribbons = []
    for s in paths:
        hw = s["w"] / 2
        ea = hw if deg[_k(s["A"])] > 1 else 0
        eb = hw if deg[_k(s["B"])] > 1 else 0
        dx, dy = s["B"][0] - s["A"][0], s["B"][1] - s["A"][1]
        ln = math.hypot(dx, dy); ux, uy = dx / ln, dy / ln
        a = (s["A"][0] - ux * ea, s["A"][1] - uy * ea); bb = (s["B"][0] + ux * eb, s["B"][1] + uy * eb)
        ribbons.append({"s": s, "x0": min(a[0], bb[0]) - abs(uy) * hw, "x1": max(a[0], bb[0]) + abs(uy) * hw,
                        "y0": min(a[1], bb[1]) - abs(ux) * hw, "y1": max(a[1], bb[1]) + abs(ux) * hw})
        if abs(ux) > 1e-9 and abs(uy) > 1e-9:
            fail("sciezka_skos", "L4", s["id"], "Ścieżka %s: odcinek %s→%s po skosie siatki (wstęga izometryczna nie pójdzie równo z kratkami)." % (s["pid"], _p(s["A"]), _p(s["B"])), s["A"], s["pid"])

    def U(x1, y1, x2, y2):
        dx = ((x1 - y1) - (x2 - y2)) * reg.tw / 2
        dy = ((x1 + y1) - (x2 + y2)) * reg.th / 2
        return math.hypot(dx, dy)

    def u_rect(x, y, x0, y0, x1, y1):
        return U(x, y, max(x0, min(x, x1)), max(y0, min(y, y1)))

    def u_paths(x, y):
        return min((u_rect(x, y, r["x0"], r["y0"], r["x1"], r["y1"]) for r in ribbons), default=float("inf"))

    # cele (Targets)
    targets = []
    for o in objs:
        if not (o["draw"] or closed_spot(o)):
            continue
        for key in ("wejscie", "podejscie", "prog", "stopy", "klient"):
            v = o["raw"].get(key)
            if isinstance(v, list) and len(v) == 2:
                targets.append((o["id"], tuple(v), key))
    for n in L.get("nakladki", []) or []:
        v = n.get("kotwica")
        if isinstance(v, list) and len(v) == 2:
            targets.append((n.get("id"), tuple(v), "etykieta"))

    # ---- L4 graf ----
    if not paths:
        fail("graf_rozlaczny", "L4", "sciezki", "Brak ścieżek w planie.", obiekt="sciezki")
    else:
        parent = {}
        def find(p):
            while parent[p] != p:
                parent[p] = parent[parent[p]]; p = parent[p]
            return p
        for s in paths:
            parent.setdefault(_k(s["A"]), _k(s["A"])); parent.setdefault(_k(s["B"]), _k(s["B"]))
        for s in paths:
            a, b = find(_k(s["A"])), find(_k(s["B"]))
            if a != b:
                parent[a] = b
        groups = defaultdict(set)
        for s in paths:
            groups[find(_k(s["A"]))].add(s["pid"])
        if len(groups) > 1:
            fail("graf_rozlaczny", "L4", "graf", "%d rozłączne części grafu ścieżek: %s." % (len(groups), " | ".join(",".join(sorted(g)) for g in groups.values())), obiekt="graf")
        nodes = {}
        for s in paths:
            nodes.setdefault(_k(s["A"]), s["A"]); nodes.setdefault(_k(s["B"]), s["B"])
        for kp, p in nodes.items():
            if deg[kp] != 1:
                continue
            pids = sorted({s["pid"] for s in paths if _k(s["A"]) == kp or _k(s["B"]) == kp})
            sid = ",".join(pids)
            best = min(((t[0], t[2], U(p[0], p[1], t[1][0], t[1][1])) for t in targets), key=lambda t: t[2], default=(None, None, float("inf")))
            ok = best[0] is not None and best[2] <= END_U
            at_b = boundary is not None and (abs(p[0] - boundary["x"]) < 1e-6 or abs(p[1] - boundary["y"]) < 1e-6 or abs(p[0] - (boundary["x"] + boundary["w"])) < 1e-6 or abs(p[1] - (boundary["y"] + boundary["h"])) < 1e-6)
            gate = at_b and any(o["typ"] == "brama" and math.dist(o["feet"], p) < 0.5 for o in objs)
            if not ok and not gate:
                fail("koniec_bez_celu", "L4", "koniec " + sid, "Ścieżka %s kończy się w %s w trawie: najbliższy cel %s (%s) %.2f u > %.2f u." % (sid, _p(p), best[0], best[1], best[2], END_U), p, pids[0] if pids else None)
                for r in ribbons:
                    if _k(r["s"]["A"]) == kp or _k(r["s"]["B"]) == kp:
                        continue
                    d = u_rect(p[0], p[1], r["x0"], r["y0"], r["x1"], r["y1"])
                    if JOIN_U < d < 0.45:
                        fail("przerwa", "L4", "przerwa " + sid, "Koniec ścieżki %s w %s jest %.2f u od %s bez połączenia (przerwana droga)." % (sid, _p(p), d, r["s"]["pid"]), p, pids[0] if pids else None)
                        break

    # ---- L4 ścieżka pod obiektem (PathCollisions) ----
    for r in ribbons:
        s = r["s"]
        for b in blocking:
            if not b.overlaps(r["x0"], r["y0"], r["x1"], r["y1"], 0.02):
                continue
            goal_end = (deg[_k(s["A"])] == 1 and b.contains(s["A"][0], s["A"][1], 0.05)) or (deg[_k(s["B"])] == 1 and b.contains(s["B"][0], s["B"][1], 0.05))
            ox = min(r["x1"], b.x1) - max(r["x0"], b.x0); oy = min(r["y1"], b.y1) - max(r["y0"], b.y0)
            if goal_end and min(ox, oy) <= 0.55:
                continue
            c = ((max(r["x0"], b.x0) + min(r["x1"], b.x1)) / 2, (max(r["y0"], b.y0) + min(r["y1"], b.y1)) / 2)
            fail("sciezka_pod_obiektem", "L4", "kolizja " + s["pid"], "Ścieżka %s (szer. %g, odcinek %s→%s) wchodzi pod %s %s na %.2f kratki (podstawa %s–%s)." % (s["pid"], s["w"], _p(s["A"]), _p(s["B"]), b.o["id"], b.o["nazwa"], min(ox, oy), _p((b.x0, b.y0)), _p((b.x1, b.y1))), c, b.o["id"], sciezka=s["pid"])

    # ---- L8 dojście (Access) ----
    for b in bodies:
        o = b.o
        if o["typ"] not in ("grzadka", "budynek", "mebel", "odblokowanie", "obrys", "brama"):
            continue
        pts = [(tuple(o["raw"][k]), k) for k in ("podejscie", "wejscie", "klient", "prog") if isinstance(o["raw"].get(k), list) and len(o["raw"][k]) == 2]
        if not pts:
            fail("dojscie", "L8", o["id"], "%s %s: brak punktu podejścia/wejścia w planie." % (o["id"], o["nazwa"]), (b.cx, b.cy), o["id"])
            continue
        cand = []
        for p, k in pts:
            inside = next((x for x in blocking if x is not b and x.contains(p[0], p[1], -0.02)), None)
            cand.append((u_paths(*p), p, k, u_rect(p[0], p[1], b.x0, b.y0, b.x1, b.y1), inside))
        path, p, k, near, inside = min(cand, key=lambda c: c[0])
        if inside is not None:
            why = "punkt %s %s leży w %s" % (k, _p(p), inside.o["id"])
        elif path > REACH_U:
            why = "punkt %s %s jest %.2f u od brzegu ścieżki (> %.2f u)" % (k, _p(p), path, REACH_U)
        elif near > 0.55:
            why = "punkt %s %s jest %.2f u od obiektu (> 0,55 u)" % (k, _p(p), near)
        else:
            continue
        fail("dojscie", "L8", o["id"], "%s %s: %s." % (o["id"], o["nazwa"], why), p, o["id"])

    # ---- L1/L2/L8 stopy postaci (Feet) ----
    for n in [b for b in bodies if b.o["typ"] == "npc"]:
        f = n.o["feet"]
        under = next((b for b in blocking if b.contains(f[0], f[1], 0.12)), None)
        in_plot = boundary is None or (boundary["x"] < f[0] < boundary["x"] + boundary["w"] and boundary["y"] < f[1] < boundary["y"] + boundary["h"])
        if under is not None:
            fail("stopy_w_obiekcie", "L1", n.o["id"], "Stopy %s %s na/obok podstawy %s %s (margines 0,12) — postać stałaby na meblu/w obiekcie." % (n.o["id"], _p(f), under.o["id"], under.o["nazwa"]), f, n.o["id"])
        elif not in_plot:
            fail("stopy_w_obiekcie", "L1", n.o["id"], "Stopy %s %s poza działką." % (n.o["id"], _p(f)), f, n.o["id"])
        d = u_paths(*f)
        if d > REACH_U:
            fail("stopy_daleko", "L8", n.o["id"] + " stopy", "Stopy %s %s są %.2f u od brzegu ścieżki (> %.2f u)." % (n.o["id"], _p(f), d, REACH_U), f, n.o["id"])
        for b in blocking:
            if b.o["typ"] not in ("mebel", "budynek"):
                continue
            front, back, feet = b.x1 + b.y1, b.x0 + b.y0, f[0] + f[1]
            if feet > back + 0.05 and feet < front - 0.05 and _screen_x(b, f) and b.contains(f[0], f[1], 0.35):
                fail("kolejnosc_rysowania", "L2", n.o["id"] + "/" + b.o["id"], "Stopy %s %s w pasie głębokości %s — kolejność rysowania niejednoznaczna." % (n.o["id"], _p(f), b.o["id"]), f, n.o["id"])
    basia = next((b for b in bodies if b.o["typ"] == "npc" and "Basia" in b.o["nazwa"]), None)
    table = next((b for b in bodies if b.e and b.e.get("rola_mebla") == "stol"), None)
    if basia and table:
        f = basia.o["feet"]
        reach = math.hypot(max(0, max(table.x0 - f[0], f[0] - table.x1)), max(0, max(table.y0 - f[1], f[1] - table.y1)))
        if reach < 0.1 or reach > 0.6:
            fail("basia_stol", "L1", "Basia/stół", ("Basia wchodzi w stół (stopy %.2f < 0,1 kratki od blatu)." % reach) if reach < 0.1 else ("Basia %.2f kratki od stołu — ręka nie sięgnie blatu." % reach), f, basia.o["id"])
    for z in L.get("zatoki_npc", []) or []:
        st = z.get("stopy")
        if not (isinstance(st, list) and len(st) == 2):
            continue
        under = next((b for b in blocking if b.contains(st[0], st[1], 0.12)), None)
        if under is not None:
            fail("zatoka_w_obiekcie", "L1", z.get("id"), "Zatoka NPC %s %s leży w obiekcie %s %s (podstawa %s–%s, margines 0,12) — NPC stanąłby w budynku." % (z.get("id"), _p(st), under.o["id"], under.o["nazwa"], _p((under.x0, under.y0)), _p((under.x1, under.y1))), st, z.get("id"), w_obiekcie=under.o["id"])

    # ---- L13 siedziska ----
    tables = [b for b in bodies if b.e and b.e.get("rola_mebla") == "stol"]
    for s in [b for b in bodies if b.e and b.e.get("rola_mebla") == "siedzisko"]:
        ad, pd = s.e.get("kierunek_siedziska"), s.o["raw"].get("kierunek_siedziska")
        if pd is not None and pd != ad:
            fail("siedzisko", "L13", s.o["id"], "%s: plan wymaga siedziska w %s, a sprite '%s' patrzy w %s." % (s.o["id"], pd, s.e.get("id"), ad), (s.cx, s.cy), s.o["id"])
        if not tables:
            fail("siedzisko", "L13", s.o["id"], "%s: siedzisko bez stołu." % s.o["id"], obiekt=s.o["id"]); continue
        t = min(tables, key=lambda x: abs(x.cx - s.cx) + abs(x.cy - s.cy))
        if ad == "+x":
            facing, gap, lat, ms = t.cx > s.cx, t.x0 - s.x1, min(s.y1, t.y1) - max(s.y0, t.y0), min(s.y1 - s.y0, t.y1 - t.y0)
        elif ad == "-x":
            facing, gap, lat, ms = t.cx < s.cx, s.x0 - t.x1, min(s.y1, t.y1) - max(s.y0, t.y0), min(s.y1 - s.y0, t.y1 - t.y0)
        elif ad == "+y":
            facing, gap, lat, ms = t.cy > s.cy, t.y0 - s.y1, min(s.x1, t.x1) - max(s.x0, t.x0), min(s.x1 - s.x0, t.x1 - t.x0)
        elif ad == "-y":
            facing, gap, lat, ms = t.cy < s.cy, s.y0 - t.y1, min(s.x1, t.x1) - max(s.x0, t.x0), min(s.x1 - s.x0, t.x1 - t.x0)
        else:
            fail("siedzisko", "L13", s.o["id"], "%s: siedzisko bez kierunku w rejestrze." % s.o["id"], obiekt=s.o["id"]); continue
        if not (facing and -0.02 <= gap <= 0.45 and lat >= 0.5 * ms):
            why = ("odwrócone od stołu %s" % t.o["id"]) if not facing else ("%.2f kratki od stołu (nie dosunięte)" % gap) if gap > 0.45 else "wchodzi w stół" if gap < -0.02 else "obok stołu, nie naprzeciw blatu"
            fail("siedzisko", "L13", s.o["id"], "%s (%s): siedzisko %s." % (s.o["id"], ad, why), (s.cx, s.cy), s.o["id"])

    # ---- L5/L12/L4 płot i bramy ----
    if boundary is None:
        fail("plot_otwory", "L5", "plot", "Brak granicy działki.", obiekt="plot")
    else:
        gates_all = [o for o in objs if o["typ"] == "brama"]
        gates = [o for o in gates_all if o["draw"]]
        covered = 0.0
        w = [tuple(p) for p in boundary["raw"].get("wierzcholki", [])]
        for i in range(1, len(w)):
            a, b = w[i - 1], w[i]; ln = math.dist(a, b); cnt = math.ceil(ln * 4)
            for j in range(cnt):
                u = (a[0] + (b[0] - a[0]) * j / cnt, a[1] + (b[1] - a[1]) * j / cnt)
                v = (a[0] + (b[0] - a[0]) * (j + 1) / cnt, a[1] + (b[1] - a[1]) * (j + 1) / cnt)
                m = ((u[0] + v[0]) / 2, (u[1] + v[1]) / 2)
                if any(math.dist(m, g["feet"]) < max(g["w"], g["h"]) / 2 + 0.001 for g in gates_all):
                    continue
                covered += math.dist(u, v)
        per = 2 * (boundary["w"] + boundary["h"])
        if abs((per - covered) - len(gates)) >= 0.3:
            fail("plot_otwory", "L5", "plot", "Płot: obwód %.1f kratek, przęsła %.1f, otwory %.1f, a bram %d — dziura w płocie albo brama bez otworu." % (per, covered, per - covered, len(gates)), obiekt=boundary["id"])
        for g in gates:
            p = g["feet"]
            on_line = abs(p[0] - boundary["x"]) < 1e-6 or abs(p[1] - boundary["y"]) < 1e-6 or abs(p[0] - (boundary["x"] + boundary["w"])) < 1e-6 or abs(p[1] - (boundary["y"] + boundary["h"])) < 1e-6
            if not on_line:
                fail("brama_poza_plotem", "L5", g["id"], "Brama %s: próg %s poza linią płotu (brama wisi w trawie)." % (g["id"], _p(p)), p, g["id"])
            ge = None
            if reg.pelny:
                ge = reg.resolve(g)[0]
            if ge is not None and ge.get("orientacja"):
                line = "x" if (abs(p[1] - boundary["y"]) < 1e-6 or abs(p[1] - (boundary["y"] + boundary["h"])) < 1e-6) else "y"
                if ge["orientacja"] != line:
                    fail("brama_orientacja", "L12", g["id"], "Brama %s: sprite biegnie wzdłuż osi %s, a płot w tym miejscu wzdłuż %s (brama w poprzek płotu)." % (g["id"], ge["orientacja"], line), p, g["id"])
            d = min((U(q[0], q[1], p[0], p[1]) for s in paths for q in (s["A"], s["B"])), default=float("inf"))
            if d > END_U:
                fail("brama_bez_drogi", "L4", g["id"] + " droga", "Brama %s: żaden koniec ścieżki nie dochodzi do progu %s (najbliższy %.2f u > %.2f u)." % (g["id"], _p(p), d, END_U), p, g["id"])

    # ---- L6 siatka grządek ----
    beds = [b.o for b in bodies if b.o["typ"] == "grzadka"]
    if beds:
        if not all(abs(o["w"] - beds[0]["w"]) < 1e-6 and abs(o["h"] - beds[0]["h"]) < 1e-6 for o in beds):
            fail("grzadki_siatka", "L6", "grzadki-rozmiar", "Grządki różnej wielkości.", obiekt="grzadki")
        blocks = defaultdict(list)
        for o in beds:
            blocks[o["id"][:1]].append(o)
        for k, bl in blocks.items():
            xs = sorted({o["x"] for o in bl}); ys = sorted({o["y"] for o in bl})
            even = lambda v: len(v) < 3 or len({round(b - a, 9) for a, b in zip(v, v[1:])}) == 1
            max_zak = len(L.get("zakupy_par") or [])
            if even(xs) and even(ys) and len(bl) != len(xs) * len(ys) and 0 < etap < max_zak:
                # C# liczy L6 tylko na starcie i po wszystkich zakupach; w etapie pośrednim dziura po
                # niekupionej parze jest naturalna — ostrzeżenie, nie błąd (r3 etap 5: blok C w kształcie L).
                warn("grzadki_siatka", "Blok grządek %s w etapie %d: dziura w siatce (%d grządek na %dx%d) — do kupienia później." % (k, etap, len(bl), len(xs), len(ys)), "blok " + k)
            elif not (even(xs) and even(ys) and len(bl) == len(xs) * len(ys)):
                fail("grzadki_siatka", "L6", "blok " + k, "Blok grządek %s: nierówne odstępy lub dziura w siatce (%d grządek na %dx%d)." % (k, len(bl), len(xs), len(ys)), obiekt="blok " + k)

    # ---- Stragan (C#: nazwa zaczyna się od 'Stragan', dom = G01) ----
    stall = next((b for b in bodies if b.o["nazwa"].startswith("Stragan")), None)
    house = next((b for b in bodies if b.o["id"] == "G01"), None) or next(
        (b for b in bodies if b.o["typ"] == "budynek" and "dom" in b.o["nazwa"].lower()), None)
    if stall and house and not KS.nowy_kontrakt(plan, stall.o["raw"]):
            gx = max(0, max(house.x0 - stall.x1, stall.x0 - house.x1)); gy = max(0, max(house.y0 - stall.y1, stall.y0 - house.y1))
            gap = max(gx, gy)
            if gap > 3.0 or gap < 0.5:
                fail("stragan_odstep", "Stragan", "G03 przy domu", ("Stragan %.1f kratki od domu (> 3) — nie jest przy domu." % gap) if gap > 3 else ("Stragan %.2f kratki od domu (< 0,5) — dotyka domu, ganek/dach go zasłoni." % gap), (stall.cx, stall.cy), stall.o["id"])
            cl = stall.o["raw"].get("klient")
            if not (isinstance(cl, list) and len(cl) == 2):
                fail("stragan_klient", "Stragan", "G03 klient", "Stragan %s: brak punktu klienta." % stall.o["id"], obiekt=stall.o["id"])
            else:
                front = cl[1] >= stall.y1 - 0.05
                d = u_paths(*cl)
                if not front or d > REACH_U:
                    fail("stragan_klient", "Stragan", "G03 klient", ("Klient %s nie stoi przed ladą (strona +y, lada kończy się na y=%.2f)." % (_p(cl), stall.y1)) if not front else ("Klient straganu %s jest %.2f u od ścieżki (> %.2f u)." % (_p(cl), d, REACH_U)), cl, stall.o["id"])
            main = [s for s in paths if s["id"].startswith("P01/")]
            main_y = sum((s["A"][1] + s["B"][1]) / 2 for s in main) / len(main) if main else 10.5
            if not abs(stall.y0 - (main_y + 0.5)) < 1.01:
                fail("stragan_przy_drodze", "Stragan", "G03 widoczny z drogi", "Stragan nie stoi przy głównej drodze P01 (odstęp %.2f kratki od y=%.2f%s)." % (stall.y0 - (main_y + 0.5), main_y + 0.5, "" if main else "; brak P01 — C# zakłada y=10,5"), (stall.cx, stall.y0), stall.o["id"])
    elif stall and house:
        _stragan_ustalenia(plan, L, objs, stall, house, reg, ribbons, U, u_rect, u_paths, fail)

    # ---- L3 podstawy nachodzą (Overlaps) ----
    solid = [b for b in bodies if b.blocks or b.o["typ"] == "npc"]
    for i in range(len(solid)):
        for j in range(i + 1, len(solid)):
            a, b = solid[i], solid[j]
            if reserved(a, b) or reserved(b, a):
                continue
            if a.overlaps(b.x0, b.y0, b.x1, b.y1, 0.02):
                c = ((max(a.x0, b.x0) + min(a.x1, b.x1)) / 2, (max(a.y0, b.y0) + min(a.y1, b.y1)) / 2)
                fail("kolizja_podstaw", "L3", a.o["id"] + "/" + b.o["id"], "Podstawy %s i %s nachodzą na siebie (obiekt wbity w obiekt; podstawy z rejestru)." % (a.o["id"], b.o["id"]), c, a.o["id"], z=b.o["id"])

    # ---- L4 trasy NPC (Routes) ----
    pids = {s.get("id") for s in L.get("sciezki", [])}
    for t in ((L.get("ruch_npc") or {}).get("trasy") or []):
        for name, val in t.items():
            if not isinstance(val, list):
                continue
            for step in val:
                if isinstance(step, str) and len(step) >= 3 and step[0] == "P" and step[1].isdigit() and step not in pids:
                    fail("trasa_bez_sciezki", "L4", "trasa " + str(t.get("id")), "Trasa %s '%s' używa nieistniejącej ścieżki %s (graf ścieżek ma: %s)." % (t.get("id"), name, step, ",".join(sorted(p for p in pids if p))), obiekt=t.get("id"), sciezka=step, trasa=name)

    # ---- L9 proporcje rejestru (RegistryScale) ----
    if reg.pelny and reg.house_w > 0:
        def chk(eid, val, exp, tol, what):
            e = reg.get(eid)
            if e is None or not e["_sprite"]:
                return
            v = val(e)
            if v is not None and abs(v - exp) > tol:
                fail("rejestr_skala", "L9", eid, "Rejestr %s: %s %.3f (v3: %g ± %g)." % (eid, what, v, exp, tol), obiekt=eid)
        hh = reg.house_h()
        chk("stragan", lambda e: (reg.vis_w(e) or 0) / reg.house_w, 0.41, 0.012, "szerokość/dom")
        if hh:
            chk("basia", lambda e: (reg.vis_h(e) or 0) / hh, 0.38, 0.012, "wysokość/dom")
        chk("grzadka-rama", lambda e: reg.house_w / reg.vis_w(e) if reg.vis_w(e) else None, 2.2, 0.08, "dom/grządka")
    return len(R.bledy) - n0


def _p(p):
    return "(%s, %s)" % tuple(("%g" % round(v, 2)) for v in p)


def _screen_x(b, f):
    fx = (f[0] - f[1]) / 2
    xs = [b.x0 - b.y0, b.x1 - b.y0, b.x0 - b.y1, b.x1 - b.y1]
    return min(xs) / 2 - 0.3 < fx < max(xs) / 2 + 0.3


def _stragan_ustalenia(plan, L, objs, stall, house, reg, ribbons, U, u_rect, u_paths, fail):
    """Stragan wg ustaleń Kacpra 16.10 — dane z planu (stragan_strona, rezerwacja_W4, kontrakt_straganu)."""
    raw = stall.o["raw"]; sid = stall.o["id"]; c = (stall.cx, stall.cy)
    K = KS.parametry(plan)
    hw = reg.house_w or (house.x1 - house.x0) * reg.tw
    strona = L.get("stragan_strona")
    gx = max(0, max(house.x0 - stall.x1, stall.x0 - house.x1)); gy = max(0, max(house.y0 - stall.y1, stall.y0 - house.y1))
    if max(gx, gy) < 0.5:
        fail("stragan_odstep", "Stragan", "G03 z dala od domu", "Stragan %s dotyka domu (%.2f kratki < 0,5) — %s." % (sid, max(gx, gy), KS.DECYZJE), c, sid)
    d = U(stall.cx, stall.cy, house.cx, house.cy) / hw if hw > 0 else float("inf")
    if "min_odl_D" in K and d < K["min_odl_D"]:
        fail("stragan_odstep", "Stragan", "G03 z dala od domu", "Stragan %s stoi %.2f D od domu (kontrakt: co najmniej %.2f D)." % (sid, d, K["min_odl_D"]), c, sid)
    if "max_odl_D" in K and d > K["max_odl_D"]:
        fail("stragan_odstep", "Stragan", "G03 z dala od domu", "Stragan %s stoi %.2f D od domu (kontrakt: najwyżej %.2f D)." % (sid, d, K["max_odl_D"]), c, sid)
    os_ekranu = ((stall.cx - stall.cy) - (house.cx - house.cy)) * reg.tw / 2  # <0 = lewo (zachód) na ekranie
    przod = stall.x0 < house.x1 and stall.x1 > house.x0 and stall.y0 >= house.y1
    if abs(os_ekranu) < hw / 2 or (przod and not strona):
        fail("stragan_os", "Stragan", "G03 poza osią domu", "Stragan %s stoi przed domem / na osi domu (przesunięcie %.2f u < %.2f u) — Kacper 16.10 13:14: nie przed domem." % (sid, abs(os_ekranu), hw / 2), c, sid)
    if strona in ("zachod", "wschod") and (os_ekranu >= 0 if strona == "zachod" else os_ekranu <= 0):
        fail("stragan_strona", "Stragan", "G03 strona " + strona, "Stragan %s nie stoi po stronie '%s' domu (stragan_strona w planie)." % (sid, strona), c, sid)
    res = raw.get("rezerwacja_W4") or {}
    if res:
        fp = res.get("footprint") or []
        if not (len(fp) == 2 and abs(fp[0] - (stall.x1 - stall.x0)) < 1e-6 and abs(fp[1] - (stall.y1 - stall.y0)) < 1e-6 and res.get("front") == "+y"):
            fail("stragan_rezerwacja", "Stragan", "G03 rezerwacja W4", "Stragan %s: rezerwacja_W4 footprint %s / front %s ≠ podstawa %gx%g i front +y." % (sid, fp, res.get("front"), stall.x1 - stall.x0, stall.y1 - stall.y0), c, sid)
    cl = raw.get("klient")
    if not (isinstance(cl, list) and len(cl) == 2):
        fail("stragan_klient", "Stragan", "G03 klient", "Stragan %s: brak punktu klienta." % sid, obiekt=sid)
        return
    if cl[1] < stall.y1 - 0.05:
        fail("stragan_klient", "Stragan", "G03 klient", "Klient %s nie stoi przed ladą (strona +y, lada kończy się na y=%.2f)." % (_p(cl), stall.y1), cl, sid)
    elif u_paths(*cl) > REACH_U:
        fail("stragan_klient", "Stragan", "G03 klient", "Klient straganu %s jest %.2f u od ścieżki (> %.2f u)." % (_p(cl), u_paths(*cl), REACH_U), cl, sid)
    droga, dojscie, brama = res.get("droga"), res.get("dojscie"), res.get("brama_klientow")
    if droga:
        rs = [r for r in ribbons if r["s"]["id"].startswith(droga + "/")]
        dd = min((u_rect(*cl, r["x0"], r["y0"], r["x1"], r["y1"]) for r in rs), default=float("inf"))
        if dd > hw / 4:
            fail("stragan_przy_drodze", "Stragan", "G03 widoczny z drogi", "Klient straganu %s jest %s od drogi %s (limit %.2f u = 0,25 D)." % (_p(cl), ("%.2f u" % dd) if rs else "daleko — brak takiej drogi", droga, hw / 4), cl, sid)
    if dojscie and not any(r["s"]["id"].startswith(dojscie + "/") and u_rect(*cl, r["x0"], r["y0"], r["x1"], r["y1"]) <= REACH_U for r in ribbons):
        fail("stragan_przy_drodze", "Stragan", "G03 widoczny z drogi", "Brak dojścia %s przy kliencie straganu %s (≤ %.2f u)." % (dojscie, _p(cl), REACH_U), cl, sid)
    if brama:
        g = KS.znajdz_brame([o["raw"] for o in objs], brama)
        if g is None:
            fail("stragan_przy_drodze", "Stragan", "G03 brama klientów", "Brama klientów '%s' straganu %s nie istnieje w planie." % (brama, sid), c, sid)
        elif "max_odl_bramy_D" in K:
            gf = _feet(g)
            dg = U(stall.cx, stall.cy, gf[0], gf[1]) / hw if hw > 0 else float("inf")
            if dg > K["max_odl_bramy_D"]:
                fail("stragan_przy_drodze", "Stragan", "G03 brama klientów", "Stragan %s stoi %.2f D od bramy klientów %s (kontrakt: najwyżej %.2f D)." % (sid, dg, g.get("id"), K["max_odl_bramy_D"]), c, sid)
