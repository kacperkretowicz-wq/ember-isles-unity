#!/usr/bin/env python3
"""Raport jednej iteracji pętli W1: lista błędów po polsku z miejscem na obrazie,
obraz z zaznaczeniami, zestawienie z makietą i automatyczne poprawki na następny obrót.

Użycie: raport.py <katalog_iteracji> [--makieta PNG] [--poprzednie poprawki.json]
Wejście: renderchek.json, w1-start.png, w1-calosc.png (z W1LoopRunner).
Wyjście: bledy.txt, w1-start-bledy.png, w1-vs-makieta.png, poprawki.json (dla kolejnego obrotu).
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont, ImageFilter

ALFA_MAX = 0.28
ALFA_KROK = 0.04


def font(size):
    for p in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"):
        if os.path.exists(p):
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def main():
    args = sys.argv[1:]
    out = args[0]
    mockup = None
    previous = None
    if "--makieta" in args:
        mockup = args[args.index("--makieta") + 1]
    if "--poprzednie" in args:
        previous = args[args.index("--poprzednie") + 1]
    rep = json.load(open(os.path.join(out, "renderchek.json"), encoding="utf-8"))
    # Re-running the reporter replaces its derived checks instead of duplicating them.
    checks = [c for c in rep["kontrole"] if c["rule"] != "etykieta-uklad"]
    rep["kontrole"] = checks
    lint = rep["walidator"]
    fails = [c for c in checks if not c["pass"]]
    lint_fails = [f for f in lint["findings"] if not f["Pass"]]

    # Etykiety miejsc to UI w ekranie (plan: 'screen-space po sprawdzeniu kolizji'): kapsuła nad kotwicą,
    # odsuwana w górę od rysunków budynków; kolizja albo wyjście pod HUD = FAIL L8.
    labels = [c for c in checks if c["rule"] == "etykieta"]
    texts = {n["id"]: n["tekst"] for n in rep.get("nakladki", [])}
    obstacles = [o["bounds_px"] for o in rep["obiekty"] if o["Type"] in ("budynek", "grzadka", "mebel", "npc")]
    # Use actual alpha silhouettes, including transparent roof corners; full bounding rectangles
    # incorrectly rejected free ground above the left side of the cottage. A 19px dilation keeps clearance.
    object_mask = None
    registry_path = rep.get("rejestr")
    if registry_path and os.path.exists(registry_path):
        registry = json.load(open(registry_path, encoding="utf-8"))
        entries = {e["id"]: e for e in registry["assety"]}
        object_mask = Image.new("L", (1080, 2340))
        for obj in rep["obiekty"]:
            if obj["Type"] not in ("budynek", "grzadka", "mebel", "npc"):
                continue
            entry = entries.get(obj["RegistryId"], {})
            if not os.path.exists(entry.get("sprite", "")):
                continue
            alpha = Image.open(entry["sprite"]).convert("RGBA").getchannel("A")
            a, b, c, d = entry["alfa_px"]
            x, y, w, h = map(int, obj["bounds_px"])
            alpha = alpha.crop((a, b, c+1, d+1)).resize((w, h)).point(lambda v: 255 if v >= 128 else 0)
            object_mask.paste(alpha, (x, y), alpha)
        object_mask = object_mask.filter(ImageFilter.MaxFilter(39))
        object_mask.save(os.path.join(out, "object-clearance-mask.png"))
    placed = []
    rep["etykiety"] = []
    world = Image.open(os.path.join(out, "w1-start.png")).convert("RGBA")
    overlay = Image.new("RGBA", world.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    lf = font(34)
    safe_top, safe_bottom = rep["safe_band_px"]
    for c in labels:
        text = texts.get(c["id"], c["id"])
        lf = font(28 if c["id"]=="LABEL_PAIR" else 34)
        tw = od.textlength(text, font=lf)+30
        w, h = (300, 88) if c["id"]=="LABEL_GH" and object_mask else (int(tw + 56), 64)
        anchor = [c["x"], c["y"]]
        offscreen = not (0 <= anchor[0] <= world.width and safe_top <= anchor[1] <= safe_bottom)
        preferred = {"LABEL_GH": (40, 450), "LABEL_PAIR": (25, 1810)}
        start = preferred.get(c["id"], (int(c["x"] - w / 2), int(c["y"] - h - 14)))
        candidates = [start, (40, 1360), (40, 420), (40, safe_bottom - h - 20)]
        # Keep a label near its own place, including when that place is just offscreen.
        # A free rectangle at the opposite end of the screen is a misleading label.
        near_x = max(8, min(world.width-8, anchor[0]))
        near_y = max(safe_top, min(safe_bottom, anchor[1]))
        candidates += [(int(near_x-w/2+dx), int(near_y-h/2+dy))
                       for dy in range(-256, 257, 32) for dx in range(-256, 257, 64)]
        candidates.sort(key=lambda pos: (max(8, min(world.width-8-w, pos[0]))+w/2-near_x)**2
                        + (pos[1]+h/2-near_y)**2)
        def hits(x, y):
            if object_mask is not None and object_mask.crop((int(x),int(y),int(x+w),int(y+h))).getbbox():
                return True
            active_obstacles = placed if object_mask is not None else obstacles + placed
            return any(not (x + w + 19 < bx or x - 19 > bx + bw or y + h + 19 < by or y - 19 > by + bh)
                       for bx, by, bw, bh in active_obstacles)
        ok = False
        for cx, cy in candidates:
            x0 = max(8, min(world.width - 8 - w, cx))
            y0 = cy
            nearby = abs(y0+h/2-near_y) <= 280 and abs(x0+w/2-near_x) <= max(280, w/2+8)
            if nearby and y0 >= safe_top and y0 + h <= safe_bottom and not hits(x0, y0):
                ok = True
                break
        bounds = [x0, y0, w, h]
        placed.append(bounds)
        rep["etykiety"].append({"id": c["id"], "anchor_px": anchor, "anchor_offscreen": offscreen,
                               "bounds_px": bounds, "anchor_distance_y_px": abs(y0+h/2-near_y), "pass": ok})
        c2 = {"rule": "etykieta-uklad", "id": c["id"], "pass": ok, "kadr": "start", "x": x0 + w / 2, "y": y0 + h / 2,
              "bounds_px": bounds,
              "message": f"kapsuła '{text}' w kadrze, bez kolizji z obiektami i innymi etykietami" if ok else f"kapsuła '{text}' bez wolnego miejsca w bezpiecznym pasie"}
        checks.append(c2)
        if not ok:
            fails.append(c2)
        od.rounded_rectangle([x0, y0, x0 + w, y0 + h], radius=32, fill=(255, 250, 236, 240), outline=(92, 61, 46, 255), width=4)
        if c["id"]=="LABEL_PAIR":
            od.ellipse([x0+18,y0+18,x0+46,y0+46],fill=(240,192,75,255),outline=(143,98,43,255),width=3)
        else:
            od.arc([x0+21,y0+10,x0+43,y0+35],180,360,fill=(92,61,46,255),width=4)
            od.rounded_rectangle([x0+18,y0+25,x0+46,y0+48],radius=4,fill=(185,144,81,255),outline=(92,61,46,255),width=3)
        if c["id"]=="LABEL_GH" and object_mask:
            od.text((x0+58,y0+10), "Szklarnia", fill=(70,45,32,255), font=font(28))
            od.text((x0+58,y0+48), "Poziom 5 · 420", fill=(70,45,32,255), font=font(25))
        else:
            od.text((x0 + 58, y0 + 13), text, fill=(70, 45, 32, 255), font=lf)
    labelled = Image.alpha_composite(world, overlay).convert("RGB")
    labelled.save(os.path.join(out, "w1-start-etykiety.png"))

    lines = []
    lines.append(f"Iteracja: {os.path.basename(os.path.normpath(out))}")
    lines.append(f"Kadr startu: skala {rep['kadr_start']['skala_wzgledem_makiety']}× makiety (dom 778 px = 1,0)")
    lines.append(f"Walidator planu: {len(lint_fails)} FAIL; render: {sum(1 for c in checks if c['pass'])} PASS, {len(fails)} FAIL")
    lines.append("Współrzędne: piksele od lewego górnego rogu obrazu 1080×2340; kadr podany przy błędzie.")
    lines.append("")
    n = 0
    for f in lint_fails:
        n += 1
        lines.append(f"{n}. [plan {f['Rule']}] {f['Id']}: {f['Message']} (kratka x={f['X']}, y={f['Y']})")
    for c in fails:
        n += 1
        where = f" — miejsce x={int(c['x'])}, y={int(c['y'])} na w1-{c.get('kadr') or 'start'}.png" if c["x"] >= 0 else ""
        lines.append(f"{n}. [{c['rule']}] {c['id']}: {c['message']}{where}")
    if n == 0:
        lines.append("Brak błędów: 0 FAIL w planie i renderze.")
    warnings = rep.get("ostrzezenia_budowy", [])
    if warnings:
        lines.append("")
        lines.append("Otwarte (nie FAIL, do odbioru assetów W4):")
        for w in warnings:
            lines.append("- " + w)
    open(os.path.join(out, "bledy.txt"), "w", encoding="utf-8").write("\n".join(lines) + "\n")

    # Obrazy z zaznaczeniami: każda kontrola na swoim kadrze (start / calosc), numery jak w bledy.txt.
    f_small = font(26)
    for frame, src in (("start", "w1-start.png"), ("calosc", "w1-calosc.png")):
        img = Image.open(os.path.join(out, src)).convert("RGB")
        d = ImageDraw.Draw(img)
        n = len(lint_fails)
        for c in fails:
            n += 1
            if c["x"] < 0 or (c.get("kadr") or "start") != frame:
                continue
            x, y = c["x"], c["y"]
            d.ellipse([x - 34, y - 34, x + 34, y + 34], outline=(220, 30, 30), width=6)
            d.text((x + 38, y - 16), str(n), fill=(220, 30, 30), font=f_small)
        img.save(os.path.join(out, src.replace(".png", "-bledy.png")))

    rep["pass"] = not fails and not lint_fails
    rep["fail"] = len(fails) + len(lint_fails)
    json.dump(rep, open(os.path.join(out, "renderchek.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)


    # Zestawienie z makietą: gra po lewej, wzorzec po prawej (ARCHITEKTURA §14).
    if mockup and os.path.exists(mockup):
        a = labelled
        b = Image.open(mockup).convert("RGB").resize(a.size)
        pair = Image.new("RGB", (a.width * 2 + 40, a.height + 120), (250, 246, 236))
        pair.paste(a, (0, 120))
        pair.paste(b, (a.width + 40, 120))
        dd = ImageDraw.Draw(pair)
        big = font(54)
        composition = rep.get("kompozycja", {}).get("tryb", "W1")
        dd.text((30, 30), composition + " (podgląd)", fill=(60, 40, 30), font=big)
        dd.text((a.width + 70, 30), "Makieta v3 (wzorzec)", fill=(60, 40, 30), font=big)
        pair = pair.resize((pair.width // 2, pair.height // 2), Image.LANCZOS)
        pair.save(os.path.join(out, "w1-vs-makieta.png"))

    # Automatyczne poprawki w granicach zasad: tylko alfa cienia (0,12-0,28) i margines kadru.
    fixes = {"cien_alfa": {}, "margines_kadru_u": 0.18}
    if previous and os.path.exists(previous):
        fixes = json.load(open(previous, encoding="utf-8"))
        fixes.setdefault("cien_alfa", {})
    applied = []
    alpha_now = {o["Id"]: o["ShadowAlpha"] for o in rep["obiekty"]}
    for c in fails:
        if c["rule"] == "cien-widoczny":
            cur = fixes["cien_alfa"].get(c["id"], alpha_now.get(c["id"], 0.18))
            new = round(min(ALFA_MAX, cur + ALFA_KROK), 2)
            if new > cur:
                fixes["cien_alfa"][c["id"]] = new
                applied.append(f"cień {c['id']}: alfa {cur:.2f} → {new:.2f}")
        if c["rule"] == "kadr":
            fixes["margines_kadru_u"] = round(fixes.get("margines_kadru_u", 0.18) + 0.1, 2)
            applied.append(f"kadr: margines +0,1 u ({c['id']})")
    fixes["zastosowane"] = applied
    json.dump(fixes, open(os.path.join(out, "poprawki.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    print("\n".join(lines))
    if applied:
        print("\nAutomatyczne poprawki na następny obrót: " + "; ".join(applied))
    return 0 if (not fails and not lint_fails) else 1


if __name__ == "__main__":
    sys.exit(main())
