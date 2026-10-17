#!/usr/bin/env python3
"""SceneLogicLint: walidator logiki sceny na danych (plan JSON + rejestr assetów).

Bez Unity, bez zależności (czysty Python 3). Raport po polsku, ze współrzędnymi kafelków.
Użycie:
  python3 Tools/SceneLogicLint/scene_logic_lint.py [--plan P] [--rejestr R] [--etap N] [--json OUT]
Kod wyjścia: 0 = brak BŁĘDÓW (ostrzeżenia dozwolone), 1 = są BŁĘDY, 2 = złe wejście.
"""
import argparse, json, math, os, sys
from collections import defaultdict

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import zgodnosc_cs  # reguły zgodności z C# PlanLogicValidator (L1–L13)
import kontrakt_straganu as KS  # kontrakt straganu z ustaleń Kacpra 16.10

EPS = 1e-6
TOL_NA_SCIEZCE = 0.55      # punkt docelowy uznany za dołączony do ścieżki (kafelki)
STRAGAN_MAX_ODL = 3.0      # max odstęp straganu od domu (kafelki, krawędź-krawędź)
STRAGAN_SKALA = 0.41       # decyzja Kacpra 15.10 23:14
STRAGAN_TOL = 0.03
SOLIDNE = {"budynek", "mebel", "grzadka"}

def fmt(p):
    return "(%s, %s)" % tuple(("%g" % round(v, 2)) for v in p)

class Raport:
    def __init__(self):
        self.wpisy = []
    def blad(self, regula, msg, xy=None, obiekt=None):
        self.wpisy.append({"poziom": "BŁĄD", "regula": regula, "opis": msg, "xy": xy, "obiekt": obiekt})
    def ostrz(self, regula, msg, xy=None, obiekt=None):
        self.wpisy.append({"poziom": "OSTRZEŻENIE", "regula": regula, "opis": msg, "xy": xy, "obiekt": obiekt})
    @property
    def bledy(self):
        return [w for w in self.wpisy if w["poziom"] == "BŁĄD"]

# ---------- geometria ----------
def dist_pt_seg(p, a, b):
    ax, ay = a; bx, by = b; px, py = p
    dx, dy = bx - ax, by - ay
    L = dx * dx + dy * dy
    t = 0 if L == 0 else max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / L))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))

def rect(o):
    return (o["x"], o["y"], o["x"] + o["w"], o["y"] + o["h"])

def overlap(r1, r2):
    return min(r1[2], r2[2]) - max(r1[0], r2[0]) > EPS and min(r1[3], r2[3]) - max(r1[1], r2[1]) > EPS

def inside_strict(p, r, m=EPS):
    return r[0] + m < p[0] < r[2] - m and r[1] + m < p[1] < r[3] - m

def rect_gap(r1, r2):
    dx = max(0, max(r1[0], r2[0]) - min(r1[2], r2[2]))
    dy = max(0, max(r1[1], r2[1]) - min(r1[3], r2[3]))
    return math.hypot(dx, dy)

def seg_cross_rect(a, b, r, steps=40):
    """Czy odcinek przechodzi przez wnętrze prostokąta (próbkowanie, środek ścieżki)."""
    for i in range(steps + 1):
        t = i / steps
        p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        if inside_strict(p, r, 0.05):
            return p
    return None

# ---------- wczytanie ----------
def widoczny(o, etap):
    st = o.get("stan", "start")
    if "zakup" in o:
        return o["zakup"] <= etap
    if st in ("ukryta", "zamkniete"):
        return False
    return True

def segmenty(sciezki, etap):
    segs = []
    for s in sciezki:
        if s.get("od_zakupu", 0) > etap:
            continue
        pts = s["punkty"]
        for i in range(len(pts) - 1):
            segs.append((s["id"], tuple(pts[i]), tuple(pts[i + 1])))
    return segs

def cele(obiekty, extra):
    """Punkty, które ścieżka ma obsłużyć: (id, rodzaj, xy)."""
    out = []
    for o in obiekty:
        for k in ("wejscie", "podejscie", "prog"):
            if k in o:
                out.append((o["id"], k, tuple(o[k])))
    out += extra
    return out

# ---------- reguły ----------
def graf(segs):
    """Węzły = końce odcinków + punkty, w których koniec leży na innym odcinku."""
    adj = defaultdict(set)
    nodes = set()
    for _, a, b in segs:
        nodes.add(a); nodes.add(b)
    key = lambda p: (round(p[0], 3), round(p[1], 3))
    for _, a, b in segs:
        on = [n for n in nodes if dist_pt_seg(n, a, b) < 1e-3]
        on.sort(key=lambda n: (n[0] - a[0]) ** 2 + (n[1] - a[1]) ** 2)
        for i in range(len(on) - 1):
            if key(on[i]) != key(on[i + 1]):
                adj[key(on[i])].add(key(on[i + 1])); adj[key(on[i + 1])].add(key(on[i]))
    return adj

def komponenty(adj):
    seen, comp = {}, 0
    for n in adj:
        if n in seen: continue
        st = [n]; seen[n] = comp
        while st:
            c = st.pop()
            for m in adj[c]:
                if m not in seen:
                    seen[m] = comp; st.append(m)
        comp += 1
    return seen

def lint(plan, rejestr=None, etap=0, zgodnosc=None):
    """zgodnosc: None = automatycznie (plany schema_version 2, czyli format C#), True/False = wymuś."""
    R = Raport()
    L = plan["layout_ogrodu"]
    # do_zakupu: ozdoba ustępuje zakupowi nr N — od etapu N nie istnieje (tak jak w ScenePlan.Parse)
    wszystkie = [o for o in L["obiekty"] if not ("do_zakupu" in o and etap >= o["do_zakupu"])]
    obj = [o for o in wszystkie if widoczny(o, etap)]
    byid = {o["id"]: o for o in wszystkie}
    segs = segmenty(L.get("sciezki", []), etap)
    adj = graf(segs)
    comp = komponenty(adj)
    bramy = [o for o in obj if o["typ"] == "brama"]
    extra = []
    for z in L.get("zatoki_npc", []):
        extra.append((z["id"], "zatoka", tuple(z["stopy"])))
    for o in obj:
        if "stopy" in o:
            extra.append((o["id"], "stopy", tuple(o["stopy"])))
    # cele: też miejsca zamknięte (obrys/odblokowanie widać na mapie), bez obiektów z przyszłych zakupów
    targets = cele([o for o in wszystkie if not ("zakup" in o and o["zakup"] > etap)], extra)
    # odnogi zatok to też ścieżki (krótkie)
    for od in L.get("odnogi_zatok", []):
        pts = od["punkty"]
        for i in range(len(pts) - 1):
            segs.append((od["id"], tuple(pts[i]), tuple(pts[i + 1])))
    adj = graf(segs); comp = komponenty(adj)

    def najblizszy(p):
        best = (9e9, None, None)
        for sid, a, b in segs:
            d = dist_pt_seg(p, a, b)
            if d < best[0]:
                best = (d, sid, a)
        return best

    # L-graf: komponenty spójne, każda musi mieć bramę
    gate_comps = set()
    for g in bramy:
        d, sid, a = najblizszy(tuple(g["prog"]))
        if d > TOL_NA_SCIEZCE:
            R.blad("brama_bez_sciezki", "Brama %s: do progu %s nie dochodzi żadna ścieżka (najbliższa %s w odl. %.2f)." % (g["id"], fmt(g["prog"]), sid, d), g["prog"], g["id"])
        else:
            gate_comps.add(comp.get((round(a[0], 3), round(a[1], 3))))
    for c in set(comp.values()):
        if c not in gate_comps:
            n = next(k for k, v in comp.items() if v == c)
            R.blad("wyspa_sciezek", "Fragment sieci ścieżek bez połączenia z żadną bramą (np. węzeł %s)." % fmt(n), list(n))

    # ślepe końce
    tgt_pts = [t[2] for t in targets]
    for n, nb in adj.items():
        if len(nb) == 1 and not any(math.hypot(n[0] - t[0], n[1] - t[1]) < TOL_NA_SCIEZCE for t in tgt_pts):
            sid = najblizszy(n)[1]
            R.blad("slepy_koniec", "Ścieżka %s kończy się w %s i nie prowadzi do żadnego wejścia, podejścia, bramy ani zatoki." % (sid, fmt(n)), list(n))

    # osiągalność celów
    for oid, rodzaj, p in targets:
        d, sid, a = najblizszy(p)
        if d > TOL_NA_SCIEZCE:
            R.blad("nieosiagalne", "%s (%s %s): brak ścieżki — najbliższa %s w odl. %.2f kafelka." % (oid, rodzaj, fmt(p), sid, d), list(p), oid)
        elif comp.get((round(a[0], 3), round(a[1], 3))) not in gate_comps:
            R.blad("nieosiagalne", "%s (%s %s): ścieżka %s nie łączy się z bramą." % (oid, rodzaj, fmt(p), sid), list(p), oid)
    for o in obj:
        if o["typ"] in ("grzadka", "mebel", "budynek") and not any(k in o for k in ("wejscie", "podejscie")) and o.get("parent") is None:
            R.blad("brak_podejscia", "%s %s w %s nie ma punktu wejścia/podejścia." % (o["id"], o["nazwa"], fmt((o["x"], o["y"]))), [o["x"], o["y"]], o["id"])

    solid = [o for o in obj if o["typ"] in SOLIDNE]
    # stopy postaci
    for o in obj:
        if o["typ"] == "npc":
            st = o.get("stopy")
            if not st:
                R.blad("stopy", "%s nie ma zdefiniowanych stóp." % o["id"], None, o["id"]); continue
            for s in solid:
                if inside_strict(st, rect(s)):
                    R.blad("stopy", "Stopy %s %s stoją na obiekcie %s %s (%s–%s)." % (o["id"], fmt(st), s["id"], s["nazwa"], fmt(rect(s)[:2]), fmt(rect(s)[2:])), st, o["id"])
            d = najblizszy(tuple(st))[0]
            if d > TOL_NA_SCIEZCE:
                R.ostrz("stopy", "Stopy %s %s są %.2f kafelka od ścieżki/podłoża chodnego." % (o["id"], fmt(st), d), st, o["id"])
            lx, ly, hx, hy = L["x"], L["y"], L["x"] + L["w"], L["y"] + L["h"]
            if not (lx <= st[0] <= hx and ly <= st[1] <= hy):
                R.blad("stopy", "Stopy %s %s poza działką." % (o["id"], fmt(st)), st, o["id"])

    # kolizje obiektów
    for i in range(len(solid)):
        for j in range(i + 1, len(solid)):
            a, b = solid[i], solid[j]
            if a.get("parent") == b["id"] or b.get("parent") == a["id"]:
                continue
            if overlap(rect(a), rect(b)):
                R.blad("kolizja", "%s %s nachodzi na %s %s (obszary %s–%s i %s–%s)." % (a["id"], a["nazwa"], b["id"], b["nazwa"], fmt(rect(a)[:2]), fmt(rect(a)[2:]), fmt(rect(b)[:2]), fmt(rect(b)[2:])), [a["x"], a["y"]], a["id"])
    # ścieżka przez obiekt
    for sid, a, b in segs:
        for s in solid:
            p = seg_cross_rect(a, b, rect(s))
            if p:
                R.blad("sciezka_przez_obiekt", "Ścieżka %s (odcinek %s→%s) przechodzi przez %s %s w %s." % (sid, fmt(a), fmt(b), s["id"], s["nazwa"], fmt(p)), list(p), s["id"])
    # obiekty poza działką
    lr = (L["x"], L["y"], L["x"] + L["w"], L["y"] + L["h"])
    for o in obj:
        if "x" in o and o["typ"] != "granica":
            r = rect(o)
            if r[0] < lr[0] - EPS or r[1] < lr[1] - EPS or r[2] > lr[2] + EPS or r[3] > lr[3] + EPS:
                R.blad("poza_dzialka", "%s %s wychodzi poza działkę: %s–%s." % (o["id"], o["nazwa"], fmt(r[:2]), fmt(r[2:])), list(r[:2]), o["id"])

    # płot ciągły
    plot = [o for o in wszystkie if o["typ"] == "granica"]
    if not plot:
        R.blad("plot", "Brak obiektu granicy (płotu) w planie.")
    for f in plot:
        w = [tuple(p) for p in f.get("wierzcholki", [])]
        if len(w) < 4:
            R.blad("plot", "Płot %s ma za mało wierzchołków (%d)." % (f["id"], len(w)), None, f["id"]); continue
        if w[0] != w[-1]:
            R.blad("plot", "Płot %s nie jest zamknięty: start %s ≠ koniec %s." % (f["id"], fmt(w[0]), fmt(w[-1])), list(w[-1]), f["id"])
        for i in range(len(w) - 1):
            if w[i][0] != w[i + 1][0] and w[i][1] != w[i + 1][1]:
                R.ostrz("plot", "Płot %s: odcinek %s→%s jest ukośny względem siatki." % (f["id"], fmt(w[i]), fmt(w[i + 1])), list(w[i]), f["id"])
        for gid in f.get("przerwy", []):
            g = byid.get(gid)
            if not g:
                R.blad("plot", "Płot %s: przerwa %s nie istnieje w planie." % (f["id"], gid), None, f["id"]); continue
            pr = g.get("prog")
            if not pr or min(dist_pt_seg(pr, w[i], w[i + 1]) for i in range(len(w) - 1)) > 0.01:
                R.blad("plot", "Brama %s: próg %s nie leży na linii płotu — w płocie będzie dziura albo brama w polu." % (gid, fmt(pr or (g["x"], g["y"]))), pr, gid)
        for g in [o for o in wszystkie if o["typ"] == "brama"]:
            if g["id"] not in f.get("przerwy", []):
                R.blad("plot", "Brama %s nie jest wpisana jako przerwa w płocie %s." % (g["id"], f["id"]), g.get("prog"), g["id"])

    # stragan
    dom = next((o for o in wszystkie if o["typ"] == "budynek" and "dom" in o["nazwa"].lower()), None)
    stragan = next((o for o in wszystkie if "stragan" in o["nazwa"].lower()), None)
    targ = KS.targ_zamkniety(stragan)
    if dom and targ:
        # W1-r8+: duży zamknięty plac targowy (decyzja Kacpra 16.10 22:39) — gotowego straganu jeszcze nie ma
        tab = KS.tabliczki_placu(wszystkie, stragan["id"], lambda o: o.get("rysuj", True) is not False)
        braki = KS.bledy_placu(stragan, tab)
        if braki:
            R.blad("targ_zamkniety", "Plac targowy %s: %s. Wymagany duży zamknięty plac z kłódką od startu i odblokowaniem we wczesnym samouczku (gotowy stragan zabroniony)." % (stragan["id"], "; ".join(braki)), [stragan["x"], stragan["y"]], stragan["id"])
        if rect_gap(rect(dom), rect(stragan)) < 0.5:
            R.blad("stragan", "Plac targowy %s dotyka domu — ma stać z dala od domu (%s)." % (stragan["id"], KS.DECYZJE), [stragan["x"], stragan["y"]], stragan["id"])
    elif dom and stragan:
        gap = rect_gap(rect(dom), rect(stragan))
        if not KS.nowy_kontrakt(plan, stragan):
            R.ostrz("stragan_ustalenia", "Plan bez kontraktu straganu z 16.10 (brak stragan_strona / rezerwacja_W4.droga / kontrakt_straganu): liczę stary wariant „przy domu”, niezgodny z %s." % KS.DECYZJE, None, stragan["id"])
            if gap > STRAGAN_MAX_ODL:
                R.blad("stragan", "Stragan %s stoi %.2f kafelka od domu (limit %.1f) — ma stać przy domu." % (fmt((stragan["x"], stragan["y"])), gap, STRAGAN_MAX_ODL), [stragan["x"], stragan["y"]], stragan["id"])
        elif gap < 0.5:
            R.blad("stragan", "Stragan %s dotyka domu (%.2f kratki) — ma stać z dala od domu (%s)." % (fmt((stragan["x"], stragan["y"])), gap, KS.DECYZJE), [stragan["x"], stragan["y"]], stragan["id"])
        reg = {}
        if rejestr:
            for a in rejestr.get("assety", []):
                if a.get("sprite") == stragan.get("asset") or a.get("id") == "stragan":
                    reg = a
                if a.get("sprite") == dom.get("asset"):
                    reg_dom = a
        if not rejestr:
            R.ostrz("stragan", "Brak rejestru assetów — nie sprawdzam skali 0,41 ani beczek.")
        elif not reg:
            R.blad("stragan", "Asset straganu %s nie ma wpisu w rejestrze." % stragan.get("asset"), None, stragan["id"])
        else:
            sk = reg.get("skala", {}).get("wzgledem_domu")
            if sk is None or abs(sk - STRAGAN_SKALA) > STRAGAN_TOL:
                R.blad("stragan", "Skala straganu w rejestrze = %s, a decyzja Kacpra to %.2f szerokości domu." % (sk, STRAGAN_SKALA), None, stragan["id"])
            pod = reg.get("podstawa")
            if pod and (abs(pod[0] - stragan["w"]) > 0.25 or abs(pod[1] - stragan["h"]) > 0.25):
                R.blad("stragan", "Obrys straganu w planie %gx%g (%s–%s) ≠ podstawa assetu w rejestrze %gx%g — przy skali 0,41 domu stragan zajmie mniej miejsca, a dojście %s trzeba przeliczyć." % (stragan["w"], stragan["h"], fmt(rect(stragan)[:2]), fmt(rect(stragan)[2:]), pod[0], pod[1], fmt(stragan.get("wejscie", (0, 0)))), [stragan["x"], stragan["y"]], stragan["id"])
            if dom.get("w") and pod:
                ratio = pod[0] / dom["w"]
                if abs(ratio - STRAGAN_SKALA) > 0.1:
                    R.ostrz("stragan", "Podstawa straganu %g / szerokość domu %g = %.2f (oczekiwane ≈ %.2f)." % (pod[0], dom["w"], ratio, STRAGAN_SKALA), None, stragan["id"])
            tekst = json.dumps(reg, ensure_ascii=False).lower()
            if "beczk" in tekst or "barrel" in tekst:
                R.blad("stragan_beczki", "Rejestr opisuje stragan (%s) z beczkami, a Kacper 16.10 zdecydował: stragan BEZ beczek. Potrzebny wariant assetu bez beczek (i cień bez nich)." % reg.get("sprite", "?"), None, stragan["id"])
        ro = L.get("rysowanie_startu", {})
        if ro.get("beczka_osobno"):
            R.blad("stragan_beczki", "rysowanie_startu.beczka_osobno = true — beczek ma nie być (Kacper 16.10).")
    if not (dom and stragan):
        R.blad("stragan", "W planie brak domu albo straganu.")
    if zgodnosc is None:
        zgodnosc = plan.get("schema_version") == 2
    if zgodnosc:
        try:
            zgodnosc_cs.sprawdz(plan, rejestr, etap, R)
        except Exception as e:  # nie wywracaj całego lintu — pokaż błąd danych
            R.blad("zgodnosc_cs", "Reguły zgodności z C# nie dały się policzyć: %s: %s" % (type(e).__name__, e))
    return R

def drukuj(R, etap, out=sys.stdout):
    b = len(R.bledy); o = len(R.wpisy) - b
    print("SceneLogicLint — etap zakupów %d: %d błędów, %d ostrzeżeń" % (etap, b, o), file=out)
    for w in R.wpisy:
        print("  [%s] %s: %s" % (w["poziom"], w["regula"], w["opis"]), file=out)
    print("WYNIK: %s" % ("NIE (są błędy logiki sceny)" if b else "OK"), file=out)

def main(argv=None):
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    ap = argparse.ArgumentParser(description="Walidator logiki sceny (bez Unity).")
    ap.add_argument("--plan", default=os.path.join(root, "Docs/Plan/PlanSceny/ogrod.plan.json"))
    ap.add_argument("--rejestr", default=os.path.join(root, "Docs/Plan/PlanSceny/assety.json"))
    ap.add_argument("--etap", default="wszystkie", help="numer zakupu (0 = start) albo 'wszystkie'")
    ap.add_argument("--json", help="zapisz wynik jako JSON")
    ap.add_argument("--bez-zgodnosci", action="store_true", help="wyłącz reguły zgodności z C# PlanLogicValidator")
    a = ap.parse_args(argv)
    try:
        plan = json.load(open(a.plan, encoding="utf-8"))
    except Exception as e:
        print("Nie mogę wczytać planu %s: %s" % (a.plan, e)); return 2
    rej = json.load(open(a.rejestr, encoding="utf-8")) if os.path.exists(a.rejestr) else None
    if a.etap == "wszystkie":
        mx = max([o.get("zakup", 0) for o in plan["layout_ogrodu"]["obiekty"]] + [s.get("od_zakupu", 0) for s in plan["layout_ogrodu"].get("sciezki", [])])
        etapy = list(range(mx + 1))
    else:
        etapy = [int(a.etap)]
    wynik, kod = {}, 0
    for e in etapy:
        R = lint(plan, rej, e, False if a.bez_zgodnosci else None)
        drukuj(R, e)
        wynik[str(e)] = R.wpisy
        if R.bledy: kod = 1
    if a.json:
        json.dump(wynik, open(a.json, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return kod

if __name__ == "__main__":
    sys.exit(main())
